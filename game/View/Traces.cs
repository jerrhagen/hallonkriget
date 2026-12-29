using System;
using System.Collections.Generic;
using Godot;
using Hallonkriget.Game.Net;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Map;
using static Hallonkriget.Game.View.WorldView;

namespace Hallonkriget.Game.View;

/// <summary>
/// Spår efter det som har hänt: gräset ligger ner där en armé har gått och där det var slagsmål, och allt på hjul lämnar hjulspår
/// (Rut). Allt bleknar med tiden.
///
/// Spåren räknas ur simuleringens tick, inte ur vad kameran såg, så de ligger på samma ställen hos alla. En ensam man syns knappt,
/// trettio man i rad gör en bred gata. Den som laddar en sparad match börjar med rent gräs: spåren sparas inte.
///
/// Inget kommer i hopp. Gräset läggs ner lite i varje tick där personen går, och hjulspåret dras ut efter hjulet i varje bildruta:
/// den sista biten, från det senast lagda till hjulet, ritas för sig (Tips) tills den är lång nog att läggas i marken.
///
/// Marken är delad i bitar om åtta rutor. En bit ritas om bara när något i den har ändrats, och den som är tom ritas inte alls.
/// Allt gräs i en bit är ett ritat ting och alla hjulspår ett till.
/// </summary>
public partial class Traces : Node2D, Lay.IDrawsWholeMap
{
    private const int Chunk = 8, Cells = 2, Second = GameState.TicksPerSecond;

    /// <summary>Så länge ligger gräset som har trampats av många, och hjulspåren, i tick.</summary>
    private const int GrassLife = 260 * Second, TrackLife = 170 * Second;

    /// <summary>Så mycket av gräset trycker den som går över en cell ner, och en strid på fläcken i varje tick.</summary>
    private const float Step = 0.17f, Struggle = 0.012f, CellSize = Tile / (float)Cells;

    /// <summary>Mellan två lagda punkter i ett hjulspår: så långt rakt fram, men kortare i en sväng.</summary>
    private const float LongPiece = 28, ShortPiece = 7, Bend = 0.05f;

    /// <summary>Hjulspårens bild (art/terrain/hjulspar.py): så långt är bandet innan det börjar om, och så högt är vart och ett av de två.</summary>
    private const float BandLength = 256, BandHeight = 16;

    private readonly IMatch _match;
    private readonly MarkField _field;
    private readonly Eyesight _eyes;
    private readonly Patch?[] _patches;
    private readonly int _wide, _high;
    private readonly Dictionary<int, Vector2> _at = new();
    private readonly List<Rut> _ruts = new();
    private readonly Tips _tips;
    private readonly Texture2D _bands;

    public Traces(IMatch match, MarkField field, Eyesight eyes)
    {
        (_match, _field, _eyes) = (match, field, eyes);
        Name = "Spar_efter";
        Material = new ShaderMaterial { Shader = Pictures.Shader("spar") };
        TextureFilter = TextureFilterEnum.LinearWithMipmaps;
        TextureRepeat = TextureRepeatEnum.Enabled;
        _bands = Pictures.Get("res://art/terrain/hjulspar@2x.png");
        var map = match.State.Map;
        (_wide, _high) = ((map.Width + Chunk - 1) / Chunk, (map.Height + Chunk - 1) / Chunk);
        _patches = new Patch?[_wide * _high];
        AddChild(_tips = new Tips(this));
    }

    private GameState State => _match.State;

    public void Tick()
    {
        int now = State.TickCount;
        foreach (var p in State.People)
        {
            if (p.Unit < 0 || p.Inside || !_eyes.Sees(p.Tile))
            {
                _at.Remove(p.Id);
                continue;
            }
            if (p.CombatTicks > 0 && (now + p.Id) % 6 == 0)
            {
                var r = new TileRandom(p.Id, now, 120 + TerrainProps.Salt);
                Tread(TileCenter(p.Tile) + new Vector2(r.Range(-50, 50), r.Range(-40, 40)), Vector2.Right.Rotated(r.Range(-1.4f, 1.4f)), Struggle * 6, now);
            }
            if (Wagon.Of(State.Data.Units[p.Unit].Id) is not null) continue;
            var at = PersonView.StandsAt(p);
            // Den som inte har rört sig alls är de flesta
            if (_at.TryGetValue(p.Id, out var last) && last == at) continue;
            _at[p.Id] = at;
            float far = last.DistanceTo(at);
            // Alla går inte i samma fotspår
            var lane = new Vector2(p.Id * 7 % 11 - 5, p.Id * 5 % 9 - 4) * 6;
            if (far < Tile) Tread(at + lane, at - last, Step * far / CellSize, now);
        }
        // En bit i taget bleknar: en gång i sekunden räcker, och de turas om
        for (int i = now % Second; i < _patches.Length; i += Second)
            if (_patches[i] is { } patch && patch.Fade(now)) _patches[i] = null;
    }

    // ---- Gräset ----

    private void Tread(Vector2 at, Vector2 way, float strength, int now)
    {
        if (!State.Map.Inside(TileAt(at))) return;
        PatchAt(at).Tread(Mathf.FloorToInt(at.X / CellSize), Mathf.FloorToInt(at.Y / CellSize), way.Normalized(), strength, now);
    }

    /// <summary>Ligger gräset fritt här? Stigar, åkrar och tomter har sin egen yta.</summary>
    private bool IsGrass(Vector2 at)
    {
        var p = TileAt(at);
        var map = State.Map;
        return map.Inside(p) && map.TerrainAt(p) is Terrain.Clearing or Terrain.Meadow && !map.IsTrodden(p) && map.OccupantAt(p) == 0 && _field.Sample(at / Tile, Ground.Path) <= 0.35f;
    }

    // ---- Hjulen ----

    /// <summary>Ett nytt ekipage på hjul. narrow är smala hjul, och one ett enda spår i stället för två.</summary>
    public Rut Open(bool narrow, bool one)
    {
        var rut = new Rut(this, narrow, one);
        _ruts.Add(rut);
        return rut;
    }

    /// <summary>
    /// Spåret efter ett ekipage. Den som kör det säger var hjulen står, på marken: en gång per tick det som alla ser lika (Roll),
    /// och i varje bildruta var de ritas just då (Reach). Båda säger det närmaste hjulet, det bortre och åt vilket håll de rullar.
    /// </summary>
    public sealed class Rut
    {
        private readonly Traces _all;
        private readonly bool _narrow, _one;
        private Stop _near, _far;

        /// <summary>Var hjulen var i det senaste ticket, lika hos alla, och var de ritas just nu.</summary>
        private Stop _nearNow, _farNow, _nearTip, _farTip;
        private Vector2 _way;
        private int _stood;

        internal Rut(Traces all, bool narrow, bool one) => (_all, _narrow, _one) = (all, narrow, one);

        internal bool Down { get; private set; }

        /// <summary>
        /// Hjulen har rullat hit. Det ska vara det ställe som ekipaget står på i bild när ticket börjar, inte dit det är på väg:
        /// annars ligger spåret framför hjulet.
        /// </summary>
        public void Roll(Vector2 near, Vector2 far, Vector2 way)
        {
            way = way.Normalized();
            int now = _all.State.TickCount;
            if (!Down)
            {
                Down = true;
                (_near, _far, _way, _stood) = (_all.StopAt(near, way, 0, now), _all.StopAt(far, way, 0, now), way, 0);
                (_nearNow, _farNow, _nearTip, _farTip) = (_near, _far, _near, _far);
                return;
            }
            float gone = (near + far).DistanceTo(_near.At + _far.At) / 2;
            _stood = _nearNow.At == near ? _stood + 1 : 0;
            bool turns = Mathf.Abs(_way.AngleTo(way)) > Bend;
            if (gone >= LongPiece || gone >= ShortPiece && turns || gone > 1 && _stood > 5) Put(near, far, way, gone, now);
            (_nearNow, _farNow) = (_nearTip, _farTip) = Tip(near, far, way);
            _all._tips.QueueRedraw();
        }

        /// <summary>Hjulen ritas här just nu. Det syns bara, och ändrar inte spåret som blir kvar.</summary>
        public void Reach(Vector2 near, Vector2 far, Vector2 way)
        {
            if (!Down || _nearTip.At == near && _farTip.At == far) return;
            (_nearTip, _farTip) = Tip(near, far, way.Normalized());
            _all._tips.QueueRedraw();
        }

        private (Stop, Stop) Tip(Vector2 near, Vector2 far, Vector2 way)
        {
            float along = _near.Along + (near + far).DistanceTo(_near.At + _far.At) / 2;
            int now = _all.State.TickCount;
            return (_all.StopAt(near, way, along, now), _one ? default : _all.StopAt(far, way, along, now));
        }

        /// <summary>Hjulen lyfts: det som kommer sedan hänger inte ihop med det här. done är sant när ekipaget är borta.</summary>
        public void Lift(bool done = false)
        {
            if (Down && _nearNow.At != _near.At) Put(_nearNow.At, _one ? _nearNow.At : _farNow.At, _way, _nearNow.Along - _near.Along, _all.State.TickCount);
            if (Down) _all._tips.QueueRedraw();
            Down = false;
            if (done) _all._ruts.Remove(this);
        }

        /// <summary>Ekipaget finns inte längre, och kanske inte marken heller.</summary>
        public void Forget() => _all._ruts.Remove(this);

        private void Put(Vector2 near, Vector2 far, Vector2 way, float gone, int now)
        {
            float along = _near.Along + gone;
            var (n, f) = (_all.StopAt(near, way, along, now), _all.StopAt(far, way, along, now));
            _all.PatchAt((_near.At + near) / 2).Roll(new Piece(_near, n, _narrow));
            if (!_one) _all.PatchAt((_far.At + far) / 2).Roll(new Piece(_far, f, _narrow));
            // Bandet börjar om innan talen blir så stora att de inte räcker till
            if (along > 40 * BandLength) (n, f) = (n with { Along = along % BandLength }, f with { Along = along % BandLength });
            (_near, _far, _way) = (n, f, way);
        }

        internal void Draw(Ribbon ribbon, int now)
        {
            if (!Down || _nearTip.Along - _near.Along < 0.5f) return;
            ribbon.Add(new Piece(_near, _nearTip, _narrow), now);
            if (!_one) ribbon.Add(new Piece(_far, _farTip, _narrow), now);
        }
    }

    /// <summary>
    /// En punkt i ett hjulspår: var på marken och var i bild, halva bredden på tvären i bild, hur högt marken är lyft, hur långt spåret
    /// är dit, hur hårt det är där och när hjulet var där.
    /// </summary>
    internal readonly record struct Stop(Vector2 At, Vector2 Seen, Vector2 Across, float Lift, float Along, float Soft, int Born);

    internal readonly record struct Piece(Stop From, Stop To, bool Narrow);

    private Stop StopAt(Vector2 at, Vector2 way, float along, int now)
    {
        // Bandets riktning i bild, i en backe också uppför den
        var ahead = (Lay.Point(at + way * 6) - Lay.Point(at - way * 6)).Normalized();
        // Marken ses snett uppifrån: ett spår åt sidan är smalare än ett rakt uppåt
        var across = new Vector2(-ahead.Y, ahead.X * 0.8f) * (BandHeight / 2);
        // På en stig eller landsvägen är marken redan hård, och där syns det mindre
        float hard = Mathf.Max(_field.Sample(at / Tile, Ground.Road), _field.Sample(at / Tile, Ground.Path));
        return new Stop(at, Lay.Point(at), across, Lay.Height(at), along, Mathf.Lerp(0.9f, 0.55f, Mathf.Clamp(hard * 2, 0, 1)), now);
    }

    /// <summary>Den bit där det är mest nedtrampat, eller där flest hjul har rullat, och hur mycket. För den som ska granska spåren (Viltprov).</summary>
    public (Vector2 At, float Much) Busiest(bool wheels)
    {
        (Vector2, float) most = (Vector2.Zero, 0);
        for (int i = 0; i < _patches.Length; i++)
            if (_patches[i]?.Weigh(wheels, State.TickCount) is { } w && w.Much > most.Item2) most = w;
        return most;
    }

    /// <summary>En summa av alla spår: två körningar av samma match ska ge samma, vart kameran än tittar (Viltprov).</summary>
    public ulong Sum()
    {
        ulong sum = 14695981039346656037;
        foreach (var patch in _patches) patch?.AddTo(ref sum);
        return sum;
    }

    /// <summary>Biten som en punkt på marken hör till. Landsvägen fortsätter ut ur kartan, och där är det biten vid kanten.</summary>
    private Patch PatchAt(Vector2 at)
    {
        var p = TileAt(at);
        ref var patch = ref _patches[Math.Clamp(p.Y / Chunk, 0, _high - 1) * _wide + Math.Clamp(p.X / Chunk, 0, _wide - 1)];
        if (patch is null)
        {
            AddChild(patch = new Patch(this));
            MoveChild(_tips, -1);
        }
        return patch;
    }

    /// <summary>
    /// Fyrhörningar med bild som ritas i ett svep. Fälten delas av alla som ritar, en i taget. Färgen är spårets egen (spar.gdshader):
    /// grönt är hur högt marken är lyft och alfa hur mycket som syns.
    /// </summary>
    internal sealed class Ribbon
    {
        /// <summary>Motorn vill ha hela fält. Här finns de i dubbla storlekar, så att en liten bit inte skickar ett stort fält.</summary>
        private sealed class Page
        {
            public readonly Vector2[] Points, Uvs;
            public readonly Color[] Colors;
            public readonly int[] Corners;

            public Page(int quads)
            {
                (Points, Uvs, Colors, Corners) = (new Vector2[quads * 4], new Vector2[quads * 4], new Color[quads * 4], new int[quads * 6]);
                for (int i = 0; i < quads; i++)
                    for (int k = 0; k < 6; k++) Corners[i * 6 + k] = i * 4 + (k < 3 ? k : k == 3 ? 0 : k - 2);
            }
        }

        private readonly List<Page> _pages = new() { new Page(4) };
        private int _page, _count;

        /// <summary>Hörnen i ordning runt om. Färgen first har de två första och second de andra två.</summary>
        public void Quad(ReadOnlySpan<Vector2> points, ReadOnlySpan<Vector2> uvs, Color first, Color second)
        {
            var page = _pages[_page];
            if (_count + 4 > page.Points.Length)
            {
                if (++_page == _pages.Count) _pages.Add(new Page(page.Points.Length / 2));
                var bigger = _pages[_page];
                page.Points.CopyTo(bigger.Points, 0);
                page.Uvs.CopyTo(bigger.Uvs, 0);
                page.Colors.CopyTo(bigger.Colors, 0);
                page = bigger;
            }
            points.CopyTo(page.Points.AsSpan(_count));
            uvs.CopyTo(page.Uvs.AsSpan(_count));
            (page.Colors[_count], page.Colors[_count + 1], page.Colors[_count + 2], page.Colors[_count + 3]) = (first, first, second, second);
            _count += 4;
        }

        public void Add(in Piece p, int now)
        {
            float row = p.Narrow ? 0.5f : 0, a = p.From.Along / BandLength, b = p.To.Along / BandLength;
            Quad(stackalloc[] { p.From.Seen - p.From.Across, p.From.Seen + p.From.Across, p.To.Seen + p.To.Across, p.To.Seen - p.To.Across },
                stackalloc[] { new Vector2(a, row), new Vector2(a, row + 0.5f), new Vector2(b, row + 0.5f), new Vector2(b, row) }, Tone(p.From), Tone(p.To));

            Color Tone(in Stop s) => new(0, s.Lift / 255, 0, s.Soft * Mathf.Sqrt(Mathf.Max(0, 1 - (float)(now - s.Born) / TrackLife)));
        }

        /// <summary>Ritar allt på on, som måste vara mitt i sin _Draw, och börjar om från början.</summary>
        public void Show(CanvasItem on, Texture2D texture)
        {
            if (_count > 0)
            {
                var page = _pages[_page];
                // Resten av fältet blir fyrhörningar där alla hörn är samma punkt, och de syns inte
                Array.Fill(page.Points, page.Points[0], _count, page.Points.Length - _count);
                RenderingServer.CanvasItemAddTriangleArray(on.GetCanvasItem(), page.Corners, page.Points, page.Colors, page.Uvs, texture: texture.GetRid());
            }
            (_page, _count) = (0, 0);
        }
    }

    private readonly Ribbon _ribbon = new();

    /// <summary>De sista bitarna av hjulspåren, från det som ligger i marken till hjulen.</summary>
    private sealed partial class Tips : Node2D
    {
        private readonly Traces _all;

        public Tips(Traces all) => (_all, UseParentMaterial) = (all, true);

        public override void _Draw()
        {
            foreach (var rut in _all._ruts) rut.Draw(_all._ribbon, _all.State.TickCount);
            _all._ribbon.Show(this, _all._bands);
        }
    }

    /// <summary>En bit av marken med sina spår.</summary>
    private sealed partial class Patch : Node2D
    {
        private const int MostPieces = 1400;

        private sealed class Grass
        {
            public int X, Y, Touched;
            public float Strength;
            public Vector2 Way;
            public bool Open;

            /// <summary>Gräset reser sig i jämn takt.</summary>
            public float Now(int now) => Strength - (float)(now - Touched) / GrassLife;

            public Vector2 At()
            {
                var r = new TileRandom(X, Y, 121 + TerrainProps.Salt);
                return new Vector2(X + 0.5f + r.Range(-0.2f, 0.2f), Y + 0.5f + r.Range(-0.2f, 0.2f)) * CellSize;
            }
        }

        private readonly Traces _all;
        private readonly List<Grass> _grass = new();
        private readonly Dictionary<(int, int), Grass> _cells = new();
        private readonly List<Piece> _pieces = new();

        public Patch(Traces all) => (_all, UseParentMaterial) = (all, true);

        public void Tread(int x, int y, Vector2 way, float strength, int now)
        {
            if (!_cells.TryGetValue((x, y), out var g))
            {
                _grass.Add(_cells[(x, y)] = g = new Grass { X = x, Y = y, Touched = now, Way = way });
                g.Open = _all.IsGrass(g.At());
            }
            g.Strength = Mathf.Min(1, Mathf.Max(0, g.Now(now)) + strength);
            g.Touched = now;
            // Strån har ingen framsida: den som går tillbaka samma väg trycker ner dem åt samma håll som förut
            if (g.Way.Dot(way) < 0) way = -way;
            g.Way = g.Way.Lerp(way, Mathf.Min(0.3f, 2 * strength)).Normalized();
            if (g.Open) QueueRedraw();
        }

        public void Roll(in Piece piece)
        {
            if (_pieces.Count >= MostPieces) _pieces.RemoveRange(0, MostPieces / 20);
            _pieces.Add(piece);
            QueueRedraw();
        }

        public (Vector2 At, float Much) Weigh(bool wheels, int now)
        {
            var (sum, much) = (Vector2.Zero, 0f);
            if (wheels)
                foreach (var p in _pieces) (sum, much) = (sum + p.To.At, much + 1);
            else
                foreach (var g in _grass)
                    if (g.Now(now) is > 0 and var w) (sum, much) = (sum + new Vector2(g.X + 0.5f, g.Y + 0.5f) * CellSize * w, much + w);
            return (much > 0 ? sum / much : Vector2.Zero, much);
        }

        public void AddTo(ref ulong sum)
        {
            foreach (var p in _pieces) Mix(ref sum, p.To.At.X, p.To.At.Y);
            foreach (var g in _grass) Mix(ref sum, g.Strength, g.X * 1000 + g.Y);

            static void Mix(ref ulong sum, float a, float b)
            {
                sum = (sum ^ BitConverter.SingleToUInt32Bits(a)) * 1099511628211;
                sum = (sum ^ BitConverter.SingleToUInt32Bits(b)) * 1099511628211;
            }
        }

        /// <summary>Tar bort det som är borta och ritar om resten. Sant när biten är tom och själv har försvunnit.</summary>
        public bool Fade(int now)
        {
            for (int i = _grass.Count - 1; i >= 0; i--)
            {
                if (_grass[i].Now(now) > 0)
                {
                    _grass[i].Open = _all.IsGrass(_grass[i].At());
                    continue;
                }
                _cells.Remove((_grass[i].X, _grass[i].Y));
                _grass.RemoveAt(i);
            }
            _pieces.RemoveAll(p => now - p.To.Born >= TrackLife);
            QueueRedraw();
            if (_grass.Count > 0 || _pieces.Count > 0) return false;
            QueueFree();
            return true;
        }

        public override void _Draw()
        {
            int now = _all.State.TickCount;
            var ribbon = _all._ribbon;
            Texture2D? grass = null;
            Span<Vector2> corners = stackalloc Vector2[4], uvs = stackalloc Vector2[4];
            foreach (var g in _grass)
            {
                float left = g.Now(now);
                if (!g.Open || left <= 0) continue;
                var at = g.At();
                var r = new TileRandom(g.X, g.Y, 122 + TerrainProps.Salt);
                var s = TerrainArt.Pick("trampat", r.Next());
                grass = s.Texture;
                // Marken ses snett uppifrån: fläcken är lägre än den är bred, hur den än är vriden
                var lay = new Transform2D(0, new Vector2(1, 0.72f), 0, Lay.Point(at)) * new Transform2D(g.Way.Angle() + r.Range(-0.2f, 0.2f), Vector2.One * r.Range(0.9f, 1.2f), 0, Vector2.Zero);
                var (box, sheet) = (new Rect2(-s.Foot, s.Size), new Rect2(s.Region.Position / s.Sheet, s.Region.Size / s.Sheet));
                (corners[0], corners[1], corners[2], corners[3]) = (lay * box.Position, lay * new Vector2(box.End.X, box.Position.Y), lay * box.End, lay * new Vector2(box.Position.X, box.End.Y));
                (uvs[0], uvs[1], uvs[2], uvs[3]) = (sheet.Position, new Vector2(sheet.End.X, sheet.Position.Y), sheet.End, new Vector2(sheet.Position.X, sheet.End.Y));
                // Roten gör att en ensam man syns lite, men det börjar och slutar ändå från ingenting
                var tone = new Color(0, Lay.Height(at) / 255, 0, Mathf.Min(0.92f, Mathf.Sqrt(left)) * Mathf.Min(1, left / 0.12f));
                ribbon.Quad(corners, uvs, tone, tone);
            }
            if (grass is not null) ribbon.Show(this, grass);
            var map = _all.State.Map;
            foreach (var p in _pieces)
            {
                // Under ett hus som har byggts där sedan
                var tile = TileAt((p.From.At + p.To.At) / 2);
                if (!map.Inside(tile) || map.OccupantAt(tile) == 0) ribbon.Add(p, now);
            }
            ribbon.Show(this, _all._bands);
        }
    }
}
