using System;
using System.Collections.Generic;
using System.Linq;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Game.Ui;

/// <summary>
/// Var det brinner: striderna där vårt folk är med, och våra hus som någon står i begrepp att ta. Minikartan ringar
/// in platserna och kartan huset, så att man hittar dit också när det händer utanför bild.
/// </summary>
public static class Alarms
{
    /// <summary>Så långt bort kan den stå som man slåss med: vedkatapulten når längst, åtta rutor.</summary>
    private const int FoeReach = 10;

    /// <summary>Strider närmare varandra än så här får en ring tillsammans.</summary>
    private const int Together = 7;

    /// <summary>
    /// Alla våra som slåss. Den som blir jagad räknas av kärnan som slagen en stund, så det ska finnas en fiende i närheten.
    /// </summary>
    public static IEnumerable<Person> Fighters(Hud hud) => hud.State.People.Where(p => p.Owner == hud.Me && p.CombatTicks > 0 && IsNearFoe(hud, p));

    private static bool IsNearFoe(Hud hud, Person p) => p.Foe >= 0 || hud.State.People.Any(q => q.Owner != hud.Me && q.Unit >= 0 && !q.Inside && Apart(q.Tile, p.Tile) <= FoeReach);

    /// <summary>Den som bara går förbi en dörr räknas inte. Så länge ska någon ha stått där.</summary>
    private const int PassingTicks = 6 * Hallonkriget.Sim.GameState.TicksPerSecond;

    /// <summary>Våra hus med en fiende vid dörren och ingen som försvarar.</summary>
    public static IEnumerable<Building> Threatened(Hud hud) =>
        hud.State.Buildings.Where(b => b.Owner == hud.Me && !b.IsTaken && b.CaptureTicks >= PassingTicks && b.CaptureBy != GameMap.NoOwner && b.CaptureBy != hud.Me);

    /// <summary>Platserna att ringa in på minikartan.</summary>
    public static List<TilePoint> Places(Hud hud)
    {
        var places = Threatened(hud).Select(b => b.Entrance).ToList();
        foreach (var p in Fighters(hud))
            if (places.All(at => Apart(at, p.Tile) > Together)) places.Add(p.Tile);
        return places;
    }

    public static int Apart(TilePoint a, TilePoint b) => Math.Max(Math.Abs(a.X - b.X), Math.Abs(a.Y - b.Y));
}
