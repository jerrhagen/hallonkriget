using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Events;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.Military;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Sim.Tests.Commands;

/// <summary>Att riva hus, byggplatser, murar och stigar (steg O4).</summary>
public class DemolishTests
{
    private static Farm Home() => new(start: new TilePoint(5, 5));

    /// <summary>Leveranserna och reservationerna ska alltid stämma med varandra.</summary>
    private static void AssertReservations(Farm farm)
    {
        foreach (var b in farm.State.Buildings)
        for (int g = 0; g < farm.Data.Goods.Count; g++)
        {
            Assert.Equal(farm.State.Deliveries.Count(d => d.To == b.Id && d.Good == g), b.Incoming[g]);
            Assert.Equal(farm.State.Deliveries.Count(d => d.From == b.Id && d.Good == g && !d.PickedUp), b.Outgoing[g]);
        }
    }

    [Fact]
    public void AHouseIsGoneAfterHalfAMinuteAndTheGroundIsFree()
    {
        var farm = Home();
        var well = farm.PlaceDone("brunnen", 14, 8);
        farm.Command(CommandType.Demolish, well.Id);
        Assert.Equal(BuildingStage.Demolishing, well.Stage);
        farm.Run(GameState.DemolishTicks - 2);
        Assert.False(well.Demolished);
        Assert.True(well.WorkDone < well.Def.BuildTicks / 10);
        farm.Run(2);
        Assert.True(well.Demolished);
        Assert.Equal(BuildingStage.Ruined, well.Stage);
        Assert.True(farm.State.CanPlace(0, farm.Data.Building("brunnen"), new TilePoint(14, 8)));
        // Inget material tillbaka.
        Assert.Equal(16, farm.Home.OutputCount(farm.G("brador")));
    }

    [Fact]
    public void TheWorkerIsFreeAtOnceAndTakesAnotherHouse()
    {
        var farm = Home();
        var first = farm.PlaceDone("vedboden", 14, 8);
        farm.RunUntil(() => first.HasWorker, 600, "vedhuggaren på plats");
        var worker = farm.State.People.Single(p => p.Id == first.WorkerId);
        var second = farm.PlaceDone("vedboden", 20, 8);
        farm.Command(CommandType.Demolish, first.Id);
        Assert.False(worker.Inside);
        Assert.Equal(-1, first.WorkerId);
        farm.RunUntil(() => second.HasWorker, 600, "vedhuggaren i det andra huset");
        Assert.Equal(worker.Id, second.WorkerId);
    }

    [Fact]
    public void AGathererOutInTheForestIsFreeToo()
    {
        var farm = Home();
        for (int x = 20; x < 24; x++)
        for (int y = 5; y < 9; y++) farm.State.Map.SetTerrain(new TilePoint(x, y), Terrain.Forest);
        var hut = farm.PlaceDone("skogshuggarkojan", 16, 6);
        farm.RunUntil(() => farm.State.People.Any(p => p.Job == PersonJob.Gathering), 1500, "huggaren i skogen");
        var worker = farm.State.People.Single(p => p.Id == hut.WorkerId);
        farm.Command(CommandType.Demolish, hut.Id);
        farm.Run(GameState.DemolishTicks + 50);
        Assert.Equal(PersonJob.Idle, worker.Job);
        Assert.True(hut.Demolished);
    }

    [Fact]
    public void CarriersSaveWhatTheyCanFromTheHouse()
    {
        var farm = Home();
        var shed = farm.PlaceDone("boden", 14, 14);
        var mill = farm.PlaceDone("kvarnen", 10, 8);
        farm.Run(400); // bärarna hinner med det de hade tagit åt byggplatserna
        farm.Put(mill, "sad", 4);
        farm.Command(CommandType.Demolish, mill.Id);
        farm.RunUntil(() => mill.Demolished, 400, "kvarnen är riven");
        farm.RunUntil(() => farm.State.Deliveries.Count == 0, 600, "allt är framme");
        Assert.Equal(4, shed.OutputCount(farm.G("sad")) + farm.Home.OutputCount(farm.G("sad")));
        AssertReservations(farm);
    }

    [Fact]
    public void WhatIsLeftWhenTheHouseFallsIsLost()
    {
        var farm = Home();
        var shed = farm.PlaceDone("boden", 30, 20);
        farm.Put(shed, "sten", 100);
        farm.Command(CommandType.Demolish, shed.Id);
        for (int i = 0; i < GameState.DemolishTicks + 20; i++)
        {
            farm.Run(1);
            AssertReservations(farm);
        }
        Assert.True(shed.Demolished);
        Assert.Equal(0, shed.StoredTotal);
    }

    [Fact]
    public void ASiteDisappearsAtOnceWithItsMaterialAndItsBuilders()
    {
        var farm = Home();
        var site = farm.Place("bagarstugan", 14, 8);
        farm.RunUntil(() => farm.State.People.Any(p => p.Job == PersonJob.Building), 1500, "hantlangaren bygger");
        farm.Command(CommandType.Demolish, site.Id);
        Assert.True(site.Demolished);
        AssertReservations(farm);
        Assert.DoesNotContain(farm.State.People, p => p.Job is PersonJob.Building or PersonJob.ToSite);
        // Den som redan bar en bräda bär hem den.
        farm.RunUntil(() => farm.State.Deliveries.Count == 0, 800, "bärarna är lediga");
        Assert.All(farm.State.People, p => Assert.Equal(-1, p.Carrying));
    }

    [Fact]
    public void WallsFallAtOnceAndTheFieldBecomesGrass()
    {
        var farm = Home();
        var wall = farm.PlaceDone("gardsgard", 14, 14);
        var fence = farm.PlaceDone("staket", 15, 14);
        farm.Command(CommandType.Demolish, wall.Id);
        farm.Command(CommandType.Demolish, fence.Id);
        Assert.True(wall.Demolished && fence.Demolished);
        Assert.True(farm.State.Map.IsWalkable(new TilePoint(14, 14), MoveClass.Foot));

        var field = farm.PlaceDone("akern", 14, 18);
        farm.Command(CommandType.Demolish, field.Id);
        farm.Run(GameState.DemolishTicks);
        Assert.All(Building.FieldTiles(field.Def, field.Origin), t => Assert.Equal(Terrain.Clearing, farm.State.Map.TerrainAt(t)));
    }

    [Fact]
    public void TheHomeAndOtherPeoplesHousesStand()
    {
        var farm = Home();
        var well = farm.PlaceDone("brunnen", 14, 8);
        farm.Command(CommandType.Demolish, farm.Home.Id);
        farm.Command(CommandType.Demolish, well.Id, player: 1);
        farm.Command(CommandType.Demolish, 999);
        farm.Command(CommandType.Demolish, -1);
        Assert.Equal(BuildingStage.Done, farm.Home.Stage);
        Assert.Equal(BuildingStage.Done, well.Stage);
    }

    [Fact]
    public void TheSchoolLosesItsQueueAndRecruitsLeaveTheBarn()
    {
        var farm = Home();
        var school = farm.PlaceDone("lillstugan", 14, 8);
        farm.PlaceDone("boden", 20, 14);
        farm.Command(CommandType.Train, school.Id, farm.Data.ProfessionIndex("rekryt"));
        farm.Command(CommandType.Train, school.Id, farm.Data.ProfessionIndex("barare"));
        farm.RunUntil(() => school.Training >= 0, 1000, "utbildningen har börjat");
        int people = farm.State.Population(0);
        farm.Command(CommandType.Demolish, school.Id);
        Assert.Empty(school.TrainingQueue);
        Assert.Equal(people - 1, farm.State.Population(0));

        var barn = farm.PlaceDone("logen", 24, 5);
        var recruit = farm.State.SpawnPerson(0, PersonRole.Recruit, farm.Home.Entrance);
        farm.RunUntil(() => recruit.Job == PersonJob.InBarracks, 1000, "rekryten i logen");
        farm.Command(CommandType.Demolish, barn.Id);
        Assert.False(recruit.Inside);
        farm.Run(GameState.DemolishTicks + 100);
        Assert.Equal(PersonJob.Idle, recruit.Job);
    }

    [Fact]
    public void AnAttackOnAHouseThatIsTornDownStops()
    {
        var farm = new Farm(width: 60, height: 30);
        var well = farm.PlaceDone("brunnen", 14, 8);
        var man = farm.State.SpawnSoldier(1, farm.Data.Unit("rafsbrigaden"), new TilePoint(50, 10));
        farm.Run(2);
        farm.Command(CommandType.AttackBuilding, man.Group, well.Id, player: 1);
        farm.Command(CommandType.Demolish, well.Id);
        farm.Run(GameState.DemolishTicks + 2);
        Assert.Equal(GroupOrder.Idle, farm.State.Groups[man.Group].Order);
        Assert.Contains(farm.State.Buildings, b => b.Demolished);
    }

    [Fact]
    public void PathsAreRemovedPlannedOrTrodden()
    {
        var farm = Home();
        farm.PlanPath(new TilePoint(12, 12), new TilePoint(16, 12));
        farm.Command(CommandType.RemovePath, 16, 12);
        Assert.Equal(PathState.None, farm.State.Map.PathAt(new TilePoint(16, 12)));
        farm.RunUntil(() => farm.State.Map.PathAt(new TilePoint(12, 12)) == PathState.Trodden, 2000, "första rutan trampad");
        farm.Command(CommandType.RemovePath, 12, 12);
        Assert.Equal(PathState.None, farm.State.Map.PathAt(new TilePoint(12, 12)));
        farm.Run(2000);
        // De andra rutorna blev klara, och de borttagna trampades inte.
        Assert.Equal(3, farm.State.Map.AllTiles().Count(t => farm.State.Map.PathAt(t) == PathState.Trodden));
    }

    [Fact]
    public void NobodyElseCanRemoveMyPath()
    {
        var farm = Home();
        farm.PlanPath(new TilePoint(12, 12), new TilePoint(12, 12));
        farm.Command(CommandType.RemovePath, 12, 12, player: 1);
        farm.Command(CommandType.RemovePath, -3, 400);
        Assert.Equal(PathState.Planned, farm.State.Map.PathAt(new TilePoint(12, 12)));
    }

    [Fact]
    public void ADemolishedHouseIsReported()
    {
        var farm = Home();
        var wall = farm.PlaceDone("gardsgard", 14, 14);
        farm.Command(CommandType.Demolish, wall.Id);
        Assert.Contains(farm.State.Events, e => e.Kind == GameEventKind.Demolished && e.Building == wall.Id);
    }
}
