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
/// I en strid rangerar den: framåt och bakåt längs sin egen riktning, med hjulen i marken (Shunt). Den som måste vända sig på fläcken
/// svänger runt bakhjulen, sakta.
///
/// Räknas en gång per tick, bara ur simuleringen, så att hjulspåren (Traces) ligger lika hos alla. PersonView ritar mitt emellan två tick.
/// Alla punkter är på marken, som om den vore platt (Lay).
/// </summary>
public sealed class Wagon
{
    /// <summary>
    /// Ett ekipage på hjul, i figurens egna mått från sidan: var hjulen står framåt från fötterna räknat, halva spårvidden, om hjulen är
    /// smala, och om det gör ett enda spår (cykeln).
    /// </summary>
    public sealed record Axles(float Rear, float Front, float Half, bool Narrow, bool One = false);

    /// <summary>Hjulens plats i figurerna: samma mått som i art/animals/snett.py.</summary>
    private static readonly Dictionary<string, Axles> Kinds = new()
    {
        ["traktorn"] = new(-34, 56, 33, false),
        ["angpiskan"] = new(-62, 26, 34, false),
        ["vedkatapulten"] = new(-38, 32, 27, true),
        ["hoskrindan"] = new(-128, -26, 41, true),
        ["cykelkaren"] = new(-38, 42, 0, true, One: true),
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

    /// <summary>Marken ses så snett att så mycket av djupet syns: LUTNING i art/animals/modell.py.</summary>
    private const float Depth = 0.42f;

    private readonly Axles _axles;
    private readonly float _size;
    private readonly List<Vector2> _behind = new();
    private TilePoint _tile;
    private Vector2 _offset, _speed;
    private Vector2? _look;
    private int _stood, _halted;

    /// <summary>Åt vilket håll den har börjat vända rakt om (1 eller −1), eller 0.</summary>
    private int _about;

    private bool _hurries, _swings, _pivots;

    /// <summary>Var den har stannat, och vart den skulle när den stannade: den som har vänt sig på stället rullar inte tillbaka för det.</summary>
    private (Vector2 At, Vector2 Goal)? _rest;

    public Wagon(Axles axles, float size) => (_axles, _size) = (axles, size);

    public bool IsBike => _axles.One;

    /// <summary>Farten just nu (pixlar per sekund).</summary>
    public float Speed => _speed.Length();

    /// <summary>Bromsar, vart den än skulle.</summary>
    public bool Brakes { get; set; }

    /// <summary>Var den står och slåss, eller null när den inte är framme.</summary>
    public Vector2? Post { get; private set; }

    /// <summary>Så långt bakom platsen ska den vara just nu: den tar sats. Noll är på den.</summary>
    public float Backs { get; set; }

    /// <summary>Hur den står: var på marken, och åt vilket håll den pekar (radianer).</summary>
    public readonly record struct Pose(Vector2 At, float Heading)
    {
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
        return new Pose(_first.At * a + _second.At * (1 - a - c) + _third.At * c, heading);
    }

    /// <summary>Rullar den?</summary>
    public bool Rolls { get; private set; }

    /// <summary>Släpar hjulen åt sidan? Då blir det inget spår.</summary>
    public bool Skids { get; private set; }

    /// <summary>Ställer den på en plats, vänd åt ett håll.</summary>
    public void Place(Vector2 at, Vector2 way)
    {
        _first = _second = _third = new Pose(at, way == Vector2.Zero ? 0 : way.Angle());
        (_speed, _offset, _swings, _pivots, _about, _look, _rest, Post) = (Vector2.Zero, Vector2.Zero, false, false, 0, null, null, null);
        _behind.Clear();
    }

    /// <summary>Åt vilket håll den ska titta när den står. Den vänder bara om det är bakåt. now: en fiende väntar inte.</summary>
    public void Look(Vector2 way, bool now)
    {
        if (way != Vector2.Zero) (_look, _hurries) = (way.Normalized(), now);
    }

    /// <summary>Ett tick. offset är platsen i ledet, räknad från rutan, och fights att den står i en strid och trängs med de andra.</summary>
    public void Tick(Person p, Vector2 offset, bool fights)
    {
        (_first, _second) = (_second, _third);
        var (at, heading) = (_third.At, _third.Heading);
        var sim = PersonView.StandsAt(p);
        // Den som har hejdats av en strid har ofta en väg kvar att gå, men den står still så länge
        _halted = p.StepProgress < p.StepTotal ? 0 : _halted + 1;
        bool goes = p.StepProgress < p.StepTotal || p.IsMoving && !(fights && _halted > 2);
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
        if (_rest is { } rest && !goes && goal.DistanceTo(rest.Goal) < Slack * 2) goal = at;
        else _rest = null;
        if (Brakes) goal = at + _speed * 0.12f;
        var left = goal - at;
        if (!goes && !fights && left.Length() < Slack && _speed.Length() < 12)
        {
            _rest ??= (at, goal);
            (goal, _speed) = (at, Vector2.Zero);
        }
        // Framme i striden: härifrån flyttar den sig bara dit hjulen bär. Har den kommit helt fel kör den dit. Den som har sin plats bakom
        // sig eller åt sidan stannar där den är i stället för att köra runt i trängseln: de andra ställer sig efter den
        bool before = left.Dot(Vector2.FromAngle(heading)) > 0.5f * left.Length();
        if (!fights || goes || Post is { } post && post.DistanceTo(goal) > 1.2f * T) Post = null;
        else if (Post is null && (left.Length() < 26 || left.Length() < 0.7f * T && _stood > 12 || left.Length() < 0.9f * T && !before)) Post = at;
        if (Post is not null || _hurries && !IsBike && !goes && _rest is not null)
        {
            Shunt(at, heading);
            return;
        }

        float off = left.Length() > 20 ? Mathf.Abs(Mathf.AngleDifference(heading, left.Angle())) : 0;
        // Framhjulen styr och bakhjulen dras efter. Räknat från fötterna: så långt fram är de ena, och så långt är det mellan dem.
        float ahead = Mathf.Max(8, _axles.Front * _size), wheelbase = Mathf.Max(24, ahead - _axles.Rear * _size);
        _swings = off > (_swings ? 1.0f : 1.8f);
        var way = Vector2.FromAngle(heading);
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
        Rolls = at.DistanceTo(_second.At) > 0.4f;
        Skids = _pivots = false;
        // Den som har stannat vänder sig åt det håll gruppen ska titta
        if (_look is { } look && !Rolls && Mathf.Abs(Mathf.AngleDifference(heading, look.Angle())) > 1.5f)
        {
            heading = Turned(heading, look.Angle(), 0.3f);
            Skids = true;
        }
        _look = null;
        _third = new Pose(at, heading);
    }

    /// <summary>Så fort svänger den runt bakhjulen på fläcken (radianer per tick), och så fort kör den när den tar sats och när den kör på (pixlar per sekund).</summary>
    private const float Pivot = 0.11f, Backward = 62, Charge = 135;

    /// <summary>
    /// På sin plats i en strid. Den rullar bara längs sin egen riktning: bakåt för att ta sats (Backs) och fram igen med full fart, och
    /// svänger mot fienden medan den rullar. Är fienden för långt åt sidan svänger den runt bakhjulen.
    /// </summary>
    private void Shunt(Vector2 at, float heading)
    {
        var way = Vector2.FromAngle(heading);
        float had = _speed.Dot(way), left = Post is { } post ? (post - at).Dot(way) - Backs : 0;
        // Den bromsar mjukt när den backar, men kör på med farten uppe och stannar mot den som står i vägen
        float wish = Mathf.Abs(left) < 3 ? 0 : left > 0 ? Charge : -Mathf.Min(Backward, Mathf.Sqrt(2 * 200 * -left));
        float speed = Mathf.MoveToward(had, wish, wish > 0 ? 34 : had > 0 ? 90 : 16);
        float rolled = speed * Dt;
        if (left > 0 && rolled > left) rolled = left;
        float off = _look is { } look ? Mathf.AngleDifference(heading, look.Angle()) : 0;
        // Så mycket hinner framhjulen svänga den på den biten
        float bends = Mathf.Abs(rolled) / Mathf.Max(24, (_axles.Front - _axles.Rear) * _size);
        _pivots = Mathf.Abs(off) > (_pivots ? 0.12f : 0.5f);
        float turned = Turned(heading, heading + off, bends + (_pivots ? Pivot : 0));
        Skids = _pivots && Pivot > bends;
        // Bakhjulen rullar rakt fram, och resten svänger runt dem
        var next = Vector2.FromAngle(turned);
        at += way * rolled + (way - next) * (_axles.Rear * _size);
        // Den som vände sig på fläcken står rätt där den hamnade
        if (Skids && Post is not null && Backs == 0) Post = at;
        _speed = next * speed;
        Rolls = Mathf.Abs(rolled) > 0.4f || _pivots;
        _look = null;
        _third = new Pose(at, turned);
    }

    /// <summary>
    /// Ett stycke mot vinkeln. Rakt om går den över framsidan, mot oss. Hållet väljs en gång: den som pekar rakt mot oss eller rakt bort
    /// passerar mitten med första stycket, och valde den om i varje tick vred den fram och tillbaka och rullade vidare åt fel håll.
    /// </summary>
    private float Turned(float from, float to, float most)
    {
        float d = Mathf.AngleDifference(from, to);
        if (Mathf.Abs(d) > 3.0f)
        {
            if (_about == 0) _about = Mathf.Cos(from) > 0 ? 1 : -1;
            d = Mathf.Abs(d) * _about;
        }
        else _about = 0;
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

    /// <summary>En längdenhet åt ett håll på marken, i bild: hel åt sidan och kortare mot oss och ifrån oss.</summary>
    public static Vector2 Along(Vector2 way) => way / Mathf.Sqrt(way.X * way.X + way.Y * way.Y / (Depth * Depth));

    /// <summary>
    /// Hur figuren ligger i bild. Den är ritad i några vinklar, och shown är den som visas (Klippdocka.Shown, i radianer): resten av
    /// vägen till riktningen den rullar åt skjuvas den, så att den vrids också mellan två bilder. Dessutom lutar den efter marken under
    /// hjulen. Origo är fötterna, i nodens mått.
    /// </summary>
    public Transform2D Stand(in Pose pose, float shown)
    {
        Vector2 along = Along(pose.Way), drawn = Along(Vector2.FromAngle(shown));
        float rear = _axles.Rear * _size, front = _axles.Front * _size;
        float under = Lay.Height(pose.At + along * rear), climb = (Lay.Height(pose.At + along * front) - under) / (front - rear);
        // Rakt framifrån går det inte att skjuva, och en backe syns inte som en lutning
        float gives = drawn.X / Mathf.Max(0.12f, drawn.X * drawn.X), level = Mathf.Min(1, drawn.X * drawn.X / 0.12f);
        float slant = (Mathf.Clamp(along.Y - drawn.Y, -Most, Most) - climb) * gives;
        return new Transform2D(new Vector2(1, slant) * _size, new Vector2(0, _size), new Vector2(0, (Lay.Height(pose.At) + climb * rear - under) * level));
    }

    /// <summary>Så mycket skjuvas den som mest: den som slåss kan vända sig fortare än bilden hinner med.</summary>
    private const float Most = 0.2f;

    /// <summary>Var bakhjulen står på marken när figuren ritas så: ett på var sida, och åt vilket håll de rullar.</summary>
    public (Vector2 One, Vector2 Other, Vector2 Way) BackWheels(in Pose pose)
    {
        var way = pose.Way;
        var along = Along(way);
        var across = new Vector2(-along.Y / Depth, along.X * Depth) * (_axles.Half * _size);
        // Från sidan står figuren på de närmaste hjulen, och snett framifrån halvvägs in mot mitten (halv i art/animals/modell.py)
        float near = Mathf.Abs(across.Y) * (0.5f + 0.5f * Mathf.SmoothStep(0.96f, 1, Mathf.Abs(way.X)));
        var middle = pose.At + along * (_axles.Rear * _size) - new Vector2(0, near);
        return (middle + across, middle - across, way);
    }
}
