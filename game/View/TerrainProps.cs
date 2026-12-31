using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Map;
using static Hallonkriget.Game.View.WorldView;

namespace Hallonkriget.Game.View;

/// <summary>En bild som ligger platt på marken. Layer 0 är skuggor och pölar, 1 resten. Turn vrider den kring foten, i radianer.</summary>
public readonly record struct GroundItem(TerrainSprite Sprite, Vector2 Position, float Scale, int Layer, float Turn = 0);

/// <summary>Åkerrutans steg. Bilderna heter aker_plojd, aker_sadd, aker_vaxande, aker_sad, aker_potatis och aker_stubb.</summary>
public enum FieldStage { Plowed, Sown, Growing, RipeGrain, GrowingPotato, RipePotato, Stubble }

/// <summary>
/// Bestämmer vad som står och ligger på varje ruta. Allt följer av kartan och rutans koordinat, så
/// samma karta ser likadan ut varje gång. Det platta (GroundItem) ritas av GroundView, det som står
/// (Sprite2D) sorteras mot folk och hus av WorldView.
/// </summary>
public sealed class TerrainProps
{
    public const int TreesPerTile = 4;

    /// <summary>Så många rader säd eller potatis står på en åkerruta.</summary>
    public const int RowsPerTile = 3;

    private readonly GameMap _map;
    private readonly MarkField _field;
    private readonly FirstMap _first;
    private readonly Woods _woods;
    private readonly Countryside _country;

    /// <summary>def är kartan matchen började på, för det som är gammalt i naturen (FirstMap).</summary>
    public TerrainProps(GameMap map, MarkField field, MapDef? def = null)
    {
        _map = map;
        _field = field;
        _first = new FirstMap(map, def);
        _woods = new Woods(_first, field);
        _country = new Countryside(map, field, _first);
    }

    /// <summary>Så mycket ger en ruta med sten och en med skrot (per_tile i data/buildings.json).</summary>
    public int StonesPerTile { get; init; } = 12;
    public int ScrapPerTile { get; init; } = 20;

    /// <summary>Hur mycket av rutan som är hämtat, 0 till 1.</summary>
    private float Emptied(TilePoint p, int perTile) => Mathf.Clamp(_map.TakenAt(p) / (float)Mathf.Max(1, perTile), 0, 1);

    private ForestWall? _wall;
    private Task? _survey;

    /// <summary>Lägger skogen utanför kartan kring lagret med allt som står. Den syns efter Finish.</summary>
    public void Surround(Node2D objects) => _wall = new ForestWall(_map, _field, _first, _woods, objects);

    /// <summary>
    /// Börjar räkna ut det som gäller hela kartan, på andra trådar: skogen utanför, dikena och eken. Det tar en tiondels sekund,
    /// och huvudtråden har annat att göra innan gården visas. Marken ska vara läst, och får inte läsas igen före Finish.
    /// </summary>
    public void Survey() => _survey = Task.WhenAll(Background.Run(_country.Survey), Background.Run(() => _wall?.Plan()));

    private readonly Func<TilePoint, bool> _isPlace = _ => false;

    /// <summary>Hör rutan till en av platserna (Landmark)?</summary>
    public Func<TilePoint, bool> IsPlace
    {
        private get => _isPlace;
        init => _country.IsPlace = _isPlace = value;
    }

    /// <summary>Väntar på Survey och ställer dit skogen. Gör ingenting andra gången.</summary>
    public void Finish()
    {
        if (_survey is null) return;
        _survey.Wait();
        _survey = null;
        _wall?.Stand();
    }

    /// <summary>
    /// Kartans eget tal, ur dess id och matchens frö. Utan det låg vagnen, stenarna och blommorna på samma rutor på alla
    /// kartor. Sätts av WorldView när en match visas; FieldWork frågar samma platser.
    /// </summary>
    public static int Salt { get; private set; }

    /// <summary>Väljer kartans tal. Samma id och frö ger samma småkrafs på alla datorer.</summary>
    public static void ChooseMap(string id, ulong seed)
    {
        uint hash = 2166136261;
        foreach (char c in id) hash = (hash ^ c) * 16777619;
        hash = (hash ^ (uint)(seed ^ seed >> 32)) * 16777619;
        // Menyns gård har inget id och ser ut som den alltid har gjort
        Salt = id == "" ? 0 : (int)(hash >> 8 & 0xffff) * 1009;
    }

    /// <summary>Så långt är markens brus förskjutet på den här kartan, i rutor (mark.gdshader och MarkField).</summary>
    public static Vector2 NoiseShift => new(Salt / 1009 % 251 * 1.37f, Salt / 1009 / 251 * 1.91f);

    private static TileRandom Random(int x, int y, int salt) => new(x, y, salt + Salt);

    // ---- Steg ur simuleringen ----

    /// <summary>
    /// Vilket steg ett av rutans fyra träd är i (Hallonkriget.Sim.Map.TreeStage). Vilket slags träd det är och vad bilderna
    /// heter står i Woods.
    /// </summary>
    private TreeStage TreeAt(TilePoint p, int slot) => _map.TreeAt(p, slot);

    /// <summary>Vilket steg en åkerruta är i: vad som är sått och hur långt det har kommit.</summary>
    private FieldStage FieldAt(TilePoint p)
    {
        bool potato = _map.CropKindAt(p) == 1;
        return _map.CropAt(p) switch
        {
            CropStage.Sown => FieldStage.Sown,
            CropStage.Growing => potato ? FieldStage.GrowingPotato : FieldStage.Growing,
            CropStage.Ripe => potato ? FieldStage.RipePotato : FieldStage.RipeGrain,
            CropStage.Stubble => FieldStage.Stubble,
            _ => FieldStage.Plowed,
        };
    }

    // ---- Det som ligger på marken ----

    public void AddGround(TilePoint p, List<GroundItem> items)
    {
        var r = Random(p.X, p.Y, 1);
        bool gravel = _map.PathAt(p) == PathState.Gravel, path = _map.PathAt(p) == PathState.Trodden || gravel;
        bool free = _map.OccupantAt(p) == 0 && !IsPlace(p);
        if (_map.PathAt(p) == PathState.Planned) Pegs(p, items);
        if (path && !gravel) PathEdge(p, ref r, items);
        if (gravel) KerbStones(p, items);
        else if (path && GravelSite(p) is > 0 and var site) StonePile(p, site == 2, items);
        Border(p, items);
        Shore(p, items);
        // Blommorna kommer i drivor: samma lugna brus som markens skiftningar säger var.
        float lush = _field.Noise(new Vector2(p.X + 0.5f, p.Y + 0.5f), 13).X;

        if (free && !path && _map.TerrainAt(p) is Terrain.Clearing or Terrain.Meadow) SlopeFoot(p, items);

        switch (_map.TerrainAt(p))
        {
            case Terrain.Clearing:
                if (!free) break;
                Scatter(p, ref r, items, "tuva", path ? 2 : 2 + (int)(r.Next() * 4), 0.8f, 1.2f);
                if (path) break;
                if (lush > 0.56f && r.Chance(0.75f)) Scatter(p, ref r, items, Flower(ref r), 1 + (int)(r.Next() * 2.3f), 0.8f, 1.05f);
                else if (r.Chance(0.10f)) Scatter(p, ref r, items, Flower(ref r), 1, 0.8f, 1.0f);
                if (r.Chance(lush < 0.42f ? 0.30f : 0.07f)) Scatter(p, ref r, items, "hogt_gras", 1 + (int)(r.Next() * 2), 0.6f, 0.9f);
                if (r.Chance(0.09f)) Put(p, ref r, items, TerrainArt.Pick("sten", r.Next() * r.Next()), 0.8f, 1.05f);
                if (r.Chance(0.018f)) Scatter(p, ref r, items, "svamp", 1, 0.85f, 1.05f);
                if (r.Chance(0.03f)) Scatter(p, ref r, items, "gren", 1, 0.7f, 1.0f);
                if (r.Chance(0.007f)) Put(p, ref r, items, TerrainArt.Get(Forgotten[(int)(r.Next() * Forgotten.Length)]), 0.95f, 1.05f);
                break;
            case Terrain.Meadow:
                Scatter(p, ref r, items, "tuva", 3, 1.0f, 1.4f);
                Scatter(p, ref r, items, "hogt_gras", 3, 0.75f, 1.05f);
                Scatter(p, ref r, items, r.Chance(0.6f) ? "prastkrage" : "klover", 1 + (int)(r.Next() * 2), 0.95f, 1.2f);
                Scatter(p, ref r, items, r.Chance(0.5f) ? "blaklocka" : r.Chance(0.75f) ? "smorblomma" : "vallmo", 1 + (int)(r.Next() * 2), 0.95f, 1.2f);
                break;
            case Terrain.Forest:
                for (int i = 0; i < TreesPerTile; i++)
                {
                    var (foot, scale) = TreeSpot(p, i);
                    var stage = TreeAt(p, i);
                    if (stage == TreeStage.Stump) continue;
                    items.Add(new GroundItem(TerrainArt.Get(stage == TreeStage.Grown ? "skugga_0" : "skugga_1"), foot + new Vector2(2, 1) * scale, scale * 0.72f, 0));
                }
                Scatter(p, ref r, items, "ris", 1 + (int)(r.Next() * 2), 0.8f, 1.15f);
                Scatter(p, ref r, items, "braken", r.Chance(0.55f) ? 1 : 0, 0.7f, 1.0f);
                Scatter(p, ref r, items, "tuva", 1, 0.8f, 1.1f);
                if (r.Chance(0.35f)) Scatter(p, ref r, items, "sten", 1, 0.8f, 1.1f);
                if (r.Chance(0.30f)) Scatter(p, ref r, items, "gren", 1, 0.8f, 1.1f);
                if (r.Chance(0.40f)) Scatter(p, ref r, items, "kotte", 1, 0.8f, 1.0f);
                if (r.Chance(0.16f)) Scatter(p, ref r, items, "svamp", 1, 0.9f, 1.15f);
                break;
            case Terrain.Stony:
                // Stenarna blir färre medan stenröjaren tar av rutan, och blocket är det sista. Rutan blir glänta när det är borta.
                for (int i = (int)(5 * Emptied(p, StonesPerTile)); i < 5; i++) Put(p, ref r, items, TerrainArt.Pick("sten", 0.25f + 0.75f * r.Next()), 0.85f, 1.35f);
                Scatter(p, ref r, items, "sten", 2, 0.6f, 0.9f, upTo: 0.3f);
                Scatter(p, ref r, items, "tuva", 3, 0.8f, 1.2f);
                if (r.Chance(0.3f)) Scatter(p, ref r, items, "ris", 1, 0.7f, 0.9f);
                if (r.Chance(0.25f)) Scatter(p, ref r, items, "hogt_gras", 1, 0.6f, 0.9f);
                break;
            case Terrain.Bog:
                if (r.Chance(0.55f)) Scatter(p, ref r, items, "pol", 1, 0.8f, 1.35f, layer: 0);
                Scatter(p, ref r, items, "starr", 4 + (int)(r.Next() * 3), 0.7f, 1.35f);
                Scatter(p, ref r, items, "tuva", 2, 0.9f, 1.3f);
                if (r.Chance(0.55f)) Scatter(p, ref r, items, "angsull", 1, 0.85f, 1.2f);
                if (r.Chance(0.12f)) Scatter(p, ref r, items, "sten", 1, 0.9f, 1.1f);
                if (r.Chance(0.12f)) Scatter(p, ref r, items, "ris", 1, 0.8f, 1.0f);
                break;
            case Terrain.Water:
                for (int i = 0; i < 2; i++)
                {
                    var q = Spot(p, ref r);
                    float w = _field.Sample(q, Ground.Water);
                    if (w is > 0.62f and < 0.88f && r.Chance(0.45f)) items.Add(new GroundItem(TerrainArt.Pick("nackros", r.Next()), q * Tile, r.Range(0.8f, 1.2f), 1));
                }
                break;
            case Terrain.ScrapHeap:
                Scatter(p, ref r, items, "tuva", 3, 0.9f, 1.3f);
                if (r.Chance(0.7f)) Scatter(p, ref r, items, "hogt_gras", 1, 0.6f, 0.9f);
                if (r.Chance(0.5f)) Put(p, ref r, items, TerrainArt.Get(Junk[(int)(r.Next() * Junk.Length)]), 0.9f, 1.05f);
                break;
            case Terrain.RaspberryThicket:
                foreach (var (foot, scale, _) in Bushes(p)) items.Add(new GroundItem(TerrainArt.Get("skugga_1"), foot + new Vector2(1, 0), scale * 1.2f, 0));
                Scatter(p, ref r, items, "hogt_gras", 2, 0.7f, 1.0f);
                Scatter(p, ref r, items, "tuva", 3, 1.0f, 1.3f);
                break;
            case Terrain.PlumTree:
                items.Add(new GroundItem(TerrainArt.Get("skugga_2"), PlumFoot(p) + new Vector2(3, 0), 0.72f, 0));
                Scatter(p, ref r, items, "tuva", 4, 0.9f, 1.3f);
                Scatter(p, ref r, items, "hogt_gras", 1, 0.7f, 0.95f);
                if (r.Chance(0.6f)) Scatter(p, ref r, items, Flower(ref r), 1, 0.9f, 1.1f);
                break;
            case Terrain.Road:
                RoadEdge(p, ref r, items);
                break;
            case Terrain.Field:
                string? flat = FieldAt(p) switch
                {
                    FieldStage.Plowed => "aker_plojd",
                    FieldStage.Sown => "aker_sadd",
                    // Under den mogna säden ligger stubben redan, så att det inte är bar jord där någon har lagt ner den (Straw)
                    FieldStage.RipeGrain or FieldStage.Stubble => "aker_stubb",
                    _ => null,
                };
                if (flat is not null) items.Add(new GroundItem(TerrainArt.Pick(flat, r.Next()), new Vector2(p.X + 0.5f, p.Y + 1) * Tile, 1, 1));
                break;
        }
        _country.AddGround(p, items);
    }

    // ---- Det som står upp ----

    public void AddStanding(TilePoint p, List<Sprite2D> sprites)
    {
        var r = Random(p.X, p.Y, 2);
        bool empty = _map.OccupantAt(p) == 0 && _map.PathAt(p) == PathState.None && !IsPlace(p);
        switch (_map.TerrainAt(p))
        {
            case Terrain.Clearing:
                if (empty && BigRelic(p) is { } relic && !Near(p, 2)) sprites.Add(TerrainArt.Stand(TerrainArt.Get(relic), TileCenter(p)));
                break;
            case Terrain.Forest:
                for (int i = 0; i < TreesPerTile; i++)
                {
                    var (foot, scale) = TreeSpot(p, i);
                    var stage = TreeAt(p, i);
                    var kind = _woods.KindOf(p, i, foot);
                    var random = Random(p.X, p.Y, 40 + i);
                    var look = Woods.Picture(kind, stage, random.Next());
                    Color? tone = stage == TreeStage.Stump ? null : Woods.Tone(kind, Mathf.Clamp(random.Next() * 0.55f + _field.Noise(foot / Tile, 9).Y * 1.3f - 0.4f, 0, 1));
                    sprites.Add(TerrainArt.Stand(look, foot, scale, tone));
                }
                break;
            case Terrain.Stony:
                if (Block(p) is var (block, at, size)) sprites.Add(TerrainArt.Stand(block, at, size));
                break;
            case Terrain.Bog:
                if (r.Chance(0.20f)) sprites.Add(TerrainArt.Stand(TerrainArt.Pick("torrtall", r.Next()), At(p, r.Range(0.15f, 0.85f), r.Range(0.2f, 0.9f)), r.Range(0.75f, 1.1f)));
                break;
            case Terrain.Meadow:
                for (int i = 0; i < 3; i++)
                {
                    var q = Spot(p, ref r);
                    string name = r.Chance(0.40f) ? "hogt_gras" : r.Chance(0.75f) ? "hundkex" : "lupin";
                    if (_field.Sample(q, Ground.Meadow) > 0.4f) sprites.Add(TerrainArt.Stand(TerrainArt.Pick(name, r.Next()), q * Tile, r.Range(0.95f, 1.3f)));
                }
                break;
            case Terrain.ScrapHeap:
                // Högen sjunker ihop medan skrotsamlaren tar sitt
                float left = 1 - Emptied(p, ScrapPerTile);
                sprites.Add(TerrainArt.Stand(TerrainArt.Pick("skrothog", r.Next()), At(p, r.Range(0.22f, 0.78f), r.Range(0.30f, 0.98f)), (0.66f + 0.40f * left) * r.Range(0.9f, 1.12f)));
                break;
            case Terrain.RaspberryThicket:
                foreach (var (foot, scale, pick) in Bushes(p)) sprites.Add(TerrainArt.Stand(TerrainArt.Pick("hallon", pick), foot, scale));
                break;
            case Terrain.PlumTree:
                sprites.Add(TerrainArt.Stand(TerrainArt.Pick("plommon", r.Next()), PlumFoot(p), r.Range(0.88f, 1.04f)));
                break;
            case Terrain.Field:
                string? row = FieldAt(p) switch
                {
                    FieldStage.Growing => "aker_vaxande",
                    FieldStage.RipeGrain => "aker_sad",
                    FieldStage.GrowingPotato => "aker_potatis_liten",
                    FieldStage.RipePotato => "aker_potatis",
                    _ => null,
                };
                if (row is null) break;
                for (int i = 0; i < RowsPerTile; i++) sprites.Add(TerrainArt.Stand(TerrainArt.Pick(row, r.Next()), At(p, 0.5f, (i + 0.85f) / RowsPerTile)));
                break;
        }
        Reeds(p, sprites);
        // Sist: det som har en plats i ordningen (träden, raderna, blocket) ska ha kvar den
        _country.AddStanding(p, sprites);
    }

    // ---- Platser ----

    private static Vector2 At(TilePoint p, float x, float y) => new Vector2(p.X + x, p.Y + y) * Tile;

    /// <summary>En punkt på rutan eller strax utanför (i rutor), så att inget slutar vid rutans kant.</summary>
    private static Vector2 Spot(TilePoint p, ref TileRandom r) => new(p.X + r.Range(-0.12f, 1.12f), p.Y + r.Range(-0.12f, 1.12f));

    public static (Vector2 Foot, float Scale) TreeSpot(TilePoint p, int slot)
    {
        // En fjärdedel av rutan var, rejält skakade så att raderna försvinner.
        var r = Random(p.X, p.Y, 20 + slot);
        float x = 0.25f + 0.5f * (slot % 2) + r.Range(-0.22f, 0.22f), y = 0.27f + 0.5f * (slot / 2) + r.Range(-0.20f, 0.20f);
        return (At(p, x, y), 0.62f + 0.40f * r.Next());
    }

    public static IEnumerable<(Vector2 Foot, float Scale, float Pick)> Bushes(TilePoint p)
    {
        var r = Random(p.X, p.Y, 30);
        int n = r.Chance(0.45f) ? 3 : 2;
        for (int i = 0; i < n; i++)
            yield return (At(p, (i + 0.5f) / n + r.Range(-0.24f, 0.24f), r.Range(0.02f, 1.05f)), r.Range(0.8f, 1.2f), r.Next());
    }

    /// <summary>Blocket på en stenig ruta: var det står och hur brett det är åt varje håll.</summary>
    public static (Vector2 Foot, float Half) Stone(TilePoint p)
    {
        var (sprite, foot, scale) = Block(p);
        return (foot, sprite.Size.X * scale / 2);
    }

    private static (TerrainSprite Sprite, Vector2 Foot, float Scale) Block(TilePoint p)
    {
        var r = Random(p.X, p.Y, 2);
        var sprite = TerrainArt.Pick("block", r.Next());
        var foot = At(p, r.Range(0.3f, 0.7f), r.Range(0.4f, 0.8f));
        return (sprite, foot, r.Range(0.6f, 0.95f));
    }

    /// <summary>Var skrothögen på rutan står.</summary>
    public static Vector2 Heap(TilePoint p)
    {
        var r = Random(p.X, p.Y, 2);
        r.Next();
        return At(p, r.Range(0.22f, 0.78f), r.Range(0.30f, 0.98f));
    }

    public static Vector2 PlumFoot(TilePoint p)
    {
        var r = Random(p.X, p.Y, 31);
        return At(p, r.Range(0.3f, 0.7f), r.Range(0.45f, 0.95f));
    }

    /// <summary>
    /// En trasig kärra eller en cykel utan framhjul, högst en per fjorton gånger fjorton rutor och
    /// varannan av varje, så att man aldrig ser två likadana bredvid varandra.
    /// </summary>
    private static string? BigRelic(TilePoint p)
    {
        const int area = 14;
        int ax = p.X / area, ay = p.Y / area;
        var r = Random(ax, ay, 50);
        bool here = p.X % area == (int)(r.Next() * area) && p.Y % area == (int)(r.Next() * area);
        return here ? (ax + ay) % 2 == 0 ? "karra" : "cykel" : null;
    }

    private static readonly string[] Forgotten = { "hink", "hink_valt", "vagnshjul", "raefsa", "vedklabb", "stovel", "mjolkkanna" };
    /// <summary>Stöveln är ritad stor nog för tidningens bilder. På kartan ska den passa någons fot.</summary>
    private const float Boot = 0.62f;

    private static readonly string[] Junk = { "hink_valt", "vagnshjul", "stovel", "hink" };

    private static string Flower(ref TileRandom r) => r.Next() switch
    {
        < 0.34f => "smorblomma",
        < 0.60f => "prastkrage",
        < 0.80f => "klover",
        _ => "blaklocka",
    };

    /// <summary>Finns stig, hus eller tomtgräns inom så många rutor? Där har någon städat undan bråten.</summary>
    private bool Near(TilePoint p, int d)
    {
        for (int y = -d; y <= d; y++)
        for (int x = -d; x <= d; x++)
        {
            var q = new TilePoint(p.X + x, p.Y + y);
            if (!_map.Inside(q)) continue;
            if (_map.OccupantAt(q) != 0 || _map.PathAt(q) != PathState.None || _map.OwnerAt(q) != _map.OwnerAt(p)) return true;
        }
        return false;
    }

    /// <summary>Är platsen gräs på riktigt, eller har stigen, vattnet, vägen, åkern eller gårdsplanen tagit den?</summary>
    private bool Open(Vector2 q) =>
        _field.Sample(q, Ground.Water) < 0.30f && _field.Sample(q, Ground.Path) < 0.50f && _field.Sample(q, Ground.Road) < 0.30f
        && _field.Sample(q, Ground.Field) < 0.16f && _field.Sample(q, Ground.Yard) < 0.38f
        && q.X > 0 && q.Y > 0 && q.X < _map.Width && q.Y < _map.Height;

    /// <summary>
    /// Där en backe bryter mot plan mark samlas det som har rullat ner och det som slåttern inte kom åt: några stenar
    /// och högt gräs längs backens fot. Det ger backen en kant att stå på. Egen slump, så att inget annat på rutan flyttar sig.
    /// </summary>
    private void SlopeFoot(TilePoint p, List<GroundItem> items)
    {
        int own = _map.NaturalSlopeAt(p);
        if (own > 4) return;
        int level = Level(p), steepest = 0;
        foreach (var (dx, dy) in Around)
        {
            var q = new TilePoint(p.X + dx, p.Y + dy);
            if (_map.Inside(q) && Level(q) > level + 2) steepest = Mathf.Max(steepest, _map.NaturalSlopeAt(q));
        }
        if (steepest - own < 5) return;
        var r = Random(p.X, p.Y, 31);
        if (r.Chance(0.7f)) Put(p, ref r, items, TerrainArt.Pick("sten", r.Next() * 0.6f), 0.7f, 1.0f);
        if (r.Chance(0.35f)) Put(p, ref r, items, TerrainArt.Pick("sten", r.Next() * 0.4f), 0.6f, 0.85f);
        Scatter(p, ref r, items, "hogt_gras", 1 + (int)(r.Next() * 2), 0.7f, 1.0f);
    }

    /// <summary>Höjden mitt på rutan, på marken som den låg från början: det är den som syns.</summary>
    private int Level(TilePoint p) =>
        (_map.NaturalHeightAt(p.X, p.Y) + _map.NaturalHeightAt(p.X + 1, p.Y) + _map.NaturalHeightAt(p.X, p.Y + 1) + _map.NaturalHeightAt(p.X + 1, p.Y + 1) + 2) / 4;

    private static readonly (int, int)[] Around = { (1, 0), (-1, 0), (0, 1), (0, -1) };

    private void Scatter(TilePoint p, ref TileRandom r, List<GroundItem> items, string name, int count, float min, float max, int layer = 1, float upTo = 1)
    {
        for (int i = 0; i < count; i++) Put(p, ref r, items, TerrainArt.Pick(name, r.Next() * upTo), min, max, layer);
    }

    private void Put(TilePoint p, ref TileRandom r, List<GroundItem> items, TerrainSprite sprite, float min, float max, int layer = 1)
    {
        var q = Spot(p, ref r);
        float scale = r.Range(min, max);
        if (Open(q)) items.Add(new GroundItem(sprite, q * Tile, sprite.Name == "stovel" ? scale * Boot : scale, layer));
    }

    // ---- Kanter ----

    /// <summary>Gräs som växer in över stigens kant och småsten i den.</summary>
    private void PathEdge(TilePoint p, ref TileRandom r, List<GroundItem> items)
    {
        for (int i = 0; i < 12; i++)
        {
            var q = Spot(p, ref r);
            float v = _field.Sample(q, Ground.Path), pick = r.Next(), scale = r.Range(0.75f, 1.05f);
            if (v is > 0.53f and < 0.62f) items.Add(new GroundItem(TerrainArt.Pick("tuva", pick), q * Tile, scale, 1));
            else if (v > 0.62f && i < 3) items.Add(new GroundItem(TerrainArt.Pick("sten", pick * 0.25f), q * Tile, scale * 0.7f, 1));
        }
    }

    /// <summary>
    /// Kantsten längs grusvägen: jämnstora stenar på rad där fältet passerar kanten. Punkterna letas upp längs strålar från
    /// rutans mitt, så raden följer vägen i kurvor och korsningar och bryts där vägen går vidare.
    /// </summary>
    private void KerbStones(TilePoint p, List<GroundItem> items)
    {
        var r = Random(p.X, p.Y, 8);
        // Över och under, till vänster och höger: varje kant av rutan gås igenom med jämna steg.
        const int steps = 7;
        for (int side = 0; side < 4; side++)
        for (int i = 0; i < steps; i++)
        {
            float along = (i + 0.5f) / steps + r.Range(-0.02f, 0.02f), pick = r.Next(), scale = r.Range(0.42f, 0.62f);
            bool gap = r.Chance(0.12f);
            float before = 1;
            for (int k = 1; k <= 12; k++)
            {
                float away = k / 24f;
                var q = side switch
                {
                    0 => new Vector2(p.X + along, p.Y + 0.5f - away),
                    1 => new Vector2(p.X + along, p.Y + 0.5f + away),
                    2 => new Vector2(p.X + 0.5f - away, p.Y + along),
                    _ => new Vector2(p.X + 0.5f + away, p.Y + along),
                };
                float v = _field.Sample(q, Ground.Gravel);
                if (v <= KerbAt && before > KerbAt)
                {
                    if (!gap) items.Add(new GroundItem(TerrainArt.Pick("sten", 0.1f + pick * 0.35f), q * Tile, scale, 1));
                    break;
                }
                before = v;
            }
        }
    }

    /// <summary>Fältets värde där kantstenen ligger: strax innanför gruskanten i mark.gdshader.</summary>
    private const float KerbAt = 0.61f;

    /// <summary>En stigruta som ska grusas: pinnar, och en hög med grus när bäraren har varit där.</summary>
    private void StonePile(TilePoint p, bool stone, List<GroundItem> items)
    {
        Pegs(p, items);
        if (!stone) return;
        // Lasset är tippat mitt på stigen. När någon krattar ut det ritas högen av WayWork i stället, på samma ställe.
        var heap = LifeArt.Pick("grushog", p.X + p.Y);
        items.Add(new GroundItem(new TerrainSprite("grushog", LifeArt.Texture, LifeArt.Sheet, heap.Region, -heap.Target.Position), _field.Shown(new Vector2(p.X + 0.5f, p.Y + 0.56f), Ground.Path) * Tile, 1.05f, 1));
    }

    /// <summary>Väntar stigrutan på grus? 0 nej, 1 beställd, 2 stenen ligger där. Sätts av WorldView.</summary>
    public Func<TilePoint, int> GravelSite { get; set; } = _ => 0;

    private void RoadEdge(TilePoint p, ref TileRandom r, List<GroundItem> items)
    {
        for (int i = 0; i < 14; i++)
        {
            var q = Spot(p, ref r);
            float v = _field.Sample(q, Ground.Road), pick = r.Next(), scale = r.Range(0.7f, 1.0f);
            if (v is > 0.35f and < 0.43f) items.Add(new GroundItem(TerrainArt.Pick(r.Chance(0.3f) ? "hogt_gras" : "tuva", pick), q * Tile, scale, 1));
            else if (v > 0.65f && i < 9) items.Add(new GroundItem(TerrainArt.Pick("tuva", pick), q * Tile, scale * 0.8f, 1));
            else if (v > 0.44f && i < 3) items.Add(new GroundItem(TerrainArt.Pick("sten", pick * 0.2f), q * Tile, scale * 0.6f, 1));
        }
    }

    /// <summary>Stenar och starr i strandkanten.</summary>
    private void Shore(TilePoint p, List<GroundItem> items)
    {
        if (!NearWater(p)) return;
        var r = Random(p.X, p.Y, 3);
        for (int i = 0; i < 14; i++)
        {
            var q = Spot(p, ref r);
            float v = _field.Sample(q, Ground.Water), pick = r.Next(), scale = r.Range(0.75f, 1.2f);
            bool stone = _field.Noise(q, 7).Y > 0.56f;
            if (v is > 0.36f and < 0.47f) items.Add(new GroundItem(TerrainArt.Pick(stone ? "sten" : r.Chance(0.5f) ? "starr" : "tuva", pick), q * Tile, scale, 1));
        }
    }

    /// <summary>Vassen står i ruggar i vattenbrynet, med öppen strand emellan.</summary>
    private void Reeds(TilePoint p, List<Sprite2D> sprites)
    {
        if (!NearWater(p)) return;
        var r = Random(p.X, p.Y, 4);
        for (int i = 0; i < 10; i++)
        {
            var q = new Vector2(p.X + r.Next(), p.Y + r.Next());
            float v = _field.Sample(q, Ground.Water), pick = r.Next(), scale = r.Range(0.75f, 1.2f);
            if (v is > 0.44f and < 0.60f && _field.Noise(q, 11).X > 0.50f) sprites.Add(TerrainArt.Stand(TerrainArt.Pick("vass", pick), q * Tile, scale));
        }
    }

    private bool NearWater(TilePoint p)
    {
        for (int y = -1; y <= 1; y++)
        for (int x = -1; x <= 1; x++)
        {
            var q = new TilePoint(p.X + x, p.Y + y);
            if (_map.Inside(q) && _map.TerrainAt(q) == Terrain.Water) return true;
        }
        return false;
    }

    /// <summary>En pinne med vitt band där spelaren har planerat en stig.</summary>
    private static void Pegs(TilePoint p, List<GroundItem> items)
    {
        items.Add(new GroundItem(TerrainArt.Pick("pinne", Random(p.X, p.Y, 5).Next()), PegFoot(p), 1, 1));
    }

    /// <summary>Var pinnen på en planerad stigruta står. Snöret mellan dem ritas av gränssnittet (MapOverlay).</summary>
    public static Vector2 PegFoot(TilePoint p)
    {
        var r = Random(p.X, p.Y, 6);
        return At(p, 0.5f + r.Range(-0.07f, 0.07f), 0.58f + r.Range(-0.05f, 0.05f));
    }

    /// <summary>
    /// Tomtgränsen: en gammal, låg och mossig stengärdsgård mellan rutor med olika ägare. Den ligger
    /// platt, eftersom man kan kliva över den. Luckor där det står hallon, går en stig eller en väg,
    /// och här och var där den rasat.
    /// </summary>
    private void Border(TilePoint p, List<GroundItem> items)
    {
        // Mark utan ägare har ingen gräns. En stig som planeras där blir spelarens, men ingen reser en mur för det.
        byte mine = _map.OwnerAt(p);
        if (mine == GameMap.NoOwner) return;
        var east = new TilePoint(p.X + 1, p.Y);
        var south = new TilePoint(p.X, p.Y + 1);
        if (_map.Inside(east) && _map.OwnerAt(east) is var e && e != mine && e != GameMap.NoOwner) Wall(p, east, true, items);
        if (_map.Inside(south) && _map.OwnerAt(south) is var s && s != mine && s != GameMap.NoOwner) Wall(p, south, false, items);
    }

    private void Wall(TilePoint a, TilePoint b, bool vertical, List<GroundItem> items)
    {
        if (!Holds(a) || !Holds(b)) return;
        for (int i = 0; i < 2; i++)
        {
            float t = 0.25f + 0.5f * i;
            var q = vertical ? new Vector2(b.X, a.Y + t) : new Vector2(a.X + t, b.Y);
            // Här och var har den rasat, och är sämst där bruset är lågt.
            _country.WallPiece(q, vertical, Ground.Road, items, holes: _field.Noise(q, 9).Y < 0.36f ? 0.6f : 0.05f, scale: 1.12f);
        }
    }

    private bool Holds(TilePoint p) =>
        _map.TerrainAt(p) is Terrain.Clearing or Terrain.Meadow or Terrain.Stony or Terrain.Forest
        && !_map.IsTrodden(p) && _map.OccupantAt(p) == 0;
}
