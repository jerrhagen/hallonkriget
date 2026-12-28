using Hallonkriget.Sim.Ai;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Map;

namespace Hallonkriget.Sim.Tests.Map;

/// <summary>
/// Skirmishkartorna i data/maps: lika för alla nära stugan, med allt en gård behöver inom räckhåll, och datorn klarar att
/// bygga en gård på dem. Klarar den inte en karta ska kartan ändras, inte datorn.
/// </summary>
public class SkirmishMapTests
{
    public static readonly TheoryData<string, int> Maps = new()
    {
        { "slatten", 2 }, { "skogstjarnen", 2 }, { "myrbacken", 2 }, { "hallonbacken", 4 },
    };

    private static GameState Start(string id, ulong seed = 1, PlaceRule places = PlaceRule.None)
    {
        var def = TestData.Map(id);
        var players = def.Starts.Select((_, i) => new PlayerSetup((Faction)(i % 2), true)).ToArray();
        return GameState.NewMatch(MatchSetup.OnMap(seed, def, TestData.Game, players) with { Places = places });
    }

    private static TilePoint Middle(TilePoint start) => new(start.X + MapPainter.HouseSize / 2, start.Y + MapPainter.HouseSize / 2);

    private static int Distance(TilePoint a, TilePoint b) => Math.Max(Math.Abs(a.X - b.X), Math.Abs(a.Y - b.Y));

    /// <summary>Hur mycket spelaren har av terrängen på sin egen tomt inom så många rutor från stugan.</summary>
    private static int Own(GameState s, int player, Terrain terrain, int within) => s.Map.AllTiles().Count(p =>
        s.Map.TerrainAt(p) == terrain && s.Map.OwnerAt(p) == player && Distance(p, HomeMiddle(s, player)) <= within);

    private static Building Home(GameState s, int player) => s.Buildings.First(b => b.Owner == player);
    private static TilePoint HomeMiddle(GameState s, int player) => Middle(Home(s, player).Origin);

    [Theory, MemberData(nameof(Maps))]
    public void TheMapHasANameAndRoomForEveryone(string id, int farms)
    {
        var def = TestData.Map(id);
        Assert.Equal(id, def.Id);
        Assert.Equal(farms, def.Starts.Length);
        Assert.NotEmpty(def.Name);
        Assert.NotEmpty(def.About);
        // Tomterna täcker kartan: det finns ingen ruta utan ägare och ingen med två.
        Assert.Equal(def.Width * def.Height, def.Territories.Sum(t => (t.X1 - t.X0 + 1) * (t.Y1 - t.Y0 + 1)));
        var map = Start(id).Map;
        Assert.DoesNotContain(map.AllTiles(), p => map.OwnerAt(p) == GameMap.NoOwner);
        foreach (var b in TestData.Game.Buildings.Where(b => !b.Buildable)) Assert.Equal((MapPainter.HouseSize, MapPainter.HouseSize), (b.Width, b.Height));
    }

    /// <summary>
    /// Nära stugan är marken ruta för ruta en spegelbild av den första gårdens, för där byggs gården.
    /// Längre bort ska halvorna skilja sig, så att kartan ser ut som ett landskap.
    /// </summary>
    [Theory, MemberData(nameof(Maps))]
    public void TheLandAroundEveryFarmIsMirroredAndTheRestIsNot(string id, int farms)
    {
        const int near = 12;
        // Glänta och storskog är bakgrunden, och den är lika på många ställen ändå.
        static bool Background(Terrain t) => t is Terrain.Clearing or Terrain.Forest;
        var s = Start(id);
        var map = s.Map;
        for (int i = 1; i < farms; i++)
        {
            bool east = i is 1 or 2, south = i is 2 or 3;
            TilePoint Mirror(TilePoint p) => new(east ? map.Width - 1 - p.X : p.X, south ? map.Height - 1 - p.Y : p.Y);
            Assert.Equal(Mirror(HomeMiddle(s, 0)), HomeMiddle(s, i));
            int same = 0, far = 0;
            foreach (var p in map.AllTiles())
            {
                var (here, there) = (map.TerrainAt(p), map.TerrainAt(Mirror(p)));
                if (Distance(p, HomeMiddle(s, 0)) <= near) Assert.True(here == there, $"{p} är {here}, men {there} hos gård {i}");
                else if (!Background(here) || !Background(there))
                {
                    far++;
                    if (here == there) same++;
                }
            }
            Assert.True(same * 2 < far, $"{same} av {far} rutor längre bort är lika hos gård {i}: kartan ser ut som ett mönster");
        }
    }

    /// <summary>Alla kartor för två eller fler har höjder, Grannarna också.</summary>
    public static readonly TheoryData<string, int> Hilly = new()
    {
        { "grannarna", 2 }, { "slatten", 2 }, { "skogstjarnen", 2 }, { "myrbacken", 2 }, { "hallonbacken", 4 },
    };

    /// <summary>
    /// Kullarna står likadant hos alla. I kartfilen är höjden i varje hörn nära stugan en spegelbild av den första
    /// gårdens (ett par steg när, där en fri sjös sänka når in). Av gläntan där gården byggs först är lika stor del jämn
    /// hos alla, och av gläntan omkring går lika stor del att bygga på. Längre bort får landskapet vara sitt eget.
    /// </summary>
    [Theory, MemberData(nameof(Hilly))]
    public void TheHillsAreTheSameAroundEveryFarm(string id, int farms)
    {
        var def = TestData.Map(id);
        var s = Start(id);
        var map = s.Map;
        var even = new int[farms];
        var buildable = new int[farms];
        for (int i = 0; i < farms; i++)
        {
            List<TilePoint> Around(int within) => map.AllTiles().Where(p => map.TerrainAt(p) == Terrain.Clearing && map.OwnerAt(p) == i && Distance(p, HomeMiddle(s, i)) <= within).ToList();
            // Där gården byggs först ska lika mycket vara jämnt. Längre ut är landskapet fritt, men lika mycket ska gå att bygga på.
            var core = Around(16);
            var wide = Around(24);
            even[i] = 100 * core.Count(p => map.SlopeAt(p) <= TerrainRules.EvenEnough) / core.Count;
            buildable[i] = 100 * wide.Count(p => map.SlopeAt(p) <= TerrainRules.MaxBuildSlope) / wide.Count;
        }
        Assert.True(buildable.Max() - buildable.Min() <= 3, $"procent av gläntan inom 24 rutor som går att bygga på: {string.Join(", ", buildable)}");
        Assert.True(even.Max() - even.Min() <= 3, $"procent av gläntan inom 16 rutor som är jämn: {string.Join(", ", even)}");

        int Height(int x, int y) => def.Heights[y * (def.Width + 1) + x];
        var home = Middle(def.Starts[0]);
        for (int i = 1; i < farms; i++)
        {
            bool east = i is 1 or 2, south = i is 2 or 3;
            int different = 0;
            for (int y = 0; y <= def.Height; y++)
            for (int x = 0; x <= def.Width; x++)
            {
                int here = Height(x, y), there = Height(east ? def.Width - x : x, south ? def.Height - y : y);
                // Hörnet hör till de fyra rutorna omkring det. Stugans mitt ligger en halv ruta från hörnen.
                int away = Math.Max(Math.Abs(2 * x - 2 * home.X - 1), Math.Abs(2 * y - 2 * home.Y - 1)) / 2;
                if (away <= 8) Assert.True(here == there, $"hörnet {x},{y} är {here}, men {there} hos gård {i}");
                else if (away <= 11) Assert.True(Math.Abs(here - there) <= 3, $"hörnet {x},{y} är {here}, men {there} hos gård {i}");
                else if (here != there) different++;
            }
            Assert.True(different > 200, $"bara {different} hörn skiljer sig hos gård {i}: höjderna är ett mönster");
        }
    }

    /// <summary>
    /// Det ska synas att kartan är kuperad: det skiljer minst trettio steg mellan lägst och högst, minst en tiondel av
    /// gläntan lutar så att marken måste jämnas, och ändå går det mesta att bygga på. Gårdsplanen är plan.
    /// </summary>
    [Theory, MemberData(nameof(Hilly))]
    public void TheMapHasHillsAndStillRoomToBuild(string id, int farms)
    {
        var s = Start(id);
        var map = s.Map;
        int low = int.MaxValue, high = 0;
        for (int y = 0; y <= map.Height; y++)
        for (int x = 0; x <= map.Width; x++)
            (low, high) = (Math.Min(low, map.HeightAt(x, y)), Math.Max(high, map.HeightAt(x, y)));
        Assert.True(high - low >= 30, $"{id}: bara {high - low} steg mellan lägst och högst");

        var clearing = map.AllTiles().Where(p => map.TerrainAt(p) == Terrain.Clearing).ToList();
        int sloping = clearing.Count(p => map.SlopeAt(p) > TerrainRules.EvenEnough), steep = clearing.Count(p => map.SlopeAt(p) > TerrainRules.MaxBuildSlope);
        Assert.True(sloping * 10 >= clearing.Count, $"{id}: bara {sloping} av {clearing.Count} gläntrutor lutar");
        Assert.True(steep * 8 <= clearing.Count, $"{id}: {steep} av {clearing.Count} gläntrutor är för branta att bygga på");
        for (int i = 0; i < farms; i++)
        {
            var home = HomeMiddle(s, i);
            foreach (var p in map.AllTiles().Where(p => Distance(p, home) <= 3))
                Assert.True(map.SlopeAt(p) <= TerrainRules.EvenEnough, $"{id}: gårdsplanen lutar {map.SlopeAt(p)} på {p}");
        }
        // Ingen brant stänger vägen mellan gårdarna, varken till fots eller med traktor.
        var paths = new Pathfinder(map);
        for (int i = 1; i < farms; i++)
        foreach (var move in new[] { MoveClass.Foot, MoveClass.Vehicle })
            Assert.True(paths.CanReach(Home(s, 0).Entrance, Home(s, i).Entrance, move), $"{id}: gård {i} går inte att nå");
    }

    /// <summary>
    /// Där gården byggs går varje glänta att jämna och bygga på, och där står inget berg. Annars får datorn ställa husen
    /// på andra ställen än på en platt karta, vägarna blir längre och balansen en annan: en för brant kulle elva rutor
    /// från stugan på Grannarna flyttade Lillstugan, och datorn klarade ett tidigt anfall i 78 procent av 256 matcher
    /// mot 86.
    /// </summary>
    [Theory, MemberData(nameof(Maps))]
    public void WhereTheFarmIsBuiltTheGroundCanAlwaysBeLevelled(string id, int farms)
    {
        var s = Start(id);
        var map = s.Map;
        for (int i = 0; i < farms; i++)
        {
            var home = HomeMiddle(s, i);
            foreach (var p in map.AllTiles().Where(p => (p.X - home.X) * (p.X - home.X) + (p.Y - home.Y) * (p.Y - home.Y) <= 20 * 20))
            {
                if (map.TerrainAt(p) == Terrain.Clearing) Assert.True(map.SlopeAt(p) <= TerrainRules.MaxBuildSlope, $"{id}: {p} vid gård {i} lutar {map.SlopeAt(p)} och går inte att bygga på");
                if ((p.X - home.X) * (p.X - home.X) + (p.Y - home.Y) * (p.Y - home.Y) <= 16 * 16) Assert.True(map.TerrainAt(p) != Terrain.Cliff, $"{id}: berg i dagen på {p}, mitt i gård {i}");
            }
        }
    }

    /// <summary>Längre bort behöver marken inte vara lika, men ingen ska ha mycket mer än en annan av det som en gård lever av.</summary>
    [Theory, MemberData(nameof(Maps))]
    public void NoFarmHasMuchMoreThanAnother(string id, int farms)
    {
        var s = Start(id);
        foreach (var (terrain, within) in new[]
        {
            (Terrain.Clearing, 20), (Terrain.Clearing, 32), (Terrain.Forest, 40), (Terrain.Stony, 40), (Terrain.ScrapHeap, 25), (Terrain.ScrapHeap, 40),
        })
        {
            var have = Enumerable.Range(0, farms).Select(i => Own(s, i, terrain, within)).ToArray();
            Assert.True(have.Min() * 4 >= have.Max() * 3, $"{terrain} inom {within}: {string.Join(", ", have)}");
        }
    }

    /// <summary>Lika långt till gränsen på vägen till den närmaste grannen, och lika långt till hallonen, på tio procent när.</summary>
    [Theory, MemberData(nameof(Maps))]
    public void TheWayToTheNeighbourIsEquallyLong(string id, int farms)
    {
        var s = Start(id);
        var paths = new Pathfinder(s.Map);
        var way = new List<TilePoint>();
        foreach (var move in new[] { MoveClass.Foot, MoveClass.Vehicle })
        for (int i = 0; i < farms; i += 2)
        {
            var (a, b) = (Home(s, i).Entrance, Home(s, i + 1).Entrance);
            Assert.True(paths.FindPath(a, b, move, way));
            int whole = paths.LastCost;
            var border = way.First(p => s.Map.OwnerAt(p) != i);
            Assert.True(paths.FindPath(a, border, move, new List<TilePoint>()));
            Assert.InRange(paths.LastCost * 100 / whole, 45, 55);
        }

        var berries = s.Map.AllTiles().Where(p => s.Map.TerrainAt(p) == Terrain.RaspberryThicket).ToList();
        if (farms == 2)
        {
            var nearest = Enumerable.Range(0, farms).Select(i => berries.Min(p => GameState.Distance(p, Home(s, i).Entrance))).ToArray();
            Assert.True(nearest.Min() * 10 >= nearest.Max() * 9, $"till hallonen: {string.Join(", ", nearest)}");
            return;
        }
        // Med fyra gårdar räknas den väg bärplockaren går: fågelvägen var lika lång på Hallonbacken medan den ena gick en fjärdedel längre.
        var walks = Enumerable.Range(0, farms).Select(i => berries.Min(p => paths.FindPath(Home(s, i).Entrance, p, MoveClass.Foot, way) ? paths.LastCost : int.MaxValue)).ToArray();
        Assert.True(walks.Min() * 10 >= walks.Max() * 8, $"till hallonen: {string.Join(", ", walks)}");
    }

    /// <summary>
    /// Gubbens väg till alla platser tillsammans är lika lång för alla gårdar, på tio procent när. Husen som står från början står olika
    /// hos Torpet och Storgården och gör vägen ut ur gården olika lång, så det gäller med vilka läger som helst på startplatserna. De två
    /// närmaste får skilja mer, för platserna ligger där landskapet har rum för dem.
    /// </summary>
    [Theory, MemberData(nameof(Hilly))]
    public void TheWayToThePlacesIsEquallyLong(string id, int farms)
    {
        var def = TestData.Map(id);
        foreach (string lineup in new[] { "TTTT", "SSSS", "TSTS", "STST" })
        {
            var players = def.Starts.Select((_, i) => new PlayerSetup(lineup[i] == 'T' ? Faction.Torpet : Faction.Storgarden, true)).ToArray();
            var s = GameState.NewMatch(MatchSetup.OnMap(1, def, TestData.Game, players) with { Places = PlaceRule.Places });
            var paths = new Pathfinder(s.Map);
            var ways = Enumerable.Range(0, farms).Select(i => s.Places.Select(p =>
            {
                Assert.True(paths.FindPath(Home(s, i).Entrance, p.Tile, MoveClass.Foot, new List<TilePoint>()), $"{id}: gård {i} kommer inte till {p.Def.Id} {p.Tile}");
                return paths.LastCost;
            }).Order().ToArray()).ToArray();
            var all = ways.Select(w => w.Sum()).ToArray();
            var nearest = ways.Select(w => w.Take(2).Sum()).ToArray();
            Assert.True(all.Min() * 10 >= all.Max() * 9, $"{id}, {lineup[..farms]}, till alla platserna: {string.Join(", ", all)}");
            Assert.True(nearest.Min() * 4 >= nearest.Max() * 3, $"{id}, {lineup[..farms]}, till de två närmaste: {string.Join(", ", nearest)}");
        }
    }

    [Theory, MemberData(nameof(Maps))]
    public void EverythingAFarmNeedsIsWithinReach(string id, int farms)
    {
        var s = Start(id);
        foreach (var (terrain, within, least) in new[]
        {
            (Terrain.Clearing, 25, 900), (Terrain.Forest, 20, 60), (Terrain.Stony, 25, 30), (Terrain.Water, 20, 45),
            (Terrain.Meadow, 25, 25), (Terrain.Road, 16, 20), (Terrain.ScrapHeap, 40, 8), (Terrain.PlumTree, 32, 4), (Terrain.RaspberryThicket, 40, 6),
        })
        for (int i = 0; i < farms; i++)
        {
            int have = Own(s, i, terrain, within);
            Assert.True(have >= least, $"{terrain}: gård {i} har {have} rutor inom {within}, det ska vara minst {least}");
        }

        // Hallon och plommon står vid gränsen, så att grannen också kan gå dit.
        foreach (var terrain in new[] { Terrain.RaspberryThicket, Terrain.PlumTree })
        foreach (var p in s.Map.AllTiles().Where(p => s.Map.TerrainAt(p) == terrain))
            Assert.True(ToBorder(s.Map, p) <= 20, $"{terrain} på {p} är {ToBorder(s.Map, p)} rutor från gränsen");
        Assert.Contains(s.Map.AllTiles(), p => s.Map.TerrainAt(p) == Terrain.RaspberryThicket && ToBorder(s.Map, p) <= 5);

        var paths = new Pathfinder(s.Map);
        for (int i = 1; i < farms; i++)
        foreach (var move in new[] { MoveClass.Foot, MoveClass.Vehicle })
            Assert.True(paths.FindPath(Home(s, 0).Entrance, Home(s, i).Entrance, move, new List<TilePoint>()), $"{move} kommer inte från gård 0 till {i}");
    }

    private static int ToBorder(GameMap map, TilePoint p) =>
        map.AllTiles().Where(q => map.OwnerAt(q) != map.OwnerAt(p)).Min(q => Distance(p, q));

    /// <summary>
    /// Två saker lurar både datorn och en ny spelare: en liten skogsplätt som skogshuggaren hugger slut på, och
    /// en vik som är en ruta bred, där en fiskebod stänger in sin egen dörr.
    /// </summary>
    [Theory, MemberData(nameof(Maps))]
    public void NoTinyGrovesAndNoNarrowInlets(string id, int farms)
    {
        var map = Start(id).Map;
        Assert.True(farms > 0);
        var seen = new HashSet<TilePoint>();
        foreach (var p in map.AllTiles().Where(p => map.TerrainAt(p) == Terrain.Forest))
        {
            if (!seen.Add(p)) continue;
            int size = 1;
            var queue = new Queue<TilePoint>(new[] { p });
            while (queue.TryDequeue(out var q))
                for (int k = 0; k < 9; k++)
                {
                    var n = new TilePoint(q.X - 1 + k % 3, q.Y - 1 + k / 3);
                    if (!map.Inside(n) || map.TerrainAt(n) != Terrain.Forest || !seen.Add(n)) continue;
                    queue.Enqueue(n);
                    size++;
                }
            Assert.True(size >= 12, $"Skogen vid {p} är bara {size} rutor");
        }

        bool Water(int x, int y) => map.Inside(new TilePoint(x, y)) && map.TerrainAt(new TilePoint(x, y)) == Terrain.Water;
        foreach (var p in map.AllTiles())
            if (map.TerrainAt(p) is not (Terrain.Water or Terrain.Road or Terrain.Bog))
                Assert.False((Water(p.X - 1, p.Y) && Water(p.X + 1, p.Y)) || (Water(p.X, p.Y - 1) && Water(p.X, p.Y + 1)), $"Trång vik vid {p}");
    }

    /// <summary>Bäcken går inte att korsa någon annanstans än på de tre ställena.</summary>
    [Fact]
    public void MyrbackenHasThreeCrossings()
    {
        var crossings = new[] { (Y0: 10, Y1: 17), (Y0: 32, Y1: 39), (Y0: 54, Y1: 61) };
        for (int open = -1; open < crossings.Length; open++)
        {
            var s = Start("myrbacken");
            for (int i = 0; i < crossings.Length; i++)
            {
                if (i == open) continue;
                for (int y = crossings[i].Y0; y <= crossings[i].Y1; y++)
                for (int x = 36; x < 60; x++)
                    s.Map.SetTerrain(new TilePoint(x, y), Terrain.Water);
            }
            foreach (var move in new[] { MoveClass.Foot, MoveClass.Vehicle })
                Assert.Equal(open >= 0, new Pathfinder(s.Map).FindPath(Home(s, 0).Entrance, Home(s, 1).Entrance, move, new List<TilePoint>()));
        }
    }

    /// <summary>
    /// Datorn mot datorn i 40 minuter: alla har mat på bordet, alla hus fick plats och ingen dörr är instängd. Med platserna på kartan
    /// likadant, för runt dem går det inte att bygga.
    /// </summary>
    [Theory, MemberData(nameof(Maps))]
    public void TheComputerBuildsAWorkingFarm(string id, int farms) => TheComputerBuilds(id, farms, PlaceRule.None);

    [Theory, MemberData(nameof(Hilly))]
    public void TheComputerBuildsAWorkingFarmAroundThePlaces(string id, int farms) => TheComputerBuilds(id, farms, PlaceRule.Places);

    private static void TheComputerBuilds(string id, int farms, PlaceRule places)
    {
        var s = Start(id, places: places);
        var none = Array.Empty<Command>();
        var eaten = new int[farms];
        for (int t = 0; t < 40 * 60 * GameState.TicksPerSecond; t++)
        {
            if (t == 30 * 60 * GameState.TicksPerSecond) for (int i = 0; i < farms; i++) eaten[i] = s.Players[i].Eaten.Sum();
            s.Tick(none);
        }

        var plan = s.Data.Computer!;
        var paths = new Pathfinder(s.Map);
        foreach (var player in s.Players)
        {
            string who = $"{id}, gård {player.Id}";
            var home = Home(s, player.Id);
            var mine = s.Buildings.Where(b => b.Owner == player.Id && !b.Def.IsWall).ToList();
            int people = s.People.Count(p => p.Owner == player.Id), meals = player.Eaten.Sum() - eaten[player.Id];
            Assert.True(meals >= people / 2, $"{who}: {meals} måltider de sista tio minuterna på {people} personer");
            Assert.True(people >= 25, $"{who}: bara {people} personer");
            foreach (var bread in new[] { "kafferepet", "bagarstugan", "fiskeboden", "lanthandeln", "lillstugan" })
                Assert.True(mine.Any(b => b.Def.Id == bread && b.Stage == BuildingStage.Done), $"{who} saknar {bread}");

            foreach (var step in plan.Steps.Take(s.Computer(player.Id)!.NextStep).Where(x => x.IsFor(player.Faction)).GroupBy(x => x.Building))
            {
                var def = s.Data.Buildings[step.Key];
                if (def.IsWall || !def.AllowedFor(player.Faction)) continue;
                Assert.True(mine.Count(b => b.Def == def) >= step.Count(), $"{who}: {def.Id} fick inte plats, {mine.Count(b => b.Def == def)} av {step.Count()}");
            }
            foreach (int building in plan.Steps.Select(x => x.Building).Distinct())
            {
                var def = s.Data.Buildings[building];
                if (def.IsWall || !def.AllowedFor(player.Faction) || def.MaxFor(player.Faction) > 0) continue;
                Assert.True(s.FindSpot(player.Id, def, home) is not null, $"{who}: ingen plats kvar för {def.Id}");
            }
            foreach (var b in mine)
                Assert.True(paths.FindPath(b.Entrance, home.Entrance, MoveClass.Foot, new List<TilePoint>()), $"{who}: dörren till {b.Def.Id} på {b.Origin} är instängd");
        }
    }
}
