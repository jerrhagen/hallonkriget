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
}
