using System;
using System.Collections.Generic;
using System.Linq;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Military;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Game.Ui;

/// <summary>
/// Vilka i en grupp som inte går fast gruppen får order att gå. Den som har en fiende intill sig är låst i närstrid och stannar tills
/// fienden är borta, också när det är någon som arbetar (CivilianReach), och den som skjuter stannar så länge någon är inom räckhåll (UpdateSoldier i sim/Military/GameState.Military.cs).
/// Vedkatapulten når ingen som står för nära och går ifrån den (IsTarget). Algot, Holger och den som bär kaffet går alltid, och den som gör reträtt (GameState.Retreat.cs) är på väg därifrån. Raden om gruppen, ordet över den och krysset på kartan frågar alla här, så ändras
/// regeln i simuleringen ändras den här på ett ställe.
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
        var unit = _hud.Data.Units[g.Unit];
        var members = GroupStatus.Members(_hud, g).Where(p => p.Job == PersonJob.Soldiering).ToList();
        if (unit.Hero || unit.Server) return new(0, 0, members.Count);
        // De som är ute på kartan, soldater och andra. Den som har gett upp och är på väg hem är inte i vägen för någon.
        var foes = _hud.State.People.Where(q => !q.Inside && q.Mood > 0 && q.Job is not (PersonJob.ToHome or PersonJob.Resting) && _hud.State.AreEnemies(q.Owner, g.Owner)).ToList();
        int locked = 0, shooting = 0;
        foreach (var p in members)
        {
            // Den som gör reträtt springer förbi fienden, också med en intill sig.
            if (p.RetreatTicks > 0) continue;
            // Den som inte kan slåss utan skott går, vem som än står intill.
            if (unit.IsRanged && p.Shots <= 0 && unit.Melee <= 0) continue;
            if (foes.Any(q => Apart(p, q) is var far && far <= 1 && far >= unit.MinRange)) locked++;
            else if (unit.IsRanged && p.Shots > 0 && p.Foe >= 0 && foes.Find(q => q.Id == p.Foe) is { } foe && Apart(p, foe) is var away && away <= unit.Range && away >= unit.MinRange) shooting++;
        }
        return new(locked, shooting, members.Count);
    }

    private static int Apart(Person p, Person q) => Math.Max(Math.Abs(p.Tile.X - q.Tile.X), Math.Abs(p.Tile.Y - q.Tile.Y));
}
