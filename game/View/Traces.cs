using System;
using System.Collections.Generic;
using Godot;
using Hallonkriget.Game.Net;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Map;
using static Hallonkriget.Game.View.WorldView;

namespace Hallonkriget.Game.View;

/// <summary>
/// Spår efter det som har hänt: gräset ligger ner där en armé har gått och där det var slagsmål, och traktorn och mejeribilen
/// lämnar hjulspår. Allt bleknar med tiden.
///
/// Spåren räknas ur simuleringens steg, inte ur vad kameran såg, så de ligger på samma ställen hos alla. En ensam man syns knappt,
/// trettio man i rad gör en bred gata. Den som laddar en sparad match börjar med rent gräs: spåren sparas inte.
///
/// Marken är delad i bitar om åtta rutor. En bit ritas om bara när något i den har ändrats, och den som är tom ritas inte alls.
/// </summary>
public partial class Traces : Node2D, Lay.IDrawsWholeMap
{
    private const int Chunk = 8, Cells = 2, Second = GameState.TicksPerSecond;

    /// <summary>Så länge ligger gräset som har trampats av många, och hjulspåren, i tick.</summary>
    private const int GrassLife = 260 * Second, TrackLife = 170 * Second;

    /// <summary>Så mycket av gräset ett steg trycker ner, och en strid på fläcken i varje tick.</summary>
    private const float Step = 0.17f, Struggle = 0.012f;

    private const float PieceLength = 32;

    private readonly IMatch _match;
    private readonly MarkField _field;
    private readonly Patch?[] _patches;
    private readonly int _wide;
    private readonly Dictionary<int, TilePoint> _at = new();
    private readonly Dictionary<int, TilePoint> _before = new();

    public Traces(IMatch match, MarkField field)
    {
        (_match, _field) = (match, field);
        Name = "Spar_efter";
        Material = new ShaderMaterial { Shader = GD.Load<Shader>("res://Shaders/spar.gdshader") };
        var map = match.State.Map;
        _wide = (map.Width + Chunk - 1) / Chunk;
        _patches = new Patch?[_wide * ((map.Height + Chunk - 1) / Chunk)];
    }

    private GameState State => _match.State;

    /// <summary>De tunga ekipagen på hjul: halva spårvidden och hur breda däcken är. En cykel gör ett enda spår.</summary>
    private static (float Half, bool Narrow)? Wheels(string unit) => unit switch
    {
        "traktorn" or "angpiskan" => (14, false),
        "vedkatapulten" or "hoskrindan" => (13, true),
        "cykelkaren" => (0, true),
        _ => null,
    };

    public void Tick()
    {
        int now = State.TickCount;
        foreach (var p in State.People)
        {
            if (p.Unit < 0 || p.Inside) continue;
            if (p.CombatTicks > 0 && (now + p.Id) % 6 == 0)
            {
                var r = new TileRandom(p.Id, now, 120 + TerrainProps.Salt);
                Tread(TileCenter(p.Tile) + new Vector2(r.Range(-50, 50), r.Range(-40, 40)), Vector2.Right.Rotated(r.Range(-1.4f, 1.4f)), Struggle * 6, now);
            }
            if (!_at.TryGetValue(p.Id, out var last))
            {
                _at[p.Id] = p.Tile;
                continue;
            }
            if (last == p.Tile) continue;
            _at[p.Id] = p.Tile;
            bool step = Math.Abs(last.X - p.Tile.X) <= 1 && Math.Abs(last.Y - p.Tile.Y) <= 1;
            if (Wheels(State.Data.Units[p.Unit].Id) is { } wheels)
            {
                if (step && _before.TryGetValue(p.Id, out var first)) Roll(first, last, p.Tile, wheels.Half, wheels.Narrow, now);
                if (step) _before[p.Id] = last;
                else _before.Remove(p.Id);
                continue;
            }
            if (!step) continue;
            // Alla går inte i samma fotspår
            var lane = new Vector2(p.Id * 7 % 11 - 5, p.Id * 5 % 9 - 4) * 6;
            var (from, to) = (TileCenter(last) + lane, TileCenter(p.Tile) + lane);
            Tread(from.Lerp(to, 0.5f), to - from, Step, now);
            Tread(to, to - from, Step, now);
        }
        // En bit i taget bleknar: en gång i sekunden räcker, och de turas om
        for (int i = now % Second; i < _patches.Length; i += Second)
            if (_patches[i] is { } patch && patch.Fade(now)) _patches[i] = null;
    }

    // ---- Gräset ----

    private void Tread(Vector2 at, Vector2 way, float strength, int now)
    {
        int cx = Mathf.FloorToInt(at.X / Tile * Cells), cy = Mathf.FloorToInt(at.Y / Tile * Cells);
        if (PatchAt(at) is { } patch) patch.Tread(cx, cy, way.Normalized(), strength, now);
    }

    /// <summary>Ligger gräset fritt här? Stigar, åkrar och tomter har sin egen yta.</summary>
    private bool IsGrass(Vector2 at)
    {
        var p = TileAt(at);
        var map = State.Map;
        return map.Inside(p) && map.TerrainAt(p) is Terrain.Clearing or Terrain.Meadow && !map.IsTrodden(p) && map.OccupantAt(p) == 0;
    }

    // ---- Hjulen ----

    /// <summary>Kurvan genom corner, från halvvägs till den till halvvägs därifrån. Den läggs när ekipaget har kört förbi.</summary>
    private void Roll(TilePoint first, TilePoint corner, TilePoint next, float half, bool narrow, int now)
    {
        var (a, c, b) = (TileCenter(first), TileCenter(corner), TileCenter(next));
        var (from, to) = ((a + c) / 2, (c + b) / 2);
        int pieces = Mathf.Max(2, Mathf.RoundToInt((from.DistanceTo(c) + c.DistanceTo(to)) / PieceLength));
        var last = from;
        for (int i = 1; i <= pieces; i++)
        {
            float t = (float)i / pieces;
            var at = from.Lerp(c, t).Lerp(c.Lerp(to, t), t);
            Roll(last, at, half, narrow, now);
            last = at;
        }
    }

    /// <summary>Ett kort stycke hjulspår, två hjul brett (ett om half är noll).</summary>
    public void Roll(Vector2 from, Vector2 to, float half, bool narrow) => Roll(from, to, half, narrow, State.TickCount);

    private void Roll(Vector2 from, Vector2 to, float half, bool narrow, int now)
    {
        var way = to - from;
        // Marken ses snett uppifrån: på tvären är spåren närmare varandra i höjdled
        var side = new Vector2(-way.Y, way.X * 0.6f).Normalized() * half;
        if (PatchAt((from + to) / 2) is not { } patch) return;
        patch.Roll(from + side, to + side, narrow, now);
        if (half > 0) patch.Roll(from - side, to - side, narrow, now);
    }

    /// <summary>Den bit där det är mest nedtrampat, eller där flest hjul har rullat, och hur mycket. För den som ska granska spåren (Viltprov).</summary>
    public (Vector2 At, float Much) Busiest(bool wheels)
    {
        (Vector2, float) most = (Vector2.Zero, 0);
        for (int i = 0; i < _patches.Length; i++)
            if (_patches[i]?.Weigh(wheels, State.TickCount) is { } w && w.Much > most.Item2) most = w;
        return most;
    }

    private Patch? PatchAt(Vector2 at)
    {
        var p = TileAt(at);
        if (!State.Map.Inside(p)) return null;
        ref var patch = ref _patches[p.Y / Chunk * _wide + p.X / Chunk];
        if (patch is null) AddChild(patch = new Patch(this));
        return patch;
    }

    /// <summary>En bit av marken med sina spår. Ligger i ett enda ark, så biten är ett ritanrop.</summary>
    private sealed partial class Patch : Node2D
    {
        private const int MostPieces = 700;

        private sealed class Grass
        {
            public int X, Y, Touched;
            public float Strength;
            public Vector2 Way;

            /// <summary>Gräset reser sig i jämn takt.</summary>
            public float Now(int now) => Strength - (float)(now - Touched) / GrassLife;
        }

        private readonly record struct Piece(Vector2 From, Vector2 To, bool Narrow, int Born);

        private readonly Traces _all;
        private readonly List<Grass> _grass = new();
        private readonly Dictionary<(int, int), Grass> _cells = new();
        private readonly List<Piece> _pieces = new();

        public Patch(Traces all)
        {
            _all = all;
            UseParentMaterial = true;
            TextureFilter = TextureFilterEnum.LinearWithMipmaps;
        }

        public void Tread(int x, int y, Vector2 way, float strength, int now)
        {
            if (!_cells.TryGetValue((x, y), out var g)) _grass.Add(_cells[(x, y)] = g = new Grass { X = x, Y = y, Touched = now, Way = way });
            g.Strength = Mathf.Min(1, Mathf.Max(0, g.Now(now)) + strength);
            g.Touched = now;
            // Strån har ingen framsida: den som går tillbaka samma väg trycker ner dem åt samma håll som förut
            if (g.Way.Dot(way) < 0) way = -way;
            g.Way = g.Way.Lerp(way, 0.3f).Normalized();
        }

        public void Roll(Vector2 from, Vector2 to, bool narrow, int now)
        {
            if (_pieces.Count >= MostPieces) _pieces.RemoveAt(0);
            _pieces.Add(new Piece(from, to, narrow, now));
        }

        public (Vector2 At, float Much) Weigh(bool wheels, int now)
        {
            var (sum, much) = (Vector2.Zero, 0f);
            if (wheels)
                foreach (var p in _pieces) (sum, much) = (sum + p.To, much + 1);
            else
                foreach (var g in _grass)
                    if (g.Now(now) is > 0 and var w) (sum, much) = (sum + new Vector2(g.X + 0.5f, g.Y + 0.5f) * (Tile / (float)Cells) * w, much + w);
            return (much > 0 ? sum / much : Vector2.Zero, much);
        }

        /// <summary>Tar bort det som är borta och ritar om resten. Sant när biten är tom och själv har försvunnit.</summary>
        public bool Fade(int now)
        {
            for (int i = _grass.Count - 1; i >= 0; i--)
            {
                if (_grass[i].Now(now) > 0.02f) continue;
                _cells.Remove((_grass[i].X, _grass[i].Y));
                _grass.RemoveAt(i);
            }
            _pieces.RemoveAll(p => now - p.Born >= TrackLife);
            QueueRedraw();
            if (_grass.Count > 0 || _pieces.Count > 0) return false;
            QueueFree();
            return true;
        }

        public override void _Draw()
        {
            int now = _all.State.TickCount;
            foreach (var g in _grass)
            {
                float left = g.Now(now);
                if (left < 0.05f) continue;
                var r = new TileRandom(g.X, g.Y, 121 + TerrainProps.Salt);
                var at = new Vector2((g.X + 0.5f + r.Range(-0.2f, 0.2f)) * Tile / Cells, (g.Y + 0.5f + r.Range(-0.2f, 0.2f)) * Tile / Cells);
                if (!_all.IsGrass(at) || _all._field.Sample(at / Tile, Ground.Path) > 0.35f) continue;
                var s = TerrainArt.Pick("trampat", r.Next());
                float turn = g.Way.Angle() + r.Range(-0.2f, 0.2f);
                // Marken ses snett uppifrån: fläcken är lägre än den är bred, hur den än är vriden
                var lay = new Transform2D(0, new Vector2(1, 0.72f), 0, Lay.Point(at)) * new Transform2D(turn, Vector2.One * r.Range(0.9f, 1.2f), 0, Vector2.Zero);
                Put(s, lay, Lay.Height(at), Mathf.Min(0.92f, Mathf.Sqrt(left)));
            }
            var map = _all.State.Map;
            foreach (var p in _pieces)
            {
                var middle = (p.From + p.To) / 2;
                var tile = TileAt(middle);
                // Landsvägen fortsätter ut ur kartan, och bilen med den: det ena hjulet kan gå utanför kanten
                bool outside = !map.Inside(tile);
                if (!outside && map.OccupantAt(tile) != 0) continue;
                var (from, to) = (Lay.Point(p.From), Lay.Point(p.To));
                var way = to - from;
                float left = 1 - (float)(now - p.Born) / TrackLife;
                // På en stig eller landsvägen är marken redan hård
                bool hard = outside || map.IsTrodden(tile) || map.TerrainAt(tile) == Terrain.Road;
                int pick = (int)Mathf.PosMod(middle.X * 0.37f + middle.Y * 0.61f, 3);
                Put(TerrainArt.Get((p.Narrow ? "dack_smal_" : "dack_") + pick), new Transform2D(way.Angle(), new Vector2(way.Length() / PieceLength, 1), 0, (from + to) / 2), Lay.Height(middle), Mathf.Sqrt(Mathf.Max(0, left)) * (hard ? 0.55f : 0.9f));
            }
        }

        /// <summary>lift är hur högt marken ligger där, så att skuggaren hittar rätt på ljuskartan.</summary>
        private void Put(TerrainSprite s, Transform2D at, float lift, float alpha)
        {
            DrawSetTransformMatrix(at);
            DrawTextureRectRegion(s.Texture, new Rect2(-s.Foot, s.Size), s.Region, new Color(0, lift / 255, 0, alpha));
        }
    }
}
