using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.Military;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Sim.Tests.Ai;

/// <summary>
/// Datorns anfall med flera grannar och på långa avstånd: de långsamma går först, ingen ger sig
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
        }, TestData.NoGuard));
        s.Computer(0)!.NextStep = 10_000;
        return s;
    }

    private static Building Home(GameState s, int player) => s.Buildings.First(b => b.Owner == player);

    private static void Squad(GameState s, string unit, int count, int x, int y, byte owner = 0)
    {
        for (int i = 0; i < count; i++) s.SpawnSoldier(owner, s.Data.Unit(unit), new TilePoint(x + i % 5, y + i / 5));
    }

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
        // Grannen har folk kvar, annars går datorn direkt.
        Squad(s, "rafsbrigaden", 18, 50, 22, owner: 1);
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

    /// <summary>Alla hus är tagna men gubben står kvar: han är inte utslagen än, och då går armén efter honom.</summary>
    [Fact]
    public void ANeighbourWithNothingLeftButSoldiersIsHuntedDown()
    {
        var s = ThreeFarms();
        s.Players[2].Defeated = true;
        Home(s, 1).Plunder(0);
        RunTo(s, 31 * Minute);
        if (!Home(s, 1).IsTaken) Home(s, 1).Plunder(0);
        Squad(s, "hogaffelgardet", 30, 10, 22);
        var ai = s.Computer(0)!;
        RunUntil(s, () => ai.Attacking || s.Winner >= 0, 3 * Minute, "till anfall");
        Assert.True(s.Winner == 0 || ai.Against == 1);
        RunUntil(s, () => s.Winner == 0, 15 * Minute, "grannen är ute");
    }

    /// <summary>Har fienden inga soldater kvar tar grupperna var sitt hus. Förut gick alla till samma dörr, och slutet drog ut på tiden (F7a).</summary>
    [Fact]
    public void ABeatenFarmIsTakenHouseByHouse()
    {
        var s = ThreeFarms();
        s.Players[2].Defeated = true;
        foreach (var id in new[] { "logen", "boden", "boden" })
        {
            var spot = s.FindSpot(1, s.Data.Building(id), Home(s, 1))!.Value;
            s.Tick(new[] { new Command(s.TickCount, 1, CommandType.PlaceBuilding, s.Data.Building(id).Index, spot.X, spot.Y) });
            s.Buildings[^1].CompleteAtOnce(Array.Empty<GoodAmount>());
        }
        RunTo(s, 31 * Minute);
        for (int k = 0; k < 3; k++) s.SpawnGroupForTest(0, s.Data.Unit("hogaffelgardet"), 10, new TilePoint(10 + 6 * k, 22));
        RunUntil(s, () => s.Computer(0)!.Attacking, 2 * Minute, "till anfall");
        int Targets() => s.Groups.Where(g => g.Owner == 0 && !g.IsEmpty && g.Order == GroupOrder.AttackBuilding).Select(g => g.Target).Distinct().Count();
        RunUntil(s, () => Targets() >= 2, 8 * Minute, "två hus på en gång");
    }
}
