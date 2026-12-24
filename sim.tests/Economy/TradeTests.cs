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
}
