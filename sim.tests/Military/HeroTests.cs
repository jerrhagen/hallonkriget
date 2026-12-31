using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Events;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.Military;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Sim.Tests.Military;

/// <summary>Algot och Holger i fält (docs/beslut.md, F53): skottet mot den andra, lydnaden, vilan hemma, käppen och jakttornet.</summary>
public class HeroTests
{
    private const int Second = GameState.TicksPerSecond;
    private static readonly Command[] None = Array.Empty<Command>();
    private static readonly UnitDef Old = TestData.Game.Unit("gubben");
    private static readonly TilePoint Middle = new(60, 20);

    /// <summary>Två gårdar långt ifrån varandra på en tom karta. Med tower finns ett jakttorn mitt emellan, med vimpeln från flag.</summary>
    private static (GameState State, Person Algot, Person Holger) Match(ulong seed = 5, bool tower = false, int flag = -1)
    {
        var map = new MapDef("prov", 120, 40, new[] { new TilePoint(5, 12), new TilePoint(105, 12) }, Array.Empty<TerrainArea>()) { Places = tower ? new[] { new MapPlace("jakttornet", Middle) } : Array.Empty<MapPlace>() };
        var players = new List<PlayerSetup> { new(Faction.Torpet, false, map.Starts[0]), new(Faction.Storgarden, false, map.Starts[1]) };
        var s = GameState.NewMatch(new MatchSetup(seed, 120, 40, players, TestData.NoGuard, map) { Places = tower ? PlaceRule.Places : PlaceRule.None });
        s.Tick(None);
        if (flag >= 0) s.Places[0].Flag = (byte)flag;
        return (s, s.HeroOf(0)!, s.HeroOf(1)!);
    }

    private static void Run(GameState s, int ticks)
    {
        for (int i = 0; i < ticks; i++) s.Tick(None);
    }

    private static List<GameEvent> Listen(GameState s, int ticks, Func<bool>? until = null)
    {
        var heard = new List<GameEvent>();
        for (int i = 0; i < ticks && until?.Invoke() != true; i++)
        {
            s.Tick(None);
            heard.AddRange(s.Events);
        }
        return heard;
    }

    private static void Go(GameState s, Person p, TilePoint to) => s.Tick(new[] { new Command(s.TickCount, p.Owner, CommandType.MoveGroup, p.Group, to.X, to.Y) });

    private static Person Put(GameState s, byte owner, string unit, TilePoint at)
    {
        var g = s.SpawnGroupForTest(owner, TestData.Game.Unit(unit), 1, at);
        return s.People.First(p => p.Id == g.Members[0]);
    }

    private static TilePoint Door(GameState s, int player) => s.Buildings.First(b => b.Owner == player).Entrance;

    // ---- Skottet ----

    [Fact]
    public void AShotCostsTheOtherHeroThirtyAndNotEverything()
    {
        var (s, algot, holger) = Match();
        Field.Put(s, algot, new TilePoint(58, 20));
        Field.Put(s, holger, new TilePoint(62, 20));
        int hits = 0;
        for (int i = 0; i < 60 * Second && hits < 3; i++)
        {
            (int a, int h) = (algot.Mood, holger.Mood);
            algot.Shots = holger.Shots = Old.MaxShots;
            s.Tick(None);
            var shots = s.Events.Where(e => e.Kind == GameEventKind.Shot && e.Target >= 0).ToList();
            hits += shots.Count;
            Assert.Equal(a - 30 * shots.Count(e => e.Target == algot.Id), algot.Mood);
            Assert.Equal(h - 30 * shots.Count(e => e.Target == holger.Id), holger.Mood);
        }
        Assert.Equal(3, hits);
        Assert.All(new[] { algot, holger }, p => Assert.Equal(PersonJob.Soldiering, p.Job));
    }

    [Fact]
    public void AnyoneElseGoesHomeFromOneShot()
    {
        var (s, algot, _) = Match();
        Field.Put(s, algot, new TilePoint(58, 20));
        var guard = Put(s, 1, "hogaffelgardet", new TilePoint(62, 20));
        var heard = Listen(s, 30 * Second, () => s.Events.Any(e => e.Kind == GameEventKind.Shot && e.Target == guard.Id));
        Assert.Contains(heard, e => e.Kind == GameEventKind.GaveUp && e.Person == guard.Id);
    }

    // ---- Lydnaden ----

    /// <summary>En fiende inom skotthåll höll honom kvar förut: han sköt i stället för att gå.</summary>
    [Fact]
    public void HeLeavesWhenHeIsTold()
    {
        var (s, algot, _) = Match();
        Field.Put(s, algot, new TilePoint(56, 20));
        for (int i = 0; i < 4; i++) Put(s, 1, "hogaffelgardet", new TilePoint(60, 18 + i));
        Run(s, Second);
        Go(s, algot, new TilePoint(40, 20));
        var heard = Listen(s, 4 * Second);
        Assert.InRange(algot.Tile.X, 40, 53);
        Assert.DoesNotContain(heard, e => e.Kind is GameEventKind.Shot or GameEventKind.Strike && e.Person == algot.Id);
    }

    [Fact]
    public void HeWalksOutOfAFistFightAndAllTheWay()
    {
        var (s, algot, _) = Match();
        Field.Put(s, algot, new TilePoint(60, 20));
        algot.Shots = 0;
        var rake = Put(s, 1, "rafsbrigaden", new TilePoint(61, 20));
        Run(s, 3 * Second);
        Assert.True(algot.Mood < s.MaxMood(algot), "räfsan har fått in ett slag");
        // Bara fem rutor bort: den som slåss räknas annars som framme när det är så nära.
        Go(s, algot, new TilePoint(55, 20));
        Listen(s, 20 * Second, () => algot.Tile == new TilePoint(55, 20));
        Assert.Equal(new TilePoint(55, 20), algot.Tile);
        Assert.True(rake.Mood > 0);
    }

    [Fact]
    public void HeGoesWhereHeIsToldWithoutShots()
    {
        var (s, algot, _) = Match();
        Field.Put(s, algot, new TilePoint(20, 20));
        algot.Shots = 0;
        Go(s, algot, new TilePoint(60, 20));
        Run(s, 70 * Second);
        Assert.Equal(new TilePoint(60, 20), algot.Tile);
        Assert.Equal(0, algot.Shots);
    }

    // ---- Hemma ----

    [Fact]
    public void AMinuteAtHomeMakesHimHappyAgain()
    {
        var (s, algot, _) = Match();
        var door = Door(s, 0);
        Field.Put(s, algot, new TilePoint(door.X, door.Y + 3));
        algot.Mood = 1;
        Run(s, 30 * Second);
        Assert.InRange(algot.Mood, 55, 65);
        Run(s, 31 * Second);
        Assert.Equal(s.MaxMood(algot), algot.Mood);
    }

    [Fact]
    public void HeIsNotCheeredFarFromHomeOrInAFight()
    {
        var (s, algot, holger) = Match();
        Field.Put(s, algot, new TilePoint(60, 20));
        algot.Mood = 40;
        var door = Door(s, 1);
        Field.Put(s, holger, new TilePoint(door.X, door.Y + 3));
        holger.Shots = 0;
        var rake = Put(s, 0, "rafsbrigaden", new TilePoint(door.X + 1, door.Y + 3));
        Listen(s, 10 * Second, () => holger.CombatTicks > 0);
        holger.Mood = 60;
        for (int i = 0; i < 10 * Second; i++)
        {
            int before = holger.Mood;
            rake.Mood = s.MaxMood(rake);
            s.Tick(None);
            Assert.True(holger.Mood <= before, "ingen vila medan han slåss");
        }
        Assert.InRange(holger.Mood, 1, 59);
        Assert.Equal(40, algot.Mood);
    }

    [Fact]
    public void HeReloadsAtHomeAlsoWhenHeHasSomeLeft()
    {
        var (s, algot, _) = Match();
        algot.Shots = 5;
        Run(s, 29 * Second);
        Assert.Equal(5, algot.Shots);
        Run(s, 2 * Second);
        Assert.Equal(Old.MaxShots, algot.Shots);
    }

    /// <summary>Som de andra som skjuter: den som står i närheten går och hämtar nya av sig själv, och kommer tillbaka.</summary>
    [Fact]
    public void HeGoesHomeToReloadOnlyFromNearby()
    {
        var (s, algot, holger) = Match();
        var post = new TilePoint(Door(s, 0).X + 15, Door(s, 0).Y + 3);
        Field.Put(s, algot, post);
        Field.Put(s, holger, new TilePoint(60, 30));
        algot.Shots = holger.Shots = 0;
        Listen(s, 60 * Second, () => algot.Shots > 0);
        Assert.Equal(Old.MaxShots, algot.Shots);
        Listen(s, 40 * Second, () => algot.Tile == post);
        Assert.Equal(post, algot.Tile);
        Assert.Equal((new TilePoint(60, 30), 0), (holger.Tile, holger.Shots));
    }

    // ---- Käppen ----

    [Fact]
    public void WithoutShotsHeHitsLikeARake()
    {
        Assert.Equal(TestData.Game.Unit("rafsbrigaden").Attack, Old.Melee);
        var (s, algot, _) = Match();
        Field.Put(s, algot, new TilePoint(60, 20));
        algot.Shots = 0;
        var rake = Put(s, 1, "rafsbrigaden", new TilePoint(62, 20));
        Run(s, 1);
        var heard = Listen(s, 60 * Second, () => rake.Job != PersonJob.Soldiering);
        Assert.Contains(heard, e => e.Kind == GameEventKind.Strike && e.Person == algot.Id && e.Target == rake.Id);
        Assert.DoesNotContain(heard, e => e.Kind == GameEventKind.Shot);
        Assert.NotEqual(PersonJob.Soldiering, rake.Job);
        Assert.Equal(PersonJob.Soldiering, algot.Job);
    }

    // ---- Jakttornet ----

    /// <summary>Uppe i tornet når han åtta rutor, men inte från marken och inte från grannens torn.</summary>
    [Theory, InlineData(0, true), InlineData(1, false), InlineData(-1, false)]
    public void FromHisOwnTowerHeReachesEightTiles(int flag, bool reaches)
    {
        var (s, algot, _) = Match(tower: true, flag: flag);
        Field.Put(s, algot, Middle);
        Assert.Equal(flag == 0, s.TowerOf(algot) is not null);
        Put(s, 1, "vedkatapulten", new TilePoint(Middle.X + 8, Middle.Y)).Shots = 0;
        // Bara de första sekunderna: tar han tornet i stället är han snart uppe.
        var heard = Listen(s, 8 * Second);
        Assert.Equal(reaches, heard.Any(e => e.Kind == GameEventKind.Shot && e.Person == algot.Id));
        Assert.Equal(Middle, algot.Tile);
    }

    [Fact]
    public void ANewShotEveryFifthSecondInTheTower()
    {
        var (s, algot, _) = Match(tower: true, flag: 0);
        Field.Put(s, algot, Middle);
        algot.Shots = 0;
        Run(s, 5 * Second + 1);
        Assert.Equal(1, algot.Shots);
        Run(s, 10 * Second);
        Assert.Equal(3, algot.Shots);
        Run(s, 60 * Second);
        Assert.Equal((Old.MaxShots, Middle), (algot.Shots, algot.Tile));
    }

    /// <summary>Uppe i tornet stannar han tills någon säger till, också när skotten är slut och en fiende går förbi.</summary>
    [Fact]
    public void HeStaysInTheTowerUntilHeIsTold()
    {
        var (s, algot, _) = Match(tower: true, flag: 0);
        Field.Put(s, algot, Middle);
        algot.Shots = 0;
        var passer = Put(s, 1, "kaffedrangen", new TilePoint(Middle.X + 9, Middle.Y));
        for (int i = 0; i < 20 * Second; i++)
        {
            if (passer.Mood > 0) passer.Mood = s.MaxMood(passer);
            s.Tick(None);
            Assert.Equal(Middle, algot.Tile);
        }
        Go(s, algot, new TilePoint(40, 20));
        Run(s, 5 * Second);
        Assert.NotEqual(Middle, algot.Tile);
        Assert.Null(s.TowerOf(algot));
    }

    /// <summary>Soldaterna vaktar vid foten: ingen av dem ställer sig på tornets ruta, vart de än skickas och vem de än slåss med.</summary>
    [Fact]
    public void OnlyTheHeroHasRoomInTheTower()
    {
        var (s, _, _) = Match(tower: true, flag: 0);
        var guard = s.SpawnGroupForTest(0, TestData.Game.Unit("rafsbrigaden"), 1, new TilePoint(56, 20));
        s.Tick(new[] { new Command(s.TickCount, 0, CommandType.MoveGroup, guard.Id, Middle.X, Middle.Y) });
        Run(s, 10 * Second);
        var man = s.People.First(p => p.Id == guard.Members[0]);
        Assert.NotEqual(Middle, man.Tile);
        Assert.InRange(GameState.Chebyshev(Middle, man.Tile), 1, 2);
        for (int i = 0; i < 3; i++) Put(s, 1, "rafsbrigaden", new TilePoint(63, 19 + i));
        for (int i = 0; i < 40 * Second; i++)
        {
            s.Tick(None);
            Assert.DoesNotContain(s.People, p => p.Role == PersonRole.Soldier && p.Tile == Middle && !p.IsMoving);
        }
    }

    // ---- Snåret ----

    /// <summary>Han kan slåss i snåret, men tiden går ändå: förut stannade klockan när han ställde sig där.</summary>
    [Fact]
    public void HeDoesNotStopTheClockInTheThicket()
    {
        var s = GameState.NewMatch(MatchSetup.OnMap(3, TestData.Map("grannarna"), TestData.Game, (Faction.Torpet, false), (Faction.Storgarden, false)));
        s.Tick(None);
        s.Players[0].Produced[TestData.Game.GoodIndex("sylt")] = TestData.Game.Thicket!.JarsToStart;
        Put(s, 0, "rafsbrigaden", new TilePoint(41, 13));
        Field.Put(s, s.HeroOf(1)!, new TilePoint(55, 26));
        Assert.True(s.IsAtThicket(s.HeroOf(1)!.Tile));
        Run(s, 100);
        Assert.Equal((0, 100), (s.ThicketHolder, s.Players[0].ThicketTicks));
    }

    // ---- Husen ----

    /// <summary>
    /// Rusningen: gubben går rakt på datorns stuga från start, slår den andra gubben vid dörren och ställer sig där. I de här tre matcherna
    /// var stugan tagen och matchen slut efter två och en halv minut, innan någon hade hunnit bygga något. Gubben tar platser, folket tar hus.
    /// </summary>
    [Theory]
    [InlineData(702, 0)]
    [InlineData(704, 0)]
    [InlineData(705, 1)]
    public void NobodyWinsByRushingTheCottageWithTheHero(int seed, int me)
    {
        var players = new[] { new PlayerSetup(Faction.Torpet, me != 0, null, Difficulty.Normal), new PlayerSetup(Faction.Storgarden, me != 1, null, Difficulty.Normal) };
        var s = GameState.NewMatch(MatchSetup.OnMap((ulong)seed, TestData.Map("slatten"), TestData.NoGuard, players));
        var home = s.Buildings.First(b => b.Owner == 1 - me);
        bool beaten = false;
        while (s.Winner < 0 && s.TickCount < 10 * 60 * Second)
        {
            var orders = None;
            if (s.TickCount % 20 == 0 && s.HeroOf(me) is { } hero)
            {
                var g = s.Groups[hero.Group];
                bool near = s.HeroOf(1 - me) is { } o && Math.Max(Math.Abs(o.Tile.X - hero.Tile.X), Math.Abs(o.Tile.Y - hero.Tile.Y)) <= 10;
                if (near && g.Order != GroupOrder.AttackGroup) orders = new[] { new Command(s.TickCount, (byte)me, CommandType.AttackGroup, g.Id, s.HeroOf(1 - me)!.Group) };
                else if (!near && g.Order != GroupOrder.AttackBuilding) orders = new[] { new Command(s.TickCount, (byte)me, CommandType.AttackBuilding, g.Id, home.Id) };
            }
            s.Tick(orders);
            beaten |= s.Events.Any(e => e.Kind == GameEventKind.GaveUp && e.Player == 1 - me && e.Unit == Old.Index);
            Assert.False(home.IsTaken, $"gubben tog stugan efter {s.TickCount / Second} sekunder");
        }
        Assert.True(beaten, "den andra gubben gick aldrig hem, så provet prövade inget");
        Assert.Equal(-1, s.Winner);
    }

    /// <summary>Sina egna hus håller och återtar han, som förut.</summary>
    [Fact]
    public void TheHeroTakesBackHisOwnHouseAndGuardsIt()
    {
        var (s, algot, _) = Match();
        var store = s.PlaceForTest(0, s.Data.Building("boden"), new TilePoint(30, 20));
        store.CompleteAtOnce(Array.Empty<GoodAmount>());
        store.TakenBy = 1;
        Field.Put(s, algot, new TilePoint(store.Entrance.X, store.Entrance.Y + 1));
        Assert.Contains(Listen(s, 60 * Second, () => !store.IsTaken), e => e.Kind == GameEventKind.Retaken);
        // En räfsa tar den inte medan han står där.
        var rake = Put(s, 1, "rafsbrigaden", new TilePoint(store.Entrance.X - 1, store.Entrance.Y));
        rake.Mood = algot.Mood = 900;
        for (int i = 0; i < 40 * Second; i++)
        {
            rake.Mood = algot.Mood = 900;
            algot.Shots = 0;
            s.Tick(None);
        }
        Assert.False(store.IsTaken);
    }

    // ---- Den som står på vakt ----

    /// <summary>
    /// Den som har skjutit slut når bara så långt som armen. Annars följer han med en fiende som går, steg för steg över hela kartan, för
    /// den ligger alltid inom det skotthåll han inte har (datorn mot datorn på Skogstjärnen).
    /// </summary>
    [Theory]
    [InlineData("gubben")]
    [InlineData("slangbellepojkarna")]
    public void WhoeverIsOutOfShotsDoesNotFollowAPasserByAcrossTheMap(string unit)
    {
        var (s, _, holger) = Match();
        var guard = unit == "gubben" ? s.HeroOf(0)! : Put(s, 0, unit, new TilePoint(58, 20));
        Field.Put(s, guard, new TilePoint(58, 20));
        Field.Put(s, holger, new TilePoint(58, 22));
        s.Groups[guard.Group].Anchor = guard.Tile;
        guard.Shots = 0;
        holger.Mood = 900;
        Go(s, holger, new TilePoint(100, 22));
        int far = 0;
        for (int i = 0; i < 60 * Second; i++)
        {
            s.Tick(None);
            guard.Shots = 0;
            far = Math.Max(far, Math.Abs(guard.Tile.X - 58));
        }
        Assert.InRange(far, 0, s.Data.Combat.HoldRadius + 2);
        Assert.InRange(Math.Abs(guard.Tile.X - 58), 0, 2);
    }

    // ---- Varslet ----

    /// <summary>I en match med platser är gubben ute och går jämt. Det är inget anfall förrän han går för att ta ett hus.</summary>
    [Fact]
    public void TheHeroOnHisWayToAPlaceIsNotAnAttack()
    {
        var (s, _, holger) = Match(tower: true);
        var (g, home) = (s.Groups[holger.Group], s.Buildings.First(b => b.Owner == 0));
        var near = new TilePoint(home.Entrance.X + 8, home.Entrance.Y + 4);
        Field.Put(s, holger, new TilePoint(80, 20));
        Go(s, holger, near);
        Assert.False(s.IsApproaching(g, 0));
        s.Tick(new[] { new Command(s.TickCount, 1, CommandType.AttackBuilding, g.Id, home.Id) });
        Assert.True(s.IsApproaching(g, 0));
        // Räfsorna som går samma väg varslas som förut.
        var rakes = s.Groups[Put(s, 1, "rafsbrigaden", new TilePoint(80, 24)).Group];
        Run(s, 1);
        s.Tick(new[] { new Command(s.TickCount, 1, CommandType.MoveGroup, rakes.Id, near.X, near.Y) });
        Assert.True(s.IsApproaching(rakes, 0));
    }

    [Fact]
    public void WithoutPlacesTheHeroIsSeenLikeAnyoneElse()
    {
        var (s, _, holger) = Match();
        var home = Door(s, 0);
        Field.Put(s, holger, new TilePoint(80, 20));
        Go(s, holger, new TilePoint(home.X + 8, home.Y + 4));
        Assert.True(s.IsApproaching(s.Groups[holger.Group], 0));
    }
}
