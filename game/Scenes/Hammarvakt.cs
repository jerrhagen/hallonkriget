using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Hallonkriget.Game.View;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Game;

/// <summary>
/// Räknar hur ofta det ser ut som att någon på ett bygge slår på en kamrat: en annan person står inom verktygets räckvidd på den sida det
/// slår åt, i bild. Vyprov med --hammare skriver ut det (F29). Går med --headless.
/// </summary>
internal sealed class Hammarvakt
{
    /// <summary>Hammarens huvud når 30 bildpunkter ut, och en person är 15 bred åt varje håll. Lika högt i bild betyder samma mark.</summary>
    private const float Reach = 48, Level = 26;

    private readonly Dictionary<string, int> _hits = new();
    private readonly HashSet<(int, int)> _pairs = new();
    private int _tick = -1, _first = -1, _last, _swings, _hit;

    public void Look(WorldView world, GameState state, bool tells)
    {
        if (state.TickCount == _tick) return;
        _tick = state.TickCount;
        var seen = world.People.Where(v => v.Visible).ToList();
        foreach (var v in seen)
        {
            var p = v.Person;
            if (p.Job is not (PersonJob.Building or PersonJob.Repairing) || p.IsMoving) continue;
            var (motion, side) = (v.Motion, v.Heading);
            if (motion is not ("hamra" or "grava" or "saga" or "kapa")) continue;
            _swings++;
            if (_first < 0) _first = _tick;
            _last = _tick;
            var at = v.Position - new Vector2(0, world.Life.LiftOf(p.Id, 1));
            bool struck = false;
            foreach (var w in seen)
            {
                if (w == v || w.Person.IsMoving) continue;
                var to = w.Position - new Vector2(0, world.Life.LiftOf(w.Person.Id, 1)) - at;
                if (to.X * side is < -6 or > Reach || Mathf.Abs(to.Y) > Level) continue;
                struck = true;
                string who = $"{w.Person.Role} {w.Person.Job}";
                _hits[who] = _hits.GetValueOrDefault(who) + 1;
                if (tells && _pairs.Add((p.Id, w.Person.Id)))
                    GD.Print($"hammare {_tick} {p.Id} {motion} mot {w.Person.Id} ({who}) {to.X * side:F0},{to.Y:F0} vid {state.Buildings[p.Target].Def.Id}");
            }
            if (struck) _hit++;
        }
    }

    public void Report() => GD.Print($"Hammarvakten: {_hit} av {_swings} tick med verktyget i luften hade någon inom räckhåll ({100.0 * _hit / Math.Max(1, _swings):F1} %, tick {_first} till {_last}). "
        + string.Join(", ", _hits.OrderByDescending(h => h.Value).Select(h => $"{h.Key} {h.Value}")));
}
