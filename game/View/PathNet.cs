using System;
using System.Collections.Generic;
using Hallonkriget.Sim.Map;

namespace Hallonkriget.Game.View;

/// <summary>
/// Stigen som den ritas: ett fält med flera punkter per ruta (Field), räknat på avståndet till närmaste
/// streck mellan två upptrampade rutor. Då är stigen lika smal i ett hörn och en korsning som på en
/// raksträcka. Två stigar tätt bredvid varandra blir en bred.
///
/// Varje upptrampad ruta syns. Förut ritades bara ett glest nät mellan dörrarna, men då försvann stigar som
/// spelaren själv hade dragit.
///
/// Grusvägen är ett eget, bredare fält ovanpå stigens. Den är stig också, så att övergången från stig till grus hänger ihop.
/// </summary>
public sealed class PathNet
{
    /// <summary>Punkter per ruta i fältet.</summary>
    public const int Fine = 8;

    /// <summary>Stigens halva bredd i rutor, och hur fort fältet faller per ruta utanför kanten.</summary>
    private const float Half = 0.27f, GravelHalf = 0.34f, Fall = 0.90f;

    /// <summary>Kanalerna i Field: stigen och grusvägen.</summary>
    private const int Channels = 2;

    /// <summary>Fältets värde vid stigens kant. Samma tal i mark.gdshader och TerrainProps.PathEdge.</summary>
    private const float Edge = 0.585f;

    private readonly int _w, _h;
    private readonly bool[] _before, _gravelBefore;
    private readonly List<int> _doors = new(), _doorsBefore = new();
    private ulong _signature;

    /// <summary>Per ruta: är den upptrampad eller grusad?</summary>
    public bool[] Main { get; }

    /// <summary>Per ruta: är den grusad?</summary>
    public bool[] Gravel { get; }

    /// <summary>Stigen och grusvägen i fina punkter, två byte per punkt, 0..255: över Edge är det stig eller grus.</summary>
    public byte[] Field { get; }

    public PathNet(int width, int height)
    {
        (_w, _h) = (width, height);
        int n = width * height;
        (Main, _before) = (new bool[n], new bool[n]);
        (Gravel, _gravelBefore) = (new bool[n], new bool[n]);
        Field = new byte[n * Fine * Fine * Channels];
    }

    /// <summary>Rutorna där fältet ritades om senast.</summary>
    public Godot.Rect2 Changed { get; private set; }

    /// <summary>Ritar om fältet om någon stig eller dörr har ändrats, och svarar om det gjorde det.</summary>
    public bool Update(GameMap map, Func<TilePoint, bool> isDoorAbove)
    {
        ulong signature = 14695981039346656037;
        _doorsBefore.Clear();
        _doorsBefore.AddRange(_doors);
        _doors.Clear();
        Main.CopyTo(_before, 0);
        Gravel.CopyTo(_gravelBefore, 0);
        for (int i = 0; i < Main.Length; i++)
        {
            var p = map.PointOf(i);
            Main[i] = map.IsTrodden(p);
            Gravel[i] = map.PathAt(p) == PathState.Gravel;
            bool door = p.Y > 0 && Main[i] && isDoorAbove(new TilePoint(p.X, p.Y - 1));
            if (door) _doors.Add(i);
            signature = (signature ^ ((Main[i] ? door ? 2u : 1u : 0u) + (Gravel[i] ? 4u : 0u))) * 1099511628211;
        }
        if (signature == _signature) return false;
        _signature = signature;

        Draw();
        return true;
    }

    /// <summary>
    /// Ritar om fältet där stigarna har ändrats. En ny stigruta rör några få rutor, och hela fältet tar längre
    /// tid än en bildruta har.
    /// </summary>
    private void Draw()
    {
        int x0 = _w, y0 = _h, x1 = -1, y1 = -1;
        void Include(int i) => (x0, y0, x1, y1) = (Math.Min(x0, i % _w), Math.Min(y0, i / _w), Math.Max(x1, i % _w), Math.Max(y1, i / _w));
        for (int i = 0; i < Main.Length; i++)
            if (Main[i] != _before[i] || Gravel[i] != _gravelBefore[i]) Include(i);
        foreach (int door in _doors) if (!_doorsBefore.Contains(door)) Include(door);
        foreach (int door in _doorsBefore) if (!_doors.Contains(door)) Include(door);
        Changed = default;
        if (x1 < 0) return;

        // Ett streck når en ruta åt varje håll och färgar knappt en till.
        (x0, y0, x1, y1) = (Math.Max(0, x0 - 2), Math.Max(0, y0 - 2), Math.Min(_w - 1, x1 + 2), Math.Min(_h - 1, y1 + 2));
        (_clipX0, _clipY0, _clipX1, _clipY1) = (x0 * Fine, y0 * Fine, (x1 + 1) * Fine - 1, (y1 + 1) * Fine - 1);
        Changed = new Godot.Rect2(x0, y0, x1 + 1 - x0, y1 + 1 - y0);
        for (int y = _clipY0; y <= _clipY1; y++) Array.Clear(Field, (y * _w * Fine + _clipX0) * Channels, (_clipX1 - _clipX0 + 1) * Channels);
        Draw(Main, 0, Half, x0, y0, x1, y1);
        Draw(Gravel, 1, GravelHalf, x0, y0, x1, y1);
    }

    private bool[] _tiles = Array.Empty<bool>();
    private int _channel;
    private float _half;

    /// <summary>Ett av fälten: strecken mellan de här rutorna, half breda på var sida.</summary>
    private void Draw(bool[] tiles, int channel, float half, int x0, int y0, int x1, int y1)
    {
        (_tiles, _channel, _half) = (tiles, channel, half);
        for (int y = Math.Max(0, y0 - 2); y <= Math.Min(_h - 1, y1 + 2); y++)
        for (int x = Math.Max(0, x0 - 2); x <= Math.Min(_w - 1, x1 + 2); x++)
        {
            if (!_tiles[y * _w + x]) continue;
            Stroke(x, y, x, y);
            bool east = IsMain(x + 1, y), south = IsMain(x, y + 1);
            if (east) Stroke(x, y, x + 1, y);
            if (south) Stroke(x, y, x, y + 1);
            if (east && south && IsMain(x + 1, y + 1)) Fill(x, y);
            // Snett bara där det inte finns en väg runt hörnet.
            if (!east && !south && IsMain(x + 1, y + 1)) Stroke(x, y, x + 1, y + 1);
            if (!south && !IsMain(x - 1, y) && IsMain(x - 1, y + 1)) Stroke(x, y, x - 1, y + 1);
        }
        // Ända fram till väggen vid varje dörr
        foreach (int door in _doors)
            if (_tiles[door]) Stroke(door % _w, door / _w, door % _w, door / _w - 0.8f);
    }

    private int _clipX0, _clipY0, _clipX1, _clipY1;

    private bool IsMain(int x, int y) => x >= 0 && y >= 0 && x < _w && y < _h && _tiles[y * _w + x];

    /// <summary>Fyra stigrutor i en fyrkant: allt mellan deras mitt är stig. Två stigar bredvid varandra blir en bred, inte en stege.</summary>
    private void Fill(int x, int y)
    {
        byte value = (byte)((Edge + _half * Fall) * 255);
        for (int fy = Math.Max(_clipY0, y * Fine + Fine / 2); fy <= Math.Min(_clipY1, (y + 1) * Fine + Fine / 2); fy++)
        for (int fx = Math.Max(_clipX0, x * Fine + Fine / 2); fx <= Math.Min(_clipX1, (x + 1) * Fine + Fine / 2); fx++)
            Field[(fy * _w * Fine + fx) * Channels + _channel] = value;
    }

    /// <summary>Ett streck mellan två rutors mitt.</summary>
    private void Stroke(float ax, float ay, float bx, float by)
    {
        float reach = _half + Edge / Fall;
        (ax, ay, bx, by) = (ax + 0.5f, ay + 0.5f, bx + 0.5f, by + 0.5f);
        float dx = bx - ax, dy = by - ay, length = dx * dx + dy * dy;
        int x0 = Math.Max(_clipX0, (int)((Math.Min(ax, bx) - reach) * Fine)), x1 = Math.Min(_clipX1, (int)((Math.Max(ax, bx) + reach) * Fine));
        int y0 = Math.Max(_clipY0, (int)((Math.Min(ay, by) - reach) * Fine)), y1 = Math.Min(_clipY1, (int)((Math.Max(ay, by) + reach) * Fine));
        for (int y = y0; y <= y1; y++)
        for (int x = x0; x <= x1; x++)
        {
            float px = (x + 0.5f) / Fine - ax, py = (y + 0.5f) / Fine - ay;
            float t = length > 0 ? Math.Clamp((px * dx + py * dy) / length, 0, 1) : 0;
            float distance = MathF.Sqrt((px - t * dx) * (px - t * dx) + (py - t * dy) * (py - t * dy));
            byte value = (byte)Math.Clamp((Edge + (_half - distance) * Fall) * 255, 0, 255);
            ref byte at = ref Field[(y * _w * Fine + x) * Channels + _channel];
            if (value > at) at = value;
        }
    }

    /// <summary>Stigens eller grusvägens fält i en punkt (i rutor), bilinjärt som på grafikkortet.</summary>
    public float Sample(Godot.Vector2 p, bool gravel = false)
    {
        int c = gravel ? 1 : 0;
        float x = p.X * Fine - 0.5f, y = p.Y * Fine - 0.5f;
        int ix = (int)MathF.Floor(x), iy = (int)MathF.Floor(y);
        float fx = x - ix, fy = y - iy;
        float top = At(ix, iy, c) * (1 - fx) + At(ix + 1, iy, c) * fx, low = At(ix, iy + 1, c) * (1 - fx) + At(ix + 1, iy + 1, c) * fx;
        return (top * (1 - fy) + low * fy) / 255;
    }

    private int At(int x, int y, int channel) => Field[(Math.Clamp(y, 0, _h * Fine - 1) * _w * Fine + Math.Clamp(x, 0, _w * Fine - 1)) * Channels + channel];
}
