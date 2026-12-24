using System.Collections.Concurrent;
using Hallonkriget.Sim.Campaign;
using Hallonkriget.Sim.Commands;
using Xunit.Abstractions;

namespace Hallonkriget.Sim.Tests.Stability;

/// <summary>
/// Varorna räknas i varje tick av långa matcher (GoodsLedger): dator mot dator på alla kartor, med och utan slumpade
/// kommandon ovanpå, och kampanjens uppdrag med sina spelplaner. Inget får komma ur intet, och det som försvinner ska
/// ha gått åt till något. HALLON_LANGKORNING gör det längre, som i LongMatchTests.
/// </summary>
[Collection(HeavyTests.Name)]
public class GoodsLedgerTests(ITestOutputHelper output)
{
    private static readonly string[] Maps = { "grannarna", "slatten", "skogstjarnen", "myrbacken", "hallonbacken" };

    [Fact]
    public void NothingAppearsOrVanishesInAMatch()
    {
        int rounds = LongMatchTests.Rounds, minutes = rounds > 0 ? 120 : 40;
        var jobs = (from i in Enumerable.Range(0, rounds > 0 ? rounds * Maps.Length : 4) select i).ToList();
        Run(jobs, i =>
        {
            var state = LongMatchTests.Match(TestData.Map(Maps[i % Maps.Length]), i, (Difficulty)(i % 3));
            // Varannan match med en spelare som trycker på allt: då rivs det, spärras och tas tillbaka.
            var random = i % 2 == 0 ? null : new RandomCommands((ulong)(300 + i), percent: 6);
            return ($"{Maps[i % Maps.Length]} {i}", state, () => random?.Next(state, _ => true) ?? new List<Command>(), minutes * 600);
        });
    }

    /// <summary>
    /// Två lag på Hallonbacken som skickar lass till varandra en gång i minuten, och en spelare som trycker på allt. Lasset är
    /// borta ur förrådet på en gång och framme efter en halv minut: under tiden finns det i GameState.Parcels.
    /// </summary>
    [Fact]
    public void NothingAppearsOrVanishesBetweenTeammates()
    {
        int rounds = LongMatchTests.Rounds, minutes = rounds > 0 ? 120 : 40, sent = 0;
        Run(Enumerable.Range(0, Math.Max(1, rounds)).ToList(), i =>
        {
            var state = LongMatchTests.TeamMatch(TestData.Map("hallonbacken"), i, (Difficulty)((i + 1) % 3));
            var random = new RandomCommands((ulong)(500 + i), percent: 6);
            var loads = new Determinism.Rng((ulong)(40 + i));
            return ($"lag {i}", state, () =>
            {
                Interlocked.Add(ref sent, state.Events.Count(e => e.Kind == Hallonkriget.Sim.Events.GameEventKind.ParcelSent));
                var commands = random.Next(state, _ => true);
                LongMatchTests.SendLoads(state, commands, loads);
                return commands;
            }, minutes * 600);
        });
        output.WriteLine($"{sent} lass");
        Assert.True(sent > 50, $"Bara {sent} lass skickades, så lassen prövades knappt");
    }

    [Fact]
    public void NothingAppearsOrVanishesInAMission()
    {
        var missions = TestData.Game.Campaign.Missions;
        var jobs = Enumerable.Range(0, LongMatchTests.Rounds > 0 ? missions.Count : 3).ToList();
        Run(jobs, i =>
        {
            var mission = missions[LongMatchTests.Rounds > 0 ? i : missions.Count - 1 - 3 * i];
            var state = GameState.NewMatch(MatchSetup.ForMission(mission, TestData.Game));
            var pilot = new MissionPlanPlayer(MissionPlan.Parse(TestData.Read(Path.Combine("ai", "uppdrag", mission.Id + ".json")), TestData.Game));
            return ($"uppdrag {mission.Id}", state, () => pilot.Next(state), 45 * 600);
        });
    }

    private void Run(List<int> jobs, Func<int, (string Name, GameState State, Func<List<Command>> Commands, int Ticks)> start)
    {
        var found = new ConcurrentBag<string>();
        var allowed = new ConcurrentDictionary<string, int>();
        Parallel.ForEach(jobs, job =>
        {
            var (name, state, commands, ticks) = start(job);
            var ledger = new GoodsLedger(state);
            try
            {
                while (state.TickCount < ticks && state.Winner < 0 && state.Mission is not { Outcome: not MissionOutcome.Ongoing })
                {
                    state.Tick(commands());
                    ledger.AfterTick();
                }
            }
            catch (Exception e)
            {
                found.Add($"{name}: [undantag] tick {state.TickCount} {e}");
            }
            foreach (var f in ledger.Found.Take(12)) found.Add($"{name}: {f}");
            if (ledger.Found.Count > 12) found.Add($"{name}: och {ledger.Found.Count - 12} till");
            foreach (var (why, count) in ledger.Allowed) allowed.AddOrUpdate(why, count, (_, n) => n + count);
        });
        foreach (var (why, count) in allowed.OrderByDescending(a => a.Value)) output.WriteLine($"Godtaget: {count} varor, {why}");
        foreach (var f in found.OrderBy(f => f)) output.WriteLine(f);
        Assert.True(found.IsEmpty, string.Join("\n", found.OrderBy(f => f)));
    }
}
