using System;
using System.Collections.Generic;
using Godot;
using Hallonkriget.Sim.Map;
using static Hallonkriget.Game.View.WorldView;

namespace Hallonkriget.Game.View;

/// <summary>
/// Småland runt gården: hällar och enbuskar på den steniga marken, blåbärsris och lågor under granarna, gamla stengärdsgårdar i
/// skogsbrynen och på tomtgränsen, diken längs landsvägen, vassruggar och näckrosflak i tjärnarna, rösen i åkerns hörn och en
/// gammal ek på en kulle. TerrainProps frågar efter det sist på varje ruta, så att det som redan stod och låg ligger kvar där det låg.
///
/// Reglerna vet inget om det, och det ska synas: det mesta ligger platt och går att kliva över. Det som står upp står där ingen
/// bygger (i skogen, på stenig mark, i myren, i vattnet och längst ut mot kartans kant), viker undan för folk som allt annat som växer
/// (Undergrowth) och är borta i samma stund som någon bygger eller planerar en stig där.
/// </summary>
public sealed class Countryside
{
    private readonly GameMap _map;
    private readonly MarkField _field;
    private readonly FirstMap _first;
    private readonly Lazy<TilePoint?> _oak;

    public Countryside(GameMap map, MarkField field, FirstMap first)
    {
        (_map, _field, _first) = (map, field, first);
        _oak = new Lazy<TilePoint?>(OakSpot);
        _ditches = new Lazy<Dictionary<TilePoint, List<DitchPiece>>>(TraceDitches);
    }

    /// <summary>Räknar ut det som gäller hela kartan: dikena och ekens plats. Går på vilken tråd som helst när marken är läst.</summary>
    public void Survey() => _ = (_oak.Value, _ditches.Value);

    // Egna salt, så att inget som fanns förut flyttar sig (TerrainProps har dem till och med 50, Woods 60–63, folket 62 och 70–77, stridens egna rörelser 78–81 och det folk märker 90–96).
    private static TileRandom Random(TilePoint p, int salt) => new(p.X, p.Y, salt + TerrainProps.Salt);

    /// <summary>Hör rutan till en av platserna (Landmark)? Där växer inget och ligger inget annat än det som platsen har med sig.</summary>
    internal Func<TilePoint, bool> IsPlace { private get; set; } = _ => false;

    private bool Empty(TilePoint p) => _map.OccupantAt(p) == 0 && _map.PathAt(p) == PathState.None && !IsPlace(p);

    // ---- Det som ligger ----

    public void AddGround(TilePoint p, List<GroundItem> items)
    {
        if (!Empty(p)) return;
        Shadows(p, items);
        var r = Random(p, 70);
        switch (_map.TerrainAt(p))
        {
            case Terrain.Forest:
                bool open = _map.StandingTrees(p) < 3, rim = _first.Rims(p, Terrain.Forest);
                if (r.Chance(0.62f)) Put(p, ref r, items, "blabar", 0.72f, 1.05f);
                if (r.Chance(0.05f)) Put(p, ref r, items, "laga", 0.85f, 1.1f);
                if (r.Chance(0.018f)) Put(p, ref r, items, "myrstack", 0.8f, 1.1f);
                // Mjölkörten tar hygget när granarna är borta, och står i brynet
                for (int i = open ? 3 : rim ? 1 : 0; i > 0; i--)
                    if (r.Chance(open ? 0.6f : 0.28f)) Put(p, ref r, items, "mjolkort", 0.7f, 1.0f);
                break;
            case Terrain.Stony:
                if (r.Chance(0.30f)) Put(p, ref r, items, "hall", 0.8f, 1.2f, layer: 0);
                break;
            case Terrain.Clearing:
                if (r.Chance(0.16f) && (_first.Near(p, 1, Terrain.Stony) || _first.Near(p, 1, Terrain.Cliff))) Put(p, ref r, items, "hall", 0.55f, 0.95f, layer: 0);
                break;
            case Terrain.Bog:
                if (r.Chance(0.16f)) Put(p, ref r, items, "kabbleka", 0.8f, 1.1f);
                break;
            case Terrain.Water:
                Lilies(p, ref r, items);
                break;
            case Terrain.Field:
                Cairn(p, items);
                break;
        }
        if (_first.Near(p, 1, Terrain.Road)) Ditch(p, items);
        if (_first.Near(p, 1, Terrain.Water)) Shore(p, items);
        OldWall(p, items);
    }

    /// <summary>Skuggan under det som står på rutan. Träden i skogen har redan sin (TerrainProps).</summary>
    private void Shadows(TilePoint p, List<GroundItem> items)
    {
        if (IsOak(p)) items.Add(new GroundItem(TerrainArt.Get("skugga_2"), OakFoot(p) + new Vector2(5, 0), 1.2f, 0));
        foreach (var g in Growing(p))
        {
            float wide = g.Look.Size.X * g.Scale;
            items.Add(new GroundItem(TerrainArt.Get("skugga_1"), g.At * Tile + new Vector2(wide * 0.02f, 0), Mathf.Clamp(wide / 118, 0.3f, 1.2f), 0));
        }
    }

    /// <summary>Näckrosorna ligger i flak i lugna vikar, inte strödda över hela tjärnen.</summary>
    private void Lilies(TilePoint p, ref TileRandom r, List<GroundItem> items)
    {
        for (int i = 0; i < 2; i++)
        {
            var q = new Vector2(p.X + r.Next(), p.Y + r.Next());
            float w = _field.Sample(q, Ground.Water), pick = r.Next(), scale = r.Range(0.75f, 1.1f);
            if (w is > 0.68f and < 0.93f && _field.Noise(q, 12).Y > 0.53f && r.Chance(0.7f)) items.Add(new GroundItem(TerrainArt.Pick("nackrosflak", pick), q * Tile, scale, 1));
        }
    }

    private void Shore(TilePoint p, List<GroundItem> items)
    {
        var r = Random(p, 71);
        for (int i = 0; i < 6; i++)
        {
            var q = Spot(p, ref r);
            float v = _field.Sample(q, Ground.Water), pick = r.Next(), scale = r.Range(0.8f, 1.1f);
            if (v is > 0.27f and < 0.40f && _field.Noise(q, 9).X > 0.52f) items.Add(new GroundItem(TerrainArt.Pick(pick < 0.5f ? "kabbleka" : "algort", r.Next()), q * Tile, scale, 1));
        }
    }

    /// <summary>
    /// Stenarna som plogen har gått på ligger i ett röse i åkerns hörn. Hörnet är runt och har aldrig plöjts, så röset ligger i
    /// gräset på åkerns egen ruta och tar ingen plats som någon kan bygga på. När åkern rivs är det borta.
    /// </summary>
    private void Cairn(TilePoint p, List<GroundItem> items)
    {
        bool Field(int dx, int dy) => new TilePoint(p.X + dx, p.Y + dy) is var q && _map.Inside(q) && _map.TerrainAt(q) == Terrain.Field;
        if (Field(0, -1) || !Field(0, 1)) return;
        bool west = !Field(-1, 0) && Field(1, 0), east = !Field(1, 0) && Field(-1, 0);
        if (!west && !east) return;
        // Ett av de två övre hörnen, efter åkerns plats
        var r = Random(new TilePoint(0, p.Y), 72);
        if (west != r.Chance(0.5f)) return;
        items.Add(new GroundItem(TerrainArt.Pick("rose", r.Next()), new Vector2(p.X + (west ? 0.10f : 0.90f), p.Y + 0.16f) * Tile, r.Range(0.72f, 0.88f), 1));
    }

    // ---- Diket ----

    /// <summary>Vägens fält där dikets botten går: en bit utanför grusets kant.</summary>
    private const float DitchAt = 0.215f;

    /// <summary>En bit av diket: mitten i rutor, åt vilket håll det går, och ut från vägen.</summary>
    private readonly record struct DitchPiece(Vector2 At, Vector2 Along, Vector2 Away);

    /// <summary>Vägen flyttar sig aldrig, så dikena räknas ut en gång. Marken byggs på flera trådar: den första räknar och de andra väntar.</summary>
    private readonly Lazy<Dictionary<TilePoint, List<DitchPiece>>> _ditches;

    /// <summary>
    /// Diket på var sida om landsvägen: korta bitar som ligger omlott längs linjen. Det är glipor där en stig går ut på vägen och
    /// där någon har byggt.
    /// </summary>
    private void Ditch(TilePoint p, List<GroundItem> items)
    {
        if (!_ditches.Value.TryGetValue(p, out var pieces)) return;
        var r = Random(p, 73);
        foreach (var d in pieces)
        {
            float pick = r.Next(), growth = r.Next(), lush = r.Next(), side = r.Next();
            if (!IsDug(d.At)) continue;
            items.Add(new GroundItem(TerrainArt.Pick("dike", pick), d.At * Tile, 0.86f, 0, Mathf.Atan(d.Along.Y / (Mathf.Abs(d.Along.X) < 0.001f ? 0.001f : d.Along.X))));
            // Det som växer i dikesrenen: mest på den sida som inte är väg
            if (growth < 0.30f)
            {
                string plant = growth < 0.09f ? "algort" : growth < 0.14f ? "mjolkort" : growth < 0.19f ? "kabbleka" : growth < 0.25f ? "hundkex" : "starr";
                items.Add(new GroundItem(TerrainArt.Pick(plant, lush), (d.At + d.Away * Mathf.Lerp(0.04f, 0.20f, side)) * Tile, 0.72f + 0.28f * lush, 1));
            }
            else if (growth < 0.62f) items.Add(new GroundItem(TerrainArt.Pick(lush < 0.6f ? "starr" : "hogt_gras", side), (d.At + d.Away * (side < 0.3f ? -0.08f : 0.10f)) * Tile, 0.55f + 0.25f * lush, 1));
        }
    }

    /// <summary>Följer linjen där vägens fält har värdet DitchAt genom hela kartan, slätar ut den och delar den i lika långa bitar.</summary>
    private Dictionary<TilePoint, List<DitchPiece>> TraceDitches()
    {
        const float step = 0.1f;
        const int apart = 3, calm = 5;
        var pieces = new Dictionary<TilePoint, List<DitchPiece>>();
        var taken = new HashSet<TilePoint>();
        foreach (var p in _map.AllTiles())
        {
            if (!_first.Near(p, 1, Terrain.Road)) continue;
            for (int i = 0; i < 4; i++)
            {
                var seed = new Vector2(p.X + 0.25f + 0.5f * (i % 2), p.Y + 0.25f + 0.5f * (i / 2));
                if (!ToLine(ref seed, out _) || IsTaken(seed)) continue;
                var ahead = Follow(seed, 1);
                var line = Follow(seed, -1);
                line.Reverse();
                line.AddRange(ahead.GetRange(1, ahead.Count - 1));
                foreach (var q in line) taken.Add(Cell(q));
                if (line.Count < 12) continue;
                for (int k = apart; k < line.Count - 1; k += apart)
                {
                    var (at, before, after) = (Calm(line, k), Calm(line, k - 1), Calm(line, k + 1));
                    var along = (after - before).Normalized();
                    // Vägen ligger på samma sida längs hela linjen, men vilken det är säger fältet
                    var away = new Vector2(-along.Y, along.X);
                    if (_field.Sample(at + away * 0.15f, Ground.Road) > _field.Sample(at - away * 0.15f, Ground.Road)) away = -away;
                    var tile = new TilePoint(Mathf.FloorToInt(at.X), Mathf.FloorToInt(at.Y));
                    if (!_map.Inside(tile)) continue;
                    if (!pieces.TryGetValue(tile, out var here)) pieces[tile] = here = new List<DitchPiece>();
                    here.Add(new DitchPiece(at, along, away));
                }
            }
        }
        return pieces;

        static TilePoint Cell(Vector2 q) => new(Mathf.FloorToInt(q.X * 4), Mathf.FloorToInt(q.Y * 4));

        bool IsTaken(Vector2 q)
        {
            var c = Cell(q);
            for (int y = -1; y <= 1; y++)
            for (int x = -1; x <= 1; x++)
                if (taken.Contains(new TilePoint(c.X + x, c.Y + y))) return true;
            return false;
        }

        List<Vector2> Follow(Vector2 from, int way)
        {
            var line = new List<Vector2> { from };
            var at = from;
            Vector2 last = default;
            while (line.Count < 4000)
            {
                if (!ToLine(ref at, out var away)) break;
                var along = new Vector2(-away.Y, away.X) * way;
                // En tvär vändning är vägens ände eller en öppning, inget dike
                if (last != default && along.Dot(last) < 0.3f) break;
                last = along;
                at += along * step;
                if (at.X < -0.5f || at.Y < -0.5f || at.X > _map.Width + 0.5f || at.Y > _map.Height + 0.5f || (line.Count > 20 && at.DistanceTo(from) < step)) break;
                line.Add(at);
            }
            return line;
        }

        static Vector2 Calm(List<Vector2> line, int k)
        {
            // Fältets kant skakar som vägens grus. Den som gräver håller en jämnare linje
            int reach = Math.Min(calm, Math.Min(k, line.Count - 1 - k));
            var sum = Vector2.Zero;
            for (int i = k - reach; i <= k + reach; i++) sum += line[i];
            return sum / (2 * reach + 1);
        }
    }

    /// <summary>Skjuter punkten till linjen. away pekar bort från vägen. Falskt där det inte finns någon linje i närheten.</summary>
    private bool ToLine(ref Vector2 q, out Vector2 away)
    {
        away = default;
        for (int step = 0; step < 6; step++)
        {
            float v = _field.Sample(q, Ground.Road);
            if (v < 0.03f) return false;
            const float h = 0.07f;
            var slope = new Vector2(_field.Sample(q + new Vector2(h, 0), Ground.Road) - _field.Sample(q - new Vector2(h, 0), Ground.Road),
                _field.Sample(q + new Vector2(0, h), Ground.Road) - _field.Sample(q - new Vector2(0, h), Ground.Road)) / (2 * h);
            float steep = slope.LengthSquared();
            if (steep < 0.02f) return false;
            away = -slope / Mathf.Sqrt(steep);
            if (Mathf.Abs(v - DitchAt) < 0.012f) return true;
            q += slope * Mathf.Clamp((DitchAt - v) / steep, -0.4f, 0.4f);
        }
        return false;
    }

    private bool IsDug(Vector2 q) =>
        q.X > 0 && q.Y > 0 && q.X < _map.Width && q.Y < _map.Height
        && _field.Sample(q, Ground.Path) < 0.30f && _field.Sample(q, Ground.Yard) < 0.12f && _field.Sample(q, Ground.Water) < 0.15f
        && _field.Sample(q, Ground.Bog) < 0.45f && _field.Sample(q, Ground.Field) < 0.08f && _field.Sample(q, Ground.Cliff) < 0.15f;

    // ---- Murarna ----

    /// <summary>Den gamla muren i brynet: någon har en gång hägnat in det som nu är äng. Där bruset är högt står den kvar.</summary>
    private void OldWall(TilePoint p, List<GroundItem> items)
    {
        if (_first.At(p) != Terrain.Forest) return;
        foreach (var (dx, dy) in Sides)
        {
            var q = new TilePoint(p.X + dx, p.Y + dy);
            if (!_map.Inside(q) || _first.At(q) is not (Terrain.Clearing or Terrain.Meadow) || !Empty(q)) continue;
            if (_field.Noise(new Vector2(p.X + 23.7f, p.Y + 5.1f), 27).Z < 0.535f) continue;
            // Strax utanför stammarna, där skogens målade kant går. Hörnen har rasat: en mur som följer rutnätet runt ett hörn ser ritad ut
            for (int i = 0; i < 2; i++)
            {
                int side = i * 2 - 1;
                var next = dx == 0 ? new TilePoint(p.X + side, p.Y) : new TilePoint(p.X, p.Y + side);
                if (_first.At(next) != Terrain.Forest || _first.At(next.X + dx, next.Y + dy) == Terrain.Forest) continue;
                float along = 0.25f + 0.5f * i;
                var at = new Vector2(p.X + (dx == 0 ? along : 0.5f + dx * 0.56f), p.Y + (dy == 0 ? along : 0.5f + dy * 0.56f));
                WallPiece(at, vertical: dx != 0, Ground.Forest, items, holes: 0.13f);
            }
        }
    }

    private static readonly (int, int)[] Sides = { (1, 0), (-1, 0), (0, 1), (0, -1) };

    /// <summary>
    /// En halv ruta mur. at är punkten i fältet (i rutor); muren slingrar sig som den målade kanten av slaget along, och vrids efter
    /// den. Den är låg: folk kliver över. Gränsen mellan två gårdar är grövre än den gamla muren i brynet (scale).
    /// </summary>
    public void WallPiece(Vector2 at, bool vertical, Ground along, List<GroundItem> items, float holes, float scale = 0.80f)
    {
        var step = vertical ? new Vector2(0, 0.25f) : new Vector2(0.25f, 0);
        Vector2 q = _field.Shown(at, along), a = _field.Shown(at - step, along), b = _field.Shown(at + step, along), way = b - a;
        if (q.X < 0.1f || q.Y < 0.1f || q.X > _map.Width - 0.1f || q.Y > _map.Height - 0.1f) return;
        var r = new TileRandom((int)(at.X * 4), (int)(at.Y * 4), 74 + TerrainProps.Salt);
        float pick = r.Next(), grass = r.Next();
        if (r.Chance(holes) || _field.Sample(q, Ground.Path) > 0.25f || _field.Sample(q, Ground.Road) > 0.12f || _field.Sample(q, Ground.Water) > 0.25f
            || _field.Sample(q, Ground.Bog) > 0.4f || _field.Sample(q, Ground.Yard) > 0.2f || _field.Sample(q, Ground.Field) > 0.1f || _field.Sample(q, Ground.Cliff) > 0.2f) return;
        // Sten på högkant tål bara en liten vridning; går muren mer på snedden tas den andra bilden
        bool up = Mathf.Abs(way.Y) > Mathf.Abs(way.X);
        float turn = up ? Mathf.Atan(-way.X / way.Y) : Mathf.Atan(way.Y / way.X), length = way.Length() / (0.5f);
        items.Add(new GroundItem(TerrainArt.Pick(up ? "murbit_v" : "murbit_h", pick), q * Tile + (up ? new Vector2(0, 34) : new Vector2(0, 8)), scale * Mathf.Clamp(length, 0.9f, 1.2f), 1, turn * 0.8f));
        if (grass < 0.5f) items.Add(new GroundItem(TerrainArt.Pick(grass < 0.14f ? "braken" : grass < 0.3f ? "hogt_gras" : "tuva", pick), q * Tile + new Vector2((pick - 0.5f) * 40, 14), 0.85f, 1));
    }

    // ---- Det som står ----

    /// <summary>Något som växer på rutan: bilden, foten i rutor, storleken och hur varm tonen är.</summary>
    private readonly record struct Grown(TerrainSprite Look, Vector2 At, float Scale, float Warmth);

    public void AddStanding(TilePoint p, List<Sprite2D> sprites)
    {
        if (!Empty(p)) return;
        if (IsOak(p)) sprites.Add(TerrainArt.Stand(TerrainArt.Get("ek_0"), OakFoot(p)));
        foreach (var g in Growing(p)) sprites.Add(TerrainArt.Stand(g.Look, g.At * Tile, g.Scale, Woods.Tone(TreeKind.Birch, g.Warmth)));
        if (_map.TerrainAt(p) == Terrain.Water) Reeds(p, sprites);
    }

    /// <summary>Buskarna, enarna och de små träden på rutan. Frågas två gånger, av det som står och av skuggan under det.</summary>
    private List<Grown> Growing(TilePoint p)
    {
        var all = new List<Grown>();
        if (NearOak(p, 1)) return all;
        var r = Random(p, 80);
        switch (_map.TerrainAt(p))
        {
            case Terrain.Forest:
                // Brynet: hassel, sälg och slån där skogen tar slut, på skogens egen ruta
                foreach (var (dx, dy) in Sides)
                {
                    bool here = r.Chance(0.36f);
                    float along = r.Range(0.1f, 0.9f), pick = r.Next(), scale = r.Range(0.62f, 0.95f), warmth = r.Next();
                    if (!here || !_map.Inside(new TilePoint(p.X + dx, p.Y + dy)) || _first.At(p.X + dx, p.Y + dy) is not (Terrain.Clearing or Terrain.Meadow or Terrain.Stony)) continue;
                    Add("buske", pick, new Vector2(p.X + (dx == 0 ? along : 0.5f + dx * 0.44f), p.Y + (dy == 0 ? along : 0.5f + dy * 0.44f)), scale, warmth);
                }
                break;
            case Terrain.Stony:
                if (r.Chance(0.24f)) Add("en", r.Next(), Spot(p, ref r), r.Range(0.65f, 1.0f), r.Next());
                break;
            case Terrain.Clearing:
                // Enbackar, men bara där ingen har sin tomt och marken ändå tar slut: mot berget, stenarna och kartans kant
                if (_map.OwnerAt(p) != GameMap.NoOwner) break;
                bool outer = p.X < 1 || p.Y < 1 || p.X >= _map.Width - 1 || p.Y >= _map.Height - 1;
                float juniper = _first.Near(p, 1, Terrain.Cliff) ? 0.22f : outer ? 0.13f : _first.Near(p, 1, Terrain.Stony) ? 0.09f : 0;
                if (r.Chance(juniper)) Add("en", r.Next(), At(p, ref r), r.Range(0.6f, 0.95f), r.Next());
                break;
            case Terrain.Bog:
                // Glasbjörk och martall: små, och glesa så att myren fortfarande är öppen
                if (r.Chance(0.10f)) Add(r.Chance(0.7f) ? "bjork_ung" : "bjork_full", r.Next(), At(p, ref r), r.Range(0.55f, 0.85f), r.Next());
                else if (r.Chance(0.06f)) Add("tall_ung", r.Next(), At(p, ref r), r.Range(0.7f, 1.0f), r.Next());
                break;
        }
        return all;

        void Add(string name, float pick, Vector2 at, float scale, float warmth)
        {
            if (Open(at)) all.Add(new Grown(TerrainArt.Pick(name, pick), at, scale, warmth));
        }
    }

    private void Reeds(TilePoint p, List<Sprite2D> sprites)
    {
        var r = Random(p, 82);
        for (int i = 0; i < 3; i++)
        {
            var q = new Vector2(p.X + r.Next(), p.Y + r.Next());
            float v = _field.Sample(q, Ground.Water), pick = r.Next(), scale = r.Range(0.70f, 1.0f);
            // Samma brus som vassen i TerrainProps, så att ruggarna växer ihop med den
            if (v is > 0.50f and < 0.72f && _field.Noise(q, 11).X > 0.53f && !HouseWithin(p, 3)) sprites.Add(TerrainArt.Stand(TerrainArt.Pick("vassrugg", pick), q * Tile, scale));
        }
    }

    /// <summary>Vid fiskeboden är vattnet öppet, så att den som fiskar syns.</summary>
    private bool HouseWithin(TilePoint p, int d)
    {
        for (int y = p.Y - d; y <= p.Y + d; y++)
        for (int x = p.X - d; x <= p.X + d; x++)
            if (new TilePoint(x, y) is var q && _map.Inside(q) && _map.OccupantAt(q) != 0) return true;
        return false;
    }

    // ---- Eken ----

    private bool IsOak(TilePoint p) => p == _oak.Value && _map.TerrainAt(p) is Terrain.Clearing or Terrain.Meadow or Terrain.Stony;
    private static Vector2 OakFoot(TilePoint p) => TileCenter(p) + new Vector2(0, 20);

    private bool NearOak(TilePoint p, int d) => _oak.Value is { } o && Mathf.Abs(o.X - p.X) <= d && Mathf.Abs(o.Y - p.Y) <= d;

    /// <summary>
    /// En gammal ek per karta, på den högsta kullen som ligger en bit från alla gårdar och från snåret: ett landmärke, där ingen bygger
    /// förrän hela kartan är full. Den syns långt, så det ska vara öppet omkring den.
    /// </summary>
    private TilePoint? OakSpot()
    {
        if (_first.Def is not { } def) return null;
        TilePoint? best = null;
        float most = float.MinValue;
        for (int y = 4; y < _map.Height - 3; y++)
        for (int x = 3; x < _map.Width - 3; x++)
        {
            var p = new TilePoint(x, y);
            if (_first.At(p) is not (Terrain.Clearing or Terrain.Meadow or Terrain.Stony)) continue;
            float home = float.MaxValue;
            foreach (var s in def.Starts) home = Mathf.Min(home, new Vector2(s.X + 1 - x, s.Y + 1 - y).Length());
            if (def.Thicket is { } t) home = Mathf.Min(home, new Vector2((t.X0 + t.X1) / 2f - x, (t.Y0 + t.Y1) / 2f - y).Length() + 3);
            if (home < 13 || _first.Near(p, 2, Terrain.Water) || _first.Near(p, 2, Terrain.Road) || _first.Near(p, 2, Terrain.Forest) || _first.Near(p, 1, Terrain.Bog)) continue;
            // Hur mycket högre det är här än fem rutor bort åt alla håll, och lite slump så att två lika kullar inte blir en jämn kamp.
            // Marken som den var före alla hus: annars kunde eken stå någon annanstans hos den som laddar matchen
            float rise = 0;
            foreach (var (dx, dy) in Sides) rise += Natural(p) - Natural(new TilePoint(Mathf.Clamp(x + dx * 5, 0, _map.Width - 1), Mathf.Clamp(y + dy * 5, 0, _map.Height - 1)));
            float score = rise + Natural(p) * 0.5f + Mathf.Min(home, 24) * 0.4f + Random(p, 81).Next() * 3;
            if (score > most) (most, best) = (score, p);
        }
        return best;

        // Som GameMap.HeightOf, fast innan någon grävde
        int Natural(TilePoint p) => (_map.NaturalHeightAt(p.X, p.Y) + _map.NaturalHeightAt(p.X + 1, p.Y) + _map.NaturalHeightAt(p.X, p.Y + 1) + _map.NaturalHeightAt(p.X + 1, p.Y + 1) + 2) / 4;
    }

    // ---- Platser ----

    private static Vector2 Spot(TilePoint p, ref TileRandom r) => new(p.X + r.Range(-0.08f, 1.08f), p.Y + r.Range(-0.08f, 1.08f));
    private static Vector2 At(TilePoint p, ref TileRandom r) => new(p.X + r.Range(0.15f, 0.85f), p.Y + r.Range(0.3f, 0.95f));

    private void Put(TilePoint p, ref TileRandom r, List<GroundItem> items, string name, float min, float max, int layer = 1)
    {
        var q = Spot(p, ref r);
        float pick = r.Next(), scale = r.Range(min, max);
        if (Open(q)) items.Add(new GroundItem(TerrainArt.Pick(name, pick), q * Tile, scale, layer));
    }

    /// <summary>Inte i vattnet, på stigen, vägen, åkern, berget eller gårdsplanen, och inte utanför kartan.</summary>
    private bool Open(Vector2 q) =>
        _field.Sample(q, Ground.Water) < 0.25f && _field.Sample(q, Ground.Path) < 0.40f && _field.Sample(q, Ground.Road) < 0.25f
        && _field.Sample(q, Ground.Field) < 0.12f && _field.Sample(q, Ground.Yard) < 0.25f && _field.Sample(q, Ground.Cliff) < 0.30f
        && q.X > 0 && q.Y > 0 && q.X < _map.Width && q.Y < _map.Height;
}
