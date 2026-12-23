using System.Collections.Generic;
using Godot;

namespace Hallonkriget.Game.View;

/// <summary>Hur det är med den som står och väntar. Avgör vilka småsaker hen gör.</summary>
public enum Mind { Calm, Hungry, Sour, Waiting, InRank, SeesFoe }

/// <summary>
/// Småsakerna någon gör när hen står still: kliar sig, drar upp byxorna, tittar upp mot himlen, pratar med den bredvid.
/// Rörelserna är gester ur art/people/gester.py och läggs ovanpå viloläget. Bara utseende, så slumpen är vyns egen: den
/// räknas ur personens nummer och ticket, och en film blir därför densamma två gånger.
/// </summary>
public sealed class Fidgets
{
    /// <summary>Gesterna och hur ofta de kommer. * är en hand (blir _f eller _b), + båda och - ingen.</summary>
    private static readonly Dictionary<Mind, (string Name, int Weight)[]> Habits = new()
    {
        [Mind.Calm] = new[] { ("*kli", 3), ("*panna", 2), ("*mossa", 3), ("*gaspa", 2), ("*skugga", 2), ("*himmel", 2), ("*hoft", 2), ("+byxor", 3), ("+rygg", 3), ("+hander", 1), ("-grus", 3), ("-vikt", 5), ("-om_axeln", 3), ("-molnen", 2), ("-trampa", 1) },
        [Mind.Hungry] = new[] { ("*mage", 8), ("*gaspa", 3), ("-vikt", 2), ("-om_axeln", 1), ("-molnen", 2), ("-grus", 1) },
        [Mind.Sour] = new[] { ("+kors", 8), ("-grus", 4), ("*hoft", 3), ("-om_axeln", 1), ("-trampa", 2), ("-molnen", 1) },
        [Mind.Waiting] = new[] { ("*skugga", 6), ("-om_axeln", 4), ("*hoft", 3), ("-trampa", 2), ("-vikt", 3), ("*mossa", 1), ("*panna", 2), ("+rygg", 1), ("+kors", 1) },
        [Mind.InRank] = new[] { ("-vikt", 6), ("*mossa", 4), ("-otalig", 3), ("-om_axeln", 3), ("*kli", 2), ("*gaspa", 2), ("*panna", 1), ("-molnen", 2), ("-grus", 1), ("*hoft", 1) },
        [Mind.SeesFoe] = new[] { ("-otalig", 6), ("-trampa", 4), ("-vikt", 3), ("*mossa", 2), ("*skugga", 3) },
    };

    private readonly int _id;
    private int _next = -1, _count;
    private string? _reply;
    private Vector2 _replyTo;

    public Fidgets(int id) => _id = id;

    /// <summary>
    /// Ett tick för den som står still. crowd är alla som står i närheten: två bredvid varandra gör aldrig samma sak på
    /// samma gång, och ibland pratar de med varandra i stället.
    /// </summary>
    public void Tick(Klippdocka doll, int tick, Mind mind, Vector2 at, FidgetCrowd crowd, bool maySwing = true)
    {
        crowd.Stand(this, at, maySwing);
        if (_next < 0)
        {
            // Har just stannat, eller syns för första gången.
            _next = tick + 4 + (int)(new TileRandom(_id, tick, 71).Next() * 55);
            return;
        }
        if (tick < _next || doll.Gesturing is not null) return;
        var r = new TileRandom(_id, tick, 70);
        float pause = r.Next();
        _next = tick + 14 + (int)(pause * pause * 75);
        _count++;
        if (_reply is { } reply)
        {
            _reply = null;
            if (maySwing) doll.Face(new Vector2(_replyTo.X - at.X, 0));
            Start(doll, reply, at, tick, crowd);
            return;
        }
        if (maySwing && mind is Mind.Calm or Mind.Waiting)
        {
            if (r.Chance(0.35f) && crowd.Passer(at) is { } passer && Hand(doll, "vinka") is { } wave)
            {
                doll.Face(new Vector2(passer.X - at.X, 0));
                if (Start(doll, wave, at, tick, crowd)) return;
            }
            if (r.Chance(0.3f) && crowd.Neighbour(this, at) is var (other, there) && Hand(doll, "prata") is { } talk)
            {
                doll.Face(new Vector2(there.X - at.X, 0));
                if (Start(doll, talk, at, tick, crowd))
                {
                    (other._reply, other._replyTo, other._next) = ("nicka", at, tick + 7);
                    return;
                }
            }
            if (r.Chance(0.2f)) doll.Face(new Vector2(doll.Mirrored ? 1 : -1, 0));
        }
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
                '*' => Hand(doll, name[1..]),
                '+' => doll.HandFree('F') && doll.HandFree('B') && (name != "+byxor" || !doll.HasSkirt) ? name[1..] : null,
                _ => name == "-otalig" && doll.Figure.Hold != "vapen" ? null : name[1..],
            };
            if (motion is not null && Start(doll, motion, at, tick, crowd)) return;
        }
    }

    /// <summary>Går eller gör något annat. Nästa gång hen stannar börjar det om.</summary>
    public void Leave(Klippdocka doll)
    {
        if (_next < 0) return;
        _next = -1;
        _reply = null;
        doll.StopGesture();
    }

    private static string? Hand(Klippdocka doll, string name) => doll.HandFree('F') ? name + "_f" : doll.HandFree('B') ? name + "_b" : null;

    private static bool Start(Klippdocka doll, string motion, Vector2 at, int tick, FidgetCrowd crowd)
    {
        if (!doll.Can(motion) || !crowd.Take(motion.TrimEnd('f', 'b').TrimEnd('_'), at, tick)) return false;
        doll.Gesture(motion);
        return true;
    }
}

/// <summary>Vilka som står och går i närheten av varandra, och vad de nyss gjorde.</summary>
public sealed class FidgetCrowd
{
    private const float Near = WorldView.Tile * 3.2f;

    private readonly List<(string Name, Vector2 At, int Tick)> _recent = new();
    private List<(Fidgets Who, Vector2 At, bool MaySwing)> _standing = new(), _stood = new();
    private List<Vector2> _walking = new(), _walked = new();

    /// <summary>Ett nytt tick: de som stod förra gången är de man kan prata med nu.</summary>
    public void NextTick(int tick)
    {
        (_standing, _stood) = (_stood, _standing);
        (_walking, _walked) = (_walked, _walking);
        _standing.Clear();
        _walking.Clear();
        _recent.RemoveAll(r => tick - r.Tick > 45 || r.Tick > tick);
    }

    public void Stand(Fidgets who, Vector2 at, bool maySwing) => _standing.Add((who, at, maySwing));
    public void Walk(Vector2 at) => _walking.Add(at);

    /// <summary>Får gesten göras här? Inte om någon i närheten nyss gjorde den, och inte i samma ögonblick som grannens.</summary>
    public bool Take(string gesture, Vector2 at, int tick)
    {
        foreach (var r in _recent)
            if (r.At.DistanceTo(at) < Near && (r.Name == gesture || tick - r.Tick < 3 && r.At.DistanceTo(at) < Near / 3)) return false;
        _recent.Add((gesture, at, tick));
        return true;
    }

    /// <summary>Den som står närmast, ungefär i jämnhöjd, så att de kan vända sig mot varandra.</summary>
    public (Fidgets Who, Vector2 At)? Neighbour(Fidgets me, Vector2 at)
    {
        (Fidgets, Vector2)? best = null;
        float nearest = WorldView.Tile * 1.1f;
        foreach (var (who, there, maySwing) in _stood)
        {
            float d = at.DistanceTo(there);
            if (who == me || !maySwing || d >= nearest || Mathf.Abs(there.X - at.X) < 14 || Mathf.Abs(there.Y - at.Y) > 60) continue;
            (nearest, best) = (d, (who, there));
        }
        return best;
    }

    /// <summary>Någon som går förbi.</summary>
    public Vector2? Passer(Vector2 at)
    {
        foreach (var there in _walked)
            if (at.DistanceTo(there) is > 50 and < WorldView.Tile * 2.2f && Mathf.Abs(there.X - at.X) > 30) return there;
        return null;
    }
}
