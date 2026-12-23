using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Determinism;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.Military;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Sim.Tests.Military;

/// <summary>
/// Grupper som skickas tillsammans håller ihop. I tredje speltestet kom fläskkavalleriet fram långt före räfsorna och
/// traktorn, slogs ensamt och gick från sju till tre.
/// </summary>
public class MarchTests
{
    private const byte Storgarden = 1;

    private static Group Army(Farm farm, string unit, int count, int x, int y)
    {
        var g = farm.State.SpawnGroupForTest(Storgarden, farm.Data.Unit(unit), count, new TilePoint(x, y));
        foreach (var p in Members(farm, g))
        {
            p.MoodTimer = 100_000;
            if (p.Fuel > 0) p.Fuel = 100_000;
        }
        return g;
    }

    private static IEnumerable<Person> Members(Farm farm, Group g) => farm.State.People.Where(p => p.Group == g.Id);

    private static void Give(Farm farm, params (CommandType Type, int A, int B, int C)[] orders) =>
        farm.State.Tick(orders.Select(o => new Command(farm.State.TickCount, Storgarden, o.Type, o.A, o.B, o.C)).ToArray());

    private static int FarthestEast(Farm farm, Group g) => Members(farm, g).Max(p => p.Tile.X);

    [Fact]
    public void GroupsSentTogetherKeepThePaceOfTheSlowest()
    {
        var farm = new Farm(width: 100, height: 30);
        var pigs = Army(farm, "flaskkavalleriet", 4, 10, 8);
        var rakes = Army(farm, "rafsbrigaden", 5, 10, 14);
        var tractor = Army(farm, "traktorn", 1, 10, 20);
        farm.Run(50);
        Give(farm, (CommandType.MoveGroup, pigs.Id, 80, 8), (CommandType.MoveGroup, rakes.Id, 80, 14), (CommandType.MoveGroup, tractor.Id, 80, 20));
        for (int i = 0; i < 60; i++)
        {
            farm.Run(10);
            int[] front = { FarthestEast(farm, pigs), FarthestEast(farm, rakes), FarthestEast(farm, tractor) };
            Assert.InRange(front.Max() - front.Min(), 0, 5);
        }
        Assert.True(FarthestEast(farm, tractor) > 30, "de har kommit en bit");
    }

    [Fact]
    public void AGroupSentAloneGoesAtItsOwnPace()
    {
        var farm = new Farm(width: 100, height: 30);
        var pigs = Army(farm, "flaskkavalleriet", 4, 10, 8);
        var tractor = Army(farm, "traktorn", 1, 10, 20);
        farm.Run(50);
        Give(farm, (CommandType.MoveGroup, tractor.Id, 80, 20));
        Give(farm, (CommandType.MoveGroup, pigs.Id, 80, 8));
        farm.Run(400);
        Assert.True(FarthestEast(farm, pigs) > FarthestEast(farm, tractor) + 20);
    }

    /// <summary>Den som får en ny order, eller är ensam kvar, går i sin egen takt igen.</summary>
    [Fact]
    public void ANewOrderBreaksUpTheMarch()
    {
        var farm = new Farm(width: 100, height: 30);
        var pigs = Army(farm, "flaskkavalleriet", 4, 10, 8);
        var tractor = Army(farm, "traktorn", 1, 10, 20);
        farm.Run(50);
        Give(farm, (CommandType.MoveGroup, pigs.Id, 80, 8), (CommandType.MoveGroup, tractor.Id, 80, 20));
        farm.Run(100);
        int slow = farm.State.EffectiveSpeed(Members(farm, pigs).First());
        Assert.Equal(farm.Data.Unit("traktorn").Speed, slow);
        Give(farm, (CommandType.HaltGroup, tractor.Id, 0, 0));
        farm.Run(2);
        Assert.Equal(farm.Data.Unit("flaskkavalleriet").Speed, farm.State.EffectiveSpeed(Members(farm, pigs).First()));
    }

    /// <summary>De som anfaller samma hus går också tillsammans, men den som har en fiende framför sig springer fram.</summary>
    [Fact]
    public void TheMarchEndsWhenTheEnemyIsInSight()
    {
        var farm = new Farm(width: 100, height: 40, start: new TilePoint(70, 10));
        var guard = farm.State.SpawnGroupForTest(0, farm.Data.Unit("rafsbrigaden"), 1, new TilePoint(60, 13));
        var pigs = Army(farm, "flaskkavalleriet", 4, 10, 8);
        var tractor = Army(farm, "traktorn", 1, 10, 20);
        farm.Run(50);
        Give(farm, (CommandType.AttackBuilding, pigs.Id, farm.Home.Id, 0), (CommandType.AttackBuilding, tractor.Id, farm.Home.Id, 0));
        farm.Run(20);
        Assert.Equal(farm.Data.Unit("traktorn").Speed, farm.State.EffectiveSpeed(Members(farm, pigs).First()));
        farm.RunUntil(() => Members(farm, pigs).Any(p => p.Foe >= 0), 1500, "kavalleriet ser räfsan");
        var rider = Members(farm, pigs).First(p => p.Foe >= 0);
        Assert.Equal(farm.Data.Unit("flaskkavalleriet").Speed, farm.State.EffectiveSpeed(rider));
        Assert.False(guard.IsEmpty);
    }

    [Fact]
    public void TheMarchIsPartOfTheChecksum()
    {
        ulong Hash(bool together)
        {
            var farm = new Farm(width: 100, height: 30);
            var a = Army(farm, "rafsbrigaden", 2, 10, 8);
            var b = Army(farm, "rafsbrigaden", 2, 10, 20);
            a.March = 1;
            b.March = together ? 1 : 2;
            return farm.State.Hash();
        }
        Assert.NotEqual(Hash(true), Hash(false));
    }

    /// <summary>Tjärnen ligger mitt i vägen, och de två grupperna har var sin sida närmast. De ska ändå komma fram tillsammans.</summary>
    [Fact]
    public void GroupsSentTogetherTakeTheSameWay()
    {
        var farm = new Farm(width: 100, height: 60, start: new TilePoint(84, 28));
        for (int y = 16; y <= 44; y++)
        for (int x = 34; x <= 56; x++) farm.State.Map.SetTerrain(new TilePoint(x, y), Terrain.Water);
        var north = Army(farm, "rafsbrigaden", 5, 14, 20);
        var south = Army(farm, "rafsbrigaden", 5, 14, 40);
        farm.Run(50);
        Give(farm, (CommandType.AttackBuilding, north.Id, farm.Home.Id, 0), (CommandType.AttackBuilding, south.Id, farm.Home.Id, 0));
        var sides = new HashSet<bool>();
        for (int i = 0; i < 1000; i++)
        {
            farm.Run(1);
            foreach (var p in Members(farm, north).Concat(Members(farm, south)))
                if (p.Tile.X == 45) sides.Add(p.Tile.Y < 30);
        }
        Assert.Single(sides);
        Assert.True(Members(farm, north).Concat(Members(farm, south)).All(p => p.Tile.X > 60), "de har kommit förbi tjärnen");
    }

    /// <summary>Gässen skickas längst ut och räfsorna i mitten: de tunga ska ha mitten och gässen stå på flanken, ett par steg bakom.</summary>
    [Fact]
    public void TheHeavyStandInTheMiddleAndTheAnimalsBehindTheFlank()
    {
        var farm = new Farm(width: 100, height: 40);
        var geese = Army(farm, "gasskvadronen", 5, 10, 8);
        var rakes = Army(farm, "rafsbrigaden", 5, 10, 16);
        var pigs = Army(farm, "flaskkavalleriet", 5, 10, 24);
        farm.Run(50);
        Give(farm, (CommandType.MoveGroup, geese.Id, 60, 20), (CommandType.TurnGroup, geese.Id, 2, 0), (CommandType.MoveGroup, rakes.Id, 60, 14),
            (CommandType.TurnGroup, rakes.Id, 2, 0), (CommandType.MoveGroup, pigs.Id, 60, 26), (CommandType.TurnGroup, pigs.Id, 2, 0));
        Assert.Equal(new TilePoint(60, 20), pigs.Anchor);
        Assert.Equal(60, rakes.Anchor.X);
        Assert.Equal(57, geese.Anchor.X);
        Assert.Equal(new[] { 14, 26 }, new[] { rakes.Anchor.Y, geese.Anchor.Y }.Order());
    }

    [Fact]
    public void EqualGroupsKeepThePlacesTheyWereGiven()
    {
        var farm = new Farm(width: 100, height: 40);
        var a = Army(farm, "rafsbrigaden", 5, 10, 8);
        var b = Army(farm, "rafsbrigaden", 5, 10, 24);
        farm.Run(50);
        Give(farm, (CommandType.MoveGroup, a.Id, 60, 24), (CommandType.MoveGroup, b.Id, 60, 14));
        Assert.Equal(new TilePoint(60, 24), a.Anchor);
        Assert.Equal(new TilePoint(60, 14), b.Anchor);
    }

    /// <summary>En marsch slutar inte för att alla i gruppen ser en fiende på vägen: den slutar där den skulle.</summary>
    [Fact]
    public void AMarchGoesPastTheEnemy()
    {
        var farm = new Farm(width: 100, height: 40);
        farm.State.SpawnGroupForTest(0, farm.Data.Unit("rafsbrigaden"), 1, new TilePoint(40, 13));
        var pigs = Army(farm, "flaskkavalleriet", 3, 10, 8);
        farm.Run(50);
        Give(farm, (CommandType.MoveGroup, pigs.Id, 80, 8));
        for (int i = 0; i < 1500 && pigs.Order == GroupOrder.Move; i++) farm.Run(1);
        Assert.Equal(GroupOrder.Idle, pigs.Order);
        Assert.All(Members(farm, pigs), p => Assert.True(p.Tile.X > 70, $"står kvar på {p.Tile}"));
    }

    /// <summary>Till ett anfall går grupperna i bredd, så att de som kommer först inte är ensamma.</summary>
    [Fact]
    public void AnAttackGoesForwardSideBySide()
    {
        var farm = new Farm(width: 100, height: 40, start: new TilePoint(84, 18));
        var geese = Army(farm, "gasskvadronen", 5, 12, 20);
        var rakes = Army(farm, "rafsbrigaden", 5, 12, 14);
        var pigs = Army(farm, "flaskkavalleriet", 5, 12, 26);
        farm.Run(50);
        Give(farm, (CommandType.AttackBuilding, geese.Id, farm.Home.Id, 0), (CommandType.AttackBuilding, rakes.Id, farm.Home.Id, 0), (CommandType.AttackBuilding, pigs.Id, farm.Home.Id, 0));
        farm.RunUntil(() => FarthestEast(farm, pigs) > 55, 1500, "halvvägs");
        double Y(Group g) => Members(farm, g).Average(p => p.Tile.Y);
        double X(Group g) => Members(farm, g).Average(p => p.Tile.X);
        Assert.True(Math.Abs(Y(pigs) - Y(rakes)) >= 4, $"kavalleriet på rad {Y(pigs)}, räfsorna på {Y(rakes)}; {string.Join(" ", new[]{pigs,rakes,geese}.Select(g=>$"sida {g.RouteSide} bak {g.RouteBack} {g.RouteAt}/{g.Route.Count} {g.NextOnRoute} håll {g.Facing} kol {g.Columns} fart {farm.State.EffectiveSpeed(Members(farm,g).First())}: "+string.Join(",", Members(farm, g).Select(p => p.Tile))))}");
        Assert.True(X(geese) < X(pigs) + 1, $"gässen på {X(geese)}, kavalleriet på {X(pigs)}");
        Assert.InRange(X(pigs) - X(rakes), -5, 5);
    }

    /// <summary>En plats som är instängd av vatten går inte att nå. Gruppen ger upp försöket och är redo för nästa order.</summary>
    [Fact]
    public void AGroupThatCannotGetThereIsReadyForTheNextOrder()
    {
        var farm = new Farm(width: 60, height: 40);
        for (int y = 14; y <= 26; y++)
        for (int x = 34; x <= 46; x++)
            if (Math.Max(Math.Abs(x - 40), Math.Abs(y - 20)) >= 4) farm.State.Map.SetTerrain(new TilePoint(x, y), Terrain.Water);
        var rakes = Army(farm, "rafsbrigaden", 5, 10, 14);
        farm.Run(50);
        Give(farm, (CommandType.MoveGroup, rakes.Id, 40, 20));
        farm.RunUntil(() => rakes.Order == GroupOrder.Idle, 50, "redo igen");
        Give(farm, (CommandType.MoveGroup, rakes.Id, 20, 30));
        farm.RunUntil(() => rakes.Order == GroupOrder.Idle && Members(farm, rakes).All(p => Math.Abs(p.Tile.Y - 30) < 4), 400, "framme på det nya stället");
    }
}
