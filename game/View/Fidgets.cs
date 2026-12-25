using System.Collections.Generic;
using Godot;

namespace Hallonkriget.Game.View;

/// <summary>Hur det är med den som står och väntar. Avgör vilka småsaker hen gör.</summary>
public enum Mind { Calm, Hungry, Sour, Waiting, InRank, SeesFoe, SeesFight, Rain }

/// <summary>
/// Småsakerna någon gör när hen står still: kliar sig, drar upp byxorna, tittar upp mot himlen, pratar med den bredvid.
/// Rörelserna är gester ur art/people/gester.py och läggs ovanpå viloläget. Bara utseende, så slumpen är vyns egen: den
/// räknas ur personens nummer och ticket, och en film blir därför densamma två gånger.
///
/// En hand i luften bredvid någon annan läses lätt som ett slag (F29). Därför rör sig få åt gången och sällan, ingen lyfter
/// handen mot den som står tätt framför, den som har något i handen vänder sig inte om i onödan, och två som pratar vänder
/// sig mot varandra innan någon av dem lyfter handen.
///
/// Det någon gör just när något händer (regnet kommer, huset är färdigt) väljs i PersonView.Marker.cs, och går genom samma Take.
/// </summary>
public sealed class Fidgets
{
    /// <summary>Gesterna och hur ofta de kommer. * är en hand (blir _f eller _b), + båda, / vapnet och - ingen.</summary>
    private static readonly Dictionary<Mind, (string Name, int Weight)[]> Habits = new()
    {
        [Mind.Calm] = new[] { ("-vikt", 6), ("-molnen", 4), ("*mossa", 3), ("*kli", 3), ("-om_axeln", 2), ("-grus", 2), ("*hoft", 2), ("+rygg", 2), ("+byxor", 2), ("*gaspa", 2), ("*panna", 1), ("*skugga", 1) },
        [Mind.Hungry] = new[] { ("*mage", 7), ("-vikt", 3), ("*gaspa", 2), ("-molnen", 2) },
        [Mind.Sour] = new[] { ("+kors", 7), ("-grus", 3), ("-vikt", 3), ("*hoft", 3) },
        [Mind.Waiting] = new[] { ("-vikt", 5), ("-om_axeln", 4), ("*skugga", 4), ("*hoft", 3), ("-molnen", 2), ("*mossa", 2), ("+rygg", 1), ("*panna", 1) },
        [Mind.InRank] = new[] { ("-vikt", 6), ("/luta", 6), ("*mossa", 2), ("-molnen", 2), ("-om_axeln", 1), ("*kli", 1), ("*gaspa", 1) },
        // Står och ser på när andra slåss, vänd dit
        [Mind.SeesFight] = new[] { ("*oj", 4), ("*skugga", 4), ("-haja", 4), ("-vikt", 3), ("-skaka_pa_huvudet", 2) },
        [Mind.Rain] = new[] { ("*regn_hatt", 5), ("*regn_krage", 5), ("-regn_duck", 2), ("-vikt", 4), ("*regn_kolla", 2), ("-om_axeln", 1), ("-molnen", 1) },
        [Mind.SeesFoe] = new[] { ("-vikt", 5), ("*skugga", 3), ("*mossa", 1) },
    };

    /// <summary>Så många tick tar en replik, med luft efter.</summary>
    private const int Line = 43;

    /// <summary>Får veta varje småsak när den börjar: figuren, gesten och platsen. För provscenen (Stridsprov --smasaker).</summary>
    public static System.Action<Klippdocka, string, Vector2>? Watch { get; set; }

    private readonly int _id;
    private readonly Queue<(int At, string Motion)> _lines = new();
    private int _next = -1;
    private Fidgets? _with;
    private Vector2 _toward;
    private int _turnAt;

    public Fidgets(int id) => _id = id;

    /// <summary>Står och gör ingenting särskilt, så att någon kan börja prata med hen.</summary>
    public bool Free { get; private set; }

    /// <summary>
    /// Ett tick för den som står still. crowd är alla som står i närheten: två bredvid varandra gör aldrig samma sak på
    /// samma gång, och ibland pratar de med varandra i stället. maySwing är falskt för den som står i led: hen vänder sig inte om.
    /// </summary>
    public void Tick(Klippdocka doll, int tick, Mind mind, Vector2 at, FidgetCrowd crowd, bool maySwing = true)
    {
        crowd.Stand(this, at, maySwing);
        Free = false;
        if (_with is not null)
        {
            Converse(doll, tick, at);
            return;
        }
        if (_next < 0)
        {
            // Har just stannat, eller syns för första gången.
            _next = tick + 10 + (int)(new TileRandom(_id, tick, 71).Next() * 80);
            return;
        }
        Free = maySwing && mind is Mind.Calm or Mind.Waiting && doll.Gesturing is null;
        if (tick < _next || doll.Gesturing is not null) return;
        var r = new TileRandom(_id, tick, 70);
        float pause = r.Next();
        // Den som står i led står mest still.
        _next = tick + (maySwing ? 35 + (int)(pause * pause * 110) : 50 + (int)(pause * pause * 150));
        bool holds = !doll.HandFree('F');
        if (Free)
        {
            // Den som går förbi får en vinkning, och den som har fått stryk en lyftad mössa
            float greets = r.Next();
            if (crowd.Passer(at) is var (passer, beaten) && greets < (beaten ? 0.7f : 0.25f) && Hand(doll, beaten ? "mossa" : "vinka") is { } hail && Turn(doll, passer.X - at.X, at, crowd)
                && Start(doll, hail, at, tick, crowd)) return;
            if (r.Chance(0.35f) && crowd.Neighbour(this, at) is var (other, there) && Turn(doll, there.X - at.X, at, crowd))
            {
                Chat(other, at, there, tick, lines: r.Chance(0.5f) ? 2 : 3);
                return;
            }
            if (!holds && r.Chance(0.15f)) doll.Face(new Vector2(doll.Mirrored ? 1 : -1, 0));
        }
        bool tight = doll.View == DollView.Side && crowd.InFront(this, at, doll.Mirrored ? -1 : 1);
        var habits = Habits[mind];
        int total = 0;
        foreach (var h in habits) total += h.Weight;
        // Några försök: den som inte har handen fri eller ser grannen göra samma sak tar något annat.
        for (int i = 0; i < 6; i++)
        {
            int pick = (int)(r.Next() * total);
            string name = "";
            foreach (var h in habits)
            {
                if ((pick -= h.Weight) >= 0) continue;
                name = h.Name;
                break;
            }
            string? motion = name[0] switch
            {
                '*' or '+' when tight => null,
                '*' => Hand(doll, name[1..]),
                '+' => doll.HandFree('F') && doll.HandFree('B') && (name != "+byxor" || !doll.HasSkirt) ? name[1..] : null,
                '/' => doll.Figure.Hold != "vapen" ? null : doll.HandFree('B') ? name[1..] : name[1..] + "_lock",
                _ => name[1..],
            };
            if (motion is not null && Start(doll, motion, at, tick, crowd, hand: name[0] is '*' or '+')) return;
        }
    }

    /// <summary>Går eller gör något annat. Nästa gång hen stannar börjar det om, och den hen pratade med står kvar.</summary>
    public void Leave(Klippdocka doll)
    {
        if (_next < 0) return;
        _next = -1;
        Free = false;
        _with?.Hush();
        Hush();
        doll.StopGesture();
    }

    // ---- Samtalet ----

    /// <summary>De turas om: den ena berättar medan den andra hör på, två eller tre gånger.</summary>
    private void Chat(Fidgets other, Vector2 at, Vector2 there, int tick, int lines)
    {
        (_with, _toward, _turnAt) = (other, there, tick);
        (other._with, other._toward, other._turnAt) = (this, at, tick + 3);
        int t = tick + 9;
        for (int i = 0; i < lines; i++, t += Line)
        {
            var (tells, hears) = i % 2 == 0 ? (this, other) : (other, this);
            tells._lines.Enqueue((t, "prata"));
            hears._lines.Enqueue((t + 5, "lyssna"));
        }
    }

    private void Converse(Klippdocka doll, int tick, Vector2 at)
    {
        if (tick < _turnAt) return;
        doll.Face(new Vector2(_toward.X - at.X, 0));
        if (doll.Gesturing is not null) return;
        if (_lines.Count == 0)
        {
            Hush();
            _next = tick + 25 + (int)(new TileRandom(_id, tick, 71).Next() * 60);
            return;
        }
        if (tick < _lines.Peek().At) return;
        string motion = _lines.Dequeue().Motion;
        // Den som har något i handen låter det vara där det är och pratar med huvudet.
        Do(doll, motion != "prata" ? motion : doll.HandFree('F') ? "prata_f" : "samtal", at);
    }

    private void Hush()
    {
        _with = null;
        _lines.Clear();
    }

    /// <summary>Vänder sig om, utom om hen har något i handen som skulle svepa över den som står bredvid.</summary>
    private bool Turn(Klippdocka doll, float side, Vector2 at, FidgetCrowd crowd)
    {
        if (doll.View == DollView.Side && doll.Mirrored != side < 0 && !doll.HandFree('F') && (crowd.InFront(this, at, 1) || crowd.InFront(this, at, -1))) return false;
        doll.Face(new Vector2(side, 0));
        return true;
    }

    private static string? Hand(Klippdocka doll, string name) => doll.HandFree('F') ? name + "_f" : doll.HandFree('B') ? name + "_b" : null;

    private static bool Start(Klippdocka doll, string motion, Vector2 at, int tick, FidgetCrowd crowd, bool hand = true)
    {
        if (!doll.Can(motion) || !crowd.Take(motion.TrimEnd('f', 'b').TrimEnd('_'), hand, at, tick)) return false;
        Do(doll, motion, at);
        return true;
    }

    /// <summary>Gör gesten, om figuren kan den.</summary>
    public static bool Do(Klippdocka doll, string motion, Vector2 at)
    {
        if (!doll.Can(motion)) return false;
        doll.Gesture(motion);
        Watch?.Invoke(doll, motion, at);
        return true;
    }
}

/// <summary>Vilka som står och går i närheten av varandra, och vad de nyss gjorde.</summary>
public sealed class FidgetCrowd
{
    private const float Near = WorldView.Tile * 3.2f;

    /// <summary>Så nära framför sig har ingen någon när hen lyfter handen: en armlängd och en halv kropp.</summary>
    private const float Room = 46;

    /// <summary>Så länge är en gest i minnet, och så länge är det bara en i klungan som har handen uppe.</summary>
    private const int Remembered = 90, HandsApart = 28;

    private readonly List<(string Name, bool Hand, Vector2 At, int Tick)> _recent = new();
    private List<(Fidgets Who, Vector2 At, bool MaySwing)> _standing = new(), _stood = new();
    private List<(Vector2 At, bool Beaten)> _walking = new(), _walked = new();

    /// <summary>Ett nytt tick: de som stod förra gången är de man kan prata med nu.</summary>
    public void NextTick(int tick)
    {
        (_standing, _stood) = (_stood, _standing);
        (_walking, _walked) = (_walked, _walking);
        _standing.Clear();
        _walking.Clear();
        _recent.RemoveAll(r => tick - r.Tick > Remembered || r.Tick > tick);
    }

    public void Stand(Fidgets who, Vector2 at, bool maySwing) => _standing.Add((who, at, maySwing));
    public void Walk(Vector2 at, bool beaten = false) => _walking.Add((at, beaten));

    /// <summary>
    /// Får gesten göras här? Inte om någon i närheten nyss gjorde den, inte i samma ögonblick som grannens, och inte med handen
    /// medan grannen har sin i luften.
    /// </summary>
    public bool Take(string gesture, bool hand, Vector2 at, int tick)
    {
        foreach (var r in _recent)
        {
            float d = r.At.DistanceTo(at);
            if (d < (hand ? Near : Near / 2) && r.Name == gesture || d < Near / 2 && tick - r.Tick < (hand && r.Hand ? HandsApart : 4)) return false;
        }
        _recent.Add((gesture, hand, at, tick));
        return true;
    }

    /// <summary>Står det någon tätt framför, åt höger (1) eller vänster (-1)?</summary>
    public bool InFront(Fidgets me, Vector2 at, int side)
    {
        foreach (var (who, there, _) in _stood)
            if (who != me && (there.X - at.X) * side is > 0 and < Room && Mathf.Abs(there.Y - at.Y) < 30) return true;
        return false;
    }

    /// <summary>
    /// Den man kan prata med: ledig, i jämnhöjd, på samtalsavstånd och utan någon emellan. Står de tätare än så når handen fram till
    /// den andre, och står de snett ser det ut som att den som pratar vänder sig till ingen.
    /// </summary>
    public (Fidgets Who, Vector2 At)? Neighbour(Fidgets me, Vector2 at)
    {
        (Fidgets, Vector2)? best = null;
        float nearest = float.MaxValue;
        foreach (var (who, there, _) in _stood)
        {
            float d = Mathf.Abs(there.X - at.X);
            if (who == me || Mathf.Abs(there.Y - at.Y) > 28 || d >= nearest) continue;
            (nearest, best) = (d, d is > Room - 6 and < 105 && who.Free ? (who, there) : null);
        }
        return best;
    }

    /// <summary>Någon som går förbi, en bit bort. Den som är alldeles intill hälsar man inte på med hela armen.</summary>
    public (Vector2 At, bool Beaten)? Passer(Vector2 at)
    {
        foreach (var (there, beaten) in _walked)
            if (at.DistanceTo(there) is > 95 and < WorldView.Tile * 2.4f && Mathf.Abs(there.X - at.X) > 60) return (there, beaten);
        return null;
    }
}
