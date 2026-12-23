using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.Military;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Sim.Tests.Ai;

/// <summary>
/// Datorns anfall med flera grannar och på långa avstånd: djuren väntar i logen, de långsamma går först, ingen ger sig
/// av strax före kafferasten, och när en granne är ute går armén hem innan den tar sig an nästa.
/// </summary>
public class ComputerAttackTests
{
    private const int Minute = 60 * GameState.TicksPerSecond;

    /// <summary>Datorn längst i väster, och två grannar som inte gör något, på 36 och 90 rutors avstånd.</summary>
    private static GameState ThreeFarms()
    {
        var s = GameState.NewMatch(new MatchSetup(5, 120, 40, new[]
        {
            new PlayerSetup(Faction.Torpet, true, new TilePoint(8, 14)),
            new PlayerSetup(Faction.Storgarden, false, new TilePoint(44, 14)),
            new PlayerSetup(Faction.Storgarden, false, new TilePoint(98, 14)),
        }, TestData.Game));
        s.Computer(0)!.NextStep = 10_000;
        return s;
    }

    private static Building Home(GameState s, int player) => s.Buildings.First(b => b.Owner == player);

    private static Building Barn(GameState s, params (string Good, int Count)[] stock)
    {
        var barn = s.PlaceForTest(0, s.Data.Building("logen"), new TilePoint(16, 8));
        barn.CompleteAtOnce(Array.Empty<GoodAmount>());
        foreach (var (good, count) in stock)
            for (int i = 0; i < count; i++) Assert.True(barn.PutInput(s.Data.GoodIndex(good)));
        return barn;
    }

    private static void Squad(GameState s, string unit, int count, int x, int y)
    {
        for (int i = 0; i < count; i++) s.SpawnSoldier(0, s.Data.Unit(unit), new TilePoint(x + i % 5, y + i / 5));
    }

    private static int Count(GameState s, string unit) => s.People.Count(p => p.Owner == 0 && p.Unit == s.Data.Unit(unit).Index);

    /// <summary>Ett tick, där ingen blir hungrig och datorn alltid har kaffe.</summary>
    private static void Tick(GameState s)
    {
        if (s.TickCount % 100 == 0)
        {
            foreach (var p in s.People) p.Mood = s.MaxMood(p);
            if (s.Stored(0, s.Data.GoodIndex("kaffe")) < 10) Home(s, 0).PutInput(s.Data.GoodIndex("kaffe"));
        }
        s.Tick(Array.Empty<Command>());
    }

    private static void RunTo(GameState s, int tick)
    {
        while (s.TickCount < tick) Tick(s);
    }

    private static void RunUntil(GameState s, Func<bool> done, int max, string what)
    {
        for (int i = 0; i < max && !done(); i++) Tick(s);
        Assert.True(done(), $"efter {max} tick: inte {what}");
    }

    [Fact]
    public void TheAnimalsStayInTheBarnUntilTheAttack()
    {
        var s = ThreeFarms();
        Barn(s, ("gas", 10));
        Squad(s, "hogaffelgardet", 10, 10, 22);
        RunTo(s, 31 * Minute);
        Assert.Equal(0, Count(s, "gasskvadronen"));
        Assert.False(s.Computer(0)!.Attacking);

        // Med tio till är de 20, och de 10 gässen i logen räknas med.
        Squad(s, "hogaffelgardet", 10, 10, 28);
        RunUntil(s, () => s.Computer(0)!.Attacking, 200, "till anfall");
        Assert.Equal(10, Count(s, "gasskvadronen"));
        RunUntil(s, () => s.Groups.Any(g => g.Unit == s.Data.Unit("gasskvadronen").Index && g.Order != GroupOrder.Idle), 3 * Minute, "gässen är med i vågen");
    }

    [Fact]
    public void TheAnimalsComeOutWhenTheEnemyIsHere()
    {
        var s = ThreeFarms();
        Barn(s, ("gas", 10));
        RunTo(s, 100);
        Assert.Equal(0, Count(s, "gasskvadronen"));
        s.SpawnSoldier(1, s.Data.Unit("rafsbrigaden"), new TilePoint(22, 16));
        RunTo(s, 200);
        Assert.Equal(10, Count(s, "gasskvadronen"));
    }

    [Fact]
    public void TheSlowLeaveFirstAndEveryoneArrivesTogether()
    {
        var s = ThreeFarms();
        // Den närmaste grannen är redan ute, så det är långt till nästa.
        s.Players[1].Defeated = true;
        RunTo(s, 31 * Minute);
        Squad(s, "hogaffelgardet", 20, 10, 22);
        Squad(s, "flaskkavalleriet", 5, 18, 22);
        s.SpawnSoldier(0, s.Data.Unit("vedkatapulten"), new TilePoint(18, 26));
        var ai = s.Computer(0)!;
        RunUntil(s, () => ai.Attacking, 2 * Minute, "till anfall");
        Group Of(string unit) => s.Groups.First(g => g.Owner == 0 && !g.IsEmpty && g.Unit == s.Data.Unit(unit).Index);
        int Left(string unit)
        {
            RunUntil(s, () => Of(unit).Order == GroupOrder.Move, 5 * Minute, $"{unit} går");
            return s.TickCount;
        }
        int catapult = Left("vedkatapulten"), forks = Left("hogaffelgardet"), pigs = Left("flaskkavalleriet");
        Assert.True(catapult < forks && forks < pigs, $"{catapult}, {forks}, {pigs}");
        int Arrived(string unit) => Of(unit).Order == GroupOrder.Idle ? s.TickCount : -1;
        var arrived = new Dictionary<string, int>();
        RunUntil(s, () =>
        {
            foreach (var unit in new[] { "vedkatapulten", "hogaffelgardet", "flaskkavalleriet" })
                if (!arrived.ContainsKey(unit) && Arrived(unit) >= 0) arrived[unit] = s.TickCount;
            return arrived.Count == 3;
        }, 5 * Minute, "alla framme vid samlingsplatsen");
        Assert.True(arrived.Values.Max() - arrived.Values.Min() <= 15 * GameState.TicksPerSecond, $"går {catapult}, {forks}, {pigs}; framme {string.Join(", ", arrived)}");
    }

    /// <summary>Den som går strax före rasten blir stående framför fienden. Datorn dricker kaffet hemma och går sedan.</summary>
    [Theory]
    [InlineData(31, 32)]
    [InlineData(37, 42)]
    public void NobodyLeavesJustBeforeTheCoffeeBreak(int armyAt, int latest)
    {
        var s = ThreeFarms();
        RunTo(s, armyAt * Minute + Minute / 2);
        Squad(s, "hogaffelgardet", 20, 10, 22);
        Squad(s, "rafsbrigaden", 10, 18, 22);
        RunUntil(s, () => s.Computer(0)!.Attacking, 6 * Minute, "till anfall");
        Assert.InRange(s.TickCount / Minute, latest == 32 ? 31 : 41, latest);
    }

    /// <summary>
    /// Är grannen ute går armén hem, äter och samlar sig. Den går inte vidare med dem som råkar vara kvar, och så
    /// länge grannen har folk kvar går den inte till någon annan.
    /// </summary>
    [Fact]
    public void AfterOneNeighbourTheArmyGoesHomeBeforeTheNext()
    {
        var s = ThreeFarms();
        var ai = s.Computer(0)!;
        RunTo(s, 31 * Minute);
        Squad(s, "hogaffelgardet", 30, 10, 22);
        RunUntil(s, () => ai.Attacking, 2 * Minute, "till anfall");
        Assert.Equal(1, ai.Against);
        while (!s.Players[1].Defeated)
        {
            Assert.DoesNotContain(s.Groups, g => g.Owner == 0 && !g.IsEmpty && g.Order == GroupOrder.AttackBuilding && s.Buildings[g.Target].Owner == 2);
            Tick(s);
            Assert.True(s.TickCount < 50 * Minute, "grannen ska vara ute");
        }
        RunUntil(s, () => !ai.Attacking, 2 * GameState.TicksPerSecond, "slut på anfallet");
        RunUntil(s, () => ai.Attacking, 15 * Minute, "nästa anfall");
        Assert.Equal(2, ai.Against);
        Assert.All(s.Groups.Where(g => g.Owner == 0 && !g.IsEmpty && g.Unit == s.Data.Unit("hogaffelgardet").Index),
            g => Assert.True(GameState.Chebyshev(g.Anchor, Home(s, 0).Entrance) < 20, $"grupp {g.Id} står på {g.Anchor}"));
    }
}
