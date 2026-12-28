using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Events;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Sim.Tests.Military;

/// <summary>
/// Hur lång tid det tar att ta ett hus (F55, docs/forslag/att-ta-hus.md): en minut, också ett förråd, lika länge hur många som än
/// står vid dörren. Ägaren tar tillbaka det på tjugo sekunder, och djuren skrämmer ut folket lika fort som förut.
/// </summary>
public class CaptureTests
{
    private const int Second = GameState.TicksPerSecond;

    private static Farm Attacked(string house, int men, out Building target)
    {
        var farm = new Farm(start: new TilePoint(5, 5));
        target = house == "stugan" ? farm.Home : farm.PlaceDone(house, 18, 14);
        var squad = Enumerable.Range(0, men).Select(i => farm.State.SpawnSoldier(1, farm.Data.Unit("hogaffelgardet"), new TilePoint(28 + i, 22))).ToList();
        farm.Run(2);
        // Gubben försvarar det han står bredvid, så han får vara någon annanstans.
        foreach (var hero in farm.State.People.Where(p => p.Owner == 0 && p.Role == PersonRole.Soldier)) farm.Command(CommandType.MoveGroup, hero.Group, 3, 27);
        farm.Run(300);
        farm.Command(CommandType.AttackBuilding, squad[0].Group, target.Id, player: 1);
        return farm;
    }

    /// <summary>Från den första foten vid dörren till att huset är taget, i tick.</summary>
    private static int TimeToTake(Farm farm, Building b)
    {
        int started = -1;
        for (int i = 0; i < 6000; i++)
        {
            farm.Run(1);
            foreach (var e in farm.State.Events)
            {
                if (e.Building != b.Id) continue;
                if (e.Kind == GameEventKind.CaptureStarted) started = farm.State.TickCount;
                if (e.Kind == GameEventKind.Taken) return farm.State.TickCount - started;
            }
        }
        throw new Xunit.Sdk.XunitException($"{b.Def.Id} blev aldrig taget");
    }

    [Fact]
    public void TheTimesAreInTheData()
    {
        var rules = TestData.Game.Combat;
        Assert.Equal(60 * Second, rules.CaptureTicks);
        Assert.True(rules.CaptureTicks == rules.StoreCaptureTicks, "handboken och CHANGELOG säger en tid för alla hus: skriv om dem om förråden får en egen");
        Assert.Equal(20 * Second, rules.RetakeTicks);
        Assert.Equal(20 * Second, rules.ChaseOutTicks);
    }

    /// <summary>Den första sekunden vid dörren räknas, så det går en sekund mindre än regeln säger från händelsen till händelsen.</summary>
    [Theory]
    [InlineData("kvarnen", 1)]
    [InlineData("kvarnen", 6)]
    [InlineData("boden", 1)]
    [InlineData("boden", 6)]
    [InlineData("stugan", 3)]
    public void ItTakesAsLongHoweverManyStandAtTheDoor(string house, int men)
    {
        var farm = Attacked(house, men, out var target);
        var rules = farm.Data.Combat;
        int expected = target.Def.IsStorage ? rules.StoreCaptureTicks : rules.CaptureTicks;
        Assert.Equal(expected, farm.State.TicksToTake(target));
        Assert.Equal(expected - Second, TimeToTake(farm, target));
    }

    [Theory]
    [InlineData("kvarnen")]
    [InlineData("boden")]
    public void TheOwnerTakesItBackInTwentySeconds(string house)
    {
        var farm = new Farm(start: new TilePoint(5, 5));
        var target = farm.PlaceDone(house, 22, 18);
        farm.Run(20);
        target.Plunder(1);
        Assert.Equal(20 * Second, farm.State.TicksToTake(target));
        farm.State.SpawnSoldier(0, farm.Data.Unit("rafsbrigaden"), target.Entrance);
        int ticks = farm.RunUntil(() => !target.IsTaken, 600, "taget tillbaka");
        Assert.InRange(ticks, 19 * Second, 21 * Second);
    }

    /// <summary>En försvarare inom fyra rutor stoppar det, och sedan börjar tiden om.</summary>
    [Fact]
    public void ADefenderWithinFourTilesStopsTheClock()
    {
        var farm = Attacked("kvarnen", 1, out var mill);
        farm.RunUntil(() => mill.CaptureTicks >= 50 * Second, 3000, "femtio sekunder vid dörren");
        farm.State.SpawnSoldier(0, farm.Data.Unit("rafsbrigaden"), new TilePoint(mill.Entrance.X, mill.Entrance.Y + GameState.CaptureRadius));
        farm.Run(Second);
        Assert.Equal(0, mill.CaptureTicks);
        Assert.False(mill.IsTaken);
    }

    /// <summary>Gässen är lika skrämmande som förut: folket går hem efter tjugo sekunder, fast ingen har tagit huset.</summary>
    [Fact]
    public void AnimalsChaseThePeopleOutAsFastAsBefore()
    {
        var farm = new Farm(start: new TilePoint(5, 5));
        var mill = farm.PlaceDone("kvarnen", 22, 18);
        farm.State.SpawnPerson(0, PersonRole.Worker, mill.Entrance, "mjolnare");
        farm.RunUntil(() => mill.HasWorker, 200, "mjölnaren på plats");
        var goose = farm.State.SpawnSoldier(1, farm.Data.Unit("gasskvadronen"), new TilePoint(27, 22));
        farm.Run(2);
        farm.Command(CommandType.AttackBuilding, goose.Group, mill.Id, player: 1);
        farm.RunUntil(() => mill.SiegeTicks > 0, 400, "gåsen vid dörren");
        for (int i = 0; i < 21 * Second; i++)
        {
            farm.Run(1);
            if (farm.State.Events.Any(e => e.Kind == GameEventKind.ChasedOut && e.Building == mill.Id)) return;
        }
        Assert.Fail("mjölnaren är kvar");
    }
}
