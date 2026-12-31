using System;
using System.Collections.Generic;
using Godot;
using Hallonkriget.Game.Ui;
using Hallonkriget.Sim.Map;
using static Hallonkriget.Game.View.WorldView;

namespace Hallonkriget.Game.View;

/// <summary>
/// Kartans kant: gården ligger i en glänta, och runt om står skogen. Skogen börjar där kartan slutar, så att det syns vart man
/// kan gå, och längre ut tar målningen slut: först blir träden bara tusch, sedan är det tomt papper.
///
/// Inget träd här skymmer något på kartan. I norr står de bakom allt. I söder är varje träd så långt ut som det är högt, med
/// buskar och ungskog närmast, och åt sidorna en halv krona ut. Landsvägen går ut mellan träden, och bakom vatten och myr är
/// det öppet till andra stranden.
///
/// Träden är nät, ett per sexton rutor kant, i två lager: det bortre ritas före allt som står på kartan och det hitre efter.
/// </summary>
public sealed class ForestWall
{
    /// <summary>Så många rutor utanför kartan är marken målad, och så långt får kameran se.</summary>
    public const float Painted = 1.9f, Seen = 2.4f;

    /// <summary>Så många rutor ut står det sista trädet.</summary>
    private const int Depth = 4;
    private const int Along = 16;

    private readonly GameMap _map;
    private readonly MarkField _field;
    private readonly FirstMap _first;
    private readonly Woods _woods;
    private readonly Node2D _behind = new() { Name = "Skogen_bortom" }, _before = new() { Name = "Skogen_framfor" };
    private readonly ShaderMaterial _trees = new() { Shader = Pictures.Shader("skogsvagg") };
    private readonly ShaderMaterial _low = new() { Shader = Pictures.Shader("markvaxt") };

    private readonly record struct Tree(TerrainSprite Look, Vector2 Foot, float Scale, float Bare, float Warmth, float Shown);

    /// <summary>Lägger skogen kring _objects_ i världen: det bortre strax före, det hitre strax efter.</summary>
    public ForestWall(GameMap map, MarkField field, FirstMap first, Woods woods, Node2D objects)
    {
        (_map, _field, _first, _woods) = (map, field, first, woods);
        objects.AddSibling(_before);
        objects.GetParent().AddChild(_behind);
        objects.GetParent().MoveChild(_behind, objects.GetIndex());
    }

    private readonly SortedDictionary<(bool Before, int X, int Y), (List<Tree> Trees, List<GroundItem> Low)> _pieces = new();

    /// <summary>Bestämmer vad som växer var. Rör inga noder och frågar inte efter höjden, så det går på vilken tråd som helst.</summary>
    public void Plan()
    {
        for (int y = -Depth; y < _map.Height + Depth; y++)
        for (int x = -Depth; x < _map.Width + Depth; x++)
        {
            if (x >= 0 && y >= 0 && x < _map.Width && y < _map.Height) continue;
            var key = (y >= 0, Mathf.FloorToInt((float)x / Along), y < 0 ? 0 : y >= _map.Height ? 1000 : Mathf.FloorToInt((float)y / Along));
            if (!_pieces.TryGetValue(key, out var piece)) _pieces[key] = piece = (new List<Tree>(), new List<GroundItem>());
            Plant(new TilePoint(x, y), piece.Trees, piece.Low);
        }
    }

    /// <summary>Ställer dit det som Plan bestämde, på markens höjd.</summary>
    public void Stand()
    {
        foreach (var (key, (standing, low)) in _pieces)
        {
            var layer = key.Before ? _before : _behind;
            if (low.Count > 0) layer.AddChild(WeightTrials.AsPlant(LowMesh(low)));
            if (standing.Count > 0) layer.AddChild(WeightTrials.AsPlant(TreeMesh(standing)));
        }
        _pieces.Clear();
    }

    // ---- Vad som växer på en ruta utanför kartan ----

    private void Plant(TilePoint p, List<Tree> trees, List<GroundItem> low)
    {
        var r = new TileRandom(p.X + 512, p.Y + 512, 90 + TerrainProps.Salt);
        for (int i = 0; i < 4; i++)
        {
            var at = new Vector2(p.X + (i % 2 + r.Range(0.1f, 0.9f)) / 2, p.Y + (i / 2 + r.Range(0.1f, 0.9f)) / 2);
            float pick = r.Next(), size = r.Next(), warmth = r.Next(), thin = r.Next(), kindPick = r.Next();
            float side = Mathf.Max(-at.X, at.X - _map.Width), north = -at.Y, south = at.Y - _map.Height;
            float d = Mathf.Max(side, Mathf.Max(north, south));
            // Kanten är ojämn: skogen når längre ut här och där
            float far = d + (_field.Noise(at, 7).X - 0.5f) * 1.5f;
            float shown = 1 - Mathf.SmoothStep(3.0f, 3.9f, far), bare = Mathf.SmoothStep(1.7f, 2.7f, far + (thin - 0.5f) * 0.5f);
            if (shown <= 0.02f) continue;
            var edge = _first.At(Mathf.FloorToInt(at.X), Mathf.FloorToInt(at.Y));
            // Vatten och väg fortsätter ut; träden står på var sin sida, och på andra stranden
            if (Beside(at, Terrain.Road, 0.9f) || (Beside(at, Terrain.Water, 0.7f) && d < 2.5f)) continue;
            bool bog = edge == Terrain.Bog, forest = edge == Terrain.Forest;
            if (bog && thin < 0.72f) continue;
            if (thin > 0.86f && d > 1) continue;
            var kind = _woods.KindAt(at, pick, kindPick, d < 1.6f);
            if (bog && kind is TreeKind.Aspen or TreeKind.Rowan) kind = TreeKind.Birch;
            // Närmast kartan buskar, sedan ungskog, och de stora när de inte längre når in över den
            float scale = 0.86f + size * 0.26f;
            var look = Woods.Picture(kind, TreeStage.Grown, size);
            if (!Clear(look, scale) || (d < 0.9f && thin < 0.5f && !forest))
            {
                look = Woods.Picture(kind, TreeStage.Young, size);
                if (!Clear(look, scale)) (look, scale) = (TerrainArt.Pick(edge is Terrain.Stony or Terrain.Cliff ? "en" : "buske", kindPick), 0.55f + size * 0.35f);
                if (!Clear(look, scale)) continue;
            }
            trees.Add(new Tree(look, at * Tile, scale, bare, warmth * 0.6f + _field.Noise(at, 9).Y * 0.4f, shown));
            if (bare < 0.6f) low.Add(new GroundItem(TerrainArt.Get("skugga_0"), at * Tile + new Vector2(2, 1) * scale, Mathf.Clamp(look.Size.X * scale / 130, 0.3f, 0.8f), 0));
            if (d < 1.9f && !bog) low.Add(new GroundItem(TerrainArt.Pick(thin < 0.3f ? "blabar" : thin < 0.55f ? "braken" : "ris", pick), at * Tile + new Vector2((size - 0.5f) * 70, 20), 0.8f + 0.3f * warmth, 1));

            bool Clear(TerrainSprite s, float by)
            {
                float half = s.Size.X * by * 0.42f / Tile, tall = s.Size.Y * by / Tile;
                return north > 0.12f || side > (forest ? 0.12f : half) || south > (forest ? tall * 0.7f : tall + 0.05f);
            }
        }
        // En gammal mur i gränsen här och där, som i brynen på kartan
        if (p.X < -1 || p.Y < -1 || p.X > _map.Width || p.Y > _map.Height) return;
        if (_first.At(p) is not (Terrain.Clearing or Terrain.Meadow or Terrain.Forest) || _field.Noise(new Vector2(p.X + 23.7f, p.Y + 5.1f), 27).Z < 0.50f) return;
        bool vertical = p.X < 0 || p.X >= _map.Width;
        if (vertical && (p.Y < 0 || p.Y >= _map.Height)) return;
        for (int i = 0; i < 2; i++)
        {
            if (r.Chance(0.12f)) continue;
            float along = 0.25f + 0.5f * i, sway = (_field.Noise(new Vector2(p.X, p.Y) + Vector2.One * along, 5).X - 0.5f) * 0.4f;
            var at = vertical ? new Vector2(p.X < 0 ? -0.26f + sway : _map.Width + 0.26f + sway, p.Y + along) : new Vector2(p.X + along, p.Y < 0 ? -0.22f + sway : _map.Height + 0.30f + sway);
            low.Add(new GroundItem(TerrainArt.Pick(vertical ? "murbit_v" : "murbit_h", r.Next()), at * Tile + (vertical ? new Vector2(0, 34) : new Vector2(0, 8)), 0.8f, 1));
        }
    }

    /// <summary>Slutar kartan i den terrängen här, eller strax bredvid?</summary>
    private bool Beside(Vector2 at, Terrain kind, float reach)
    {
        for (int y = Mathf.FloorToInt(at.Y - reach); y <= Mathf.FloorToInt(at.Y + reach); y++)
        for (int x = Mathf.FloorToInt(at.X - reach); x <= Mathf.FloorToInt(at.X + reach); x++)
            if (_first.At(x, y) == kind) return true;
        return false;
    }

    // ---- Näten ----

    private MeshInstance2D TreeMesh(List<Tree> trees)
    {
        trees.Sort((a, b) => a.Foot.Y != b.Foot.Y ? a.Foot.Y.CompareTo(b.Foot.Y) : a.Foot.X.CompareTo(b.Foot.X));
        var quads = new Quads(trees.Count);
        foreach (var t in trees)
        {
            var foot = Lay.Point(t.Foot);
            float up = t.Look.Foot.Y * t.Scale, under = (t.Look.Size.Y - t.Look.Foot.Y) * t.Scale;
            var top = new Color(Mathf.Min(up / 256, 1), t.Bare, t.Warmth, t.Shown);
            quads.Add(t.Look, foot - t.Look.Foot * t.Scale, t.Scale, top, top with { R = 0 }, tree: true);
        }
        return quads.ToMesh(trees[0].Look.Texture, _trees);
    }

    private MeshInstance2D LowMesh(List<GroundItem> items)
    {
        items.Sort((a, b) => a.Layer != b.Layer ? a.Layer - b.Layer : a.Position.Y != b.Position.Y ? a.Position.Y.CompareTo(b.Position.Y) : a.Position.X.CompareTo(b.Position.X));
        var quads = new Quads(items.Count);
        foreach (var i in items)
        {
            // Grönt är lyftet, som i markens bitar (GroundView)
            var low = new Color(0, Lay.Height(i.Position) / 255, 0);
            quads.Add(i.Sprite, Lay.Point(i.Position) - i.Sprite.Foot * i.Scale, i.Scale, low with { R = i.Sprite.Bend * Mathf.Min(1, i.Sprite.Size.Y * i.Scale / 40) }, low);
        }
        return quads.ToMesh(items[0].Sprite.Texture, _low);
    }

    /// <summary>Ett nät av fyrkanter ur samma ark.</summary>
    private sealed class Quads
    {
        private readonly Vector2[] _at, _uv;
        private readonly Color[] _colors;

        /// <summary>Var hörnen sitter i trädet, för vinden (skogsvagg.gdshader). Bara träden har det.</summary>
        private readonly float[] _within;
        private bool _trees;
        private readonly int[] _indices;
        private int _n;

        public Quads(int count) => (_at, _uv, _colors, _within, _indices) = (new Vector2[count * 4], new Vector2[count * 4], new Color[count * 4], new float[count * 16], new int[count * 6]);

        public void Add(TerrainSprite s, Vector2 corner, float scale, Color top, Color low, bool tree = false)
        {
            int v = _n * 4, t = _n++ * 6;
            var size = s.Size * scale;
            var uv = new Rect2(s.Region.Position / s.Sheet, s.Region.Size / s.Sheet);
            (_at[v], _at[v + 1], _at[v + 2], _at[v + 3]) = (corner, corner + new Vector2(size.X, 0), corner + size, corner + new Vector2(0, size.Y));
            (_uv[v], _uv[v + 1], _uv[v + 2], _uv[v + 3]) = (uv.Position, uv.Position + new Vector2(uv.Size.X, 0), uv.End, uv.Position + new Vector2(0, uv.Size.Y));
            (_colors[v], _colors[v + 1], _colors[v + 2], _colors[v + 3]) = (top, top, low, low);
            if (_trees = tree)
                for (int c = 0; c < 4; c++)
                {
                    var at = (new Vector2(c is 1 or 2 ? s.Size.X : 0, c >= 2 ? s.Size.Y : 0) - s.Foot) * 2;
                    (_within[v * 4 + c * 4], _within[v * 4 + c * 4 + 1], _within[v * 4 + c * 4 + 2], _within[v * 4 + c * 4 + 3]) = (at.X, -at.Y, scale / 2, Wind.IsConifer(s.Name) ? 1 : 0);
                }
            (_indices[t], _indices[t + 1], _indices[t + 2], _indices[t + 3], _indices[t + 4], _indices[t + 5]) = (v, v + 1, v + 2, v, v + 2, v + 3);
        }

        public MeshInstance2D ToMesh(Texture2D texture, Material material)
        {
            var arrays = new Godot.Collections.Array();
            arrays.Resize((int)Mesh.ArrayType.Max);
            arrays[(int)Mesh.ArrayType.Vertex] = _at;
            arrays[(int)Mesh.ArrayType.TexUV] = _uv;
            arrays[(int)Mesh.ArrayType.Color] = _colors;
            arrays[(int)Mesh.ArrayType.Index] = _indices;
            var mesh = new ArrayMesh();
            if (_trees) arrays[(int)Mesh.ArrayType.Custom0] = _within;
            mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays, null, null, _trees ? (Mesh.ArrayFormat)((long)Mesh.ArrayCustomFormat.RgbaFloat << (int)Mesh.ArrayFormat.FormatCustom0Shift) : 0);
            return new MeshInstance2D { Mesh = mesh, Texture = texture, Material = material };
        }
    }
}
