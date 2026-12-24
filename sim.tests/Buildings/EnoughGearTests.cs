using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Sim.Tests.Buildings;

/// <summary>
/// Husen som gör utrustning och maskiner slutar när gården har nog ("gear_enough" i units.json), så att järnet och
/// brädorna räcker till annat. I tredje speltestet gjorde Uppfinnarverkstan fem katapulter av allt järn.
/// </summary>
public class EnoughGearTests
{
    private static Farm WithWorkshop(string id, string profession, out Building house, params (string Good, int Count)[] stock)
    {
        var farm = new Farm(width: 60, height: 30, start: new TilePoint(5, 5));
        foreach (var (good, count) in stock)
            for (int i = 0; i < count; i++) farm.Home.AddByHand(farm.G(good));
        house = farm.PlaceDone(id, 14, 5);
        farm.State.SpawnPerson(0, PersonRole.Worker, house.Entrance, profession);
        return farm;
    }

    private static int OnTheFarm(Farm farm, string good)
    {
        int g = farm.G(good);
        return farm.State.Buildings.Where(b => b.Owner == 0).Sum(b => b.OutputCount(g) + (b.Def.Barracks ? b.InputCount(g) : 0))
            + farm.State.People.Where(p => p.Owner == 0 && p.Carrying == g).Sum(p => p.CarryingCount);
    }

    private static void KeepFed(Farm farm, int ticks)
    {
        for (int i = 0; i < ticks; i += 100)
        {
            foreach (var p in farm.State.People) p.Mood = farm.State.MaxMood(p);
            farm.Run(100);
        }
    }

    [Fact]
    public void TwoCatapultsAreEnoughAndTheIronIsLeft()
    {
        var farm = WithWorkshop("uppfinnarverkstan", "uppfinnare", out var shop, ("jarn", 12), ("brador", 20));
        farm.PlaceDone("logen", 20, 12);
        int iron = farm.Home.OutputCount(farm.G("jarn"));
        KeepFed(farm, 9000);
        Assert.Equal(2, OnTheFarm(farm, "vedkatapult"));
        Assert.True(farm.State.HasEnough(shop, 0));
        // Fyra järn till två katapulter, och inget som ligger och väntar i verkstan.
        Assert.Equal(iron - 4, farm.Home.OutputCount(farm.G("jarn")));
        Assert.Equal(0, shop.InputCount(farm.G("jarn")));
    }

    [Fact]
    public void ANewOneIsMadeWhenOneIsUsed()
    {
        var farm = WithWorkshop("uppfinnarverkstan", "uppfinnare", out _, ("jarn", 12), ("brador", 20));
        var barn = farm.PlaceDone("logen", 20, 12);
        KeepFed(farm, 6000);
        Assert.Equal(2, farm.State.Players[0].Produced[farm.G("vedkatapult")]);
        for (int i = 0; i < 2; i++) farm.State.SpawnPerson(0, PersonRole.Recruit, barn.Entrance);
        farm.RunUntil(() => farm.State.RecruitsIn(barn).Count == 2, 200, "rekryterna");
        farm.Command(CommandType.Equip, barn.Id, farm.Data.Unit("vedkatapulten").Index, 1);
        KeepFed(farm, 3000);
        Assert.Equal(3, farm.State.Players[0].Produced[farm.G("vedkatapult")]);
    }

    [Fact]
    public void TheCarpenterStopsAtSixRakesUnlessRecruitsAreWaiting()
    {
        var farm = WithWorkshop("snickarboden", "snickare", out var shop, ("brador", 40));
        var barn = farm.PlaceDone("logen", 20, 12);
        shop.SelectRecipe(1);
        KeepFed(farm, 6000);
        Assert.Equal(6, OnTheFarm(farm, "rafsa"));
        for (int i = 0; i < 5; i++) farm.State.SpawnPerson(0, PersonRole.Recruit, barn.Entrance);
        KeepFed(farm, 6000);
        Assert.Equal(11, OnTheFarm(farm, "rafsa"));
    }

    /// <summary>Verktyg och järn har ingen gräns, och ett hus som turas om går vidare med det andra.</summary>
    [Fact]
    public void AHouseThatTakesTurnsGoesOnWithTheOtherThings()
    {
        var farm = WithWorkshop("snickarboden", "snickare", out var shop, ("brador", 40), ("jarn", 12), ("rafsa", 6), ("slangbella", 6));
        farm.PlaceDone("logen", 20, 12);
        shop.SelectRecipe(-1);
        KeepFed(farm, 4000);
        Assert.Equal(6, OnTheFarm(farm, "rafsa"));
        Assert.True(OnTheFarm(farm, "verktyg") > 5);
        Assert.False(farm.State.HasEnough(shop, 0));
    }

    /// <summary>Ångpiskan kräver läder. Finns det inget på gården väntar inget järn på det i verkstan, och finns det går båda maskinerna att göra.</summary>
    [Fact]
    public void TheIronWaitsInTheStoreUntilThereIsLeather()
    {
        var farm = WithWorkshop("uppfinnarverkstan", "uppfinnare", out var shop, ("jarn", 12), ("brador", 20));
        farm.PlaceDone("logen", 20, 12);
        KeepFed(farm, 9000);
        Assert.Equal((0, 0), (shop.InputCount(farm.G("jarn")), shop.InputCount(farm.G("brador"))));
        farm.Home.AddByHand(farm.G("lader"));
        KeepFed(farm, 6000);
        Assert.Equal((2, 1), (OnTheFarm(farm, "vedkatapult"), OnTheFarm(farm, "angpiska")));
    }

    [Theory, InlineData("vedkatapult", 2), InlineData("traktor", 1), InlineData("rafsa", 6), InlineData("ko", 1), InlineData("angpiska", 1), InlineData("hast", 1), InlineData("skrinda", 1), InlineData("cykel", 4)]
    public void TheLimitsAreInTheData(string good, int enough) =>
        Assert.Equal(enough, TestData.Game.Combat.GearEnough[TestData.Game.GoodIndex(good)]);
}
