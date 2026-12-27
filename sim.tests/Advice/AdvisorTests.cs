using Hallonkriget.Sim.Advice;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.People;
using Hallonkriget.Sim.Tests.Campaign;

namespace Hallonkriget.Sim.Tests.Advice;

/// <summary>Designdokumentet, Gränssnittet: Sixten i hörnet. Varningarna är alltid rätt, pratet kan slås av.</summary>
public class AdvisorTests
{
    private static AdvisorLines Lines(Faction f = Faction.Torpet) => AdvisorLines.Parse(TestData.Read("radgivare.json"), f);

    /// <summary>Kör tick för tick och samlar rådgivarens repliker.</summary>
    private static List<Remark> Run(Farm farm, Advisor advisor, int ticks, Action? everyTick = null)
    {
        var said = new List<Remark>();
        for (int i = 0; i < ticks; i++)
        {
            everyTick?.Invoke();
            farm.Run(1);
            if (advisor.Update(farm.State) is { } r) said.Add(r);
        }
        return said;
    }

    private static void SetMood(Farm farm, int mood)
    {
        foreach (var p in farm.State.People) if (p.Owner == 0) p.Mood = mood;
    }

    [Fact]
    public void SixtenAndMajorHaveALineForEveryWarning()
    {
        var sixten = Lines(Faction.Torpet);
        var major = Lines(Faction.Storgarden);
        Assert.Equal("Sixten", sixten.Name);
        Assert.Equal("Major", major.Name);
        int kinds = Enum.GetValues<WarningKind>().Length;
        Assert.Equal(kinds, AdvisorLines.WarningIds.Length);
        Assert.All(new[] { sixten, major }, l =>
        {
            Assert.Equal(kinds, l.Warnings.Count);
            Assert.True(l.Chatter.Count >= 10);
            Assert.InRange(l.Quiet.Length, 20, 90);
        });
    }

    [Fact]
    public void HungryFolkWithoutAKafferepGetAWarningAfterAWhile()
    {
        var farm = new Farm(start: new TilePoint(5, 5));
        var advisor = new Advisor(Lines(), 0);
        SetMood(farm, 25);
        var said = Run(farm, advisor, Advisor.Grace + 100);
        var warning = Assert.Single(said, r => r.Warning == WarningKind.NoTable);
        Assert.InRange(warning.Tick, Advisor.Grace, Advisor.Grace + 100);
        Assert.Contains("kafferep", warning.Text);
        Assert.Contains(WarningKind.NoTable, advisor.Active);

        // Samma läge varnas inte igen förrän bubblan var tredje minut.
        said = Run(farm, advisor, 600);
        Assert.DoesNotContain(said, r => r.Warning == WarningKind.NoTable);
    }

    [Fact]
    public void AnEmptyTableIsWarnedAboutAndFoodClearsIt()
    {
        var farm = new Farm(start: new TilePoint(5, 5));
        var table = farm.PlaceDone("kafferepet", 20, 20);
        var advisor = new Advisor(Lines(), 0);
        SetMood(farm, 25);
        var said = Run(farm, advisor, Advisor.Grace + 100);
        Assert.Contains(said, r => r.Warning == WarningKind.EmptyTable);
        Assert.DoesNotContain(said, r => r.Warning == WarningKind.NoTable);

        farm.Put(table, "pannkakor", 4);
        Run(farm, advisor, 20);
        Assert.DoesNotContain(WarningKind.EmptyTable, advisor.Active);
    }

    [Fact]
    public void GivingUpIsReportedAtOnce()
    {
        var farm = new Farm(start: new TilePoint(5, 5));
        var advisor = new Advisor(Lines(), 0);
        SetMood(farm, 100);
        var p = farm.State.People.First(p => p.Owner == 0);
        p.Mood = 1;
        p.MoodTimer = 1;
        var said = Run(farm, advisor, 20);
        var r = Assert.Single(said, r => r.Warning == WarningKind.GaveUp);
        Assert.Contains("gick hem", r.Text);
        Assert.Equal(1, farm.State.Players[0].GaveUp);
    }

    [Fact]
    public void ABuildingWithoutItsWorkerSaysWhoIsMissing()
    {
        var farm = new Farm(start: new TilePoint(5, 5));
        var advisor = new Advisor(Lines(), 0);
        SetMood(farm, 100);
        // Det finns ingen bagare från början.
        farm.PlaceDone("bagarstugan", 20, 20);
        // Innan Lillstugan står går det inte att göra något åt det, och då sägs det inte.
        Assert.DoesNotContain(Run(farm, advisor, Advisor.Grace + 100), r => r.Warning == WarningKind.NoWorker);
        farm.PlaceDone("lillstugan", 26, 20);
        var said = Run(farm, advisor, Advisor.Grace + 100);
        var r = Assert.Single(said, r => r.Warning == WarningKind.NoWorker);
        Assert.Contains("Bagarstugan", r.Text);
        Assert.Contains("bagare", r.Text);

        // En bagare som finns, även på väg, tar bort varningen.
        farm.State.SpawnPerson(0, PersonRole.Worker, farm.Home.Entrance, "bagare");
        Run(farm, advisor, 20);
        Assert.DoesNotContain(WarningKind.NoWorker, advisor.Active);
    }

    [Fact]
    public void AQueueWithoutCoffeeIsPointedOut()
    {
        var farm = new Farm(start: new TilePoint(5, 5));
        var advisor = new Advisor(Lines(), 0);
        SetMood(farm, 100);
        var school = farm.PlaceDone("lillstugan", 20, 20);
        farm.State.Give(CommandType.Train, school.Id, TestData.Game.ProfessionIndex("barare"));
        // Kaffet som finns räcker: då är det bara att vänta på bärarna.
        Assert.DoesNotContain(Run(farm, advisor, 50), r => r.Warning == WarningKind.SchoolWaits);
        while (farm.Home.OutputCount(farm.G("kaffe")) > 0) farm.Home.TakeOutput(farm.G("kaffe"));
        farm.State.Give(CommandType.Train, school.Id, TestData.Game.ProfessionIndex("barare"));
        farm.State.Give(CommandType.Train, school.Id, TestData.Game.ProfessionIndex("barare"));
        farm.State.Give(CommandType.Train, school.Id, TestData.Game.ProfessionIndex("barare"));
        var said = Run(farm, advisor, 2000);
        // Utan handlare hjälper det inte att klicka på Lanthandeln.
        Assert.Contains("handlare", said.First(r => r.Warning == WarningKind.NoTrader).Text);
        Assert.DoesNotContain(said, r => r.Warning == WarningKind.SchoolWaits);
        farm.PlaceDone("boden", 24, 20); // en säng till handlaren
        farm.State.SpawnPerson(0, PersonRole.Worker, farm.Home.Entrance, "handlare");
        said = Run(farm, advisor, 2000);
        Assert.Contains("kaffe", said.First(r => r.Warning == WarningKind.SchoolWaits).Text);
    }

    /// <summary>I Kaffebrist är Lanthandeln stängd. Där hjälper ingen handlare, hur slut kaffet än är.</summary>
    [Fact]
    public void NoTraderIsAskedForWhileTheShopIsClosed()
    {
        var s = GameState.NewMatch(MatchSetup.ForMission(TestData.Game.Campaign.Find("kaffebrist")!, TestData.Game));
        var advisor = new Advisor(Lines(), 0);
        int school = s.Buildings.First(b => b.Owner == 0 && b.Def.School is not null).Id;
        var said = new List<Remark>();
        for (int t = 0; t < 6 * 600; t++)
        {
            s.Tick(t % 100 == 0 ? new[] { new Command(s.TickCount, 0, CommandType.Train, school, TestData.Game.ProfessionIndex("barare")) } : Array.Empty<Command>());
            if (advisor.Update(s) is { } remark) said.Add(remark);
        }
        Assert.NotEmpty(s.Buildings[school].TrainingQueue);
        Assert.DoesNotContain(said, r => r.Warning is WarningKind.NoTrader or WarningKind.SchoolWaits);
    }

    [Fact]
    public void HandWorkIsPointedOutWithTheHouseThatIsMissing()
    {
        var farm = new Farm(start: new TilePoint(5, 5));
        var advisor = new Advisor(Lines(), 0);
        SetMood(farm, 100);
        while (farm.Home.TakeOutput(farm.G("brador"))) { }
        farm.Place("sagboden", 20, 20);
        var said = Run(farm, advisor, 400).First(r => r.Warning == WarningKind.HandWork).Text;
        Assert.Contains("brädor", said);
        Assert.Contains("Skogshuggarkojan", said);
        // När båda husen är utställda är det bara att vänta.
        farm.Place("skogshuggarkojan", 24, 20);
        Assert.DoesNotContain(Run(farm, advisor, 1500), r => r.Warning == WarningKind.HandWork);
        Assert.DoesNotContain(WarningKind.HandWork, advisor.Active);
    }

    [Fact]
    public void TwoCoffeeOnSaturday()
    {
        var farm = new Farm(start: new TilePoint(5, 5));
        var advisor = new Advisor(Lines(), 0);
        farm.Home.TakeOutput(farm.G("kaffe"));
        farm.Home.TakeOutput(farm.G("kaffe"));
        int saturday = GameClock.At(5, 0) - farm.State.ClockStart;
        var said = Run(farm, advisor, saturday + Advisor.Grace + 20, () =>
        {
            foreach (var p in farm.State.People) if (p.Owner == 0) p.Mood = 100;
        });
        var r = Assert.Single(said, r => r.Warning == WarningKind.LowCoffeeSaturday);
        Assert.True(r.Tick >= saturday + Advisor.Grace);
        Assert.Equal("Vi har två kaffe kvar, och det är lördag. I morgon har Lanthandeln stängt. Köp mer i dag.", r.Text);
    }

    [Fact]
    public void ChatterEveryThreeMinutesUnlessItIsTurnedOff()
    {
        var farm = new Farm(start: new TilePoint(5, 5));
        var talking = new Advisor(Lines(), 0);
        var quiet = new Advisor(Lines(), 0) { Chatter = false };
        // Stugan är full från början (39 av 30), vilket annars är värt en varning.
        for (int i = 0; i < 10; i++) farm.Home.TakeOutput(farm.G("brador"));
        var talked = new List<Remark>();
        var silent = new List<Remark>();
        for (int i = 0; i < 2 * Advisor.BubbleInterval + 20; i++)
        {
            foreach (var p in farm.State.People) if (p.Owner == 0) p.Mood = 100;
            farm.Run(1);
            if (talking.Update(farm.State) is { } a) talked.Add(a);
            if (quiet.Update(farm.State) is { } b) silent.Add(b);
        }
        Assert.DoesNotContain(talked, r => r.Warning is not null);
        Assert.Equal(2, talked.Count);
        Assert.Equal(Advisor.BubbleInterval, talked[1].Tick - talked[0].Tick);
        Assert.NotEqual(talked[0].Text, talked[1].Text);
        Assert.Empty(silent);
    }

    [Fact]
    public void WarningsComeEvenWhenTheChatterIsOff()
    {
        var farm = new Farm(start: new TilePoint(5, 5));
        var advisor = new Advisor(Lines(), 0) { Chatter = false };
        SetMood(farm, 25);
        var said = Run(farm, advisor, Advisor.Grace + 100);
        Assert.Contains(said, r => r.Warning == WarningKind.NoTable);
    }

    [Fact]
    public void AWarningIsNeverHeldBackButTheChatterIs()
    {
        var hungry = new Farm(start: new TilePoint(5, 5));
        var advisor = new Advisor(Lines(), 0) { HoldsBack = true };
        SetMood(hungry, 25);
        var said = Run(hungry, advisor, Advisor.Grace + 100);
        Assert.InRange(Assert.Single(said, r => r.Warning == WarningKind.NoTable).Tick, Advisor.Grace, Advisor.Grace + 100);
        // Också varningen som sägs om när det har gått tre minuter.
        Assert.Single(Run(hungry, advisor, Advisor.BubbleInterval + 20, () => SetMood(hungry, 25)), r => r.Warning == WarningKind.NoTable);

        var calm = new Farm(start: new TilePoint(5, 5));
        for (int i = 0; i < 10; i++) calm.Home.TakeOutput(calm.G("brador"));
        var talking = new Advisor(Lines(), 0) { HoldsBack = true };
        void Happy() => SetMood(calm, 100);
        Assert.Empty(Run(calm, talking, Advisor.BubbleInterval + 100, Happy));
        talking.HoldsBack = false;
        Assert.Single(Run(calm, talking, 20, Happy));
    }

    /// <summary>Granskningen: samma sak tjugo gånger, också medan gården togs. Det sägs två gånger tills det har varit borta en stund.</summary>
    [Fact]
    public void AWarningIsSaidTwiceAndNotAgainUntilItIsNew()
    {
        var farm = new Farm(start: new TilePoint(5, 5));
        var advisor = new Advisor(Lines(), 0) { Chatter = false };
        void Hungry() => SetMood(farm, 25);
        var said = Run(farm, advisor, 5 * Advisor.BubbleInterval, Hungry);
        Assert.Equal(2, said.Count(r => r.Warning == WarningKind.NoTable));
        Assert.Contains(WarningKind.NoTable, advisor.Active);
        Run(farm, advisor, Advisor.BubbleInterval + 100, () => SetMood(farm, 100));
        said = Run(farm, advisor, Advisor.BubbleInterval, Hungry);
        Assert.Contains(said, r => r.Warning == WarningKind.NoTable);
    }

    [Fact]
    public void BusyCarriersAreOnlyAProblemWhenGoodsPileUp()
    {
        // Att alla bärare har något att göra är som det ska. Varningen kommer först när varor blir liggande.
        var farm = new Farm(start: new TilePoint(5, 5));
        var advisor = new Advisor(Lines(), 0);
        farm.Place("sagboden", 12, 5);
        farm.Place("vedboden", 16, 5);
        farm.PlaceDone("lillstugan", 26, 20);
        var said = Run(farm, advisor, Advisor.Grace + 300);
        Assert.DoesNotContain(said, r => r.Warning == WarningKind.CarriersBusy);

        var heaps = new[] { farm.Place("skogshuggarkojan", 9, 12), farm.Place("skogshuggarkojan", 12, 12), farm.Place("skogshuggarkojan", 15, 12) };
        foreach (var b in heaps)
            b.CompleteAtOnce(new[] { new Hallonkriget.Sim.Data.GoodAmount(farm.G("timmer"), 40) });
        said = Run(farm, advisor, Advisor.Grace + 600);
        Assert.Contains(said, r => r.Warning == WarningKind.CarriersBusy);
    }
}
