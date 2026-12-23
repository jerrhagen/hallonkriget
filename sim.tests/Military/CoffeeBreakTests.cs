using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Sim.Tests.Military;

/// <summary>Kafferasten var tionde minut och kaffedrängen, designdokumentet (Mat och humör).</summary>
public class CoffeeBreakTests
{
    private const int Break = 6000;

    private static Person Soldier(Farm farm, byte owner, string unit, int x, int y)
    {
        var p = farm.State.SpawnSoldier(owner, farm.Data.Unit(unit), new TilePoint(x, y));
        p.MoodTimer = 100_000;
        return p;
    }

    private static void RunTo(Farm farm, int tick) => farm.Run(tick - farm.State.TickCount);

    [Fact]
    public void WithoutCoffeeTheGroupSitsDownAndSulks()
    {
        var farm = new Farm(width: 60, height: 20);
        var man = Soldier(farm, 0, "rafsbrigaden", 5, 5);
        RunTo(farm, Break - 10);
        farm.Command(CommandType.MoveGroup, man.Group, 50, 5);
        RunTo(farm, Break + 5);
        Assert.True(man.CoffeeDue);
        var at = man.Tile;
        RunTo(farm, Break + 600 + 5);
        Assert.Equal(60 - 20, man.Mood);
        RunTo(farm, Break + 1150);
        Assert.Equal(at, man.Tile); // en minut till på samma ställe
        farm.Run(300);
        Assert.NotEqual(at, man.Tile);
    }

    /// <summary>Speltestet: tre raster utan kaffe gav en medalj, och hungern gick som i strid.</summary>
    [Fact]
    public void GoingWithoutCoffeeIsNotAFight()
    {
        var farm = new Farm(width: 60, height: 20);
        var man = Soldier(farm, 0, "rafsbrigaden", 5, 5);
        for (int i = 1; i <= 3; i++)
        {
            RunTo(farm, i * Break + 600 + 5);
            Assert.Equal(0, man.CombatTicks);
            Assert.Equal(60 - 20, man.Mood);
            farm.Run(200);
            man.Mood = 60;
        }
        Assert.Equal(0, man.Clashes);
        Assert.False(man.Medal);
    }

    [Fact]
    public void TheLastBitOfMoodGoesWithTheCoffee()
    {
        var farm = new Farm(width: 60, height: 20);
        var man = Soldier(farm, 0, "rafsbrigaden", 5, 5);
        RunTo(farm, Break + 10);
        man.Mood = 20;
        RunTo(farm, Break + 600 + 5);
        Assert.Equal(1, farm.State.Players[0].GaveUp);
        Assert.Equal(PersonRole.Recruit, man.Role);
    }

    [Fact]
    public void TheCoffeeHandServesFromHisTray()
    {
        var farm = new Farm(width: 60, height: 20);
        var men = Enumerable.Range(0, 4).Select(i => Soldier(farm, 0, "hogaffelgardet", 20 + i, 10)).ToList();
        var hand = Soldier(farm, 0, "kaffedrangen", 10, 10);
        hand.TrayCoffee = 4;
        RunTo(farm, Break + 600 + 5);
        Assert.All(men, m => Assert.Equal(90, m.Mood));
        Assert.Equal(0, hand.TrayCoffee);
    }

    [Fact]
    public void TheCoffeeHandFillsHisTrayAtTheStoreAndFeedsTheHungry()
    {
        var farm = new Farm(start: new TilePoint(5, 5));
        var hand = Soldier(farm, 0, "kaffedrangen", 12, 12);
        var man = Soldier(farm, 0, "hogaffelgardet", 20, 14);
        man.Mood = 20;
        farm.RunUntil(() => man.Mood > 20, 1500, "drängen har bjudit på knäckebröd");
        Assert.Equal(20 + 30, man.Mood);
        Assert.Equal(farm.G("knackebrod"), hand.TrayFoodGood);
        Assert.Equal(4, hand.TrayCoffee); // stugans fyra koppar
    }

    /// <summary>En gård med kaffe i stugan, en dräng vid dörren och grupper om fem i två led, tolv rutor därifrån.</summary>
    private static (Farm Farm, List<Person> Men, List<Person> Hands) Front(int groups, int hands, int coffee = 40)
    {
        var farm = new Farm(width: 60, height: 40, start: new TilePoint(5, 5));
        for (int i = 0; i < coffee; i++) farm.Home.AddByHand(farm.G("kaffe"));
        var servers = Enumerable.Range(0, hands).Select(i => Soldier(farm, 0, "kaffedrangen", 9 + i, 10)).ToList();
        var men = new List<Person>();
        for (int g = 0; g < groups; g++)
        {
            var group = farm.State.SpawnGroupForTest(0, farm.Data.Unit("hogaffelgardet"), 5, new TilePoint(24, 8 + 5 * g));
            men.AddRange(group.Members.Select(id => farm.State.People.First(p => p.Id == id)));
        }
        foreach (var m in men) m.MoodTimer = 100_000;
        return (farm, men, servers);
    }

    /// <summary>Speltestet: med åtta man hann en dräng ge tre koppar. Den som har en dräng och kaffe ska klara rasten.</summary>
    [Theory]
    [InlineData(2, 1)]
    [InlineData(4, 2)]
    public void OneCoffeeHandManagesTenMenAndTwoManageTwenty(int groups, int hands)
    {
        var (farm, men, servers) = Front(groups, hands);
        RunTo(farm, Break);
        Assert.All(servers, h => Assert.Equal(10, h.TrayCoffee));
        RunTo(farm, Break + 450); // en kvart av rasten kvar
        Assert.All(men, m => Assert.False(m.CoffeeDue));
        Assert.All(men, m => Assert.Equal(90, m.Mood));
        Assert.Equal(groups * 5, farm.State.Players[0].Eaten[farm.G("kaffe")]);
    }

    /// <summary>Kaffet betalar också elever: brickan tar inte mer än det finns soldater att bjuda, men alltid fyra koppar.</summary>
    [Fact]
    public void TheTrayHoldsNoMoreCoffeeThanTheArmyDrinks()
    {
        var (farm, _, hands) = Front(groups: 0, hands: 1);
        farm.Run(300);
        Assert.Equal(4, hands[0].TrayCoffee);
        (farm, _, hands) = Front(groups: 2, hands: 2);
        farm.Run(300);
        Assert.InRange(hands.Sum(h => h.TrayCoffee), 10, 14); // den ene har till alla, den andre sina fyra
    }

    /// <summary>Kaffet som står färdigt i Lanthandeln behöver inte bäras hem först.</summary>
    [Fact]
    public void HeFetchesTheCoffeeAtTheShopWhenTheStoresHaveNone()
    {
        var farm = new Farm(width: 60, height: 40);
        farm.State.Map.SetTerrain(new TilePoint(11, 12), Terrain.Road);
        var shop = farm.PlaceDone("lanthandeln", 11, 10);
        for (int i = 0; i < 3; i++) shop.AddByHand(farm.G("kaffe"));
        var hand = Soldier(farm, 0, "kaffedrangen", 20, 15);
        farm.RunUntil(() => hand.TrayCoffee == 3, 600, "drängen har hämtat kaffet");
        Assert.Equal(0, shop.OutputCount(farm.G("kaffe")));
    }

    /// <summary>Kopparna räcks till dem som står inom två rutor, så att han inte går till var och en.</summary>
    [Fact]
    public void HeServesThoseNearHimWithoutWalking()
    {
        var farm = new Farm(width: 60, height: 20);
        var men = Enumerable.Range(0, 3).Select(i => Soldier(farm, 0, "hogaffelgardet", 19 + i, 10)).ToList();
        var hand = Soldier(farm, 0, "kaffedrangen", 20, 12);
        hand.TrayCoffee = 4;
        RunTo(farm, 200);
        farm.Command(CommandType.MoveGroup, hand.Group, men[1].Tile.X, men[1].Tile.Y + 1);
        RunTo(farm, Break);
        var at = hand.Tile;
        RunTo(farm, Break + 10);
        Assert.All(men, m => Assert.False(m.CoffeeDue));
        Assert.Equal(at, hand.Tile);
    }

    [Fact]
    public void HeServesTheCoffeeBeforeHeEats()
    {
        var farm = new Farm(width: 60, height: 20);
        var table = farm.PlaceDone("kafferepet", 5, 5);
        farm.Put(table, "knackebrod", 10);
        var man = Soldier(farm, 0, "hogaffelgardet", 30, 10);
        var hand = Soldier(farm, 0, "kaffedrangen", 20, 10);
        RunTo(farm, Break + 1);
        hand.TrayCoffee = 1;
        hand.Mood = 10;
        RunTo(farm, Break + 200);
        Assert.False(man.CoffeeDue);
        farm.RunUntil(() => hand.Mood > 10, 1200, "drängen har ätit efteråt");
    }

    /// <summary>Den sista minuten före rasten går han inte hem efter mer, om han har kaffe att ge.</summary>
    [Fact]
    public void HeDoesNotLeaveJustBeforeTheBreak()
    {
        var (farm, _, hands) = Front(groups: 2, hands: 1);
        var hand = hands[0];
        RunTo(farm, Break - 500);
        farm.Command(CommandType.MoveGroup, hand.Group, 27, 12);
        hand.TrayCoffee = 5;
        for (int i = 0; i < 450; i++)
        {
            farm.Run(1);
            Assert.Equal(5, hand.TrayCoffee);
        }
        Assert.True(hand.Tile.X > 20);
    }

    // ---- Surrogatet ----

    /// <summary>Designdokumentet: soldater som får surrogat på rasten muttrar men står kvar.</summary>
    [Fact]
    public void SurrogateKeepsThemStandingButTheyMutter()
    {
        var farm = new Farm(width: 60, height: 20);
        var man = Soldier(farm, 0, "hogaffelgardet", 21, 10);
        var hand = Soldier(farm, 0, "kaffedrangen", 20, 10);
        hand.TraySurrogate = 1;
        RunTo(farm, Break + 600 + 5);
        Assert.Equal(0, hand.TraySurrogate);
        Assert.Equal(90 - farm.Data.Combat.SurrogateMood, man.Mood);
        Assert.True(farm.Data.Combat.SurrogateMood < farm.Data.Combat.NoCoffeeMood);
        Assert.True(farm.State.Groups[man.Group].StillUntil <= farm.State.TickCount);
        Assert.Equal(1, farm.State.Players[0].Eaten[farm.G("surrogatkaffe")]);
    }

    [Fact]
    public void RealCoffeeGoesFirst()
    {
        var farm = new Farm(width: 60, height: 20);
        var men = Enumerable.Range(0, 2).Select(i => Soldier(farm, 0, "hogaffelgardet", 21 + i, 10)).ToList();
        var hand = Soldier(farm, 0, "kaffedrangen", 20, 10);
        hand.TrayCoffee = 1;
        hand.TraySurrogate = 1;
        RunTo(farm, Break + 600 + 5);
        Assert.Equal(new[] { 90 - farm.Data.Combat.SurrogateMood, 90 }, men.Select(m => m.Mood).OrderBy(m => m));
    }

    /// <summary>Drängen tar surrogat när det inte finns kaffe någonstans, och annars kaffe.</summary>
    [Theory, InlineData(0, 0, 8), InlineData(8, 8, 0), InlineData(3, 3, 5)]
    public void TheHandTakesSurrogateForTheCoffeeThatIsMissing(int coffee, int cups, int surrogate)
    {
        var (farm, _, hands) = Front(groups: 2, hands: 1, coffee: 0);
        while (farm.Home.TakeOutput(farm.G("kaffe"))) { }
        for (int i = 0; i < coffee; i++) farm.Home.AddByHand(farm.G("kaffe"));
        for (int i = 0; i < 8; i++) farm.Home.AddByHand(farm.G("surrogatkaffe"));
        farm.Run(600);
        Assert.Equal(cups, hands[0].TrayCoffee);
        Assert.InRange(hands[0].TraySurrogate, Math.Min(surrogate, 2), 8);
        Assert.InRange(hands[0].TrayCoffee + hands[0].TraySurrogate, 4, 10);
    }

    // ---- Drängens egen mat ----

    /// <summary>Tredje speltestet: han var nere på en tredjedel av sitt humör med mat i händerna. Han äter som andra soldater.</summary>
    [Fact]
    public void TheHandEatsFromHisOwnTrayInTheField()
    {
        var farm = new Farm(width: 60, height: 20);
        var hand = Soldier(farm, 0, "kaffedrangen", 40, 10);
        hand.TrayFood = 4;
        hand.TrayFoodGood = farm.G("knackebrod");
        hand.TrayCoffee = 4;
        farm.Run(300);
        hand.Mood = 36;
        var at = hand.Tile;
        farm.Run(20);
        Assert.Equal(60, hand.Mood);
        Assert.Equal(3, hand.TrayFood);
        // En portion som fattas är ingen anledning att gå hem över halva kartan.
        farm.Run(300);
        Assert.Equal(at, hand.Tile);
    }
}
