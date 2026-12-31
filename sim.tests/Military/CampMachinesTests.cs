using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Events;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Sim.Tests.Military;

/// <summary>
/// Det som är särskilt med lägrens egna fyra: Rosa och höskrindan, som det bara finns en av på gården, ångpiskan som
/// eldas med ved och cykeln som köps i Lanthandeln.
/// </summary>
public class CampMachinesTests
{
    private static UnitDef U(string id) => TestData.Game.Unit(id);

    private static (Farm Farm, Building Barn) Start(Faction faction = Faction.Torpet)
    {
        var farm = Farm.OnMap("grannarna", faction, faction == Faction.Torpet ? Faction.Storgarden : Faction.Torpet);
        return (farm, House(farm, "logen"));
    }

    /// <summary>Ett färdigt hus så nära stugan som det går.</summary>
    private static Building House(Farm farm, string id)
    {
        var home = farm.Home.Origin;
        for (int far = 4; far < 40; far++)
            for (int x = home.X - far; x <= home.X + far; x++)
                for (int y = home.Y - far; y <= home.Y + far; y++)
                    if (Math.Max(Math.Abs(x - home.X), Math.Abs(y - home.Y)) == far && farm.State.CanPlace(0, TestData.Game.Building(id), new TilePoint(x, y)))
                        return farm.PlaceDone(id, x, y);
        throw new InvalidOperationException($"ingen plats för {id}");
    }

    private static void Recruits(Farm farm, Building barn, int count)
    {
        for (int i = 0; i < count; i++) farm.State.SpawnPerson(0, PersonRole.Recruit, barn.Entrance);
        farm.RunUntil(() => farm.State.RecruitsIn(barn).Count >= count, 100, "rekryterna är i logen");
    }

    private static int Count(Farm farm, string unit) => farm.State.People.Count(p => p.Owner == 0 && p.Unit == U(unit).Index);

    private static void KeepFed(Farm farm, int ticks)
    {
        for (int i = 0; i < ticks; i += 100)
        {
            foreach (var p in farm.State.People) p.Mood = farm.State.MaxMood(p);
            farm.Run(100);
        }
    }

    [Fact]
    public void ThereIsOnlyOneRosa()
    {
        var (farm, barn) = Start();
        farm.Put(barn, "ko", 2);
        Recruits(farm, barn, 2);
        farm.Command(CommandType.OrderUnits, barn.Id, U("rosa").Index, 5);
        farm.Run(20);
        Assert.Equal(1, Count(farm, "rosa"));
        Assert.True(farm.State.HasMost(0, U("rosa")));
        // Den som ska komma efter henne får stå i kön, men bara en.
        farm.Command(CommandType.OrderUnits, barn.Id, U("rosa").Index, 5);
        Assert.Equal(new[] { new UnitOrder(U("rosa").Index, 1) }, barn.Orders);
        farm.Command(CommandType.Equip, barn.Id, U("rosa").Index, 1);
        farm.Run(20);
        Assert.Equal(1, Count(farm, "rosa"));

        // När hon har gått hem är det nästa tur.
        var rosa = farm.State.People.Single(p => p.Unit == U("rosa").Index);
        rosa.Mood = 1;
        farm.State.SpawnSoldier(1, U("rafsbrigaden"), new TilePoint(rosa.Tile.X + 1, rosa.Tile.Y + 1));
        farm.State.SpawnSoldier(1, U("rafsbrigaden"), new TilePoint(rosa.Tile.X, rosa.Tile.Y + 1));
        farm.RunUntil(() => farm.State.People.All(p => p.Id != rosa.Id || p.Unit < 0 || p.Mood <= 0), 600, "Rosa har gett upp");
        farm.RunUntil(() => farm.State.People.Any(p => p.Unit == U("rosa").Index && p.Id != rosa.Id), 100, "en ny Rosa");
        Assert.Empty(barn.Orders);
    }

    /// <summary>Ladugården gör en ko, och ingen till så länge den står i logen eller Rosa är ute. Mjölken görs hela tiden.</summary>
    [Fact]
    public void TheBarnRaisesOneCowAndKeepsMilking()
    {
        var (farm, barn) = Start();
        for (int i = 0; i < 40; i++) { farm.Home.AddByHand(farm.G("ho")); farm.Home.AddByHand(farm.G("vatten")); }
        var cowshed = House(farm, "ladugarden");
        farm.State.SpawnPerson(0, PersonRole.Worker, cowshed.Entrance, "ladugardspiga");
        KeepFed(farm, 6000);
        int cows() => farm.State.Players[0].Produced[farm.G("ko")];
        Assert.Equal(1, cows());
        Assert.Equal(0, farm.State.Players[0].Produced[farm.G("hast")]);
        Assert.InRange(farm.State.Players[0].Produced[farm.G("mjolk")], 4, 100);

        Recruits(farm, barn, 1);
        farm.Command(CommandType.OrderUnits, barn.Id, U("rosa").Index, 1);
        farm.RunUntil(() => Count(farm, "rosa") == 1, 1200, "Rosa");
        Assert.Equal(U("rosa").Index, farm.State.OnlyOneFor(0, farm.G("ko"))?.Index);
        KeepFed(farm, 3000);
        Assert.Equal(1, cows());
        Assert.Null(farm.State.OnlyOneFor(0, farm.G("jarn")));
    }

    [Theory]
    [InlineData(Faction.Torpet, "ko", "hast")]
    [InlineData(Faction.Storgarden, "hast", "ko")]
    public void TheBarnOnlyKnowsTheRecipeOfTheCamp(Faction faction, string own, string others)
    {
        var (farm, _) = Start(faction);
        var cowshed = House(farm, "ladugarden");
        int Of(string good) => Array.FindIndex(cowshed.Def.Recipes, r => r.Out[0].Good == farm.G(good));
        Assert.True(cowshed.TakesTurn(Of("mjolk")) && cowshed.TakesTurn(Of(own)));
        Assert.False(cowshed.TakesTurn(Of(others)));
        farm.Command(CommandType.SelectRecipe, cowshed.Id, Of(others));
        Assert.Equal(-1, cowshed.SelectedRecipe);
        farm.Command(CommandType.SelectRecipe, cowshed.Id, Of(own));
        Assert.Equal(Of(own), cowshed.SelectedRecipe);
    }

    /// <summary>Veden är spärrad i logen från början. När ångpiskan kommer dit ska den få sin ved utan att spelaren gör något.</summary>
    [Fact]
    public void TheBoilerGetsItsWood()
    {
        var (farm, barn) = Start();
        Assert.True(barn.IsBlocked(farm.G("ved")));
        for (int i = 0; i < 8; i++) farm.Home.AddByHand(farm.G("ved"));
        farm.Home.AddByHand(farm.G("angpiska"));
        farm.Command(CommandType.OrderUnits, barn.Id, U("angpiskan").Index, 1);
        Recruits(farm, barn, 2);
        farm.RunUntil(() => Count(farm, "angpiskan") == 1, 3000, "ångpiskan");
        var machine = farm.State.People.Single(p => p.Unit == U("angpiskan").Index);
        Assert.Equal(2 * U("angpiskan").Fuel!.Ticks, machine.Fuel);
        Assert.False(barn.IsBlocked(farm.G("ved")));
    }

    /// <summary>Fyra cyklar i förråd och en till för var rekryt: sedan byter handlaren till sig annat.</summary>
    [Fact]
    public void TheShopStopsSellingBicyclesWhenThereAreEnough()
    {
        var (farm, _) = Start(Faction.Storgarden);
        for (int i = 0; i < 60; i++) farm.Home.AddByHand(farm.G("korv"));
        var shop = House(farm, "lanthandeln");
        farm.State.SpawnPerson(0, PersonRole.Worker, shop.Entrance, shop.Def.Worker!);
        farm.Command(CommandType.SelectRecipe, shop.Id, Array.FindIndex(shop.Def.Recipes, r => r.Out[0].Good == farm.G("cykel") && r.In[0].Good == farm.G("korv")));
        KeepFed(farm, 9000);
        Assert.Equal(TestData.Game.Combat.GearEnough[farm.G("cykel")], farm.State.Players[0].Produced[farm.G("cykel")]);
    }
}
