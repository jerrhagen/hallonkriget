using System;
using System.Collections.Generic;
using Godot;
using Hallonkriget.Sim.Map;

namespace Hallonkriget.Game.View;

/// <summary>
/// Sluttningens form på nära håll. I öppen äng är en backe annars bara en toning, och det som står på den ser ut
/// att stå på plan mark. En tecknare hade gett den form med några tuschstreck, och det är vad det här är: grupper
/// av korta, lätt böjda kilformade streck nedför backen, som skrafferingen på en gammal ekonomisk karta. Brantare
/// mark får fler, längre och mörkare streck, plan mark inga, och mest ritas de på den sida som vetter från ljuset, som flyttar sig med solen.
/// Här och där står en grästuva vars strån lutar nedför backen.
///
/// Strecken ligger på marken, under allt som står, där inget är byggt eller trampat: på gläntan och ängen, och mellan
/// buskarna i snåret, plommonträden och stenarna, så att det syns att de står högre upp eller längre ner i backen.
/// De räknas ur kartans höjder och rutans egen slump, så samma karta ger samma streck. Kartan är delad i bitar om
/// sex gånger sex rutor med ett nät per bit, och bara bitarna i bild har ett: de ritas när de kommer in i bilden och
/// släpps när de har lämnat den, och ritas om där marken eller det som står på den har ändrats. På längre håll
/// glesas strecken ut, lika mörka men färre, och till sist är de borta: där säger laveringen redan allt, och
/// strecken hade bara blivit grus.
///
/// Noden ritar hela kartan själv, så Relief följer den inte: varje punkt lyfts med Lay.Point när nätet byggs.
/// </summary>
public partial class SlopeMarks : Node2D, Lay.IDrawsWholeMap
{
    private const float T = WorldView.Tile;
    private const int Bit = 6;

    /// <summary>Flackare än så här (i steg mellan rutans högsta och lägsta hörn) ritas ingenting.</summary>
    private const int Gentlest = 3;

    /// <summary>Så många bitar ritas högst på en bildruta, så att en snabb flytt av kartan inte hackar.</summary>
    private const int PerFrame = 6;

    /// <summary>
    /// Alla grupper ritas från zoomen FullFrom. Under den ritas sex av tio, under Sparse var tredje, och under
    /// GoneBelow inga alls.
    /// </summary>
    private const float FullFrom = 0.85f, Sparse = 0.7f, GoneBelow = 0.5f;

    /// <summary>Så många lägen har ljuset runt horisonten, när skuggsidan räknas ut.</summary>
    private const int LightSteps = 48;

    /// <summary>Så många världspixlar tonar ett strecks kant ut på. Utan det blev varje streck en trappa av bildpunkter.</summary>
    private const float Feather = 1.1f;

    private static readonly Color Ink = new(0.17f, 0.13f, 0.10f);
    private static readonly Color Grass = new(0.34f, 0.43f, 0.19f), LightGrass = new(0.54f, 0.60f, 0.30f);

    private readonly GameMap _map;
    private readonly int _cols, _rows;
    private readonly MeshInstance2D?[] _bits;
    private readonly HashSet<int> _stale = new(), _drawn = new();
    private (int X0, int X1, int Y0, int Y1) _seen;
    private float _share = 1;
    private int _lightStep = int.MinValue;
    private Vector2 _light = new Vector2(Sun.Standing.X, Sun.Standing.Y).Normalized();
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
    }

    /// <summary>
    /// Tonar bort strecken på långt håll, och ser till att bitarna i bild finns. view är det som syns, räknat på marken.
    /// Bara bitarna i och strax utanför bilden har ett nät: på långt håll syns inga streck, och på nära håll ryms bara
    /// ett tiotal bitar i bild, så resten av kartan kostar varken minne eller noder. Högst några bitar ritas per bildruta.
    /// </summary>
    public void Show(float zoom, Rect2 view)
    {
        // På längre håll glesas strecken ut i stället för att blekna: färre grupper, lika mörka. Först alldeles
        // innan de försvinner tonas de bort, så att de sista inte slocknar i ett steg.
        float alpha = Mathf.SmoothStep(GoneBelow, GoneBelow + 0.06f, zoom);
        Visible = alpha > 0.01f;
        Modulate = new Color(1, 1, 1, alpha);
        if (!Visible) return;
        float share = zoom >= FullFrom ? 1 : zoom >= Sparse ? 0.62f : 0.34f;
        // Solen går över himlen (Sun.Direction), och skuggsidan med den. Strecken följer efter i fyrtioåtta steg per varv,
        // och eftersom varje grupp har sin egen tröskel byter de sida en i taget och inte alla på en gång.
        int step = Mathf.RoundToInt(Mathf.Atan2(Sun.Direction.Y, Sun.Direction.X) / Mathf.Tau * LightSteps);
        if (share != _share || step != _lightStep)
        {
            (_share, _lightStep) = (share, step);
            _light = Vector2.FromAngle(step * Mathf.Tau / LightSteps);
            foreach (int bit in _drawn) _stale.Add(bit);
        }

        var near = view.Grow(Bit * T * 0.5f);
        int x0 = Mathf.Clamp(Mathf.FloorToInt(near.Position.X / (Bit * T)), 0, _cols - 1), x1 = Mathf.Clamp(Mathf.FloorToInt(near.End.X / (Bit * T)), 0, _cols - 1);
        int y0 = Mathf.Clamp(Mathf.FloorToInt(near.Position.Y / (Bit * T)), 0, _rows - 1), y1 = Mathf.Clamp(Mathf.FloorToInt(near.End.Y / (Bit * T)), 0, _rows - 1);
        // Det som har hamnat långt utanför bilden släpps.
        if (_drawn.Count > 0 && (x0 != _seen.X0 || x1 != _seen.X1 || y0 != _seen.Y0 || y1 != _seen.Y1))
        {
            _drawn.RemoveWhere(bit =>
            {
                int bx = bit % _cols, by = bit / _cols;
                if (bx >= x0 - 1 && bx <= x1 + 1 && by >= y0 - 1 && by <= y1 + 1) return false;
                _bits[bit]?.QueueFree();
                _bits[bit] = null;
                return true;
            });
        }
        _seen = (x0, x1, y0, y1);
        int budget = PerFrame;
        for (int by = y0; by <= y1 && budget > 0; by++)
        for (int bx = x0; bx <= x1 && budget > 0; bx++)
        {
            int bit = by * _cols + bx;
            if (_drawn.Contains(bit) && !_stale.Contains(bit)) continue;
            Redraw(bit);
            _drawn.Add(bit);
            _stale.Remove(bit);
            budget--;
        }
    }

    /// <summary>Marken, eller det som står på den, har ändrats på rutorna: bitarna kring dem ritas om nästa gång de syns.</summary>
    public void Rebuild(IReadOnlyCollection<TilePoint> changed)
    {
        foreach (var p in changed)
        for (int dy = -1; dy <= 1; dy++)
        for (int dx = -1; dx <= 1; dx++)
        {
            int x = p.X + dx, y = p.Y + dy;
            if (x < 0 || y < 0 || x >= _map.Width || y >= _map.Height) continue;
            int bit = y / Bit * _cols + x / Bit;
            if (_drawn.Contains(bit)) _stale.Add(bit);
        }
    }

    private void Redraw(int bit)
    {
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
        if (_bits[bit] is null) AddChild(_bits[bit] = new MeshInstance2D { Name = $"Bit_{x0}_{y0}", UseParentMaterial = true });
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
        int slope = _map.NaturalSlopeAt(p);
        if (slope < Gentlest) return;
        // Tecknaren skuggar den sida som vetter från ljuset. Solsidan får bara ett streck här och där, men lika mörkt:
        // strecken glesas ut, de görs aldrig svagare.
        float lit = Facing(Gradient(new Vector2(p.X + 0.5f, p.Y + 0.5f)));
        float keep = Mathf.Clamp(0.7f - 0.45f * lit, 0.3f, 1);
        int groups = Mathf.Min(3, 1 + (slope - Gentlest) / 3) + (lit < -0.25f && slope >= 7 ? 1 : 0);
        float strength = Mathf.Clamp(0.34f + slope * 0.024f, 0.42f, 0.70f);
        for (int g = 0; g < groups; g++)
        {
            // Varje grupp har sin egen slump, så att den står kvar på sin plats när andra glesas bort.
            var r = new TileRandom(p.X, p.Y, 977 + TerrainProps.Salt + g * 7919);
            var at = new Vector2(p.X + r.Range(0.08f, 0.92f), p.Y + r.Range(0.08f, 0.92f));
            float alpha = strength * r.Range(0.75f, 1.1f);
            bool leftward = r.Chance(0.5f), tuft = r.Chance(0.3f + slope * 0.02f);
            if (!r.Chance(keep) || r.Next() >= _share) continue;
            Group(at, slope, alpha, leftward, ref r);
            if (tuft) Tuft(at, ref r);
        }
    }

    /// <summary>Hur mycket marken vetter mot ljuset: 1 rakt mot, -1 rakt från. g är lutningen (Gradient).</summary>
    private float Facing(Vector2 g) => g.LengthSquared() < 0.01f ? 0 : (-g.Normalized()).Dot(_light);   // marken vetter åt det håll den faller

    /// <summary>
    /// En grupp streck nedför backen, som en tecknare skuggar en slänt: tre till sex korta, lätt böjda kilar bredvid
    /// varandra längs höjdkurvan, tjocka upptill där pennan sätts an och tunna nedtill. I bild lutar de med marken,
    /// eftersom nedre änden lyfts mindre än den övre, och det är det som visar åt vilket håll det bär. at är i rutor.
    /// </summary>
    private void Group(Vector2 at, int slope, float alpha, bool leftward, ref TileRandom r)
    {
        int count = 2 + (int)(r.Next() * 4.99f);
        float apart = r.Range(9, 16) / T, reach = Mathf.Clamp(14 + slope * 2.0f, 18, 38);
        // Handen böjer alla streck i en grupp åt samma håll.
        float bend = r.Range(0.10f, 0.22f) * (r.Chance(0.5f) ? 1 : -1);
        var here = at;
        for (int i = 0; i < count; i++)
        {
            var g = Gradient(here);
            if (g.LengthSquared() < 1.2f * 1.2f || !IsOpen(new TilePoint(Mathf.FloorToInt(here.X), Mathf.FloorToInt(here.Y)))) break;
            var down = -g.Normalized();
            // Pennan trycker hårdast mitt i gruppen, och strecken är aldrig riktigt lika långa.
            float press = 0.55f + 0.45f * Mathf.Sin((i + 0.5f) / count * Mathf.Pi);
            float length = reach * r.Range(0.7f, 1.15f) * press, width = r.Range(2.1f, 3.2f) * press;
            var top = Lay.Point(here * T) + new Vector2(r.Range(-1.6f, 1.6f), r.Range(-1.6f, 1.6f));
            // Ingen hand drar två streck åt precis samma håll.
            var foot = Lay.Point((here + down.Rotated(r.Range(-0.16f, 0.16f)) * (length / T)) * T);
            Wedge(top, foot, bend * r.Range(0.6f, 1.3f), width, alpha * press);
            // Nästa streck en bit bort längs höjdkurvan: vinkelrätt mot lutningen, och aldrig på jämnt avstånd.
            here += new Vector2(-down.Y, down.X) * (leftward ? -apart : apart) * r.Range(0.7f, 1.35f);
        }
    }

    /// <summary>Ett böjt, kilformat streck från top till foot i bilden: brett och mörkt upptill, smalt och ljust nedtill.</summary>
    private void Wedge(Vector2 top, Vector2 foot, float bend, float width, float alpha)
    {
        const int parts = 4;
        var dir = foot - top;
        if (dir.LengthSquared() < 9) return;
        var across = new Vector2(-dir.Y, dir.X);
        var ink = Ink;
        int first = _points.Count;
        for (int k = 0; k <= parts; k++)
        {
            float t = k / (float)parts;
            // En båge: mest ut på mitten.
            var on = top + dir * t + across * (bend * Mathf.Sin(t * Mathf.Pi));
            var along = dir + across * (bend * Mathf.Pi * Mathf.Cos(t * Mathf.Pi));
            var normal = new Vector2(-along.Y, along.X).Normalized();
            float half = width * 0.5f * (1 - 0.85f * t);
            ink.A = alpha * (1 - 0.65f * t);
            Across(on, normal * Mathf.Max(0.1f, half - Feather * 0.5f), normal * (half + Feather * 0.5f), ink);
            if (k > 0) Join(first + (k - 1) * 4);
        }
    }

    /// <summary>Fyra hörn tvärs över ett streck: full färg inom core och ingen vid edge.</summary>
    private void Across(Vector2 on, Vector2 core, Vector2 edge, Color ink)
    {
        _points.Add(on + edge); _points.Add(on + core); _points.Add(on - core); _points.Add(on - edge);
        var none = ink with { A = 0 };
        _colors.Add(none); _colors.Add(ink); _colors.Add(ink); _colors.Add(none);
    }

    /// <summary>Tre remsor mellan de fyra hörnen från a och de fyra efter dem.</summary>
    private void Join(int a)
    {
        for (int i = a; i < a + 3; i++)
        {
            _corners.Add(i); _corners.Add(i + 1); _corners.Add(i + 4);
            _corners.Add(i + 1); _corners.Add(i + 5); _corners.Add(i + 4);
        }
    }

    /// <summary>En grästuva i backen: några strån som lutar nedför, som gräs gör där marken sluttar.</summary>
    private void Tuft(Vector2 at, ref TileRandom r)
    {
        var g = Gradient(at);
        if (g.LengthSquared() < 1.2f * 1.2f) return;
        var foot = Lay.Point(at * T);
        // Åt vilket håll det bär i bilden.
        var fall = Lay.Point((at - g.Normalized() * 0.2f) * T) - foot;
        if (fall.LengthSquared() < 1) return;
        fall = fall.Normalized();
        int blades = 4 + (int)(r.Next() * 2.99f);
        for (int b = 0; b < blades; b++)
        {
            float t = (b + 0.5f) / blades - 0.5f, length = r.Range(9, 17);
            var root = foot + new Vector2(t * 11, r.Range(-1, 1));
            // Rakt upp, och sedan böjt nedför backen.
            var tip = root + new Vector2(t * 5, -length) + fall * (length * r.Range(0.45f, 0.8f));
            var blade = r.Chance(0.3f) ? LightGrass : Grass;
            blade.A = r.Range(0.7f, 0.9f);
            int a = _points.Count;
            Across(root, new Vector2(0.7f, 0), new Vector2(1.6f, 0), blade);
            Across(tip, new Vector2(0.1f, 0), new Vector2(0.6f, 0), blade with { A = blade.A * 0.75f });
            Join(a);
        }
    }

    /// <summary>Markens lutning i punkten (i rutor): så många steg stiger den per ruta åt öster och åt söder.</summary>
    private Vector2 Gradient(Vector2 at)
    {
        int x = Mathf.Clamp(Mathf.FloorToInt(at.X), 0, _map.Width - 1), y = Mathf.Clamp(Mathf.FloorToInt(at.Y), 0, _map.Height - 1);
        float u = Mathf.Clamp(at.X - x, 0, 1), v = Mathf.Clamp(at.Y - y, 0, 1);
        float a = _map.NaturalHeightAt(x, y), b = _map.NaturalHeightAt(x + 1, y), c = _map.NaturalHeightAt(x, y + 1), d = _map.NaturalHeightAt(x + 1, y + 1);
        return new Vector2((b - a) * (1 - v) + (d - c) * v, (c - a) * (1 - u) + (d - b) * u);
    }
}
