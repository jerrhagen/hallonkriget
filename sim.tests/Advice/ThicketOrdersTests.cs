using Hallonkriget.Sim.Advice;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.Military;

namespace Hallonkriget.Sim.Tests.Advice;

/// <summary>Ett högerklick på grannen i hallonsnåret: de går dit och håller platsen, i stället för att jaga hem hen.</summary>
public class ThicketOrdersTests
{
    private static readonly TilePoint Middle = new(44, 19);

    private static GameState Match(VictoryRule victory = VictoryRule.ThicketOrStores) =>
        GameState.NewMatch(MatchSetup.OnMap(3, TestData.Map("grannarna"), TestData.Game, (Faction.Torpet, false), (Faction.Storgarden, false)) with { Victory = victory });

    [Fact]
    public void InTheThicketTheyTakeThePlace()
    {
        var s = Match();
        var own = s.SpawnGroupForTest(0, TestData.Game.Unit("rafsbrigaden"), 4, new TilePoint(30, 19));
        var foe = s.SpawnGroupForTest(1, TestData.Game.Unit("rafsbrigaden"), 4, Middle);
        Assert.True(s.IsAtThicket(s.GroupCenter(foe)));
        Assert.True(ThicketOrders.TakesThePlace(s, own, foe));
    }

    [Fact]
    public void AnywhereElseTheyAttack()
    {
        var s = Match();
        var own = s.SpawnGroupForTest(0, TestData.Game.Unit("rafsbrigaden"), 4, new TilePoint(20, 19));
        var foe = s.SpawnGroupForTest(1, TestData.Game.Unit("rafsbrigaden"), 4, new TilePoint(30, 19));
        Assert.False(ThicketOrders.TakesThePlace(s, own, foe));
    }

    [Fact]
    public void WhereTheThicketDoesNotCountTheyAttack()
    {
        var s = Match(VictoryRule.StoresOnly);
        var own = s.SpawnGroupForTest(0, TestData.Game.Unit("rafsbrigaden"), 4, new TilePoint(30, 19));
        var foe = s.SpawnGroupForTest(1, TestData.Game.Unit("rafsbrigaden"), 4, Middle);
        Assert.False(ThicketOrders.TakesThePlace(s, own, foe));
    }

    [Theory]
    [InlineData("slangbellepojkarna")]
    [InlineData("gubben")]
    public void WhoeverShootsKeepsHisDistance(string unit)
    {
        var s = Match();
        var own = s.SpawnGroupForTest(0, TestData.Game.Unit(unit), 1, new TilePoint(30, 19));
        var foe = s.SpawnGroupForTest(1, TestData.Game.Unit("rafsbrigaden"), 4, Middle);
        Assert.False(ThicketOrders.TakesThePlace(s, own, foe));
    }

    /// <summary>
    /// Grannen springer hem. Den som tog platsen står kvar i snåret, och den som anföll släpper hen efter några rutor och går
    /// tillbaka (GameState.HasFled). Till och med regelversion 28 följde anfallet med hela vägen hem, och snåret stod tomt.
    /// </summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void WhenTheNeighbourRunsTheThicketIsStillOurs(bool taken)
    {
        var s = Match();
        var own = s.SpawnGroupForTest(0, TestData.Game.Unit("rafsbrigaden"), 8, new TilePoint(36, 19));
        var foe = s.SpawnGroupForTest(1, TestData.Game.Unit("hogaffelgardet"), 2, Middle);
        s.Tick(new[] { taken ? new Command(s.TickCount, 0, CommandType.MoveGroup, own.Id, Middle.X, Middle.Y) : new Command(s.TickCount, 0, CommandType.AttackGroup, own.Id, foe.Id) });
        int outside = 0;
        for (int i = 0; i < 600; i++)
        {
            // Ingen ger upp: det är vart de går som provas.
            foreach (var p in s.People) if (p.Unit >= 0) p.Mood = s.MaxMood(p);
            s.Tick(i % 20 == 0 ? new[] { new Command(s.TickCount, 1, CommandType.MoveGroup, foe.Id, 80, 19) } : Array.Empty<Command>());
            outside = Math.Max(outside, s.People.Where(p => own.Members.Contains(p.Id)).Max(p => p.Tile.X) - Middle.X);
        }
        Assert.Equal(0, s.ThicketHolder);
        Assert.InRange(outside, 0, 10);
    }
}
