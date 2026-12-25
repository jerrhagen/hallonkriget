using System;
using System.Collections.Generic;
using Godot;

namespace Hallonkriget.Game.View;

/// <summary>
/// De fyra sätten att rita rök som Aron väljer mellan (--rok=a till d). När han har valt blir ett kvar.
/// a Puffs: dagens puffar, som börjar täta och löser upp sig. b Billows: en bilderboks bolmar med kontur runt hela molnet.
/// c Wash: en lavering som har fått flyta ut i papperet. d Strokes: några drag med en halvtorr pensel.
/// </summary>
public enum SmokeStyle { Puffs, Billows, Wash, Strokes }

/// <summary>Vad som brinner: hur stor pelaren är och hur sotig, 0 till 1.</summary>
public readonly record struct Fire(float Size, float Soot)
{
    public static readonly Fire Hearth = new(1, 0);

    /// <summary>I kojorna eldas det lite, i bagarugnen mycket och med torr ved, och ur smedjan och rökeriet kommer det sotigt.</summary>
    public static Fire In(string building) => building switch
    {
        "skogshuggarkojan" or "stickstugan" => new(0.82f, 0.05f),
        "bagarstugan" => new(1.28f, 0),
        "bryggstugan" or "koket" => new(1.08f, 0),
        "smedjan" => new(1.22f, 0.62f),
        "slakteriet" => new(1.10f, 0.34f),
        "uppfinnarverkstan" => new(1.0f, 0.42f),
        "rosteriet" => new(0.95f, 0.26f),
        _ => Hearth,
    };
}

/// <summary>
/// Rök ur en skorsten. Varje puff följer vinden där huset står från det att den lämnar skorstenen: är det stilla står pelaren rakt
/// upp, och en by som går förbi böjer den på mitten. Hur den ritas bestämmer Style.
/// </summary>
public partial class Smoke : Node2D
{
    /// <summary>Hur det ryker i hela spelet. Bolmarna är förvalet: skälet står i docs/beslut.md.</summary>
    public static SmokeStyle Style { get; private set; } = SmokeStyle.Billows;

    /// <summary>Det eldas i varje hus, också där ingen arbetar (--elda), så att alla kan granskas samtidigt.</summary>
    public static bool Everywhere { get; private set; }

    public static void Read(IReadOnlyDictionary<string, string> args)
    {
        Everywhere = args.ContainsKey("elda");
        if (args.TryGetValue("rok", out var letter) && letter.Length == 1 && letter[0] is >= 'a' and <= 'd') Style = (SmokeStyle)(letter[0] - 'a');
    }

    /// <summary>Så många sekunder lever en puff när det är stilla, och så här fort stiger den när den är ny och när den är gammal.</summary>
    private const float Life = 5.2f, Rises = 42, Slows = 15;

    /// <summary>Så långt för full vind en puff på en sekund.</summary>
    private const float Carries = 76;

    private static int Count => Style switch { SmokeStyle.Puffs => 6, SmokeStyle.Billows => 9, _ => 10 };

    /// <summary>En puff: hur gammal den är (0 till 1), var den är räknat från skorstenens mynning, och dess nummer.</summary>
    private struct Puff
    {
        public float Age;
        public Vector2 At;
        public int Number;
    }

    /// <summary>De äldsta först.</summary>
    private readonly List<Puff> _puffs = new();
    private readonly Vector2 _mouth;
    private readonly Fire _fire;
    private readonly int _seed;
    private float _clock, _next;
    private int _number;

    public bool Burning { get; private set; }

    /// <summary>front är husväggens fot: röken sorteras med huset, inte där den stiger.</summary>
    public Smoke(Vector2 mouth, float front, float phase, Fire fire)
    {
        Position = new Vector2(mouth.X, front + 1);
        _mouth = new Vector2(0, mouth.Y - Position.Y - 2);
        _fire = fire;
        _seed = (int)(phase * 1000);
        _next = phase;
        TextureFilter = TextureFilterEnum.LinearWithMipmaps;
        if (Style is SmokeStyle.Wash or SmokeStyle.Strokes) Material = Ribbon;
    }

    /// <summary>Tänder eller släcker. already: elden har brunnit ett tag, så att röken redan står i luften.</summary>
    public void Set(bool burning, bool already)
    {
        bool starts = burning && !Burning;
        Burning = burning;
        if (starts && already)
            for (int i = 0; i < 28; i++) Move(Life / 28);
        QueueRedraw();
    }

    public void Advance(float seconds)
    {
        // Tecknad film, som figurerna: tolv bilder i sekunden räcker.
        _clock += seconds;
        if (_clock < 1 / Klippdocka.Fps) return;
        if (Burning || _puffs.Count > 0)
        {
            Move(Mathf.Min(_clock, 0.5f));
            QueueRedraw();
        }
        _clock = 0;
    }

    private void Move(float seconds)
    {
        float push = IsInsideTree() ? Wind.Push(GlobalPosition) : 0, blows = Mathf.Abs(push), rain = Daylight.Rain;
        for (int i = _puffs.Count - 1; i >= 0; i--)
        {
            var p = _puffs[i];
            // I blåst och regn löser den upp sig fortare
            p.Age += seconds / Life * (1 + 0.55f * blows + 0.35f * rain);
            if (p.Age >= 1)
            {
                _puffs.RemoveAt(i);
                continue;
            }
            float idle = 3.5f * Mathf.Sin(Wind.Time * 0.55f + p.Number * 0.8f) * p.Age;
            p.At += new Vector2(push * Carries * Mathf.SmoothStep(-0.05f, 0.22f, p.Age) + idle, -Mathf.Lerp(Rises, Slows, Mathf.Sqrt(p.Age)) * (1 - 0.40f * blows) * (1 - 0.25f * rain)) * seconds;
            _puffs[i] = p;
        }
        // Vinden drar isär pelaren. Då kommer puffarna tätare, så att den ändå hänger ihop.
        if (Burning && (_next += seconds / Life * Count * (1 + 0.8f * blows)) >= 1)
        {
            _next %= 1;
            _puffs.Add(new Puff { Number = _number = (_number + 1) % 64 });
        }
    }

    // ---- Bilderna ----

    private const float Cell = 128;
    private static Texture2D Sheet => Pictures.Get("res://art/effects/rok@2x.png");

    private static Rect2 At(int row, int column) => new(column * Cell, row * Cell, Cell, Cell);

    /// <summary>Sotig rök är mörkare och lite brunare, men aldrig svart: då syns inte tuschen.</summary>
    private static Color Tone(float soot, float alpha) => new(1 - 0.52f * soot, 1 - 0.56f * soot, 1 - 0.58f * soot, alpha);

    private float Roll(int number, int salt) => new TileRandom(_seed, number, salt).Next();

    public override void _Draw()
    {
        if (_puffs.Count == 0) return;
        switch (Style)
        {
            case SmokeStyle.Puffs: DrawPuffs(); break;
            case SmokeStyle.Billows: DrawBillows(); break;
            case SmokeStyle.Wash: DrawWash(); break;
            default: DrawStrokes(); break;
        }
    }

    /// <summary>En bild ur arket kring en punkt, vriden. size är hur bred rutan blir på kartan.</summary>
    private void Put(Rect2 region, Vector2 at, float size, float turn, Color color)
    {
        DrawSetTransform(at, turn, Vector2.One * (size / Cell));
        DrawTextureRectRegion(Sheet, new Rect2(-Cell / 2, -Cell / 2, Cell, Cell), region, color);
    }

    private void DrawPuffs()
    {
        foreach (var p in _puffs)
        {
            float t = p.Age, size = (20 + 42 * Mathf.Sqrt(t)) * _fire.Size * (0.88f + 0.24f * Roll(p.Number, 1)), turn = (Roll(p.Number, 2) - 0.5f) * 2.2f * (0.4f + t);
            float alpha = Mathf.Min(t * 12, 1) * (1 - Mathf.SmoothStep(0.62f, 1, t));
            // Tät, upplöst, slöja: den ena tonas över i den andra
            float loose = Mathf.SmoothStep(0.22f, 0.46f, t), thin = Mathf.SmoothStep(0.52f, 0.78f, t);
            int look = p.Number % 3;
            var at = _mouth + p.At + new Vector2((Roll(p.Number, 3) - 0.5f) * 10 * t, 0);
            if (loose < 1) Put(At(0, look), at, size, turn, Tone(_fire.Soot, alpha * (1 - loose)));
            if (loose > 0 && thin < 1) Put(At(0, 3 + look), at, size, turn, Tone(_fire.Soot, alpha * loose * (1 - thin)));
            if (thin > 0) Put(At(0, 6 + p.Number % 2), at, size * 1.1f, turn, Tone(_fire.Soot, alpha * thin));
        }
    }

    /// <summary>Konturen är samma klot i bläck, lite större och under alla de andra. Därför går den runt hela molnet och inte runt vart och ett.</summary>
    private void DrawBillows()
    {
        Span<(Vector2 At, float Size, float Turn, float Alpha)> balls = stackalloc (Vector2, float, float, float)[_puffs.Count];
        for (int i = 0; i < balls.Length; i++)
        {
            var p = _puffs[i];
            float t = p.Age, side = p.Number % 2 == 0 ? 1 : -1;
            // Växer, och krymper på slutet: ett moln i en bilderbok löser inte upp sig, det blir mindre och är borta
            float size = (17 + 33 * Mathf.Sqrt(t)) * (1 - 0.62f * Mathf.SmoothStep(0.66f, 1, t)) * _fire.Size * (0.82f + 0.36f * Roll(p.Number, 1));
            balls[i] = (_mouth + p.At + new Vector2(side * (1.5f + 7 * t) * _fire.Size, 0), size, (Roll(p.Number, 2) - 0.5f) * 0.9f + side * 0.35f * t, 1 - Mathf.SmoothStep(0.90f, 1, t));
        }
        for (int i = 0; i < balls.Length; i++) Put(At(1, _puffs[i].Number % 4), balls[i].At, balls[i].Size + 4.2f, balls[i].Turn, new Color(0.19f, 0.15f, 0.12f, 0.88f * balls[i].Alpha));
        for (int i = 0; i < balls.Length; i++) Put(At(1, _puffs[i].Number % 4), balls[i].At, balls[i].Size, balls[i].Turn, Tone(_fire.Soot, balls[i].Alpha));
        for (int i = 0; i < balls.Length; i++)
            if (_puffs[i].Number % 2 == 1 && balls[i].Size > 26) Put(At(3, _puffs[i].Number % 3), balls[i].At + new Vector2(1, -1), balls[i].Size * 0.95f, balls[i].Turn, new Color(1, 1, 1, 0.75f * balls[i].Alpha));
    }

    // ---- Banden: laveringen och penseldragen ----

    private static ShaderMaterial? _ribbon;

    private static ShaderMaterial Ribbon
    {
        get
        {
            if (_ribbon is not null && IsInstanceValid(_ribbon)) return _ribbon;
            _ribbon = new ShaderMaterial { Shader = Pictures.Shader("rok") };
            _ribbon.SetShaderParameter("brus", Pictures.Get("res://art/terrain/mark_brus.png"));
            _ribbon.SetShaderParameter("drag", Style == SmokeStyle.Strokes);
            return _ribbon;
        }
    }

    /// <summary>Så många punkter får kurvan mellan två puffar.</summary>
    private const int Between = 3;

    /// <summary>Pelarens mitt från den äldsta puffen till mynningen, som en mjuk kurva. S är när röken där släpptes, i puffar.</summary>
    private static readonly List<(Vector2 At, float Age, float S)> Line = new();
    private static readonly List<Vector2> Corners = new(), Uvs = new();
    private static readonly List<Color> Colors = new();
    private static readonly List<int> Triangles = new();

    private void Trace()
    {
        Line.Clear();
        int n = _puffs.Count + (Burning ? 1 : 0);
        (Vector2 At, float Age, float S) Knot(int i)
        {
            i = Math.Clamp(i, 0, n - 1);
            int first = _puffs[0].Number;
            if (i == _puffs.Count) return (_mouth, 0, first + i - 1 + _next);
            return (_mouth + _puffs[i].At, _puffs[i].Age, first + i);
        }
        for (int i = 0; i < n - 1; i++)
        {
            var (a, b, c, d) = (Knot(i - 1), Knot(i), Knot(i + 1), Knot(i + 2));
            for (int k = 0; k < Between; k++)
            {
                float t = k / (float)Between;
                Line.Add((b.At.CubicInterpolate(c.At, a.At, d.At, t), Mathf.Lerp(b.Age, c.Age, t), Mathf.Lerp(b.S, c.S, t)));
            }
        }
        Line.Add(Knot(n - 1));
    }

    /// <summary>
    /// Ett band längs kurvan: hur långt åt sidan och hur brett det är i en punkt. Färgen säger skuggaren hur gammal röken är (rött), vilket
    /// band det är (grönt) och hur mörkt (blått).
    /// </summary>
    private static void Band(Func<float, float, (float Aside, float Half)> shape, float which, float dark, float alpha)
    {
        int from = Corners.Count;
        for (int i = 0; i < Line.Count; i++)
        {
            var (at, age, s) = Line[i];
            var along = (Line[Math.Max(i - 1, 0)].At - Line[Math.Min(i + 1, Line.Count - 1)].At).Normalized();
            var across = new Vector2(-along.Y, along.X);
            var (aside, half) = shape(age, s);
            var tone = new Color(age, which, dark, alpha);
            foreach (int side in stackalloc[] { -1, 1 })
            {
                Corners.Add(at + across * (aside + side * half));
                Uvs.Add(new Vector2(side * 0.5f + 0.5f, s));
                Colors.Add(tone);
            }
            if (i == 0) continue;
            int v = from + i * 2;
            Triangles.AddRange(stackalloc[] { v - 2, v - 1, v + 1, v - 2, v + 1, v });
        }
    }

    private void Paint()
    {
        RenderingServer.CanvasItemAddTriangleArray(GetCanvasItem(), Triangles.ToArray(), Corners.ToArray(), Colors.ToArray(), Uvs.ToArray());
        Corners.Clear();
        Uvs.Clear();
        Colors.Clear();
        Triangles.Clear();
    }

    private void DrawWash()
    {
        Trace();
        if (Line.Count < 3) return;
        float size = _fire.Size;
        Band((age, _) => (0, (7 + 34 * Mathf.Pow(age, 0.75f)) * size), _seed % 97 / 97f, _fire.Soot, 1);
        Paint();
    }

    private void DrawStrokes()
    {
        Trace();
        if (Line.Count < 3) return;
        float size = _fire.Size, turn = _seed;
        // Två breda, ljusa drag som slingrar kring varandra, och ett smalt med det sista bläcket i penseln
        float Aside(float age, float s, float lead) => Mathf.Sin(s * Mathf.Tau * 12 / 64 + turn + lead) * (1.5f + 13 * age) * size;
        Band((age, s) => (Aside(age, s, 0), (3.2f + 5.5f * Mathf.Sqrt(age)) * size), 0.1f, _fire.Soot, 1);
        Band((age, s) => (Aside(age, s, 2.3f), (1.8f + 4.2f * Mathf.Sqrt(age)) * size), 0.45f, _fire.Soot, 0.95f);
        Band((age, s) => (Aside(age, s, 0.5f) + 1.5f * size, (1.5f + 1.1f * age) * size), 0.8f, 1, 0.85f);
        Paint();
    }

    // ---- Det som ryker för sig: avgaserna, krutröken, locket på rökeriet ----

    private static EffectSprite[]? _loose;

    /// <summary>En puff i samma stil som skorstenarnas, för Effects. t (0 till 1) väljer vilken.</summary>
    public static EffectSprite Loose(float t)
    {
        if (_loose is null || !IsInstanceValid(_loose[0].Sheet))
        {
            var (row, column) = Style switch { SmokeStyle.Puffs => (0, 0), SmokeStyle.Billows => (1, 4), SmokeStyle.Wash => (2, 0), _ => (2, 3) };
            var place = new Rect2(-27, -27, 54, 54);
            _loose = Array.ConvertAll(new[] { 0, 1, 2 }, i => new EffectSprite(At(row, column + i), place, Sheet));
        }
        return _loose![Mathf.Clamp((int)(t * 3), 0, 2)];
    }

    /// <summary>Färgen på det som ryker för sig: 0 är ånga och 1 är sot.</summary>
    public static Color Sooty(float soot) => Tone(soot, 1);
}
