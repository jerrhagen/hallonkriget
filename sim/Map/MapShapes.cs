using System.Collections.Generic;
using Hallonkriget.Sim.Determinism;

namespace Hallonkriget.Sim.Map;

/// <summary>Hur en karta upprepas runt mitten, så att alla gårdar får lika mycket.</summary>
public enum MapSymmetry : byte
{
    None,
    /// <summary>Två gårdar i väster och öster: allt ritas en gång till, speglat i sidled.</summary>
    Mirror,
    /// <summary>Fyra gårdar i var sitt hörn: allt ritas fyra gånger, speglat i sidled, i höjdled och i båda. Medurs från den första.</summary>
    MirrorBoth,
    /// <summary>Två gårdar: allt ritas en gång till, vridet ett halvt varv.</summary>
    HalfTurn,
    /// <summary>Fyra gårdar på en kvadratisk karta: allt ritas fyra gånger, ett kvarts varv medurs i taget.</summary>
    QuarterTurn,
}

/// <summary>
/// En form på kartan: en rektangel, en ellips eller ett band. Allt räknas i heltal, i 1/256 ruta. En ruta hör
/// till formen när dess mitt ligger innanför kanten. Rough flyttar kanten in och ut med högst så många rutor,
/// efter ett brus som följer av rutan och fröet, så att samma karta ser likadan ut på alla datorer.
/// </summary>
internal abstract class MapShape
{
    public Terrain Terrain { get; init; }
    public int Rough { get; init; }
    public uint Seed { get; init; }

    /// <summary>Hur just den här formen upprepas, om det inte är som resten av kartan. None ritar den en enda gång, där den står.</summary>
    public MapSymmetry? Symmetry { get; init; }

    /// <summary>Avståndet från rutans mitt till kanten i 1/256 ruta, negativt innanför.</summary>
    protected abstract long Distance(int x, int y);

    public bool Contains(int x, int y)
    {
        long d = Distance(x, y);
        return Rough == 0 ? d <= 0 : d <= (long)Rough * MapNoise.At(x, y, Seed);
    }
}

internal sealed class RectShape : MapShape
{
    private readonly int _x0, _y0, _x1, _y1;

    public RectShape(int x0, int y0, int x1, int y1) => (_x0, _y0, _x1, _y1) = (x0, y0, x1, y1);

    protected override long Distance(int x, int y) =>
        IntMath.Max(IntMath.Max(_x0 - x, x - _x1), IntMath.Max(_y0 - y, y - _y1)) * 256L;
}

/// <summary>En ellips med mitten i en ruta och halva bredden och höjden i rutor.</summary>
internal sealed class EllipseShape : MapShape
{
    private readonly int _x, _y, _rx, _ry;

    public EllipseShape(int x, int y, int rx, int ry) => (_x, _y, _rx, _ry) = (x, y, rx, ry);

    protected override long Distance(int x, int y)
    {
        long dx = (x - _x) * 65536L / _rx, dy = (y - _y) * 65536L / _ry;
        return (IntMath.Sqrt(dx * dx + dy * dy) - 65536) * IntMath.Min(_rx, _ry) / 256;
    }
}

/// <summary>
/// Ett band som slingrar sig genom punkterna i mjuka kurvor (Catmull-Rom). Med bredden ett blir det en
/// sammanhängande rad av de rutor som linjen går genom.
/// </summary>
internal sealed class BandShape : MapShape
{
    private const int Steps = 8; // raka bitar mellan två punkter

    private readonly int[] _px, _py; // linjen i 1/256 ruta
    private readonly int _half;
    private readonly long _x0, _y0, _x1, _y1;

    public BandShape(IReadOnlyList<TilePoint> points, int width, int rough)
    {
        _half = width * 128;
        int n = points.Count;
        _px = new int[(n - 1) * Steps + 1];
        _py = new int[_px.Length];
        for (int i = 0; i < _px.Length; i++)
        {
            int k = IntMath.Min(i / Steps, n - 2), t = i - k * Steps;
            var a = points[IntMath.Max(k - 1, 0)];
            var b = points[k];
            var c = points[k + 1];
            var d = points[IntMath.Min(k + 2, n - 1)];
            _px[i] = Curve(a.X, b.X, c.X, d.X, t);
            _py[i] = Curve(a.Y, b.Y, c.Y, d.Y, t);
        }
        // Utanför den här ramen behöver inget räknas ut.
        long margin = _half + (rough + 1) * 256L;
        (_x0, _y0, _x1, _y1) = (_px[0], _py[0], _px[0], _py[0]);
        for (int i = 1; i < _px.Length; i++)
        {
            if (_px[i] < _x0) _x0 = _px[i];
            if (_px[i] > _x1) _x1 = _px[i];
            if (_py[i] < _y0) _y0 = _py[i];
            if (_py[i] > _y1) _y1 = _py[i];
        }
        (_x0, _y0, _x1, _y1) = (_x0 - margin, _y0 - margin, _x1 + margin, _y1 + margin);
    }

    /// <summary>Kurvan mellan b och c, t åttondelar på väg. Svaret är i 1/256 ruta.</summary>
    private static int Curve(int a, int b, int c, int d, int t)
    {
        const long s = Steps;
        long sum = 2L * b * s * s * s + (long)(c - a) * t * s * s
            + (2L * a - 5L * b + 4L * c - d) * t * t * s + (3L * b - a - 3L * c + d) * t * t * t;
        return (int)(sum * 128 / (s * s * s));
    }

    /// <summary>Avståndet från en punkt (i 1/256 ruta) till bandets mittlinje, i 1/256 ruta.</summary>
    internal long ToMiddle(long px, long py)
    {
        long best = long.MaxValue;
        for (int i = 0; i + 1 < _px.Length; i++)
        {
            long ax = _px[i], ay = _py[i], ux = _px[i + 1] - ax, uy = _py[i + 1] - ay;
            long length = ux * ux + uy * uy, along = (px - ax) * ux + (py - ay) * uy;
            if (length > 0)
            {
                if (along >= length) (ax, ay) = (ax + ux, ay + uy);
                else if (along > 0) (ax, ay) = (ax + ux * along / length, ay + uy * along / length);
            }
            long d = (px - ax) * (px - ax) + (py - ay) * (py - ay);
            if (d < best) best = d;
        }
        return IntMath.Sqrt(best);
    }

    protected override long Distance(int x, int y)
    {
        long px = x * 256L, py = y * 256L;
        if (px < _x0 || px > _x1 || py < _y0 || py > _y1) return long.MaxValue;
        long best = long.MaxValue;
        int at = 0;
        for (int i = 0; i + 1 < _px.Length; i++)
        {
            long ax = _px[i], ay = _py[i], ux = _px[i + 1] - ax, uy = _py[i + 1] - ay;
            long length = ux * ux + uy * uy, along = (px - ax) * ux + (py - ay) * uy;
            if (length > 0)
            {
                if (along >= length) (ax, ay) = (ax + ux, ay + uy);
                else if (along > 0) (ax, ay) = (ax + ux * along / length, ay + uy * along / length);
            }
            long d = (px - ax) * (px - ax) + (py - ay) * (py - ay);
            if (d < best) (best, at) = (d, i);
        }
        // En sned linje går genom fler rutor än en rak. Med tillägget möts de alltid kant mot kant.
        long vx = _px[at + 1] - _px[at], vy = _py[at + 1] - _py[at];
        long slant = IntMath.Sqrt(vx * vx + vy * vy) is > 0 and var v ? ((vx < 0 ? -vx : vx) + (vy < 0 ? -vy : vy)) * 128 / v - 128 : 0;
        return IntMath.Sqrt(best) - _half - (slant > 0 ? slant : 0);
    }
}

/// <summary>Mjukt brus av heltal: slumptal i ett glest rutnät, utjämnade däremellan, i två storlekar.</summary>
internal static class MapNoise
{
    /// <summary>Från -256 till 256.</summary>
    public static int At(int x, int y, uint seed) => (2 * Layer(x, y, 7, seed) + Layer(x, y, 3, seed + 101)) / 3;

    internal static int Layer(int x, int y, int cell, uint seed)
    {
        // Kartans kant ligger en bit in i nätet, så att x och y aldrig blir negativa.
        x += cell * 4;
        y += cell * 4;
        int cx = x / cell, cy = y / cell;
        int fx = Smooth((x - cx * cell) * 256 / cell), fy = Smooth((y - cy * cell) * 256 / cell);
        int top = Corner(cx, cy, seed) * (256 - fx) + Corner(cx + 1, cy, seed) * fx;
        int low = Corner(cx, cy + 1, seed) * (256 - fx) + Corner(cx + 1, cy + 1, seed) * fx;
        return (int)((top * (long)(256 - fy) + low * (long)fy) / 65536);
    }

    private static int Smooth(int t) => t * t * (768 - 2 * t) >> 16;

    private static int Corner(int x, int y, uint seed)
    {
        uint h = seed * 2654435761u + (uint)x * 2246822519u + (uint)y * 3266489917u;
        h ^= h >> 15;
        h *= 2246822519u;
        h ^= h >> 13;
        h *= 3266489917u;
        h ^= h >> 16;
        return (int)(h % 513) - 256;
    }
}

/// <summary>
/// Lägger formerna i ordning på rutnätet och skriver resultatet som rektanglar. Resten av spelet, reprisfilerna
/// och matcherna över nätet känner bara till rektanglarna, och ingen behöver räkna ut formerna en gång till.
/// </summary>
internal static class MapPainter
{
    /// <summary>Stugan och mangårdsbyggnaden är så här breda och höga. Startplatsen är deras övre vänstra ruta.</summary>
    public const int HouseSize = 3;

    public static int Copies(MapSymmetry s) => s switch { MapSymmetry.Mirror or MapSymmetry.HalfTurn => 2, MapSymmetry.MirrorBoth or MapSymmetry.QuarterTurn => 4, _ => 1 };

    /// <summary>Rutan speglad eller vriden till kopia nummer copy. Gäller också punkter utanför kartan.</summary>
    public static TilePoint Turn(TilePoint p, int copy, MapSymmetry s, int width, int height)
    {
        if (s is MapSymmetry.Mirror or MapSymmetry.MirrorBoth)
            return new TilePoint(copy is 1 or 2 ? width - 1 - p.X : p.X, copy is 2 or 3 ? height - 1 - p.Y : p.Y);
        if (s == MapSymmetry.HalfTurn) return copy == 0 ? p : new TilePoint(width - 1 - p.X, height - 1 - p.Y);
        for (int i = 0; i < copy; i++) p = new TilePoint(width - 1 - p.Y, p.X);
        return p;
    }

    /// <summary>Hållet (Group.Facing: 0 är norr, sedan medurs i åttondelar) speglat eller vridet till kopia nummer copy.</summary>
    public static int TurnFacing(int facing, int copy, MapSymmetry s)
    {
        if (s == MapSymmetry.HalfTurn) return (facing + 4 * copy) % 8;
        if (s == MapSymmetry.QuarterTurn) return (facing + 2 * copy) % 8;
        if (s == MapSymmetry.None) return facing;
        if (copy is 1 or 2) facing = (8 - facing) % 8;
        return copy is 2 or 3 ? (12 - facing) % 8 : facing;
    }

    public static TilePoint TurnStart(TilePoint start, int copy, MapSymmetry s, int width, int height)
    {
        const int middle = HouseSize / 2;
        var p = Turn(new TilePoint(start.X + middle, start.Y + middle), copy, s, width, height);
        return new TilePoint(p.X - middle, p.Y - middle);
    }

    public static TerrainArea TurnArea(TerrainArea a, int copy, MapSymmetry s, int width, int height)
    {
        var p = Turn(new TilePoint(a.X0, a.Y0), copy, s, width, height);
        var q = Turn(new TilePoint(a.X1, a.Y1), copy, s, width, height);
        return new TerrainArea(a.Terrain, IntMath.Min(p.X, q.X), IntMath.Min(p.Y, q.Y), IntMath.Max(p.X, q.X), IntMath.Max(p.Y, q.Y));
    }

    /// <summary>Alla former i ordning. s är kartans symmetri, som gäller för de former som inte har en egen.</summary>
    public static TerrainArea[] Paint(IReadOnlyList<MapShape> shapes, MapSymmetry s, int width, int height)
    {
        var tiles = new Terrain[width * height];
        foreach (var shape in shapes)
        {
            var own = shape.Symmetry ?? s;
            int copies = Copies(own);
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            for (int copy = 0; copy < copies; copy++)
            {
                // Hela varvet minus kopian vrider tillbaka rutan dit formen är beskriven. En spegling är sin egen motsats,
                // och då spelar det ingen roll i vilken ordning kopiorna prövas.
                var p = Turn(new TilePoint(x, y), (copies - copy) % copies, own, width, height);
                if (!shape.Contains(p.X, p.Y)) continue;
                tiles[y * width + x] = shape.Terrain;
                break;
            }
        }
        return ToAreas(tiles, width, height);
    }

    /// <summary>Punkten (i 1/256 ruta, räknat från mitten av rutan längst upp till vänster) speglad eller vriden till kopia nummer copy.</summary>
    public static (long X, long Y) TurnFine(long x, long y, int copy, MapSymmetry s, int width, int height)
    {
        long w = (width - 1) * 256L, h = (height - 1) * 256L;
        if (s is MapSymmetry.Mirror or MapSymmetry.MirrorBoth) return (copy is 1 or 2 ? w - x : x, copy is 2 or 3 ? h - y : y);
        if (s == MapSymmetry.HalfTurn) return copy == 0 ? (x, y) : (w - x, h - y);
        for (int i = 0; i < copy; i++) (x, y) = (w - y, x);
        return (x, y);
    }

    /// <summary>Så stora rektanglar som möjligt, uppifrån och ner. Gläntan är det som blir över; med only bara den terrängen.</summary>
    internal static TerrainArea[] ToAreas(Terrain[] tiles, int width, int height, Terrain? only = null)
    {
        var areas = new List<TerrainArea>();
        var done = new bool[tiles.Length];
        for (int y = 0; y < height; y++)
        for (int x = 0; x < width; x++)
        {
            var terrain = tiles[y * width + x];
            if (terrain == Terrain.Clearing || done[y * width + x] || (only is { } o && terrain != o)) continue;
            int x1 = x, y1 = y;
            while (x1 + 1 < width && Free(x1 + 1, x1 + 1, y)) x1++;
            while (y1 + 1 < height && Free(x, x1, y1 + 1)) y1++;
            for (int v = y; v <= y1; v++)
            for (int u = x; u <= x1; u++)
                done[v * width + u] = true;
            areas.Add(new TerrainArea(terrain, x, y, x1, y1));

            bool Free(int from, int to, int row)
            {
                for (int u = from; u <= to; u++)
                    if (tiles[row * width + u] != terrain || done[row * width + u]) return false;
                return true;
            }
        }
        return areas.ToArray();
    }
}
