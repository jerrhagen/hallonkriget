using System;
using System.Collections.Generic;
using Godot;
using Hallonkriget.Sim.Map;

namespace Hallonkriget.Game.View;

/// <summary>
/// Sluttningens form på nära håll. I öppen äng är en backe annars bara en toning, och det som står på den ser ut
/// att stå på plan mark. En tecknare hade gett den form med några tuschstreck, och det är vad det här är: korta,
/// tunna streck som följer höjdkurvan, med ett par små hack nedför backen under sig. Brantare mark får fler och
/// mörkare streck, plan mark inga.
///
/// Strecken ligger på gräset, under allt som står, och bara på gläntan och ängen där inget är byggt eller trampat.
/// De räknas ur kartans höjder och rutans egen slump, så samma karta ger samma streck, och de ritas om bara där
/// marken eller det som står på den har ändrats (bitar om sex gånger sex rutor, ett nät per bit). På långt håll
/// tonas de bort: där säger laveringen redan allt, och strecken hade bara blivit grus.
///
/// Noden ritar hela kartan själv, så Relief följer den inte: varje punkt lyfts med Lay.Point när nätet byggs.
/// </summary>
public partial class SlopeMarks : Node2D, Lay.IDrawsWholeMap
{
    private const float T = WorldView.Tile;
    private const int Bit = 6;

    /// <summary>Flackare än så här (i steg mellan rutans högsta och lägsta hörn) ritas ingenting.</summary>
    private const int Gentlest = 3;

    /// <summary>Strecken syns fullt från den här zoomen och inte alls under den andra.</summary>
    private const float FullFrom = 0.85f, GoneBelow = 0.5f;

    private static readonly Color Ink = new(0.17f, 0.13f, 0.10f);

    private readonly GameMap _map;
    private readonly int _cols, _rows;
    private readonly MeshInstance2D?[] _bits;
    private readonly HashSet<int> _stale = new();

    /// <summary>Bitarna som väntar när kartan är ny: de som syns räknas först (Show), resten några i taget (Fill).</summary>
    private readonly bool[] _later;
    private int _left, _next;
    private readonly List<Vector2> _points = new();
    private readonly List<Color> _colors = new();
    private readonly List<int> _corners = new();
    private readonly Vector2[] _line = new Vector2[8];

    public SlopeMarks(GameMap map)
    {
        Name = "Backstreck";
        _map = map;
        _cols = (map.Width + Bit - 1) / Bit;
        _rows = (map.Height + Bit - 1) / Bit;
        _bits = new MeshInstance2D?[_cols * _rows];
        _later = new bool[_bits.Length];
    }

    /// <summary>Tonar bort strecken på långt håll, och räknar de som syns och fortfarande väntar. area är det som syns, i världens mått.</summary>
    public void Show(float zoom, Rect2 area)
    {
        float alpha = Mathf.SmoothStep(GoneBelow, FullFrom, zoom);
        Visible = alpha > 0.01f;
        Modulate = new Color(1, 1, 1, alpha);
        if (!Visible || _left == 0) return;
        // Strecken i en bits kant går en bit utanför den.
        var near = area.Grow(T);
        const float size = Bit * T;
        for (int i = 0; i < _later.Length; i++)
            if (_later[i] && near.Intersects(new Rect2(i % _cols * size, i / _cols * size, size, size))) Build(i);
    }

    /// <summary>Räknar ett par av bitarna som väntar.</summary>
    public void Fill()
    {
        for (int built = 0; _left > 0 && built < 2; _next = (_next + 1) % _later.Length)
            if (_later[_next])
            {
                Build(_next);
                built++;
            }
    }

    /// <summary>Ritar om bitarna kring rutorna som har ändrats: marken, eller det som står på den. Är de många får de vänta.</summary>
    public void Rebuild(IReadOnlyCollection<TilePoint> changed)
    {
        _stale.Clear();
        foreach (var p in changed)
        for (int dy = -1; dy <= 1; dy++)
        for (int dx = -1; dx <= 1; dx++)
        {
            int x = p.X + dx, y = p.Y + dy;
            if (x >= 0 && y >= 0 && x < _map.Width && y < _map.Height) _stale.Add(y / Bit * _cols + x / Bit);
        }
        foreach (int bit in _stale)
        {
            if (_stale.Count <= 32) Build(bit);
            else if (!_later[bit])
            {
                _later[bit] = true;
                _left++;
            }
        }
    }

    private void Build(int bit)
    {
        if (_later[bit])
        {
            _later[bit] = false;
            _left--;
        }
        _points.Clear();
        _colors.Clear();
        _corners.Clear();
        int x0 = bit % _cols * Bit, y0 = bit / _cols * Bit;
        for (int y = y0; y < y0 + Bit && y < _map.Height; y++)
        for (int x = x0; x < x0 + Bit && x < _map.Width; x++)
            Tile(new TilePoint(x, y));

        if (_points.Count == 0)
        {
            _bits[bit]?.QueueFree();
            _bits[bit] = null;
            return;
        }
        var arrays = new Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = _points.ToArray();
        arrays[(int)Mesh.ArrayType.Color] = _colors.ToArray();
        arrays[(int)Mesh.ArrayType.Index] = _corners.ToArray();
        var mesh = new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
        if (_bits[bit] is null) AddChild(_bits[bit] = new MeshInstance2D { Name = $"Bit_{x0}_{y0}" });
        _bits[bit]!.Mesh = mesh;
    }

    /// <summary>Är rutan öppet gräs, där en tecknare hade satt sina streck?</summary>
    private bool IsOpen(TilePoint p) =>
        _map.Inside(p) && _map.TerrainAt(p) is Terrain.Clearing or Terrain.Meadow && _map.OccupantAt(p) == 0 && _map.PathAt(p) == PathState.None;

    private void Tile(TilePoint p)
    {
        if (!IsOpen(p)) return;
        int slope = _map.SlopeAt(p);
        if (slope < Gentlest) return;
        var r = new TileRandom(p.X, p.Y, 977 + TerrainProps.Salt);
        int strokes = Mathf.Min(3, 1 + (slope - Gentlest) / 3);
        float strength = Mathf.Clamp(0.17f + slope * 0.02f, 0.2f, 0.44f);
        for (int s = 0; s < strokes; s++)
        {
            var at = new Vector2(p.X + r.Range(0.08f, 0.92f), p.Y + r.Range(0.08f, 0.92f));
            float length = r.Range(40, 74), width = r.Range(1.0f, 1.7f), alpha = strength * r.Range(0.75f, 1.1f);
            bool leftward = r.Chance(0.5f);
            Stroke(at, length, width, alpha, leftward, ref r);
        }
    }

    /// <summary>
    /// Ett streck längs höjdkurvan från at (i rutor), length världspixlar långt, och ett par hack nedför backen.
    /// Strecket följer marken steg för steg, så att det böjer sig runt en kulle.
    /// </summary>
    private void Stroke(Vector2 at, float length, float width, float alpha, bool leftward, ref TileRandom r)
    {
        const int steps = 6;
        float step = length / steps / T;
        int n = 0;
        var here = at;
        Span<Vector2> ground = stackalloc Vector2[steps + 1];
        Span<Vector2> fall = stackalloc Vector2[steps + 1];
        for (int i = 0; i <= steps; i++)
        {
            var g = Gradient(here);
            if (g.LengthSquared() < 1.2f * 1.2f || !IsOpen(new TilePoint(Mathf.FloorToInt(here.X), Mathf.FloorToInt(here.Y)))) break;
            var down = -g.Normalized();
            ground[n] = here;
            fall[n] = down;
            // Handen darrar lite, mest mitt på strecket.
            _line[n] = Lay.Point(here * T) + (i is 0 or steps ? Vector2.Zero : new Vector2(r.Range(-1.3f, 1.3f), r.Range(-1.3f, 1.3f)));
            n++;
            // Längs höjdkurvan: vinkelrätt mot lutningen.
            var along = new Vector2(-down.Y, down.X) * (leftward ? -1 : 1);
            here += along * step;
        }
        if (n < 3) return;

        var ink = Ink;
        int first = _points.Count;
        for (int i = 0; i < n; i++)
        {
            var dir = (_line[Mathf.Min(i + 1, n - 1)] - _line[Mathf.Max(i - 1, 0)]).Normalized();
            var side = new Vector2(-dir.Y, dir.X);
            // Pennan trycker hårdast på mitten.
            float t = i / (float)(n - 1), press = Mathf.Sin(t * Mathf.Pi);
            float half = width * (0.25f + 0.75f * press) * 0.5f;
            _points.Add(_line[i] + side * half);
            _points.Add(_line[i] - side * half);
            ink.A = alpha * (0.35f + 0.65f * press);
            _colors.Add(ink);
            _colors.Add(ink);
            if (i == 0) continue;
            int a = first + (i - 1) * 2;
            _corners.Add(a); _corners.Add(a + 1); _corners.Add(a + 2);
            _corners.Add(a + 1); _corners.Add(a + 3); _corners.Add(a + 2);
        }

        // Hacken: korta drag nedför backen från streckets inre, som skuggan under en tuva.
        for (int i = 1; i < n - 1; i++)
        {
            if (!r.Chance(0.7f)) continue;
            float reach = r.Range(9, 17);
            var foot = Lay.Point((ground[i] + fall[i] * (reach / T)) * T);
            var top = _line[i];
            var dir = foot - top;
            if (dir.LengthSquared() < 4) continue;
            var side = new Vector2(-dir.Y, dir.X).Normalized() * (width * 0.42f);
            int a = _points.Count;
            _points.Add(top + side);
            _points.Add(top - side);
            _points.Add(foot);
            ink.A = alpha * 0.8f;
            _colors.Add(ink);
            _colors.Add(ink);
            ink.A = alpha * 0.25f;
            _colors.Add(ink);
            _corners.Add(a); _corners.Add(a + 1); _corners.Add(a + 2);
        }
    }

    /// <summary>Markens lutning i punkten (i rutor): så många steg stiger den per ruta åt öster och åt söder.</summary>
    private Vector2 Gradient(Vector2 at)
    {
        int x = Mathf.Clamp(Mathf.FloorToInt(at.X), 0, _map.Width - 1), y = Mathf.Clamp(Mathf.FloorToInt(at.Y), 0, _map.Height - 1);
        float u = Mathf.Clamp(at.X - x, 0, 1), v = Mathf.Clamp(at.Y - y, 0, 1);
        float a = _map.HeightAt(x, y), b = _map.HeightAt(x + 1, y), c = _map.HeightAt(x, y + 1), d = _map.HeightAt(x + 1, y + 1);
        return new Vector2((b - a) * (1 - v) + (d - c) * v, (c - a) * (1 - u) + (d - b) * u);
    }
}
