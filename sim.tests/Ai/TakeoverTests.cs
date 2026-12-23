using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Map;

namespace Hallonkriget.Sim.Tests.Ai;

/// <summary>Datorn tar över en människas gård mitt i matchen (multiplayer, när någon tappat kontakten för gott).</summary>
public class TakeoverTests
{
    private static readonly Command[] None = Array.Empty<Command>();

    private static GameState Match() => GameState.NewMatch(MatchSetup.OnMap(11, TestData.Map("grannarna"), TestData.Game,
        (Faction.Torpet, false), (Faction.Storgarden, false)));

    private static void Run(GameState s, int ticks)
    {
        for (int i = 0; i < ticks; i++) s.Tick(None);
    }

    private static Command Takeover(GameState s, byte player, Difficulty d = Difficulty.Normal) =>
        new(s.TickCount, player, CommandType.ComputerTakeover, (int)d);

    [Fact]
    public void TheComputerKeepsBuildingTheFarm()
    {
        var s = Match();
        Run(s, 600);
        int given = s.Buildings.Count(b => b.Owner == 0);
        Assert.Equal(given, s.Buildings.Count(b => b.Owner == 1));
        s.Tick(new[] { Takeover(s, 1, Difficulty.Hard) });

        Assert.True(s.Players[1].IsComputer);
        Assert.Equal(Difficulty.Hard, s.Players[1].Difficulty);
        Assert.False(s.Players[0].IsComputer);
        Run(s, 10 * 600);
        Assert.True(s.Buildings.Count(b => b.Owner == 1 && b.Stage == BuildingStage.Done) > given + 2);
        Assert.Equal(given, s.Buildings.Count(b => b.Owner == 0));
    }

    /// <summary>Det spelaren hann bygga räknas av mot byggordningen, så att datorn inte bygger det en gång till.</summary>
    [Fact]
    public void HousesThatAlreadyStandAreNotBuiltAgain()
    {
        var s = Match();
        var first = TestData.Game.Computer!.Steps[0];
        var def = TestData.Game.Buildings[first.Building];
        var home = s.Buildings.First(b => b.Owner == 1);
        int given = s.Buildings.Count(b => b.Owner == 1);
        var spot = s.FindSpot(1, def, home)!.Value;
        s.Tick(new[] { new Command(0, 1, CommandType.PlaceBuilding, def.Index, spot.X, spot.Y) });
        Assert.Equal(1, s.Buildings.Count(b => b.Owner == 1 && b.Def == def));

        s.Tick(new[] { Takeover(s, 1) });
        while (s.Buildings.Count(b => b.Owner == 1) < given + 2) Run(s, 10);
        var second = s.Buildings.Last(b => b.Owner == 1);
        Assert.Equal(TestData.Game.Computer!.Steps[1].Building, second.Def.Index);
        Assert.Equal(2, s.Computer(1)!.NextStep);
    }

    [Fact]
    public void TakeoverIsDeterministicAndPartOfTheHash()
    {
        var a = Match();
        var b = Match();
        var c = Match();
        foreach (var s in new[] { a, b, c }) Run(s, 100);
        a.Tick(new[] { Takeover(a, 0) });
        b.Tick(new[] { Takeover(b, 0) });
        c.Tick(None);
        Assert.Equal(a.Hash(), b.Hash());
        Assert.NotEqual(a.Hash(), c.Hash());
        Run(a, 3000);
        Run(b, 3000);
        Assert.Equal(a.Hash(), b.Hash());
    }

    [Fact]
    public void AComputerIsNotTakenOverAgain()
    {
        var s = Match();
        s.Tick(new[] { Takeover(s, 0) });
        var ai = s.Computer(0);
        s.Tick(new[] { Takeover(s, 0, Difficulty.Easy) });
        Assert.Same(ai, s.Computer(0));
        Assert.Equal(Difficulty.Normal, s.Players[0].Difficulty);
    }
}
