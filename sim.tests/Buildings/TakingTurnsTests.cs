using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.Tests.Campaign;

namespace Hallonkriget.Sim.Tests.Buildings;

/// <summary>
/// Hus som turas om mellan sina recept gör det ägarens läger kan använda och uppdraget har låst upp, och först
/// det som någon behöver (speltestet: järnet gick åt till syfingerborgar, och Torpet gjorde trälansar).
/// </summary>
public class TakingTurnsTests
{
    private static GameData Data => TestData.Game;
    private static int G(string id) => Data.GoodIndex(id);

    /// <summary>Ett färdigt hus med sin arbetare på plats, som turas om.</summary>
    private static Building Working(Farm farm, string id, int x, int y, byte player = 0)
    {
        farm.Command(CommandType.PlaceBuilding, Data.Building(id).Index, x, y, player);
        var b = farm.State.Buildings[^1];
        Assert.Equal(id, b.Def.Id);
        b.CompleteAtOnce(Array.Empty<GoodAmount>());
        b.WorkerId = 1000; // så att huset begär varor
        b.HasWorker = true;
        b.SelectRecipe(-1);
        return b;
    }

    /// <summary>Kör medan huset hela tiden har allt det tar emot, och utlagret töms.</summary>
    private static int[] Make(Farm farm, Building b, int ticks, params string[] goods)
    {
        var made = new int[Data.Goods.Count];
        for (int t = 0; t < ticks; t++)
        {
            b.HasWorker = true;
            foreach (var g in goods) while (b.InputSpace(G(g)) > 0) b.PutInput(G(g));
            farm.Run(1);
            for (int g = 0; g < made.Length; g++) while (b.TakeOutput(g)) made[g]++;
        }
        return made;
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(1, true)]
    public void OnlyStorgardenMakesLances(byte player, bool lances)
    {
        var farm = new Farm();
        var shop = Working(farm, "snickarboden", 10, 10, player);
        var made = Make(farm, shop, 3000, "brador", "jarn");
        Assert.Equal(lances, made[G("tralans")] > 0);
        Assert.True(made[G("rafsa")] > 0);
        Assert.True(made[G("verktyg")] > 0);
    }

    [Theory]
    [InlineData(0, true)]
    [InlineData(1, false)]
    public void OnlyTorpetMakesThimbles(byte player, bool thimbles)
    {
        var farm = new Farm();
        var smithy = Working(farm, "smedjan", 10, 10, player);
        var made = Make(farm, smithy, 4000, "jarn", "brador");
        Assert.Equal(thimbles, made[G("syfingerborgar")] > 0);
        Assert.True(made[G("hogaffel")] > 0);
        Assert.True(made[G("kastrullock")] > 0);
    }

    /// <summary>Uppdrag 6: hönsen är inte upplåsta, så ingen ska ha syfingerborgarna.</summary>
    [Fact]
    public void AMissionLeavesOutWhatIsNotUnlocked()
    {
        var mission = Data.Campaign.Find("kalla_natter")!;
        var s = GameState.NewMatch(MatchSetup.ForMission(mission, Data));
        var smithy = s.Own("smedjan");
        s.Give(CommandType.SelectRecipe, smithy.Id, -1);
        s.Run(12 * 600);
        Assert.True(s.Players[0].Produced[G("kastrullock")] + s.Players[0].Produced[G("hogaffel")] > 0);
        Assert.Equal(0, s.Players[0].Produced[G("syfingerborgar")]);
    }

    /// <summary>Huset begär inte heller det som bara de andra recepten tar.</summary>
    [Fact]
    public void WhatTheOtherRecipesTakeIsNotAskedFor()
    {
        var s = TestMission.Start("""
            "start": { "buildings": [ { "id": "snickarboden", "at": [10, 12], "recipe": -1 }, { "id": "logen", "at": [16, 12] } ] },
            "goals": [ { "make": "rafsa", "count": 90 } ], "buildings": ["snickarboden", "logen", "boden"], "units": ["rafsbrigaden"]
            """);
        var shop = s.Own("snickarboden");
        Assert.True(shop.InputSpace(G("brador")) > 0);
        Assert.Equal(0, shop.InputSpace(G("lader"))); // slangbellorna är inte upplåsta
    }

    /// <summary>Grytlock saknas i logen och högafflar finns det gott om: då blir det lock.</summary>
    [Fact]
    public void WhatSomeoneNeedsGoesFirst()
    {
        var farm = new Farm(start: new TilePoint(5, 5));
        var smithy = Working(farm, "smedjan", 12, 12);
        for (int i = 0; i < 20; i++) farm.Home.AddByHand(G("hogaffel"));
        for (int i = 0; i < 20; i++) farm.Home.AddByHand(G("syfingerborgar"));
        var made = Make(farm, smithy, 1500, "jarn", "brador");
        Assert.True(made[G("kastrullock")] >= 6);
        Assert.Equal(0, made[G("hogaffel")] + made[G("syfingerborgar")]);
    }

    /// <summary>Det sista järnet sparas till det som behövs, när resten bara är på väg.</summary>
    [Fact]
    public void ScarceIronWaitsForWhatIsNeeded()
    {
        var farm = new Farm(start: new TilePoint(5, 5));
        var smithy = Working(farm, "smedjan", 12, 12);
        for (int i = 0; i < 20; i++) farm.Home.AddByHand(G("kastrullock"));
        for (int i = 0; i < 20; i++) farm.Home.AddByHand(G("syfingerborgar"));
        smithy.PutInput(G("jarn"));
        farm.Run(3); // brädorna ligger i stugan
        Assert.Equal(-1, smithy.CurrentRecipe);
        Assert.Equal(1, smithy.InputCount(G("jarn")));
        smithy.PutInput(G("brador"));
        farm.Run(1);
        Assert.Equal(G("hogaffel"), smithy.Def.Recipes[smithy.CurrentRecipe].Out[0].Good);
    }

    /// <summary>Finns det nog av allt står huset ändå inte still: gränsen för utrustningen (EnoughGearTests) och förrådets sätter stopp.</summary>
    [Fact]
    public void WithEnoughOfEverythingItGoesOnInTurn()
    {
        var farm = new Farm(start: new TilePoint(5, 5));
        var smithy = Working(farm, "smedjan", 12, 12);
        foreach (var g in new[] { "jarn", "hogaffel", "kastrullock", "syfingerborgar" })
            for (int i = 0; i < 5; i++) farm.Home.AddByHand(G(g));
        var made = Make(farm, smithy, 1500, "jarn", "brador");
        Assert.True(made[G("kastrullock")] > 0 && made[G("hogaffel")] > 0 && made[G("syfingerborgar")] > 0);
    }

    /// <summary>Uppdrag 9 i femte speltestet: högafflar i kön, och det sista järnet blev tio syfingerborgar till.</summary>
    [Fact]
    public void WhatNoOneInTheLogeWaitsForIsPassedOver()
    {
        var farm = new Farm(start: new TilePoint(5, 5));
        var smithy = Working(farm, "smedjan", 12, 12);
        var barn = farm.PlaceDone("logen", 20, 12);
        int fork = Array.FindIndex(smithy.Def.Recipes, r => r.Out[0].Good == G("hogaffel"));
        int thimbles = Array.FindIndex(smithy.Def.Recipes, r => r.Out[0].Good == G("syfingerborgar"));
        Assert.False(farm.State.IsPassedOver(smithy, thimbles));
        farm.Command(CommandType.OrderUnits, barn.Id, Data.Unit("hogaffelgardet").Index, 2);
        Assert.True(farm.State.IsPassedOver(smithy, thimbles));
        Assert.False(farm.State.IsPassedOver(smithy, fork));

        // Inga brädor på gården: järnet ligger kvar tills de kommer.
        while (farm.Home.TakeOutput(G("brador"))) { }
        while (barn.InputSpace(G("kastrullock")) > 0) barn.PutInput(G("kastrullock"));
        while (smithy.InputSpace(G("jarn")) > 0) smithy.PutInput(G("jarn"));
        farm.Run(5);
        Assert.Equal(-1, smithy.CurrentRecipe);
        smithy.PutInput(G("brador"));
        farm.Run(1);
        Assert.Equal(fork, smithy.CurrentRecipe);

        // Den som har valt syfingerborgarna får dem.
        farm.Command(CommandType.SelectRecipe, smithy.Id, thimbles);
        Assert.False(farm.State.IsPassedOver(smithy, thimbles));
    }

    /// <summary>Väntar kön bara på folk, eller på det huset inte gör, turas det om som vanligt.</summary>
    [Fact]
    public void AQueueThatOnlyWaitsForMenPassesNothingOver()
    {
        var farm = new Farm(start: new TilePoint(5, 5));
        var smithy = Working(farm, "smedjan", 12, 12);
        var barn = farm.PlaceDone("logen", 20, 12);
        farm.Command(CommandType.OrderUnits, barn.Id, Data.Unit("rafsbrigaden").Index, 5);
        for (int r = 0; r < smithy.Def.Recipes.Length; r++) Assert.False(farm.State.IsPassedOver(smithy, r));
    }
}
