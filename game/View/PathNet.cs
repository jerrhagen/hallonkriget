using System;
using System.Collections.Generic;
using Hallonkriget.Sim.Map;

namespace Hallonkriget.Game.View;

/// <summary>
/// Vilka av de upptrampade rutorna som är själva stigen. Kring en tät gård ligger stigrutor sida vid
/// sida, och ritades alla som bar jord blev gården en enda jordyta. Här väljs ett glest nät: från varje
/// dörr den kortaste vägen till resten av nätet. De andra rutorna ritas som slitet gräs.
///
/// Nätet blir ett fält med flera punkter per ruta (Field), räknat på avståndet till närmaste streck
/// mellan två rutor. Då är stigen lika smal i ett hörn och en korsning som på en raksträcka.
/// </summary>
public sealed class PathNet
{
    private static readonly (int X, int Y, int Cost)[] Steps =
    {
        (0, -1, 10), (1, 0, 10), (0, 1, 10), (-1, 0, 10), (1, -1, 15), (1, 1, 15), (-1, 1, 15), (-1, -1, 15),
    };

    /// <summary>Punkter per ruta i fältet.</summary>
    public const int Fine = 8;

    /// <summary>Stigens halva bredd i rutor, och hur fort fältet faller per ruta utanför kanten.</summary>
    private const float Half = 0.27f, Fall = 0.90f;

    /// <summary>Fältets värde vid stigens kant. Samma tal i mark.gdshader och TerrainProps.PathEdge.</summary>
    private const float Edge = 0.585f;

    private readonly int _w, _h;
    private readonly bool[] _trodden, _before;
    private readonly int[] _cost, _from;
    private readonly PriorityQueue<int, long> _queue = new();
    private readonly List<int> _doors = new(), _doorsBefore = new();
    private ulong _signature;

    /// <summary>Per ruta: hör den till nätet?</summary>
    public bool[] Main { get; }

    /// <summary>Stigen i fina punkter, 0..255: över Edge är det stig.</summary>
    public byte[] Field { get; }

    public PathNet(int width, int height)
    {
        (_w, _h) = (width, height);
        int n = width * height;
        (Main, _trodden, _before, _cost, _from) = (new bool[n], new bool[n], new bool[n], new int[n], new int[n]);
        Field = new byte[n * Fine * Fine];
    }

    /// <summary>Räknar om nätet om någon stig eller dörr har ändrats, och svarar om det gjorde det.</summary>
    public bool Update(GameMap map, Func<TilePoint, bool> isDoorAbove)
    {
        ulong signature = 14695981039346656037;
        _doorsBefore.Clear();
        _doorsBefore.AddRange(_doors);
        _doors.Clear();
        for (int i = 0; i < _trodden.Length; i++)
        {
            var p = map.PointOf(i);
            _trodden[i] = map.PathAt(p) == PathState.Trodden;
            bool door = p.Y > 0 && _trodden[i] && isDoorAbove(new TilePoint(p.X, p.Y - 1));
            if (door) _doors.Add(i);
            signature = (signature ^ (_trodden[i] ? door ? 2u : 1u : 0u)) * 1099511628211;
        }
        if (signature == _signature) return false;
        _signature = signature;

        Main.CopyTo(_before, 0);
        Array.Clear(Main);
        foreach (int door in _doors) Join(door);
        // Stigar som går bort från gården, till en åker eller en väg, hör också till nätet. Det som ligger
        // närmare än tre rutor är bara gårdens bredd.
        for (int i = 0; i < _trodden.Length; i++)
            if (_trodden[i] && !NearMain(i)) Join(i);
        Draw();
        return true;
    }

    /// <summary>
    /// Ritar om fältet där nätet har ändrats. En ny stigruta rör några få rutor, och hela fältet tar längre
    /// tid än en bildruta har.
    /// </summary>
    private void Draw()
    {
        int x0 = _w, y0 = _h, x1 = -1, y1 = -1;
        void Include(int i) => (x0, y0, x1, y1) = (Math.Min(x0, i % _w), Math.Min(y0, i / _w), Math.Max(x1, i % _w), Math.Max(y1, i / _w));
        for (int i = 0; i < Main.Length; i++)
            if (Main[i] != _before[i]) Include(i);
        foreach (int door in _doors) if (!_doorsBefore.Contains(door)) Include(door);
        foreach (int door in _doorsBefore) if (!_doors.Contains(door)) Include(door);
        if (x1 < 0) return;

        // Ett streck når en ruta åt varje håll och färgar knappt en till.
        (x0, y0, x1, y1) = (Math.Max(0, x0 - 2), Math.Max(0, y0 - 2), Math.Min(_w - 1, x1 + 2), Math.Min(_h - 1, y1 + 2));
        (_clipX0, _clipY0, _clipX1, _clipY1) = (x0 * Fine, y0 * Fine, (x1 + 1) * Fine - 1, (y1 + 1) * Fine - 1);
        for (int y = _clipY0; y <= _clipY1; y++) Array.Clear(Field, y * _w * Fine + _clipX0, _clipX1 - _clipX0 + 1);
        for (int y = Math.Max(0, y0 - 2); y <= Math.Min(_h - 1, y1 + 2); y++)
        for (int x = Math.Max(0, x0 - 2); x <= Math.Min(_w - 1, x1 + 2); x++)
        {
            if (!Main[y * _w + x]) continue;
            Stroke(x, y, x, y);
            bool east = IsMain(x + 1, y), south = IsMain(x, y + 1);
            if (east) Stroke(x, y, x + 1, y);
            if (south) Stroke(x, y, x, y + 1);
            // Snett bara där det inte finns en väg runt hörnet.
            if (!east && !south && IsMain(x + 1, y + 1)) Stroke(x, y, x + 1, y + 1);
            if (!south && !IsMain(x - 1, y) && IsMain(x - 1, y + 1)) Stroke(x, y, x - 1, y + 1);
        }
        // Ända fram till väggen vid varje dörr
        foreach (int door in _doors) Stroke(door % _w, door / _w, door % _w, door / _w - 0.8f);
    }

    private int _clipX0, _clipY0, _clipX1, _clipY1;

    private bool IsMain(int x, int y) => x >= 0 && y >= 0 && x < _w && y < _h && Main[y * _w + x];

    /// <summary>Ett streck mellan två rutors mitt.</summary>
    private void Stroke(float ax, float ay, float bx, float by)
    {
        const float reach = Half + Edge / Fall;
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
            byte value = (byte)Math.Clamp((Edge + (Half - distance) * Fall) * 255, 0, 255);
            ref byte at = ref Field[y * _w * Fine + x];
            if (value > at) at = value;
        }
    }

    /// <summary>Fältet i en punkt (i rutor), bilinjärt som på grafikkortet.</summary>
    public float Sample(Godot.Vector2 p)
    {
        float x = p.X * Fine - 0.5f, y = p.Y * Fine - 0.5f;
        int ix = (int)MathF.Floor(x), iy = (int)MathF.Floor(y);
        float fx = x - ix, fy = y - iy;
        float top = At(ix, iy) * (1 - fx) + At(ix + 1, iy) * fx, low = At(ix, iy + 1) * (1 - fx) + At(ix + 1, iy + 1) * fx;
        return (top * (1 - fy) + low * fy) / 255;
    }

    private int At(int x, int y) => Field[Math.Clamp(y, 0, _h * Fine - 1) * _w * Fine + Math.Clamp(x, 0, _w * Fine - 1)];

    private bool NearMain(int i)
    {
        for (int y = Math.Max(0, i / _w - 2); y <= Math.Min(_h - 1, i / _w + 2); y++)
        for (int x = Math.Max(0, i % _w - 2); x <= Math.Min(_w - 1, i % _w + 2); x++)
            if (Main[y * _w + x]) return true;
        return false;
    }

    /// <summary>Kortaste vägen längs stigrutorna till nätet. Finns inget att nå blir rutan nätets början.</summary>
    private void Join(int start)
    {
        if (Main[start]) return;
        Array.Fill(_cost, int.MaxValue);
        _queue.Clear();
        _cost[start] = 0;
        _from[start] = -1;
        _queue.Enqueue(start, start);
        while (_queue.TryDequeue(out int at, out long priority))
        {
            if (priority >> 32 > _cost[at]) continue;
            if (Main[at])
            {
                for (int i = at; i >= 0; i = _from[i]) Main[i] = true;
                return;
            }
            foreach (var (dx, dy, step) in Steps)
            {
                int x = at % _w + dx, y = at / _w + dy;
                if (x < 0 || y < 0 || x >= _w || y >= _h) continue;
                int next = y * _w + x;
                if (!_trodden[next]) continue;
                // Det gamla nätet är lite billigare, så att stigarna inte byter plats när gården växer.
                int cost = _cost[at] + step - (_before[next] ? 2 : 0);
                if (cost >= _cost[next]) continue;
                (_cost[next], _from[next]) = (cost, at);
                _queue.Enqueue(next, ((long)cost << 32) + next);
            }
        }
        Main[start] = true;
    }
}
