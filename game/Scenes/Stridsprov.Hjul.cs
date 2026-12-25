using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Hallonkriget.Game.View;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.Military;

namespace Hallonkriget.Game;

/// <summary>
/// Scenerna för det som rullar (game/View/Wagon.cs) och spåren efter det (Traces.cs): ekipagen kör från punkt till punkt på en äng.
///
///     --visa=hjul_cyklar     åtta cyklar i en S-kurva över ängen, och tillbaka
///     --visa=hjul_traktor    traktorn i samma kurva
///     --visa=hjul_skrinda    höskrindan
///     --visa=hjul_piska      ångpiskan, och vedkatapulten efter
///     --visa=hjul_backe      traktorn, skrindan och två cyklar upp och ner för den brantaste backen på grannarna
///     --visa=hjul_vander     Storgårdens ekipage fram och tillbaka: vändningen (hjul_vander_torpet: Torpets)
///     --visa=hjul_lodrat     alla fem rakt mot kameran och rakt bort från den: spåren ska ligga under hjulen
///     --visa=hjul_marsch     trettio man med räfsa över ängen, för det nedtrampade gräset
///
/// --jamnhet=30 kör så många sekunder och säger hur jämnt var och en rullade i bild: hur mycket riktningen och farten som mest ändrades
/// från en bildruta till nästa. Kör Godot med --headless --fixed-fps 30. Sist kommer spårens summa, som ska bli lika vart kameran än tittar.
/// </summary>
public partial class Stridsprov
{
    /// <summary>Grupperna som kör en runda, och punkterna som är kvar.</summary>
    private readonly List<(Group Group, Queue<TilePoint> Stops)> _rounds = new();

    private bool WheelScene(string name)
    {
        if (!name.StartsWith("hjul_")) return false;
        if (name == "hjul_backe") Middle = new(53, 29);
        Clear(14, 9);
        Ground(Terrain.Meadow, -14, -9, 14, 9);
        (int, int)[] bend = { (-3, 3), (2, 3), (4, -2), (9, -3), (9, 2), (2, 3), (-6, 2) };
        switch (name)
        {
            case "hjul_cyklar": Round(0, "cykelkaren", 8, 4, (-8, 2), bend); break;
            case "hjul_traktor": Round(1, "traktorn", 1, 1, (-6, 2), bend); break;
            case "hjul_skrinda": Round(1, "hoskrindan", 1, 1, (-6, 2), bend); break;
            case "hjul_piska":
                Round(0, "angpiskan", 1, 1, (-5, 2), bend);
                Round(0, "vedkatapulten", 1, 1, (-8, 2), bend);
                break;
            case "hjul_backe":
                Round(1, "traktorn", 1, 1, (-3, -2), (4, -2), (-3, -2));
                Round(1, "hoskrindan", 1, 1, (-3, 0), (4, 0), (-3, 0));
                Round(1, "cykelkaren", 2, 1, (-2, 2), (4, 2), (-2, 2));
                break;
            case "hjul_vander": Turnabout(1, "traktorn", "hoskrindan", "cykelkaren"); break;
            case "hjul_vander_torpet": Turnabout(0, "angpiskan", "vedkatapulten"); break;
            case "hjul_lodrat":
                // Alla på samma sida, annars börjar de slåss
                string[] five = { "traktorn", "hoskrindan", "angpiskan", "vedkatapulten", "cykelkaren" };
                for (int i = 0; i < five.Length; i++) Round(0, five[i], 1, 1, (i * 2 - 4, -3), (i * 2 - 4, 3), (i * 2 - 4, -3));
                break;
            default: Round(0, "rafsbrigaden", 30, 6, (-8, 2), bend); break;
        }
        return true;
    }

    private void Turnabout(byte owner, params string[] units)
    {
        for (int i = 0; i < units.Length; i++) Round(owner, units[i], 1, 1, (-3, i * 3 - 3), (2, i * 3 - 3), (-3, i * 3 - 3), (2, i * 3 - 3), (-3, i * 3 - 3));
    }

    private void Round(byte owner, string unit, int count, int columns, (int X, int Y) from, params (int X, int Y)[] stops) =>
        _rounds.Add((Squad(owner, unit, count, At(from.X, from.Y), East, columns), new(stops.Select(s => At(s.X, s.Y)))));

    /// <summary>Den som är nästan framme får veta nästa punkt, så att ingen stannar i kurvan.</summary>
    private void OrderRounds()
    {
        foreach (var (group, stops) in _rounds)
        {
            if (stops.Count == 0 || State.People.FirstOrDefault(p => p.Id == group.Members[0]) is not { } leader) continue;
            if ((group.Order == GroupOrder.Move || leader.IsMoving) && Math.Max(Math.Abs(leader.Tile.X - group.Anchor.X), Math.Abs(leader.Tile.Y - group.Anchor.Y)) > 1) continue;
            var next = stops.Dequeue();
            Call(State, "MoveGroup", group.Owner, group.Id, next);
        }
    }

    // ---- Mätningen ----

    private sealed class Rolling
    {
        public Vector2 At, Step;
        public float Turn, Jerk, Turns, Jerks;
        public int Frames;
    }

    private readonly Dictionary<int, Rolling> _rides = new();
    private int _rideFrames;

    /// <summary>Var var och en ritas i den här bildrutan, mot de två förra. Sant när det är klart.</summary>
    private bool Ridden(WorldView world, int frames)
    {
        foreach (var p in State.People)
        {
            if (_rounds.All(g => g.Group.Id != p.Group) || world.ViewOf(p.Id) is not { } view) continue;
            if (!_rides.TryGetValue(p.Id, out var r))
            {
                _rides[p.Id] = new Rolling { At = view.Position };
                continue;
            }
            var step = view.Position - r.At;
            // Den som knappt rör sig har ingen riktning
            if (step.Length() > 0.6f && r.Step.Length() > 0.6f)
            {
                float turn = Mathf.Abs(Mathf.RadToDeg(r.Step.AngleTo(step))), jerk = Mathf.Abs(step.Length() - r.Step.Length()) * 30;
                if (turn > 25 && System.Environment.GetEnvironmentVariable("HJUL") is not null) GD.Print(FormattableString.Invariant($"hopp {Data.Units[p.Unit].Id} {p.Id} bild {_rideFrames} {turn:F0} grader, steg {r.Step.X:F1},{r.Step.Y:F1} -> {step.X:F1},{step.Y:F1} ruta {p.Tile.X},{p.Tile.Y}"));
                (r.Turn, r.Jerk, r.Frames) = (Mathf.Max(r.Turn, turn), Mathf.Max(r.Jerk, jerk), r.Frames + 1);
                (r.Turns, r.Jerks) = (r.Turns + turn * turn, r.Jerks + jerk * jerk);
            }
            (r.At, r.Step) = (view.Position, step);
        }
        if (++_rideFrames < frames) return false;
        foreach (var units in _rides.Where(r => r.Value.Frames > 0).GroupBy(r => Data.Units[State.People.First(p => p.Id == r.Key).Unit].Id))
        {
            int n = units.Sum(r => r.Value.Frames);
            GD.Print(FormattableString.Invariant($"jämnhet {units.Key}: riktningen ändras högst {units.Max(r => r.Value.Turn):F1} grader på en bildruta (i snitt {Math.Sqrt(units.Sum(r => r.Value.Turns) / n):F2}), farten högst {units.Max(r => r.Value.Jerk):F0} pixlar/s (i snitt {Math.Sqrt(units.Sum(r => r.Value.Jerks) / n):F1})"));
        }
        GD.Print($"spåren {world.Traces.Sum():x16} vid tick {State.TickCount}");
        return true;
    }
}
