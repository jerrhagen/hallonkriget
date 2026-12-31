using Hallonkriget.Sim.Ai;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Events;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.Military;
using Hallonkriget.Sim.People;
using Hallonkriget.Sim.Places;

namespace Hallonkriget.Sim.Tests.Ai;

/// <summary>
/// Datorns gubbe i en match med platser: han väljer en plats, är där när den betalar, går hem i tid, och soldater som blir över
/// vaktar det han har tagit. Datorn är Torpet längst i väster, och grannen i öster gör inget av sig själv.
/// </summary>
public class ComputerHeroTests
{
    private const int Second = GameState.TicksPerSecond, Minute = 60 * Second;
    private static readonly Command[] None = Array.Empty<Command>();

    private static GameState Match(Difficulty level, params (string Kind, int X, int Y)[] places) => Match(level, PlaceRule.Places, places);

    private static GameState Match(Difficulty level, PlaceRule rule, params (string Kind, int X, int Y)[] places)
    {
        var map = new MapDef("prov", 120, 40, new[] { new TilePoint(8, 14), new TilePoint(98, 14) }, Array.Empty<TerrainArea>())
        {
            Places = places.Select(p => new MapPlace(p.Kind, new TilePoint(p.X, p.Y))).ToArray(),
        };
        var players = new[] { new PlayerSetup(Faction.Torpet, true, map.Starts[0], level), new PlayerSetup(Faction.Storgarden, false, map.Starts[1]) };
        var s = GameState.NewMatch(new MatchSetup(5, 120, 40, players, TestData.Game, map) { Places = rule });
        // Ingen byggordning: då rustar ingen, och bara gubben har något för sig.
        s.Computer(0)!.NextStep = 10_000;
        s.Tick(None);
        return s;
    }

    private static Person Hero(GameState s, int player) => s.People.Single(p => p.Owner == player && p.Unit >= 0 && s.Data.Units[p.Unit].Hero);
    private static Building Home(GameState s, int player) => s.Buildings.First(b => b.Owner == player);
    private static int Apart(TilePoint a, TilePoint b) => Math.Max(Math.Abs(a.X - b.X), Math.Abs(a.Y - b.Y));

    private static List<GameEvent> Run(GameState s, int ticks, Func<bool>? until = null)
    {
        var heard = new List<GameEvent>();
        for (int i = 0; i < ticks && until?.Invoke() != true; i++)
        {
            s.Tick(None);
            heard.AddRange(s.Events);
        }
        return heard;
    }

    /// <summary>Ett tick, där ingen soldat blir hungrig och datorn alltid har kaffe. Gubbarna får sköta sig själva.</summary>
    private static void TickFed(GameState s)
    {
        if (s.TickCount % 100 == 0)
        {
            foreach (var p in s.People) if (p.Unit < 0 || !s.Data.Units[p.Unit].Hero) p.Mood = s.MaxMood(p);
            if (s.Stored(0, s.Data.GoodIndex("kaffe")) < 10) Home(s, 0).PutInput(s.Data.GoodIndex("kaffe"));
        }
        s.Tick(None);
    }

    /// <summary>En grupp räfsor, uppställd på rutan.</summary>
    private static Group Rakes(GameState s, byte owner, int count, int x, int y)
    {
        var unit = s.Data.Unit("rafsbrigaden");
        var g = s.NewGroupForTest(owner, unit, new TilePoint(x, y), 4, 4);
        for (int i = 0; i < count; i++) s.SpawnSoldierIn(g, unit);
        return g;
    }

    // ---- Valet av plats ----

    [Theory]
    [InlineData(Difficulty.Easy)]
    [InlineData(Difficulty.Normal)]
    [InlineData(Difficulty.Hard)]
    public void HeTakesThePlacesTheNearestFirst(Difficulty level)
    {
        var s = Match(level, ("jakttornet", 60, 20), ("jakttornet", 30, 24));
        var taken = Run(s, 16 * Minute, () => s.Places.All(p => p.Flag == 0)).Where(e => e.Kind == GameEventKind.PlaceTaken).ToList();
        Assert.Equal(new[] { 1, 0 }, taken.Select(e => e.Place));
        Assert.All(taken, e => Assert.Equal((byte)0, e.Player));
    }

    [Fact]
    public void TheBetterTheComputerTheSoonerHeGoes()
    {
        int Taken(Difficulty level)
        {
            var s = Match(level, ("jakttornet", 30, 24));
            Run(s, 16 * Minute, () => s.Places[0].Flag == 0);
            return s.TickCount;
        }
        int easy = Taken(Difficulty.Easy), normal = Taken(Difficulty.Normal), hard = Taken(Difficulty.Hard);
        Assert.True(hard < normal && normal < easy && easy > 8 * Minute, $"lätt {easy}, normal {normal}, svår {hard}");
    }

    /// <summary>Matchen börjar klockan sex. Dansen är klockan nitton och burarna töms fem nästa morgon.</summary>
    [Fact]
    public void OfTwoAboutAsNearHeTakesTheOneThatPaysFirst()
    {
        var s = Match(Difficulty.Hard, ("kvarndammen", 34, 10), ("dansbanan", 36, 26));
        Run(s, 3 * Minute, () => s.Places.Any(p => p.Flag == 0));
        Assert.Equal((byte)0, s.Places[1].Flag);
    }

    [Theory]
    [InlineData(Difficulty.Normal)]
    [InlineData(Difficulty.Hard)]
    public void HeIsThereWhenItPays(Difficulty level)
    {
        var s = Match(level, ("kvarndammen", 40, 20));
        int paid = 0, there = 0;
        foreach (var e in Run(s, 28 * Minute))
            if (e.Kind == GameEventKind.PlacePaid) paid++;
            else if (e.Kind == GameEventKind.PocketFilled) there++;
        Assert.Equal((3, 3), (paid, there));
    }

    [Fact]
    public void BetweenThePaymentsHeIsHomeOrInHisTower()
    {
        var s = Match(Difficulty.Normal, ("kvarndammen", 40, 20));
        Run(s, 4 * Minute, () => s.Places[0].Flag == 0);
        Run(s, Minute);
        Assert.True(s.IsAtHome(Hero(s, 0)));

        s = Match(Difficulty.Normal, ("jakttornet", 26, 24));
        Run(s, 5 * Minute);
        Assert.Same(s.Places[0], s.TowerOf(Hero(s, 0)));
    }

    /// <summary>
    /// Platsen på grannens sida ger bara något när den betalar, och innan dess hade grannen tagit tillbaka den. Han går dit när
    /// det är dags, och inte förr. Matchen börjar klockan sex, och burarna töms klockan fem.
    /// </summary>
    [Theory]
    [InlineData(Difficulty.Normal)]
    [InlineData(Difficulty.Hard)]
    public void HeGoesToTheNeighboursSideWhenItPaysSoon(Difficulty level)
    {
        var s = Match(level, ("kvarndammen", 70, 20));
        s.Places[0].Flag = 1;
        // Grannens gubbe är borta, så att ingen är i vägen.
        Field.Put(s, Hero(s, 1), new TilePoint(116, 36));
        int took = -1;
        foreach (var _ in Enumerable.Range(0, 9 * Minute))
        {
            int left = s.TicksToPayment(s.Places[0]);
            s.Tick(None);
            if (took < 0 && s.Places[0].Flag == 0) took = left;
        }
        Assert.InRange(took, 1, 4 * Minute);
    }

    /// <summary>Grannens eget torn låter han vara så länge grannens gubbe är ute, men det som ingen har tagit tar han.</summary>
    [Fact]
    public void HeLeavesTheNeighboursTowerAlone()
    {
        var s = Match(Difficulty.Hard, ("jakttornet", 70, 20));
        s.Places[0].Flag = 1;
        Run(s, 6 * Minute);
        Assert.Equal((byte)1, s.Places[0].Flag);
        s.Places[0].Flag = GameMap.NoOwner;
        Run(s, 4 * Minute, () => s.Places[0].Flag == 0);
        Assert.Equal((byte)0, s.Places[0].Flag);
    }

    /// <summary>En plats på den egna sidan tar han tillbaka så fort ingen är där.</summary>
    [Fact]
    public void HeTakesBackThePlaceOnHisOwnSide()
    {
        var s = Match(Difficulty.Hard, ("jakttornet", 40, 20));
        s.Places[0].Flag = 1;
        Run(s, 3 * Minute, () => s.Places[0].Flag == 0);
        Assert.Equal((byte)0, s.Places[0].Flag);
    }

    [Fact]
    public void TwoFriendsGoToPlacesOfTheirOwn()
    {
        var map = new MapDef("prov", 120, 40, new[] { new TilePoint(8, 8), new TilePoint(98, 14), new TilePoint(8, 26) }, Array.Empty<TerrainArea>())
        {
            Places = new[] { new MapPlace("jakttornet", new TilePoint(34, 10)), new MapPlace("jakttornet", new TilePoint(34, 30)) },
        };
        var s = GameState.NewMatch(new MatchSetup(5, 120, 40, new[]
        {
            new PlayerSetup(Faction.Torpet, true, map.Starts[0], Difficulty.Hard, Team: 1), new PlayerSetup(Faction.Storgarden, false, map.Starts[1], Team: 2),
            new PlayerSetup(Faction.Storgarden, true, map.Starts[2], Difficulty.Hard, Team: 1),
        }, TestData.Game, map) { Places = PlaceRule.Places });
        foreach (int p in new[] { 0, 2 }) s.Computer(p)!.NextStep = 10_000;
        Run(s, 3 * Minute, () => s.Places.All(p => p.Flag != GameMap.NoOwner));
        Assert.Equal(new byte[] { 0, 2 }, s.Places.Select(p => p.Flag));
    }

    // ---- Hem i tid ----

    [Theory]
    [InlineData(Difficulty.Easy)]
    [InlineData(Difficulty.Normal)]
    [InlineData(Difficulty.Hard)]
    public void HeGoesHomeBeforeHeGivesUp(Difficulty level)
    {
        var s = Match(level, ("jakttornet", 70, 20));
        var hero = Hero(s, 0);
        Field.Put(s, hero, new TilePoint(50, 20));
        while (s.TickCount < HeroLevel.For(level).From) s.Tick(None);
        Field.Put(s, hero, new TilePoint(50, 20));
        hero.Mood = s.MaxMood(hero) * HeroLevel.For(level).HomePercent / 100 - 2;
        Run(s, 60 * Second, () => s.IsAtHome(hero));
        Assert.True(s.IsAtHome(hero), $"han är vid {hero.Tile}");
        Assert.Equal(GameMap.NoOwner, s.Places[0].Flag);
    }

    /// <summary>Också där han inte får tillbaka sitt humör, som när stugan är omringad, ställer han sig inte hemma för alltid.</summary>
    [Fact]
    public void HeDoesNotRestForever()
    {
        var s = Match(Difficulty.Normal, ("jakttornet", 30, 24));
        var hero = Hero(s, 0);
        for (int i = 0; i < 8 * Minute && s.Places[0].Flag != 0; i++)
        {
            hero.Mood = 40;
            s.Tick(None);
        }
        Assert.Equal((byte)0, s.Places[0].Flag);
    }

    /// <summary>I tornet får han nya skott, så där stannar han fast de är slut.</summary>
    [Fact]
    public void HeStaysInTheTowerWhenHisShotsAreGone()
    {
        var s = Match(Difficulty.Normal, ("jakttornet", 26, 24));
        Run(s, 5 * Minute, () => s.TowerOf(Hero(s, 0)) is not null);
        Hero(s, 0).Shots = 0;
        Run(s, 20 * Second);
        Assert.NotNull(s.TowerOf(Hero(s, 0)));
        Assert.InRange(Hero(s, 0).Shots, 3, 5);
    }

    /// <summary>Den som inte har något att göra vilar färdigt hemma innan han ställer sig i tornet.</summary>
    [Fact]
    public void HeRestsBeforeHeStandsInTheTower()
    {
        var s = Match(Difficulty.Normal, ("jakttornet", 26, 24));
        Run(s, 5 * Minute, () => s.TowerOf(Hero(s, 0)) is not null);
        var hero = Hero(s, 0);
        hero.Mood = s.MaxMood(hero) * 60 / 100;
        bool home = false;
        Run(s, 2 * Minute, () => (home |= s.IsAtHome(hero)) && s.TowerOf(hero) is not null);
        Assert.True(home);
        Assert.NotNull(s.TowerOf(hero));
        Assert.True(hero.Mood * 100 >= s.MaxMood(hero) * HeroLevel.Normal.FitPercent);
    }

    /// <summary>Med gänget vågar han lite mer än ensam, men de fyra är bara värda två räfsor.</summary>
    [Theory]
    [InlineData(Difficulty.Easy, 9)]
    [InlineData(Difficulty.Normal, 9)]
    [InlineData(Difficulty.Hard, 9)]
    public void HeDoesNotWalkIntoAnArmy(Difficulty level, int soldiers)
    {
        var s = Match(level, ("jakttornet", 50, 20));
        Rakes(s, 1, soldiers, 50, 20);
        while (s.TickCount < 12 * Minute)
        {
            TickFed(s);
            Assert.True(Hero(s, 0) is { Job: PersonJob.Soldiering } hero && Apart(hero.Tile, new TilePoint(50, 20)) > 10, $"tick {s.TickCount}: {Hero(s, 0).Tile}");
        }
    }

    /// <summary>De kommer medan han står där. Den som är bättre går när det är tre, och ingen står kvar mot åtta.</summary>
    [Fact]
    public void HeLeavesWhenTooManyCome()
    {
        var s = Match(Difficulty.Hard, ("kvarndammen", 40, 20));
        s.Places[0].Flag = 0;
        Field.Put(s, Hero(s, 0), new TilePoint(40, 20));
        Run(s, s.TicksToPayment(s.Places[0]) - 10 * Second, () => false);
        Assert.InRange(Apart(Hero(s, 0).Tile, new TilePoint(40, 20)), 0, 2);
        Rakes(s, 1, 8, 49, 20);
        Run(s, 4 * Second);
        Assert.True(Hero(s, 0).Tile.X < 38, $"han står vid {Hero(s, 0).Tile}");
    }

    /// <summary>
    /// Hans order säger att han står still, men den som slåss följer efter den som går. Då kallas han tillbaka: annars gick han efter
    /// grannens gubbe tvärs över Skogstjärnen, och en match var slut på åtta minuter.
    /// </summary>
    [Theory]
    [InlineData(Difficulty.Easy)]
    [InlineData(Difficulty.Normal)]
    [InlineData(Difficulty.Hard)]
    public void HeDoesNotFollowTheNeighbourAcrossTheMap(Difficulty level)
    {
        var s = Match(level, ("kvarndammen", 70, 20));
        s.Places[0].Flag = 0;
        Run(s, 20 * Second);
        var (hero, foe) = (Hero(s, 0), Hero(s, 1));
        Assert.Equal(GroupOrder.Idle, s.Groups[hero.Group].Order);
        hero.Shots = foe.Shots = 0;
        Field.Put(s, foe, new TilePoint(hero.Tile.X + 1, hero.Tile.Y));
        s.Tick(new[] { new Command(s.TickCount, 1, CommandType.MoveGroup, foe.Group, 90, 20) });
        int farthest = 0;
        Run(s, 90 * Second, () => (farthest = Math.Max(farthest, Apart(hero.Tile, Home(s, 0).Entrance))) < 0);
        Assert.True(farthest <= 25, $"han gick {farthest} rutor bort");
        Assert.True(s.IsAtHome(hero), $"han är vid {hero.Tile}");
    }

    /// <summary>Den som går vänder sig inte om av sig själv. Datorn säger till, när han rår på den som slår honom i ryggen.</summary>
    [Fact]
    public void HeTurnsOnTheOneWhoFollowsHim()
    {
        var s = Match(Difficulty.Normal, ("kvarndammen", 90, 20));
        while (s.TickCount < HeroLevel.Normal.From + 20 * Second) s.Tick(None);
        var (hero, foe) = (Hero(s, 0), Hero(s, 1));
        Assert.Equal(GroupOrder.Move, s.Groups[hero.Group].Order);
        foe.Shots = 0;
        Field.Put(s, foe, new TilePoint(hero.Tile.X - 1, hero.Tile.Y));
        s.Tick(new[] { new Command(s.TickCount, 1, CommandType.AttackGroup, foe.Group, hero.Group) });
        Run(s, 60 * Second);
        Assert.True(foe.Mood < hero.Mood, $"han {hero.Mood}, den som följde efter {foe.Mood}");
    }

    /// <summary>Är de för många vänder han sig inte om, utan går hem.</summary>
    [Fact]
    public void HeDoesNotTurnOnAnArmy()
    {
        var s = Match(Difficulty.Normal, ("kvarndammen", 90, 20));
        while (s.TickCount < HeroLevel.Normal.From + 20 * Second) s.Tick(None);
        var hero = Hero(s, 0);
        var rakes = Rakes(s, 1, 8, hero.Tile.X + 3, hero.Tile.Y);
        s.Tick(new[] { new Command(s.TickCount, 1, CommandType.AttackGroup, rakes.Id, hero.Group) });
        bool turned = false;
        Run(s, 20 * Second, () => (turned |= hero.Group >= 0 && s.Groups[hero.Group].Order == GroupOrder.AttackGroup) && false);
        Assert.False(turned);
    }

    /// <summary>
    /// Några få räfsor går fram till stugan medan gubben är ute, och gården har inga soldater. Då går han hem och försvarar den: en
    /// match ska inte gå att vinna genom att gå fram till dörren.
    /// </summary>
    [Theory]
    [InlineData(Difficulty.Easy)]
    [InlineData(Difficulty.Normal)]
    [InlineData(Difficulty.Hard)]
    public void HeDefendsTheCottageWhenThereAreNoSoldiers(Difficulty level)
    {
        var s = Match(level, ("kvarndammen", 60, 20));
        while (s.TickCount < HeroLevel.For(level).From) s.Tick(None);
        var hero = Hero(s, 0);
        var door = Home(s, 0).Entrance;
        Field.Put(s, hero, new TilePoint(door.X + 14, door.Y + 1));
        var thieves = Rakes(s, 1, 2, door.X + 12, door.Y + 6);
        s.Tick(new[] { new Command(s.TickCount, 1, CommandType.AttackBuilding, thieves.Id, Home(s, 0).Id) });
        Run(s, 60 * Second);
        Assert.False(Home(s, 0).IsTaken);
        Assert.True(thieves.IsEmpty || thieves.Members.Any(m => s.People.First(p => p.Id == m) is var p && p.Mood < s.MaxMood(p)), "ingen slog tillbaka");
    }

    /// <summary>Kom han för sent går han hem och tar tillbaka den, i stället för att gå till nästa plats.</summary>
    [Fact]
    public void HeTakesBackTheCottage()
    {
        var s = Match(Difficulty.Normal, ("kvarndammen", 60, 20), ("jakttornet", 40, 30));
        while (s.TickCount < HeroLevel.Normal.From) s.Tick(None);
        Home(s, 0).TakenBy = 1;
        Field.Put(s, Hero(s, 0), new TilePoint(40, 20));
        Run(s, 2 * Minute, () => !Home(s, 0).IsTaken);
        Assert.False(Home(s, 0).IsTaken);
    }

    // ---- Vakten ----

    [Theory]
    [InlineData(Difficulty.Easy, 14, 0)]
    [InlineData(Difficulty.Normal, 14, 2)]
    [InlineData(Difficulty.Hard, 14, 3)]
    [InlineData(Difficulty.Normal, 6, 0)]
    public void SoldiersLeftOverGuardAPlace(Difficulty level, int soldiers, int guards)
    {
        var s = Match(level, ("kvarndammen", 36, 20));
        s.Places[0].Flag = 0;
        Rakes(s, 0, soldiers, 10, 22);
        Run(s, 90 * Second);
        int there = s.People.Count(p => p.Owner == 0 && p.Unit == s.Data.Unit("rafsbrigaden").Index && Apart(p.Tile, s.Places[0].Tile) <= 5);
        // Grupperna delas på mitten, så det kan bli en eller två fler.
        Assert.InRange(there, guards, guards == 0 ? 0 : guards + 2);
        Assert.Equal(there, s.Computer(0)!.Hero!.Post.Sum(id => s.Groups[id].Members.Count));
    }

    [Fact]
    public void TheGuardComesHomeWhenTheFarmIsAttacked()
    {
        var s = Match(Difficulty.Normal, ("kvarndammen", 36, 20));
        s.Places[0].Flag = 0;
        Rakes(s, 0, 14, 10, 22);
        Run(s, 90 * Second);
        Assert.NotEmpty(s.Computer(0)!.Hero!.Post);
        var foes = Rakes(s, 1, 6, 8, 34);
        s.Tick(new[] { new Command(s.TickCount, 1, CommandType.AttackBuilding, foes.Id, Home(s, 0).Id) });
        Run(s, 4 * Second);
        Assert.Empty(s.Computer(0)!.Hero!.Post);
    }

    /// <summary>Några av grannens står kvar vid platsen på den egna sidan. Gubben går inte dit själv, men soldaterna gör det, och sedan tar han den.</summary>
    [Fact]
    public void ALostPlaceIsTakenBack()
    {
        var s = Match(Difficulty.Normal, ("kvarndammen", 36, 20));
        s.Places[0].Flag = 1;
        Rakes(s, 1, 5, 36, 20);
        Rakes(s, 0, 18, 10, 22);
        Run(s, 6 * Minute, () => s.Places[0].Flag == 0);
        Assert.Equal((byte)0, s.Places[0].Flag);
    }

    // ---- Striden ----

    [Theory]
    [InlineData(Difficulty.Easy, false)]
    [InlineData(Difficulty.Normal, true)]
    [InlineData(Difficulty.Hard, true)]
    public void HeClimbsTheTowerWhenTheNeighbourComes(Difficulty level, bool climbs)
    {
        var s = Match(level, ("jakttornet", 16, 24));
        while (s.TickCount < HeroLevel.For(level).From) s.Tick(None);
        s.Places[0].Flag = 0;
        Field.Put(s, Hero(s, 0), new TilePoint(12, 22));
        Rakes(s, 0, 10, 10, 20);
        var foes = Rakes(s, 1, 10, 34, 20);
        s.Tick(new[] { new Command(s.TickCount, 1, CommandType.AttackBuilding, foes.Id, Home(s, 0).Id) });
        bool up = false;
        Run(s, 25 * Second, () => up |= s.TowerOf(Hero(s, 0)) is not null);
        Assert.Equal(climbs, up);
    }

    [Fact]
    public void HeGoesWithTheArmy()
    {
        var s = Match(Difficulty.Normal, ("jakttornet", 40, 34));
        s.Places[0].Flag = 0;
        while (s.TickCount < 25 * Minute) TickFed(s);
        for (int i = 0; i < 4; i++) Rakes(s, 0, 8, 10, 20 + 3 * i);
        for (int i = 0; i < 2; i++) Rakes(s, 1, 8, 98, 20 + 3 * i);
        bool with = false;
        for (int i = 0; i < 10 * Minute && !with; i++)
        {
            TickFed(s);
            with = s.Computer(0)!.Attacking && Hero(s, 0).Tile.X > 60 && s.People.Count(p => p.Owner == 0 && p.Role == PersonRole.Soldier && Apart(p.Tile, Hero(s, 0).Tile) <= 8) > 5;
        }
        Assert.True(with, $"anfall {s.Computer(0)!.Attacking}, gubben vid {Hero(s, 0).Tile}");
    }

    /// <summary>Grannens gubbe ensam vid en plats nära gården drar inte ut hela armén. På lätt får han vara.</summary>
    [Theory]
    [InlineData(Difficulty.Easy, 0)]
    [InlineData(Difficulty.Normal, 6)]
    [InlineData(Difficulty.Hard, 8)]
    public void ANeighboursHeroIsNoArmy(Difficulty level, int most)
    {
        var s = Match(level, ("jakttornet", 20, 22));
        for (int i = 0; i < 4; i++) Rakes(s, 0, 5, 8 + 5 * i % 10, 20 + 4 * (i / 2));
        Field.Put(s, Hero(s, 1), new TilePoint(20, 22));
        int sent = 0;
        Run(s, 12 * Second, () =>
        {
            sent = Math.Max(sent, s.Groups.Where(g => g.Owner == 0 && g.Order == GroupOrder.AttackGroup).Sum(g => g.Members.Count));
            return false;
        });
        Assert.InRange(sent, most == 0 ? 0 : 1, most);
    }

    // ---- Utan platser ----

    [Fact]
    public void WithoutPlacesHeDoesAsBefore()
    {
        var s = Match(Difficulty.Hard, PlaceRule.None, ("jakttornet", 30, 24));
        Run(s, 3 * Minute);
        Assert.Null(s.Computer(0)!.Hero);
        Assert.True(Apart(Hero(s, 0).Tile, Home(s, 0).Entrance) <= 6);
        // Kartan har inga platser, fast valet är på.
        s = Match(Difficulty.Hard);
        Run(s, Minute);
        Assert.Null(s.Computer(0)!.Hero);
    }
}
