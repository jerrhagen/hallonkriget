using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Replay;

namespace Hallonkriget.Sim.Tests.Replay;

/// <summary>Avvikelsesökningen (implementationsplanen, Tester): verktyget hittar ett planterat fel.</summary>
public class ReplayComparisonTests
{
    /// <summary>Två människor på grannarna med ett manus. Kan ändra manuset, eller tillståndet efter ett tick.</summary>
    private static Sim.Replay.Replay Record(int ticks, ulong seed = 7, Action<int, List<Command>>? script = null, Action<GameState>? after = null)
    {
        var map = TestData.Map("grannarna");
        var setup = MatchSetup.OnMap(seed, map, TestData.Game, (Faction.Torpet, false), (Faction.Storgarden, false));
        var state = GameState.NewMatch(setup);
        var replay = new Sim.Replay.Replay(seed, map, setup.Players, TestData.Game.Fingerprint) { Interval = 10 };
        for (int t = 0; t < ticks; t++)
        {
            var commands = new List<Command>();
            if (t % 50 == 0) commands.Add(new Command(t, (byte)(t / 50 % 2), CommandType.PlanPath, 20 + t / 50, 30));
            script?.Invoke(t, commands);
            replay.Record(t, commands);
            state.Tick(commands);
            after?.Invoke(state);
            replay.AfterTick(state);
        }
        return replay;
    }

    [Fact]
    public void EqualReplaysHaveNoDifference()
    {
        var c = ReplayComparison.Compare(Record(600), Record(700), TestData.Game);
        Assert.Null(c.DifferentMatch);
        Assert.True(c.Played);
        Assert.Equal(600, c.ComparedTicks);
        Assert.Equal(-1, c.FirstDifference);
        Assert.Equal(-1, c.FirstWrongInA);
        Assert.Equal(-1, c.FirstWrongInB);
    }

    [Fact]
    public void AnErrorInOneComputersStateIsFoundAndAttributed()
    {
        var bad = Record(1000, after: s => { if (s.TickCount == 433) s.Rng.NextULong(); });
        var c = ReplayComparison.Compare(Record(1000), bad, TestData.Game);
        Assert.Equal(-1, c.FirstCommandTick);
        Assert.Equal(440, c.FirstChecksumTick);
        Assert.Equal(430, c.LastEqualChecksumTick);
        Assert.Equal(-1, c.FirstWrongInA);
        Assert.Equal(440, c.FirstWrongInB);
        Assert.Equal(440, c.FirstDifference);
    }

    [Fact]
    public void ALostCommandIsFoundAtItsTick()
    {
        var bad = Record(1000, script: (t, commands) => { if (t == 600) commands.Clear(); });
        var c = ReplayComparison.Compare(Record(1000), bad, TestData.Game);
        Assert.Equal(600, c.FirstCommandTick);
        Assert.Equal(601, c.FirstStateTick);
        Assert.Equal(610, c.FirstChecksumTick);
        Assert.Equal(600, c.FirstDifference);
    }

    [Fact]
    public void OrderBetweenPlayersInATickIsNotADifference()
    {
        static void Both(int t, List<Command> list, bool swap)
        {
            if (t != 60) return;
            var a = new Command(t, 0, CommandType.PlanPath, 25, 35);
            var b = new Command(t, 1, CommandType.PlanPath, 70, 35);
            list.AddRange(swap ? new[] { b, a } : new[] { a, b });
        }
        var c = ReplayComparison.Compare(Record(200, script: (t, l) => Both(t, l, false)), Record(200, script: (t, l) => Both(t, l, true)), TestData.Game);
        Assert.Equal(-1, c.FirstDifference);
    }

    [Fact]
    public void ReplaysOfDifferentMatchesAreNotCompared()
    {
        Assert.Equal("olika frö", ReplayComparison.Compare(Record(10), Record(10, seed: 8), TestData.Game).DifferentMatch);
    }
}
