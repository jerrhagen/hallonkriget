using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Map;

namespace Hallonkriget.Sim.Tests.Map;

/// <summary>
/// Kartans höjder: ett tal per hörn i rutnätet, uträknat ur beskrivningen i kartfilen. Höjden ändrar inte var
/// man går, men det som är för brant blir terrängen Cliff, och där går ingen.
/// </summary>
public class HeightTests
{
    private static MapDef Draw(string heights, string terrain = "", string size = "[40, 30]", string more = "") =>
        MapDef.Parse($$"""{ "id": "prov", "size": {{size}}, "starts": [] {{more}}, "terrain": [ {{terrain}} ], "heights": { {{heights}} } }""");

    private static GameMap MapOf(MapDef def)
    {
        var map = new GameMap(def.Width, def.Height);
        def.Apply(map);
        return map;
    }

    private static ulong HashOf(GameMap map)
    {
        var h = new Determinism.StateHasher();
        map.AddToHash(ref h);
        return h.Value;
    }

    [Fact]
    public void EveryCornerHasAHeightAndATileItsSlope()
    {
        var map = new GameMap(4, 3);
        Assert.Equal(0, map.HeightAt(4, 3));
        map.SetHeight(1, 1, 10);
        map.SetHeight(2, 1, 13);
        Assert.Equal(13, map.SlopeAt(new TilePoint(1, 0)));
        Assert.Equal(10, map.SlopeAt(new TilePoint(0, 0)));
        Assert.Equal(0, map.SlopeAt(new TilePoint(3, 2)));
        Assert.Equal(6, map.HeightOf(new TilePoint(1, 1)));
        map.SetHeight(0, 0, 999);
        Assert.Equal(GameMap.MaxHeight, map.HeightAt(0, 0));
    }

    [Fact]
    public void TheHashCoversTheHeights()
    {
        var a = new GameMap(8, 8);
        var b = new GameMap(8, 8);
        Assert.Equal(HashOf(a), HashOf(b));
        b.SetHeight(8, 8, 1);
        Assert.NotEqual(HashOf(a), HashOf(b));
    }

    [Fact]
    public void HeightDoesNotChangeWhereOneWalksOrHowFast()
    {
        var map = new GameMap(8, 8);
        int version = map.Version;
        for (int x = 0; x <= 8; x++) map.SetHeight(x, 4, 15);
        Assert.Equal(version, map.Version);
        Assert.True(map.IsWalkable(new TilePoint(3, 3), MoveClass.Foot));
        Assert.Equal(TerrainRules.StepCost(Terrain.Clearing, MoveClass.Foot), map.StepCost(new TilePoint(3, 3), MoveClass.Foot));
    }

    [Fact]
    public void AMapWithoutHeightsIsFlat()
    {
        var def = MapDef.Parse("""{ "id": "prov", "size": [20, 20], "starts": [] }""");
        Assert.Empty(def.Heights);
        var map = MapOf(def);
        Assert.All(map.AllTiles(), p => Assert.Equal(0, map.SlopeAt(p)));
    }

    [Fact]
    public void AHillRisesInTheMiddleAndAHollowSinks()
    {
        var map = MapOf(Draw("""
            "base": 20, "features": [ { "hill": [10, 15, 6, 6], "height": 30 }, { "hollow": [30, 15, 5, 5], "depth": 12 } ]
            """));
        Assert.InRange(map.HeightOf(new TilePoint(10, 15)), 47, 50);
        Assert.InRange(map.HeightOf(new TilePoint(30, 15)), 8, 10);
        Assert.Equal(20, map.HeightAt(20, 2));
        // Mjukt: toppen är flack, sidan lutar, och foten planar ut.
        Assert.True(map.SlopeAt(new TilePoint(10, 15)) < map.SlopeAt(new TilePoint(13, 15)));
        Assert.True(map.SlopeAt(new TilePoint(16, 15)) < map.SlopeAt(new TilePoint(13, 15)));
    }

    [Fact]
    public void TheSameFileGivesTheSameHeightsAndAnotherSeedOthers()
    {
        const string spec = """ "rolling": 10, "seed": {0}, "features": [ { "ridge": [[2, 4], [20, 12], [38, 6]], "width": 8, "height": 20 } ] """;
        var a = Draw(spec.Replace("{0}", "3"));
        Assert.Equal(a.Heights, Draw(spec.Replace("{0}", "3")).Heights);
        Assert.NotEqual(a.Heights, Draw(spec.Replace("{0}", "4")).Heights);
        Assert.Equal(41 * 31, a.Heights.Length);
        Assert.True(a.Heights.Max() - a.Heights.Min() > 15);
    }

    [Theory]
    [InlineData("mirror", 2)]
    [InlineData("mirror_both", 4)]
    public void WithSymmetryTheLandNearEveryFarmIsTheSame(string symmetry, int farms)
    {
        var def = MapDef.Parse($$"""
            { "id": "prov", "size": [64, 64], "symmetry": "{{symmetry}}", "starts": [[10, 10]], "territories": [[0, 0, 31, {{(farms == 4 ? 31 : 63)}}]],
              "heights": { "rolling": 12, "seed": 5, "features": [
                { "hill": [20, 8, 7, 5], "height": 24 },
                { "hill": [33, 32, 6, 6], "height": 30, "symmetry": "none" } ] } }
            """);
        Assert.Equal(farms, def.Starts.Length);
        var map = MapOf(def);
        int different = 0;
        for (int y = 0; y <= 64; y++)
        for (int x = 0; x <= 64; x++)
        {
            // Hörnet (x, y) speglas till (64 - x, y).
            bool near = Math.Max(Math.Abs(x - 11), Math.Abs(y - 11)) <= 14;
            if (map.HeightAt(x, y) != map.HeightAt(64 - x, y))
            {
                Assert.False(near, $"hörnet {x},{y} är {map.HeightAt(x, y)} men spegelbilden {map.HeightAt(64 - x, y)}");
                different++;
            }
            if (farms == 4 && near) Assert.Equal(map.HeightAt(x, y), map.HeightAt(x, 64 - y));
        }
        // Längre bort får halvorna skilja sig, så att kartan ser ut som ett landskap.
        Assert.True(different > 200, $"bara {different} hörn skiljer sig från sin spegelbild");
    }

    [Fact]
    public void KnollsAreScatteredHillsThatCanBeBuiltOn()
    {
        const string spec = """ "base": 20, "knolls": { "spacing": 10, "share": 70, "radius": [4, 6], "height": [10, 18], "seed": {0} } """;
        var def = Draw(spec.Replace("{0}", "3"), size: "[80, 60]");
        var map = MapOf(def);
        // Samma fil ger samma kullar, och ett annat frö andra.
        Assert.Equal(def.Heights, Draw(spec.Replace("{0}", "3"), size: "[80, 60]").Heights);
        Assert.NotEqual(def.Heights, Draw(spec.Replace("{0}", "4"), size: "[80, 60]").Heights);

        // Mellan kullarna ligger marken kvar, och ingen kulle är högre än den får vara.
        Assert.Equal(20, def.Heights.Min());
        Assert.InRange(def.Heights.Max(), 30, 38);
        Assert.InRange(map.AllTiles().Count(p => map.SlopeAt(p) == 0), map.TileCount / 4, map.TileCount * 3 / 4);

        // Flera kullar, var för sig: toppar som är högre än allt inom tre rutor.
        int tops = 0;
        for (int y = 3; y <= 57; y++)
        for (int x = 3; x <= 77; x++)
        {
            int here = map.HeightAt(x, y);
            if (here < 28) continue;
            bool top = true;
            for (int dy = -3; dy <= 3 && top; dy++)
            for (int dx = -3; dx <= 3 && top; dx++)
                top = map.HeightAt(x + dx, y + dy) < here || (dx, dy) == (0, 0) || (map.HeightAt(x + dx, y + dy) == here && (dy > 0 || (dy == 0 && dx > 0)));
            if (top) tops++;
        }
        Assert.InRange(tops, 8, 40);

        // Flacka nog att bygga på, men marken måste jämnas, och ingenting blir berg.
        Assert.All(map.AllTiles(), p => Assert.True(map.SlopeAt(p) <= TerrainRules.MaxBuildSlope, $"{p} lutar {map.SlopeAt(p)}"));
        Assert.Contains(map.AllTiles(), p => map.SlopeAt(p) > TerrainRules.EvenEnough);
        Assert.DoesNotContain(map.AllTiles(), p => map.TerrainAt(p) == Terrain.Cliff);
    }

    [Fact]
    public void KnollsStandTheSameAtEveryFarmAndFreelyFarAway()
    {
        var def = MapDef.Parse("""
            { "id": "prov", "size": [96, 64], "symmetry": "mirror", "starts": [[12, 30]], "territories": [[0, 0, 47, 63]],
              "heights": { "knolls": { "spacing": 9, "share": 80, "radius": [4, 6], "height": [10, 16] } } }
            """);
        int Height(int x, int y) => def.Heights[y * 97 + x];
        int different = 0, hilly = 0;
        for (int y = 0; y <= 64; y++)
        for (int x = 0; x <= 48; x++)
        {
            bool near = Math.Max(Math.Abs(x - 13), Math.Abs(y - 31)) <= 14;
            if (near) Assert.Equal(Height(x, y), Height(96 - x, y));
            else if (Height(x, y) != Height(96 - x, y)) different++;
            if (near && Height(x, y) > 30) hilly++;
        }
        Assert.True(different > 200, $"bara {different} hörn skiljer sig från sin spegelbild");
        // Gårdsplanen är plan, men det finns kullar inom räckhåll att bygga i.
        Assert.True(hilly > 20, $"bara {hilly} hörn nära stugan ligger på en kulle");
    }

    [Fact]
    public void BadKnollsAreRefused()
    {
        Assert.Throws<Data.GameDataException>(() => Draw(""" "knolls": { "spacing": 6, "radius": [4, 9] } """));
        Assert.Throws<Data.GameDataException>(() => Draw(""" "knolls": { "height": [10, 99] } """));
        Assert.Throws<Data.GameDataException>(() => Draw(""" "knolls": { "share": 0 } """));
    }

    /// <summary>
    /// En tjärn som bara finns hos den ena gården ligger i en sänka. Den andra gården får samma sänka i sin mark,
    /// så att ingen har en backe nära stugan som den andra slipper.
    /// </summary>
    [Fact]
    public void AHollowAroundAPondAtOneFarmIsSharedByTheOther()
    {
        var def = MapDef.Parse("""
            { "id": "prov", "size": [96, 64], "symmetry": "mirror", "starts": [[12, 30]], "territories": [[0, 0, 47, 63]],
              "terrain": [ { "terrain": "water", "ellipse": [24, 22, 3, 2], "symmetry": "none" } ],
              "heights": { "base": 30, "features": [ { "hill": [28, 22, 8, 8], "height": 24 } ] } }
            """);
        int Height(int x, int y) => def.Heights[y * 97 + x];
        // Utan tjärnen ligger där en kulle hos båda gårdarna. Tjärnen har dragit ner den västra.
        var plain = MapDef.Parse("""
            { "id": "prov", "size": [96, 64], "symmetry": "mirror", "starts": [[12, 30]], "territories": [[0, 0, 47, 63]],
              "heights": { "base": 30, "features": [ { "hill": [28, 22, 8, 8], "height": 24 } ] } }
            """);
        Assert.True(Height(28, 22) < plain.Heights[22 * 97 + 28]);
        for (int y = 19; y <= 43; y++)
        for (int x = 1; x <= 25; x++)
            // På ett steg när: strandkanten ligger alltid ett steg över vattnet, och den andra gården har ingen strand.
            Assert.True(Math.Abs(Height(x, y) - Height(96 - x, y)) <= 1, $"hörnet {x},{y} är {Height(x, y)}, men {Height(96 - x, y)} hos den andra gården");
    }

    /// <summary>
    /// Där gården byggs går varje glänta att jämna: en kulle som är för brant mjukas upp inom tjugo rutor från stugan,
    /// men är kvar som kulle. Längre bort får den vara så brant den är, och en speglad karta är fortfarande speglad.
    /// </summary>
    [Fact]
    public void WhereTheFarmIsBuiltNoGroundIsTooSteepToLevel()
    {
        const string hills = """ "features": [ { "hill": [22, 30, 4, 4], "height": 46 }, { "hill": [48, 14, 4, 4], "height": 46, "symmetry": "none" } ] """;
        var def = MapDef.Parse($$"""
            { "id": "prov", "size": [96, 64], "symmetry": "mirror", "starts": [[12, 30]], "territories": [[0, 0, 47, 63]],
              "terrain": [ { "terrain": "water", "ellipse": [14, 40, 2, 2] } ],
              "heights": { "base": 30, {{hills}} } }
            """);
        var map = MapOf(def);
        var near = map.AllTiles().Where(p => map.TerrainAt(p) == Terrain.Clearing && Math.Min(Far(p, 13, 31), Far(p, 82, 31)) <= 20 * 20).ToList();
        Assert.All(near, p => Assert.True(map.SlopeAt(p) <= TerrainRules.MaxBuildSlope, $"{p} lutar {map.SlopeAt(p)}"));
        // Kullen vid gården är kvar, och marken på den måste jämnas.
        Assert.True(map.HeightAt(22, 30) - map.HeightAt(30, 30) >= 24, $"kullen är bara {map.HeightAt(22, 30) - map.HeightAt(30, 30)} steg hög");
        Assert.Contains(near, p => map.SlopeAt(p) > TerrainRules.EvenEnough);
        // Samma kulle mitt på kartan, långt från båda gårdarna, är lika brant som den ritades.
        Assert.Contains(map.AllTiles(), p => Far(p, 48, 14) <= 25 && (map.SlopeAt(p) > TerrainRules.MaxBuildSlope || map.TerrainAt(p) == Terrain.Cliff));
        // Speglad som förut, och tjärnen ligger plant.
        for (int y = 0; y <= 64; y++)
        for (int x = 0; x <= 48; x++)
            if (Math.Max(Math.Abs(x - 13), Math.Abs(y - 31)) <= 14) Assert.Equal(def.Heights[y * 97 + x], def.Heights[y * 97 + 96 - x]);
        Assert.All(map.AllTiles().Where(p => map.TerrainAt(p) == Terrain.Water), p => Assert.Equal(0, map.SlopeAt(p)));

        static int Far(TilePoint p, int x, int y) => (p.X - x) * (p.X - x) + (p.Y - y) * (p.Y - y);
    }

    [Fact]
    public void TheYardAroundTheCottageIsFlat()
    {
        var def = MapDef.Parse("""
            { "id": "prov", "size": [48, 40], "starts": [[20, 18]],
              "heights": { "rolling": 14, "seed": 2, "features": [ { "slope": [10, 20, 40, 20], "height": 40 } ] } }
            """);
        var map = MapOf(def);
        for (int y = 16; y <= 22; y++)
        for (int x = 18; x <= 24; x++)
            Assert.True(map.SlopeAt(new TilePoint(x, y)) <= 1, $"rutan {x},{y} lutar {map.SlopeAt(new TilePoint(x, y))}");
        // Backen finns kvar längre bort.
        Assert.True(map.HeightOf(new TilePoint(42, 20)) - map.HeightOf(new TilePoint(6, 20)) > 25);
    }

    [Fact]
    public void WaterLiesFlatInAHollowWithGentleShores()
    {
        var map = MapOf(Draw("""
            "base": 30, "rolling": 10, "seed": 9, "features": [ { "slope": [0, 15, 39, 15], "height": 30 } ]
            """, """{ "terrain": "water", "ellipse": [20, 15, 5, 3] }, { "terrain": "bog", "rect": [4, 22, 9, 26] }"""));
        int? level = null;
        foreach (var p in map.AllTiles())
        {
            if (map.TerrainAt(p) is not (Terrain.Water or Terrain.Bog)) continue;
            Assert.Equal(0, map.SlopeAt(p));
            if (map.TerrainAt(p) != Terrain.Water) continue;
            level ??= map.HeightAt(p.X, p.Y);
            Assert.Equal(level, map.HeightAt(p.X, p.Y));
        }
        // Stranden: ingen ruta intill vattnet ligger under det eller mer än ett par steg över.
        foreach (var p in map.AllTiles())
        {
            if (map.TerrainAt(p) == Terrain.Water) continue;
            bool shore = false;
            for (int dy = -1; dy <= 1; dy++)
            for (int dx = -1; dx <= 1; dx++)
                shore |= map.Inside(new TilePoint(p.X + dx, p.Y + dy)) && map.TerrainAt(new TilePoint(p.X + dx, p.Y + dy)) == Terrain.Water;
            if (!shore) continue;
            Assert.InRange(map.HeightOf(p), level!.Value, level.Value + 3);
            Assert.True(map.SlopeAt(p) <= 5);
        }
        Assert.DoesNotContain(map.AllTiles(), p => map.TerrainAt(p) == Terrain.Cliff);
    }

    [Fact]
    public void WhatIsTooSteepBecomesACliffThatNobodyCrossesExceptThroughThePass()
    {
        // En smal, hög ås tvärs över kartan, med ett pass där en sänka sänker den.
        var def = Draw("""
            "base": 20, "features": [
              { "ridge": [[20, -4], [20, 34]], "width": 6, "height": 60 },
              { "hollow": [20, 15, 5, 3], "depth": 60 } ]
            """, """{ "terrain": "forest", "rect": [18, 0, 22, 8] }""");
        var map = MapOf(def);
        Assert.Contains(def.Areas, a => a.Terrain == Terrain.Cliff);
        var cliffs = map.AllTiles().Where(p => map.TerrainAt(p) == Terrain.Cliff).ToList();
        Assert.NotEmpty(cliffs);
        Assert.Contains(cliffs, p => map.SlopeAt(p) >= TerrainRules.CliffSlope);
        // Krönet är flackt, men dit kommer ingen: det är berg det också, så att ingen försöker bygga där.
        Assert.Equal(Terrain.Cliff, map.TerrainAt(new TilePoint(20, 2)));
        Assert.True(map.SlopeAt(new TilePoint(20, 2)) < TerrainRules.CliffSlope);
        Assert.All(map.AllTiles().Where(p => map.TerrainAt(p) != Terrain.Cliff), p => Assert.True(map.SlopeAt(p) < TerrainRules.CliffSlope));
        Assert.All(cliffs, p => Assert.False(map.IsWalkable(p, MoveClass.Foot)));
        Assert.All(cliffs, p => Assert.False(map.CanLayPath(p)));
        // Skogen på branten är borta: ingen kan hugga där.
        Assert.Equal(Terrain.Cliff, map.TerrainAt(cliffs.First(p => p.Y < 8)));

        var paths = new Pathfinder(map);
        var path = new List<TilePoint>();
        Assert.True(paths.FindPath(new TilePoint(5, 4), new TilePoint(35, 4), MoveClass.Foot, path));
        // Vägen går ner till passet mitt på kartan och upp igen.
        Assert.Contains(path, p => p.X == 20 && p.Y is >= 12 and <= 18);
        Assert.DoesNotContain(path, p => map.TerrainAt(p) == Terrain.Cliff);
        // Utan passet är åsen stängd.
        var closed = MapOf(Draw(""" "base": 20, "features": [ { "ridge": [[20, -4], [20, 34]], "width": 6, "height": 60 } ] """));
        Assert.False(new Pathfinder(closed).CanReach(new TilePoint(5, 4), new TilePoint(35, 4), MoveClass.Foot));
    }

    [Fact]
    public void TheRoadIsNeverACliff()
    {
        var map = MapOf(Draw(""" "features": [ { "ridge": [[20, -4], [20, 34]], "width": 6, "height": 60 } ] """,
            """{ "terrain": "road", "rect": [0, 10, 39, 10] }"""));
        for (int x = 0; x < 40; x++) Assert.Equal(Terrain.Road, map.TerrainAt(new TilePoint(x, 10)));
    }

    [Fact]
    public void BadDescriptionsAreRefused()
    {
        Assert.Throws<Data.GameDataException>(() => Draw(""" "features": [ { "hill": [5, 5, 0, 3], "height": 10 } ] """));
        Assert.Throws<Data.GameDataException>(() => Draw(""" "features": [ { "hill": [5, 5, 3, 3], "height": 900 } ] """));
        Assert.Throws<Data.GameDataException>(() => Draw(""" "features": [ { "berg": [5, 5, 3, 3] } ] """));
        Assert.Throws<Data.GameDataException>(() => Draw(""" "rolling": 500 """));
    }

    [Fact]
    public void TheHeightsFollowTheMatchIntoTheReplayFile()
    {
        var def = MapDef.Parse("""
            { "id": "prov", "size": [40, 30], "starts": [[28, 14]],
              "heights": { "rolling": 9, "seed": 4, "features": [ { "hill": [12, 12, 6, 6], "height": 25 } ] } }
            """);
        var setup = MatchSetup.OnMap(3, def, TestData.Game, (Faction.Torpet, false));
        var replay = Sim.Replay.Replay.For(setup);
        var state = GameState.NewMatch(setup);
        for (int i = 0; i < 200; i++)
        {
            replay.Record(state.TickCount, Array.Empty<Command>());
            state.Tick(Array.Empty<Command>());
            replay.AfterTick(state);
        }
        var read = Sim.Replay.Replay.FromBytes(replay.ToBytes());
        Assert.Equal(def.Heights, read.Map.Heights);
        var again = read.Play(TestData.Game);
        Assert.Equal(state.Hash(), again.Hash());
        Assert.Equal(state.Map.HeightAt(12, 12), again.Map.HeightAt(12, 12));
        Assert.True(again.Map.HeightAt(12, 12) > again.Map.HeightAt(36, 2));
    }

    /// <summary>
    /// Berg i dagen är en terräng bland de andra i filen. En sparad match är en repris, så en karta med branter måste
    /// gå att läsa tillbaka: annars går ingen match på Myrbäcken att ladda.
    /// </summary>
    [Fact]
    public void AMapWithCliffsGoesThroughTheReplayFile()
    {
        var def = MapDef.Parse("""
            { "id": "prov", "size": [48, 30], "starts": [[4, 14]],
              "heights": { "features": [ { "ridge": [[38, 4], [38, 26]], "width": 4, "height": 70 } ] } }
            """);
        Assert.Contains(def.Areas, a => a.Terrain == Terrain.Cliff);
        var setup = MatchSetup.OnMap(3, def, TestData.Game, (Faction.Torpet, false));
        var read = Sim.Replay.Replay.FromBytes(Sim.Replay.Replay.For(setup).ToBytes());
        Assert.Equal(def.Areas, read.Map.Areas);
        var state = GameState.NewMatch(read.Setup(TestData.Game));
        Assert.Contains(state.Map.AllTiles(), p => state.Map.TerrainAt(p) == Terrain.Cliff);
        Assert.Equal(GameState.NewMatch(setup).Hash(), state.Hash());
    }
}
