using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Sim.Tests.Economy;

public class TradeTests
{
    /// <summary>En gård med landsvägen längs rad 2.</summary>
    private static Farm WithRoad()
    {
        var farm = new Farm(width: 30, height: 20);
        for (int x = 0; x < 30; x++) farm.State.Map.SetTerrain(new TilePoint(x, 2), Terrain.Road);
        return farm;
    }

    private static int Recipe(Farm farm, Building shop, string buy, string pay) =>
        Array.FindIndex(shop.Def.Recipes, r => r.Out[0].Good == farm.G(buy) && r.In.Any(a => a.Good == farm.G(pay)));

    [Fact]
    public void LanthandelnStandsByTheRoad()
    {
        var farm = WithRoad();
        var def = farm.Data.Building("lanthandeln");
        Assert.True(farm.State.CanPlace(0, def, new TilePoint(10, 3)));   // rad 2 ligger intill
        Assert.False(farm.State.CanPlace(0, def, new TilePoint(10, 10))); // långt från vägen
    }

    [Fact]
    public void PricesMatchTheTable()
    {
        var farm = WithRoad();
        var def = farm.Data.Building("lanthandeln");
        // Kaffe: 3 ägg, 2 ved, 1 korv eller 2 mjölk. Bensin: 4 ägg eller 2 korv. Verktyg: 2 ved (3 före O3).
        var coffee = def.Recipes.Where(r => r.Out[0].Good == farm.G("kaffe"))
            .Select(r => (farm.Data.Goods[r.In[0].Good].Id, r.In[0].Count)).ToList();
        Assert.Equal(new[] { ("agg", 3), ("ved", 2), ("korv", 1), ("mjolk", 2) }, coffee);
        var petrol = def.Recipes.Where(r => r.Out[0].Good == farm.G("bensin"))
            .Select(r => (farm.Data.Goods[r.In[0].Good].Id, r.In[0].Count)).ToList();
        Assert.Equal(new[] { ("agg", 4), ("korv", 2) }, petrol);
        // Prästens cyklar: 5 mjölk eller 3 korv, bara på Storgården (F13).
        var bicycles = def.Recipes.Where(r => r.Out[0].Good == farm.G("cykel")).ToList();
        Assert.Equal(new[] { ("mjolk", 3), ("korv", 2) }, bicycles.Select(r => (farm.Data.Goods[r.In[0].Good].Id, r.In[0].Count)));
        Assert.All(bicycles, r => Assert.Equal(FactionRule.Storgarden, r.Faction));
        Assert.Equal(9, def.Recipes.Length);
        var tools = Assert.Single(def.Recipes, r => r.Out[0].Good == farm.G("verktyg"));
        Assert.Equal(new GoodAmount(farm.G("ved"), 2), Assert.Single(tools.In));
        Assert.All(def.Recipes, r => Assert.Equal(120, r.Ticks)); // 12 s sedan 2026-10-08
    }

    [Fact]
    public void NothingIsTradedUntilThePlayerChooses()
    {
        var farm = WithRoad();
        var shop = farm.PlaceDone("lanthandeln", 10, 3);
        Assert.Equal(0, shop.InputSpace(farm.G("ved")));
        farm.Command(CommandType.SelectRecipe, shop.Id, Recipe(farm, shop, "kaffe", "ved"));
        Assert.Equal(Building.StockLimit, shop.InputSpace(farm.G("ved")));
        Assert.Equal(0, shop.InputSpace(farm.G("agg")));
    }

    [Fact]
    public void BuysCoffeeForFirewood()
    {
        var farm = WithRoad();
        var shop = farm.PlaceDone("lanthandeln", 10, 3);
        farm.State.SpawnPerson(0, PersonRole.Worker, shop.Entrance, "handlare");
        farm.Command(CommandType.SelectRecipe, shop.Id, Recipe(farm, shop, "kaffe", "ved"));
        farm.Put(shop, "ved", 3);
        farm.RunUntil(() => shop.OutputCount(farm.G("kaffe")) == 1, 300, "en kopp kaffe");
        Assert.Equal(1, shop.InputCount(farm.G("ved")));
    }

    [Fact]
    public void PetrolIsOnlyForStorgarden()
    {
        var farm = WithRoad();
        var shop = farm.PlaceDone("lanthandeln", 10, 3); // spelare 0, Torpet
        farm.Command(CommandType.SelectRecipe, shop.Id, Recipe(farm, shop, "bensin", "agg"));
        Assert.Equal(-1, shop.SelectedRecipe);
        farm.Command(CommandType.SelectRecipe, shop.Id, Recipe(farm, shop, "kaffe", "agg"));
        Assert.NotEqual(-1, shop.SelectedRecipe);

        int count = farm.State.Buildings.Count;
        farm.Command(CommandType.PlaceBuilding, shop.Def.Index, 20, 3, player: 1);
        var theirs = farm.State.Buildings[count];
        Assert.Equal(1, theirs.Owner);
        farm.Command(CommandType.SelectRecipe, theirs.Id, Recipe(farm, theirs, "bensin", "agg"), player: 1);
        Assert.NotEqual(-1, theirs.SelectedRecipe);
    }

    [Fact]
    public void ClosedOnSundays()
    {
        var farm = WithRoad();
        var shop = farm.PlaceDone("lanthandeln", 10, 3);
        shop.HasWorker = true;
        shop.SelectRecipe(Recipe(farm, shop, "verktyg", "ved"));
        farm.Put(shop, "ved", 3);
        Assert.Null(shop.UpdateProduction(0, closed: true));
        Assert.Equal(-1, shop.CurrentRecipe);
        shop.UpdateProduction(0, closed: false);
        Assert.NotEqual(-1, shop.CurrentRecipe);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(5142, 0)]      // måndag är 1/7 timme, 8 min 34 s
    [InlineData(5143, 1)]
    [InlineData(30857, 5)]
    [InlineData(30858, 6)]     // söndag
    [InlineData(35999, 6)]
    [InlineData(36000, 0)]     // en ny vecka efter en timme
    public void TheWeekIsOneHourLong(int clock, int weekday)
    {
        Assert.Equal(weekday, GameClock.Weekday(clock));
        Assert.Equal(weekday == 6, GameClock.IsSunday(clock));
    }

    /// <summary>En handlare på plats, varor i stugan och en stig dit.</summary>
    private static (Farm Farm, Building Shop) Trading(params (string Good, int Count)[] stock)
    {
        var farm = new Farm(width: 30, height: 20, start: new TilePoint(5, 4));
        for (int x = 0; x < 30; x++) farm.State.Map.SetTerrain(new TilePoint(x, 2), Terrain.Road);
        var shop = farm.PlaceDone("lanthandeln", 10, 3);
        farm.State.SpawnPerson(0, PersonRole.Worker, shop.Entrance, "handlare");
        foreach (var (good, count) in stock) for (int i = 0; i < count; i++) farm.Home.AddByHand(farm.G(good));
        farm.RunUntil(() => shop.HasWorker, 200, "handlaren är på plats");
        return (farm, shop);
    }

    private static void KeepFed(Farm farm, int ticks)
    {
        for (int i = 0; i < ticks; i += 100)
        {
            foreach (var p in farm.State.People) p.Mood = farm.State.MaxMood(p);
            farm.Run(100);
        }
    }

    private static int OnTheFarm(Farm farm, string good) =>
        farm.State.Buildings.Sum(b => b.OutputCount(farm.G(good)) + b.InputCount(farm.G(good))) + farm.State.People.Where(p => p.Carrying == farm.G(good)).Sum(p => p.CarryingCount);

    /// <summary>Handlaren slutar när gården har nog, och resten av veden blir kvar (speltestet: 23 koppar kaffe och ett kök utan ved).</summary>
    [Fact]
    public void TheTraderStopsWhenTheFarmHasEnough()
    {
        var (farm, shop) = Trading(("ved", 20));
        int before = OnTheFarm(farm, "kaffe"), limit = farm.State.TradeLimit(0, farm.G("kaffe"));
        for (int i = before; i < limit - 2; i++) farm.Home.AddByHand(farm.G("kaffe"));
        int wood = OnTheFarm(farm, "ved");
        int recipe = Recipe(farm, shop, "kaffe", "ved");
        farm.Command(CommandType.SelectRecipe, shop.Id, recipe);
        KeepFed(farm, 2500);
        Assert.Equal(limit, OnTheFarm(farm, "kaffe"));
        Assert.True(farm.State.HasEnough(shop, recipe));
        Assert.Equal(wood - 2 * Math.Max(2, limit - before - (limit - 2 - before)), OnTheFarm(farm, "ved"));
    }

    /// <summary>En stor armé dricker mer: en kopp till för varje man och rekryt. Utan det stod Storgårdens dator utan kaffe till rasten.</summary>
    [Fact]
    public void EnoughCoffeeGrowsWithTheArmy()
    {
        var farm = WithRoad();
        int coffee = farm.G("kaffe"), before = farm.State.TradeLimit(0, coffee), tools = farm.State.TradeLimit(0, farm.G("verktyg"));
        farm.State.SpawnGroupForTest(0, farm.Data.Unit("rafsbrigaden"), 5, new TilePoint(15, 15));
        farm.State.SpawnGroupForTest(0, farm.Data.Unit("gasskvadronen"), 5, new TilePoint(20, 15));
        farm.State.SpawnPerson(0, PersonRole.Recruit, new TilePoint(12, 12));
        Assert.Equal(before + 6, farm.State.TradeLimit(0, coffee));
        Assert.Equal(tools, farm.State.TradeLimit(0, farm.G("verktyg")));
    }

    [Theory, InlineData(true), InlineData(false)]
    public void TheTraderLeavesWoodForTheHousesThatBurnIt(bool kitchen)
    {
        var (farm, shop) = Trading();
        if (kitchen)
        {
            var cook = farm.PlaceDone("koket", 14, 8);
            farm.State.SpawnPerson(0, PersonRole.Worker, cook.Entrance, "kokerska");
            farm.Put(cook, "ved", Building.StockLimit); // full, så att den inte tar något själv
            farm.RunUntil(() => cook.HasWorker, 200, "kokerskan är på plats");
        }
        while (farm.Home.OutputCount(farm.G("ved")) > 0) farm.Home.TakeOutput(farm.G("ved"));
        for (int i = 0; i < 10; i++) farm.Home.AddByHand(farm.G("ved"));
        farm.Command(CommandType.SelectRecipe, shop.Id, Recipe(farm, shop, "kaffe", "ved"));
        KeepFed(farm, 2500);
        Assert.Equal(kitchen ? farm.Data.Trade.LeaveOf(farm.G("ved")) : 0, farm.Home.OutputCount(farm.G("ved")));
    }

    /// <summary>Handlaren som turas om köper verktyg och kaffe, det gården har minst av först, och betalar med det som finns.</summary>
    [Fact]
    public void TheTraderCanTakeTurnsBetweenCoffeeAndTools()
    {
        var (farm, shop) = Trading(("ved", 20), ("agg", 15));
        int G(string id) => farm.G(id);
        while (farm.Home.TakeOutput(G("verktyg"))) { }
        farm.Command(CommandType.SelectRecipe, shop.Id, Building.InTurn);
        Assert.True(shop.TradesInTurn);
        Assert.True(farm.State.Buys(shop, G("kaffe")) && farm.State.Buys(shop, G("verktyg")));
        KeepFed(farm, 4000);
        var made = farm.State.Players[0].Produced;
        Assert.True(made[G("verktyg")] > 0 && made[G("kaffe")] > 0, $"{made[G("verktyg")]} verktyg och {made[G("kaffe")]} kaffe");
        // Den som väljer ett byte har valt det.
        int recipe = Recipe(farm, shop, "kaffe", "agg");
        farm.Command(CommandType.SelectRecipe, shop.Id, recipe);
        Assert.Equal((false, recipe), (shop.TradesInTurn, shop.SelectedRecipe));
        farm.Command(CommandType.SelectRecipe, shop.Id, -1);
        Assert.Equal((false, -1), (shop.TradesInTurn, shop.SelectedRecipe));
    }

    [Fact]
    public void OnlyTheShopTakesTurnsLikeThat()
    {
        var farm = new Farm();
        var shop = farm.PlaceDone("snickarboden", 10, 10);
        int before = shop.SelectedRecipe;
        farm.Command(CommandType.SelectRecipe, shop.Id, Building.InTurn);
        Assert.Equal((false, before), (shop.TradesInTurn, shop.SelectedRecipe));
    }
}
