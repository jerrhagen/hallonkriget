using System;
using System.Collections.Generic;
using Godot;
using Hallonkriget.Game.Net;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Events;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Game.View;

/// <summary>
/// Det folket märker: regnet som kommer och går, en strid i närheten, ett hus som någon har tagit och mejeribilen på vägen.
/// PersonView frågar (PersonView.Marker.cs) och lägger en gest ovanpå väntan eller gången. Ingen syssla tar längre tid för det:
/// simuleringen vet ingenting om att någon har dragit upp kragen.
///
/// Allt läses ur händelserna, tillståndet och vädret, en gång per tick och aldrig ur kameran.
/// </summary>
public sealed class Notices
{
    /// <summary>Så långt bort märks en strid, och så långt bort hälsar man på bilen.</summary>
    public const float Sees = WorldView.Tile * 6.5f, Greets = WorldView.Tile * 3.5f;

    /// <summary>Så mycket ska det regna för att någon ska bry sig.</summary>
    private const float Rains = 0.15f;

    /// <summary>Så många tick är en strid i minnet, och så många ett hus som togs. De som slåss i samma klunga är en strid.</summary>
    private const int Lingers = 15, Remembered = 60;
    private const float SameFight = WorldView.Tile * 4;

    private readonly IMatch _match;
    private readonly WorldView _world;
    private readonly List<(Vector2 At, int Tick)> _fights = new();
    private readonly List<(Vector2 At, byte By, int From, int Tick)> _taken = new();
    private float _rain = -1;

    public Notices(IMatch match, WorldView world) => (_match, _world) = (match, world);

    /// <summary>När det senast började och slutade regna, eller -1.</summary>
    public int RainAt { get; private set; } = -1;
    public int DryAt { get; private set; } = -1;

    public bool IsRaining => _rain >= Rains;

    /// <summary>Mejeribilen, när den är ute och kör.</summary>
    public Vector2? Truck => _world.Secrets?.Greeted;

    public void NextTick()
    {
        var state = _match.State;
        int tick = state.TickCount;
        float before = _rain;
        _rain = RainNow();
        // En match som öppnas mitt i en skur: då har de redan dragit upp kragen
        if (before >= 0 && before < Rains && _rain >= Rains) RainAt = tick;
        if (before >= Rains && _rain < Rains) DryAt = tick;

        _fights.RemoveAll(f => tick - f.Tick > Lingers || f.Tick > tick);
        foreach (var p in state.People)
        {
            if (p.Unit < 0 || p.Foe < 0 || p.CombatTicks <= 0 || p.Inside) continue;
            var at = WorldView.TileCenter(p.Tile);
            int near = _fights.FindIndex(f => f.At.DistanceTo(at) < SameFight);
            if (near < 0) _fights.Add((at, tick));
            else _fights[near] = (_fights[near].At.Lerp(at, 0.05f), tick);
        }

        _taken.RemoveAll(t => tick - t.Tick > Remembered || t.Tick > tick);
        foreach (var e in state.Events)
            if (e.Kind is GameEventKind.Taken or GameEventKind.Retaken)
                _taken.Add((WorldView.TileCenter(e.At == default ? state.Buildings[e.Building].Entrance : e.At), e.Player, e.Kind == GameEventKind.Taken ? state.Buildings[e.Building].Owner : -1, tick));
    }

    /// <summary>Hur det regnar i det här ticket, lika för alla som spelar matchen.</summary>
    private float RainNow()
    {
        if (Daylight.FixedRain is { } locked) return locked;
        if (Daylight.Still || Daylight.FixedHour is not null || Ornaments.IsBroken("vadret")) return 0;
        if (Daylight.Pace != 1) return Daylight.Rain;
        var state = _match.State;
        try
        {
            return Weather.At(_match.Replay.Seed, Weather.HoursOf(state.Clock, 0), (int)Weather.HoursOf(state.ClockStart, 0.5f)).Rain;
        }
        catch (Exception why)
        {
            Ornaments.Broke("vadret", why);
            return 0;
        }
    }

    /// <summary>Den närmaste striden, om den är så nära att den syns.</summary>
    public Vector2? FightNear(Vector2 at, float within = Sees)
    {
        Vector2? best = null;
        foreach (var f in _fights)
            if (f.At.DistanceTo(at) is var d && d < within) (within, best) = (d, f.At);
        return best;
    }

    /// <summary>Det senaste huset i närheten som någon just tog: när, vem som tog det och vems det var (-1 när ägaren tog tillbaka det).</summary>
    public (int Tick, byte By, int From)? TakenNear(Vector2 at)
    {
        for (int i = _taken.Count - 1; i >= 0; i--)
            if (_taken[i].At.DistanceTo(at) < Sees) return (_taken[i].Tick, _taken[i].By, _taken[i].From);
        return null;
    }
}
