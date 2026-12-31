using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.Military;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Sim.Tests.Military;

/// <summary>Den som skjuter och får order att gå av en spelare går på en gång, och skjuter igen när den är framme (GameState.GoesAtOnce).</summary>
public class ShooterOrderTests
{
    /// <summary>De som skjuter, och avståndet till fienden: så att den är inom skotthåll men inte intill.</summary>
    public static TheoryData<string, int> Shooters => new() { { "slangbellepojkarna", 5 }, { "honschocktruppen", 3 }, { "hoskrindan", 5 }, { "vedkatapulten", 6 } };

    private static readonly TilePoint Start = new(28, 20);

    private static Person Stand(Farm farm, byte owner, string unit, TilePoint at, bool still = false)
    {
        var u = farm.Data.Unit(unit);
        var g = farm.State.NewGroupForTest(owner, u, at, owner == 0 ? 2 : 6, 1);
        if (still) g.StillUntil = 100_000;
        return farm.State.SpawnSoldierIn(g, u);
    }

    /// <summary>En som skjuter på en fiende som står still på avståndet.</summary>
    private static (Farm Farm, Person Ours, Person Theirs) Shooting(string unit, int away)
    {
        var farm = new Farm(width: 60, height: 40);
        var a = Stand(farm, 0, unit, Start);
        var b = Stand(farm, 1, "hogaffelgardet", new TilePoint(Start.X + away, Start.Y), still: true);
        b.Mood = 90;
        farm.RunUntil(() => a.Foe == b.Id && a.CombatTicks > 0, 100, "skjuter");
        Assert.Equal(Start, a.Tile);
        return (farm, a, b);
    }

    private static void Go(Farm farm, Person p, int x, int y) => farm.Command(CommandType.MoveGroup, p.Group, x, y);

    [Theory, MemberData(nameof(Shooters))]
    public void TheyGoAtOnceAndDoNotShootOnTheWay(string unit, int away)
    {
        var (farm, a, _) = Shooting(unit, away);
        Go(farm, a, 12, 20);
        Assert.Equal(-1, a.Foe);
        farm.Run(3);
        Assert.NotEqual(Start, a.Tile);
        int shots = a.Shots;
        farm.RunUntil(() => a.Tile == new TilePoint(12, 20) && a.StepProgress >= a.StepTotal, 600, "framme");
        Assert.Equal(shots, a.Shots);
    }

    /// <summary>Slutar vägen inom skotthåll börjar de skjuta igen där.</summary>
    [Theory, MemberData(nameof(Shooters))]
    public void TheyShootAgainWhenTheyAreThere(string unit, int away)
    {
        var (farm, a, b) = Shooting(unit, away);
        Go(farm, a, Start.X, Start.Y - 3);
        farm.RunUntil(() => a.Tile == new TilePoint(Start.X, Start.Y - 3) && a.StepProgress >= a.StepTotal, 200, "framme");
        farm.RunUntil(() => a.Foe == b.Id, 10, "siktar igen");
        int shots = a.Shots;
        farm.RunUntil(() => a.Shots < shots, 200, "skjuter igen");
    }

    /// <summary>Den som är framme först väntar inte med att skjuta tills de andra också är det.</summary>
    [Fact]
    public void TheFirstOneThereDoesNotWaitForTheOthers()
    {
        var farm = new Farm(width: 60, height: 40);
        var first = Stand(farm, 0, "slangbellepojkarna", Start);
        var g = farm.State.Groups[first.Group];
        var last = farm.State.SpawnSoldierIn(g, farm.Data.Unit("slangbellepojkarna"));
        (last.Tile, last.From) = (new TilePoint(4, 20), new TilePoint(4, 20));
        var b = Stand(farm, 1, "hogaffelgardet", new TilePoint(Start.X + 5, Start.Y), still: true);
        farm.Run(2);
        Go(farm, first, Start.X, Start.Y - 1);
        farm.RunUntil(() => first.Foe == b.Id, 100, "den första siktar");
        Assert.Equal(GroupOrder.Move, g.Order);
        Assert.True(GameState.Chebyshev(last.Tile, first.Tile) > 10, "den andra är kvar långt bort");
    }

    /// <summary>Står någon intill är de låsta som alla andra. Vedkatapulten når ingen som står så nära och går.</summary>
    [Theory]
    [InlineData("slangbellepojkarna", true)]
    [InlineData("honschocktruppen", true)]
    [InlineData("hoskrindan", true)]
    [InlineData("vedkatapulten", false)]
    public void SomeoneBesideThemHoldsThem(string unit, bool stays)
    {
        var farm = new Farm(width: 60, height: 40);
        // Den som inte har någon order backar själv undan för att få plats att skjuta, så den hålls stilla tills ordern kommer.
        var a = Stand(farm, 0, unit, Start, still: true);
        var b = Stand(farm, 1, "hogaffelgardet", new TilePoint(Start.X + 1, Start.Y), still: true);
        farm.Run(6);
        farm.State.Groups[a.Group].StillUntil = 0;
        Assert.Equal(stays, farm.State.IsLocked(a));
        Go(farm, a, 12, 20);
        farm.Run(20);
        Assert.Equal(stays, a.Tile == Start);
        if (stays) Assert.Equal(b.Id, a.Foe);
    }

    /// <summary>Upphunnen på vägen: då stannar de och slåss, i stället för att gå med någon i ryggen.</summary>
    [Fact]
    public void TheOneWhoIsCaughtOnTheWayStops()
    {
        var (farm, a, _) = Shooting("slangbellepojkarna", 5);
        Go(farm, a, 8, 20);
        farm.Run(20);
        var c = Stand(farm, 1, "hogaffelgardet", new TilePoint(a.Tile.X - 2, a.Tile.Y), still: true);
        farm.RunUntil(() => a.Foe == c.Id && GameState.Chebyshev(a.Tile, c.Tile) == 1, 40, "stannar för den som står intill");
        var at = a.Tile;
        farm.Run(10);
        Assert.Equal(at, a.Tile);
    }

    /// <summary>En order att anfalla eller att stå still gäller i stället, och då skjuter de.</summary>
    [Theory]
    [InlineData(CommandType.AttackGroup)]
    [InlineData(CommandType.HaltGroup)]
    public void ANewOrderEndsIt(CommandType order)
    {
        var (farm, a, b) = Shooting("slangbellepojkarna", 4);
        Go(farm, a, 8, 20);
        farm.Run(6);
        Assert.Equal(-1, a.Foe);
        farm.Command(order, a.Group, order == CommandType.AttackGroup ? b.Group : 0);
        farm.RunUntil(() => a.Foe == b.Id, 60, "siktar igen");
        int shots = a.Shots;
        farm.RunUntil(() => a.Shots < shots, 200, "skjuter igen");
    }

    /// <summary>Den halva som delas av på vägen fortsätter gå. Delas de där de står är det ingen order att gå.</summary>
    [Fact]
    public void BothHalvesGoOn()
    {
        var farm = new Farm(width: 60, height: 40);
        var first = Stand(farm, 0, "slangbellepojkarna", Start);
        var g = farm.State.Groups[first.Group];
        for (int i = 0; i < 3; i++) farm.State.SpawnSoldierIn(g, farm.Data.Unit("slangbellepojkarna"));
        Stand(farm, 1, "hogaffelgardet", new TilePoint(Start.X + 4, Start.Y), still: true);
        farm.Run(6);
        Go(farm, first, 8, 20);
        farm.Command(CommandType.SplitGroup, g.Id);
        var other = farm.State.Groups[^1];
        Assert.Equal((2, 2), (g.Members.Count, other.Members.Count));
        Assert.True(g.AtOnce && other.AtOnce);
        Go(farm, first, 10, 20);
        farm.Command(CommandType.HaltGroup, g.Id);
        farm.Command(CommandType.SplitGroup, g.Id);
        Assert.False(farm.State.Groups[^1].AtOnce);
    }
}
