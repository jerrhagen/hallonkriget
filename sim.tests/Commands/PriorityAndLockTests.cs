using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Sim.Tests.Commands;

/// <summary>Prioritet per hus, spärrarna i förråden och överskottet som turas om (steg O4).</summary>
public class PriorityAndLockTests
{
    private static Farm Home() => new(start: new TilePoint(5, 5));

    private static void Clear(Building b, int good)
    {
        while (b.TakeOutput(good)) { }
    }

    private static void KeepOneCarrier(Farm farm)
    {
        foreach (var p in farm.State.People.Where(p => p.Role == PersonRole.Carrier).Skip(1).ToList()) p.Job = PersonJob.AtWork;
    }

    [Fact]
    public void TheBarnAndTheCoffeeTableStartHigh()
    {
        var farm = Home();
        Assert.Equal(Priority.High, farm.PlaceDone("logen", 14, 5).Priority);
        Assert.Equal(Priority.High, farm.PlaceDone("kafferepet", 20, 5).Priority);
        // Byggplatserna byggs i den ordning de ställdes ut tills spelaren säger något annat.
        var site = farm.Place("kafferepet", 20, 12);
        Assert.Equal(Priority.Normal, site.Priority);
        farm.Command(CommandType.SetPriority, site.Id, (int)Priority.Low);
        site.CompleteAtOnce(Array.Empty<Hallonkriget.Sim.Data.GoodAmount>());
        Assert.Equal(Priority.Low, site.Priority);
        Assert.Equal(Priority.Normal, farm.Place("kvarnen", 25, 5).Priority);
    }

    [Fact]
    public void TheHouseTellsWhoChoseThePriority()
    {
        var farm = Home();
        var barn = farm.PlaceDone("logen", 14, 5);
        Assert.False(barn.IsPriorityChosen);
        farm.Command(CommandType.SetPriority, barn.Id, (int)Priority.High);
        Assert.Equal(Priority.High, barn.Priority);
        Assert.True(barn.IsPriorityChosen);
    }

    /// <summary>
    /// Speltestet: med flera byggen låg kaffet och verktyget kvar i stugan i över tre minuter. Betalningen för
    /// nästa i kön går före byggplatserna, men inte det som de andra ska ha.
    /// </summary>
    [Fact]
    public void TheFirstInTheQueueIsPaidForBeforeTheSites()
    {
        var farm = Home();
        KeepOneCarrier(farm);
        farm.Put(farm.Home, "kaffe", 2);
        var school = farm.PlaceDone("lillstugan", 14, 5);
        farm.PlaceDone("boden", 24, 12);
        farm.Place("sagboden", 18, 5);
        farm.Place("kvarnen", 21, 5);
        int trader = farm.Data.ProfessionIndex("handlare");
        for (int i = 0; i < 3; i++) farm.Command(CommandType.Train, school.Id, trader);
        var carried = new List<(int Good, int To)>();
        int last = -1, atStart = -1;
        farm.RunUntil(() =>
        {
            foreach (var d in farm.State.Deliveries)
                if (d.Id > last) { last = d.Id; carried.Add((d.Good, d.To)); }
            if (school.Training >= 0 && atStart < 0) atStart = carried.Count(c => c == (farm.G("kaffe"), school.Id));
            return carried.Count >= 9;
        }, 3000, "den första lärs upp och bygget går vidare");
        int coffee = farm.G("kaffe"), tool = farm.G("verktyg");
        // Kommandona gavs efter det att bäraren gick med sin första bräda.
        Assert.Contains((coffee, school.Id), carried.Take(3));
        Assert.Contains((tool, school.Id), carried.Take(3));
        // Bara en betalning i taget går före, så att byggena får sitt emellan.
        Assert.Equal(1, atStart);
        Assert.Contains(carried, c => c.Good == farm.G("brador") && c.To != school.Id);
    }

    [Fact]
    public void AQueueInAHouseSetLowDoesNotGoFirst()
    {
        var farm = Home();
        KeepOneCarrier(farm);
        var school = farm.PlaceDone("lillstugan", 14, 5);
        farm.Command(CommandType.SetPriority, school.Id, (int)Priority.Low);
        farm.Place("sagboden", 18, 5);
        farm.Command(CommandType.Train, school.Id, farm.Data.ProfessionIndex("barare"));
        farm.RunUntil(() => farm.State.Buildings[^1].MaterialNeeded(farm.G("brador")) == 0, 6000, "brädorna till sågboden");
        Assert.Equal(0, school.InputCount(farm.G("kaffe")));
    }

    [Fact]
    public void TheHouseWithHighPriorityGetsItsGoodsFirst()
    {
        var farm = Home();
        KeepOneCarrier(farm);
        var first = farm.PlaceDone("rosteriet", 14, 6);
        var second = farm.PlaceDone("rosteriet", 14, 10);
        first.WorkerId = second.WorkerId = 999;
        first.HasWorker = second.HasWorker = false;
        Clear(farm.Home, farm.G("ved"));
        Clear(farm.Home, farm.G("brador"));
        farm.Put(farm.Home, "ved", 4);
        farm.Command(CommandType.SetPriority, second.Id, (int)Priority.High);
        farm.RunUntil(() => farm.Home.OutputCount(farm.G("ved")) == 0 && farm.State.Deliveries.Count == 0, 3000, "veden är utburen");
        Assert.Equal(4, second.InputCount(farm.G("ved")));
        Assert.Equal(0, first.InputCount(farm.G("ved")));
    }

    [Fact]
    public void ASiteWithHighPriorityIsBuiltBeforeAnOlderOne()
    {
        var farm = Home();
        while (farm.Home.OutputCount(farm.G("brador")) > 8) farm.Home.TakeOutput(farm.G("brador"));
        KeepOneCarrier(farm);
        farm.Command(CommandType.HoldGood, farm.Home.Id, farm.G("brador"), 1);
        farm.Command(CommandType.HoldGood, farm.Home.Id, farm.G("sten"), 1);
        var old = farm.Place("bagarstugan", 14, 5);
        var urgent = farm.Place("kvarnen", 18, 5);
        farm.Command(CommandType.SetPriority, old.Id, (int)Priority.Low);
        farm.Command(CommandType.SetPriority, urgent.Id, (int)Priority.High);
        farm.Command(CommandType.HoldGood, farm.Home.Id, farm.G("brador"), 0);
        farm.Command(CommandType.HoldGood, farm.Home.Id, farm.G("sten"), 0);
        farm.RunUntil(() => urgent.MaterialNeeded(farm.G("brador")) == 0 && urgent.MaterialNeeded(farm.G("sten")) == 0, 6000, "materialet till kvarnen");
        Assert.Equal(6, old.MaterialNeeded(farm.G("brador")));
    }

    [Fact]
    public void OddPrioritiesAreIgnored()
    {
        var farm = Home();
        var well = farm.PlaceDone("brunnen", 14, 5);
        foreach (int odd in new[] { -1, 3, 99 }) farm.Command(CommandType.SetPriority, well.Id, odd);
        farm.Command(CommandType.SetPriority, well.Id, 0, player: 1);
        Assert.Equal(Priority.Normal, well.Priority);
    }

    [Fact]
    public void AStoreThatDoesNotTakeAGoodSendsItToTheNext()
    {
        var farm = Home();
        var near = farm.PlaceDone("boden", 14, 5);
        var far = farm.PlaceDone("boden", 24, 5);
        var well = farm.PlaceDone("brunnen", 12, 10);
        farm.Command(CommandType.BlockGood, near.Id, farm.G("vatten"), 1);
        farm.Command(CommandType.BlockGood, farm.Home.Id, farm.G("vatten"), 1);
        farm.RunUntil(() => far.OutputCount(farm.G("vatten")) >= 3, 3000, "vatten i den bortre boden");
        Assert.Equal(0, near.OutputCount(farm.G("vatten")));
        Assert.Equal(0, farm.Home.OutputCount(farm.G("vatten")));

        farm.Command(CommandType.BlockGood, near.Id, farm.G("vatten"), 0);
        farm.RunUntil(() => near.OutputCount(farm.G("vatten")) > 0, 1000, "den hitre tar emot igen");
        Assert.NotNull(well);
    }

    [Fact]
    public void AStoreThatHoldsAGoodKeepsIt()
    {
        var farm = Home();
        farm.Command(CommandType.HoldGood, farm.Home.Id, farm.G("brador"), 1);
        var site = farm.Place("vedboden", 14, 6);
        farm.Run(800);
        Assert.Equal(3, site.MaterialNeeded(farm.G("brador")));
        Assert.Equal(0, site.MaterialNeeded(farm.G("sten")));
        Assert.Equal(16, farm.Home.OutputCount(farm.G("brador")));

        farm.Command(CommandType.HoldGood, farm.Home.Id, farm.G("brador"), 0);
        farm.RunUntil(() => site.Stage == BuildingStage.Done, 2000, "vedboden byggd");
    }

    [Fact]
    public void OnlyStoresCanHold()
    {
        var farm = Home();
        var mill = farm.PlaceDone("kvarnen", 14, 5);
        farm.Command(CommandType.HoldGood, mill.Id, farm.G("mjol"), 1);
        farm.Command(CommandType.HoldGood, farm.Home.Id, 999, 1);
        farm.Command(CommandType.HoldGood, farm.Home.Id, -1, 1);
        Assert.False(mill.IsHeld(farm.G("mjol")));
    }

    [Fact]
    public void TheHousesTakeTurnsWithOneCarrier()
    {
        // Tre brunnar och en bärare: den nyaste ska också bli av med sitt vatten.
        var farm = Home();
        KeepOneCarrier(farm);
        farm.PlaceDone("boden", 14, 5);
        var wells = new[] { farm.PlaceDone("brunnen", 12, 12), farm.PlaceDone("brunnen", 14, 12), farm.PlaceDone("brunnen", 16, 12) };
        foreach (var w in wells) farm.State.SpawnPerson(0, PersonRole.Worker, w.Entrance, "vattenbarare");
        var taken = new HashSet<int>();
        for (int i = 0; i < 3000; i++)
        {
            farm.Run(1);
            foreach (var d in farm.State.Deliveries) taken.Add(d.From);
        }
        Assert.All(wells, w => Assert.Contains(w.Id, taken));
    }

    [Fact]
    public void AnyPlaceInTheQueueCanBeTakenAway()
    {
        var farm = new Farm();
        var school = farm.PlaceDone("lillstugan", 14, 5);
        int Job(string id) => farm.Data.ProfessionIndex(id);
        string Queue() => string.Join(",", school.TrainingQueue.Select(q => q.Id));
        foreach (var id in new[] { "barare", "bagare", "mjolnare", "rekryt" }) farm.Command(CommandType.Train, school.Id, Job(id));
        farm.Command(CommandType.CancelTraining, school.Id, 2);
        Assert.Equal("barare,mjolnare,rekryt", Queue());
        farm.Command(CommandType.CancelTraining, school.Id);
        Assert.Equal("barare,mjolnare", Queue());
        farm.Command(CommandType.CancelTraining, school.Id, 7);
        farm.Command(CommandType.CancelTraining, school.Id, -2);
        Assert.Equal("barare,mjolnare", Queue());
        farm.Command(CommandType.CancelTraining, school.Id, 1);
        Assert.Equal("mjolnare", Queue());
    }

    [Fact]
    public void TheOneBeingTaughtStays()
    {
        var farm = Home();
        var school = farm.PlaceDone("lillstugan", 14, 5);
        farm.PlaceDone("boden", 20, 5);
        farm.Command(CommandType.Train, school.Id, farm.Data.ProfessionIndex("barare"));
        farm.RunUntil(() => school.Training >= 0, 1000, "utbildningen har börjat");
        farm.Command(CommandType.CancelTraining, school.Id, 1);
        farm.Command(CommandType.CancelTraining, school.Id);
        Assert.Single(school.TrainingQueue);
    }
}
