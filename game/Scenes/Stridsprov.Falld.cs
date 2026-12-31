using System;
using System.Collections.Generic;
using System.Linq;
using Hallonkriget.Game.View;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Events;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.Military;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Game;

/// <summary>
/// Den fällda gaffeln (PersonView.Falld.cs): högafflar som står stilla tar emot en stormning framifrån, och hinner inte från sidan.
///
///     --visa=tar_emot            räfsor kommer gående mot ett garde, som fäller gafflarna, och stormar rakt på dem
///     --visa=tar_emot_sida       likadant, men från sidan
///     --visa=tar_emot_hall       ett garde åt vart och ett av de åtta hållen, Dörrvakten och Högaffelgardet, med det andra lägret två rutor bort
///     --visa=tar_emot_ensamma    samma garden utan någon fiende i närheten: de står som vanligt
///
/// --garde=1 låter Högaffelgardet ta emot Krattkompaniet i stället för tvärtom. --gafflar skriver ut när var och en fäller och reser gaffeln,
/// och hur stormningarna slutar: på gaffeln eller i ledet.
/// </summary>
public partial class Stridsprov
{
    private readonly List<Group> _rushes = new();
    private bool _tellForks;
    private int _toldAt = -1;
    private readonly Dictionary<int, bool> _forks = new();

    private bool ForkScene(string name, Dictionary<string, string> args)
    {
        if (!name.StartsWith("tar_emot")) return false;
        _tellForks = args.ContainsKey("gafflar");
        byte us = (byte)(args.GetValueOrDefault("garde") == "1" ? 1 : 0), them = (byte)(1 - us);
        Ground(Terrain.Meadow, -14, -9, 14, 9);
        if (name is "tar_emot_hall" or "tar_emot_ensamma")
        {
            // Lägren står så långt ifrån varandra att ingen går till anfall, men så nära att de kan storma
            for (int facing = 0; facing < 8; facing++)
                for (byte owner = 0; owner < 2; owner++) Squad(owner, "hogaffelgardet", 1, At(facing - 4, owner * 2 - 1), facing, 1);
            // Med båda lägren på ängen är de varandras fiender. Ensamma har de bara sina egna.
            if (name == "tar_emot_ensamma")
                foreach (var p in State.People.Where(p => p.Unit >= 0 && p.Owner == them).ToList()) Call(State, "RemovePerson", p);
            Call(State, "RemoveLeavers");
            return true;
        }
        bool aside = name == "tar_emot_sida";
        var guard = Squad(us, "hogaffelgardet", 8, At(-1, aside ? 3 : 0), East, 4);
        // Från sidan kommer de två och två: gardet hinner vända sig mot den första, men inte mot den andra
        var rakes = aside ? Squad(them, "rafsbrigaden", 10, At(-2, -8), South, 5) : Squad(them, "rafsbrigaden", 5, At(9, 0), West, 5);
        Attack(rakes, guard);
        _rushes.Add(rakes);
        return true;
    }

    /// <summary>Stormningarna, och vem som har gaffeln fälld.</summary>
    private void PlayForks()
    {
        // De stormar när den närmaste är fem rutor bort, från vilket håll de än kommer
        foreach (var g in _rushes)
            if (State.CanStorm(g.Owner, g.Id) && State.People.Any(p => p.Group == g.Id && State.People.Any(q => q.Owner != p.Owner && q.Unit >= 0 && Math.Max(Math.Abs(p.Tile.X - q.Tile.X), Math.Abs(p.Tile.Y - q.Tile.Y)) <= 5)))
                Call(State, "StormGroup", g.Owner, g.Id);
        if (!_tellForks || _world is null) return;
        if (State.TickCount != _toldAt)
            foreach (var e in State.Events.Where(e => e.Kind is GameEventKind.Crash or GameEventKind.Shock))
                Godot.GD.Print($"gaffel {State.TickCount} {(e.Kind == GameEventKind.Crash ? "sprang på gaffeln" : "slog in i ledet")} {e}");
        _toldAt = State.TickCount;
        foreach (var p in State.People.Where(p => p.Unit >= 0 && Data.Units[p.Unit].Braces))
        {
            bool down = _world.ViewOf(p.Id)?.Motion == "beredd_falld_lock";
            if (_forks.GetValueOrDefault(p.Id) == down) continue;
            _forks[p.Id] = down;
            Godot.GD.Print($"gaffel {State.TickCount} person {p.Id} {(down ? "fälld" : "rest: " + _world.ViewOf(p.Id)?.Motion)}, regeln {(State.IsBraced(p) ? "tar emot" : "tar inte emot")}, slås {p.Foe} {p.CombatTicks}");
        }
    }
}
