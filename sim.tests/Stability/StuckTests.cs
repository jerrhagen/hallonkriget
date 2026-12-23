using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.Military;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Sim.Tests.Stability;

/// <summary>Lägen där något fastnade, hittade av vakthunden eller vid genomläsningen. Varje test var rött först.</summary>
public class StuckTests
{
    private static Farm Home() => new(start: new TilePoint(5, 5));

    /// <summary>En sjö runt rutorna x0–x1, y0–y1, så att de inte går att nå.</summary>
    private static void Moat(Farm farm, int x0, int y0, int x1, int y1)
    {
        for (int y = y0 - 1; y <= y1 + 1; y++)
        for (int x = x0 - 1; x <= x1 + 1; x++)
            if (x < x0 || x > x1 || y < y0 || y > y1) farm.State.Map.SetTerrain(new TilePoint(x, y), Terrain.Water);
    }

    [Fact]
    public void NothingIsCarriedToAStoreTheEnemyHasTaken()
    {
        var farm = Home();
        var shed = farm.PlaceDone("boden", 20, 14);
        var well = farm.PlaceDone("brunnen", 23, 14);
        shed.Plunder(1);
        farm.State.StaffAtOnce(well);
        for (int i = 0; i < 4000; i++)
        {
            farm.Run(1);
            Assert.DoesNotContain(farm.State.Deliveries, d => d.From == well.Id && d.To == shed.Id);
        }
        Assert.True(farm.Home.OutputCount(farm.G("vatten")) > 0, "vattnet ska till stugan i stället");
    }

    [Fact]
    public void AHouseOnAPlannedPathDoesNotStopTheOtherPaths()
    {
        var farm = Home();
        farm.PlanPath(new TilePoint(13, 15), new TilePoint(14, 15));
        farm.PlanPath(new TilePoint(14, 14), new TilePoint(14, 14));
        farm.Place("logen", 13, 13);
        farm.PlanPath(new TilePoint(25, 14), new TilePoint(26, 14));
        farm.RunUntil(() => farm.State.Map.PathAt(new TilePoint(26, 14)) == PathState.Trodden, 1500, "stigen bortom huset");
        farm.Run(300);
        Assert.DoesNotContain(farm.State.People, p => p.Job is PersonJob.ToPathTile or PersonJob.Treading);
    }

    [Fact]
    public void AHouseOnAPlannedTrapDoesNotStopTheOtherTraps()
    {
        var farm = Home();
        farm.Command(CommandType.PlaceTrap, 14, 14);
        farm.Place("logen", 13, 13);
        farm.Command(CommandType.PlaceTrap, 25, 14);
        farm.RunUntil(() => farm.State.Traps.Any(t => t.Armed && t.Tile == new TilePoint(25, 14)), 3000, "fällan bortom huset");
        Assert.Single(farm.State.Traps);
    }

    [Fact]
    public void AnUnreachablePathDoesNotStopTheOtherPaths()
    {
        var farm = Home();
        Moat(farm, 14, 8, 14, 8);
        farm.PlanPath(new TilePoint(14, 8), new TilePoint(14, 8));
        farm.PlanPath(new TilePoint(25, 14), new TilePoint(25, 14));
        farm.RunUntil(() => farm.State.Map.PathAt(new TilePoint(25, 14)) == PathState.Trodden, 1500, "stigen som går att nå");
    }

    [Fact]
    public void AnUnreachableSiteDoesNotStopTheOthers()
    {
        var farm = Home();
        var near = farm.Place("brunnen", 14, 8);
        Moat(farm, 14, 8, 14, 9);
        foreach (var good in new[] { "brador", "sten" }) while (near.DeliverMaterial(farm.G(good))) { }
        farm.Run(300);
        var far = farm.Place("brunnen", 28, 18);
        farm.RunUntil(() => far.Stage == BuildingStage.Done, 6000, "brunnen som går att nå");
        Assert.Equal(BuildingStage.Construction, near.Stage);
    }

    [Fact]
    public void ACarrierWhoIsShutInDoesNotStopTheOthers()
    {
        var farm = Home();
        Moat(farm, 20, 9, 20, 9);
        farm.State.SpawnPerson(0, PersonRole.Carrier, new TilePoint(20, 9));
        foreach (var good in new[] { "brador", "sten" }) while (farm.Home.TakeOutput(farm.G(good))) { }
        var shed = farm.PlaceDone("boden", 22, 6);
        var site = farm.Place("brunnen", 22, 12);
        shed.CompleteAtOnce(new[] { new GoodAmount(farm.G("sten"), 1), new GoodAmount(farm.G("brador"), 3) });
        farm.RunUntil(() => site.Stage == BuildingStage.Done, 4000, "brunnen");
    }

    /// <summary>Leveranserna slutar när de lediga bärarna är slut. En vara som ingen av dem når betyder inte det.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AFarmGoesOnWhenOneCornerIsShutOff(bool demolish)
    {
        var farm = Home();
        // En ö där ingen bärare är: varor från det ena huset ska till det andra, men ingen kan bära dem.
        var island = farm.PlaceDone("boden", 24, 6);
        island.CompleteAtOnce(new[] { new GoodAmount(farm.G("brador"), 10), new GoodAmount(farm.G("sten"), 10) });
        var other = demolish ? farm.PlaceDone("boden", 28, 6) : farm.Place("brunnen", 28, 7);
        Moat(farm, 24, 6, 29, 9);
        farm.Run(1500); // bärarna blir av med det de hade på väg dit
        if (demolish)
        {
            other.CompleteAtOnce(new[] { new GoodAmount(farm.G("ved"), 5) });
            farm.Command(CommandType.Demolish, other.Id);
        }
        var site = farm.Place("brunnen", 12, 14);
        farm.RunUntil(() => farm.State.Deliveries.Any(d => d.To == site.Id), 100, "en bärare på väg till brunnen");
    }

    [Fact]
    public void AWorkerWhoCannotReachTheOldPlaceTakesANewOne()
    {
        var farm = Home();
        var first = farm.PlaceDone("vedboden", 24, 8);
        var worker = farm.State.People.Single(p => p.Profession == "vedhuggare");
        farm.RunUntil(() => first.WorkerId == worker.Id, 100, "platsen tagen");
        Moat(farm, 24, 8, 24, 9);
        var second = farm.PlaceDone("vedboden", 12, 14);
        farm.RunUntil(() => second.HasWorker, 1500, "den andra vedboden");
        Assert.Equal(-1, first.WorkerId);
    }

    [Fact]
    public void GoodsThatCannotBeReachedDoNotHideTheOthers()
    {
        var farm = Home();
        var island = farm.PlaceDone("boden", 24, 8);
        island.CompleteAtOnce(new[] { new GoodAmount(farm.G("brador"), 10), new GoodAmount(farm.G("sten"), 10) });
        Moat(farm, 24, 8, 25, 10);
        var site = farm.Place("brunnen", 28, 14);
        farm.RunUntil(() => site.Stage == BuildingStage.Done, 5000, "brunnen");
    }

    [Fact]
    public void NobodyCarriesTowardsAHouseThatCannotBeReached()
    {
        var farm = Home();
        var site = farm.Place("brunnen", 24, 14);
        Moat(farm, 24, 14, 24, 15);
        for (int i = 0; i < 1500; i++)
        {
            farm.Run(1);
            if (i > 600) Assert.DoesNotContain(farm.State.Deliveries, d => d.To == site.Id);
        }
    }

    [Fact]
    public void TheHungryGoToATableTheyCanReach()
    {
        var farm = Home();
        Moat(farm, 14, 6, 15, 8);
        var near = farm.PlaceDone("kafferepet", 14, 6);
        var far = farm.PlaceDone("kafferepet", 26, 14);
        farm.Put(near, "knackebrod", 5);
        farm.Put(far, "knackebrod", 5);
        var laborer = farm.State.People.First(p => p.Role == PersonRole.Laborer);
        laborer.Mood = 20;
        farm.RunUntil(() => laborer.Mood > 40, 600, "mat");
    }

    [Fact]
    public void TheGathererTakesWhatCanBeReached()
    {
        var farm = Home();
        farm.State.Map.SetTerrain(new TilePoint(18, 9), Terrain.Forest);
        farm.State.Map.SetTerrain(new TilePoint(13, 13), Terrain.Forest);
        Moat(farm, 18, 9, 18, 9);
        var hut = farm.PlaceDone("skogshuggarkojan", 15, 8);
        farm.State.StaffAtOnce(hut);
        farm.RunUntil(() => farm.State.Players[0].Produced[farm.G("timmer")] > 0, 1500, "timmer från granen som går att nå");
    }

    [Fact]
    public void ACarrierWhoIsRefusedFindsAPlaceForTheGoodsWhenTheStoreIsFull()
    {
        var farm = Home();
        var mill = farm.PlaceDone("kvarnen", 24, 8);
        farm.State.StaffAtOnce(mill);
        farm.Home.CompleteAtOnce(new[] { new GoodAmount(farm.G("sad"), 1), new GoodAmount(farm.G("sten"), 60) });
        farm.RunUntil(() => farm.State.People.Any(p => p.Carrying == farm.G("sad")), 1500, "säden på väg");
        var carrier = farm.State.People.Single(p => p.Carrying == farm.G("sad"));
        farm.Command(CommandType.BlockGood, mill.Id, farm.G("sad"), 1);
        farm.RunUntil(() => carrier.Carrying < 0, 1500, "bäraren av med säden");
        Assert.Equal(1, farm.Home.OutputCount(farm.G("sad")));
    }

    [Fact]
    public void ThePersonUnderANewHouseWalksOut()
    {
        var farm = Home();
        farm.Run(5);
        var laborer = farm.State.SpawnPerson(0, PersonRole.Laborer, new TilePoint(21, 15));
        var barn = farm.Place("logen", 20, 14);
        Assert.True(barn.Covers(laborer.Tile));
        farm.Put(farm.PlaceDone("kafferepet", 26, 14), "knackebrod", 5);
        laborer.Mood = 20;
        farm.RunUntil(() => laborer.Mood > 40, 600, "ut ur huset och mat");
    }

    [Theory]
    [InlineData(20, 15)] // mitt i sjön
    [InlineData(21, 9)]  // på en ö
    public void AGroupSentWhereNobodyCanStandStopsAtTheShore(int x, int y)
    {
        var farm = Home();
        for (int wy = 8; wy < 20; wy++)
        for (int wx = 16; wx < 26; wx++) farm.State.Map.SetTerrain(new TilePoint(wx, wy), Terrain.Water);
        farm.State.Map.SetTerrain(new TilePoint(21, 9), Terrain.Clearing);
        var group = farm.State.SpawnGroupForTest(0, farm.Data.Unit("rafsbrigaden"), 8, new TilePoint(12, 20));
        farm.Run(20);
        farm.Command(CommandType.MoveGroup, group.Id, x, y);
        farm.RunUntil(() => group.Order == GroupOrder.Idle, 1500, "framme");
        Assert.True(GameState.Chebyshev(farm.State.GroupMiddle(group), new TilePoint(x, y)) <= 10);
    }

    [Fact]
    public void AGroupWithARowAcrossTheBrookStillArrives()
    {
        var farm = Home();
        for (int x = 0; x < 40; x++) farm.State.Map.SetTerrain(new TilePoint(x, 24), Terrain.Water);
        var group = farm.State.SpawnGroupForTest(0, farm.Data.Unit("rafsbrigaden"), 15, new TilePoint(20, 16));
        farm.Run(20);
        // Vänd norrut framme vid bäcken: den bakre raden hamnar på andra sidan.
        farm.Command(CommandType.MoveGroup, group.Id, 20, 23);
        farm.Command(CommandType.TurnGroup, group.Id, 0);
        farm.RunUntil(() => group.Order == GroupOrder.Idle, 1500, "framme");
    }

    [Fact]
    public void ARecruitDoesNotGoIntoATakenBarn()
    {
        var farm = Home();
        var taken = farm.PlaceDone("logen", 16, 8);
        var other = farm.PlaceDone("logen", 28, 8);
        var recruit = farm.State.SpawnPerson(0, PersonRole.Recruit, new TilePoint(14, 14));
        farm.RunUntil(() => recruit.Job == PersonJob.ToWorkplace, 50, "på väg");
        Assert.Equal(taken.Id, recruit.Target);
        taken.Plunder(1);
        farm.RunUntil(() => recruit.Job == PersonJob.InBarracks, 1000, "inne");
        Assert.Equal(other.Id, recruit.Target);
    }

    [Fact]
    public void ATakenBarnEquipsNobody()
    {
        var farm = Home();
        var barn = farm.PlaceDone("logen", 16, 8);
        var recruit = farm.State.SpawnPerson(0, PersonRole.Recruit, barn.Entrance);
        farm.RunUntil(() => recruit.Job == PersonJob.InBarracks, 50, "inne");
        barn.Plunder(1);
        farm.Command(CommandType.Equip, barn.Id, farm.Data.Unit("kaffedrangen").Index, 1);
        Assert.Equal(PersonRole.Recruit, recruit.Role);
    }
}
