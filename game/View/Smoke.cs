using System;
using System.Collections.Generic;
using Godot;

namespace Hallonkriget.Game.View;

/// <summary>Vad som brinner: hur stor pelaren är, hur sotig (0 till 1) och hur många sekunder en puff lever när det är stilla.</summary>
public readonly record struct Fire(float Size, float Soot, float Life = 5.2f)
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

    /// <summary>Det som ryker medan det kör: avgaserna ur traktorn och ångan ur pannan. Kort, så att den inte ligger över dem som går bakom.</summary>
    public static Fire? On(string unit) => unit switch
    {
        "traktorn" => new(0.48f, 0.34f, 1.9f),
        "angpiskan" => new(0.66f, 0, 2.4f),
        _ => null,
    };
}

/// <summary>
/// Rök, som bolmarna i en bilderbok: målade klot med en kontur runt hela molnet. Varje puff följer vinden där den är från det att den
/// lämnar mynningen: är det stilla står pelaren rakt upp, och en by som går förbi böjer den på mitten. Mynningen är en skorsten på ett
/// hus, eller ett rör på något som kör (Carry): då ligger röken kvar i luften där den släpptes.
/// </summary>
public partial class Smoke : Node2D
{
    /// <summary>Det eldas i varje hus, också där ingen arbetar (--elda), så att alla kan granskas samtidigt.</summary>
    public static bool Everywhere { get; private set; }

    public static void Read(IReadOnlyDictionary<string, string> args) => Everywhere = args.ContainsKey("elda");

    /// <summary>Så fort stiger en puff när den är ny och när den är gammal.</summary>
    private const float Rises = 42, Slows = 15;

    /// <summary>Så långt för full vind en puff på en sekund.</summary>
    private const float Carries = 76;

    /// <summary>Så fort blåses röken ur ett rör på något som kör, utöver det den stiger av sig själv: upp över huvudet på föraren.</summary>
    private const float Blows = 34;

    /// <summary>Så många puffar släpps medan en lever.</summary>
    private const int Count = 9;

    /// <summary>
    /// En puff: hur gammal den är (0 till 1), var den är räknat från mynningen, dess nummer, hur stor den blev och farten den fick med sig ur röret.
    /// </summary>
    private struct Puff
    {
        public float Age;
        public Vector2 At;
        public int Number;
        public float Big;
        public Vector2 Speed;
    }

    /// <summary>De äldsta först.</summary>
    private readonly List<Puff> _puffs = new();
    private readonly Fire _fire;
    private readonly int _seed;
    private Vector2 _mouth;
    private float _clock, _next;
    private int _number;

    public bool Burning { get; private set; }

    /// <summary>En skorsten som står still. front är husväggens fot: röken sorteras med huset, inte där den stiger.</summary>
    public Smoke(Vector2 mouth, float front, float phase, Fire fire) : this(fire, phase)
    {
        Position = new Vector2(mouth.X, front + 1);
        _mouth = new Vector2(0, mouth.Y - Position.Y - 2);
    }

    /// <summary>Ett rör på något som kör. Läggs som barn till det, och får veta var mynningen är med Carry.</summary>
    public Smoke(Fire fire, float phase)
    {
        _fire = fire;
        _seed = (int)(phase * 1000);
        _next = phase;
        TextureFilter = TextureFilterEnum.LinearWithMipmaps;
    }

    /// <summary>Tänder eller släcker. already: elden har brunnit ett tag, så att röken redan står i luften.</summary>
    public void Set(bool burning, bool already)
    {
        if (Burning == burning) return;
        Burning = burning;
        if (burning && already) Safely(_fire.Life, static (smoke, life) =>
        {
            for (int i = 0; i < 28; i++) smoke.Move(life / 28);
        });
        QueueRedraw();
    }

    /// <summary>Går röken sönder är den borta tills nästa gård öppnas, och huset står kvar (Ornaments).</summary>
    private void Safely(float with, Action<Smoke, float> how)
    {
        const string name = "roken";
        Ornaments.Let(name, this, with, how);
        if (Ornaments.IsBroken(name)) Hide();
    }

    public void Advance(float seconds)
    {
        // Tecknad film, som figurerna: tolv bilder i sekunden räcker.
        _clock += seconds;
        if (_clock >= 1 / Klippdocka.Fps) Step();
    }

    private void Step()
    {
        if (Burning || _puffs.Count > 0)
        {
            Safely(Mathf.Min(_clock, 0.5f), static (smoke, seconds) => smoke.Move(seconds));
            QueueRedraw();
        }
        _clock = 0;
    }

    // ---- På något som kör ----

    private Vector2? _seen;
    private Vector2 _speed;

    /// <summary>Hur mycket det ryker just nu: 1 är som vanligt, 0 är en motor som hostar till och tystnar, och 5 när den baktänder.</summary>
    private float _strength = 1;

    /// <summary>
    /// Mynningen har flyttat sig. mouth är var den är i nodens mått och seen var den är i bild. Röken som är ute ligger kvar i luften, och
    /// den som kommer nu har lite av farten med sig.
    /// </summary>
    public void Carry(Vector2 mouth, Vector2 seen, float strength, float seconds)
    {
        var moved = _seen is { } was ? seen - was : Vector2.Zero;
        (_mouth, _seen, _strength) = (mouth, seen, strength);
        // Kommer in i bilden någon annanstans än den försvann
        if (moved.LengthSquared() > 80 * 80) _puffs.Clear();
        else if (moved != Vector2.Zero)
            for (int i = 0; i < _puffs.Count; i++)
            {
                var p = _puffs[i];
                p.At -= moved;
                _puffs[i] = p;
            }
        if (seconds <= 0) return;
        _speed = _speed.Lerp(moved / seconds, 1 - Mathf.Exp(-8 * seconds));
        // Den som kör rör sig i varje bildruta, och då måste röken stå stilla i luften i varje bildruta
        if (moved.LengthSquared() < 0.02f) Advance(seconds);
        else
        {
            _clock += seconds;
            Step();
        }
    }

    /// <summary>Syns inte: när den syns igen har det rykt hela tiden.</summary>
    public void Forget()
    {
        if (_seen is null) return;
        (_seen, _speed, Burning) = (null, Vector2.Zero, false);
        _puffs.Clear();
    }

    /// <summary>Är all rök borta?</summary>
    public bool Gone => !Burning && _puffs.Count == 0;

    private void Move(float seconds)
    {
        float push = IsInsideTree() ? Wind.Push(GlobalPosition) : 0, blows = Mathf.Abs(push), rain = Daylight.Rain;
        for (int i = _puffs.Count - 1; i >= 0; i--)
        {
            var p = _puffs[i];
            // I blåst och regn löser den upp sig fortare
            p.Age += seconds / _fire.Life * (1 + 0.55f * blows + 0.35f * rain);
            if (p.Age >= 1)
            {
                _puffs.RemoveAt(i);
                continue;
            }
            float idle = 3.5f * Mathf.Sin(Wind.Time * 0.55f + p.Number * 0.8f) * p.Age;
            p.At += (new Vector2(push * Carries * Mathf.SmoothStep(-0.05f, 0.22f, p.Age) + idle, -Mathf.Lerp(Rises, Slows, Mathf.Sqrt(p.Age)) * (1 - 0.40f * blows) * (1 - 0.25f * rain)) + p.Speed) * seconds;
            p.Speed *= Mathf.Exp(-2.5f * seconds);
            _puffs[i] = p;
        }
        // Vinden drar isär pelaren, och farten också. Då kommer puffarna tätare, så att den ändå hänger ihop.
        float often = (1 + 0.8f * blows + Mathf.Min(_speed.Length() / 90, 0.8f)) * Mathf.Min(_strength, 3);
        if (Burning && (_next += seconds * Count / _fire.Life * often) >= 1)
        {
            _next %= 1;
            _puffs.Add(new Puff { Number = _number = (_number + 1) % 64, Big = Mathf.Min(0.72f + 0.28f * _strength, 1.9f), Speed = _seen is null ? Vector2.Zero : _speed * 0.75f + new Vector2(0, -Blows) });
        }
    }

    // ---- Bilderna ----

    private const float Cell = 128;
    private static Texture2D Sheet => Pictures.Get("res://art/effects/rok@2x.png");

    private static Rect2 At(int row, int column) => new(column * Cell, row * Cell, Cell, Cell);

    /// <summary>Sotig rök är mörkare och lite brunare, men aldrig svart: då syns inte tuschen.</summary>
    private static Color Tone(float soot, float alpha) => new(1 - 0.52f * soot, 1 - 0.56f * soot, 1 - 0.58f * soot, alpha);

    private float Roll(int number, int salt) => new TileRandom(_seed, number, salt).Next();

    /// <summary>Konturen är samma klot i bläck, lite större och under alla de andra. Därför går den runt hela molnet och inte runt vart och ett.</summary>
    public override void _Draw()
    {
        if (_puffs.Count == 0) return;
        Span<(Vector2 At, float Size, float Turn, float Alpha)> balls = stackalloc (Vector2, float, float, float)[_puffs.Count];
        for (int i = 0; i < balls.Length; i++)
        {
            var p = _puffs[i];
            float t = p.Age, side = p.Number % 2 == 0 ? 1 : -1;
            // Växer, och krymper på slutet: ett moln i en bilderbok löser inte upp sig, det blir mindre och är borta
            float size = (17 + 33 * Mathf.Sqrt(t)) * (1 - 0.62f * Mathf.SmoothStep(0.66f, 1, t)) * _fire.Size * p.Big * (0.82f + 0.36f * Roll(p.Number, 1));
            balls[i] = (_mouth + p.At + new Vector2(side * (1.5f + 7 * t) * _fire.Size, 0), size, (Roll(p.Number, 2) - 0.5f) * 0.9f + side * 0.35f * t, 1 - Mathf.SmoothStep(0.90f, 1, t));
        }
        // En pelare ur ett rör är så liten att skorstenarnas kontur vore för tjock
        bool small = _fire.Size < 0.75f;
        float ink = small ? 3 : 4.2f, curls = small ? 15 : 26;
        for (int i = 0; i < balls.Length; i++) Put(At(0, _puffs[i].Number % 4), balls[i].At, balls[i].Size + ink, balls[i].Turn, new Color(0.19f, 0.15f, 0.12f, 0.88f * balls[i].Alpha));
        for (int i = 0; i < balls.Length; i++) Put(At(0, _puffs[i].Number % 4), balls[i].At, balls[i].Size, balls[i].Turn, Tone(_fire.Soot, balls[i].Alpha));
        for (int i = 0; i < balls.Length; i++)
            if (_puffs[i].Number % 2 == 1 && balls[i].Size > curls) Put(At(2, _puffs[i].Number % 3), balls[i].At + new Vector2(1, -1), balls[i].Size * 0.95f, balls[i].Turn, new Color(1, 1, 1, 0.75f * balls[i].Alpha));
    }

    /// <summary>En bild ur arket kring en punkt, vriden. size är hur bred rutan blir på kartan.</summary>
    private void Put(Rect2 region, Vector2 at, float size, float turn, Color color)
    {
        DrawSetTransform(at, turn, Vector2.One * (size / Cell));
        DrawTextureRectRegion(Sheet, new Rect2(-Cell / 2, -Cell / 2, Cell, Cell), region, color);
    }

    // ---- Det som ryker för sig: krutröken, pipan, plåtskorstenen på ett hus ----

    private static EffectSprite[]? _loose;

    /// <summary>En puff i samma stil som skorstenarnas, för Effects. t (0 till 1) väljer vilken.</summary>
    public static EffectSprite Loose(float t)
    {
        if (_loose is null || !IsInstanceValid(_loose[0].Sheet))
        {
            var place = new Rect2(-27, -27, 54, 54);
            _loose = Array.ConvertAll(new[] { 0, 1, 2 }, i => new EffectSprite(At(1, i), place, Sheet));
        }
        return _loose![Mathf.Clamp((int)(t * 3), 0, 2)];
    }

    /// <summary>Färgen på det som ryker för sig: 0 är ånga och 1 är sot.</summary>
    public static Color Sooty(float soot) => Tone(soot, 1);
}
