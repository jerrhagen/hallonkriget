using Hallonkriget.Sim.Ai;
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
