using System;
using System.Collections.Generic;
using System.Linq;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Game.Ui;

/// <summary>
/// Var det brinner: striderna där vårt folk är med, våra hus och platser som någon står i begrepp att ta, och arméerna som är på väg
/// hit. Minikartan ringar in platserna och kartan huset, så att man hittar dit också när det händer utanför bild. Ringen
/// runt en armé på väg följer den.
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

    private static bool IsNearFoe(Hud hud, Person p) => p.Foe >= 0 || hud.State.People.Any(q => hud.State.AreEnemies(q.Owner, hud.Me) && q.Unit >= 0 && !q.Inside && Apart(q.Tile, p.Tile) <= FoeReach);

    /// <summary>Den som bara går förbi en dörr räknas inte. Så länge ska någon ha stått där.</summary>
    private const int PassingTicks = Hallonkriget.Sim.Advice.Advisor.DoorTicks;

    /// <summary>
    /// Hur långt någon har kommit med att ta huset, och när det är förlorat. Djur tar inga hus, men i ett uppdrag kan de hålla
    /// ett så länge att det räknas som förlorat. Null när ingen håller på.
    /// </summary>
    public static (int Ticks, int Limit)? Danger(Hud hud, Building b)
    {
        if (b.IsTaken) return null;
        if (b.CaptureTicks > 0 && b.CaptureBy != GameMap.NoOwner) return (b.CaptureTicks, hud.State.TicksToTake(b));
        return b.SiegeTicks > 0 && hud.State.TicksToLoseToAnimals(b) is > 0 and var limit ? (b.SiegeTicks, limit) : null;
    }

    /// <summary>Våra hus med en fiende vid dörren och ingen som försvarar.</summary>
    public static IEnumerable<Building> Threatened(Hud hud) =>
        hud.State.Buildings.Where(b => b.Owner == hud.Me && IsThreatened(hud, b));

    /// <summary>Har någon stått vid dörren så länge att det inte är någon som går förbi?</summary>
    public static bool IsThreatened(Hud hud, Building b) => Danger(hud, b) is { } danger && danger.Ticks >= PassingTicks;

    /// <summary>Våra hus med djur på trappan: ingen tar dem, men folket där inne ger sig snart av.</summary>
    public static bool IsBesieged(Building b) => !b.IsTaken && b.HasWorker && b.SiegeBy != GameMap.NoOwner && b.SiegeTicks >= PassingTicks;

    /// <summary>Slåss någon av våra, står någon vid en av våra dörrar, eller är en armé på väg hit?</summary>
    public static bool IsWar(Hud hud) => hud.Approaching.Count > 0 || Fighters(hud).Any() || Threatened(hud).Any();

    /// <summary>Platserna att ringa in på minikartan.</summary>
    public static List<TilePoint> Places(Hud hud)
    {
        var places = Threatened(hud).Select(b => b.Entrance).ToList();
        foreach (var p in Fighters(hud))
            if (places.All(at => Apart(at, p.Tile) > Together)) places.Add(p.Tile);
        foreach (var at in hud.PlaceWatch.InDanger)
            if (places.All(p => Apart(p, at) > Together)) places.Add(at);
        foreach (int id in hud.Approaching.SelectMany(a => a.Groups))
            if (hud.State.GroupMiddle(hud.State.Groups[id]) is var middle && places.All(at => Apart(at, middle) > Together)) places.Add(middle);
        return places;
    }

    public static int Apart(TilePoint a, TilePoint b) => Math.Max(Math.Abs(a.X - b.X), Math.Abs(a.Y - b.Y));
}
