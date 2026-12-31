using System.Collections.Generic;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Military;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Game.Ui;

/// <summary>
/// Vilka i en grupp som inte går fast gruppen får order att gå. Vem som hålls kvar, och av vad, säger simuleringen (GameState.HoldOf); här
/// räknas de bara. Raden om gruppen, ordet över den, krysset på kartan och knappen Reträtt frågar alla här.
/// </summary>
public sealed class Locks
{
    /// <summary>Så många är låsta i närstrid, så många står och skjuter, och så många är de alla.</summary>
    public readonly record struct Count(int Locked, int Shooting, int All)
    {
        /// <summary>Kan ingen alls gå?</summary>
        public bool IsStuck => All > 0 && Locked + Shooting == All;

        public bool IsAny => Locked + Shooting > 0;

        /// <summary>Varför de inte går, utan punkt, eller tomt när alla går.</summary>
        public string Word => Locked > 0 ? InMelee : Shooting > 0 ? "Skjuter först" : "";

        /// <summary>Hur gruppen är låst, eller tomt när ingen är det.</summary>
        public string InMelee => Locked == 0 ? "" : All == 1 ? "Låst i närstrid" : Locked == All ? "Låsta i närstrid" : "En del är låsta i närstrid";
    }

    private readonly Hud _hud;
    private readonly Dictionary<int, Count> _counted = new();
    private GameState? _state;
    private int _tick = -1;

    public Locks(Hud hud) => _hud = hud;

    /// <summary>Räknas en gång per tick och grupp: listan, skyltarna och kryssen frågar i varje bildruta.</summary>
    public Count Of(Group g)
    {
        if (_state != _hud.State || _tick != _hud.State.TickCount)
        {
            (_state, _tick) = (_hud.State, _hud.State.TickCount);
            _counted.Clear();
        }
        if (_counted.TryGetValue(g.Id, out var known)) return known;
        return _counted[g.Id] = Look(g);
    }

    private Count Look(Group g)
    {
        int locked = 0, shooting = 0, all = 0;
        foreach (var p in GroupStatus.Members(_hud, g))
        {
            if (p.Job != PersonJob.Soldiering) continue;
            all++;
            switch (_hud.State.HoldOf(p))
            {
                case Hold.Melee: locked++; break;
                case Hold.Shooting: shooting++; break;
            }
        }
        return new(locked, shooting, all);
    }
}
