using System;
using System.Collections.Generic;
using Godot;
using Hallonkriget.Sim.Map;

namespace Hallonkriget.Game.View;

/// <summary>
/// Sluttningens form på nära håll. I öppen äng är en backe annars bara en toning, och det som står på den ser ut
/// att stå på plan mark. En tecknare hade gett den form med några tuschstreck, och det är vad det här är: grupper
/// av korta kilformade streck nedför backen, som på en gammal karta. Brantare mark får fler, längre och mörkare
/// streck, plan mark inga.
///
/// Strecken ligger på marken, under allt som står, där inget är byggt eller trampat: på gläntan och ängen, och mellan
/// buskarna i snåret, plommonträden och stenarna, så att det syns att de står högre upp eller längre ner i backen.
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
            if (_later[i] && near.Intersects(new Rect2(i % _cols * size, i / _cols * size, size, size))) Redraw(i);
    }

    /// <summary>Räknar ett par av bitarna som väntar.</summary>
    public void Fill()
    {
        for (int built = 0; _left > 0 && built < 2; _next = (_next + 1) % _later.Length)
            if (_later[_next])
            {
                Redraw(_next);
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
            if (_stale.Count <= 32) Redraw(bit);
            else if (!_later[bit])
            {
                _later[bit] = true;
                _left++;
            }
        }
    }

    private void Redraw(int bit)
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

    /// <summary>
    /// Är rutan mark som syns, där en tecknare hade satt sina streck? Gläntan och ängen, och marken mellan buskarna i
    /// hallonsnåret, mellan plommonträden och mellan stenarna: det är där det annars inte syns att det som står i
    /// backen står högre eller lägre.
    /// </summary>
    private bool IsOpen(TilePoint p) =>
        _map.Inside(p) && _map.TerrainAt(p) is Terrain.Clearing or Terrain.Meadow or Terrain.RaspberryThicket or Terrain.PlumTree or Terrain.Stony
        && _map.OccupantAt(p) == 0 && _map.PathAt(p) == PathState.None;

    private void Tile(TilePoint p)
    {
        if (!IsOpen(p)) return;
        int slope = _map.SlopeAt(p);
        if (slope < Gentlest) return;
        var r = new TileRandom(p.X, p.Y, 977 + TerrainProps.Salt);
        int groups = Mathf.Min(3, 1 + (slope - Gentlest) / 3);
        float strength = Mathf.Clamp(0.34f + slope * 0.024f, 0.42f, 0.70f);
        for (int g = 0; g < groups; g++)
        {
            var at = new Vector2(p.X + r.Range(0.08f, 0.92f), p.Y + r.Range(0.08f, 0.92f));
            Group(at, slope, strength * r.Range(0.75f, 1.1f), r.Chance(0.5f), ref r);
        }
    }

    /// <summary>
    /// En grupp streck nedför backen, som en tecknare skuggar en slänt: tre till sex korta kilar bredvid varandra
    /// längs höjdkurvan, tjocka upptill där pennan sätts an och tunna nedtill. I bild lutar de med marken, eftersom
    /// nedre änden lyfts mindre än den övre, och det är det som visar åt vilket håll det bär. at är i rutor.
    /// </summary>
    private void Group(Vector2 at, int slope, float alpha, bool leftward, ref TileRandom r)
    {
        int count = 3 + (int)(r.Next() * 3.99f);
        float apart = r.Range(10, 15) / T, reach = Mathf.Clamp(14 + slope * 2.0f, 18, 38);
        var here = at;
        var ink = Ink;
        for (int i = 0; i < count; i++)
        {
            var g = Gradient(here);
            if (g.LengthSquared() < 1.2f * 1.2f || !IsOpen(new TilePoint(Mathf.FloorToInt(here.X), Mathf.FloorToInt(here.Y)))) break;
            var down = -g.Normalized();
            // Pennan trycker hårdast mitt i gruppen, och strecken är aldrig riktigt lika långa.
            float press = 0.55f + 0.45f * Mathf.Sin((i + 0.5f) / count * Mathf.Pi);
            float length = reach * r.Range(0.7f, 1.15f) * press, width = r.Range(2.1f, 3.2f) * press;
            var top = Lay.Point(here * T) + new Vector2(r.Range(-1.2f, 1.2f), r.Range(-1.2f, 1.2f));
            var foot = Lay.Point((here + down * (length / T)) * T);
            var dir = foot - top;
            if (dir.LengthSquared() >= 9)
            {
                var side = new Vector2(-dir.Y, dir.X).Normalized() * (width * 0.5f);
                int a = _points.Count;
                _points.Add(top + side);
                _points.Add(top - side);
                _points.Add(foot);
                ink.A = alpha * press;
                _colors.Add(ink);
                _colors.Add(ink);
                ink.A = alpha * press * 0.35f;
                _colors.Add(ink);
                _corners.Add(a); _corners.Add(a + 1); _corners.Add(a + 2);
            }
            // Nästa streck en bit bort längs höjdkurvan: vinkelrätt mot lutningen.
            here += new Vector2(-down.Y, down.X) * (leftward ? -apart : apart);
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
