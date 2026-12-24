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

    /// <summary>
    /// Två matcher där bara den ena går att vinna vid snåret, eller där snåret ligger på olika platser, är inte samma match.
    /// Jämförelsen såg dem som samma, och pekade då på första ticket där en soldat gick till snåret som om spelen hade gått isär.
    /// </summary>
    [Fact]
    public void AMatchWithoutTheThicketIsAnotherMatch()
    {
        var map = TestData.Map("grannarna");
        Assert.NotNull(map.Thicket);
        var setup = MatchSetup.OnMap(7, map, TestData.Game, (Faction.Torpet, false), (Faction.Storgarden, false));
        var usual = Record(setup, 200);
        Assert.NotNull(ReplayComparison.Compare(usual, Record(setup with { Victory = VictoryRule.StoresOnly }, 200), TestData.Game).DifferentMatch);

        var moved = map with { Thicket = map.Thicket!.Value with { X0 = map.Thicket.Value.X0 + 1 } };
        Assert.NotNull(ReplayComparison.Compare(usual, Record(setup with { Map = moved }, 200), TestData.Game).DifferentMatch);
        Assert.Null(ReplayComparison.Compare(usual, Record(setup, 200), TestData.Game).DifferentMatch);
    }
}
