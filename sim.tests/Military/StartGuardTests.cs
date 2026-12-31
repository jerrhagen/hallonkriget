using Hallonkriget.Sim.Advice;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.Military;
using Hallonkriget.Sim.People;
using Hallonkriget.Sim.Tests.Campaign;

namespace Hallonkriget.Sim.Tests.Military;

/// <summary>
/// Vakten från start (guard i data/start.json och data/snabbstart.json): varje gård i en vanlig match har några räfsor från första
/// sekunden, den som ger upp bär hem sin räfsa, och datorn vaktar snåret med dem i stället för att gå till grannen.
/// </summary>
public class StartGuardTests
{
    private const int Minute = 60 * GameState.TicksPerSecond;

    private static readonly Command[] Nothing = Array.Empty<Command>();

    private static UnitDef Rakes => TestData.Game.Unit("rafsbrigaden");

    private static GameState Match(string map, bool computer = false, MatchStart start = MatchStart.Normal, Difficulty level = Difficulty.Normal, ulong seed = 5, bool first = false)
    {
        var def = TestData.Map(map);
        return GameState.NewMatch(MatchSetup.OnMap(seed, def, TestData.Game,
            def.Starts.Select((_, i) => new PlayerSetup((Faction)(i % 2), computer && (i > 0 || first), null, level)).ToArray()) with { Start = start });
    }

    private static GameState Mission(string id) => GameState.NewMatch(MatchSetup.ForMission(TestData.Game.Campaign.Find(id)!, TestData.Game));

    private static List<Person> Soldiers(GameState s, int player) =>
        s.People.Where(p => p.Owner == player && p.Role == PersonRole.Soldier && p.Unit >= 0 && !s.Data.Units[p.Unit].Hero).ToList();

    private static Building Home(GameState s, int player) => s.Buildings.First(b => b.Owner == player);

    [Theory, MemberData(nameof(QuickStartTests.Maps), MemberType = typeof(QuickStartTests))]
    public void EveryFarmHasTheSameGuardFromTheStart(string map)
    {
        foreach (var start in new[] { MatchStart.Normal, MatchStart.Quick })
        {
            var s = Match(map, start: start);
            s.Run(20 * GameState.TicksPerSecond);
            foreach (var p in s.Players)
            {
                var guard = Soldiers(s, p.Id);
                Assert.Equal(4, guard.Count);
                Assert.Equal(4, p.Watch);
                Assert.All(guard, g => Assert.Equal(Rakes.Index, g.Unit));
                // En grupp för sig, utanför dörren, och ingen har beställt den i någon loge.
                Assert.Single(guard.Select(g => g.Group).Distinct());
                Assert.All(guard, g => Assert.True(IntMathDistance(g.Tile, Home(s, p.Id).Entrance) <= 12, $"{g.Tile} är långt från {Home(s, p.Id).Entrance}"));
                Assert.Equal(0, p.Equipped[Rakes.Index]);
                Assert.NotEqual(s.HeroOf(p.Id)!.Group, guard[0].Group);
            }
        }
    }

    private static int IntMathDistance(TilePoint a, TilePoint b) => Math.Max(Math.Abs(a.X - b.X), Math.Abs(a.Y - b.Y));

    /// <summary>Uppdragen har sina egna spelplaner, en gård utan granne har ingen att vakta mot, och på ett slagfält står arméerna i kartans fil.</summary>
    [Fact]
    public void MissionsLonelyFarmsAndBattlefieldsHaveNoGuard()
    {
        foreach (var file in Directory.GetFiles(Path.Combine(ArchitectureTests.RepoRoot(), "data", "maps"), "*.json"))
        {
            var s = Match(Path.GetFileNameWithoutExtension(file));
            Assert.All(s.Players, p => Assert.Equal(s.Players.Count > 1 && !s.IsBattlefield ? 4 : 0, p.Watch));
        }
        foreach (var m in TestData.Game.Campaign.Missions) Assert.All(Mission(m.Id).Players, p => Assert.Equal(0, p.Watch));
    }

    [Fact]
    public void TheOneWhoGivesUpTakesTheRakeHome()
    {
        var s = Match("grannarna");
        s.Run(20 * GameState.TicksPerSecond);
        int rake = s.Data.GoodIndex("rafsa"), made = s.Players[0].Produced[rake];
        var man = Soldiers(s, 0)[0];
        s.HurtForTest(man, 1000);
        Assert.Equal((PersonRole.Recruit, rake), (man.Role, man.Carrying));
        Assert.Equal(3, s.Players[0].Watch);
        while (man.Job != PersonJob.Resting && s.TickCount < 3 * Minute) s.Tick(Nothing);
        // Räfsan ligger i stugan, och den är inte tillverkad en gång till.
        Assert.Equal((-1, 1, made), (man.Carrying, Home(s, 0).OutputCount(rake), s.Players[0].Produced[rake]));

        // Med en loge behövs det varken en ny rekryt eller en ny räfsa: han går dit själv, och bärarna kommer med räfsan.
        var logen = s.Data.Building("logen");
        var spot = s.FindSpot(0, logen, Home(s, 0))!.Value;
        s.Tick(new[] { new Command(s.TickCount, 0, CommandType.PlaceBuilding, logen.Index, spot.X, spot.Y) });
        var barn = s.Buildings[^1];
        barn.CompleteAtOnce(Array.Empty<GoodAmount>());
        s.Tick(new[] { new Command(s.TickCount, 0, CommandType.OrderUnits, barn.Id, Rakes.Index, 1) });
        while (man.Role != PersonRole.Soldier && s.TickCount < 15 * Minute)
        {
            foreach (var p in s.People) if (p.Owner == 0) p.Mood = s.MaxMood(p);
            s.Tick(Nothing);
        }
        Assert.Equal((PersonRole.Soldier, Rakes.Index), (man.Role, man.Unit));
        Assert.Equal((0, made), (Home(s, 0).OutputCount(rake), s.Players[0].Produced[rake]));
    }

    /// <summary>Bara den som har en enda sak i händerna och ingen maskin: resten går fortfarande förlorat.</summary>
    [Fact]
    public void OnlyRakesAreKept()
    {
        Assert.Equal(new[] { "rafsbrigaden" }, TestData.Game.Units.Where(u => u.KeepsGear).Select(u => u.Id));
        Assert.All(TestData.Game.Units.Where(u => u.KeepsGear), u => Assert.Equal((1, 1), (u.Gear.Length, u.Recruits)));
        var s = Match("grannarna");
        var fork = s.SpawnGroupForTest(0, s.Data.Unit("hogaffelgardet"), 1, new TilePoint(40, 30));
        var man = s.People.First(p => p.Id == fork.Members[0]);
        s.HurtForTest(man, 1000);
        Assert.Equal((PersonRole.Recruit, -1), (man.Role, man.Carrying));
    }

    [Fact]
    public void InAMissionTheRakeIsGoneAsBefore()
    {
        var s = Mission(TestData.Game.Campaign.Missions[^1].Id);
        var group = s.SpawnGroupForTest(0, Rakes, 1, new TilePoint(Home(s, 0).Entrance.X, Home(s, 0).Entrance.Y + 2));
        var man = s.People.First(p => p.Id == group.Members[0]);
        s.HurtForTest(man, 1000);
        Assert.Equal((PersonRole.Recruit, -1), (man.Role, man.Carrying));
    }

    /// <summary>Innan det finns en loge går det inte att rusta någon som bär ut kaffe, och då tar vakten ingen rast. Sedan är det som vanligt.</summary>
    [Fact]
    public void TheGuardTakesNoCoffeeBreakBeforeTheBarn()
    {
        var s = Match("grannarna");
        Assert.False(s.HasCoffeeBreak(0));
        while (s.TickCount < s.Data.Combat.BreakEveryTicks + 2 * s.Data.Combat.BreakTicks)
        {
            foreach (var p in s.People) p.Mood = s.MaxMood(p);
            s.Tick(Nothing);
            Assert.DoesNotContain(s.People, p => p.CoffeeDue);
        }
        var logen = s.Data.Building("logen");
        var spot = s.FindSpot(0, logen, Home(s, 0))!.Value;
        s.Tick(new[] { new Command(s.TickCount, 0, CommandType.PlaceBuilding, logen.Index, spot.X, spot.Y) });
        Assert.False(s.HasCoffeeBreak(0));
        s.Buildings[^1].CompleteAtOnce(Array.Empty<GoodAmount>());
        Assert.True(s.HasCoffeeBreak(0));
        Assert.False(s.HasCoffeeBreak(1));
    }

    /// <summary>
    /// En dator mot någon som inte gör något: vakten går till snåret och hem igen, aldrig till grannens gård, och datorn rustar inte för
    /// att grannen har en vakt.
    /// </summary>
    [Theory, InlineData(Difficulty.Easy), InlineData(Difficulty.Normal), InlineData(Difficulty.Hard)]
    public void TheComputersGuardWatchesTheThicketAndLeavesTheNeighbourAlone(Difficulty level)
    {
        var s = Match("grannarna", computer: true, level: level);
        var plan = s.Data.Computer!.For(level);
        int most = 0, minutes = 0;
        while (s.TickCount < 16 * Minute)
        {
            s.Tick(Nothing);
            if (s.TickCount % GameState.TicksPerSecond != 0) continue;
            var guard = Soldiers(s, 1);
            int there = guard.Count(p => s.IsAtThicket(p.Tile));
            most = Math.Max(most, there);
            if (there > 0) minutes++;
            if (s.TickCount < plan.WatchFrom) Assert.Equal(0, there);
            Assert.DoesNotContain(guard, p => s.Buildings.Any(b => b.Owner == 0 && IntMathDistance(b.Entrance, p.Tile) < 15));
        }
        Assert.Equal(plan.Watch, most);
        Assert.True(minutes > 3 * 60, $"bara {minutes} sekunder vid snåret");
        Assert.False(s.Computer(1)!.WasAttacked);
        Assert.False(s.Computer(1)!.StoodReady);
        Assert.False(s.Computer(1)!.Behind);
    }

    /// <summary>På lätt står ingen kvar i snåret när logen är byggd: dit kommer den igen när den brukar.</summary>
    [Fact]
    public void AnEasyComputerGoesHomeWhenTheBarnStands()
    {
        var s = Match("grannarna", computer: true, level: Difficulty.Easy);
        while (!s.Buildings.Any(b => b.Owner == 1 && b.Def.Barracks && b.Stage == BuildingStage.Done)) s.Run(10);
        s.Run(20);
        Assert.Empty(s.Computer(1)!.Guard);
        s.Run(3 * Minute);
        Assert.DoesNotContain(Soldiers(s, 1), p => s.IsAtThicket(p.Tile));
    }

    /// <summary>Den som går till datorns gård med sina fyra möter vakten, och har inte börjat kriget: datorn anfaller inte tidigare för det.</summary>
    [Fact]
    public void AVisitWithTheGuardIsNotAWar()
    {
        var s = Match("grannarna", computer: true);
        s.Run(10);
        var door = Home(s, 1).Entrance;
        s.Tick(new[] { new Command(s.TickCount, 0, CommandType.AttackBuilding, Soldiers(s, 0)[0].Group, Home(s, 1).Id) });
        bool fought = false;
        while (s.TickCount < 12 * Minute)
        {
            s.Tick(Nothing);
            fought |= Soldiers(s, 1).Any(p => p.Foe >= 0 && IntMathDistance(p.Tile, door) < 25);
        }
        Assert.True(fought);
        Assert.False(s.Computer(1)!.WasAttacked);
        Assert.False(Home(s, 1).IsTaken);
    }

    /// <summary>
    /// Rusningen: med gubben och alla fyra på grannens stuga från första minuten vann man på två minuter. Vakten tar hus först när gården
    /// har en loge.
    /// </summary>
    [Fact]
    public void TheGuardTakesNoHousesBeforeTheBarn()
    {
        var s = Match("grannarna");
        s.Run(10);
        foreach (var p in s.People.Where(p => p.Owner == 1 && p.Role == PersonRole.Soldier).ToList()) Field.Put(s, p, new TilePoint(Home(s, 0).Entrance.X - 2, Home(s, 0).Entrance.Y + 6));
        var door = Home(s, 1).Entrance;
        foreach (var p in Soldiers(s, 0)) Field.Put(s, p, new TilePoint(door.X, door.Y + 1));
        void Stand(int seconds)
        {
            for (int i = 0; i < seconds * GameState.TicksPerSecond; i++)
            {
                foreach (var p in Soldiers(s, 0)) p.Mood = s.MaxMood(p);
                s.Tick(Nothing);
            }
        }
        Assert.True(s.HasOnlyTheWatch(0));
        s.Tick(new[] { new Command(s.TickCount, 0, CommandType.AttackBuilding, Soldiers(s, 0)[0].Group, Home(s, 1).Id) });
        Stand(120);
        Assert.False(Home(s, 1).IsTaken);
        Assert.Equal(-1, s.Winner);
        s.PlaceForTest(0, s.Data.Building("logen"), new TilePoint(Home(s, 0).Origin.X + 8, Home(s, 0).Origin.Y + 8)).CompleteAtOnce(Array.Empty<GoodAmount>());
        Assert.False(s.HasOnlyTheWatch(0));
        Stand(120);
        Assert.True(Home(s, 1).IsTaken);
    }
}
