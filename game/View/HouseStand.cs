using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;

namespace Hallonkriget.Game.View;

/// <summary>
/// Hur ett hus står i en backe. På en småländsk gård planas inte tomten: marken går som den gick, och det enda som är vågrätt
/// är själva huset. Det står på den högsta punkten under sig, på en stenfot som är så hög som backen kräver på de andra sidorna.
/// Har tomten flera hus (ladugården och silon, kvarnen och boden) får vart och ett sin egen fot på sin egen höjd. Allt annat,
/// som vedtravar, kärror, staket och hinkar, står direkt på marken, var sak för sig på höjden just där.
///
/// Ett öppet skjul (vedboden, svinstian) går man rakt in i. Det står med öppningen i marknivå, och bakväggen och gavlarna får
/// gå in i backen. Ett hus bild klipps aldrig av marken.
///
/// Simuleringen jämnar marken under ett bygge (GameState.Ground.cs), och den tiden tar det. I bild är det grunden som läggs.
/// Vyn läser därför marken som den låg innan någon grävde (Relief), och den ändras aldrig.
///
/// Klassen räknar ut höjderna en gång för en plats och gör näten som vyn ritar: marken på tomten, foten, och huset med
/// sakerna. Punkter är räknade från fotavtryckets nedre vänstra hörn på marken. Näten är redan lyfta. Det som ligger på marken
/// (Laid) ritas från hörnet, och det som står (Picture, Foot) från punkten Front rakt ovanför det, där det sorteras.
/// Noderna ska inte följa marken själva (Lay.ILiftsItself). Utan karta (menyns bild) är marken platt.
/// </summary>
public sealed class HouseStand
{
    /// <summary>Så mycket sten syns alltid mellan väggen och marken där ett hus i en backe står lägst, i världspixlar: ett skift.</summary>
    private const float Dry = 9;

    /// <summary>Så hög är en trappsten, i världspixlar. Ligger marken olika högt längs öppningen i ett skjul är det högst två sådana upp till golvet.</summary>
    private const float Stair = 11;

    /// <summary>Så långt fram ligger varje sten från den ovanför, och så mycket bredare är den åt vardera hållet.</summary>
    private const float Tread = 11, Wider = 5;

    /// <summary>Så nära framväggens fot hör en sak till väggen, i världspixlar.</summary>
    private const float Near = 16;

    /// <summary>Lägre fot än så här syns inte: husets egen bild har redan en låg stenfot.</summary>
    private const float Least = 1.5f;

    /// <summary>Så breda är spalterna som ett nät delas i där det ska följa marken, i världspixlar.</summary>
    private const float Fine = 10, Coarse = 32;

    private static readonly Color Lit = Colors.White, Shade = new(0.74f, 0.72f, 0.76f), Eave = new(0.80f, 0.79f, 0.81f);

    private readonly HouseArt _art;
    private readonly Vector2 _corner;
    private readonly HouseBit[] _houses;
    private readonly float[] _level;
    private readonly float _low;

    public HouseStand(HouseArt art, Vector2 corner)
    {
        (_art, _corner) = (art, corner);
        var houses = _houses = art.Look.Bits.Where(b => b.IsHouse).ToArray();
        _level = new float[houses.Length];
        _low = float.MaxValue;
        float highest = float.MinValue;
        for (int i = 0; i < houses.Length; i++)
        {
            float top = float.MinValue, low = float.MaxValue, front = float.MinValue;
            foreach (var (at, isSide) in Around(houses[i]))
            {
                float up = Ground(at);
                (top, low) = (Mathf.Max(top, up), Mathf.Min(low, up));
                if (!isSide) front = Mathf.Max(front, up);
            }
            if (houses[i].Open is { } gap)
            {
                var ground = Along(houses[i], gap.From, gap.To).Select(Ground).ToList();
                top = Mathf.Min(ground.Max(), ground.Min() + 2 * Stair);
            }
            else if (!houses[i].Leans) top += Mathf.Clamp((top - low) / 2, 0, Mathf.Max(0, Dry - houses[i].Plinth));
            _level[i] = top;
            _low = Mathf.Min(_low, low);
            highest = Mathf.Max(highest, Mathf.Max(top, front));
        }
        if (art.Look.Together && _level.Length > 0) Array.Fill(_level, _level.Max());
        // Det som inte har något hus, som en åker, sorteras där marken ligger
        Front = -art.Foot - (houses.Length > 0 ? highest : Ground(new Vector2(art.Look.Size.X / 2, -art.Foot)));
    }

    /// <summary>Syns en vara i bilden just nu? Null när ingen gör det: under bygget, och för huset man håller i.</summary>
    public Func<Ware, bool>? Shows { private get; set; }

    /// <summary>Var huset sorteras bland det som står på marken: framväggens fot, lyft så att den som går framför den alltid är framför.</summary>
    public float Front { get; }

    /// <summary>Hur många världspixlar marken är lyft i en punkt på tomten.</summary>
    public float Ground(Vector2 at) => Lay.Height(_corner + at);

    /// <summary>Hur mycket en punkt i bilden är lyft: husets nivå, eller marken där saken står. bit är numret i husmatt.json, -1 för det som ligger på marken.</summary>
    public float Up(int bit, Vector2 at) => bit < 0 || bit >= _art.Look.Bits.Length ? Ground(at) : Up(_art.Look.Bits[bit], at);

    /// <summary>En punkt i bilden där den syns när huset står i backen.</summary>
    public Vector2 Seen(int bit, Vector2 at) => new(at.X, at.Y - Up(bit, at));

    /// <summary>Nivån som hus nummer house på tomten står på, i kolumnen x. Den är densamma överallt, utom för det som lutar med marken.</summary>
    public float Level(int house, float x)
    {
        if (_houses.Length == 0 || _houses[Mathf.Clamp(house, 0, _houses.Length - 1)] is not { Leans: true } b) return Level(house);
        Vector2 from = b.Walls[0].From, to = b.Walls[^1].To;
        return Ground(from.Lerp(to, Mathf.Clamp((x - from.X) / (to.X - from.X), 0, 1)));
    }

    /// <summary>Nivån som hus nummer house på tomten står på. För det som lutar är det där det är högst.</summary>
    public float Level(int house) => _level.Length == 0 ? 0 : _level[Mathf.Clamp(house, 0, _level.Length - 1)];

    /// <summary>Hur högt en punkt vid huset ligger under dess golv: så mycket längre upp är det till väggen och taket.</summary>
    public float Under(Vector2 at, int house = 0) => _level.Length == 0 ? 0 : Level(house, at.X) - Ground(at);

    /// <summary>Hur mycket en punkt på en bit är lyft.</summary>
    public float Up(HouseBit b, Vector2 at)
    {
        if (b.IsHouse) return Level(b.House, at.X);
        if (b.IsGround || b.Feet.Length == 0) return Ground(at);
        if (b.Feet.Length == 1) return Mathf.Min(Ground(b.Feet[0]), AtWall(b.Feet[0]));
        Vector2 from = b.Feet[0], to = b.Feet[1];
        // Det som är brett följer marken i sidled, som ett staket gör
        return Mathf.Abs(to.X - from.X) < 6 ? (Ground(from) + Ground(to)) / 2 : Ground(from.Lerp(to, Mathf.Clamp((at.X - from.X) / (to.X - from.X), 0, 1)));
    }

    /// <summary>
    /// Så högt får det stå som är ställt vid en framvägg. Bredvid öppningen i ett skjul går väggen in i backen men syns ändå ända
    /// ner till golvet, och då står lådan vid väggens fot: på marken där skulle den hänga mitt på väggen.
    /// </summary>
    private float AtWall(Vector2 foot)
    {
        for (int i = 0; i < _houses.Length; i++)
        {
            if (_houses[i].Open is null || _houses[i].Walls is not [var (from, to, _), ..] || foot.X < from.X || foot.X > to.X) continue;
            if (foot.Y - Mathf.Lerp(from.Y, to.Y, (foot.X - from.X) / (to.X - from.X)) is > -4 and < Near) return _level[i];
        }
        return float.MaxValue;
    }

    /// <summary>Där farstutrapporna ligger på marken, för dem som inte ska stå på dem.</summary>
    public IEnumerable<Rect2> StairRoom()
    {
        for (int i = 0; i < _houses.Length; i++)
        {
            if (_houses[i].Step is not { } step || Stones(step.At, _level[i]) is not (> 0 and var n)) continue;
            float half = step.Half + Wider * n;
            yield return new Rect2(step.At.X - half, step.At.Y, half * 2, Tread * n);
        }
    }

    /// <summary>Så högt över marken är stenen som ligger där, eller noll bredvid trappan.</summary>
    public float OnStairs(Vector2 at)
    {
        for (int i = 0; i < _houses.Length; i++)
        {
            if (_houses[i].Step is not { } step || Stones(step.At, _level[i]) is not (> 0 and var n)) continue;
            int nr = Mathf.CeilToInt((at.Y - step.At.Y) / Tread);
            if (nr < 1 || nr > n || Mathf.Abs(at.X - step.At.X) > step.Half + Wider * nr) continue;
            var (foot, tall) = Step(step.At, _level[i], nr, n);
            return Mathf.Max(0, at.Y - Ground(at) - (foot - tall + 6));
        }
        return 0;
    }

    /// <summary>Var sten nummer nr har sin framkant i bild, och hur hög den är med ytan ovanpå.</summary>
    private (float Foot, float Tall) Step(Vector2 at, float level, int nr, int n)
    {
        var last = at + new Vector2(0, Tread * n);
        float from = at.Y - level, to = last.Y - Ground(last);
        return (Mathf.Lerp(from, to, nr / (float)n), Mathf.Clamp((to - from) / n + 8, 14, Stone.Rows[_art.IsBigFarm ? "trappa_storgarden" : "trappa_torpet"].Size.Y));
    }

    /// <summary>Punkter runt ett hus fot, tätt nog för att ingen knöl ska gömma sig emellan, och hörnet bakom som inte syns.</summary>
    private static IEnumerable<(Vector2 At, bool Side)> Around(HouseBit b)
    {
        foreach (var (from, to, side) in b.Walls)
        {
            int n = Mathf.Max(1, Mathf.CeilToInt(from.DistanceTo(to) / Coarse));
            for (int i = 0; i <= n; i++) yield return (from.Lerp(to, i / (float)n), side);
        }
        if (b.Walls.Length == 2 && b.Walls[1].Side) yield return (b.Walls[0].From + b.Walls[1].To - b.Walls[1].From, true);
    }

    /// <summary>Punkter längs framväggens fot mellan två kolumner av bilden.</summary>
    private static IEnumerable<Vector2> Along(HouseBit b, float from, float to)
    {
        int n = Mathf.Max(1, Mathf.CeilToInt((to - from) / Fine));
        for (int i = 0; i <= n; i++)
        {
            var (a, z, _) = b.Walls[0];
            yield return a.Lerp(z, (Mathf.Lerp(from, to, i / (float)n) - a.X) / (z.X - a.X));
        }
    }

    // ---- Näten ----

    /// <summary>
    /// Ger en nod sitt nät, som bara den har sedan. C# släpper det genast, så att nätet försvinner med noden och inte först när
    /// skräpsamlaren går. En gård har hundratals.
    /// </summary>
    internal static void Give(MeshInstance2D node, Mesh? mesh)
    {
        node.Mesh = mesh;
        mesh?.Dispose();
    }

    /// <summary>
    /// Huset och sakerna i ett nät, ur arket med storleken size (2×). CUSTOM0 är var i bilden punkten satt innan den lyftes, hur
    /// högt över foten den är och var i sidled: det husets skuggare behöver för fönstren och solen.
    /// </summary>
    public ArrayMesh Picture(HouseLook look, Vector2 size) => Picture(look, look.Bits, size);

    /// <summary>Bara några av bitarna, för bygget som ställer dit dem en och en. down är var noden sitter, om den inte sorteras som huset.</summary>
    public ArrayMesh Picture(HouseLook look, IEnumerable<HouseBit> bits, Vector2 size, float? down = null)
    {
        var net = new Net();
        foreach (var b in bits)
        {
            if (b.Ware is { } own && !IsShown(own)) continue;
            if (!b.IsGround) Add(net, look, b, size);
            foreach (var piece in b.Goods)
                if (IsShown(piece.Ware!)) Add(net, look, piece, size);
        }
        return net.Mesh(down ?? Front);
    }

    public bool IsShown(Ware ware) => Shows?.Invoke(ware) == true;

    /// <summary>En yta av tomtens bild som hör till ett hus, utan bild: bygget lägger stommen och det färdiga huset på den.</summary>
    public ArrayMesh Blank(HouseLook look, int house, Rect2 place)
    {
        var net = new Net();
        Rigid(net, look, look.Bits.First(b => b.House == house), place, Vector2.Zero, Vector2.One);
        return net.Mesh(Front);
    }

    private void Add(Net net, HouseLook look, HouseBit b, Vector2 size)
    {
        if (b.IsHouse)
        {
            Rigid(net, look, b, b.Place, b.Sheet.Position, size);
            return;
        }
        var place = b.Place;
        int n = b.Feet.Length < 2 ? 1 : Mathf.Max(1, Mathf.CeilToInt(place.Size.X / Coarse));
        for (int i = 0; i <= n; i++)
        {
            float x = place.Position.X + place.Size.X * i / n, up = Up(b, new Vector2(x, 0));
            Corner(net, look, b, new Vector2(x, place.Position.Y), b.Climbs ? Level(0, x) : up, b.Sheet.Position, size);
            Corner(net, look, b, new Vector2(x, place.End.Y), up, b.Sheet.Position, size);
            if (i > 0) net.Join();
        }
    }

    private void Corner(Net net, HouseLook look, HouseBit b, Vector2 at, float up, Vector2 sheet, Vector2 size)
    {
        float foot = b.IsHouse && b.Walls.Length > 0 ? b.Walls[0].From.Y : b.Feet.Length > 0 ? b.Feet[0].Y : b.Place.End.Y;
        net.Add(new Vector2(at.X, at.Y - up), (sheet + at - b.At) * 2 / size, new Vector4(at.X, look.Size.Y + at.Y, foot - at.Y, (at.X / look.Size.X - 0.5f) * 1.5f));
    }

    /// <summary>Huset är styvt och vågrätt. Det som lutar delas i spalter, som följer marken var för sig.</summary>
    private void Rigid(Net net, HouseLook look, HouseBit b, Rect2 place, Vector2 sheet, Vector2 size)
    {
        int n = b.Leans ? Mathf.Max(1, Mathf.CeilToInt(place.Size.X / Coarse)) : 1;
        for (int i = 0; i <= n; i++)
        {
            float x = place.Position.X + place.Size.X * i / n, up = Level(b.House, x);
            Corner(net, look, b, new Vector2(x, place.Position.Y), up, sheet, size);
            Corner(net, look, b, new Vector2(x, place.End.Y), up, sheet, size);
            if (i > 0) net.Join();
        }
    }

    /// <summary>
    /// En bild som ligger på marken: tomtens nötta jord, eller pinnarna och snöret. place är var den ligger, och den delas i
    /// rutor som var och en följer marken. CUSTOM0 är platsen på marken i rutor och hur långt det är kvar till fotavtryckets underkant.
    /// </summary>
    public static ArrayMesh Laid(Vector2 corner, Rect2 place, bool fades) => Laid(corner, Vector2.Zero, Vector2.One, at => place.Position + at * place.Size, place.Size, fades);

    /// <summary>Den avbanade jorden där hus nummer house ska stå: en fläck ur bilden med foten (Stone), utdragen över golvet.</summary>
    public ArrayMesh Soil(int house)
    {
        var b = _art.Look.Bits.First(q => q.House == house);
        Vector2 left = b.Walls[0].From, right = left, back = new(0, 0);
        foreach (var (from, to, side) in b.Walls)
        {
            right = side ? right : to.X > right.X ? to : right;
            if (side) back = to - right;
        }
        if (back.Y > -20) back = new Vector2(16, -44);
        // Lite utanför väggarna åt alla håll
        Vector2 across = (right - left) * 0.07f, along = back * 0.12f;
        (left, right, back) = (left - across - along, right + across - along, back + along * 2);
        var (at, size) = (Stone.Rows["jord"], Stone.Size);
        return Laid(_corner, at.Position / size, at.Size / size, p => left + (right - left) * p.X + back * (1 - p.Y), new Vector2(right.X - left.X, -back.Y), false);
    }

    private static ArrayMesh Laid(Vector2 corner, Vector2 uv, Vector2 uvSize, Func<Vector2, Vector2> where, Vector2 extent, bool fades)
    {
        var net = new Net();
        int w = Mathf.Max(1, Mathf.CeilToInt(extent.X / Coarse)), h = Mathf.Max(1, Mathf.CeilToInt(extent.Y / Coarse));
        for (int y = 0; y <= h; y++)
        for (int x = 0; x <= w; x++)
        {
            var part = new Vector2(x / (float)w, y / (float)h);
            var at = where(part);
            var ground = (corner + at) / WorldView.Tile;
            net.Add(at - new Vector2(0, Lay.Height(corner + at)), uv + part * uvSize, new Vector4(ground.X, ground.Y, fades ? -at.Y : 1000, at.X));
        }
        net.Grid(w, h);
        return net.Mesh();
    }

    // ---- Foten ----

    /// <summary>Behövs någon fot alls? På plan mark räcker den som är målad på huset.</summary>
    public bool HasFoot => _art.Look.Bits.Any(b => b.IsHouse && !b.Leans && Around(b).Any(p => Level(b.House) - Ground(p.At) > Least));

    /// <summary>
    /// Stenfoten under tomtens hus, med gräset längs marken och trappstenarna vid dörren. share är hur mycket av den som är
    /// lagd, 0 till 1: den växer från det lägsta hörnet, i vågräta skift. Null när det inte finns något att visa.
    /// </summary>
    /// <param name="down">Var noden sitter, om den inte sorteras som huset.</param>
    public ArrayMesh? Foot(float share = 1, float? down = null)
    {
        var net = new Net();
        foreach (var b in _art.Look.Bits)
            if (b.IsHouse && !b.Leans) Foot(net, b, share);
        return net.IsEmpty ? null : net.Mesh(down ?? Front);
    }

    private void Foot(Net net, HouseBit b, float share)
    {
        float level = Level(b.House), top = Mathf.Lerp(_low, level, share), along = Mathf.PosMod(_corner.X * 0.37f + _corner.Y * 0.61f, Stone.Period);
        var stone = Stone.Rows[_art.IsBigFarm ? "storgarden" : "torpet"];
        foreach (var (from, to, side) in b.Walls)
        {
            float length = from.DistanceTo(to);
            if (length < 0.5f) continue;
            int n = Mathf.Max(1, Mathf.CeilToInt(length / Fine));
            float Depth(float t) => Mathf.Max(0, top - Ground(from.Lerp(to, t)));
            var tone = side ? Shade : Lit;
            for (int i = 0; i < n; i++)
            {
                float t0 = i / (float)n, t1 = (i + 1f) / n, d0 = Depth(t0), d1 = Depth(t1);
                if (Mathf.Max(d0, d1) <= Least) continue;
                // Skuggan av huset överst, och sedan stenen ner till marken
                Span(t0, t1, Mathf.Min(d0, -1), Mathf.Min(d1, -1), Mathf.Min(d0, 7), Mathf.Min(d1, 7), tone * Eave, tone);
                Span(t0, t1, Mathf.Min(d0, 7), Mathf.Min(d1, 7), d0 + 1, d1 + 1, tone, tone);
            }
            along += length;

            // En yta mellan två höjder under husets golv, räknat från det som är lagt
            void Span(float t0, float t1, float a0, float a1, float b0, float b1, Color above, Color below)
            {
                Vector2 p = from.Lerp(to, t0), q = from.Lerp(to, t1);
                float u0 = along + length * t0, u1 = along + length * t1, gone = level - top;
                At(p, u0, a0, above);
                At(p, u0, b0, below);
                At(q, u1, a1, above);
                At(q, u1, b1, below);
                net.Join();
                void At(Vector2 on, float u, float down, Color c) => net.Add(new Vector2(on.X, on.Y - top + down), Stone.Uv(stone, u, gone + down), About(on, down), c with { A = 1 });
            }
        }
        Corners(net, b, top);
        foreach (var (from, to, side) in b.Walls) Grass(net, from, to, side, top);
        if (share >= 1 && b.Step is { } step) Steps(net, step.At, step.Half, level);
    }

    private Vector4 About(Vector2 on, float down) => new(-1000, -1000, -down, (on.X / _art.Look.Size.X - 0.5f) * 1.5f);

    /// <summary>Tuschstrecken i hörnen, där en vägg börjar, slutar eller viker av mot gaveln.</summary>
    private void Corners(Net net, HouseBit b, float top)
    {
        for (int k = 0; k <= b.Walls.Length; k++)
        {
            var before = k > 0 ? b.Walls[k - 1] : default;
            var after = k < b.Walls.Length ? b.Walls[k] : default;
            bool joined = k > 0 && k < b.Walls.Length && before.To.DistanceTo(after.From) < 1;
            if (joined && before.Side == after.Side) continue;
            if (k > 0) Line(before.To);
            if (!joined && k < b.Walls.Length) Line(after.From);
        }

        void Line(Vector2 at)
        {
            float deep = top - Ground(at);
            if (deep <= Least) return;
            var ink = Stone.Rows["blick"].GetCenter() / Stone.Size;
            foreach (float x in new[] { -0.6f, 0.6f })
            {
                net.Add(new Vector2(at.X + x, at.Y - top - 1), ink, About(at, 0), Lit);
                net.Add(new Vector2(at.X + x, at.Y - top + deep), ink, About(at, deep), Lit);
            }
            net.Join();
        }
    }

    /// <summary>Så många stenar trappan har. Ingen alls där dörren sitter nästan i höjd med marken.</summary>
    private int Stones(Vector2 at, float level) => level - Ground(at) is var high and >= 5 ? Mathf.Max(1, Mathf.CeilToInt((high - 1) / Stair)) : 0;

    /// <summary>
    /// Farstutrappan: så många stenar som behövs nedanför dörren eller husets egen trappa, när den sitter högre än marken. Bilden har en hög sten: mitten
    /// av framsidan tas bort för en lägre, och mitten i sidled dras ut för en bred port.
    /// </summary>
    private void Steps(Net net, Vector2 at, float half, float level)
    {
        const float end = 14, bottom = 6;
        int n = Stones(at, level);
        if (n == 0) return;
        var row = Stone.Rows[_art.IsBigFarm ? "trappa_storgarden" : "trappa_torpet"];
        float from = at.Y - level;
        for (int i = 1; i <= n; i++)
        {
            float wide = half + Wider * i;
            var (foot, tall) = Step(at, level, i, n);
            var across = new[] { (-wide, 0), (end - wide, end), (wide - end, row.Size.X - end), (wide, row.Size.X) };
            var down = new[] { (foot - tall, 0), (foot - bottom, tall - bottom), (foot - bottom, row.Size.Y - bottom), (foot, row.Size.Y) };
            for (int x = 1; x < across.Length; x++)
            for (int y = 1; y < down.Length; y += 2)
            {
                foreach (var (dx, u) in new[] { across[x - 1], across[x] })
                foreach (var (dy, v) in new[] { down[y - 1], down[y] })
                    net.Add(new Vector2(at.X + dx, dy), (row.Position + new Vector2(u, v)) / Stone.Size, About(at, dy - from), Lit);
                net.Join();
            }
        }
    }

    /// <summary>Gräset som står upp framför stenen, så att foten inte slutar tvärt mot marken.</summary>
    private void Grass(Net net, Vector2 from, Vector2 to, bool side, float top)
    {
        var row = Stone.Rows["gras"];
        float length = from.DistanceTo(to), line = Stone.GrassLine;
        if (!side)
        {
            int n = Mathf.Max(1, Mathf.CeilToInt(length / Fine));
            float before = 0;
            for (int i = 0; i <= n; i++)
            {
                var at = from.Lerp(to, i / (float)n);
                float ground = Ground(at), here = Mathf.SmoothStep(1, 6, top - ground), u = (_corner.X + at.X) * 1.13f;
                var tone = new Color(1, 1, 1, here);
                net.Add(new Vector2(at.X, at.Y - ground - line + 2), Stone.Uv(row, u, 0), About(at, 0), tone);
                net.Add(new Vector2(at.X, at.Y - ground - line + 2 + row.Size.Y), Stone.Uv(row, u, row.Size.Y), About(at, 0), tone);
                if (i > 0 && (here > 0 || before > 0)) net.Join();
                before = here;
            }
            return;
        }
        // Längs gaveln går marken snett bakåt i bilden: en tuva här och där, bakifrån och fram
        for (float s = length - 6; s > 0; s -= 15)
        {
            var at = from.Lerp(to, s / length);
            float ground = Ground(at), here = Mathf.SmoothStep(3, 9, top - ground), u = (_corner.X + at.X + s * 5.3f) * 1.13f;
            if (here <= 0) continue;
            foreach (float x in new[] { -8f, 8f })
            foreach (float y in new[] { 0f, row.Size.Y })
                net.Add(new Vector2(at.X + x, at.Y - ground - line + 3 + y), Stone.Uv(row, u + x, y), About(at, 0), new Color(0.9f, 0.9f, 0.9f, here));
            net.Join();
        }
    }

    /// <summary>Bilden med foten (art/terrain/husfot.py) och dess rader, i världspixlar.</summary>
    public static class Stone
    {
        private static Dictionary<string, Rect2>? _rows;

        /// <summary>Raderna går kant i kant efter så här många världspixlar.</summary>
        public const float Period = 256;

        /// <summary>Så långt ner i sin rad står gräset på marken.</summary>
        public static float GrassLine { get; private set; }

        public static Texture2D Texture => Pictures.Get("res://art/terrain/husfot@2x.png");
        public static Vector2 Size { get; private set; }

        public static Dictionary<string, Rect2> Rows
        {
            get
            {
                if (_rows is not null) return _rows;
                using var file = JsonDocument.Parse(FileAccess.GetFileAsString("res://art/terrain/husfot.json"));
                var rows = file.RootElement.EnumerateObject().ToDictionary(p => p.Name, p => new Rect2(p.Value[0].GetSingle(), p.Value[1].GetSingle(), p.Value[2].GetSingle(), p.Value[3].GetSingle()));
                GrassLine = file.RootElement.GetProperty("gras")[4].GetSingle();
                Size = Texture.GetSize() / 2;
                return _rows = rows;
            }
        }

        internal static Vector2 Uv(Rect2 row, float along, float down) => new(along / Period, (row.Position.Y + Mathf.Clamp(down, 0.5f, row.Size.Y - 0.5f)) / Size.Y);
    }

    /// <summary>Ett nät under arbete.</summary>
    private sealed class Net
    {
        private readonly List<Vector2> _at = new(), _uv = new();
        private readonly List<float> _about = new();
        private readonly List<Color> _tone = new();
        private readonly List<int> _indices = new();

        public bool IsEmpty => _indices.Count == 0;

        public void Add(Vector2 at, Vector2 uv, Vector4 about, Color? tone = null)
        {
            _at.Add(at);
            _uv.Add(uv);
            _about.AddRange(new[] { about.X, about.Y, about.Z, about.W });
            _tone.Add(tone ?? Colors.White);
        }

        /// <summary>En fyrkant av de fyra senaste punkterna: två till vänster och två till höger, var för sig uppifrån och ner.</summary>
        public void Join()
        {
            int i = _at.Count - 4;
            _indices.AddRange(new[] { i, i + 2, i + 3, i, i + 3, i + 1 });
        }

        /// <summary>Alla punkter som ett rutnät, rad för rad.</summary>
        public void Grid(int w, int h)
        {
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int i = y * (w + 1) + x;
                _indices.AddRange(new[] { i, i + 1, i + w + 2, i, i + w + 2, i + w + 1 });
            }
        }

        /// <summary>Nätet, räknat från punkten down under hörnet det byggdes från.</summary>
        public ArrayMesh Mesh(float down = 0)
        {
            for (int i = 0; down != 0 && i < _at.Count; i++) _at[i] -= new Vector2(0, down);
            var arrays = new Godot.Collections.Array();
            arrays.Resize((int)Godot.Mesh.ArrayType.Max);
            arrays[(int)Godot.Mesh.ArrayType.Vertex] = _at.ToArray();
            arrays[(int)Godot.Mesh.ArrayType.TexUV] = _uv.ToArray();
            arrays[(int)Godot.Mesh.ArrayType.Color] = _tone.ToArray();
            arrays[(int)Godot.Mesh.ArrayType.Custom0] = _about.ToArray();
            arrays[(int)Godot.Mesh.ArrayType.Index] = _indices.ToArray();
            var mesh = new ArrayMesh();
            if (_indices.Count > 0)
                mesh.AddSurfaceFromArrays(Godot.Mesh.PrimitiveType.Triangles, arrays, null, null, (Godot.Mesh.ArrayFormat)((long)Godot.Mesh.ArrayCustomFormat.RgbaFloat << (int)Godot.Mesh.ArrayFormat.FormatCustom0Shift));
            return mesh;
        }
    }
}
