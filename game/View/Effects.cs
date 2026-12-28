using System;
using System.Collections.Generic;
using Godot;

namespace Hallonkriget.Game.View;

/// <summary>Det som kastas och skjuts.</summary>
public enum Missile { Kart, Egg, Wood }

/// <summary>
/// Det som flyger genom luften i striden: skott i en båge, puffar, flisor, tecknen för slag och läten och
/// de sura molnen. Ett enda lager ovanför gården. Bara utseende: vad som träffade är redan avgjort av
/// simuleringen när skottet ritas.
/// </summary>
public partial class Effects : Node2D
{
    private const int MaxBits = 400;

    /// <summary>Det som ryker ritas som röken ur skorstenarna (Smoke.Loose), och inte ur effekternas ark.</summary>
    private const string Smoky = "rok";

    private struct Bit
    {
        public EffectSprite Sprite;

        /// <summary>Arket när bilden inte är en av effekternas (PlaceArt).</summary>
        public Texture2D? Sheet;
        public Vector2 At, Velocity;
        public float Height, Rise, Gravity, Rotation, Spin, From, To, Age, Life, Alpha;
        public bool Flip;
        public Color Tone;

        /// <summary>Sägs till när en bit som väntar (Age under noll) börjar synas.</summary>
        public Action? Begins;
    }

    private sealed class Shot
    {
        public EffectSprite Sprite = null!;
        public Texture2D? Sheet;
        public Vector2 From, To;
        public float StartHeight, EndHeight, Arc, Age, Time, Scale, Spin;
        public Action? Landed;

        /// <summary>Skjuts ut ur vedmangeln: utdraget och utan att snurra i början, med streck efter sig.</summary>
        public bool Flung;

        /// <summary>Dit siktar det när det lämnar mangeln.</summary>
        public Vector2 Via;

        /// <summary>Hur det låg i bild när det slutade vara utdraget: därifrån börjar det snurra.</summary>
        public float Turned;
    }

    /// <summary>Så länge är ett vedträ ur mangeln utdraget, i sekunder, och så långt.</summary>
    private const float Stretched = 0.2f, Longest = 74;

    private readonly List<Bit> _bits = new();
    private readonly List<Shot> _shots = new();
    private readonly List<(Vector2 From, Vector2 To, float Age)> _sprays = new();
    private readonly List<(Vector2 At, float Scale)> _clouds = new();
    private readonly RandomNumberGenerator _random = new() { Seed = 1958 };
    private float _clock;
    private bool _drew;

    public GroundMarks Marks { get; }

    public Effects(GroundMarks marks)
    {
        Marks = marks;
        Name = "Effekter";
        TextureFilter = TextureFilterEnum.LinearWithMipmaps;
        Material = Daylight.PeopleMaterial;
    }

    private float R(float a, float b) => _random.RandfRange(a, b);

    /// <summary>Det som händer där ingen av de egna ser får ingen bild.</summary>
    public Eyesight? Eyes { get; init; }

    // ---- Det vyn ber om ----

    /// <summary>
    /// Ett skott från handen (from på marken, height ovanför den) till målet. Svarar hur länge det flyger.
    /// </summary>
    public float Shoot(Missile kind, Vector2 from, float height, Vector2 to, float endHeight, Action landed)
    {
        float distance = from.DistanceTo(to);
        var (name, speed, least, arc, scale, spin) = kind switch
        {
            Missile.Wood => ("ved", 640f, 0.55f, 0.32f, 1.15f, 9f),
            Missile.Egg => ("agg", 620f, 0.35f, 0.24f, 1f, 7f),
            _ => ("kart", 980f, 0.25f, 0.09f, 1f, 5f),
        };
        float time = Mathf.Max(least, distance / speed);
        _shots.Add(new Shot
        {
            Sprite = EffectArt.Get(name), From = from, To = to, StartHeight = height, EndHeight = endHeight, Arc = 12 + distance * arc,
            Time = time, Scale = scale, Spin = to.X < from.X ? -spin : spin, Landed = landed,
        });
        return time;
    }

    /// <summary>Ett vedträ ur vedmangeln, som alltid lämnar den åt det håll utkastet står (way) och sedan viker av mot målet. Det har full fart redan när det syns, så det går fortare och flackare än ett som kastas.</summary>
    public void Fling(Vector2 from, float way, float height, Vector2 to, float endHeight, Action landed)
    {
        float distance = from.DistanceTo(to), time = Mathf.Max(0.22f, distance / 1050);
        _shots.Add(new Shot
        {
            Sprite = EffectArt.Get("ved"), From = from, To = to, StartHeight = height, EndHeight = endHeight, Arc = distance * 0.1f, Time = time, Scale = 1.15f,
            Spin = to.X < from.X ? -15 : 15, Landed = landed, Flung = true,
            Via = from + new Vector2(way * distance * 0.5f * Mathf.Lerp(0.5f, 1, Mathf.Abs(to.X - from.X) / Mathf.Max(1, distance)), 0) + new Vector2(0, (to.Y - from.Y) * 0.25f),
        });
    }

    /// <summary>Punkten på marken under skottet.</summary>
    private static Vector2 Under(Shot s, float t) => s.Flung ? s.From.Lerp(s.Via, t).Lerp(s.Via.Lerp(s.To, t), t) : s.From.Lerp(s.To, t);

    /// <summary>Var ett skott är i bild så långt på väg (0 till 1).</summary>
    private static Vector2 Along(Shot s, float t) => Lay.Point(Under(s, t), Mathf.Lerp(s.StartHeight, s.EndHeight, t) + 4 * s.Arc * t * (1 - t));

    /// <summary>De första bildrutorna ur mangeln: vedträet utdraget längs sin väg, aldrig bakom valsarna, och tre streck efter det.</summary>
    private void DrawFlung(Shot s, float t)
    {
        float old = s.Age / Stretched, wide = s.Sprite.Target.Size.X * s.Scale;
        var start = Along(s, 0);
        var way = (Along(s, Mathf.Min(1, t + 0.05f)) - Along(s, t)).Normalized();
        var head = Along(s, t) + way * wide * 0.5f;
        float gone = (head - start).Dot(way), length = Mathf.Min(gone, Mathf.Lerp(Longest, wide, Mathf.Min(1, old)));
        var middle = head - way * length * 0.5f;
        for (int i = -1; i <= 1; i++)
        {
            float ends = length + 5, starts = Mathf.Min(gone, ends + (i == 0 ? 62 : 44) * (1 - old * 0.6f));
            if (starts <= ends) continue;
            var aside = way.Orthogonal() * i * 6.5f;
            DrawSetTransformMatrix(Transform2D.Identity);
            DrawLine(head - way * starts + aside, head - way * ends + aside, new Color(0.17f, 0.13f, 0.1f, 0.75f * (1 - old * old)), 2.2f, true);
        }
        float drawn = length / wide;
        s.Turned = way.X < 0 ? way.Angle() + Mathf.Pi : way.Angle();
        Put(s.Sprite, middle, s.Turned, new Vector2(s.Scale * drawn, s.Scale / Mathf.Sqrt(Mathf.Max(1, drawn))), Colors.White, s.Sheet);
    }

    /// <summary>Salthagelskottet: en rökpuff vid pipan och en skur av små korn.</summary>
    public void Blast(Vector2 muzzle, float height, Vector2 to)
    {
        var at = muzzle + new Vector2(0, -height);
        var ahead = (to - muzzle).Normalized();
        for (int i = 0; i < 5; i++)
            Add(Smoky, muzzle + ahead * (6 + i * 9), height, new Vector2(ahead.X * (54 - i * 6), ahead.Y * 30) + new Vector2(R(-6, 6), R(-4, 4)), 14 + i * 2, 0, 0.35f + i * 0.06f, 1.1f + R(-0.1f, 0.15f), R(1.1f, 1.9f), 0.95f);
        _sprays.Add((at, to + new Vector2(0, -18), 0));
    }

    /// <summary>Damm och flisor där ett vedträ slår ner.</summary>
    public void Thud(Vector2 at, float size = 1, bool splinters = true)
    {
        for (int i = 0; i < 4; i++)
        {
            float side = i % 2 == 0 ? 1 : -1;
            Add("damm", at + new Vector2(side * R(3, 13), R(-3, 5)) * size, 4, new Vector2(side * R(12, 34), R(-4, 3)) * size, R(8, 20), 0, 0.45f * size, 1.25f * size, R(0.6f, 1.0f), 0.9f);
        }
        if (splinters) Splinters(at, 7);
    }

    /// <summary>Damm och gräs bakom den som springer allt vad hen kan.</summary>
    public void KickUp(Vector2 at, float size)
    {
        Add("damm", at + new Vector2(R(-4, 4), R(-3, 3)), 3, new Vector2(R(-10, 10), R(-5, 3)), R(8, 18), 0, 0.3f * size, 0.95f * size, R(0.45f, 0.7f), 0.8f);
        for (int i = 0; i < 2; i++) Add("stra", at, 3, new Vector2(R(-30, 30), R(-8, 8)), R(30, 75) * size, 230, 1, 1, R(0.4f, 0.7f), 1, R(-6, 6), R(-1, 1));
    }

    public void Splinters(Vector2 at, int count)
    {
        for (int i = 0; i < count; i++)
            Add("flis", at, 6, new Vector2(R(-80, 80), R(-26, 26)), R(70, 170), 330, 1, 1, R(0.8f, 1.3f), 1, R(-12, 12));
    }

    // ---- Arbetet på kartan ----

    /// <summary>Små flisor ur stammen, bakåt mot den som hugger.</summary>
    public void Chips(Vector2 at, float height, float direction, int count)
    {
        for (int i = 0; i < count; i++)
            Add("flis", at, height, new Vector2(direction * R(14, 46), R(-8, 14)), R(30, 80), 330, 0.5f, 0.5f, R(0.6f, 0.9f), 1, R(-12, 12));
    }

    /// <summary>Strån som lien har tagit: gröna på ängen, gula på åkern.</summary>
    public void Straws(Vector2 at, float direction, int count, bool dry)
    {
        for (int i = 0; i < count; i++)
            Add(dry ? "halm" : "stra", at + new Vector2(R(-10, 6) * direction, R(-5, 5)), 3, new Vector2(direction * R(4, 30), R(-6, 8)), R(26, 60), 210, 1, 1, R(0.7f, 1.1f), 1, R(-5, 5), R(-1, 1));
    }

    /// <summary>En näve säd som kastas ut.</summary>
    public void Seeds(Vector2 at, float height, float direction)
    {
        for (int i = 0; i < 7; i++) Add("korn", at, height, new Vector2(direction * R(26, 70), R(-14, 16)), R(6, 34), 260, 1, 1, R(0.6f, 0.9f), 1);
    }

    /// <summary>En kart som ramlar ur trädet.</summary>
    public void Drop(Vector2 at, float height) => Add("kart", at, height, new Vector2(R(-6, 6), 0), 0, 300, 0.7f, 0.7f, R(1.6f, 2.4f), 1, R(-4, 4));

    /// <summary>En ring i ett kar vid ett hus, ovanpå husets bild. Det som ligger på en tjärn är Afloat.</summary>
    public void Ripple(Vector2 at, float size = 1) => Add("ring", at, 0, Vector2.Zero, 0, 0, 0.3f * size, 1 * size, 1.3f, 0.9f);

    /// <summary>En liten puff: röken (exhaust) ur ett övergivet ekipage, dammet när någon hoppar undan.</summary>
    public void Puff(Vector2 at, float height, float size, bool exhaust)
    {
        Add(exhaust ? Smoky : "damm", at, height, new Vector2(R(-7, 7) + (exhaust ? 44 : 14) * Wind.Push(at), 0), exhaust ? 26 : 10, 0, size * 0.4f, size, exhaust ? 1.3f : 0.6f, exhaust ? 0.95f : 0.8f);
    }

    /// <summary>Strecken där räfsan eller karten träffar.</summary>
    public void Smack(Vector2 at, float height) => Add("smack", at, height, Vector2.Zero, 0, 0, 0.75f, 1.05f, 0.24f, 1, 0, R(-0.6f, 0.6f));

    /// <summary>Ett läte åt ett håll: "vas" från gåsen, "skall" från hunden.</summary>
    public void Sound(string name, Vector2 at, float height, float direction) =>
        Add(name, at, height, new Vector2(direction * 26, 0), 0, 0, 0.7f, 1.05f, 0.42f, 1, 0, 0, direction < 0);

    /// <summary>Ett tecken som stiger sakta ovanför någon: en not, ett z, strecken när någon blir rädd.</summary>
    public void Float(string name, Vector2 at, float height, float life = 1.5f, float rise = 14) =>
        Add(name, at + new Vector2(R(-4, 4), 0), height, new Vector2(rise > 0 ? R(-5, 5) : 0, 0), rise, 0, 0.55f, 0.95f, life, 0.95f);

    public void Steam(Vector2 at, float height) => Add("anga", at, height, new Vector2(16 * Wind.Push(at), 0), 9, 0, 0.6f, 0.95f, 1.6f, 0.9f);

    // ---- Gubbarnas egenskaper (PersonView.Gubben.cs), ur platsernas ark ----

    private void AddLoose(string name, Vector2 at, float height, Vector2 velocity, float rise, float gravity, float from, float to, float life, float wait = 0, float spin = 0, float rotation = 0, bool flip = false, Action? begins = null)
    {
        if (_bits.Count >= MaxBits || Eyes is { IsOn: true } eyes && !eyes.Sees(at)) return;
        _bits.Add(new Bit
        {
            Begins = begins, Sprite = PlaceArt.Get(name), Sheet = PlaceArt.Texture, At = at, Height = height, Velocity = velocity, Rise = rise, Gravity = gravity, From = from, To = to,
            Age = -wait, Life = life, Alpha = 1, Spin = spin, Rotation = rotation, Flip = flip, Tone = Colors.White,
        });
    }

    /// <summary>Det som hörs syns: bågarna ur skolklockan och kilarna ur visselpipan, åt det håll den pekar (1 höger, -1 vänster).</summary>
    public void Call(string name, Vector2 at, float height, float direction, float size = 1, float life = 0.4f) =>
        AddLoose(name, at, height, new Vector2(46 * direction, 0), 0, 0, 0.7f * size, 1.25f * size, life, flip: direction < 0);

    /// <summary>En påse smällare som landar: stjärnor som går av en efter en, och rött papper. bang sägs till i den bildruta där var och en går av.</summary>
    public void Crackers(Vector2 at, int count, Action<Vector2> bang)
    {
        float wait = 0;
        for (int i = 0; i < count; i++)
        {
            var spot = at + new Vector2(R(-34, 34), R(-16, 16));
            float height = R(3, 22);
            AddLoose($"small_{_random.RandiRange(0, 2)}", spot, height, Vector2.Zero, 0, 0, 0.55f, R(0.95f, 1.35f), 0.17f, wait, 0, R(-1, 1), begins: () => bang(spot));
            for (int k = 0; k < 2; k++)
                AddLoose($"papper_{_random.RandiRange(0, 1)}", spot, height, new Vector2(R(-60, 60), R(-14, 14)), R(50, 120), 260, 1, 1, R(0.9f, 1.7f), wait, R(-9, 9), R(0, 6));
            wait += R(0.05f, 0.17f);
        }
    }

    /// <summary>Något ur gubbens hand flyger dit och landar. Svarar hur länge det är i luften.</summary>
    public float Toss(string name, Vector2 from, float height, Vector2 to, Action landed)
    {
        float distance = from.DistanceTo(to), time = 0.25f + distance / 420;
        _shots.Add(new Shot { Sprite = PlaceArt.Get(name), Sheet = PlaceArt.Texture, From = from, To = to, StartHeight = height, Arc = 14 + distance * 0.14f, Time = time, Scale = 1, Spin = 9, Landed = landed });
        return time;
    }

    private void Add(string name, Vector2 at, float height, Vector2 velocity, float rise, float gravity, float from, float to, float life, float alpha, float spin = 0, float rotation = 0, bool flip = false, float soot = 0)
    {
        if (_bits.Count >= MaxBits || Eyes is { IsOn: true } eyes && !eyes.Sees(at)) return;
        bool smoke = name == Smoky;
        _bits.Add(new Bit
        {
            Sprite = smoke ? Smoke.Loose(_random.Randf()) : EffectArt.Pick(name, _random.Randf()), At = at, Height = height, Velocity = velocity, Rise = rise, Gravity = gravity, From = from, To = to,
            Life = life, Alpha = alpha, Spin = spin, Rotation = rotation, Flip = flip, Tone = smoke ? Smoke.Sooty(soot) : Colors.White,
        });
    }

    /// <summary>De sura molnens platser just nu. Fylls på varje bildruta.</summary>
    public void SetClouds(List<(Vector2 At, float Scale)> clouds)
    {
        _clouds.Clear();
        _clouds.AddRange(clouds);
    }

    // ---- Varje bildruta ----

    public void Advance(float seconds)
    {
        _clock += seconds;
        for (int i = _shots.Count - 1; i >= 0; i--)
        {
            var s = _shots[i];
            if ((s.Age += seconds) < s.Time) continue;
            _shots.RemoveAt(i);
            s.Landed?.Invoke();
        }
        for (int i = _bits.Count - 1; i >= 0; i--)
        {
            var b = _bits[i];
            b.Age += seconds;
            if (b.Age < 0)
            {
                _bits[i] = b;
                continue;
            }
            if (b.Begins is { } begins)
            {
                b.Begins = null;
                begins();
            }
            if (b.Age >= b.Life)
            {
                _bits.RemoveAt(i);
                continue;
            }
            b.At += b.Velocity * seconds;
            b.Rise -= b.Gravity * seconds;
            b.Height += b.Rise * seconds;
            b.Rotation += b.Spin * seconds;
            if (b.Gravity > 0 && b.Height <= 0) (b.Height, b.Rise, b.Gravity, b.Spin, b.Velocity) = (0, 0, 0, 0, Vector2.Zero);
            _bits[i] = b;
        }
        for (int i = _sprays.Count - 1; i >= 0; i--)
        {
            var (from, to, age) = _sprays[i];
            if (age + seconds > 0.22f) _sprays.RemoveAt(i);
            else _sprays[i] = (from, to, age + seconds);
        }
        bool any = _bits.Count + _shots.Count + _sprays.Count + _clouds.Count > 0;
        if (any || _drew) QueueRedraw();
        _drew = any;
    }

    public override void _Draw()
    {
        // Ångan och molnen pulserar i takt med de tecknade figurerna.
        int beat = (int)(_clock * 3);
        foreach (var (at, scale) in _clouds) Put(EffectArt.All("moln")[(beat + (int)at.X / 40) & 1], at, 0, new Vector2(scale, scale), Colors.White);

        foreach (var b in _bits)
        {
            if (b.Age < 0) continue;
            float t = b.Age / b.Life, size = Mathf.Lerp(b.From, b.To, Mathf.Sqrt(t));
            float alpha = b.Alpha * (1 - Mathf.SmoothStep(0.55f, 1, t));
            Put(b.Sprite, Lay.Point(b.At, b.Height), b.Rotation, new Vector2(b.Flip ? -size : size, size), b.Tone with { A = alpha }, b.Sheet);
        }

        foreach (var s in _shots)
        {
            float t = s.Age / s.Time;
            var ground = Under(s, t);
            float height = Mathf.Lerp(s.StartHeight, s.EndHeight, t) + 4 * s.Arc * t * (1 - t);
            // Skuggan på marken säger hur högt det är.
            Put(EffectArt.Get("dutt"), Lay.Point(ground), 0, new Vector2(0.24f, 0.2f) * s.Scale, new Color(0.2f, 0.17f, 0.12f, 0.3f));
            if (s.Flung && s.Age < Stretched)
            {
                DrawFlung(s, t);
                continue;
            }
            Put(s.Sprite, Lay.Point(ground, height), s.Flung ? s.Turned + s.Spin * (s.Age - Stretched) : s.Spin * s.Age, new Vector2(s.Scale, s.Scale), Colors.White, s.Sheet);
        }

        DrawSetTransformMatrix(Transform2D.Identity);
        foreach (var (from, to, age) in _sprays)
        {
            float t = age / 0.22f;
            var side = (to - from).Orthogonal().Normalized();
            for (int i = 0; i < 9; i++)
            {
                float spread = (i - 4) * 4.5f, ahead = 0.72f + i * 7 % 9 / 9f * 0.28f;
                var at = Lay.Point(from.Lerp(to + side * spread, Mathf.Min(1, t * ahead + 0.08f)));
                DrawLine(at, at + (to - from).Normalized() * 7, new Color(0.17f, 0.13f, 0.1f, 0.8f), 1.7f, true);
            }
        }
    }

    private void Put(EffectSprite sprite, Vector2 at, float rotation, Vector2 scale, Color color, Texture2D? sheet = null)
    {
        DrawSetTransform(at, rotation, scale);
        if (sheet is null) EffectArt.Draw(this, sprite, color);
        else DrawTextureRectRegion(sheet, sprite.Target, sprite.Region, color);
    }
}

/// <summary>Det som blir liggande i gräset en stund: vedträn, krossade ägg, en räfsa som någon släppte. Bleknar bort.</summary>
public partial class GroundMarks : Node2D
{
    private const int Most = 220;
    private const float Fade = 3;

    private sealed class Mark
    {
        public Texture2D Texture = null!;
        public Rect2 Target, Region;
        public Transform2D At;
        public float Left;
    }

    private readonly List<Mark> _marks = new();

    public GroundMarks()
    {
        Name = "Spar";
        TextureFilter = TextureFilterEnum.LinearWithMipmaps;
    }

    public void Add(EffectSprite s, Vector2 at, float seconds, float scale = 1) =>
        Add(EffectArt.Texture, s.Target, s.Region, new Transform2D(0, new Vector2(scale, scale), 0, at), seconds);

    /// <summary>Ett verktyg ur klippdockornas atlas, slängt i gräset.</summary>
    public void AddTool(DollPart part, Vector2 at, float scale, bool left, float seconds)
    {
        // Liggande: vridet och hoptryckt, som marken ses snett uppifrån.
        var lying = new Transform2D(0, new Vector2(1, 0.62f), 0, at) * new Transform2D(left ? -1.25f : 1.2f, new Vector2(scale, scale), 0, Vector2.Zero);
        Add(part.Texture, part.Target, part.Region, lying, seconds);
    }

    /// <summary>Det som hamnar på marken där ingen av de egna ser får ingen bild.</summary>
    public Eyesight? Eyes { get; init; }

    private void Add(Texture2D texture, Rect2 target, Rect2 region, Transform2D at, float seconds)
    {
        if (Eyes is { IsOn: true } eyes && !eyes.Sees(at.Origin)) return;
        if (_marks.Count >= Most) _marks.RemoveAt(0);
        // Det ligger på marken, där den är: läget räknas på den platta kartan och lyfts efter höjden.
        at.Origin = Lay.Point(at.Origin);
        _marks.Add(new Mark { Texture = texture, Target = target, Region = region, At = at, Left = seconds });
        QueueRedraw();
    }

    public void Advance(float seconds)
    {
        bool fading = false;
        for (int i = _marks.Count - 1; i >= 0; i--)
        {
            var m = _marks[i];
            m.Left -= seconds;
            fading |= m.Left < Fade;
            if (m.Left <= 0) _marks.RemoveAt(i);
        }
        if (fading) QueueRedraw();
    }

    public override void _Draw()
    {
        foreach (var m in _marks)
        {
            DrawSetTransformMatrix(m.At);
            DrawTextureRectRegion(m.Texture, m.Target, m.Region, new Color(1, 1, 1, Mathf.Min(1, m.Left / Fade)));
        }
    }
}
