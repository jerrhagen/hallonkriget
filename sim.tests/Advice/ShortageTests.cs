using Hallonkriget.Sim.Advice;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Sim.Tests.Advice;

/// <summary>Femte speltestet: brädorna var noll i fem minuter och ingen sade varför. Rådgivaren följer kedjan bakåt.</summary>
public class ShortageTests
{
    private static AdvisorLines Lines(Faction f = Faction.Torpet) => AdvisorLines.Parse(TestData.Read("radgivare.json"), f);

    /// <summary>En sågbod med sågare, en skogshuggare och ett bygge som väntar på brädor.</summary>
    private static (Farm Farm, Building Saw, Building Cutter, Building Site) Stuck(bool trees = true)
    {
        var farm = new Farm(start: new TilePoint(5, 5));
        if (trees) foreach (var t in Around(9, 14)) farm.State.Map.SetTerrain(t, Terrain.Forest);
        var saw = Staffed(farm, "sagboden", 20, 5);
        var cutter = Staffed(farm, "skogshuggarkojan", 9, 11);
        while (farm.Home.TakeOutput(farm.G("brador"))) { }
        while (farm.Home.TakeOutput(farm.G("timmer"))) { }
        return (farm, saw, cutter, farm.Place("lillstugan", 26, 12));
    }

    private static IEnumerable<TilePoint> Around(int x, int y)
    {
        for (int i = 0; i < 4; i++) for (int j = 0; j < 3; j++) yield return new TilePoint(x + i, y + j);
    }

    private static Building Staffed(Farm farm, string id, int x, int y)
    {
        var b = farm.PlaceDone(id, x, y);
        Assert.NotNull(farm.State.StaffAtOnce(b));
        return b;
    }

    /// <summary>Kör och samlar det som sägs om bygget som väntar.</summary>
    private static List<(string Text, int House)> Run(Farm farm, Advisor advisor, int ticks, Action? everyTick = null)
    {
        var said = new List<(string Text, int House)>();
        for (int i = 0; i < ticks; i++)
        {
            foreach (var p in farm.State.People) if (p.Owner == 0) p.Mood = 100;
            everyTick?.Invoke();
            farm.Run(1);
            if (advisor.Update(farm.State) is { } r && r.Warning == WarningKind.SiteWaits) said.Add((r.Text, advisor.SubjectOf(WarningKind.SiteWaits)));
        }
        return said;
    }

    [Fact]
    public void TheHouseThatTakesTheTimberIsNamed()
    {
        var (farm, saw, _, _) = Stuck();
        var shed = Staffed(farm, "vedboden", 14, 11);
        var advisor = new Advisor(Lines(), 0);
        var said = Run(farm, advisor, Advisor.SitePatience + Advisor.Grace + 200, () => Empty(farm, "timmer"));
        var first = Assert.Single(said);
        Assert.Contains(saw.Def.Name, first.Text);
        Assert.Contains(shed.Def.Name, first.Text);
        Assert.Contains("timmer", first.Text);
        // Skogshuggaren gör det hen ska. Det är inte dit man ska titta.
        Assert.Equal(saw.Id, first.House);
    }

    [Fact]
    public void AHouseWithNothingLeftToFetchIsTheOneToLookAt()
    {
        var (farm, _, cutter, _) = Stuck(trees: false);
        var advisor = new Advisor(Lines(Faction.Storgarden), 0);
        // Hantlangarna sågar för hand så länge: det är bra, men det säger inte varför det går så sakta.
        var said = Run(farm, advisor, Advisor.SitePatience + Advisor.Grace + 200, () => Empty(farm, "brador"));
        Assert.Contains(cutter.Def.Name, Assert.Single(said).Text);
        Assert.Equal(cutter.Id, said[0].House);
    }

    [Fact]
    public void ALockThatStopsTheChainIsPointedOut()
    {
        var (farm, saw, _, _) = Stuck();
        saw.SetBlocked(farm.G("timmer"), true);
        var advisor = new Advisor(Lines(), 0);
        var said = Run(farm, advisor, Advisor.SitePatience + Advisor.Grace + 200);
        Assert.Contains("spärr", Assert.Single(said).Text);
        Assert.Equal(saw.Id, said[0].House);
    }

    [Fact]
    public void MaterialLockedInTheStoreIsPointedOut()
    {
        var (farm, _, _, _) = Stuck();
        farm.Home.CompleteAtOnce(new[] { new Hallonkriget.Sim.Data.GoodAmount(farm.G("brador"), 6) });
        farm.Home.SetHeld(farm.G("brador"), true);
        var advisor = new Advisor(Lines(), 0);
        var said = Run(farm, advisor, Advisor.SitePatience + Advisor.Grace + 200);
        Assert.Contains("brädor", Assert.Single(said).Text);
        Assert.Equal(farm.Home.Id, said[0].House);
    }

    [Fact]
    public void TimberThatNobodyHasTimeToFetchIsPointedOut()
    {
        // Så var det i speltestet, på båda kartorna: tio stockar låg klara vid kojorna, sågen stod tom, och alla bärare bar fisk och ved.
        var (farm, _, cutter, _) = Stuck();
        farm.PlaceDone("lillstugan", 30, 20);
        var advisor = new Advisor(Lines(), 0);
        var said = Run(farm, advisor, Advisor.SitePatience + Advisor.Grace + 800, () =>
        {
            Empty(farm, "brador"); // det som var på väg till Lillstugan bärs tillbaka
            foreach (var p in farm.State.People) if (p.Role == PersonRole.Carrier && p.Job == PersonJob.Idle) p.Job = PersonJob.InBarracks; // de gör något annat
        });
        Assert.Contains("bärare", said[0].Text);
        Assert.Contains("timmer", said[0].Text);
        Assert.Equal(cutter.Id, said[0].House);
    }

    /// <summary>Timmer på hög i stugan och brädor som tar slut så fort de är sågade: sågen är det som är för litet.</summary>
    private static void Swamp(Farm farm)
    {
        Empty(farm, "brador");
        if (farm.Home.OutputCount(farm.G("timmer")) < 8) farm.Home.CompleteAtOnce(new[] { new Hallonkriget.Sim.Data.GoodAmount(farm.G("timmer"), 8) });
    }

    [Theory]
    [InlineData(Faction.Torpet)]
    [InlineData(Faction.Storgarden)]
    public void ASawThatCannotKeepUpNeedsAnother(Faction faction)
    {
        // Sjätte speltestet: sågen gick för fullt med timret på hög bakom sig, och sju byggen väntade på brädor i sju minuter.
        // Spelaren hittade felet genom att klicka på huset. Ingen sade att det behövdes en såg till.
        var (farm, saw, _, _) = Stuck();
        farm.PlaceDone("lillstugan", 30, 20);
        var advisor = new Advisor(Lines(faction), 0);
        var said = Run(farm, advisor, Advisor.SitePatience + Advisor.Grace + 800, () => Swamp(farm));
        Assert.Contains("en till", said[0].Text);
        Assert.Contains("brädor", said[0].Text);
        Assert.Contains("timmer", said[0].Text);
        Assert.Contains(saw.Def.Name, said[0].Text);
        // En såg till utan sågare är sex brädor och tre sten till ingen nytta.
        Assert.Contains("sågare", said[0].Text);
        Assert.Equal(saw.Id, said[0].House);
        Assert.Equal(ShortageKind.Overloaded, advisor.Shortage?.Kind);
    }

    [Fact]
    public void NobodyIsAskedForASecondSawBeforeAnyoneCanBeTaughtToUseIt()
    {
        // Den låtsade nybörjaren fick rådet i femte minuten på Grannarna, byggde en såg som stod tom hela matchen, och vann 36
        // procent i stället för 52.
        var (farm, _, _, _) = Stuck();
        Assert.Empty(Run(farm, new Advisor(Lines(), 0), Advisor.SitePatience + Advisor.Grace + 800, () => Swamp(farm)));
    }

    [Fact]
    public void BoardsFreshFromTheSawAreNotForgottenOnes()
    {
        // I speltestet låg två nysågade brädor framme i några sekunder då och då, medan alla bärare gick. Då var det plötsligt
        // bärarna det hängde på, och väntan började om från början varje gång.
        var (farm, saw, _, _) = Stuck();
        farm.PlaceDone("lillstugan", 30, 20);
        var advisor = new Advisor(Lines(), 0);
        int tick = 0;
        var said = Run(farm, advisor, Advisor.SitePatience + Advisor.Grace + 800, () =>
        {
            Swamp(farm);
            foreach (var p in farm.State.People) if (p.Role == PersonRole.Carrier && p.Job == PersonJob.Idle) p.Job = PersonJob.InBarracks;
            while (saw.InputCount(farm.G("timmer")) < saw.Def.StockLimit && saw.PutInput(farm.G("timmer"))) { }
            if (tick++ / 50 % 4 == 0) saw.CompleteAtOnce(new[] { new Hallonkriget.Sim.Data.GoodAmount(farm.G("brador"), 2) });
        });
        Assert.NotEmpty(said);
        Assert.All(said, r => Assert.Contains("sågare", r.Text));
    }

    [Fact]
    public void ASecondSawOnItsWayIsEnough()
    {
        // Den är utstakad, eller står klar och väntar på sin sågare. Då är rådet redan följt.
        var (farm, _, _, _) = Stuck();
        farm.PlaceDone("lillstugan", 30, 20);
        farm.Place("sagboden", 32, 5);
        var said = Run(farm, new Advisor(Lines(), 0), Advisor.SitePatience + Advisor.Grace + 800, () => Swamp(farm));
        Assert.DoesNotContain(said, r => r.Text.Contains("sågare"));
    }

    [Fact]
    public void ASawWithLittleTimberLeftIsNotTheProblem()
    {
        // Allt timmer som finns ligger i sågen. En såg till hade delat på det.
        var (farm, saw, _, _) = Stuck();
        farm.PlaceDone("lillstugan", 30, 20);
        var said = Run(farm, new Advisor(Lines(), 0), Advisor.SitePatience + Advisor.Grace + 800, () =>
        {
            Empty(farm, "brador");
            Empty(farm, "timmer");
            if (saw.InputCount(farm.G("timmer")) == 0) saw.PutInput(farm.G("timmer"));
        });
        Assert.DoesNotContain(said, r => r.Text.Contains("sågare"));
    }

    [Fact]
    public void AChainThatWorksSaysNothing()
    {
        var (farm, _, _, site) = Stuck();
        var advisor = new Advisor(Lines(), 0);
        Assert.Empty(Run(farm, advisor, 3000));
        Assert.NotEqual(BuildingStage.Construction, site.Stage);
    }

    private static void Empty(Farm farm, string good)
    {
        foreach (var b in farm.State.Buildings) while (b.Owner == 0 && b.TakeOutput(farm.G(good))) { }
    }
}
