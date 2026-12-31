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
    private static GameState Against(int seed, Difficulty level = Difficulty.Normal) => GameState.NewMatch(MatchSetup.OnMap((ulong)(500 + seed), TestData.Map("grannarna"), TestData.NoGuard,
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
        Assert.True(s.ArmySize(1) >= s.Data.Computer!.Normal.SquadLeast, $"{s.ArmySize(1)} soldater minut {s.TickCount / Minute}");
        Assert.Empty(Barn(s, 1)!.Orders);
    }

    /// <summary>
    /// Truppen växer med det grannen har. En ny spelare som har byggt sin första loge möter en handfull, och den som lär upp nio
    /// rekryter möter tio.
    /// </summary>
    [Theory, InlineData(0), InlineData(5), InlineData(9)]
    public void TheFirstTroopIsAsLargeAsTheNeighboursAndOneMore(int recruits)
    {
        var s = Against(0);
        BuildABarnAt(s, 22 * Minute);
        for (int i = 0; i < recruits; i++) s.SpawnPerson(0, PersonRole.Recruit, s.Buildings[^1].Entrance);
        while (!s.Computer(1)!.StoodReady && s.TickCount < 45 * Minute) s.Run(10);
        var level = s.Data.Computer!.Normal;
        Assert.True(s.Computer(1)!.Behind);
        Assert.InRange(s.ArmySize(1), Math.Max(level.SquadLeast, recruits + 1), Math.Max(level.SquadLeast, recruits + 1) + 1);
        Assert.InRange(level.SquadFor(true, 30), level.SquadBehind, level.SquadBehind);
    }

    /// <summary>En lagkamrat som bygger en loge är inget hot, och hens soldater på besök är inga fiender.</summary>
    [Fact]
    public void ATeammateWhoArmsIsNoAlarm()
    {
        foreach (bool friend in new[] { true, false })
        {
            // Datorn är spelare 1. Den som rustar är spelare 0, i samma lag eller i det andra.
            var s = GameState.NewMatch(MatchSetup.OnMap(500, TestData.Map("hallonbacken"), TestData.Game, Enumerable.Range(0, 4)
                .Select(i => new PlayerSetup(i % 2 == 0 ? Faction.Torpet : Faction.Storgarden, i == 1, Team: (byte)(i == 1 || (i == 0) == friend ? 1 : 2))).ToArray()));
            Assert.Equal(friend, s.AreTeammates(0, 1));
            BuildABarnAt(s, 12 * Minute);
            var door = s.Buildings.First(b => b.Owner == 1).Entrance;
            if (friend) s.SpawnGroupForTest(0, s.Data.Unit("rafsbrigaden"), 6, new TilePoint(door.X, door.Y + 4));
            s.Run(3 * Minute);
            Assert.Equal(!friend, Barn(s, 1) is not null);
        }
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

    /// <summary>Sex räfsor vid minut 21, med logen åtta minuter tidigare. Före larmet klarade datorn ingen sådan match.</summary>
    [Fact]
    public void SixEarlyRakesDoNotWinTheMatch()
    {
        int survived = Raid(16, 21, 6);
        Assert.True(survived >= 12, $"{survived} av 16");
    }

    /// <summary>
    /// Tio räfsor vid minut 31, med logen åtta minuter tidigare och rekryterna upplärda en i taget. Det slog ut datorn i 41 procent
    /// av 256 matcher: rekryterna började läras upp först när dess egen loge var klar vid minut 26, och de första sex räfsorna gick
    /// till hallonsnåret. Nu är det två procent. Minuten är vald efter rasten vid 30, då försvararna är som sämst.
    /// </summary>
    [Fact]
    public void TenRakesDoNotWinTheMatch()
    {
        int survived = Raid(24, 31, 10);
        Assert.True(survived >= 21, $"{survived} av 24");
    }

    /// <summary>Rekryterna till den första truppen lärs upp medan logen byggs, och står utanför när den är klar.</summary>
    [Fact]
    public void RecruitsAreTrainedWhileTheBarnIsBuilt()
    {
        foreach (int seed in new[] { 0, 1 })
        {
            var s = Against(seed);
            BuildABarnAt(s, 22 * Minute);
            while (Barn(s, 1)?.Stage != BuildingStage.Done && s.TickCount < 30 * Minute) s.Run(10);
            int recruits = s.People.Count(p => p.Owner == 1 && p.Role == PersonRole.Recruit);
            Assert.True(recruits >= 2, $"frö {seed}: {recruits} rekryter när logen blev klar minut {s.TickCount / Minute}");
        }
    }

    /// <summary>
    /// Den överrumplade datorn skickar ingen till hallonsnåret förrän den första truppen är fulltalig, och den truppen är större än
    /// den som en dator har redo när grannen rustar samtidigt.
    /// </summary>
    [Fact]
    public void TheFirstTroopStaysHomeUntilItIsComplete()
    {
        foreach (int seed in new[] { 0, 1, 2, 3 })
        {
            var s = Against(seed);
            BuildABarnAt(s, 22 * Minute);
            for (int i = 0; i < 12; i++) s.SpawnPerson(0, PersonRole.Recruit, s.Buildings[^1].Entrance);
            var ai = s.Computer(1)!;
            var home = s.Buildings.First(b => b.Owner == 1).Entrance;
            int most = 0;
            while (!ai.StoodReady && s.TickCount < 45 * Minute)
            {
                s.Run(10);
                Assert.True(ai.Behind || s.TickCount < 22 * Minute + 3 * GameState.TicksPerSecond, $"frö {seed}: inte överrumplad");
                most = Math.Max(most, s.ArmySize(1));
                var away = s.Groups.FirstOrDefault(g => g.Owner == 1 && !g.IsEmpty && Math.Max(Math.Abs(g.Anchor.X - home.X), Math.Abs(g.Anchor.Y - home.Y)) > 25);
                Assert.True(away is null || ai.StoodReady, $"frö {seed}: {s.ArmySize(1)} soldater, och en grupp är på väg bort minut {s.TickCount / Minute}");
            }
            Assert.True(ai.StoodReady && most >= s.Data.Computer!.Normal.SquadBehind, $"frö {seed}: {most} soldater minut {s.TickCount / Minute}");
        }
    }

    /// <summary>Två datorer bygger sina loger ungefär samtidigt, så ingen av dem är överrumplad, och matchen dem emellan är som förut.</summary>
    [Fact]
    public void TwoComputersDoNotSurpriseEachOther()
    {
        var behind = new bool[8];
        Parallel.For(0, behind.Length, i =>
        {
            var s = GameState.NewMatch(MatchSetup.OnMap((ulong)(500 + i), TestData.Map("grannarna"), TestData.Game,
                new PlayerSetup(Faction.Torpet, true), new PlayerSetup(Faction.Storgarden, true)));
            while (s.TickCount < 40 * Minute && !(Barn(s, 0)?.Stage == BuildingStage.Done && Barn(s, 1)?.Stage == BuildingStage.Done)) s.Run(10);
            behind[i] = s.Computer(0)!.Behind || s.Computer(1)!.Behind;
        });
        Assert.True(behind.Count(b => b) <= 1, $"{behind.Count(b => b)} av {behind.Length}");
    }

    /// <summary>Så många matcher klarar datorn när grannen har byggt sin loge åtta minuter innan räfsorna kommer. De tar hus tills de är slut.</summary>
    private static int Raid(int matches, int minute, int count)
    {
        var survived = new bool[matches];
        Parallel.For(0, matches, i =>
        {
            var s = Against(i);
            BuildABarnAt(s, (minute - 8) * Minute);
            // Folket lärs upp en i taget, så att datorn ser dem komma. Själva anfallet görs av mätta räfsor på en gång.
            var recruits = new List<Person>();
            for (int k = 0; k < count; k++)
            {
                s.Run(8 * Minute / (count + 1));
                recruits.Add(s.SpawnPerson(0, PersonRole.Recruit, s.Buildings.First(b => b.Owner == 0 && b.Def.Barracks).Entrance));
            }
            s.Run(minute * Minute - s.TickCount);
            foreach (var p in recruits) s.RemovePerson(p);
            var home = s.Buildings[0];
            var rakes = s.SpawnGroupForTest(0, s.Data.Unit("rafsbrigaden"), count, new TilePoint(home.Entrance.X + 6, home.Entrance.Y + 4));
            for (int sec = 0; sec < 15 * 60 && !rakes.IsEmpty && !s.Players[1].Defeated; sec++)
            {
                if (sec % 5 == 0 && rakes.Order == GroupOrder.Idle && s.EnemyBuildingToTake(0, home) is { } target)
                    s.Tick(new[] { new Command(s.TickCount, 0, CommandType.AttackBuilding, rakes.Id, target.Id) });
                s.Run(10);
            }
            survived[i] = !s.Players[1].Defeated && s.Winner < 0;
        });
        return survived.Count(x => x);
    }

    /// <summary>
    /// Cyklisterna är snabba men orkar inte försvara en gård. Gjorde datorn dem av sina första rekryter slog tolv räfsor vid minut 35
    /// ut Storgården i 47 procent av 1024 matcher, mot 32 utan dem. Nu går räfsorna före tills det finns några som försvarar gården.
    /// </summary>
    [Fact]
    public void BicyclesWaitUntilTheFarmIsGuarded()
    {
        var plan = TestData.Game.Computer!.Army.Single(a => a.Unit == TestData.Game.Unit("cykelkaren").Index);
        var early = new string?[12];
        var rode = new bool[early.Length];
        Parallel.For(0, early.Length, i =>
        {
            // Jämna frön: datorn är Storgården. Grannen rustar vid minut 27, som i mätningen.
            var s = Against(2 * i);
            BuildABarnAt(s, 27 * Minute);
            int most = 0;
            while (s.TickCount < 60 * Minute && !rode[i])
            {
                s.Tick(Array.Empty<Command>());
                most = Math.Max(most, s.ArmySize(1));
                rode[i] = s.People.Any(p => p.Owner == 1 && p.Unit == plan.Unit);
                if (rode[i] && most < plan.After) early[i] = $"frö {2 * i}: cyklist minut {s.TickCount / Minute}, gården har haft högst {most} soldater";
            }
        });
        Assert.True(early.All(e => e is null), string.Join("\n", early.Where(e => e is not null)));
        Assert.True(rode.Count(r => r) >= 3, $"cyklister i {rode.Count(r => r)} av {rode.Length} matcher");
    }
}
