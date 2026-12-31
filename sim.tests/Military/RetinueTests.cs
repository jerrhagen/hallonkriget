using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.Military;
using Hallonkriget.Sim.People;
using Hallonkriget.Sim.Places;
using Hallonkriget.Sim.Tests.Campaign;

namespace Hallonkriget.Sim.Tests.Military;

/// <summary>
/// Algots och Holgers följe (retinue i data/units.json): finns från start i en vanlig match, tar inga hus, räknas inte i snåret och
/// kommer tillbaka när det har vilat. Datorns går med gubben till platserna och aldrig till grannens gård.
/// </summary>
public class RetinueTests
{
    private const int Second = GameState.TicksPerSecond, Minute = 60 * Second;

    private static readonly Command[] Nothing = Array.Empty<Command>();

    private static UnitDef Unit => TestData.Game.Unit("foljet");

    private static GameState Match(string map, bool computer = false, bool places = true, Difficulty level = Difficulty.Normal, ulong seed = 5, MatchStart start = MatchStart.Normal)
    {
        var def = TestData.Map(map);
        return GameState.NewMatch(MatchSetup.OnMap(seed, def, TestData.Game, def.Starts.Select((_, i) => new PlayerSetup((Faction)(i % 2), computer && i > 0, null, level)).ToArray()) with
        {
            Start = start,
            Places = places ? PlaceRule.Places : PlaceRule.None,
        });
    }

    private static List<Person> Of(GameState s, int player) => s.People.Where(p => p.Owner == player && p.Unit == Unit.Index).ToList();
    private static Building Home(GameState s, int player) => s.Buildings.First(b => b.Owner == player);
    private static int Apart(TilePoint a, TilePoint b) => Math.Max(Math.Abs(a.X - b.X), Math.Abs(a.Y - b.Y));

    [Theory, MemberData(nameof(QuickStartTests.Maps), MemberType = typeof(QuickStartTests))]
    public void EveryFarmHasItsOwnFromTheStart(string map)
    {
        foreach (var start in new[] { MatchStart.Normal, MatchStart.Quick })
        {
            var s = Match(map, start: start);
            s.Run(20 * Second);
            foreach (var p in s.Players)
            {
                var own = Of(s, p.Id);
                Assert.Equal(4, own.Count);
                Assert.Single(own.Select(g => g.Group).Distinct());
                Assert.All(own, g => Assert.True(Apart(g.Tile, Home(s, p.Id).Entrance) <= 12, $"{g.Tile} är långt från {Home(s, p.Id).Entrance}"));
                // Ingen armé och ingen befolkning: gården har samma sängar och samma väg till de första soldaterna som förut.
                Assert.Equal((0, 0), (p.Watch, s.ArmySize(p.Id)));
            }
        }
    }

    /// <summary>Uppdragen har sina egna spelplaner, en ensam gård har ingen granne, och på ett slagfält står arméerna i kartans fil.</summary>
    [Fact]
    public void MissionsLonelyFarmsAndBattlefieldsHaveNone()
    {
        foreach (var file in Directory.GetFiles(Path.Combine(ArchitectureTests.RepoRoot(), "data", "maps"), "*.json"))
        {
            var s = Match(Path.GetFileNameWithoutExtension(file), places: false);
            Assert.All(s.Players, p => Assert.Equal(s.Players.Count > 1 && !s.IsBattlefield ? 4 : 0, Of(s, p.Id).Count));
        }
        foreach (var m in TestData.Game.Campaign.Missions)
        {
            var s = GameState.NewMatch(MatchSetup.ForMission(m, TestData.Game));
            Assert.All(s.Players, p => Assert.Empty(Of(s, p.Id)));
        }
    }

    /// <summary>Den som ger upp vilar hemma, är sedan i följet igen med fullt humör, och går till de andra där de är.</summary>
    [Fact]
    public void TheOneWhoGivesUpRestsAndGoesBackToTheOthers()
    {
        var s = Match("grannarna");
        s.Run(20 * Second);
        var man = Of(s, 0)[0];
        int group = man.Group, recruits = s.People.Count(p => p.Role == PersonRole.Recruit);
        var away = new TilePoint(Home(s, 0).Entrance.X + 24, Home(s, 0).Entrance.Y + 6);
        s.Tick(new[] { new Command(s.TickCount, 0, CommandType.MoveGroup, group, away.X, away.Y) });
        s.HurtForTest(man, 1000);
        Assert.Equal((PersonRole.Soldier, Unit.Index, -1), (man.Role, man.Unit, man.Group));
        Assert.Equal((4, recruits), (Of(s, 0).Count, s.People.Count(p => p.Role == PersonRole.Recruit)));
        while (man.Group < 0 && s.TickCount < 4 * Minute) s.Tick(Nothing);
        Assert.Equal((group, s.MaxMood(man)), (man.Group, man.Mood));
        s.Run(Minute);
        Assert.True(Apart(man.Tile, away) <= 4, $"{man.Tile} är långt från {away}");
        Assert.Equal(GroupOrder.Idle, s.Groups[group].Order);
    }

    /// <summary>Alla fyra slagna: de som kommer tillbaka blir en grupp igen, vid stugan.</summary>
    [Fact]
    public void WhenAllHaveGivenUpTheyMeetAgainAtHome()
    {
        var s = Match("grannarna");
        s.Run(20 * Second);
        foreach (var p in Of(s, 0)) s.HurtForTest(p, 1000);
        s.Run(4 * Minute);
        Assert.Single(Of(s, 0).Select(p => p.Group).Distinct());
        Assert.All(Of(s, 0), p => Assert.True(p.Group >= 0 && p.Mood == s.MaxMood(p)));
    }

    [Fact]
    public void TheyAreNeverHungryAndRecoverAtHome()
    {
        var s = Match("grannarna");
        s.Run(20 * Second);
        var own = Of(s, 0);
        s.Run(8 * Minute);
        Assert.All(own, p => Assert.Equal(s.MaxMood(p), p.Mood));
        foreach (var p in own) s.HurtForTest(p, 30);
        s.Run(Minute);
        Assert.All(own, p => Assert.Equal(s.MaxMood(p), p.Mood));
    }

    [Fact]
    public void NobodyCanOrderMoreOfThem()
    {
        var s = Match("grannarna");
        var home = Home(s, 0);
        var barn = s.PlaceForTest(0, s.Data.Building("logen"), new TilePoint(home.Origin.X + 8, home.Origin.Y + 8));
        barn.CompleteAtOnce(Array.Empty<GoodAmount>());
        s.Tick(new[] { new Command(s.TickCount, 0, CommandType.OrderUnits, barn.Id, Unit.Index, 1) });
        Assert.Empty(barn.Orders);
        Assert.DoesNotContain(TestData.Game.Units, u => u.Retinue && (u.Hero || u.Recruits > 0 || u.Gear.Length > 0));
    }

    /// <summary>Som gubben: de tar inte grannens hus, men tillbaka ett eget.</summary>
    [Fact]
    public void TheyTakeNoneOfTheNeighboursHousesButTheirOwnBack()
    {
        var s = Match("grannarna", places: false);
        s.Run(10);
        foreach (var p in s.People.Where(p => p.Owner == 1 && p.Role == PersonRole.Soldier).ToList()) Field.Put(s, p, new TilePoint(Home(s, 0).Entrance.X - 2, Home(s, 0).Entrance.Y + 10));
        var door = Home(s, 1).Entrance;
        foreach (var p in Of(s, 0)) Field.Put(s, p, new TilePoint(door.X, door.Y + 1));
        s.Tick(new[] { new Command(s.TickCount, 0, CommandType.AttackBuilding, Of(s, 0)[0].Group, Home(s, 1).Id) });
        s.Run(3 * Minute);
        Assert.False(Home(s, 1).IsTaken);
        Assert.Equal(-1, s.Winner);
    }

    /// <summary>De räknas inte i snåret: där håller en räfsa det, fast grannens följe står bredvid.</summary>
    [Fact]
    public void TheyDoNotCountInTheThicket()
    {
        var s = Match("grannarna", places: false);
        s.Run(10);
        var middle = new TilePoint((s.Thicket!.Value.X0 + s.Thicket.Value.X1) / 2, (s.Thicket.Value.Y0 + s.Thicket.Value.Y1) / 2);
        foreach (var p in Of(s, 0)) Field.Put(s, p, middle);
        s.Run(2 * Second);
        Assert.Contains(Of(s, 0), p => s.IsAtThicket(p.Tile));
        Assert.Equal(GameMap.NoOwner, s.ThicketHolder);
    }

    /// <summary>De avgör aldrig ett stort slag: fyra av dem förlorar mot fyra räfsor, åt vilket håll de än kommer.</summary>
    [Fact]
    public void FourOfThemLoseToFourRakes()
    {
        int lost = 0;
        for (ulong seed = 1; seed <= 20; seed++)
        {
            var farm = new Farm(width: 60, height: 40);
            var s = farm.State;
            for (ulong i = 0; i < seed; i++) s.Rng.Next(100);
            byte side = (byte)(seed % 2);
            Group Squad(byte owner, UnitDef u, int x)
            {
                var men = Enumerable.Range(0, 4).Select(i => s.SpawnSoldier(owner, u, new TilePoint(x, 18 + i))).ToList();
                farm.Run(2);
                return s.Groups[men[0].Group];
            }
            var ours = Squad(side, Unit, side == 0 ? 22 : 32);
            var rakes = Squad((byte)(1 - side), s.Data.Unit("rafsbrigaden"), side == 0 ? 32 : 22);
            farm.Command(CommandType.AttackGroup, ours.Id, rakes.Id, player: side);
            farm.Command(CommandType.AttackGroup, rakes.Id, ours.Id, player: (byte)(1 - side));
            for (int i = 0; i < 2 * Minute && !ours.IsEmpty && !rakes.IsEmpty; i++) s.Tick(Nothing);
            if (ours.IsEmpty) lost++;
        }
        Assert.True(lost >= 19, $"förlorade bara {lost} av 20");
    }

    /// <summary>
    /// Datorns följe går med gubben till platserna och hem, och aldrig till grannens gård. Där någon är går ingen av dem till anfall
    /// tidigare än förut för följets skull.
    /// </summary>
    [Theory, InlineData(Difficulty.Easy), InlineData(Difficulty.Normal), InlineData(Difficulty.Hard)]
    public void TheComputersFollowTheHeroToThePlacesAndNeverToTheNeighbour(Difficulty level)
    {
        var s = Match("grannarna", computer: true, level: level);
        int there = 0, near = 0, out_ = 0;
        while (s.TickCount < 20 * Minute)
        {
            s.Tick(Nothing);
            if (s.TickCount % Second != 0) continue;
            var own = Of(s, 1).Where(p => p.Job == PersonJob.Soldiering).ToList();
            // En plats kan ligga nära grannens gård. Annars har de ingenting där att göra, och de får aldrig order att ta ett hus.
            Assert.DoesNotContain(own, p => Apart(Home(s, 0).Entrance, p.Tile) < 15 && !s.Places.Any(q => Apart(q.Tile, p.Tile) <= 10));
            Assert.DoesNotContain(own, p => p.Group >= 0 && s.Groups[p.Group].Order == GroupOrder.AttackBuilding);
            if (own.Exists(p => s.Places.Any(q => Apart(q.Tile, p.Tile) <= 4))) there++;
            if (s.HeroOf(1) is not { } hero || own.Count == 0) continue;
            out_++;
            if (own.Exists(p => Apart(p.Tile, hero.Tile) <= 12)) near++;
        }
        Assert.True(there > 60, $"bara {there} sekunder vid en plats");
        Assert.True(near * 10 >= out_ * 7, $"hos gubben {near} av {out_} sekunder");
        Assert.False(s.Computer(1)!.WasAttacked);
    }

    /// <summary>Utan platser står det hemma vid stugan.</summary>
    [Fact]
    public void WithoutPlacesTheComputersStayAtHome()
    {
        var s = Match("grannarna", computer: true, places: false);
        while (s.TickCount < 15 * Minute)
        {
            s.Tick(Nothing);
            if (s.TickCount % (10 * Second) == 0) Assert.All(Of(s, 1), p => Assert.True(Apart(p.Tile, Home(s, 1).Entrance) <= 20, $"{p.Tile}"));
        }
    }

    /// <summary>Alla förråd tagna och bara följet kvar: då är det slut, som förut. Annars kom de tillbaka i en evighet.</summary>
    [Fact]
    public void AFarmWithOnlyThemLeftHasLost()
    {
        var s = Match("grannarna", places: false);
        s.Run(10);
        foreach (var p in s.People.Where(p => p.Owner == 1 && p.Role == PersonRole.Soldier && p.Unit != Unit.Index).ToList()) s.HurtForTest(p, 1000);
        foreach (var b in s.Buildings.Where(b => b.Owner == 1)) b.TakenBy = 0;
        s.Run(Second);
        Assert.True(s.Players[1].Defeated);
    }
}
