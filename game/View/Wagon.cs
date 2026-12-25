using System;
using System.Collections.Generic;
using Godot;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Game.View;

/// <summary>
/// Hur det som har hjul rullar: traktorn, cyklarna, höskrindan, ångpiskan och vedkatapulten. Simuleringen flyttar dem ruta för ruta med
/// tvära hörn, och en kärra kan inte gå åt sidan eller byta håll på fläcken. Här rundas vägen, farten växer och avtar mjukt, och
/// bakhjulen följer efter framvagnen, så att ekipaget pekar dit det rullar.
///
/// Räknas en gång per tick, bara ur simuleringen, så att hjulspåren (Traces) ligger lika hos alla. PersonView ritar mitt emellan två tick.
/// Alla punkter är på marken, som om den vore platt (Lay).
/// </summary>
public sealed class Wagon
{
    /// <summary>
    /// Ett ekipage på hjul, i figurens egna mått från sidan: var hjulen står framåt från fötterna räknat, halva spårvidden, om hjulen är
    /// smala, och om det gör ett enda spår (cykeln). Toward och Away är hur långt under fötterna bakhjulen är ritade framifrån och bakifrån.
    /// </summary>
    public sealed record Axles(float Rear, float Front, float Half, bool Narrow, float Toward, float Away, bool One = false);

    /// <summary>Hjulens plats i figurerna i art/animals. Framifrån och bakifrån är de ritade i ekipage.py.</summary>
    private static readonly Dictionary<string, Axles> Kinds = new()
    {
        ["traktorn"] = new(-34, 56, 33, false, -9, 5),
        ["angpiskan"] = new(-62, 26, 34, false, -9, 3),
        ["vedkatapulten"] = new(-38, 32, 28, true, -9, 3),
        ["hoskrindan"] = new(-128, -26, 41, true, -42, 20),
        ["cykelkaren"] = new(-38, 42, 0, true, -7, 3, One: true),
    };

    /// <summary>Hjulen på enheten, eller null för den som går på fötter, klövar eller hovar.</summary>
    public static Axles? Of(string unit) => Kinds.GetValueOrDefault(unit);

    private const float T = WorldView.Tile, Dt = 1f / Sim.GameState.TicksPerSecond;

    /// <summary>Så lång bit av vägen åt varje håll jämnas hörnen över, och så många sekunder efter kommer vagnen.</summary>
    private const float Round = T, Lag = 0.28f;

    /// <summary>Så mycket fortare får den gå på ett tick (pixlar per sekund).</summary>
    private const float Gathers = 16;

    /// <summary>Så mycket går framhjulen att vrida (radianer).</summary>
    private const float Sharpest = 1.0f;

    /// <summary>Den som står rör sig inte för mindre än så.</summary>
    private const float Slack = 8;

    /// <summary>Marken ses så snett att hälften av djupet syns, som i art/gomt/mejeribil.py.</summary>
    private const float Depth = 0.5f;

    private readonly Axles _axles;
    private readonly float _size;
    private readonly List<Vector2> _behind = new();
    private TilePoint _tile;
    private Vector2 _offset, _speed;
    private float _side;
    private Vector2? _look;
    private int _stood;
    private readonly bool _allRound;
    private bool _hurries, _swings, _straight;

    /// <summary>allRound är att figuren också är ritad framifrån och bakifrån. Då lutar den inte när den kör rakt upp eller ner.</summary>
    public Wagon(Axles axles, float size, bool allRound) => (_axles, _size, _allRound) = (axles, size, allRound);

    /// <summary>
    /// Hur den står: var på marken, åt vilket håll den pekar (radianer), vilken sida av figuren som syns (1 är åt höger, -1 speglad, och
    /// mitt emellan är den på väg runt) och hur mycket den visas framifrån eller bakifrån i stället för från sidan, 0 till 1.
    /// </summary>
    public readonly record struct Pose(Vector2 At, float Heading, float Side, float Straight)
    {
        public bool Mirrored => Side < 0;

        public Vector2 Way => Vector2.FromAngle(Heading);
    }

    /// <summary>Var den har räknats fram till efter vart och ett av de tre senaste ticken.</summary>
    private Pose _first, _second, _third;

    /// <summary>Hur den stod i bild när ticket började och hur den står när det är slut.</summary>
    public Pose Was => Between(0);
    public Pose Now => Between(1);

    /// <summary>
    /// Mitt emellan två tick, på en mjuk båge förbi de tre senaste platserna (en kvadratisk B-spline). Farten och svängen ändras jämnt
    /// genom hela ticket. Rakt från plats till plats skulle ekipaget byta håll i små knyckar tio gånger i sekunden. Det kostar ett halvt tick.
    /// </summary>
    public Pose Between(float part)
    {
        float a = (1 - part) * (1 - part) / 2, c = part * part / 2;
        float heading = _second.Heading + a * Mathf.AngleDifference(_second.Heading, _first.Heading) + c * Mathf.AngleDifference(_second.Heading, _third.Heading);
        return new Pose(_first.At * a + _second.At * (1 - a - c) + _third.At * c, heading, _first.Side * a + _second.Side * (1 - a - c) + _third.Side * c, _first.Straight * a + _second.Straight * (1 - a - c) + _third.Straight * c);
    }

    /// <summary>Rullar den?</summary>
    public bool Rolls { get; private set; }

    /// <summary>Släpar hjulen åt sidan? Då blir det inget spår.</summary>
    public bool Skids { get; private set; }

    /// <summary>Ställer den på en plats, vänd åt ett håll.</summary>
    public void Place(Vector2 at, Vector2 way)
    {
        _first = _second = _third = new Pose(at, way == Vector2.Zero ? 0 : way.Angle(), way.X < 0 ? -1 : 1, 0);
        (_speed, _offset, _swings, _straight, _look) = (Vector2.Zero, Vector2.Zero, false, false, null);
        _side = _third.Side;
        _behind.Clear();
    }

    /// <summary>Åt vilket håll den ska titta när den står. Den vänder bara om det är bakåt. now: en fiende väntar inte.</summary>
    public void Look(Vector2 way, bool now)
    {
        if (!_allRound) way = new Vector2(Mathf.Abs(way.X) < 0.01f ? 0 : Mathf.Sign(way.X), 0);
        if (way != Vector2.Zero) (_look, _hurries) = (way.Normalized(), now);
    }

    /// <summary>Ett tick. offset är platsen i ledet, räknad från rutan, och fights att den står i en strid och trängs med de andra.</summary>
    public void Tick(Person p, Vector2 offset, bool fights)
    {
        (_first, _second) = (_second, _third);
        var (at, heading) = (_third.At, _third.Heading);
        var sim = PersonView.StandsAt(p);
        bool goes = p.StepProgress < p.StepTotal || p.IsMoving;
        if (p.Tile != _tile)
        {
            _behind.Add(WorldView.TileCenter(p.From));
            if (_behind.Count > 4) _behind.RemoveAt(0);
            _tile = p.Tile;
        }
        _stood = goes ? 0 : _stood + 1;
        if (_stood > 5) _behind.Clear();
        // Platsen i ledet byts medan man rullar, inte med ett kliv åt sidan
        _offset = _offset.MoveToward(offset, fights ? 14 : 3 + 0.3f * _speed.Length() * Dt);
        var goal = Even(p, sim) + _offset;
        var left = goal - at;
        if (!goes && !fights && left.Length() < Slack && _speed.Length() < 12) (goal, _speed) = (at, Vector2.Zero);

        float off = left.Length() > 20 ? Mathf.Abs(Mathf.AngleDifference(heading, left.Angle())) : 0;
        // Framhjulen styr och bakhjulen dras efter. Räknat från fötterna: så långt fram är de ena, och så långt är det mellan dem.
        float ahead = Mathf.Max(8, _axles.Front * _size), wheelbase = Mathf.Max(24, ahead - _axles.Rear * _size);
        _swings = !fights && off > (_swings ? 1.0f : 1.8f);
        var way = Vector2.FromAngle(heading);
        if (fights)
        {
            var moved = Glide(at, goal) - at;
            at += moved;
            if (moved.Length() > 0.3f && _look is null) heading = (moved + way * wheelbase).Angle();
        }
        else
        {
            // Målet ligger bakom: runt i en snäv sväng, inte baklänges
            var had = _speed.Length();
            if (_swings) _speed = Vector2.FromAngle(Turned(heading, left.Angle(), Sharpest)) * Mathf.MoveToward(had, 60, 20);
            var moved = _swings ? _speed * Dt : Glide(at, goal) - at;
            // Den som har kommit efter tar igen det efter hand
            float most = had + Gathers;
            if (_speed.Length() > most) (moved, _speed) = (moved.LimitLength(most * Dt), _speed.LimitLength(most));
            // Hjulen går inte att vrida hur mycket som helst, men den som ska flytta sig en tvärhand får rätta till sig
            float steer = Mathf.AngleDifference(heading, moved.Angle()), turns = Mathf.Lerp(Mathf.Pi, Sharpest, Mathf.SmoothStep(8, 28, left.Length()));
            if (Mathf.Abs(steer) > turns)
            {
                float back = Mathf.Sign(steer) * turns - steer;
                (moved, _speed) = (moved.Rotated(back), _speed.Rotated(back));
            }
            heading = (moved + way * wheelbase).Angle();
            at += moved + (way - Vector2.FromAngle(heading)) * ahead;
        }
        Rolls = at.DistanceTo(_second.At) > 0.4f;
        Skids = fights;
        // Den som slåss vänder sig mot fienden, den som har stannat åt det håll gruppen ska titta
        if (_look is { } look && (!Rolls || fights) && Mathf.Abs(Mathf.AngleDifference(heading, look.Angle())) > (_hurries ? 0.3f : 1.5f))
        {
            heading = Turned(heading, look.Angle(), _hurries && fights ? 0.8f : 0.3f);
            Skids = true;
        }
        _look = null;
        // Rakt upp eller ner är den vänd som den var. Framifrån och bakifrån syns det bara på vimpeln, och den ska inte hoppa fram och tillbaka
        float x = Mathf.Cos(heading);
        if (Mathf.Abs(x) > (_straight ? 0.45f : 0.12f)) _side = Mathf.Sign(x);
        // Snett syns den alltid från sidan, hur den än kom dit: annars kör grannarna i ledet åt samma håll i var sin vy
        _straight = _allRound && Mathf.Abs(Mathf.Sin(heading)) > Mathf.Abs(x) * (_straight ? 1.25f : 1.7f);
        _third = new Pose(at, heading, Mathf.MoveToward(_second.Side, _side, _hurries && Skids ? 1 : 0.5f), Mathf.MoveToward(_second.Straight, _straight ? 1 : 0, 0.35f));
    }

    /// <summary>Ett stycke mot vinkeln. Rakt om går den över framsidan, mot oss.</summary>
    private static float Turned(float from, float to, float most)
    {
        float d = Mathf.AngleDifference(from, to);
        if (Mathf.Abs(d) > 3.0f) d = Mathf.Cos(from) > 0 ? Mathf.Abs(d) : -Mathf.Abs(d);
        return Mathf.Wrap(from + Mathf.Clamp(d, -most, most), -Mathf.Pi, Mathf.Pi);
    }

    /// <summary>Mot målet som en dämpad fjäder: farten byts aldrig i ett hopp.</summary>
    private Vector2 Glide(Vector2 at, Vector2 goal)
    {
        const float omega = 2 / Lag, x = omega * Dt;
        const float decay = 1 / (1 + x + 0.48f * x * x + 0.235f * x * x * x);
        var change = (at - goal).LimitLength(2.2f * T);
        var near = at - change;
        var push = (_speed + change * omega) * Dt;
        _speed = (_speed - push * omega) * decay;
        return near + (change + push) * decay;
    }

    // ---- Vägen genom rutorna ----

    /// <summary>
    /// Platsen på vägen när hörnen är jämnade: ett medelvärde av vägen en bit bakåt och lika långt framåt. En väg som går i trappsteg
    /// mellan rakt och snett blir nästan rak, och ett hörn blir en båge. Bitarna är lika långa, så den kommer varken före eller efter.
    /// </summary>
    private Vector2 Even(Person p, Vector2 sim)
    {
        float reach = Mathf.Min(Round, Mathf.Min(Behind(float.MaxValue, sim).Length, Ahead(float.MaxValue, p, sim).Length));
        if (reach < 2) return sim;
        const int steps = 6;
        var (sum, weights) = (sim * (steps + 1), (float)(steps + 1));
        for (int i = 1; i <= steps; i++)
        {
            float u = reach * i / steps, w = steps + 1 - i;
            sum += (Behind(u, sim).At + Ahead(u, p, sim).At) * w;
            weights += 2 * w;
        }
        return sum / weights;
    }

    /// <summary>Punkten så långt bakåt på vägen, eller hur långt den räcker (högst Round).</summary>
    private (Vector2 At, float Length) Behind(float far, Vector2 from)
    {
        float gone = 0;
        for (int i = _behind.Count - 1; i >= 0 && gone < Round; i--)
            if (Walk(ref from, _behind[i], far, ref gone)) return (from, gone);
        return (from, gone);
    }

    private static (Vector2 At, float Length) Ahead(float far, Person p, Vector2 from)
    {
        // Längre fram än rutan efter nästa berättar simuleringen inte
        float gone = 0;
        if (!Walk(ref from, WorldView.TileCenter(p.Tile), far, ref gone)) Walk(ref from, WorldView.TileCenter(p.Around.After), far, ref gone);
        return (from, gone);
    }

    /// <summary>Går till nästa hörn. Sant när far är nått på vägen dit.</summary>
    private static bool Walk(ref Vector2 at, Vector2 to, float far, ref float gone)
    {
        float d = at.DistanceTo(to);
        if (gone + d >= far)
        {
            at = d < 0.01f ? to : at.Lerp(to, (far - gone) / d);
            gone = far;
            return true;
        }
        (at, gone) = (to, gone + d);
        return false;
    }

    // ---- I bild ----

    /// <summary>Det mesta en figur som är ritad från sidan lutar när den kör snett (radianer), och hur mycket smalare den är rakt uppåt.</summary>
    private const float Steepest = 0.6f, Narrowing = 0.3f;

    /// <summary>
    /// Hur figuren, som är ritad från sidan, ligger i bild: skjuvad och lite hoptryckt när den är på väg snett uppåt eller nedåt, och lutad
    /// efter marken under hjulen. Origo är fötterna, i nodens mått.
    /// </summary>
    public Transform2D Stand(in Pose pose)
    {
        var axis = Axis(pose);
        float rear = _axles.Rear * _size, front = _axles.Front * _size;
        float under = Lay.Height(pose.At + axis * rear), climb = (Lay.Height(pose.At + axis * front) - under) / (front - rear);
        // Framifrån syns en backe inte som en lutning
        float side = pose.Mirrored ? -1 : 1, shown = 1 - pose.Straight;
        return new Transform2D(new Vector2(Mathf.Abs(axis.X), side * (axis.Y - climb * shown)) * _size, new Vector2(0, _size), new Vector2(0, (Lay.Height(pose.At) + climb * rear - under) * shown));
    }

    /// <summary>
    /// Åt vilket håll dockan ska vändas, om den ska vara speglad eller inte. Vyn väljs här och inte av dockan: spåren rättar sig efter
    /// den, och de får inte bero på vad som har ritats.
    /// </summary>
    public Vector2 Faces(in Pose pose, bool mirrored) => new((mirrored ? -1 : 1) * (_straight ? 0.02f : 1), pose.Way.Y * (_straight ? 1 : 0.5f));

    /// <summary>En längdenhet framåt på figuren, i bild. Lite mindre snett än den rullar: en bild från sidan tål inte mer.</summary>
    private static Vector2 Axis(in Pose pose)
    {
        var way = pose.Way;
        float wide = 1 - Narrowing * way.Y * way.Y, steep = Mathf.Atan2(way.Y, Mathf.Abs(way.X)), side = pose.Mirrored ? -1 : 1;
        // På väg runt syns den nästan rakt framifrån. En figur som har en sådan vy vänder sig själv.
        return new Vector2(side * wide * Mathf.Max(0.12f, Mathf.Abs(pose.Side)), wide * Mathf.Tan(Steepest * Mathf.Tanh(steep / Steepest))).Lerp(new Vector2(side, 0), pose.Straight);
    }

    /// <summary>Var bakhjulen står på marken när figuren ritas så: ett på var sida, och åt vilket håll de rullar.</summary>
    public (Vector2 One, Vector2 Other, Vector2 Way) BackWheels(in Pose pose)
    {
        var way = pose.Way;
        var along = way / Mathf.Sqrt(way.X * way.X + way.Y * way.Y / (Depth * Depth));
        var across = new Vector2(-along.Y / Depth, along.X * Depth) * (_axles.Half * _size);
        // Från sidan står figuren på de närmaste hjulen, så mitten mellan spåren är lite längre in. Snett uppåt går spåren ut mitt under den.
        float shown = Mathf.SmoothStep(1, 0.7f, Mathf.Abs(way.Y));
        var side = along.Lerp(Axis(pose with { Straight = 0 }), shown) * (_axles.Rear * _size) - new Vector2(0, Mathf.Abs(across.Y) * shown);
        var straight = new Vector2(0, (way.Y > 0 ? _axles.Toward : _axles.Away) * _size);
        var middle = pose.At + side.Lerp(straight, pose.Straight);
        return (middle + across, middle - across, way);
    }
}
