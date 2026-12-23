using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Replay;

namespace Hallonkriget.Sim.Tests.Replay;

/// <summary>Avvikelsesökningen i kanterna: uppdrag, och två matcher som bara skiljer sig i hur de började.</summary>
public class ReplayComparisonEdgeTests
{
    private static Sim.Replay.Replay Record(MatchSetup setup, int ticks)
    {
        var state = GameState.NewMatch(setup);
        var replay = Sim.Replay.Replay.For(setup);
        for (int t = 0; t < ticks; t++)
        {
            replay.Record(t, Array.Empty<Command>());
            state.Tick(Array.Empty<Command>());
            replay.AfterTick(state);
        }
        return replay;
    }

    /// <summary>
    /// Ett uppdrags repris har uppdragets kontrollsumma i sig, inte speldatans. Jämförelsen frågade efter speldatans, så två
    /// repriser av ett uppdrag spelades aldrig upp: "speldatan här är en annan", fast den var densamma.
    /// </summary>
    [Fact]
    public void TwoReplaysOfAMissionArePlayed()
    {
        var mission = TestData.Game.Campaign.Missions[0];
        var c = ReplayComparison.Compare(Record(MatchSetup.ForMission(mission, TestData.Game), 300), Record(MatchSetup.ForMission(mission, TestData.Game), 300), TestData.Game);
        Assert.Null(c.DifferentMatch);
        Assert.True(c.Played);
        Assert.Equal(-1, c.FirstDifference);
        Assert.Equal(-1, c.FirstWrongInA);
    }

    /// <summary>En vanlig start och en snabbstart är inte samma match, fast fröet, kartan och spelarna är lika.</summary>
    [Fact]
    public void AQuickStartIsAnotherMatch()
    {
        var setup = MatchSetup.OnMap(7, TestData.Map("grannarna"), TestData.Game, (Faction.Torpet, false), (Faction.Storgarden, false));
        var c = ReplayComparison.Compare(Record(setup, 200), Record(setup with { Start = MatchStart.Quick }, 200), TestData.Game);
        Assert.NotNull(c.DifferentMatch);
    }
}
