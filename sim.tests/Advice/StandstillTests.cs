using Hallonkriget.Game.Ui;
using Hallonkriget.Sim.Advice;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Sim.Tests.Advice;

/// <summary>
/// Sjunde och åttonde speltestet: veden tog slut, bagaren, köket och Lanthandeln stod, och ingen sade varför. Rådgivaren följer varan
/// bakåt också när det är ett hus som väntar, och husets sida säger samma sak.
/// </summary>
public class StandstillTests
{
    private const int LongEnough = StandstillWatch.Settled + 200;

    private static AdvisorLines Lines(Faction f = Faction.Torpet) => AdvisorLines.Parse(TestData.Read("radgivare.json"), f);

    private static Farm Empty(Faction faction = Faction.Torpet)
    {
        var farm = new Farm(width: 60, height: 40, start: new TilePoint(5, 5), faction: faction);
        for (int x = 0; x < 60; x++) farm.State.Map.SetTerrain(new TilePoint(x, 2), Terrain.Road);
        foreach (var b in farm.State.Buildings) for (int g = 0; g < farm.Data.Goods.Count; g++) while (b.TakeOutput(g)) { }
        return farm;
    }

    private static Building Staffed(Farm farm, string id, int x, int y)
    {
        var b = farm.PlaceDone(id, x, y);
        Assert.NotNull(farm.State.StaffAtOnce(b));
        return b;
    }

    /// <summary>En bagare som har mjöl och vatten men ingen ved.</summary>
    private static Building Baker(Farm farm, int x = 20, int y = 5)
    {
        var baker = Staffed(farm, "bagarstugan", x, y);
        for (int i = 0; i < 3; i++)
        {
            baker.PutInput(farm.G("mjol"));
            baker.PutInput(farm.G("vatten"));
        }
        return baker;
    }

    private static Building Woodshed(Farm farm) => Staffed(farm, "vedboden", 14, 11);

    private static void Gone(Farm farm, string good)
    {
        foreach (var b in farm.State.Buildings) while (b.TakeOutput(farm.G(good))) { }
    }

    /// <summary>Det finns timmer på hög, och veden går åt så fort den är kluven.</summary>
    private static void Burn(Farm farm)
    {
        Gone(farm, "ved");
        foreach (var b in farm.State.Buildings) while (b.Def.Id == "vedboden" && b.InputCount(farm.G("timmer")) < 4 && b.PutInput(farm.G("timmer"))) { }
    }

    /// <summary>Kör och samlar det som sägs om hus som står stilla, med huset som inte har det det behöver.</summary>
    private static List<(string Text, int House)> Run(Farm farm, Advisor advisor, int ticks, Action? everyTick = null)
    {
        var said = new List<(string, int)>();
        for (int i = 0; i < ticks; i++)
        {
            foreach (var p in farm.State.People) p.Mood = 100;
            everyTick?.Invoke();
            farm.Run(1);
            if (advisor.Update(farm.State) is { Warning: WarningKind.HouseWaits } r) said.Add((r.Text, advisor.Standstill!.House.Id));
        }
        return said;
    }

    [Theory]
    [InlineData(Faction.Torpet)]
    [InlineData(Faction.Storgarden)]
    public void AKitchenWithoutFirewoodIsPointedOut(Faction faction)
    {
        var farm = Empty();
        var baker = Baker(farm);
        var shed = Woodshed(farm);
        var advisor = new Advisor(Lines(faction), 0);
        var first = Assert.Single(Run(farm, advisor, LongEnough, () => Burn(farm)));
        Assert.Contains(baker.Def.Name, first.Text);
        Assert.Contains("ved", first.Text);
        Assert.Contains(shed.Def.Name, first.Text);
        Assert.Contains("en till", first.Text);
        Assert.Equal(baker.Id, first.House);
        Assert.Equal(StandstillKind.TooSlow, advisor.Standstill?.Kind);
        Assert.DoesNotContain("{", first.Text);
    }

    [Fact]
    public void TheOneWhoTakesTheSameFirewoodIsNamedAndSoArePriorities()
    {
        var farm = Empty();
        var baker = Baker(farm);
        Woodshed(farm);
        var shop = Staffed(farm, "lanthandeln", 30, 3);
        farm.Command(CommandType.SelectRecipe, shop.Id, Array.FindIndex(shop.Def.Recipes, r => r.Out[0].Good == farm.G("kaffe") && r.In[0].Good == farm.G("ved")));
        var said = Run(farm, new Advisor(Lines(), 0), LongEnough, () => Burn(farm));
        Assert.Contains(baker.Def.Name, said[0].Text);
        Assert.Contains(shop.Def.Name, said[0].Text);
        Assert.Contains("staplarna", said[0].Text);
    }

    [Fact]
    public void TheShopThatSavesTheLastFirewoodIsToldAbout()
    {
        // Åttonde speltestet: "Sparar ved åt de andra" stod under namnet, och varken kaffe eller verktyg köptes på flera minuter.
        var farm = Empty();
        var shop = Staffed(farm, "lanthandeln", 30, 3);
        // Rosteriet eldar också, men det finns kaffe så det räcker.
        Staffed(farm, "rosteriet", 20, 20);
        farm.Home.CompleteAtOnce(new[] { new GoodAmount(farm.G("surrogatkaffe"), 10) });
        Woodshed(farm);
        farm.Command(CommandType.SelectRecipe, shop.Id, Array.FindIndex(shop.Def.Recipes, r => r.Out[0].Good == farm.G("verktyg") && r.In[0].Good == farm.G("ved")));
        var said = Run(farm, new Advisor(Lines(), 0), LongEnough, () =>
        {
            Gone(farm, "ved");
            Gone(farm, "verktyg");
            farm.Home.CompleteAtOnce(new[] { new GoodAmount(farm.G("ved"), farm.State.LeftForOthers(shop, farm.G("ved"))) });
        });
        Assert.Contains(said, r => r.Text.Contains(shop.Def.Name) && r.Text.Contains("ved"));
    }

    [Fact]
    public void AnotherWoodshedForTheShopIsNoHurry()
    {
        // Handeln får bara det som blir över. Den låtsade nybörjaren som byggde en vedbod till för dess skull förlorade oftare.
        var farm = Empty();
        var shop = Staffed(farm, "lanthandeln", 30, 3);
        Woodshed(farm);
        farm.Command(CommandType.SelectRecipe, shop.Id, Array.FindIndex(shop.Def.Recipes, r => r.Out[0].Good == farm.G("verktyg") && r.In[0].Good == farm.G("ved")));
        var advisor = new Advisor(Lines(), 0);
        var said = Run(farm, advisor, LongEnough, () =>
        {
            Burn(farm);
            Gone(farm, "verktyg");
        });
        Assert.Contains("lugnt", said[0].Text);
        Assert.DoesNotContain("brädorna", said[0].Text);
        Assert.False(advisor.Standstill!.IsWorthBuildingFor);
    }

    [Fact]
    public void TheChainIsFollowedBackToTheTimber()
    {
        var farm = Empty();
        foreach (var x in new[] { 9, 10, 11, 12 }) foreach (var y in new[] { 14, 15, 16 }) farm.State.Map.SetTerrain(new TilePoint(x, y), Terrain.Forest);
        Baker(farm);
        var shed = Woodshed(farm);
        var cutter = Staffed(farm, "skogshuggarkojan", 9, 11);
        var advisor = new Advisor(Lines(), 0);
        var said = Run(farm, advisor, LongEnough, () => { Gone(farm, "ved"); Gone(farm, "timmer"); });
        Assert.Contains("timmer", said[0].Text);
        Assert.Contains(shed.Def.Name, said[0].Text);
        Assert.Contains(cutter.Def.Name, said[0].Text);
        Assert.Equal(cutter.Def, advisor.Standstill?.Source);
        // Det är Vedboden som är inringad: det är där timret fattas.
        Assert.Equal(shed.Id, advisor.SubjectOf(WarningKind.HouseWaits));
    }

    [Theory]
    [InlineData(Faction.Torpet)]
    [InlineData(Faction.Storgarden)]
    public void WaterThatNobodyFetchesNeedsAWell(Faction faction)
    {
        // Åttonde speltestet, Grannarna: bagaren stod i fyra minuter för att det inte fanns någon brunn. "Väntar på vatten", stod det.
        var farm = Empty();
        var baker = Staffed(farm, "bagarstugan", 20, 5);
        baker.PutInput(farm.G("mjol"));
        baker.PutInput(farm.G("ved"));
        var said = Run(farm, new Advisor(Lines(faction), 0), LongEnough);
        Assert.Contains("Brunnen", Assert.Single(said).Text);
        Assert.Contains("vatten", said[0].Text);
    }

    [Fact]
    public void AHouseOnItsWayIsEnough()
    {
        var farm = Empty();
        var baker = Staffed(farm, "bagarstugan", 20, 5);
        baker.PutInput(farm.G("mjol"));
        baker.PutInput(farm.G("ved"));
        farm.Place("brunnen", 30, 20);
        Assert.Empty(Run(farm, new Advisor(Lines(), 0), LongEnough));

        farm = Empty();
        Baker(farm);
        Woodshed(farm);
        farm.Place("vedboden", 30, 20);
        Assert.Empty(Run(farm, new Advisor(Lines(), 0), LongEnough, () => Burn(farm)));
    }

    [Fact]
    public void AFieldThatGrowsSomethingElseIsPointedOut()
    {
        // Den låtsade nybörjaren bygger en Grisstia, och ingen åker odlar potatis. Den stod i tretton minuter.
        var farm = Empty();
        var sty = Staffed(farm, "grisstian", 20, 5);
        for (int i = 0; i < 3; i++) sty.PutInput(farm.G("ho"));
        var field = Staffed(farm, "akern", 30, 20);
        farm.Command(CommandType.SelectRecipe, field.Id, Array.FindIndex(field.Def.Recipes, r => r.Out[0].Good == farm.G("sad")));
        var advisor = new Advisor(Lines(), 0);
        var said = Run(farm, advisor, LongEnough);
        Assert.Contains("potatis", said[0].Text);
        Assert.Contains(field.Def.Name, said[0].Text);
        Assert.Equal((StandstillKind.NotChosen, field.Id), (advisor.Standstill?.Kind, advisor.SubjectOf(WarningKind.HouseWaits)));
    }

    /// <summary>En smed med ved och skrot, som är ställd på det som ska göras av järnet.</summary>
    private static Building Smithy(Farm farm, string makes, int x = 20, int y = 5)
    {
        var smithy = Staffed(farm, "smedjan", x, y);
        foreach (string good in new[] { "ved", "skrot", "brador" })
            for (int i = 0; i < 3; i++) smithy.PutInput(farm.G(good));
        farm.Command(CommandType.SelectRecipe, smithy.Id, Array.FindIndex(smithy.Def.Recipes, r => r.Out[0].Good == farm.G(makes)));
        farm.Run(1);
        return smithy;
    }

    [Theory]
    [InlineData(Faction.Torpet)]
    [InlineData(Faction.Storgarden)]
    public void TheSmithyThatCouldMakeItsOwnIronIsNotToldToBuildASmithy(Faction faction)
    {
        // "Ingen här gör järn. Bygg Smedjan", sade han om Smedjan som stod där.
        var farm = Empty();
        var smithy = Smithy(farm, "hogaffel");
        var advisor = new Advisor(Lines(faction), 0);
        var first = Run(farm, advisor, LongEnough)[0];
        Assert.DoesNotContain("Bygg", first.Text);
        Assert.DoesNotContain("{", first.Text);
        Assert.Contains("järn", first.Text);
        Assert.Contains("sedan på det valda", first.Text);
        var why = advisor.Standstill!;
        Assert.Equal((StandstillKind.NotChosen, smithy, true), (why.Kind, why.At, why.IsItsOwn));
        Assert.Equal(smithy.Id, advisor.SubjectOf(WarningKind.HouseWaits));
        Assert.Contains("turas", StandstillText.Of(farm.Data, why));

        // Och det hjälper att göra som han säger.
        farm.Command(CommandType.SelectRecipe, smithy.Id, -1);
        farm.Run(600);
        Assert.Null(Standstill.Of(farm.State, smithy));
        Assert.True(farm.State.OnHand(0, farm.G("hogaffel")) + farm.State.OnHand(0, farm.G("kastrullock")) + farm.State.OnHand(0, farm.G("jarn")) > 0);
    }

    [Fact]
    public void AnotherSmithyIsAskedForTheIronFirst()
    {
        var farm = Empty();
        var smithy = Smithy(farm, "hogaffel");
        var second = Smithy(farm, "kastrullock", 30, 20);
        var why = Standstill.Of(farm.State, smithy);
        Assert.Equal((StandstillKind.NotChosen, second, false), (why?.Kind, why?.At, why?.IsItsOwn));
    }

    [Fact]
    public void ASmithyWithItsScrapLockedKnowsItself()
    {
        // Den turas om, men skrotet är spärrat. Det har ägaren bestämt, och det är ingen smedja som fattas.
        var farm = Empty();
        var smithy = Smithy(farm, "hogaffel");
        while (smithy.InputCount(farm.G("skrot")) > 0) smithy.TakeInput(farm.G("skrot"));
        smithy.SetBlocked(farm.G("skrot"), true);
        farm.Command(CommandType.SelectRecipe, smithy.Id, -1);
        farm.Run(1);
        Assert.Equal(farm.G("jarn"), Standstill.Missing(farm.State, smithy));
        Assert.Null(Standstill.Of(farm.State, smithy));
    }

    [Fact]
    public void ALockFurtherBackIsPointedOutButNotTheOneOnTheHouseItself()
    {
        var farm = Empty();
        Baker(farm);
        var shed = Woodshed(farm);
        shed.SetBlocked(farm.G("timmer"), true);
        var said = Run(farm, new Advisor(Lines(), 0), LongEnough);
        Assert.Contains("spärr", said[0].Text);
        Assert.Contains(shed.Def.Name, said[0].Text);

        // Den som har spärrat veden i Bagarstugan har bestämt det själv, och raden under namnet säger det.
        farm = Empty();
        Baker(farm).SetBlocked(farm.G("ved"), true);
        Woodshed(farm);
        Assert.Empty(Run(farm, new Advisor(Lines(), 0), LongEnough, () => Burn(farm)));
    }

    [Fact]
    public void AShortWaitIsNothingToTalkAbout()
    {
        var farm = Empty();
        Baker(farm);
        Woodshed(farm);
        Assert.Empty(Run(farm, new Advisor(Lines(), 0), StandstillWatch.Patience - 100, () => Burn(farm)));
    }

    [Fact]
    public void AHouseThatJustGotItsTimberIsNotTooSlow()
    {
        // Kvarnen fick sin säd efter två minuter, och då sade Major att den inte hann med och att det behövdes en till.
        var farm = Empty();
        Baker(farm);
        var shed = Woodshed(farm);
        var advisor = new Advisor(Lines(), 0);
        int tick = 0;
        var said = Run(farm, advisor, LongEnough, () =>
        {
            Gone(farm, "ved");
            if (tick++ > LongEnough - 600) Burn(farm);
        });
        Assert.DoesNotContain(said, r => r.Text.Contains("hinner inte med"));
        Assert.Contains(said, r => r.Text.Contains(shed.Def.Name) && r.Text.Contains("timmer"));
    }

    [Fact]
    public void TheMillLeavesItToTheBaker()
    {
        // Står bagaren för att kvarnen står för att säden är slut är det ett fel. Det är brödet man saknar.
        var farm = Empty();
        Staffed(farm, "kvarnen", 14, 11);
        var baker = Staffed(farm, "bagarstugan", 20, 5);
        baker.PutInput(farm.G("vatten"));
        baker.PutInput(farm.G("ved"));
        var first = Assert.Single(Run(farm, new Advisor(Lines(), 0), LongEnough));
        Assert.Equal(baker.Id, first.House);
        Assert.Contains("säd", first.Text);
        Assert.Contains("Åkern", first.Text);
    }

    [Theory]
    [InlineData(30, 50, true)]
    [InlineData(50, 30, false)]
    public void ASingleLoadNowAndThenIsStillAShortage(int carried, int gone, bool isSaid)
    {
        // Ett vedträ i taget: medan det bärs väntar huset inte på något, och sedan står det igen.
        var farm = Empty();
        var baker = Baker(farm);
        Woodshed(farm);
        int tick = 0;
        var said = Run(farm, new Advisor(Lines(), 0), 6 * 600, () =>
        {
            Burn(farm);
            baker.Incoming[farm.G("ved")] = tick++ % ((carried + gone) * GameState.TicksPerSecond) < carried * GameState.TicksPerSecond ? 1 : 0;
        });
        Assert.Equal(isSaid, said.Count > 0);
    }

    [Fact]
    public void NobodyMissesWhatThereIsPlentyOf()
    {
        // Bagaren står, men det ligger tio bröd i stugan. Då är det inget att avbryta spelaren för.
        var farm = Empty();
        Baker(farm);
        Woodshed(farm);
        farm.Home.CompleteAtOnce(new[] { new GoodAmount(farm.G("knackebrod"), 10) });
        Assert.Empty(Run(farm, new Advisor(Lines(), 0), LongEnough, () => Burn(farm)));
    }

    /// <summary>
    /// Nionde speltestet: det fanns gott om mjölk, och Ladugården turas om. "Slut på säd. Ladugården står stilla." Säden var till en häst,
    /// och ingen hade byggt Maskinhallen som gör skrindan. Den som lät säden gå dit först tog den från brödet.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void NobodyMissesAHorseWithoutAWagon(bool wagon)
    {
        var farm = Empty(Faction.Storgarden);
        var barn = Staffed(farm, "ladugarden", 20, 5);
        Staffed(farm, "akern", 20, 20);
        if (wagon) farm.PlaceDone("maskinhallen", 30, 12);
        var said = Run(farm, new Advisor(Lines(Faction.Storgarden), 0), LongEnough, () =>
        {
            // Ingen hinner bära undan mjölken, och då är det bara hästen kvar att göra.
            if (barn.OutputCount(farm.G("mjolk")) < 5) barn.CompleteAtOnce(new[] { new GoodAmount(farm.G("mjolk"), 5) });
            foreach (string id in new[] { "ho", "vatten" }) while (barn.InputCount(farm.G(id)) < 5) barn.PutInput(farm.G(id));
            Gone(farm, "sad");
        });
        Assert.Equal(wagon, said.Any(r => r.House == barn.Id));
    }

    [Fact]
    public void TheCircleStaysWhileASingleLoadIsCarriedThere()
    {
        // Brunnen stod klar och ingen bar. Sekunden efter rådet tog någon en hink, och ringen försvann innan man hann läsa.
        var farm = Empty();
        var baker = Baker(farm);
        Woodshed(farm);
        var advisor = new Advisor(Lines(), 0);
        for (int i = 0; i < LongEnough && Run(farm, advisor, 1, () => { Gone(farm, "ved"); Burn(farm); }).Count == 0; i++) { }
        Assert.Contains(WarningKind.HouseWaits, advisor.Active);
        baker.Incoming[farm.G("ved")] = 1;
        advisor.Update(farm.State);
        Assert.Equal(-1, Standstill.Missing(farm.State, baker, missed: true));
        Assert.Contains(WarningKind.HouseWaits, advisor.Active);
        Run(farm, advisor, 2 * StandstillWatch.Forgotten + 20, () => baker.Incoming[farm.G("ved")] = 1);
        Assert.DoesNotContain(WarningKind.HouseWaits, advisor.Active);
    }

    [Fact]
    public void TheSameFirewoodIsMentionedTwiceAtMost()
    {
        // Två bagare och ett rosteri utan ved är ett fel och inte tre.
        var farm = Empty();
        Baker(farm);
        Baker(farm, 30, 5);
        var roast = Staffed(farm, "rosteriet", 20, 20);
        roast.PutInput(farm.G("sad"));
        Woodshed(farm);
        var said = Run(farm, new Advisor(Lines(), 0), 12 * 60 * GameState.TicksPerSecond, () => Burn(farm));
        Assert.InRange(said.Count, 1, 2);
    }

    [Fact]
    public void TheAdviceThatIsAboutToComeIsNotAnticipated()
    {
        // Rosteriet på Torpet står still från första minuten tills åkern är byggd, och Sixten ber om den när det är dags.
        var farm = Empty();
        var roast = Staffed(farm, "rosteriet", 20, 20);
        roast.PutInput(farm.G("ved"));
        var advisor = new Advisor(Lines(), 0) { Lessons = Lesson.ParseMatch(TestData.Read("radgivare.json"), Faction.Torpet, farm.Data) };
        Assert.Empty(Run(farm, advisor, LongEnough));
        Assert.NotEmpty(Run(farm, new Advisor(Lines(), 0), LongEnough));
    }

    [Fact]
    public void AHouseWithoutAWorkerFurtherBackIsNamed()
    {
        var farm = Empty();
        farm.PlaceDone("lillstugan", 30, 20);
        var baker = Staffed(farm, "bagarstugan", 20, 5);
        baker.PutInput(farm.G("vatten"));
        baker.PutInput(farm.G("ved"));
        farm.State.StaffAtOnce(farm.PlaceDone("kvarnen", 14, 20));
        farm.State.Buildings[^1].SetBlocked(farm.G("sad"), true);
        var mill = farm.PlaceDone("kvarnen", 14, 11);
        var advisor = new Advisor(Lines(), 0);
        var why = Standstill.Of(farm.State, baker);
        Assert.Equal((StandstillKind.Unstaffed, mill), (why?.Kind, why?.At));
        Assert.Equal("Kvarnen saknar mjölnare.", StandstillText.Of(farm.Data, why!));
        Assert.Contains(Run(farm, advisor, LongEnough), r => r.Text.Contains("mjölnare"));

        // När mjölnaren står i kön är det bara att vänta.
        farm.Command(CommandType.Train, farm.State.Buildings.First(b => b.Def.School is not null).Id, farm.Data.ProfessionIndex("mjolnare"));
        farm.Run(1);
        Assert.Equal("Kvarnen väntar på sin mjölnare.", StandstillText.Of(farm.Data, Standstill.Of(farm.State, baker)!));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void WhatNobodyFetchesNeedsCarriersAndTheBarsOnlyIfTheyAreNotUsedAlready(bool isFirst)
    {
        var farm = Empty();
        farm.PlaceDone("lillstugan", 30, 20);
        var baker = Baker(farm);
        var shed = Woodshed(farm);
        if (isFirst) farm.Command(CommandType.SetPriority, baker.Id, (int)Priority.High);
        var advisor = new Advisor(Lines(), 0);
        var said = Run(farm, advisor, StandstillWatch.Patience + 200, () =>
        {
            foreach (var p in farm.State.People) if (p.Role == PersonRole.Carrier && p.Job == PersonJob.Idle) p.Job = PersonJob.InBarracks; // de gör något annat
            while (shed.InputCount(farm.G("timmer")) < 4 && shed.PutInput(farm.G("timmer"))) { }
        });
        var first = Assert.Single(said);
        Assert.Contains("fler bärare", first.Text);
        Assert.Contains(shed.Def.Name, first.Text);
        Assert.Equal(!isFirst, first.Text.Contains("staplarna"));
    }

    [Fact]
    public void TheHouseItselfKnowsWhyRightAway()
    {
        // Sidan om huset frågar utan att vänta.
        var farm = Empty();
        var baker = Baker(farm);
        var shed = Woodshed(farm);
        Burn(farm);
        var why = Standstill.Of(farm.State, baker);
        Assert.Equal(StandstillKind.TooSlow, why?.Kind);
        Assert.Equal((farm.G("ved"), shed.Def), (why!.Good, why.Source));
        Assert.Equal("Vedboden gör mer så fort det går.", StandstillText.Of(farm.Data, why));
        baker.PutInput(farm.G("ved"));
        Assert.Null(Standstill.Of(farm.State, baker));
    }
}
