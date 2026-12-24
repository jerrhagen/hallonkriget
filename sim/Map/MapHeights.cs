using System;
using System.Collections.Generic;
using System.Text.Json;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Determinism;

namespace Hallonkriget.Sim.Map;

/// <summary>
/// Gör kartans höjder ur en beskrivning i kartfilen ("heights", se README.md): ett böljande brus med fast frö,
/// och kullar, sänkor, åsar och backar ovanpå. Sedan läggs gårdsplanerna plant, myrar och vatten sjunker ner i sina
/// sänkor, och det som blev för brant blir terrängen Cliff. Allt räknas i heltal, i 1/256 ruta och 1/256 steg,
/// så att samma fil ger samma höjder på alla datorer.
///
/// En punkt mäts från mitten av rutan längst upp till vänster, som formerna i MapShapes. Hörnet (x, y) ligger
/// alltså en halv ruta upp och till vänster om rutan (x, y):s mitt.
/// </summary>
internal static class MapHeights
{
    /// <summary>Inom så här många rutor från en stuga är marken helt plan, och den är sig själv igen vid det andra talet.</summary>
    private const int YardFlat = 4, YardEdge = 10;

    /// <summary>
    /// Det fria bruset, som inte är speglat, börjar så här långt från närmaste stugas mitt och är fullt åtta rutor längre
    /// bort. Fjorton rutor åt varje håll från stugan är alltså lika hos alla.
    /// </summary>
    private const int FreeFrom = 20;

    /// <summary>
    /// Hur mycket högre än vattnet marken högst får ligga i ring 1, 2, 3 ... från stranden. Sedan stiger gränsen
    /// med det sista steget per ring. Stranden blir flack och sänkan mjuk.
    /// </summary>
    private static readonly int[] ShoreRise = { 2, 5, 9, 14, 20, 27 };

    /// <summary>Så många steg under sin lägsta punkt ligger en sjö eller en bäck. Brinken ner till vattnet blir då tre rutor bred.</summary>
    private const int WaterDrop = 8;

    /// <summary>
    /// Bygglandet: inom så här många rutor från en stuga går varje glänta att jämna och bygga på. Datorn lägger nio hus
    /// av tio inom sexton rutor och nästan inget längre bort än tjugo, och en gård ska kunna växa lika på en kuperad
    /// karta som på en platt. Det som är för brant att bygga på hör till landskapet längre ut.
    /// </summary>
    private const int BuildLand = 20;

    public static byte[] Build(JsonElement spec, string id, MapSymmetry symmetry, int width, int height, IReadOnlyList<TilePoint> starts, Terrain[] tiles)
    {
        // Höjderna kan vara speglade fast kartans former inte är det: Grannarna är speglad för hand, rektangel för rektangel.
        symmetry = Feature.ParseSymmetry(spec, id, width, height) ?? symmetry;
        int ground = Int(spec, "base", 24), rolling = Int(spec, "rolling", 0);
        uint seed = spec.TryGetProperty("seed", out var se) ? se.GetUInt32() : 1;
        if (ground is < 0 or > GameMap.MaxHeight || rolling is < 0 or > 64) throw new GameDataException($"{id}: heights går inte ihop");
        var features = new List<Feature>();
        if (spec.TryGetProperty("features", out var fs))
            foreach (var f in fs.EnumerateArray()) features.Add(Feature.Parse(f, id, width, height));
        var knolls = spec.TryGetProperty("knolls", out var kn) ? Knolls.Parse(kn, id, seed) : null;

        int cw = width + 1, ch = height + 1;
        var h = new int[cw * ch]; // i 1/256 steg tills allt är lagt
        int copies = MapPainter.Copies(symmetry);
        for (int cy = 0; cy < ch; cy++)
        for (int cx = 0; cx < cw; cx++)
        {
            long px = cx * 256L - 128, py = cy * 256L - 128;
            long sum = ground * 256L;
            foreach (var f in features)
            {
                if (f.Level) continue;
                var own = f.Symmetry ?? symmetry;
                int n = MapPainter.Copies(own), best = 0;
                // Den kopia som ger mest gäller. En kulle mitt på spegellinjen blir då inte dubbelt så hög.
                for (int copy = 0; copy < n; copy++)
                {
                    var (qx, qy) = MapPainter.TurnFine(px, py, (n - copy) % n, own, width, height);
                    int v = f.At(qx, qy);
                    if (IntMath.Abs(v) > IntMath.Abs(best)) best = v;
                }
                sum += best;
            }
            if (rolling > 0)
            {
                // Det speglade bruset är medelvärdet av bruset i alla kopior av hörnet: lika för alla gårdar och utan skarv i mitten.
                long mirrored = 0;
                for (int copy = 0; copy < copies; copy++)
                {
                    var (qx, qy) = MapPainter.TurnFine(px, py, copy, symmetry, width, height);
                    mirrored += Noise((int)((qx + 128) / 256), (int)((qy + 128) / 256), seed);
                }
                mirrored /= copies;
                long free = copies == 1 ? mirrored : Noise(cx, cy, seed + 7919);
                int far = copies == 1 ? 0 : IntMath.Clamp((ToNearest(starts, px, py) - FreeFrom * 256) / 8, 0, 256) * 3 / 4;
                sum += rolling * (mirrored * (256 - far) + free * far) / 256;
            }
            if (knolls is not null)
            {
                // Kullarna står likadant vid alla gårdar: nära en stuga gäller den första gårdens kullar, speglade dit.
                // Längre bort står de fritt, så att kartans mitt inte blir sin egen spegelbild.
                var (qx, qy) = (px, py);
                long nearest = long.MaxValue;
                for (int copy = 0; copy < copies && starts.Count > 0; copy++)
                {
                    var (tx, ty) = MapPainter.TurnFine(px, py, copy, symmetry, width, height);
                    long dx = tx - (starts[0].X + MapPainter.HouseSize / 2) * 256L, dy = ty - (starts[0].Y + MapPainter.HouseSize / 2) * 256L;
                    if (dx * dx + dy * dy < nearest) (nearest, qx, qy) = (dx * dx + dy * dy, tx, ty);
                }
                int mirrored = knolls.At(qx, qy);
                int far = copies == 1 ? 0 : IntMath.Clamp((ToNearest(starts, px, py) - FreeFrom * 256) / 8, 0, 256);
                sum += far == 0 ? mirrored : (mirrored * (256L - far) + knolls.At(px, py) * (long)far) / 256;
            }
            h[cy * cw + cx] = (int)sum;
        }

        // Gårdsplanen: plant kring stugan, och sedan tillbaka till landskapet.
        foreach (var start in starts)
            Flatten(h, cw, ch, start.X + MapPainter.HouseSize / 2, start.Y + MapPainter.HouseSize / 2, YardEdge, YardEdge, YardFlat * 256 / YardEdge);
        foreach (var f in features)
        {
            if (!f.Level) continue;
            var own = f.Symmetry ?? symmetry;
            for (int copy = 0; copy < MapPainter.Copies(own); copy++)
            {
                var at = MapPainter.Turn(new TilePoint(f.X, f.Y), copy, own, width, height);
                bool turned = own == MapSymmetry.QuarterTurn && copy % 2 == 1;
                Flatten(h, cw, ch, at.X, at.Y, turned ? f.Ry : f.Rx, turned ? f.Rx : f.Ry, 128);
            }
        }

        var steps = new int[h.Length];
        for (int i = 0; i < h.Length; i++) steps[i] = IntMath.Clamp((h[i] + 128) >> 8, 0, GameMap.MaxHeight);
        // Först sjunker vattnet under sin strand, en gång. Sedan formas sänkorna omkring det och myrarna.
        var before = (int[])steps.Clone();
        Sink(steps, tiles, width, height, Terrain.Water, rim: true, drop: WaterDrop, shores: false);
        if (copies > 1) ShareHollows(before, steps, tiles, symmetry, width, height, starts);
        Sink(steps, tiles, width, height, Terrain.Bog, rim: false);
        Sink(steps, tiles, width, height, Terrain.Water, rim: true);
        Soften(steps, tiles, width, height, starts);

        var result = new byte[steps.Length];
        for (int i = 0; i < steps.Length; i++) result[i] = (byte)IntMath.Clamp(steps[i], 0, GameMap.MaxHeight);
        return result;
    }

    /// <summary>
    /// Där gården byggs ska marken alltid gå att jämna. En glänta i bygglandet som lutar mer än ett hus tål mjukas upp:
    /// dess hörn går en bit mot sina grannars medel, om och om igen, tills ingen glänta där är för brant. Kullen finns
    /// kvar, bara dess brantaste sida blir flackare. Hörn vid vatten och myr rörs inte, för de ytorna ska ligga plant.
    /// Varje omgång räknas ur läget före den, så att en speglad karta förblir speglad.
    /// </summary>
    private static void Soften(int[] steps, Terrain[] tiles, int width, int height, IReadOnlyList<TilePoint> starts)
    {
        if (starts.Count == 0) return;
        int cw = width + 1, ch = height + 1;
        var land = new List<int>();
        var still = new bool[steps.Length];
        for (int t = 0; t < tiles.Length; t++)
        {
            int x = t % width, y = t / width;
            if (tiles[t] is Terrain.Water or Terrain.Bog)
                for (int k = 0; k < 4; k++) still[(y + k / 2) * cw + x + k % 2] = true;
            else if (tiles[t] == Terrain.Clearing && ToNearest(starts, x * 256L, y * 256L) <= BuildLand * 256) land.Add(t);
        }
        var moves = new bool[steps.Length];
        var next = new int[steps.Length];
        for (int round = 0; round < 400; round++)
        {
            bool any = false;
            Array.Clear(moves);
            foreach (int t in land)
            {
                int i = t / width * cw + t % width;
                int a = steps[i], b = steps[i + 1], c = steps[i + cw], d = steps[i + cw + 1];
                if (IntMath.Max(IntMath.Max(a, b), IntMath.Max(c, d)) - IntMath.Min(IntMath.Min(a, b), IntMath.Min(c, d)) <= TerrainRules.MaxBuildSlope) continue;
                moves[i] = moves[i + 1] = moves[i + cw] = moves[i + cw + 1] = any = true;
            }
            if (!any) return;
            for (int i = 0; i < steps.Length; i++)
            {
                next[i] = steps[i];
                if (!moves[i] || still[i]) continue;
                int cx = i % cw, cy = i / cw, sum = 0, n = 0;
                if (cx > 0) { sum += steps[i - 1]; n++; }
                if (cx < cw - 1) { sum += steps[i + 1]; n++; }
                if (cy > 0) { sum += steps[i - cw]; n++; }
                if (cy < ch - 1) { sum += steps[i + cw]; n++; }
                // Halva vägen mot grannarnas medel, och alltid minst ett steg när det skiljer något.
                int to = (2 * sum + n) / (2 * n) - steps[i];
                next[i] += to > 0 ? (to + 1) / 2 : -((-to + 1) / 2);
            }
            Array.Copy(next, steps, steps.Length);
        }
    }

    /// <summary>
    /// Rutorna som lutar för mycket för att gå över blir branter. Vatten är alltid plant, och landsvägen får ligga
    /// kvar: den som ritar en väg över en brant får höra det av testerna.
    /// </summary>
    public static bool MarkCliffs(byte[] heights, Terrain[] tiles, int width, int height)
    {
        bool any = false;
        for (int y = 0; y < height; y++)
        for (int x = 0; x < width; x++)
        {
            int i = y * (width + 1) + x;
            int a = heights[i], b = heights[i + 1], c = heights[i + width + 1], d = heights[i + width + 2];
            int slope = IntMath.Max(IntMath.Max(a, b), IntMath.Max(c, d)) - IntMath.Min(IntMath.Min(a, b), IntMath.Min(c, d));
            if (slope < TerrainRules.CliffSlope || tiles[y * width + x] is Terrain.Water or Terrain.Road) continue;
            tiles[y * width + x] = Terrain.Cliff;
            any = true;
        }
        if (any) FillPockets(tiles, width, height);
        return any;
    }

    /// <summary>
    /// En platå som bara gränsar till branter och vatten, och som ingen kan ta sig upp på, blir berg den också.
    /// Annars ser den ut som mark att bygga på. Det största området är alltid kvar, och öar i en sjö likaså.
    /// </summary>
    private static void FillPockets(Terrain[] tiles, int width, int height)
    {
        var region = new int[tiles.Length];
        var sizes = new List<int> { 0 };
        var cliffs = new List<bool> { false };
        var queue = new Queue<int>();
        for (int first = 0; first < tiles.Length; first++)
        {
            if (region[first] != 0 || tiles[first] is Terrain.Water or Terrain.Cliff) continue;
            int id = sizes.Count, size = 0;
            bool touches = false;
            region[first] = id;
            queue.Enqueue(first);
            while (queue.TryDequeue(out int t))
            {
                size++;
                int x = t % width, y = t / width;
                for (int k = 0; k < 4; k++)
                {
                    int nx = x + (k == 0 ? 1 : k == 1 ? -1 : 0), ny = y + (k == 2 ? 1 : k == 3 ? -1 : 0);
                    if (nx < 0 || ny < 0 || nx >= width || ny >= height) continue;
                    int n = ny * width + nx;
                    if (tiles[n] == Terrain.Cliff) touches = true;
                    if (region[n] != 0 || tiles[n] is Terrain.Water or Terrain.Cliff) continue;
                    region[n] = id;
                    queue.Enqueue(n);
                }
            }
            sizes.Add(size);
            cliffs.Add(touches);
        }
        int largest = 0;
        for (int i = 1; i < sizes.Count; i++)
            if (sizes[i] > sizes[largest]) largest = i;
        for (int t = 0; t < tiles.Length; t++)
            if (region[t] != 0 && region[t] != largest && cliffs[region[t]] && tiles[t] != Terrain.Road) tiles[t] = Terrain.Cliff;
    }

    private static int Int(JsonElement e, string key, int otherwise) => e.TryGetProperty(key, out var v) ? v.GetInt32() : otherwise;

    /// <summary>Två lager brus, tolv och fem rutor stora. Från -256 till 256.</summary>
    private static int Noise(int x, int y, uint seed) => (3 * MapNoise.Layer(x, y, 12, seed) + MapNoise.Layer(x, y, 5, seed + 101)) / 4;

    /// <summary>Avståndet till närmaste stugas mitt, i 1/256 ruta. Långt bort när kartan saknar stugor.</summary>
    private static int ToNearest(IReadOnlyList<TilePoint> starts, long px, long py)
    {
        long best = 1 << 20;
        foreach (var s in starts)
        {
            long dx = px - (s.X + MapPainter.HouseSize / 2) * 256L, dy = py - (s.Y + MapPainter.HouseSize / 2) * 256L;
            long d = IntMath.Sqrt(dx * dx + dy * dy);
            if (d < best) best = d;
        }
        return (int)best;
    }

    /// <summary>
    /// Drar marken mot höjden mitt på rutan (x, y): helt inom inner 256-delar av ellipsens radier, inte alls utanför
    /// ellipsen, och mjukt däremellan.
    /// </summary>
    private static void Flatten(int[] h, int cw, int ch, int x, int y, int rx, int ry, int inner)
    {
        if (x < 0 || y < 0 || x >= cw - 1 || y >= ch - 1) return;
        int level = (h[y * cw + x] + h[y * cw + x + 1] + h[(y + 1) * cw + x] + h[(y + 1) * cw + x + 1]) / 4;
        for (int cy = IntMath.Max(0, y - ry); cy <= IntMath.Min(ch - 1, y + ry + 1); cy++)
        for (int cx = IntMath.Max(0, x - rx); cx <= IntMath.Min(cw - 1, x + rx + 1); cx++)
        {
            long dx = (cx * 256L - 128 - x * 256L) * 256 / rx, dy = (cy * 256L - 128 - y * 256L) * 256 / ry;
            int d = (int)(IntMath.Sqrt(dx * dx + dy * dy) / 256);
            if (d >= 256) continue;
            int weight = d <= inner ? 256 : Smooth((256 - d) * 256 / (256 - inner));
            int i = cy * cw + cx;
            h[i] += (int)((long)(level - h[i]) * weight / 256);
        }
    }

    /// <summary>
    /// Varje sammanhängande myr eller sjö läggs plan på sin lägsta punkt, och marken omkring får inte ligga högre
    /// än ShoreRise tillåter: då ligger tjärnen i en sänka och stranden blir flack. Sänkan slutar där marken redan
    /// ligger lågt nog. Med rim ligger stranden alltid minst ett steg över vattnet, också på den sida dit marken sluttar.
    /// </summary>
    /// <summary>drop: så många steg under sin lägsta punkt läggs ytan. Utan shores läggs bara ytan plan, och marken omkring lämnas.</summary>
    private static void Sink(int[] steps, Terrain[] tiles, int width, int height, Terrain terrain, bool rim, int drop = 0, bool shores = true)
    {
        int cw = width + 1, ch = height + 1;
        var seen = new bool[tiles.Length];
        var ring = new int[steps.Length];
        var limit = new int[steps.Length];
        Array.Fill(ring, -1);
        var now = new List<int>();
        var queue = new Queue<int>();
        var corners = new List<int>();
        for (int first = 0; first < tiles.Length; first++)
        {
            if (tiles[first] != terrain || seen[first]) continue;
            int lowest = int.MaxValue;
            corners.Clear();
            seen[first] = true;
            queue.Enqueue(first);
            while (queue.TryDequeue(out int t))
            {
                int x = t % width, y = t / width;
                for (int k = 0; k < 4; k++)
                {
                    int c = (y + k / 2) * cw + x + k % 2;
                    lowest = IntMath.Min(lowest, steps[c]);
                    if (ring[c] == 0) continue;
                    ring[c] = 0;
                    corners.Add(c);
                }
                for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    int nx = x + dx, ny = y + dy;
                    if (nx < 0 || ny < 0 || nx >= width || ny >= height) continue;
                    int n = ny * width + nx;
                    if (tiles[n] != terrain || seen[n]) continue;
                    seen[n] = true;
                    queue.Enqueue(n);
                }
            }
            // Vattnet ligger en bit under sin lägsta strand, så att det syns en brink runt hela tjärnen och längs bäcken.
            lowest = IntMath.Max(0, lowest - drop);
            foreach (int c in corners)
            {
                steps[c] = limit[c] = lowest;
                now.Add(c);
            }
        }

        if (!shores) return;

        // Ring för ring ut från stränderna. Ett hörn som två sjöar når i samma ring får den lägsta gränsen, så att
        // ordningen de hittades i inte spelar någon roll.
        var next = new List<int>();
        for (int r = 0; now.Count > 0; r++)
        {
            next.Clear();
            foreach (int c in now)
            {
                int allowed = limit[c] - Rise(r) + Rise(r + 1);
                int cx = c % cw, cy = c / cw;
                for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    int nx = cx + dx, ny = cy + dy;
                    if (nx < 0 || ny < 0 || nx >= cw || ny >= ch) continue;
                    int n = ny * cw + nx;
                    if (ring[n] == r + 1) limit[n] = IntMath.Min(limit[n], allowed);
                    if (ring[n] >= 0) continue;
                    ring[n] = r + 1;
                    limit[n] = allowed;
                    next.Add(n);
                }
            }
            now.Clear();
            foreach (int n in next)
            {
                // Vattnet är limit minus ringens tillägg.
                if (rim && r == 0 && steps[n] <= limit[n] - Rise(1)) steps[n] = limit[n] - Rise(1) + 1;
                if (steps[n] <= limit[n]) continue;
                steps[n] = limit[n];
                now.Add(n);
            }
        }

        static int Rise(int r) => r == 0 ? 0 : r <= ShoreRise.Length ? ShoreRise[r - 1] : ShoreRise[^1] + (r - ShoreRise.Length) * (ShoreRise[^1] - ShoreRise[^2]);
    }

    /// <summary>
    /// En sjö eller myr som bara finns hos en gård drar ändå ner marken omkring sig, och sänkan kan nå in på gårdens
    /// mark. Därför får de andra gårdarna samma sänka, speglad: där marken sjunker hos en sjunker den lika mycket hos
    /// alla inom ShareWithin rutor från stugan, och sedan allt mindre. Två speglade tjärnar hamnar då också på samma nivå.
    /// </summary>
    /// <summary>before är marken innan vattnet sjönk, och steps den med vattnet på sin nivå.</summary>
    private static void ShareHollows(int[] before, int[] steps, Terrain[] tiles, MapSymmetry symmetry, int width, int height, IReadOnlyList<TilePoint> starts)
    {
        int cw = width + 1, ch = height + 1;
        var sunk = (int[])steps.Clone();
        Sink(sunk, tiles, width, height, Terrain.Bog, rim: false);
        Sink(sunk, tiles, width, height, Terrain.Water, rim: true);
        var shared = (int[])steps.Clone();
        for (int cy = 0; cy < ch; cy++)
        for (int cx = 0; cx < cw; cx++)
        {
            int c = cy * cw + cx;
            if (sunk[c] >= before[c]) continue;
            for (int copy = 1; copy < MapPainter.Copies(symmetry); copy++)
            {
                var (qx, qy) = MapPainter.TurnFine(cx * 256L - 128, cy * 256L - 128, copy, symmetry, width, height);
                int mx = (int)((qx + 128) / 256), my = (int)((qy + 128) / 256);
                if (mx < 0 || my < 0 || mx >= cw || my >= ch) continue;
                // Räknat som gårdens mark räknas: i rutor åt det håll som är längst.
                long away = long.MaxValue;
                foreach (var s in starts)
                {
                    long dx = qx - (s.X + MapPainter.HouseSize / 2) * 256L, dy = qy - (s.Y + MapPainter.HouseSize / 2) * 256L;
                    (dx, dy) = (dx < 0 ? -dx : dx, dy < 0 ? -dy : dy);
                    long d = dx > dy ? dx : dy;
                    if (d < away) away = d;
                }
                int beyond = IntMath.Max(0, (int)(away / 256) - ShareWithin);
                int m = my * cw + mx;
                shared[m] = IntMath.Min(shared[m], sunk[c] + ShareFade * beyond);
            }
        }
        Array.Copy(shared, steps, steps.Length);
    }

    /// <summary>Inom så här många rutor från en stuga är sänkorna lika hos alla, och sedan avtar de med ShareFade steg per ruta.</summary>
    private const int ShareWithin = 12, ShareFade = 3;

    /// <summary>Mjuk övergång från 0 till 256 (smoothstep) för t från 0 till 256.</summary>
    internal static int Smooth(int t)
    {
        t = IntMath.Clamp(t, 0, 256);
        return t * t * (768 - 2 * t) >> 16;
    }

    /// <summary>
    /// Småkullar strödda över kartan, som i ett småländskt beteslandskap: i varje ruta av ett glest nät står en kulle
    /// eller ingen, på en plats, med en storlek och en höjd som bara beror på fröet. Där två går i varandra gäller
    /// den högsta. Kullarna är flacka nog att bygga på, men marken måste jämnas först.
    /// </summary>
    private sealed class Knolls
    {
        private int _spacing, _share, _minRadius, _maxRadius, _minHeight, _maxHeight;
        private uint _seed;

        public static Knolls Parse(JsonElement e, string id, uint mapSeed)
        {
            var k = new Knolls
            {
                _spacing = Int(e, "spacing", 9), _share = Int(e, "share", 60),
                _seed = e.TryGetProperty("seed", out var s) ? s.GetUInt32() : mapSeed + 31,
            };
            (k._minRadius, k._maxRadius) = Range(e, "radius", 3, 5);
            (k._minHeight, k._maxHeight) = Range(e, "height", 6, 12);
            if (k._spacing is < 4 or > 32 || k._share is < 1 or > 100 || k._minRadius < 2 || k._maxRadius > k._spacing || k._minRadius > k._maxRadius
                || k._minHeight < 1 || k._maxHeight > 64 || k._minHeight > k._maxHeight)
                throw new GameDataException($"{id}: knolls går inte ihop (radien ryms i spacing, höjden 1–64)");
            return k;

            static (int, int) Range(JsonElement e, string key, int low, int high) =>
                e.TryGetProperty(key, out var r) ? (r[0].GetInt32(), r[1].GetInt32()) : (low, high);
        }

        /// <summary>Tillägget i punkten (i 1/256 ruta), i 1/256 steg.</summary>
        public int At(long px, long py)
        {
            // Nätet börjar en bit utanför kartan, så att rutans nummer aldrig blir negativt.
            long size = _spacing * 256L;
            long gx = (px + 4 * size) / size, gy = (py + 4 * size) / size;
            int best = 0;
            for (long cy = gy - 1; cy <= gy + 1; cy++)
            for (long cx = gx - 1; cx <= gx + 1; cx++)
            {
                uint h = Hash((uint)cx, (uint)cy, _seed);
                if (h % 100 >= _share) continue;
                // Mitten ligger så att hela kullen ryms i sin ruta och grannarnas.
                long mx = (cx - 4) * size + (h >> 8 & 255) * size / 256, my = (cy - 4) * size + (h >> 16 & 255) * size / 256;
                int big = (int)(h >> 24 & 255);
                long rx = (_minRadius * 256L + (_maxRadius - _minRadius) * (long)big) , ry = rx * (176 + (Hash((uint)cx, (uint)cy, _seed + 7) & 63)) / 256;
                long dx = (px - mx) * 256 / rx, dy = (py - my) * 256 / ry;
                if (dx is > 256 or < -256 || dy is > 256 or < -256) continue;
                long d = IntMath.Sqrt(dx * dx + dy * dy);
                if (d >= 256) continue;
                // En stor kulle är också hög.
                int top = _minHeight * 256 + (_maxHeight - _minHeight) * big;
                int v = top * Smooth((int)(256 - d)) / 256;
                if (v > best) best = v;
            }
            return best;
        }

        private static uint Hash(uint x, uint y, uint seed)
        {
            uint h = seed * 2654435761u + x * 2246822519u + y * 3266489917u;
            h ^= h >> 15;
            h *= 2246822519u;
            h ^= h >> 13;
            h *= 3266489917u;
            h ^= h >> 16;
            return h;
        }
    }

    /// <summary>En kulle, en sänka, en ås, en backe eller ett plan i beskrivningen.</summary>
    private sealed class Feature
    {
        private enum Kind { Hill, Ridge, Slope, Flat }

        private Kind _kind;
        private int _amount;           // höjden i steg, negativ för en sänka eller en dal
        private BandShape? _band;
        private int _half;             // åsens halva bredd i 1/256 ruta
        private long _ax, _ay, _bx, _by;

        public int X { get; private set; }
        public int Y { get; private set; }
        public int Rx { get; private set; }
        public int Ry { get; private set; }
        public MapSymmetry? Symmetry { get; private init; }

        /// <summary>Ett plan lägger inget till: det jämnar ut det som redan ligger där.</summary>
        public bool Level => _kind == Kind.Flat;

        public static Feature Parse(JsonElement e, string id, int w, int h)
        {
            var f = new Feature { Symmetry = ParseSymmetry(e, id, w, h) };
            bool Ellipse(string key)
            {
                if (!e.TryGetProperty(key, out var el)) return false;
                (f.X, f.Y, f.Rx, f.Ry) = (el[0].GetInt32(), el[1].GetInt32(), el[2].GetInt32(), el[3].GetInt32());
                if (f.Rx is < 1 or > MapDef.MaxSize || f.Ry is < 1 or > MapDef.MaxSize) throw new GameDataException($"{id}: {key} {el} går inte att rita");
                return true;
            }
            int Amount(string key)
            {
                int a = e.GetProperty(key).GetInt32();
                return a is >= 1 and <= GameMap.MaxHeight ? a : throw new GameDataException($"{id}: {key} ska vara 1–{GameMap.MaxHeight} steg");
            }

            if (Ellipse("hill")) (f._kind, f._amount) = (Kind.Hill, Amount("height"));
            else if (Ellipse("hollow")) (f._kind, f._amount) = (Kind.Hill, -Amount("depth"));
            else if (Ellipse("flat")) f._kind = Kind.Flat;
            else if (e.TryGetProperty("ridge", out var r) || e.TryGetProperty("valley", out r))
            {
                var points = new List<TilePoint>();
                foreach (var p in r.EnumerateArray()) points.Add(new TilePoint(p[0].GetInt32(), p[1].GetInt32()));
                int width = e.TryGetProperty("width", out var wi) ? wi.GetInt32() : 6;
                if (points.Count < 2 || width is < 1 or > 64) throw new GameDataException($"{id}: åsen {r} går inte att rita");
                f._kind = Kind.Ridge;
                f._band = new BandShape(points, width, 0);
                f._half = width * 128;
                f._amount = e.TryGetProperty("ridge", out _) ? Amount("height") : -Amount("depth");
            }
            else if (e.TryGetProperty("slope", out var s))
            {
                f._kind = Kind.Slope;
                (f._ax, f._ay, f._bx, f._by) = (s[0].GetInt32() * 256L, s[1].GetInt32() * 256L, s[2].GetInt32() * 256L, s[3].GetInt32() * 256L);
                if (f._ax == f._bx && f._ay == f._by) throw new GameDataException($"{id}: backen {s} har ingen riktning");
                f._amount = Amount("height");
            }
            else throw new GameDataException($"{id}: heights behöver hill, hollow, ridge, valley, slope eller flat");
            return f;
        }

        public static MapSymmetry? ParseSymmetry(JsonElement e, string id, int w, int h) =>
            !e.TryGetProperty("symmetry", out var sy) ? null : sy.GetString() switch
            {
                "none" => MapSymmetry.None,
                "mirror" => MapSymmetry.Mirror,
                "mirror_both" => MapSymmetry.MirrorBoth,
                "half_turn" => MapSymmetry.HalfTurn,
                "quarter_turn" when w == h => MapSymmetry.QuarterTurn,
                var other => throw new GameDataException($"{id}: okänd symmetri {other} i heights"),
            };

        /// <summary>Tillägget i punkten, i 1/256 steg.</summary>
        public int At(long px, long py)
        {
            switch (_kind)
            {
                case Kind.Hill:
                {
                    long dx = (px - X * 256L) * 256 / Rx, dy = (py - Y * 256L) * 256 / Ry;
                    if (dx is > 65536 or < -65536 || dy is > 65536 or < -65536) return 0;
                    long d = IntMath.Sqrt(dx * dx + dy * dy) / 256;
                    return d >= 256 ? 0 : _amount * Smooth((int)(256 - d));
                }
                case Kind.Ridge:
                {
                    long d = _band!.ToMiddle(px, py);
                    return d >= _half ? 0 : _amount * Smooth((int)(256 - d * 256 / _half));
                }
                case Kind.Slope:
                {
                    long ux = _bx - _ax, uy = _by - _ay;
                    long along = ((px - _ax) * ux + (py - _ay) * uy) * 256 / (ux * ux + uy * uy);
                    return _amount * Smooth(along < 0 ? 0 : along > 256 ? 256 : (int)along);
                }
                default:
                    return 0;
            }
        }
    }
}
