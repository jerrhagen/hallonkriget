using System.Collections.Generic;
using System.Text.Json;
using Hallonkriget.Sim.Battlefield;
using Hallonkriget.Sim.Data;

namespace Hallonkriget.Sim.Map;

/// <summary>Ett rektangulärt område med en terräng, från och med (X0, Y0) till och med (X1, Y1).</summary>
public readonly record struct TerrainArea(Terrain Terrain, int X0, int Y0, int X1, int Y1);

/// <summary>En plats på kartan som gårdarna slåss om. Kind är slaget i data/platser.json, till exempel jakttornet.</summary>
public readonly record struct MapPlace(string Kind, TilePoint At);

/// <summary>
/// En karta från data/maps: storlek, startplatser och terräng som rektanglar ovanpå glänta.
/// Rektanglarna läggs i ordning, så en senare skriver över en tidigare.
///
/// I filen får terrängen också beskrivas med mjuka former (ellips och band, se README.md) och upprepas runt
/// mitten ("symmetry"). När filen läses räknas det om till rektanglar.
/// </summary>
public sealed record MapDef(string Id, int Width, int Height, TilePoint[] Starts, TerrainArea[] Areas)
{
    public const int MaxSize = 128;

    /// <summary>Spelarnas tomter, en rektangel per startplats och i samma ordning. Tomt för kartor utan tomter.</summary>
    public TerrainArea[] Territories { get; init; } = System.Array.Empty<TerrainArea>();

    /// <summary>
    /// Höjden i varje hörn i rutnätet, rad för rad: (Width + 1) × (Height + 1) tal. Tomt för en platt karta.
    /// Räknas ut av MapHeights när filen läses och följer med i reprisfilerna som den är.
    /// </summary>
    public byte[] Heights { get; init; } = System.Array.Empty<byte>();

    /// <summary>
    /// Platsen runt hallonsnåret som gårdarna slåss om, lika långt från alla. Den som håller den vinner (GameState.Thicket.cs).
    /// Null på kartor utan ett sådant snår.
    /// </summary>
    public TerrainArea? Thicket { get; init; }

    /// <summary>Platserna som Algot och Holger slåss om, i en match där valet Platser är på (sim/Places). Tomt på en karta utan platser.</summary>
    public MapPlace[] Places { get; init; } = System.Array.Empty<MapPlace>();

    /// <summary>Arméerna som står uppställda från början. Med dem är kartan ett slagfält (sim/Battlefield). Tomt på en karta med gårdar.</summary>
    public Troop[] Troops { get; init; } = System.Array.Empty<Troop>();

    /// <summary>En karta utan gårdar, där arméerna slåss till sista man.</summary>
    public bool IsBattlefield => Troops.Length > 0;

    /// <summary>Namnet som visas, med å, ä och ö. Tomt om filen inte har något. Följer inte med i reprisfilerna.</summary>
    public string Name { get; init; } = "";

    /// <summary>En eller två meningar om kartan, för menyn.</summary>
    public string About { get; init; } = "";

    public static MapDef Parse(string json)
    {
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        string id = root.GetProperty("id").GetString() ?? "";
        int w = root.GetProperty("size")[0].GetInt32(), h = root.GetProperty("size")[1].GetInt32();
        if (w is < 8 or > MaxSize || h is < 8 or > MaxSize) throw new GameDataException($"{id}: kartan ska vara 8–{MaxSize} rutor");
        var symmetry = ParseSymmetry(root, id, w, h) ?? MapSymmetry.None;
        int copies = MapPainter.Copies(symmetry);

        // Med symmetri står bara den första gårdens startplats och tomt i filen. På ett slagfält är startplatsen en ruta och inte ett hus.
        bool field = root.TryGetProperty("armies", out _);
        var starts = new List<TilePoint>();
        foreach (var s in root.GetProperty("starts").EnumerateArray())
        for (int copy = 0; copy < copies; copy++)
            starts.Add(new TilePoint(s[0].GetInt32(), s[1].GetInt32()) is var at && field ? MapPainter.Turn(at, copy, symmetry, w, h) : MapPainter.TurnStart(at, copy, symmetry, w, h));

        var areas = new List<TerrainArea>();
        var shapes = new List<MapShape>();
        bool soft = symmetry != MapSymmetry.None;
        if (root.TryGetProperty("terrain", out var ts))
        {
            foreach (var t in ts.EnumerateArray())
            {
                var shape = ParseShape(t, id, w, h, areas);
                shapes.Add(shape);
                soft |= shape is not RectShape || shape.Rough > 0 || shape.Symmetry is not null;
            }
        }

        var territories = new List<TerrainArea>();
        if (root.TryGetProperty("territories", out var tr))
        {
            foreach (var r in tr.EnumerateArray())
            {
                var area = ParseRect(r, Terrain.Clearing, id, w, h, "tomten");
                for (int copy = 0; copy < copies; copy++) territories.Add(MapPainter.TurnArea(area, copy, symmetry, w, h));
            }
            if (territories.Count != starts.Count) throw new GameDataException($"{id}: en tomt per startplats");
        }
        var painted = soft ? MapPainter.Paint(shapes, symmetry, w, h) : areas.ToArray();
        var heights = System.Array.Empty<byte>();
        if (root.TryGetProperty("heights", out var hs))
        {
            // Höjderna behöver veta var vattnet och myren ligger, och det som blir för brant läggs sist bland rektanglarna.
            var tiles = new Terrain[w * h];
            foreach (var a in painted)
            for (int y = a.Y0; y <= a.Y1; y++)
                System.Array.Fill(tiles, a.Terrain, y * w + a.X0, a.X1 - a.X0 + 1);
            heights = MapHeights.Build(hs, id, symmetry, w, h, starts, tiles);
            if (MapHeights.MarkCliffs(heights, tiles, w, h))
            {
                var all = new List<TerrainArea>(painted);
                all.AddRange(MapPainter.ToAreas(tiles, w, h, Terrain.Cliff));
                painted = all.ToArray();
            }
        }
        return new MapDef(id, w, h, starts.ToArray(), painted)
        {
            Heights = heights,
            Territories = territories.ToArray(),
            Thicket = root.TryGetProperty("thicket", out var th) ? ParseRect(th, Terrain.RaspberryThicket, id, w, h, "snåret") : null,
            Places = ParsePlaces(root, id, w, h),
            Troops = ParseArmies(root, id, symmetry, w, h),
            Name = Text(root, "name"),
            About = Text(root, "about"),
        };
    }

    /// <summary>
    /// Platserna i filen, som [{ "place": "jakttornet", "at": [24, 36] }]. De speglas inte med kartan: de ligger snett emot varandra, och
    /// därför står varje plats i filen.
    /// </summary>
    private static MapPlace[] ParsePlaces(JsonElement root, string id, int w, int h)
    {
        if (!root.TryGetProperty("places", out var list)) return System.Array.Empty<MapPlace>();
        var places = new List<MapPlace>();
        foreach (var e in list.EnumerateArray())
        {
            string kind = e.GetProperty("place").GetString() ?? "";
            var at = new TilePoint(e.GetProperty("at")[0].GetInt32(), e.GetProperty("at")[1].GetInt32());
            if (kind.Length == 0 || at.X < 0 || at.Y < 0 || at.X >= w || at.Y >= h) throw new GameDataException($"{id}: platsen {kind} {at} ligger utanför kartan eller har inget slag");
            if (places.Exists(p => p.At == at)) throw new GameDataException($"{id}: två platser på {at}");
            places.Add(new MapPlace(kind, at));
        }
        if (places.Count > MaxPlaces) throw new GameDataException($"{id}: högst {MaxPlaces} platser");
        return places.ToArray();
    }

    /// <summary>
    /// Arméerna i filen, en per läger, som den första startplatsens ser ut: { "torpet": [{ "unit": "rafsbrigaden", "count": 20, "at": [20, 28],
    /// "facing": 2, "columns": 10 }], "storgarden": [...] }. De andra startplatserna får samma grupper, speglade eller vridna med kartan.
    /// </summary>
    private static Troop[] ParseArmies(JsonElement root, string id, MapSymmetry symmetry, int w, int h)
    {
        if (!root.TryGetProperty("armies", out var armies)) return System.Array.Empty<Troop>();
        var troops = new List<Troop>();
        foreach (var faction in new[] { Faction.Torpet, Faction.Storgarden })
        {
            if (!armies.TryGetProperty(faction == Faction.Torpet ? "torpet" : "storgarden", out var army) || army.GetArrayLength() == 0)
                throw new GameDataException($"{id}: båda lägren ska ha en armé");
            foreach (var e in army.EnumerateArray())
            {
                string unit = e.GetProperty("unit").GetString() ?? "";
                int count = e.TryGetProperty("count", out var c) ? c.GetInt32() : 1, facing = e.GetProperty("facing").GetInt32();
                int columns = e.TryGetProperty("columns", out var cs) ? cs.GetInt32() : 5;
                var at = new TilePoint(e.GetProperty("at")[0].GetInt32(), e.GetProperty("at")[1].GetInt32());
                if (unit.Length == 0 || count < 1 || columns < 1 || facing is < 0 or > 7 || at.X < 0 || at.Y < 0 || at.X >= w || at.Y >= h) throw new GameDataException($"{id}: gruppen {unit} vid {at} går inte att ställa ut");
                for (int copy = 0; copy < MapPainter.Copies(symmetry); copy++)
                    troops.Add(new Troop((byte)copy, faction, unit, count, MapPainter.Turn(at, copy, symmetry, w, h), MapPainter.TurnFacing(facing, copy, symmetry), columns));
            }
        }
        if (troops.Count > MaxTroops) throw new GameDataException($"{id}: högst {MaxTroops} grupper");
        return troops.ToArray();
    }

    /// <summary>Så många grupper ryms i en fil, alla startplatser och läger inräknade.</summary>
    public const int MaxTroops = 256;

    /// <summary>Fler platser än så håller ingen reda på.</summary>
    public const int MaxPlaces = 16;

    private static string Text(JsonElement root, string key) => root.TryGetProperty(key, out var e) ? e.GetString() ?? "" : "";

    /// <summary>Kartans symmetri, eller en forms egen. Null när inget är sagt.</summary>
    private static MapSymmetry? ParseSymmetry(JsonElement element, string id, int w, int h)
    {
        if (!element.TryGetProperty("symmetry", out var e)) return null;
        return e.GetString() switch
        {
            "none" => MapSymmetry.None,
            "mirror" => MapSymmetry.Mirror,
            "mirror_both" => MapSymmetry.MirrorBoth,
            "half_turn" => MapSymmetry.HalfTurn,
            "quarter_turn" when w == h => MapSymmetry.QuarterTurn,
            "quarter_turn" => throw new GameDataException($"{id}: quarter_turn kräver en kvadratisk karta"),
            var other => throw new GameDataException($"{id}: okänd symmetri {other}"),
        };
    }

    private static TerrainArea ParseRect(JsonElement r, Terrain terrain, string id, int w, int h, string what)
    {
        var area = new TerrainArea(terrain, r[0].GetInt32(), r[1].GetInt32(), r[2].GetInt32(), r[3].GetInt32());
        if (area.X0 < 0 || area.Y0 < 0 || area.X1 >= w || area.Y1 >= h || area.X0 > area.X1 || area.Y0 > area.Y1)
            throw new GameDataException($"{id}: {what} {area} ligger utanför kartan");
        return area;
    }

    /// <summary>En form ur filen. En rektangel läggs också i areas, som är kartan när den bara har rektanglar.</summary>
    private static MapShape ParseShape(JsonElement t, string id, int w, int h, List<TerrainArea> areas)
    {
        var terrain = GameData.ParseTerrain(t.GetProperty("terrain").GetString() ?? "", id);
        int rough = t.TryGetProperty("rough", out var ro) ? ro.GetInt32() : 0;
        uint seed = t.TryGetProperty("seed", out var se) ? se.GetUInt32() : 0;
        var symmetry = ParseSymmetry(t, id, w, h);
        if (rough is < 0 or > 16) throw new GameDataException($"{id}: rough ska vara 0–16 rutor");

        if (t.TryGetProperty("rect", out var r))
        {
            var area = ParseRect(r, terrain, id, w, h, "rektangeln");
            areas.Add(area);
            return new RectShape(area.X0, area.Y0, area.X1, area.Y1) { Terrain = terrain, Rough = rough, Seed = seed, Symmetry = symmetry };
        }
        if (t.TryGetProperty("ellipse", out var e))
        {
            int x = e[0].GetInt32(), y = e[1].GetInt32(), rx = e[2].GetInt32(), ry = e[3].GetInt32();
            if (rx is < 1 or > MaxSize || ry is < 1 or > MaxSize || !Near(x, y)) throw new GameDataException($"{id}: ellipsen {e} går inte att rita");
            return new EllipseShape(x, y, rx, ry) { Terrain = terrain, Rough = rough, Seed = seed, Symmetry = symmetry };
        }
        if (t.TryGetProperty("band", out var b))
        {
            var points = new List<TilePoint>();
            foreach (var p in b.EnumerateArray()) points.Add(new TilePoint(p[0].GetInt32(), p[1].GetInt32()));
            int width = t.TryGetProperty("width", out var wi) ? wi.GetInt32() : 1;
            if (points.Count < 2 || width is < 1 or > 32 || !points.TrueForAll(p => Near(p.X, p.Y)))
                throw new GameDataException($"{id}: bandet {b} går inte att rita");
            return new BandShape(points, width, rough) { Terrain = terrain, Rough = rough, Seed = seed, Symmetry = symmetry };
        }
        throw new GameDataException($"{id}: terrängen behöver rect, ellipse eller band");

        // Mitten eller punkten får ligga en bit utanför, så att en väg eller en skog kan gå ut ur kartan.
        bool Near(int x, int y) => x >= -MaxSize && y >= -MaxSize && x < w + MaxSize && y < h + MaxSize;
    }

    internal void Apply(GameMap map)
    {
        foreach (var a in Areas)
        for (int y = a.Y0; y <= a.Y1; y++)
        for (int x = a.X0; x <= a.X1; x++)
            map.SetTerrain(new TilePoint(x, y), a.Terrain);
        if (Heights.Length > 0) map.SetHeights(Heights);
    }

    /// <summary>Lägger ut tomterna för de spelare som finns i matchen.</summary>
    internal void ApplyTerritories(GameMap map, int players)
    {
        for (int i = 0; i < Territories.Length && i < players; i++)
        {
            var a = Territories[i];
            for (int y = a.Y0; y <= a.Y1; y++)
            for (int x = a.X0; x <= a.X1; x++)
                map.SetOwner(new TilePoint(x, y), (byte)i);
        }
    }
}
