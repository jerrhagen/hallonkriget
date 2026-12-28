using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.Military;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Sim.Tests.Military;

/// <summary>Seger och anfall när fler än två gårdar är med.</summary>
public class ManyPlayersTests
{
    private static readonly Command[] None = Array.Empty<Command>();

    /// <summary>Tre gårdar på rad: spelare 0 längst till vänster, 1 i mitten och 2 längst bort.</summary>
    private static GameState ThreeFarms(bool computer = false) => GameState.NewMatch(new MatchSetup(5, 90, 30, new[]
    {
        new PlayerSetup(Faction.Torpet, computer, new TilePoint(5, 12)),
        new PlayerSetup(Faction.Storgarden, false, new TilePoint(35, 12)),
        new PlayerSetup(Faction.Torpet, false, new TilePoint(75, 12)),
    }, TestData.Game));

    private static Building HomeOf(GameState s, int player) => s.Buildings.First(b => b.Owner == player);

    private static int Squad(GameState s, byte owner, int count, int x, int y)
    {
        var unit = s.Data.Unit("hogaffelgardet");
        var men = Enumerable.Range(0, count).Select(i => s.SpawnSoldier(owner, unit, new TilePoint(x + i % 5, y + i / 5))).ToList();
        for (int i = 0; i < 2; i++) s.Tick(None);
        return men[0].Group;
    }

    private static void Give(GameState s, byte player, CommandType type, int a = 0, int b = 0, int c = 0) =>
        s.Tick(new[] { new Command(s.TickCount, player, type, a, b, c) });

    private static void RunUntil(GameState s, Func<bool> done, int max, string what)
    {
        for (int i = 0; i < max && !done(); i++) s.Tick(None);
        Assert.True(done(), $"Efter {max} tick: inte {what}");
    }

    [Fact]
    public void TheLastOneLeftWins()
    {
        var s = ThreeFarms();
        int army = Squad(s, 2, 10, 48, 20);
        Give(s, 2, CommandType.AttackBuilding, army, HomeOf(s, 1).Id);
        RunUntil(s, () => s.Players[1].Defeated, 6000, "spelare 1 är ute");
        Assert.Equal(-1, s.Winner);
        Assert.False(s.Players[0].Defeated);

        Give(s, 2, CommandType.AttackBuilding, army, HomeOf(s, 0).Id);
        RunUntil(s, () => s.Winner >= 0, 6000, "någon har vunnit");
        Assert.Equal(2, s.Winner);
        Assert.True(s.Players[0].Defeated);
    }

    [Fact]
    public void TheOneWhoIsOutGivesNoMoreOrders()
    {
        var s = ThreeFarms();
        int army = Squad(s, 2, 10, 48, 20);
        Give(s, 2, CommandType.AttackBuilding, army, HomeOf(s, 1).Id);
        RunUntil(s, () => s.Players[1].Defeated, 6000, "spelare 1 är ute");
        int count = s.Buildings.Count;
        Give(s, 1, CommandType.PlaceBuilding, s.Data.Building("vedboden").Index, 40, 5);
        Assert.Equal(count, s.Buildings.Count);
        Give(s, 0, CommandType.PlaceBuilding, s.Data.Building("vedboden").Index, 12, 5);
        Assert.Equal(count + 1, s.Buildings.Count);
        // Datorn får ta över platsen, annars väntar ett nätspel på den som har gått.
        Give(s, 1, CommandType.ComputerTakeover, (int)Difficulty.Normal);
        Assert.True(s.Players[1].IsComputer);
    }

    [Fact]
    public void AGroupStopsWhenSomeoneElseHasTakenTheBuilding()
    {
        var s = ThreeFarms();
        int army = Squad(s, 0, 5, 12, 20);
        Give(s, 0, CommandType.AttackBuilding, army, HomeOf(s, 1).Id);
        Assert.Equal(GroupOrder.AttackBuilding, s.Groups[army].Order);
        HomeOf(s, 1).Plunder(2);
        s.Tick(None);
        Assert.Equal(GroupOrder.Idle, s.Groups[army].Order);
    }

    [Theory]
    [InlineData(false, 1)] // grannen är närmast
    [InlineData(true, 2)]  // grannens stuga är redan tagen av den tredje
    public void TheComputerGoesForTheNearestEnemyLeft(bool taken, int expected)
    {
        var s = ThreeFarms(computer: true);
        for (int i = 0; i < 4; i++) Squad(s, 0, 10, 10, 18 + 2 * i);
        HomeOf(s, 0).CompleteAtOnce(new[] { new GoodAmount(s.Data.GoodIndex("kaffe"), 10) });
        Group? attacking = null;
        for (int t = 0; t < 45 * 600 && attacking is null; t++)
        {
            // Gubben tar annars tillbaka sin stuga efter en stund.
            if (taken && !HomeOf(s, 1).IsTaken) HomeOf(s, 1).Plunder(2);
            // De ska inte hinna bli hungriga medan datorn väntar på rätt läge.
            if (t % 100 == 0) foreach (var p in s.People) if (p.Role == PersonRole.Soldier) p.Mood = s.MaxMood(p);
            s.Tick(None);
            attacking = s.Groups.FirstOrDefault(g => g.Owner == 0 && !g.IsEmpty && g.Order == GroupOrder.AttackBuilding);
        }
        Assert.NotNull(attacking);
        Assert.Equal(expected, s.Buildings[attacking!.Target].Owner);
    }

    /// <summary>Den som kommer till en dörr där en annan nyss stod får börja om på tiden.</summary>
    [Fact]
    public void ANewAttackerStartsOverAtTheDoor()
    {
        var s = ThreeFarms();
        var home = HomeOf(s, 1);
        int army = Squad(s, 2, 10, 48, 20);
        Give(s, 2, CommandType.AttackBuilding, army, home.Id);
        RunUntil(s, () => home.CaptureBy == 2, 3000, "framme vid dörren");
        // Som om spelare 0 nyss stod där och nästan var klar.
        home.CaptureBy = 0;
        home.CaptureTicks = s.TicksToTake(home) - GameState.TicksPerSecond;
        for (int i = 0; i < 3 * GameState.TicksPerSecond; i++) s.Tick(None);
        Assert.False(home.IsTaken, "den nya tog huset på den förras tid");
        RunUntil(s, () => home.IsTaken, s.TicksToTake(home) + 10 * GameState.TicksPerSecond, "taget");
        Assert.Equal(2, home.TakenBy);
    }

    /// <summary>Faller de sista gårdarna i samma sekund vinner den som har tagit flest hus. Annars tar matchen aldrig slut.</summary>
    [Fact]
    public void SomeoneWinsWhenTheLastTwoFallTogether()
    {
        var s = ThreeFarms();
        foreach (var p in s.People) p.Role = PersonRole.Worker;
        s.Players[2].BuildingsTaken = 3;
        foreach (var b in s.Buildings) b.Plunder((byte)((b.Owner + 1) % 3));
        for (int i = 0; i < 2 * GameState.TicksPerSecond; i++) s.Tick(None);
        Assert.All(s.Players, p => Assert.True(p.Defeated));
        Assert.Equal(2, s.Winner);
    }
}
