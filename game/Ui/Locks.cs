using System;
using System.Collections.Generic;
using System.Linq;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Military;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Game.Ui;

/// <summary>
/// Vilka i en grupp som inte går fast gruppen får order att gå. Vem som är låst säger simuleringen (GameState.IsLocked); här räknas de
/// bara. Raden om gruppen, ordet över den, krysset på kartan och knappen Reträtt frågar alla här, också om gruppen kan göra reträtt:
/// båda svaren kostar, och gäller hela ticken. Ringen på gruppens tecken på långt håll (GroupTokens) frågar också här. Av andras grupper
/// räknas bara de som syns, och bara när den som håller dem kvar också gör det.
/// </summary>
public sealed class Locks
{
    /// <summary>Så många är låsta i närstrid, och så många är de alla.</summary>
    public readonly record struct Count(int Locked, int All)
    {
        /// <summary>Kan ingen alls gå?</summary>
        public bool IsStuck => All > 0 && Locked == All;

        public bool IsAny => Locked > 0;

        /// <summary>Hur gruppen är låst, utan punkt, eller tomt när alla går.</summary>
        public string Word => Locked == 0 ? "" : All == 1 ? "Låst i närstrid" : Locked == All ? "Låsta i närstrid" : "En del är låsta i närstrid";
    }

    private readonly Hud _hud;
    private readonly Dictionary<int, Count> _counted = new();
    private readonly Dictionary<int, RetreatStatus> _retreats = new();
    private GameState? _state;
    private int _tick = -1;

    public Locks(Hud hud) => _hud = hud;

    /// <summary>Räknas en gång per tick och grupp: listan, skyltarna och kryssen frågar i varje bildruta.</summary>
    public Count Of(Group g)
    {
        Forget();
        if (_counted.TryGetValue(g.Id, out var known)) return known;
        return _counted[g.Id] = Look(g);
    }

    /// <summary>Kan gruppen göra reträtt nu, och annars varför inte? Raden vid tummen frågar i varje bildruta.</summary>
    public RetreatStatus RetreatOf(Group g)
    {
        Forget();
        if (_retreats.TryGetValue(g.Id, out var known)) return known;
        return _retreats[g.Id] = _hud.State.RetreatStatusOf(_hud.Me, g.Id);
    }

    /// <summary>Det som är räknat gäller tills nästa tick, eller tills en annan match visas.</summary>
    private void Forget()
    {
        if (_state == _hud.State && _tick == _hud.State.TickCount) return;
        (_state, _tick) = (_hud.State, _hud.State.TickCount);
        _counted.Clear();
        _retreats.Clear();
    }

    private Count Look(Group g)
    {
        bool mine = g.Owner == _hud.Me;
        int locked = 0, all = 0;
        foreach (var p in GroupStatus.Members(_hud, g))
        {
            if (p.Job != PersonJob.Soldiering || !mine && !_hud.Eyes.Sees(p)) continue;
            all++;
            if (_hud.State.IsLocked(p) && (mine || SeesHolder(p))) locked++;
        }
        return new(locked, all);
    }

    /// <summary>Syns någon som kan vara den som håller kvar grannens soldat?</summary>
    private bool SeesHolder(Person p)
    {
        int far = Math.Max(2, _hud.Data.Units[p.Unit].Reach);
        return !_hud.Eyes.IsOn || _hud.State.People.Any(q => !q.Inside && _hud.State.AreEnemies(q.Owner, p.Owner)
            && Math.Max(Math.Abs(p.Tile.X - q.Tile.X), Math.Abs(p.Tile.Y - q.Tile.Y)) <= far && _hud.Eyes.Sees(q));
    }
}
