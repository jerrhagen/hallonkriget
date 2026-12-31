using System;
using System.Collections.Generic;
using System.Linq;
using Hallonkriget.Game.View;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.Military;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Game;

/// <summary>
/// Den fällda gaffeln (PersonView.Falld.cs): högafflar som står stilla tar emot en stormning framifrån, och hinner inte från sidan.
///
///     --visa=tar_emot            räfsor kommer gående mot ett garde, som fäller gafflarna, och stormar rakt på dem. Sedan kommer nya från sidan
///     --visa=tar_emot_sida       bara de från sidan
///     --visa=tar_emot_hall       ett garde åt vart och ett av de åtta hållen, Dörrvakten och Högaffelgardet, med en fiende strax intill
///     --visa=tar_emot_ensamma    samma garden utan någon fiende i närheten: de står som vanligt
///
/// --garde=1 låter Högaffelgardet ta emot Krattkompaniet i stället för tvärtom. --gafflar skriver ut när var och en fäller och reser gaffeln.
/// </summary>
public partial class Stridsprov
{
    private readonly List<(int At, Func<Group> Comes, Group Goal)> _later = new();
    private int _guardsOwner;
    private bool _tellForks;
    private readonly Dictionary<int, bool> _forks = new();

    private bool ForkScene(string name, Dictionary<string, string> args)
    {
        if (!name.StartsWith("tar_emot")) return false;
        _guardsOwner = args.GetValueOrDefault("garde") == "1" ? 1 : 0;
        _tellForks = args.ContainsKey("gafflar");
        byte us = (byte)_guardsOwner, them = (byte)(1 - _guardsOwner);
        Ground(Terrain.Meadow, -14, -9, 14, 9);
        if (name is "tar_emot_hall" or "tar_emot_ensamma")
        {
            for (int facing = 0; facing < 8; facing++)
                for (byte owner = 0; owner < 2; owner++)
                {
                    var g = Squad(owner, "hogaffelgardet", 2, At(facing * 2 - 7, owner * 3 - 1), facing, 2);
                    Set(g, nameof(Group.StillUntil), 100_000);
                }
            // Med båda lägren på ängen är de varandras fiender. Ensamma har de bara sina egna.
            if (name == "tar_emot_ensamma")
                foreach (var p in State.People.Where(p => p.Unit >= 0 && p.Owner == them).ToList()) Call(State, "RemovePerson", p);
            Call(State, "RemoveLeavers");
            return true;
        }
        var guard = Squad(us, "hogaffelgardet", 8, At(-1, 0), East, 4);
        Group Come(TilePoint at, int facing)
        {
            var g = Squad(them, "rafsbrigaden", 5, at, facing, 5);
            Attack(g, guard);
            _storms.Add(g);
            return g;
        }
        if (name == "tar_emot_sida") Come(At(-1, -9), South);
        else
        {
            Come(At(10, 0), West);
            _later.Add((105, () => Come(At(-1, -8), South), guard));
        }
        return true;
    }

    /// <summary>De som kommer senare i scenen, och vem som har gaffeln fälld.</summary>
    private void PlayForks()
    {
        for (int i = _later.Count - 1; i >= 0; i--)
            if (State.TickCount >= _later[i].At)
            {
                var comes = _later[i].Comes;
                _later.RemoveAt(i);
                comes();
            }
        if (!_tellForks || _world is null) return;
        foreach (var p in State.People.Where(p => p.Unit >= 0 && Data.Units[p.Unit].Braces))
        {
            bool down = _world.ViewOf(p.Id)?.Motion == "beredd_falld_lock";
            if (_forks.GetValueOrDefault(p.Id) == down) continue;
            _forks[p.Id] = down;
            Godot.GD.Print($"gaffel {State.TickCount} person {p.Id} {(down ? "fälld" : "rest")} regeln {(State.IsBraced(p) ? "tar emot" : "tar inte emot")}");
        }
    }
}
