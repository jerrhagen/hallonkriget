using Hallonkriget.Sim.Advice;
using Hallonkriget.Sim.Ai;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.People;
using Xunit.Abstractions;

namespace Hallonkriget.Sim.Tests.Advice;

/// <summary>
/// Den som följer rådgivaren ska kunna vinna: minst en match av tre på normal och två av tre på lätt, och ha folk i snåret innan
/// grannens klocka har gått länge. Mäts med en låtsad nybörjare (AdvicePlayer); `sim.cli -- nyborjare` gör det med hundratals matcher.
/// Här är matcherna få, så gränserna ligger under målet med ungefär vad slumpen kan göra.
/// </summary>
public class NewcomerTests(ITestOutputHelper output)
{
    private static readonly string Advice = TestData.Read("radgivare.json");

    private sealed record Result(bool Won, bool HeldThicket, int TheirClock);

    private static Result Play(MapDef map, int index, Difficulty level)
    {
        var data = TestData.Game;
        var ours = index % 2 == 0 ? Faction.Torpet : Faction.Storgarden;
        byte me = (byte)(index / 2 % 2), other = (byte)(1 - me);
        var player = new PlayerSetup(ours, false);
        var foe = new PlayerSetup(ours == Faction.Torpet ? Faction.Storgarden : Faction.Torpet, true, null, level);
        var s = GameState.NewMatch(MatchSetup.OnMap((ulong)(400_000 + index), map, data, me == 0 ? player : foe, me == 0 ? foe : player));
        var newcomer = new AdvicePlayer(data, Advice, ours, me);
        int theirClock = -1;
        while (s.Winner < 0 && s.TickCount < 120 * 60 * GameState.TicksPerSecond)
        {
            s.Tick(newcomer.Next(s));
            if (theirClock < 0 && s.ThicketHolder == me) theirClock = s.Players[other].ThicketTicks;
        }
        return new Result(s.Winner == me, theirClock >= 0, theirClock);
    }

    [Fact]
    public void OnThePhoneAdviceLeavesTheMapAloneForAWhile()
    {
        var data = TestData.Game;
        var s = GameState.NewMatch(MatchSetup.OnMap(400_000, TestData.Map("grannarna"), data, new PlayerSetup(Faction.Torpet, false), new PlayerSetup(Faction.Storgarden, true, null, Difficulty.Easy)));
        var newcomer = new AdvicePlayer(data, Advice, Faction.Torpet, 0) { Breath = Advisor.PhoneBreath };
        while (s.TickCount < 15 * 60 * GameState.TicksPerSecond) s.Tick(newcomer.Next(s));
        Assert.True(newcomer.Heard.Count > 8, $"bara {newcomer.Heard.Count} råd");
        foreach (var (last, next) in newcomer.Heard.Zip(newcomer.Heard.Skip(1)))
            if (next.Warning is null) Assert.True(next.Tick - last.Tick >= Advisor.ReadingTicks(last.Text) + Advisor.PhoneBreath, $"\"{next.Text}\" kom {(next.Tick - last.Tick) / 10} sekunder efter \"{last.Text}\"");
    }

    /// <summary>När man bara ser det man ser säger rådgivaren att en vedtrave med vedkastare ska stå vid landsvägen, och den som gör det får den dit, bemannad.</summary>
    [Fact]
    public void TheOneWhoFollowsTheAdviceGetsALookoutByTheRoad()
    {
        var data = TestData.Game;
        var s = GameState.NewMatch(MatchSetup.OnMap(400_000, TestData.Map("grannarna"), data, new PlayerSetup(Faction.Torpet, false), new PlayerSetup(Faction.Storgarden, true, null, Difficulty.Easy)) with { Sight = SightRule.Seen });
        var newcomer = new AdvicePlayer(data, Advice, Faction.Torpet, 0, sight: SightRule.Seen);
        Building? Lookout() => s.Buildings.FirstOrDefault(b => b.Owner == 0 && b.Def.Id == "vedtraven" && b.Stage == BuildingStage.Done);
        while (Lookout() is null && s.TickCount < 60 * 60 * GameState.TicksPerSecond) s.Tick(newcomer.Next(s));
        Assert.Single(newcomer.Heard, r => r.Text.Contains("vedtrave"));
        var at = Lookout()!.Origin;
        output.WriteLine($"Klar på {at} efter {s.TickCount / 600} minuter");
        int home = s.HomeOf(0)!.Entrance.X, theirs = s.HomeOf(1)!.Entrance.X;
        Assert.InRange(at.X, (home + theirs) / 2 - 8, (home + theirs) / 2 + 8);
        Assert.Contains(Enumerable.Range(-3, 7), dy => s.Map.TerrainAt(new TilePoint(at.X, at.Y + dy)) == Terrain.Road);
        int built = s.TickCount;
        while (!Lookout()!.HasWorker && s.TickCount < built + 10 * 60 * GameState.TicksPerSecond) s.Tick(newcomer.Next(s));
        output.WriteLine($"Bemannad {(s.TickCount - built) / 10} sekunder senare");
        Assert.Equal(data.Sight!.Of(Lookout()!.Def), s.SightOf(Lookout()!));
    }

    [Theory]
    [InlineData(Difficulty.Normal, 25)]
    [InlineData(Difficulty.Easy, 55)]
    public void TheOneWhoFollowsTheAdviceCanWin(Difficulty level, int least)
    {
        var maps = new[] { "grannarna", "slatten", "myrbacken", "skogstjarnen" }.Select(TestData.Map).ToArray();
        const int perMap = 12;
        var results = new Result[maps.Length * perMap];
        Parallel.For(0, results.Length, i => results[i] = Play(maps[i / perMap], i % perMap, level));
        int percent = 100 * results.Count(r => r.Won) / results.Length;
        var clocks = results.Where(r => r.HeldThicket).Select(r => r.TheirClock / (60 * GameState.TicksPerSecond)).Order().ToList();
        output.WriteLine($"{level}: vann {percent} % av {results.Length}, höll snåret i {clocks.Count}, grannens klocka då i mitten {clocks[clocks.Count / 2]} minuter");
        Assert.True(percent >= least, $"den som följer råden vann {percent} % mot {level}, minst {least} väntat");
        Assert.True(clocks.Count >= results.Length * 9 / 10, $"kom till snåret i {clocks.Count} av {results.Length} matcher");
        Assert.InRange(clocks[clocks.Count / 2], 0, 2);
    }
}
