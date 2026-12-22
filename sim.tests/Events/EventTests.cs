using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Events;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Sim.Tests.Events;

/// <summary>Händelserna till vyn och ljudet: rätt slag, med rätt vem och var.</summary>
public class EventTests
{
    private static Person Soldier(Farm farm, byte owner, string unit, int x, int y)
    {
        var p = farm.State.SpawnSoldier(owner, farm.Data.Unit(unit), new TilePoint(x, y));
        p.MoodTimer = 100_000;
        return p;
    }

    /// <summary>Kör och samlar händelserna tills villkoret gäller.</summary>
    private static List<GameEvent> Collect(Farm farm, int ticks, Func<List<GameEvent>, bool>? until = null)
    {
        var list = new List<GameEvent>();
        for (int i = 0; i < ticks && until?.Invoke(list) != true; i++)
        {
            farm.Run(1);
            list.AddRange(farm.State.Events);
        }
        return list;
    }

    [Fact]
    public void AStrikeTellsWhoHitWhom()
    {
        var farm = new Farm();
        var a = Soldier(farm, 0, "rafsbrigaden", 10, 10);
        var b = Soldier(farm, 1, "rafsbrigaden", 11, 10);
        int before = b.Mood;
        var hits = Collect(farm, 30).Where(e => e.Kind == GameEventKind.Strike).ToList();
        Assert.Contains(hits, e => e.Person == a.Id && e.Target == b.Id && e.Player == 0 && e.At == b.Tile);
        Assert.Contains(hits, e => e.Person == b.Id && e.Target == a.Id);
        Assert.True(b.Mood < before);
    }

    [Fact]
    public void EveryShotSaysWhereItLandedAndWhomItHit()
    {
        var farm = new Farm();
        var boy = Soldier(farm, 0, "slangbellepojkarna", 10, 10);
        var foe = Soldier(farm, 1, "traktorn", 14, 10);
        foe.Mood = 100_000;
        foe.Fuel = 0;
        int hits = 0, misses = 0;
        for (int i = 0; i < 220; i++)
        {
            int before = foe.Mood, shots = boy.Shots;
            farm.Run(1);
            var shot = farm.State.Events.Where(e => e.Kind == GameEventKind.Shot).ToList();
            Assert.Equal(shots - boy.Shots, shot.Count);
            foreach (var e in shot)
            {
                Assert.Equal(boy.Id, e.Person);
                Assert.True(GameState.Chebyshev(e.At, foe.Tile) <= 1);
                Assert.Equal(foe.Mood < before, e.Target == foe.Id);
                if (e.Target >= 0) hits++;
                else misses++;
            }
        }
        Assert.True(hits > 0 && hits + misses == 10, $"{hits} träffar, {misses} bom");
    }

    [Fact]
    public void WallsAreStruckAndTheDogBites()
    {
        var farm = new Farm();
        var wall = farm.PlaceDone("gardsgard", 11, 10);
        var tractor = Soldier(farm, 1, "traktorn", 12, 10);
        tractor.Fuel = 10_000;
        var events = Collect(farm, 60);
        Assert.Contains(events, e => e.Kind == GameEventKind.Strike && e.Person == tractor.Id && e.Building == wall.Id && e.Target < 0);

        var kennel = farm.PlaceDone("hundkojan", 25, 20);
        var rake = Soldier(farm, 1, "rafsbrigaden", 26, 20);
        events = Collect(farm, 60);
        Assert.Contains(events, e => e.Kind == GameEventKind.HouseStrike && e.Building == kennel.Id && e.Target == rake.Id && e.Player == 0);
    }

    [Fact]
    public void TheTrapAndGivingUp()
    {
        // Långt från stugan, så att gubben inte hinner före fällan.
        var farm = new Farm(start: new TilePoint(5, 5));
        farm.Command(CommandType.PlaceTrap, 30, 24);
        farm.RunUntil(() => farm.State.Traps.Single().Armed, 2000, "fällan är gillrad");
        foreach (var p in farm.State.People) p.Inside = true; // hantlangaren står annars i vägen på fällan
        var rake = Soldier(farm, 1, "rafsbrigaden", 34, 24);
        rake.Mood = 10;
        farm.Run(2);
        farm.Command(CommandType.MoveGroup, rake.Group, 30, 24, player: 1);
        var events = Collect(farm, 600, list => list.Any(e => e.Kind == GameEventKind.Trap));
        Assert.Contains(events, e => e.Kind == GameEventKind.Trap && e.Player == 0 && e.Target == rake.Id && e.At == new TilePoint(30, 24));
        Assert.Contains(events, e => e.Kind == GameEventKind.GaveUp && e.Person == rake.Id && e.Player == 1);
    }

    [Fact]
    public void TheOneWithoutCoffeeIsNamed()
    {
        var farm = new Farm();
        var man = Soldier(farm, 0, "rafsbrigaden", 5, 5);
        var events = Collect(farm, 6700);
        Assert.Equal(man.Id, Assert.Single(events, e => e.Kind == GameEventKind.NoCoffee).Person);
    }

    [Fact]
    public void AHouseIsBesiegedTakenAndTakenBack()
    {
        var farm = new Farm();
        var mill = farm.PlaceDone("kvarnen", 14, 5);
        var man = Soldier(farm, 1, "hogaffelgardet", 20, 12);
        farm.Run(2);
        farm.Command(CommandType.AttackBuilding, man.Group, mill.Id, player: 1);
        var events = Collect(farm, 1500, _ => mill.IsTaken);
        Assert.Equal(1, Assert.Single(events, e => e.Kind == GameEventKind.CaptureStarted && e.Building == mill.Id).Player);
        Assert.Equal(1, Assert.Single(events, e => e.Kind == GameEventKind.Taken && e.Building == mill.Id).Player);
        farm.Command(CommandType.MoveGroup, man.Group, 35, 25, player: 1);
        farm.Run(300);
        Soldier(farm, 0, "rafsbrigaden", 14, 8);
        events = Collect(farm, 1500, _ => !mill.IsTaken);
        Assert.Equal(0, Assert.Single(events, e => e.Kind == GameEventKind.Retaken && e.Building == mill.Id).Player);
    }

    [Fact]
    public void TheStateRemembersWhoIsAtTheDoor()
    {
        var farm = new Farm();
        var mill = farm.PlaceDone("kvarnen", 14, 5);
        var man = Soldier(farm, 1, "hogaffelgardet", 14, 9);
        farm.Run(2);
        farm.Command(CommandType.AttackBuilding, man.Group, mill.Id, player: 1);
        farm.RunUntil(() => mill.CaptureTicks > 0, 300, "någon vid dörren");
        Assert.Equal(1, mill.CaptureBy);
        farm.Command(CommandType.MoveGroup, man.Group, 35, 25, player: 1);
        farm.RunUntil(() => mill.CaptureTicks == 0, 300, "ingen vid dörren");
        Assert.Equal(GameMap.NoOwner, mill.CaptureBy);
    }

    [Fact]
    public void AFinishedHouseAndAMealAreReportedOnce()
    {
        var farm = new Farm(start: new TilePoint(5, 5));
        var site = farm.Place("kafferepet", 12, 6);
        var events = Collect(farm, 4000, _ => site.Stage == BuildingStage.Done);
        Assert.Equal(site.Id, Assert.Single(events, e => e.Kind == GameEventKind.Built).Building);

        farm.Put(site, "knackebrod", 5);
        var carrier = farm.State.People.First(p => p.Role == PersonRole.Carrier);
        farm.RunUntil(() => carrier.Job == PersonJob.Idle && !carrier.IsMoving, 1000, "en ledig bärare");
        carrier.Mood = 20;
        events = Collect(farm, 1000, list => list.Any(e => e.Kind == GameEventKind.Ate));
        var meal = Assert.Single(events, e => e.Kind == GameEventKind.Ate);
        Assert.Equal((carrier.Id, site.Id, farm.G("knackebrod"), site.Entrance), (meal.Person, meal.Building, meal.Good, meal.At));
    }
}
