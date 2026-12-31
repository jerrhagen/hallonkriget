using System.Collections.Concurrent;
using Hallonkriget.Sim.Campaign;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Determinism;
using Xunit.Abstractions;

namespace Hallonkriget.Sim.Tests.Stability;

/// <summary>
/// Slumpade kommandon ovanpå matcher där datorn också spelar, så att det finns hus och soldater att röra till, och ovanpå
/// kampanjens uppdrag. Inget får kasta, böckerna ska stämma i varje tick som kontrolleras, och matchen ska gå att spara
/// och ladda när som helst. HALLON_LANGKORNING gör det längre, som i LongMatchTests.
/// </summary>
[Collection(HeavyTests.Name)]
public class RandomCommandTests(ITestOutputHelper output)
{
    private static readonly string[] Maps = { "grannarna", "skogstjarnen", "hallonbacken", "slatten", "myrbacken" };

    private static MatchSetup OnMap(int i)
    {
        var map = TestData.Map(Maps[i % Maps.Length]);
        var players = map.Starts.Select((_, p) => new PlayerSetup((p + i) % 2 == 0 ? Faction.Torpet : Faction.Storgarden, (p + i) % 3 != 0, null, (Difficulty)(i % 3))).ToArray();
        return MatchSetup.OnMap((ulong)(500 + i), map, TestData.Game, players) with { Start = i % 2 == 0 ? MatchStart.Normal : MatchStart.Quick };
    }

    [Fact]
    public void AnythingCanBePressedAndSavedInAMatch() => Play("match", OnMap, LongMatchTests.Rounds > 0 ? LongMatchTests.Rounds * 5 : 3, plan: null);

    /// <summary>
    /// Med allt som går att välja till: platserna och gubbarnas egenskaper, bara det man ser, lag och hallonsnåret, på varannan
    /// karta en gård och på varannan ett slagfält.
    /// </summary>
    private static MatchSetup WithEveryRule(int i)
    {
        var map = TestData.Map(i % 2 == 1 ? (i % 4 == 1 ? "slagfaltet" : "stora_slaget") : Maps[i / 2 % Maps.Length]);
        bool teams = map.Starts.Length > 2 && i % 3 != 0;
        var players = map.Starts.Select((_, p) => new PlayerSetup((p + i / 2) % 2 == 0 ? Faction.Torpet : Faction.Storgarden, (p + i / 2) % 3 != 0, null, (Difficulty)(i / 2 % 3), teams ? (byte)(p / 2 + 1) : (byte)0)).ToArray();
        return MatchSetup.OnMap((ulong)(900 + i), map, TestData.Game, players) with
        {
            Start = MatchStart.Quick, Sight = i % 5 < 2 ? SightRule.Seen : SightRule.All, Places = PlaceRule.Places,
        };
    }

    [Fact]
    public void AnythingCanBePressedAndSavedWithEveryRule() => Play("regler", WithEveryRule, LongMatchTests.Rounds > 0 ? LongMatchTests.Rounds * 10 : 4, plan: null);

    [Fact]
    public void AnythingCanBePressedAndSavedInAMission()
    {
        var missions = TestData.Game.Campaign.Missions;
        Play("uppdrag", i => MatchSetup.ForMission(missions[i % missions.Count], TestData.Game, (ulong)(70 + i)),
            LongMatchTests.Rounds > 0 ? LongMatchTests.Rounds * missions.Count : missions.Count, plan: PlanFor);

        MissionPlanPlayer? PlanFor(int i) => new(MissionPlan.Parse(TestData.Read(Path.Combine("ai", "uppdrag", missions[i % missions.Count].Id + ".json")), TestData.Game));
    }

    private void Play(string kind, Func<int, MatchSetup> setup, int count, Func<int, MissionPlanPlayer?>? plan)
    {
        int ticks = LongMatchTests.Rounds > 0 ? 60 * 600 : 12 * 600;
        var wrong = new ConcurrentBag<string>();
        var stuck = new ConcurrentBag<string>();
        var given = new ConcurrentBag<CommandType>();
        Parallel.For(0, count, i =>
        {
            var match = setup(i);
            var state = GameState.NewMatch(match);
            var replay = Sim.Replay.Replay.For(match);
            var dog = new Watchdog(state);
            var pilot = plan?.Invoke(i);
            var random = new RandomCommands((ulong)(1000 + i), percent: i % 4 == 3 ? 40 : 6);
            var saves = new Rng((ulong)(31 + i));
            try
            {
                for (int t = 0; t < ticks; t++)
                {
                    var commands = random.Next(state, p => pilot is not null || i % 3 == 0 || p % 2 == i % 2);
                    if (pilot is not null) commands.AddRange(pilot.Next(state));
                    replay.Record(t, commands);
                    state.Tick(commands);
                    replay.AfterTick(state);
                    if (t % 7 == 0) dog.CheckBooks();
                    if (t % 10 == 0) dog.Look();
                    if (saves.Next(ticks) >= 3) continue;
                    var loaded = Sim.Replay.Replay.FromBytes(replay.ToBytes()).Play(TestData.Game);
                    if (loaded.Hash() != state.Hash()) wrong.Add($"{kind} {i}: annat tillstånd efter laddning vid tick {t}");
                }
            }
            catch (Exception e)
            {
                wrong.Add($"{kind} {i}: tick {state.TickCount} {e}");
            }
            foreach (var g in random.Given) given.Add(g);
            foreach (var f in dog.Found) (f.StartsWith("[bok]") ? wrong : stuck).Add($"{kind} {i} ({match.Map!.Id}): {f}");
        });
        if (Environment.GetEnvironmentVariable("HALLON_RAPPORT") is { } file) File.WriteAllLines(file + "." + kind, wrong.OrderBy(w => w).Append("--- fastnat ---").Concat(stuck.OrderBy(w => w)));
        foreach (var w in wrong.OrderBy(w => w)) output.WriteLine(w);
        Assert.Equal(Enum.GetValues<CommandType>().Order(), given.Distinct().Order());
        Assert.Empty(wrong);
    }
}
