using Hallonkriget.Sim.Map;

namespace Hallonkriget.Sim.Tests.Places;

/// <summary>
/// Platserna i kartornas filer går att använda: slaget finns, marken är fri och varje gård kommer dit. De ligger också där de
/// ska: en i varje fjärdedel av kartan, bort från gränsen och snåret, och där det ser naturligt ut (docs/beslut.md, F53 och F54).
/// Att vägen dit är lika lång för alla står i SkirmishMapTests.
/// </summary>
public class PlaceMapTests
{
    private static IEnumerable<string> AllMaps() => Directory.GetFiles(Path.Combine(ArchitectureTests.RepoRoot(), "data", "maps"), "*.json")
        .Select(f => Path.GetFileNameWithoutExtension(f)!).Order(StringComparer.Ordinal);

    public static IEnumerable<object[]> WithPlaces() => AllMaps().Where(id => TestData.Map(id).Places.Length > 0).Select(id => new object[] { id });

    private static GameState Start(string id)
    {
        var def = TestData.Map(id);
        var players = def.Starts.Select((_, i) => new PlayerSetup((Faction)(i % 2), true)).ToArray();
        return GameState.NewMatch(MatchSetup.OnMap(1, def, TestData.Game, players) with { Places = PlaceRule.Places });
    }

    private static int Distance(TilePoint a, TilePoint b) => Math.Max(Math.Abs(a.X - b.X), Math.Abs(a.Y - b.Y));

    /// <summary>Rutorna så här nära, på kartan.</summary>
    private static IEnumerable<TilePoint> Around(GameMap map, TilePoint at, int within) => map.AllTiles().Where(t => Distance(t, at) <= within);

    /// <summary>Alla kartor där man spelar mot någon har platser, och kampanjens har inga.</summary>
    [Fact]
    public void EveryMapForAMatchHasPlaces()
    {
        Assert.Equal(new[] { "grannarna", "hallonbacken", "myrbacken", "skogstjarnen", "slatten" }, AllMaps().Where(id => TestData.Map(id).Places.Length > 0));
        Assert.All(AllMaps().Select(TestData.Map), def => Assert.Equal(def.Starts.Length >= 2 && def.Thicket is not null, def.Places.Length > 0));
    }

    /// <summary>
    /// Två gårdar: en plats i varje fjärdedel, de två som betalar snett emot varandra och tornen i de andra två. Fyra gårdar: en som
    /// betalar och ett torn i var gårds fjärdedel. Så har alla en av varje nära sig och minst en av varje på grannens sida.
    /// </summary>
    [Theory, MemberData(nameof(WithPlaces))]
    public void ThereIsAPlaceInEveryQuarterOfTheMap(string id)
    {
        var s = Start(id);
        string Quarter(TilePoint t) => (2 * t.Y < s.Map.Height ? "norr" : "söder") + (2 * t.X < s.Map.Width ? "väster" : "öster");
        string[] Of(bool tower) => s.Places.Where(p => p.Def.IsTower == tower).Select(p => Quarter(p.Tile)).Order(StringComparer.Ordinal).ToArray();
        string[] pays = Of(false), towers = Of(true);
        if (s.Players.Count == 2)
        {
            Assert.Equal((2, 2), (pays.Length, towers.Length));
            Assert.Equal(4, pays.Concat(towers).Distinct().Count());
            Assert.True(pays.SequenceEqual(new[] { "norrväster", "söderöster" }) || pays.SequenceEqual(new[] { "norröster", "söderväster" }), $"{id}: de som betalar ligger inte snett emot varandra: {string.Join(", ", pays)}");
            // På en karta för två är två platser av samma slag inte två att välja mellan.
            Assert.Equal(2, s.Places.Where(p => !p.Def.IsTower).Select(p => p.Def.Id).Distinct().Count());
            return;
        }
        Assert.Equal((4, 4), (pays.Length, towers.Length));
        Assert.Equal(4, pays.Distinct().Count());
        Assert.Equal(4, towers.Distinct().Count());
    }

    /// <summary>
    /// Aldrig på gränsen, inte på någons gårdsplan, inte så nära en annan plats att en gubbe håller båda, och inte så nära hallonsnåret
    /// att den som står i jakttornet når in i det.
    /// </summary>
    [Theory, MemberData(nameof(WithPlaces))]
    public void NoPlaceIsOnTheBorderInAYardOrByTheThicket(string id)
    {
        var s = Start(id);
        var thicket = s.Thicket!.Value;
        foreach (var place in s.Places)
        {
            string name = $"{id}: {place.Def.Id} {place.Tile}";
            Assert.True(Around(s.Map, place.Tile, 4).Select(t => s.Map.OwnerAt(t)).Distinct().Count() == 1, $"{name} ligger på gränsen");
            foreach (var home in s.Buildings.Where(b => b.Def.IsStorage)) Assert.True(Distance(place.Tile, home.Entrance) >= 12, $"{name} ligger på gårdsplanen hos {home.Owner}");
            foreach (var other in s.Places.Where(o => o.Id != place.Id)) Assert.True(Distance(place.Tile, other.Tile) >= 14, $"{name} ligger intill {other.Def.Id} {other.Tile}");
            int away = Math.Max(Math.Max(thicket.X0 - place.Tile.X, place.Tile.X - thicket.X1), Math.Max(thicket.Y0 - place.Tile.Y, place.Tile.Y - thicket.Y1));
            Assert.True(away >= 8 && (!place.Def.IsTower || away > place.Def.TowerRange), $"{name} ligger {away} rutor från hallonsnåret");
        }
    }

    /// <summary>
    /// Kvarndammen ligger vid vatten, hållplatsen vid landsvägen och dansbanan på jämn mark. Jakttornet står vid ett skogsbryn eller ett
    /// vatten, dit djuren kommer, eller på en höjd. Ingen ligger i en brant.
    /// </summary>
    [Theory, MemberData(nameof(WithPlaces))]
    public void EveryPlaceLiesWhereItWouldInALandscape(string id)
    {
        var s = Start(id);
        var map = s.Map;
        foreach (var place in s.Places)
        {
            string name = $"{id}: {place.Def.Id} {place.Tile}";
            bool Near(Terrain terrain, int within) => Around(map, place.Tile, within).Any(t => map.TerrainAt(t) == terrain);
            var corners = Around(map, place.Tile, 1).Select(t => map.HeightAt(t.X, t.Y)).Concat(Around(map, place.Tile, 1).Select(t => map.HeightAt(t.X + 1, t.Y + 1))).ToArray();
            int tilt = corners.Max() - corners.Min();
            Assert.True(tilt <= 10, $"{name} ligger i en brant: {tilt} steg från hörn till hörn");
            switch (place.Def.Id)
            {
                case "kvarndammen": Assert.True(Near(Terrain.Water, 2), $"{name} har inget vatten intill"); break;
                case "hallplatsen": Assert.True(Near(Terrain.Road, 2), $"{name} har ingen väg intill"); break;
                case "dansbanan": Assert.True(tilt <= 5, $"{name} lutar {tilt} steg"); break;
                case "jakttornet":
                    bool high = map.HeightAt(place.Tile.X, place.Tile.Y) >= Around(map, place.Tile, 7).Average(t => map.HeightAt(t.X, t.Y)) + 5;
                    Assert.True(high || Near(Terrain.Forest, 3) || Near(Terrain.Water, 3), $"{name} står mitt på öppna fältet");
                    break;
                default: Assert.Fail($"{name}: säg här var den ska ligga"); break;
            }
        }
    }

    /// <summary>
    /// Träd och hallonsnår växer inte framför platsen, och inte där vimpeln är. En plats är ritad på tre gånger tre rutor, och ett träd når två
    /// rutor upp över sin egen. Stången står i platsens högra kant och duken går en ruta till åt höger. På jakttornet sitter den uppe på taket,
    /// så där räknas bara det som skymmer foten.
    /// </summary>
    [Theory, MemberData(nameof(WithPlaces))]
    public void NothingGrowsInFrontOfThePlaceOrItsPennant(string id)
    {
        var s = Start(id);
        foreach (var place in s.Places)
        {
            var (x0, x1, y0) = place.Def.IsTower ? (0, 1, 1) : (-1, 2, -1);
            for (int y = y0; y <= 2; y++)
            for (int x = x0; x <= x1; x++)
            {
                var t = new TilePoint(place.Tile.X + x, place.Tile.Y + y);
                Assert.False(s.Map.TerrainAt(t) is Terrain.Forest or Terrain.PlumTree or Terrain.RaspberryThicket, $"{id}: {s.Map.TerrainAt(t)} på {t} skymmer {place.Def.Id} {place.Tile}");
            }
        }
    }

    [Theory, MemberData(nameof(WithPlaces))]
    public void EveryPlaceIsOnOpenGroundThatEveryoneCanReach(string id)
    {
        var def = TestData.Map(id);
        var s = Start(id);
        Assert.Equal(def.Places.Length, s.Places.Count);
        int room = TestData.Game.Places!.Room;
        foreach (var place in s.Places)
            for (int y = -room; y <= room; y++)
            for (int x = -room; x <= room; x++)
            {
                var t = new TilePoint(place.Tile.X + x, place.Tile.Y + y);
                Assert.True(s.Map.Inside(t) && s.Map.TerrainAt(t) == Terrain.Clearing && s.Map.IsWalkable(t, MoveClass.Foot), $"{place.Def.Id} {place.Tile}: {t} är inte fri glänta");
            }
        foreach (var home in s.Buildings.Where(b => b.Def.IsStorage).GroupBy(b => b.Owner).Select(g => g.First()))
        {
            var reached = Reach(s.Map, home.Entrance);
            Assert.All(s.Places, p => Assert.True(reached.Contains(p.Tile), $"Gård {home.Owner} kommer inte till {p.Def.Id} {p.Tile}"));
        }
    }

    private static HashSet<TilePoint> Reach(GameMap map, TilePoint from)
    {
        var seen = new HashSet<TilePoint> { from };
        var next = new Queue<TilePoint>(seen);
        while (next.TryDequeue(out var t))
            foreach (var (x, y) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
            {
                var n = new TilePoint(t.X + x, t.Y + y);
                if (map.Inside(n) && map.IsWalkable(n, MoveClass.Foot) && seen.Add(n)) next.Enqueue(n);
            }
        return seen;
    }
}
