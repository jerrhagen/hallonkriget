using System.Text.Json;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Determinism;
using Hallonkriget.Sim.Map;

namespace Hallonkriget.Sim.Tests.Map;

/// <summary>De mjuka formerna i kartfilerna: ellips, band, ojämn kant och symmetri.</summary>
public class MapShapeTests
{
    private static MapDef Draw(string terrain, string size = "[40, 30]", string more = "") =>
        MapDef.Parse($$"""{ "id": "prov", "size": {{size}}, "starts": [] {{more}}, "terrain": [ {{terrain}} ] }""");

    /// <summary>Terrängen som en rad tecken per kartrad: # för den terräng det gäller, . för allt annat.</summary>
    private static string[] Rows(MapDef def, Terrain terrain)
    {
        var map = MapOf(def);
        return Enumerable.Range(0, def.Height)
            .Select(y => string.Concat(Enumerable.Range(0, def.Width).Select(x => map.TerrainAt(new TilePoint(x, y)) == terrain ? '#' : '.'))).ToArray();
    }

    private static GameMap MapOf(MapDef def)
    {
        var map = new GameMap(def.Width, def.Height);
        def.Apply(map);
        return map;
    }

    [Fact]
    public void AnEllipseReachesItsRadii()
    {
        var rows = Rows(Draw("""{ "terrain": "water", "ellipse": [5, 4, 4, 2] }""", "[12, 9]"), Terrain.Water);
        Assert.Equal(new[]
        {
            "............",
            "............",
            ".....#......",
            "..#######...",
            ".#########..",
            "..#######...",
            ".....#......",
            "............",
            "............",
        }, rows);
    }

    [Fact]
    public void AThinBandIsOneUnbrokenRow()
    {
        var def = Draw("""{ "terrain": "road", "band": [[-3, 5], [10, 8], [18, 22], [30, 12], [43, 14]] }""");
        var map = MapOf(def);
        var road = map.AllTiles().Where(p => map.TerrainAt(p) == Terrain.Road).ToHashSet();
        Assert.Contains(road, p => p.X == 0);
        Assert.Contains(road, p => p.X == 39);
        // Den går att följa från kant till kant utan att kliva på snedden, och är inte bred någonstans.
        var seen = new HashSet<TilePoint> { road.First(p => p.X == 0) };
        var queue = new Queue<TilePoint>(seen);
        while (queue.TryDequeue(out var p))
            foreach (var q in new[] { new TilePoint(p.X + 1, p.Y), new TilePoint(p.X - 1, p.Y), new TilePoint(p.X, p.Y + 1), new TilePoint(p.X, p.Y - 1) })
                if (road.Contains(q) && seen.Add(q)) queue.Enqueue(q);
        Assert.Equal(road.Count, seen.Count);
        Assert.DoesNotContain(road, p => Enumerable.Range(0, 9).All(i => road.Contains(new TilePoint(p.X + i % 3, p.Y + i / 3))));
    }

    [Fact]
    public void AWideBandIsAsWideAsItSays()
    {
        var rows = Rows(Draw("""{ "terrain": "water", "band": [[-2, 10], [20, 10], [42, 10]], "width": 5 }"""), Terrain.Water);
        Assert.Equal(5, rows.Count(r => r[20] == '#'));
        Assert.All(rows.Skip(8).Take(5), r => Assert.DoesNotContain('.', r));
    }

    [Fact]
    public void ARoughEdgeStaysWithinItsReachAndChangesWithTheSeed()
    {
        string Shape(int seed) => $$"""{ "terrain": "forest", "ellipse": [20, 15, 10, 9], "rough": 4, "seed": {{seed}} }""";
        var a = Rows(Draw(Shape(1)), Terrain.Forest);
        Assert.Equal(a, Rows(Draw(Shape(1)), Terrain.Forest));
        Assert.NotEqual(a, Rows(Draw(Shape(2)), Terrain.Forest));
        for (int y = 0; y < 30; y++)
        for (int x = 0; x < 40; x++)
        {
            int d = (x - 20) * (x - 20) + (y - 15) * (y - 15);
            if (d < 4 * 4) Assert.Equal('#', a[y][x]);
            if (d > 15 * 15) Assert.Equal('.', a[y][x]);
        }
        // Kanten är ojämn på riktigt: den liknar inte den släta ellipsen.
        var smooth = Rows(Draw("""{ "terrain": "forest", "ellipse": [20, 15, 10, 9] }"""), Terrain.Forest);
        Assert.True(a.Zip(smooth, (r, s) => r.Zip(s).Count(c => c.First != c.Second)).Sum() > 20);
    }

    [Fact]
    public void LaterShapesCoverEarlierOnes()
    {
        var map = MapOf(Draw("""{ "terrain": "water", "ellipse": [20, 15, 9, 9] }, { "terrain": "clearing", "ellipse": [20, 15, 3, 3] }, { "terrain": "road", "rect": [20, 0, 20, 29] }"""));
        Assert.Equal(Terrain.Water, map.TerrainAt(new TilePoint(13, 15)));
        Assert.Equal(Terrain.Clearing, map.TerrainAt(new TilePoint(18, 15)));
        Assert.Equal(Terrain.Road, map.TerrainAt(new TilePoint(20, 8)));
    }

    [Theory]
    [InlineData("half_turn", "[40, 30]", 2)]
    [InlineData("quarter_turn", "[40, 40]", 4)]
    public void SymmetryTurnsEverythingAroundTheMiddle(string symmetry, string size, int farms)
    {
        var def = MapDef.Parse($$"""
            { "id": "prov", "size": {{size}}, "symmetry": "{{symmetry}}", "starts": [[4, 6]], "territories": [[0, 0, 19, 14]],
              "terrain": [ { "terrain": "forest", "ellipse": [8, 14, 6, 4], "rough": 3 },
                           { "terrain": "water", "band": [[-2, 3], [12, 5], [22, 20]], "width": 3, "rough": 1 },
                           { "terrain": "stony", "rect": [2, 2, 3, 5] } ] }
            """);
        Assert.Equal(farms, def.Starts.Length);
        Assert.Equal(farms, def.Territories.Length);
        var map = MapOf(def);
        TilePoint Turn(TilePoint p) => farms == 2 ? new TilePoint(def.Width - 1 - p.X, def.Height - 1 - p.Y) : new TilePoint(def.Width - 1 - p.Y, p.X);
        foreach (var p in map.AllTiles()) Assert.Equal(map.TerrainAt(p), map.TerrainAt(Turn(p)));
        for (int i = 0; i < farms; i++)
        {
            // Startplatsen är husets övre vänstra ruta. Det är husets mitt som vrids.
            var middle = new TilePoint(def.Starts[i].X + 1, def.Starts[i].Y + 1);
            var next = def.Starts[(i + 1) % farms];
            Assert.Equal(new TilePoint(next.X + 1, next.Y + 1), Turn(middle));
            var t = def.Territories[i];
            Assert.InRange(middle.X, t.X0, t.X1);
            Assert.InRange(middle.Y, t.Y0, t.Y1);
        }
    }

    /// <summary>
    /// Speglad i sidled: gårdarna har samma sak åt norr och söder, och husens dörrar, som alltid är åt söder,
    /// vetter lika mycket mot grannen för båda.
    /// </summary>
    [Fact]
    public void AMirroredMapIsTheSameFromBothSides()
    {
        var def = MapDef.Parse("""
            { "id": "prov", "size": [40, 30], "symmetry": "mirror", "starts": [[4, 6]], "territories": [[0, 0, 19, 29]],
              "terrain": [ { "terrain": "forest", "ellipse": [8, 14, 6, 4], "rough": 3 },
                           { "terrain": "water", "band": [[22, -2], [17, 9], [21, 20], [18, 33]], "width": 3, "rough": 1 },
                           { "terrain": "stony", "rect": [2, 2, 3, 5] } ] }
            """);
        var map = MapOf(def);
        foreach (var p in map.AllTiles()) Assert.Equal(map.TerrainAt(p), map.TerrainAt(new TilePoint(39 - p.X, p.Y)));
        Assert.Equal(Terrain.Stony, map.TerrainAt(new TilePoint(37, 5)));
        // Huset är tre rutor brett: står det ena på 4 till 6 står det andra på 33 till 35.
        Assert.Equal(new[] { new TilePoint(4, 6), new TilePoint(33, 6) }, def.Starts);
        Assert.Equal(new[] { new TerrainArea(Terrain.Clearing, 0, 0, 19, 29), new TerrainArea(Terrain.Clearing, 20, 0, 39, 29) }, def.Territories);
    }

    [Fact]
    public void AMapMirroredBothWaysHasFourEqualCorners()
    {
        var def = MapDef.Parse("""
            { "id": "prov", "size": [40, 30], "symmetry": "mirror_both", "starts": [[4, 6]], "territories": [[0, 0, 19, 14]],
              "terrain": [ { "terrain": "forest", "ellipse": [8, 11, 6, 5], "rough": 3 },
                           { "terrain": "road", "band": [[-2, 3], [12, 5], [22, 16]] } ] }
            """);
        var map = MapOf(def);
        foreach (var p in map.AllTiles())
        {
            Assert.Equal(map.TerrainAt(p), map.TerrainAt(new TilePoint(39 - p.X, p.Y)));
            Assert.Equal(map.TerrainAt(p), map.TerrainAt(new TilePoint(p.X, 29 - p.Y)));
        }
        // Medurs från nordväst, som gårdarna på en vriden karta.
        Assert.Equal(new[] { new TilePoint(4, 6), new TilePoint(33, 6), new TilePoint(33, 21), new TilePoint(4, 21) }, def.Starts);
        Assert.Equal(new[] { (0, 0), (20, 0), (20, 15), (0, 15) }, def.Territories.Select(t => (t.X0, t.Y0)));
    }

    /// <summary>En form med egen symmetri: "none" ritas en gång där den står, också i den andra halvan, och läggs i samma ordning som de andra.</summary>
    [Fact]
    public void AShapeMayHaveItsOwnSymmetry()
    {
        var map = MapOf(MapDef.Parse("""
            { "id": "prov", "size": [40, 30], "symmetry": "mirror_both", "starts": [[4, 6]], "territories": [[0, 0, 19, 14]],
              "terrain": [ { "terrain": "forest", "rect": [2, 2, 3, 3] },
                           { "terrain": "water", "rect": [30, 10, 32, 12], "symmetry": "none" },
                           { "terrain": "bog", "rect": [10, 5, 11, 6], "symmetry": "mirror" },
                           { "terrain": "stony", "rect": [3, 3, 3, 3] } ] }
            """));
        TilePoint[] All(Terrain t) => map.AllTiles().Where(p => map.TerrainAt(p) == t).ToArray();
        Assert.Equal(9, All(Terrain.Water).Length);
        Assert.All(All(Terrain.Water), p => Assert.True(p.X is >= 30 and <= 32 && p.Y is >= 10 and <= 12));
        Assert.Equal(new[] { (10, 5), (11, 5), (28, 5), (29, 5), (10, 6), (11, 6), (28, 6), (29, 6) }, All(Terrain.Bog).Select(p => (p.X, p.Y)));
        Assert.Equal(12, All(Terrain.Forest).Length);
        Assert.Equal(4, All(Terrain.Stony).Length);
    }

    [Theory]
    [InlineData("""{ "terrain": "forest" }""")]
    [InlineData("""{ "terrain": "forest", "ellipse": [5, 5, 0, 3] }""")]
    [InlineData("""{ "terrain": "forest", "ellipse": [500, 5, 3, 3] }""")]
    [InlineData("""{ "terrain": "forest", "band": [[5, 5]] }""")]
    [InlineData("""{ "terrain": "forest", "band": [[5, 5], [9, 9]], "width": 0 }""")]
    [InlineData("""{ "terrain": "forest", "ellipse": [5, 5, 3, 3], "rough": -1 }""")]
    public void AShapeThatCannotBeDrawnIsAnError(string shape) => Assert.Throws<GameDataException>(() => Draw(shape));

    [Fact]
    public void ASymmetryThatDoesNotFitIsAnError()
    {
        Assert.Throws<GameDataException>(() => Draw("", "[40, 30]", ", \"symmetry\": \"quarter_turn\""));
        Assert.Throws<GameDataException>(() => Draw("", "[40, 30]", ", \"symmetry\": \"spegel\""));
    }

    [Fact]
    public void NameAndDescriptionAreRead()
    {
        var def = Draw("", more: ", \"name\": \"Tjärnen\", \"about\": \"Å, ä och ö.\"");
        Assert.Equal(("Tjärnen", "Å, ä och ö."), (def.Name, def.About));
        Assert.Equal("", Draw("").Name);
    }

    /// <summary>
    /// Kartorna som bara har rektanglar ska vara exakt som förut: samma rektanglar i samma ordning som i filen.
    /// Reprisfilerna skriver ut dem.
    /// </summary>
    [Theory]
    [InlineData("brodgarden")]
    [InlineData("hemmanet")]
    [InlineData("grannarna")]
    public void AMapOfRectanglesIsUntouched(string id)
    {
        using var doc = JsonDocument.Parse(TestData.Read(Path.Combine("maps", id + ".json")));
        var expected = doc.RootElement.GetProperty("terrain").EnumerateArray().Select(t =>
        {
            var r = t.GetProperty("rect");
            return new TerrainArea(GameData.ParseTerrain(t.GetProperty("terrain").GetString()!, id), r[0].GetInt32(), r[1].GetInt32(), r[2].GetInt32(), r[3].GetInt32());
        });
        Assert.Equal(expected, TestData.Map(id).Areas);
    }

    /// <summary>
    /// Formerna räknas i heltal och ska ge samma rutor på alla datorer. Ändras den här summan blir kartorna
    /// i data/maps annorlunda. Det påverkar inte gamla repriser, som har kartan med sig.
    /// </summary>
    [Fact]
    public void TheShapesGiveTheSameTilesOnEveryPlatform()
    {
        var def = Draw("""
            { "terrain": "forest", "ellipse": [9, 9, 8, 6], "rough": 5, "seed": 3 },
            { "terrain": "bog", "band": [[30, -2], [24, 9], [31, 18], [28, 33]], "width": 9, "rough": 4 },
            { "terrain": "water", "band": [[30, -2], [24, 9], [31, 18], [28, 33]], "width": 3, "rough": 1 },
            { "terrain": "road", "band": [[-2, 24], [14, 20], [42, 23]] }
            """);
        var h = new StateHasher();
        foreach (var a in def.Areas)
        {
            h.Add((int)a.Terrain);
            h.Add(a.X0);
            h.Add(a.Y0);
            h.Add(a.X1);
            h.Add(a.Y1);
        }
        Assert.Equal(GoldenHash, h.Value);
    }

    private const ulong GoldenHash = 5375991402889050759UL;
}
