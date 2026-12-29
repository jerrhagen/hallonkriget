using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.Military;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Sim.Tests.Stability;

/// <summary>
/// Vakthunden och den som står vid en fiendes dörr. En ny försvarare ur logen låter minuten vid dörren börja om, och en
/// vedkatapult som väntar där slåss inte själv. På Myrbacken stod en så i sju och en halv minut innan logen togs, och det var
/// en belägring och inget som hade fastnat.
/// </summary>
public class SiegeWatchTests
{
    private const int Second = GameState.TicksPerSecond, Minute = 60 * Second;

    /// <summary>Tio räfsor och en vedkatapult ska ta logen. De är mätta hela tiden, så att bara dörren avgör.</summary>
    private static (Farm Farm, Building Barn, Watchdog Dog) Siege()
    {
        var farm = new Farm(start: new TilePoint(5, 5));
        var s = farm.State;
        var barn = farm.PlaceDone("logen", 18, 14);
        var rakes = s.NewGroupForTest(1, farm.Data.Unit("rafsbrigaden"), new TilePoint(barn.Entrance.X, 24), facing: 0, columns: 5);
        for (int i = 0; i < 10; i++) s.SpawnSoldierIn(rakes, farm.Data.Unit("rafsbrigaden"));
        var catapult = s.SpawnSoldier(1, farm.Data.Unit("vedkatapulten"), new TilePoint(barn.Entrance.X + 6, 26));
        farm.Run(2);
        SendTheHeroAway(farm);
        farm.Run(300);
        farm.Command(CommandType.AttackBuilding, rakes.Id, barn.Id, player: 1);
        farm.Command(CommandType.AttackBuilding, catapult.Group, barn.Id, player: 1);
        return (farm, barn, new Watchdog(s));
    }

    private static void SendTheHeroAway(Farm farm)
    {
        foreach (var hero in farm.State.People.Where(p => p.Owner == 0 && p.Role == PersonRole.Soldier)) farm.Command(CommandType.MoveGroup, hero.Group, 3, 27);
    }

    /// <summary>Så länge en ny räfsa kommer ut ur logen var fyrtionde sekund går den inte att ta.</summary>
    private static void Hold(Farm farm, Building barn, Watchdog dog, int ticks)
    {
        var s = farm.State;
        for (int t = 1; t <= ticks; t++)
        {
            if (t % (40 * Second) == 0) s.SpawnSoldier(0, farm.Data.Unit("rafsbrigaden"), barn.Entrance);
            foreach (var p in s.People) if (p.Role == PersonRole.Soldier && p.Owner == 1 && p.CombatTicks == 0) p.Mood = Math.Max(p.Mood, s.MaxMood(p) * 3 / 4);
            farm.Run(1);
            if (t % Second == 0) dog.Look();
        }
        Assert.False(barn.IsTaken, "logen blev tagen, så det här är ingen belägring");
    }

    [Fact]
    public void TheOneWhoWaitsAtABesiegedDoorIsNotStuck()
    {
        var (farm, barn, dog) = Siege();
        Hold(farm, barn, dog, 12 * Minute);
        Assert.DoesNotContain(dog.Found, f => f.StartsWith("[grupp]"));
    }

    /// <summary>En belägring som aldrig tar slut är inte som den ska.</summary>
    [Fact]
    public void ASiegeThatNeverEndsIsFound()
    {
        var (farm, barn, dog) = Siege();
        Hold(farm, barn, dog, 25 * Minute);
        Assert.Contains(dog.Found, f => f.StartsWith("[grupp]"));
    }

    /// <summary>
    /// En gås som ska ta en bod står vid dörren hur länge som helst, för djur tar inga hus och klockan går aldrig. Och en räfsa
    /// vars klocka hela tiden stannar på noll har fastnat, också när ingen försvarar huset.
    /// </summary>
    [Theory]
    [InlineData("gasskvadronen", false)]
    [InlineData("rafsbrigaden", true)]
    public void TheOneWhoIsStuckAtADoorIsStillFound(string unit, bool stopTheClock)
    {
        var farm = new Farm(start: new TilePoint(5, 5));
        var s = farm.State;
        var store = farm.PlaceDone("boden", 18, 14);
        var stuck = s.SpawnSoldier(1, farm.Data.Unit(unit), new TilePoint(store.Entrance.X, 24));
        farm.Run(2);
        SendTheHeroAway(farm);
        farm.Run(300);
        farm.Command(CommandType.AttackBuilding, stuck.Group, store.Id, player: 1);
        farm.RunUntil(() => GameState.Chebyshev(stuck.Tile, store.Entrance) <= 1, 3000, "vid dörren");
        var dog = new Watchdog(s);
        // De första minuterna kör räfsan hem dem som kommer till boden, och då står den inte stilla.
        for (int t = 1; t <= 11 * Minute; t++)
        {
            stuck.Mood = s.MaxMood(stuck);
            farm.Run(1);
            if (stopTheClock) store.CaptureTicks = 0;
            if (t % Second == 0) dog.Look();
        }
        Assert.False(store.IsTaken);
        Assert.Contains(dog.Found, f => f.StartsWith("[grupp]") && f.Contains("boden"));
    }
}
