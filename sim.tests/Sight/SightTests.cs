using System.Text.Json.Nodes;
using Hallonkriget.Sim.Advice;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Campaign;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.Military;
using Hallonkriget.Sim.People;
using Hallonkriget.Sim.Scouts;
using Hallonkriget.Sim.Sight;

namespace Hallonkriget.Sim.Tests.Sight;

/// <summary>Valet Sikt: vad man ser och minns med Bara det man ser, och att ingenting räknas med Allt syns.</summary>
public class SightTests
{
    private static readonly Command[] None = Array.Empty<Command>();
    private static readonly SightRules Rules = TestData.Game.Sight!;

    /// <summary>Två gårdar långt ifrån varandra, 0 i väster och 1 i öster.</summary>
    private static GameState Neighbours(SightRule sight = SightRule.Seen, byte teamOfThird = 0, GameData? data = null) => GameState.NewMatch(new MatchSetup(5, 120, 40,
        teamOfThird == 0
            ? new[] { Player(Faction.Torpet, 5), Player(Faction.Storgarden, 95) }
            : new[] { Player(Faction.Torpet, 5) with { Team = 1 }, Player(Faction.Storgarden, 95) with { Team = 2 }, Player(Faction.Storgarden, 50) with { Team = teamOfThird } },
        data ?? TestData.Game) { Sight = sight });

    /// <summary>Speldatan med en annan sikt.json.</summary>
    private static GameData With(string sight) => GameData.FromFiles(f => f == "sikt.json" ? sight : TestData.Read(f));

    /// <summary>Speldatan där en hustyp har sin egen synvidd.</summary>
    private static GameData WithHouse(string house, int radius)
    {
        var root = JsonNode.Parse(TestData.Read("sikt.json"))!;
        root["per_house"] = new JsonObject { [house] = radius };
        return With(root.ToJsonString());
    }

    private static PlayerSetup Player(Faction faction, int x) => new(faction, false, new TilePoint(x, 12));

    private static Building HomeOf(GameState s, int player) => s.Buildings.First(b => b.Owner == player);

    private static void Run(GameState s, int ticks)
    {
        for (int i = 0; i < ticks; i++) s.Tick(None);
    }

    private static void Give(GameState s, byte player, CommandType type, int a = 0, int b = 0, int c = 0) =>
        s.Tick(new[] { new Command(s.TickCount, player, type, a, b, c) });

    private static int Squad(GameState s, byte owner, int count, int x, int y)
    {
        var unit = s.Data.Unit("hogaffelgardet");
        var men = Enumerable.Range(0, count).Select(i => s.SpawnSoldier(owner, unit, new TilePoint(x + i % 5, y + i / 5))).ToList();
        Run(s, 2);
        return men[0].Group;
    }

    private static Building Place(GameState s, byte owner, string id, int x, int y, bool done = false)
    {
        var b = s.PlaceForTest(owner, s.Data.Building(id), new TilePoint(x, y));
        if (done) b.CompleteAtOnce(Array.Empty<GoodAmount>());
        return b;
    }

    /// <summary>Flyttar en soldat till en ruta på en gång.</summary>
    private static void Put(GameState s, int group, int x, int y)
    {
        foreach (var p in s.People.Where(p => p.Group == group))
        {
            Give(s, p.Owner, CommandType.HaltGroup, group);
            p.Tile = p.From = new TilePoint(x, y);
            p.Path.Clear();
            p.PathIndex = 0;
            s.Groups[group].Anchor = p.Tile;
        }
        Run(s, 10);
    }

    private static PathState PathAsSeen(GameState s, int player, int x, int y)
    {
        var shown = new GameMap(s.MapWidth, s.MapHeight);
        int i = s.Map.Index(new TilePoint(x, y));
        shown.SetLook(i, s.GroundAsSeen(player, new TilePoint(x, y)));
        return shown.PathAt(new TilePoint(x, y));
    }

    [Fact]
    public void WithEverythingInSightNothingIsKept()
    {
        var s = Neighbours(SightRule.All);
        Run(s, 50);
        Assert.Equal(s.HashWithoutSight(), s.Hash());
        Assert.All(s.People, p => Assert.Null(p.SeenUntil));
        Assert.True(s.Sees(0, new TilePoint(100, 15)));
        Assert.All(s.People, p => Assert.True(s.Sees(0, p)));
        Assert.True(s.Knows(0, Place(s, 1, "vedboden", 80, 12)));
    }

    [Fact]
    public void TheLandAndTheFarmsFromTheStartAreKnown()
    {
        var s = Neighbours();
        Assert.True(s.Knows(0, HomeOf(s, 1)));
        Assert.False(s.Sees(0, HomeOf(s, 1)));
        Assert.Equal(BuildingStage.Done, s.MemoryOf(0, HomeOf(s, 1)).Stage);
        Assert.All(Enumerable.Range(0, s.Map.TileCount), i => Assert.Equal(s.Map.LookAt(i), s.GroundAsSeen(0, s.Map.PointOf(i))));
        Assert.All(s.People, p => Assert.Equal(p.Owner == 0, s.Sees(0, p)));
        Assert.True(s.Sees(0, s.ScoutOf(0)!));
        Assert.False(s.Sees(0, s.ScoutOf(1)!));
    }

    [Fact]
    public void AQuickStartedFarmIsKnownToo()
    {
        var s = GameState.NewMatch(MatchSetup.OnMap(3, TestData.Map("grannarna"), TestData.Game, (Faction.Torpet, false), (Faction.Storgarden, false)) with { Sight = SightRule.Seen, Start = MatchStart.Quick });
        Assert.True(s.Buildings.Count(b => b.Owner == 1) > 3);
        Assert.All(s.Buildings, b => Assert.True(s.Knows(0, b)));
        Assert.All(Enumerable.Range(0, s.Map.TileCount), i => Assert.Equal(s.Map.LookAt(i), s.GroundAsSeen(0, s.Map.PointOf(i))));
    }

    /// <summary>Lika långt åt alla håll: rakt åt sidan precis så långt som det står i datan, och diagonalt inte längre.</summary>
    [Fact]
    public void APersonSeesAllAroundAsFarAsTheDataSays()
    {
        var s = Neighbours();
        Put(s, Squad(s, 0, 1, 60, 20), 60, 20);
        int r = Rules.People;
        foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
        {
            Assert.True(s.Sees(0, new TilePoint(60 + dx * r, 20 + dy * r)));
            Assert.False(s.Sees(0, new TilePoint(60 + dx * (r + 1), 20 + dy * (r + 1))));
        }
        Assert.False(s.Sees(0, new TilePoint(60 + r, 20 + r)));
        // Båda hållen lika, och över gränsen mellan två ord i raden (ruta 63 och 64).
        for (int dy = -r; dy <= r; dy++)
        for (int dx = 0; dx <= r; dx++)
            Assert.Equal(s.Sees(0, new TilePoint(60 - dx, 20 + dy)), s.Sees(0, new TilePoint(60 + dx, 20 + dy)));
    }

    [Fact]
    public void AHouseSeesFromItsWallsWhenItIsDone()
    {
        var s = Neighbours();
        var b = Place(s, 0, "vedboden", 60, 20);
        Run(s, 10);
        Assert.False(s.Sees(0, new TilePoint(60, 20)));
        Assert.True(s.Knows(0, b));
        b.CompleteAtOnce(Array.Empty<GoodAmount>());
        Run(s, 10);
        int left = 60 - Rules.Houses, right = 60 + b.Def.Width - 1 + Rules.Houses, bottom = 20 + b.Def.Height - 1 + Rules.Houses;
        Assert.True(s.Sees(0, new TilePoint(left, 20)));
        Assert.False(s.Sees(0, new TilePoint(left - 1, 20)));
        Assert.True(s.Sees(0, new TilePoint(right, 20)));
        Assert.False(s.Sees(0, new TilePoint(right + 1, 20)));
        Assert.True(s.Sees(0, new TilePoint(60, bottom)));
        Assert.False(s.Sees(0, new TilePoint(60, bottom + 1)));
        // Den som har tagit det ser inget därifrån, och inte vi heller.
        b.TakenBy = 1;
        Run(s, 10);
        Assert.False(s.Sees(0, new TilePoint(60, 20)));
        Assert.False(s.Sees(1, new TilePoint(60, 20)));
    }

    [Fact]
    public void AKindOfHouseCanSeeFartherThanTheOthers()
    {
        int far = Rules.Houses + 5;
        var s = Neighbours(data: WithHouse("hundkojan", far));
        Place(s, 0, "hundkojan", 60, 20, done: true);
        Place(s, 1, "honshuset", 50, 32, done: true);
        Run(s, 10);
        Assert.True(s.Sees(0, new TilePoint(60 - far, 20)));
        Assert.False(s.Sees(0, new TilePoint(60 - far - 1, 20)));
        Assert.True(s.Sees(1, new TilePoint(50 - Rules.Houses, 32)));
        Assert.False(s.Sees(1, new TilePoint(50 - Rules.Houses - 1, 32)));
    }

    /// <summary>
    /// Arons beslut: vedtraven är utkiken. Den ser längre än alla andra hus, och längre än Sixten och Major, så att den gör nytta vid
    /// landsvägen. Men bara medan vedkastaren är på plats: "vedtraven borde inte se långt om den är obemannad?" Utan vedkastare ser den
    /// som vilket hus som helst, och medan den byggs ingenting. Veden spelar ingen roll.
    /// </summary>
    [Fact]
    public void TheWoodpileIsTheLookoutWhileTheThrowerIsThere()
    {
        var data = TestData.Game;
        int far = Rules.Of(data.Building("vedtraven"));
        Assert.True(far > Rules.Scouts);
        foreach (var other in data.Buildings)
            if (other.Id != "vedtraven" && !other.IsWall) Assert.Equal(Rules.Houses, Rules.Of(other));
        var s = Neighbours();
        Place(s, 0, "vedtraven", 60, 20);
        Run(s, 10);
        Assert.False(s.Sees(0, new TilePoint(60 + Rules.Houses, 20)));

        s = Neighbours();
        var pile = Place(s, 0, "vedtraven", 60, 20, done: true);
        Run(s, 10);
        Assert.Equal(Rules.Houses, FarthestSeen(s, 60, 20));
        Assert.Equal(Rules.Houses, s.SightOf(pile));

        // På väg dit räcker inte: den som går ser som folk gör
        var thrower = s.SpawnPerson(0, PersonRole.Worker, new TilePoint(56, 20), "vedkastare");
        Until(s, () => pile.WorkerId == thrower.Id);
        Assert.False(pile.HasWorker);
        Run(s, 5);
        Assert.False(s.Sees(0, new TilePoint(60 + far, 20)));
        Until(s, () => pile.HasWorker);
        Run(s, 5);
        Assert.Equal(0, pile.InputCount(data.GoodIndex("ved")));
        Assert.Equal(far, FarthestSeen(s, 60, 20));
        Assert.Equal(far, s.SightOf(pile));
    }

    /// <summary>Den som är hemma och äter ser inget från traven, fast platsen är vedkastarens hela tiden. Kommer vedkastaren tillbaka ser den långt igen.</summary>
    [Fact]
    public void TheLookoutIsBlindWhileTheThrowerEats()
    {
        var s = Neighbours();
        int far = Rules.Of(s.Data.Building("vedtraven"));
        var table = Place(s, 0, "kafferepet", 20, 20, done: true);
        for (int i = 0; i < 5; i++) Assert.True(table.PutInput(s.Data.GoodIndex("knackebrod")));
        var pile = Place(s, 0, "vedtraven", 60, 20, done: true);
        var thrower = s.SpawnPerson(0, PersonRole.Worker, pile.Entrance, "vedkastare");
        Until(s, () => pile.HasWorker);
        Run(s, 5);
        Assert.Equal(far, FarthestSeen(s, 60, 20));

        thrower.Mood = 1 + s.Data.Mood.EatAt / 2;
        Until(s, () => !pile.HasWorker);
        Until(s, () => thrower.Tile.X < 45);
        Assert.Equal(thrower.Id, pile.WorkerId);
        Assert.Equal(Rules.Houses, FarthestSeen(s, 60, 20));

        Until(s, () => pile.HasWorker);
        Run(s, 5);
        Assert.Equal(far, FarthestSeen(s, 60, 20));
    }

    /// <summary>Så många rutor åt höger om punkten som spelare noll ser utan avbrott.</summary>
    private static int FarthestSeen(GameState s, int x, int y)
    {
        int tiles = 0;
        while (s.Sees(0, new TilePoint(x + tiles + 1, y))) tiles++;
        return tiles;
    }

    private static void Until(GameState s, Func<bool> done)
    {
        for (int i = 0; i < 6000 && !done(); i++) s.Tick(None);
        Assert.True(done());
    }

    /// <summary>Utan vedkastare är vedtraven ingen utkik, så rådgivaren säger att det fattas en, vad man än ser.</summary>
    [Theory, InlineData(SightRule.All), InlineData(SightRule.Seen)]
    public void TheAdvisorAsksForAThrower(SightRule sight)
    {
        var s = Neighbours(sight);
        Place(s, 0, "lillstugan", 20, 20, done: true);
        Place(s, 0, "vedtraven", 60, 20, done: true);
        var advisor = new Advisor(AdvisorLines.Parse(TestData.Read("radgivare.json"), Faction.Torpet), 0);
        for (int i = 0; i < Advisor.Grace + 100; i++)
        {
            s.Tick(None);
            advisor.Update(s);
        }
        Assert.Contains(WarningKind.NoWorker, advisor.Active);
    }

    /// <summary>Synvidden för en hustyp styr matchen och ska in i summan, och ett fel i filen ska märkas när den läses.</summary>
    [Fact]
    public void TheSightOfAKindOfHouseIsCheckedAndCounted()
    {
        GameData data = WithHouse("vedtraven", Rules.Houses + 5), alike = WithHouse("vedtraven", Rules.Houses);
        Assert.Equal(alike.FingerprintFor(null), data.FingerprintFor(null));
        Assert.NotEqual(alike.FingerprintFor(null, SightRule.Seen), data.FingerprintFor(null, SightRule.Seen));
        Assert.NotEqual(WithHouse("hundkojan", Rules.Houses + 5).FingerprintFor(null, SightRule.Seen), data.FingerprintFor(null, SightRule.Seen));
        Assert.Throws<GameDataException>(() => WithHouse("slottet", 12));
        Assert.Throws<GameDataException>(() => WithHouse("gardsgard", 12));
        Assert.Throws<GameDataException>(() => WithHouse("vedtraven", 0));
    }

    [Fact]
    public void AFenceSeesNothing()
    {
        var s = Neighbours();
        Place(s, 0, "gardsgard", 60, 20, done: true);
        Run(s, 10);
        Assert.False(s.Sees(0, new TilePoint(60, 20)));
    }

    [Fact]
    public void AHouseIsKnownWhenSomeoneHasSeenItAndRememberedAsItWas()
    {
        var s = Neighbours();
        var b = Place(s, 1, "vedboden", 70, 20);
        Run(s, 10);
        Assert.False(s.Knows(0, b));
        Assert.False(s.MemoryOf(0, b).IsKnown);
        Assert.True(s.Knows(1, b));

        int g = Squad(s, 0, 1, 60, 30);
        Put(s, g, 66, 20);
        Assert.True(s.Sees(0, b));
        int seen = s.MemoryOf(0, b).SeenAt;
        Assert.Equal(s.TickCount, seen);

        Put(s, g, 50, 30);
        b.CompleteAtOnce(Array.Empty<GoodAmount>());
        Run(s, 100);
        Assert.True(s.Knows(0, b));
        Assert.False(s.Sees(0, b));
        Assert.Equal(BuildingStage.Construction, s.MemoryOf(0, b).Stage);
        Assert.InRange(s.MemoryOf(0, b).SeenAt, seen - 5, s.TickCount - 100);

        Put(s, g, 66, 20);
        Assert.Equal(BuildingStage.Done, s.MemoryOf(0, b).Stage);
    }

    [Fact]
    public void ADemolishedHouseStandsInMemoryUntilSomeoneLooks()
    {
        var s = Neighbours();
        var b = Place(s, 1, "vedboden", 70, 20, done: true);
        int g = Squad(s, 0, 1, 66, 20);
        Run(s, 10);
        Put(s, g, 50, 30);
        int tile = s.Map.Index(b.Origin);
        Give(s, 1, CommandType.Demolish, b.Id);
        for (int i = 0; i < 6000 && b.Stage != BuildingStage.Ruined; i++) s.Tick(None);
        Assert.Equal(BuildingStage.Ruined, b.Stage);
        Assert.NotEqual(s.Map.LookAt(tile), s.GroundAsSeen(0, b.Origin));
        Assert.Equal(BuildingStage.Done, s.MemoryOf(0, b).Stage);
        Assert.Equal(s.Map.LookAt(tile), s.GroundAsSeen(1, b.Origin));

        Put(s, g, 66, 20);
        Assert.Equal(s.Map.LookAt(tile), s.GroundAsSeen(0, b.Origin));
        Assert.False(s.MemoryOf(0, b).Stands);
        Put(s, g, 50, 30);
        Assert.False(s.MemoryOf(0, b).Stands);
    }

    /// <summary>Vyns karta är simuleringens där någon ser, och minnet där ingen gör det (Eyesight i game/View).</summary>
    [Fact]
    public void TheWholeMapCanBeCopiedAsItIsKnown()
    {
        var s = Neighbours();
        var b = Place(s, 1, "vedboden", 70, 20, done: true);
        var shown = new GameMap(s.MapWidth, s.MapHeight);
        var lit = new bool[s.Map.TileCount];
        s.CopyGroundAsSeen(0, shown, lit);
        Assert.Equal(0, shown.OccupantAt(b.Origin));
        Assert.All(s.Map.AllTiles(), p => Assert.Equal(s.GroundAsSeen(0, p), shown.LookAt(s.Map.Index(p))));
        Assert.All(s.Map.AllTiles(), p => Assert.Equal(s.Sees(0, p), lit[s.Map.Index(p)]));

        Squad(s, 0, 1, 66, 20);
        Run(s, 10);
        int version = shown.Version;
        s.CopyGroundAsSeen(0, shown, lit);
        Assert.Equal(b.Id + 1, shown.OccupantAt(b.Origin));
        Assert.NotEqual(version, shown.Version);
        version = shown.Version;
        s.CopyGroundAsSeen(0, shown, lit);
        Assert.Equal(version, shown.Version);
    }

    [Fact]
    public void PathsAreSeenAndRememberedAndTheOwnAreAlwaysKnown()
    {
        var s = Neighbours();
        s.Map.SetPath(new TilePoint(70, 20), PathState.Trodden);
        s.Map.SetOwner(new TilePoint(70, 20), 1);
        Run(s, 10);
        Assert.Equal(PathState.None, PathAsSeen(s, 0, 70, 20));
        Assert.Equal(PathState.Trodden, PathAsSeen(s, 1, 70, 20));

        int g = Squad(s, 0, 1, 66, 20);
        Run(s, 10);
        Assert.Equal(PathState.Trodden, PathAsSeen(s, 0, 70, 20));
        Put(s, g, 50, 30);
        s.Map.SetPath(new TilePoint(70, 20), PathState.Gravel);
        Run(s, 10);
        Assert.Equal(PathState.Trodden, PathAsSeen(s, 0, 70, 20));

        // Stigen man själv ritar där ingen ser syns för den som ritade den, och inte för grannen.
        Give(s, 0, CommandType.PlanPath, 60, 5);
        Run(s, 10);
        Assert.False(s.Sees(0, new TilePoint(60, 5)));
        Assert.Equal(PathState.Planned, PathAsSeen(s, 0, 60, 5));
        Assert.Equal(PathState.None, PathAsSeen(s, 1, 60, 5));
    }

    [Fact]
    public void PeopleAreSeenAndForAMomentAfter()
    {
        var s = Neighbours();
        int mine = Squad(s, 0, 1, 60, 20), theirs = Squad(s, 1, 1, 60, 34);
        var p = s.People.Single(p => p.Group == theirs);
        Run(s, 10);
        Assert.False(s.Sees(0, p));
        Assert.False(s.Sees(0, s.Groups[theirs]));

        s.People.Single(q => q.Group == mine).Mood = 100;
        p.Tile = p.From = new TilePoint(60, 26);
        s.Groups[theirs].Anchor = p.Tile;
        Run(s, 5);
        Assert.True(s.Sees(0, p));
        Assert.True(s.Sees(0, s.Groups[theirs]));

        // Bort igen, och ingen slåss: fyra sekunder, och högst en halv till innan laget tittar efter.
        foreach (var q in s.People) q.Foe = -1;
        p.Tile = p.From = new TilePoint(60, 38);
        var q0 = s.People.Single(q => q.Group == mine);
        q0.Tile = q0.From = new TilePoint(60, 5);
        s.Groups[mine].Anchor = q0.Tile;
        s.Groups[theirs].Anchor = p.Tile;
        Run(s, Rules.LingerTicks - 10);
        Assert.True(s.Sees(0, p));
        Run(s, 15);
        Assert.False(s.Sees(0, p));
    }

    /// <summary>En skytt når längre än folk ser. Skjuter någon på en av våra syns den ändå.</summary>
    [Fact]
    public void TheOneWhoShootsAtUsIsAlwaysSeen()
    {
        var s = Neighbours();
        var far = s.Data.Units.First(u => u.Range > Rules.People && u.Fixed is null);
        int mine = Squad(s, 0, 1, 60, 20);
        var p = s.SpawnSoldier(1, far, new TilePoint(60, 20 + far.Range));
        p.Shots = 5;
        bool shot = false;
        for (int i = 0; i < 100 && !shot; i++)
        {
            s.Tick(None);
            shot = p.Foe >= 0;
        }
        Assert.True(shot, $"{far.Id} skjuter inte");
        Assert.False(s.Sees(0, p.Tile));
        Run(s, 5);
        Assert.True(s.Sees(0, p));
        Assert.True(s.Sees(0, s.Groups[p.Group]));
        Assert.Contains(s.People, q => q.Group == mine);
    }

    [Fact]
    public void TheOneIndoorsSeesNothingItself()
    {
        var s = Neighbours();
        int g = Squad(s, 0, 1, 60, 20);
        Run(s, 10);
        Assert.True(s.Sees(0, new TilePoint(62, 20)));
        s.People.Single(p => p.Group == g).Inside = true;
        Run(s, 10);
        Assert.False(s.Sees(0, new TilePoint(62, 20)));
    }

    [Fact]
    public void SixtenSeesFarFromHomeAndWhereHeGoesButNotUnderTheHouse()
    {
        var s = Neighbours();
        var cat = s.ScoutOf(0)!;
        var home = cat.Tile;
        Assert.True(s.Sees(0, new TilePoint(home.X + Rules.Scouts, home.Y)));
        cat.State = ScoutState.Hiding;
        cat.Timer = 1000;
        Run(s, 10);
        Assert.False(s.Sees(0, new TilePoint(home.X + Rules.Scouts, home.Y)));
        cat.State = ScoutState.Home;
        Run(s, 10);

        Give(s, 0, CommandType.SendScout, 60, 20, -1);
        for (int i = 0; i < 3000 && cat.State != ScoutState.Busy; i++) s.Tick(None);
        Assert.Equal(ScoutState.Busy, cat.State);
        Run(s, 10);
        Assert.True(s.Sees(0, new TilePoint(60 + Rules.Scouts, 20)));
        Assert.False(s.Sees(0, new TilePoint(home.X + Rules.Scouts, home.Y)));
    }

    [Fact]
    public void TeammatesShareTheirEyes()
    {
        var s = Neighbours(teamOfThird: 1);
        var friend = HomeOf(s, 2);
        Assert.True(s.Sees(0, friend));
        Assert.True(s.Sees(0, friend.Entrance));
        Assert.All(s.People.Where(p => p.Owner == 2), p => Assert.True(s.Sees(0, p)));
        Assert.False(s.Sees(1, friend.Entrance));
        // Grannen går fram till lagkamratens hus, och då ser båda den.
        int g = Squad(s, 1, 1, 58, 20);
        Run(s, 10);
        Assert.True(s.Sees(2, s.Groups[g]));
        Assert.True(s.Sees(0, s.Groups[g]));
    }

    // ---- Order ----

    [Fact]
    public void NoOneCanBeAttackedUnseen()
    {
        var s = Neighbours();
        int mine = Squad(s, 0, 3, 40, 20), theirs = Squad(s, 1, 3, 70, 20);
        var hidden = Place(s, 1, "vedboden", 74, 28, done: true);
        Run(s, 10);
        Give(s, 0, CommandType.AttackGroup, mine, theirs);
        Assert.Equal(GroupOrder.Idle, s.Groups[mine].Order);
        Give(s, 0, CommandType.AttackBuilding, mine, hidden.Id);
        Assert.Equal(GroupOrder.Idle, s.Groups[mine].Order);
        // Nummer som inte finns är som förut.
        Give(s, 0, CommandType.AttackGroup, mine, 999);
        Give(s, 0, CommandType.AttackBuilding, mine, -4);
        Assert.Equal(GroupOrder.Idle, s.Groups[mine].Order);
        // Grannens hus från början vet man var det står, och dem man ser får man anfalla.
        Give(s, 0, CommandType.AttackBuilding, mine, HomeOf(s, 1).Id);
        Assert.Equal(GroupOrder.AttackBuilding, s.Groups[mine].Order);

        // Sixten går till platsen, men får inte veta att det står ett hus där.
        Give(s, 0, CommandType.SendScout, hidden.Entrance.X, hidden.Entrance.Y, hidden.Id);
        Assert.Equal(ScoutState.Going, s.ScoutOf(0)!.State);
        Assert.Equal(-1, s.ScoutOf(0)!.House);
    }

    [Fact]
    public void WithEverythingInSightAnOrderIsAsBefore()
    {
        var s = Neighbours(SightRule.All);
        int mine = Squad(s, 0, 3, 40, 20), theirs = Squad(s, 1, 3, 70, 20);
        Give(s, 0, CommandType.AttackGroup, mine, theirs);
        Assert.Equal(GroupOrder.AttackGroup, s.Groups[mine].Order);
    }

    [Fact]
    public void AGroupThatLosesItsTargetGoesWhereItWasLastSeen()
    {
        var s = Neighbours();
        int mine = Squad(s, 0, 3, 40, 20), theirs = Squad(s, 1, 3, 40, 27);
        foreach (var p in s.People.Where(p => p.Group == theirs)) p.Tile = p.From = new TilePoint(p.Tile.X, 26);
        Run(s, 6);
        Give(s, 0, CommandType.AttackGroup, mine, theirs);
        Assert.Equal(GroupOrder.AttackGroup, s.Groups[mine].Order);
        // Grannen är med ens långt borta, som om en traktor hade kört i väg med dem.
        var men = s.People.Where(p => p.Group == theirs).ToList();
        var last = s.Groups[mine].Anchor;
        foreach (var p in men)
        {
            p.Tile = p.From = new TilePoint(p.Tile.X + 6, 38);
            p.Path.Clear();
            p.PathIndex = 0;
            p.Foe = -1;
        }
        s.Groups[theirs].Anchor = new TilePoint(46, 38);
        foreach (var p in s.People.Where(p => p.Group == mine)) p.Foe = -1;
        for (int i = 0; i < 80 && s.Groups[mine].Order == GroupOrder.AttackGroup; i++) s.Tick(None);
        Assert.NotEqual(GroupOrder.AttackGroup, s.Groups[mine].Order);
        Assert.True(Math.Abs(s.Groups[mine].Anchor.Y - last.Y) < 14);
    }

    [Fact]
    public void AGroupWalksToTheHouseItRemembersAndFindsItGone()
    {
        var s = Neighbours();
        var b = Place(s, 1, "vedboden", 70, 20, done: true);
        int mine = Squad(s, 0, 3, 66, 20);
        Run(s, 10);
        foreach (var p in s.People.Where(p => p.Group == mine)) (p.Tile, p.From) = (new TilePoint(p.Tile.X - 26, 20), new TilePoint(p.Tile.X - 26, 20));
        s.Groups[mine].Anchor = new TilePoint(40, 20);
        Run(s, 10);
        b.Ruin();
        b.Vanish();
        for (int y = 20; y < 20 + b.Def.Height; y++)
        for (int x = 70; x < 70 + b.Def.Width; x++) s.Map.SetOccupant(new TilePoint(x, y), 0);
        Give(s, 0, CommandType.AttackBuilding, mine, b.Id);
        Run(s, 20);
        Assert.Equal(GroupOrder.AttackBuilding, s.Groups[mine].Order);
        for (int i = 0; i < 1000 && s.Groups[mine].Order != GroupOrder.Idle; i++) s.Tick(None);
        Assert.Equal(GroupOrder.Idle, s.Groups[mine].Order);
        Assert.Equal(BuildingStage.Ruined, s.MemoryOf(0, b).Stage);
        Assert.InRange(s.GroupCenter(s.Groups[mine]).X, 60, 75);
    }

    // ---- När det är över ----

    [Fact]
    public void TheOneWhoIsOutSeesEverything()
    {
        var s = Neighbours(teamOfThird: 1);
        Assert.False(s.SeesEverything(0));
        Assert.True(s.SeesEverything(-1));
        s.Players[0].Defeated = true;
        Assert.False(s.SeesEverything(0));
        s.Players[2].Defeated = true;
        Assert.True(s.SeesEverything(0));
        Assert.False(s.SeesEverything(1));
        Run(s, 20);
        Assert.True(s.Winner >= 0);
        Assert.True(s.SeesEverything(1));
    }

    [Fact]
    public void AMissionShowsEverything()
    {
        var mission = TestData.Game.Campaign.Missions[0];
        var setup = MatchSetup.ForMission(mission, TestData.Game) with { Sight = SightRule.Seen };
        var s = GameState.NewMatch(setup);
        Assert.Equal(SightRule.All, s.Sight);
        Assert.True(s.SeesEverything(0));
        Assert.Equal(TestData.Game.FingerprintFor(mission), Sim.Replay.Replay.For(setup).DataFingerprint);
    }

    // ---- Filerna ----

    [Fact]
    public void TheChoiceFollowsInTheReplayAndTheSnapshot()
    {
        var setup = MatchSetup.OnMap(9, TestData.Map("grannarna"), TestData.Game, (Faction.Torpet, true), (Faction.Storgarden, true)) with { Sight = SightRule.Seen, Start = MatchStart.Quick };
        var s = GameState.NewMatch(setup);
        var replay = Sim.Replay.Replay.For(setup);
        for (int i = 0; i < 6000; i++)
        {
            s.Tick(None);
            replay.AfterTick(s);
        }
        var loaded = Sim.Replay.Replay.FromBytes(replay.ToBytes());
        Assert.Equal(SightRule.Seen, loaded.Sight);
        Assert.True(loaded.Fits(TestData.Game));
        Assert.Equal(s.Hash(), loaded.Play(TestData.Game).Hash());
        // En fil från före valet är en match där allt syns.
        Assert.Equal(SightRule.All, Sim.Replay.Replay.FromBytes(replay.ToBytes(8)).Sight);

        var copy = Sim.Replay.Snapshot.Read<GameState>(Sim.Replay.Snapshot.Write(s, TestData.Game), TestData.Game);
        Assert.Equal(s.Hash(), copy.Hash());
        for (int i = 0; i < 300; i++)
        {
            s.Tick(None);
            copy.Tick(None);
        }
        Assert.Equal(s.Hash(), copy.Hash());
    }

    /// <summary>Datorn ser allt i båda, så matchen är densamma ruta för ruta: bara det som är sett skiljer.</summary>
    [Theory]
    [InlineData("grannarna", 21)]
    [InlineData("hallonbacken", 4)]
    public void TheComputerPlaysTheSameMatch(string mapId, ulong seed)
    {
        var map = TestData.Map(mapId);
        var players = map.Starts.Select((_, i) => new PlayerSetup(i % 2 == 0 ? Faction.Torpet : Faction.Storgarden, true, null, Difficulty.Hard)).ToArray();
        var setup = MatchSetup.OnMap(seed, map, TestData.Game, players) with { Start = MatchStart.Quick };
        var open = GameState.NewMatch(setup);
        var seen = GameState.NewMatch(setup with { Sight = SightRule.Seen });
        for (int t = 0; t < 40 * 600 && open.Winner < 0; t++)
        {
            open.Tick(None);
            seen.Tick(None);
            if (t % 50 == 0) Assert.True(open.HashWithoutSight() == seen.HashWithoutSight(), $"Matcherna går isär vid tick {t}");
        }
        Assert.Equal(open.Hash(), seen.HashWithoutSight());
        Assert.NotEqual(open.Hash(), seen.Hash());
    }

    /// <summary>
    /// Siktens tal styr matchen när valet är gjort. De står inte i Fingerprint, så FingerprintCoverageTests ser dem inte: här
    /// ändras vart och ett, och då ska summan för en sådan match bli en annan men den vanliga vara densamma.
    /// </summary>
    [Fact]
    public void EveryNumberInTheFileChangesTheSumOfAMatchWithTheRule()
    {
        var root = JsonNode.Parse(TestData.Read("sikt.json"))!.AsObject();
        var numbers = root.Where(n => !n.Key.StartsWith('_') && n.Key != "shade_percent" && n.Value is JsonValue).Select(n => n.Key).ToList();
        Assert.Equal(4, numbers.Count);
        foreach (string number in numbers)
        {
            var changed = JsonNode.Parse(TestData.Read("sikt.json"))!;
            changed[number] = root[number]!.GetValue<int>() + 1;
            var data = With(changed.ToJsonString());
            Assert.Equal(TestData.Game.Fingerprint, data.Fingerprint);
            Assert.Equal(TestData.Game.FingerprintFor(null), data.FingerprintFor(null));
            Assert.NotEqual(TestData.Game.FingerprintFor(null, SightRule.Seen), data.FingerprintFor(null, SightRule.Seen));

            changed[number] = -1;
            Assert.Throws<GameDataException>(() => With(changed.ToJsonString()));
        }
    }

    /// <summary>Hur mörk skuggan är syns bara i bild. Den som ändrar den kan spela med de andra och öppna sina gamla matcher.</summary>
    [Fact]
    public void HowDarkTheShadeIsChangesNoSum()
    {
        static GameData Shaded(int percent)
        {
            var root = JsonNode.Parse(TestData.Read("sikt.json"))!;
            root["shade_percent"] = percent;
            return With(root.ToJsonString());
        }
        Assert.InRange(Rules.ShadePercent, 20, 60);
        var lighter = Shaded(20);
        Assert.Equal(20, lighter.Sight!.ShadePercent);
        Assert.Equal(TestData.Game.FingerprintFor(null, SightRule.Seen), lighter.FingerprintFor(null, SightRule.Seen));
        foreach (int percent in new[] { -1, 91 }) Assert.Throws<GameDataException>(() => Shaded(percent));
    }
}
