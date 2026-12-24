using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.Military;
using Hallonkriget.Sim.People;
using Hallonkriget.Sim.Tests.Campaign;

namespace Hallonkriget.Sim.Tests.Ai;

/// <summary>
/// Datorns beredskap (F7a): den som ser att grannen har byggt en loge skaffar sin egen och beställer en första trupp i kön. Förut
/// hade en normal dator inga soldater före minut 35, och sex räfsor vid minut 20 slog ut den varje gång.
/// </summary>
public class ComputerAlarmTests
{
    private const int Minute = 60 * GameState.TicksPerSecond;

    /// <summary>En människa som inte gör något, mot en dator på normal.</summary>
    private static GameState Against(int seed, Difficulty level = Difficulty.Normal) => GameState.NewMatch(MatchSetup.OnMap((ulong)(500 + seed), TestData.Map("grannarna"), TestData.Game,
        new PlayerSetup(seed % 2 == 0 ? Faction.Torpet : Faction.Storgarden, false), new PlayerSetup(seed % 2 == 0 ? Faction.Storgarden : Faction.Torpet, true, null, level)));

    private static Building? Barn(GameState s, int player) => s.Buildings.FirstOrDefault(b => b.Owner == player && b.Def.Barracks);

    private static void BuildABarnAt(GameState s, int tick)
    {
        s.Run(tick - s.TickCount);
        var barn = s.Data.Building("logen");
        var spot = s.FindSpot(0, barn, s.Buildings.First(b => b.Owner == 0))!.Value;
        s.Tick(new[] { new Command(s.TickCount, 0, CommandType.PlaceBuilding, barn.Index, spot.X, spot.Y) });
        s.Buildings[^1].CompleteAtOnce(Array.Empty<Hallonkriget.Sim.Data.GoodAmount>());
    }

    [Fact]
    public void TheComputerArmsWhenTheNeighbourDoes()
    {
        var quiet = Against(0);
        quiet.Run(16 * Minute);
        Assert.Null(Barn(quiet, 1));

        var s = Against(0);
        BuildABarnAt(s, 12 * Minute);
        // Först snickarboden, som gör räfsorna, och i nästa steg av byggordningen logen.
        s.Run(3 * Minute);
        Assert.NotNull(Barn(s, 1));
        while (Barn(s, 1)!.Stage != BuildingStage.Done && s.TickCount < 20 * Minute) s.Run(10);
        s.Run(20);
        // Beställningen står i logens kö, som en spelares.
        Assert.Contains(Barn(s, 1)!.Orders, o => s.Data.Units[o.Unit].Id == "rafsbrigaden");
        while (!s.Computer(1)!.StoodReady && s.TickCount < 30 * Minute) s.Run(10);
        Assert.True(s.ArmySize(1) >= s.Data.Computer!.Normal.Squad, $"{s.ArmySize(1)} soldater minut {s.TickCount / Minute}");
        Assert.Empty(Barn(s, 1)!.Orders);
    }

    /// <summary>Lätt märker det först när grannen har soldater.</summary>
    [Fact]
    public void AnEasyComputerWaitsUntilItSeesSoldiers()
    {
        var s = Against(1, Difficulty.Easy);
        BuildABarnAt(s, 12 * Minute);
        s.Run(Minute);
        Assert.Null(Barn(s, 1));
        s.SpawnGroupForTest(0, s.Data.Unit("rafsbrigaden"), 4, new TilePoint(s.Buildings[0].Entrance.X, s.Buildings[0].Entrance.Y + 3));
        s.Run(Minute);
        Assert.NotNull(Barn(s, 1));
    }

    /// <summary>Sex räfsor vid minut 20, med logen åtta minuter tidigare: av 256 frön klarade datorn 86 procent. Före larmet inget.</summary>
    [Fact]
    public void SixEarlyRakesDoNotWinTheMatch()
    {
        var survived = new bool[16];
        Parallel.For(0, survived.Length, i =>
        {
            var s = Against(i);
            BuildABarnAt(s, 12 * Minute);
            s.Run(8 * Minute);
            var home = s.Buildings[0];
            var rakes = s.SpawnGroupForTest(0, s.Data.Unit("rafsbrigaden"), 6, new TilePoint(home.Entrance.X + 6, home.Entrance.Y + 4));
            for (int sec = 0; sec < 15 * 60 && !rakes.IsEmpty && !s.Players[1].Defeated; sec++)
            {
                if (sec % 5 == 0 && rakes.Order == GroupOrder.Idle && s.EnemyBuildingToTake(0, home) is { } target)
                    s.Tick(new[] { new Command(s.TickCount, 0, CommandType.AttackBuilding, rakes.Id, target.Id) });
                s.Run(10);
            }
            survived[i] = !s.Players[1].Defeated && s.Winner < 0;
        });
        Assert.True(survived.Count(x => x) >= 12, $"{survived.Count(x => x)} av {survived.Length}");
    }
}
