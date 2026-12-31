using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Campaign;
using Hallonkriget.Sim.Determinism;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.Military;

namespace Hallonkriget.Sim;

/// <summary>
/// Är en grupp på väg mot en gård? Frågan ställs av utkiken (sim/Advice/Lookout.cs), som varslar den som ska få besök.
/// Ändrar ingenting i tillståndet.
/// </summary>
public sealed partial class GameState
{
    /// <summary>Så långt från sina egna hus har en grupp lämnat gården.</summary>
    private const int LeftHome = 6;

    /// <summary>Den som skickas hit nära en gård är på väg till den.</summary>
    private const int NearFarm = 12;

    /// <summary>
    /// Har gruppen lämnat sin gård, på väg mot spelarens? En människa som bara flyttar sina soldater hemma syns inte, och inte
    /// den som står still. En dator som samlar sin våg utanför grannens gård är på väg också medan den väntar in de sista.
    /// </summary>
    internal bool IsApproaching(Group g, byte player)
    {
        if (g.IsEmpty || !AreEnemies(g.Owner, player) || Data.Units[g.Unit].Server) return false;
        // Gubbens gäng tar aldrig ett hus, men en människa kan skicka det på folket som arbetar, och det är det första som kommer. På väg
        // till en plats är det inget anfall, också när platsen ligger nära någons gård, och datorns går bara dit (LeadGang).
        if (Data.Units[g.Unit].Gang && (Computer(g.Owner) is not null || g.Order == GroupOrder.Move && IsNearPlace(g.Anchor))) return false;
        if (IsBattlefield) return IsAdvancing(g, player);
        // Med platser på kartan är gubben ute och går jämt, ofta förbi någons gård. Det är inget anfall förrän han ska ta ett hus.
        if (PlaceRule == PlaceRule.Places && Data.Units[g.Unit].Hero && g.Order != GroupOrder.AttackBuilding) return false;
        // Den som ska till hallonsnåret är inte på väg till gården, fast bärplockarens stuga står alldeles intill.
        if (HasThicketVictory && g.Order is GroupOrder.Move or GroupOrder.AttackGroup && IsNearThicket(g.Anchor)) return false;
        // Datorns våg syns när den bryter upp: hela kolonnen är på väg då, fast de sista inte har hunnit ut från gården.
        // Likadant med vågen i ett uppdrag. Den börjar gå när den kommer, och varslet ska säga hur många den är.
        if (Computer(g.Owner) is not { Attacking: true } && !IsWave(g))
        {
            var at = GroupCenter(g);
            int theirs = NearestFarmHouse(g.Owner, at), ours = NearestFarmHouse(player, at);
            if (theirs <= LeftHome && theirs <= ours) return false;
        }
        switch (g.Order)
        {
            case GroupOrder.AttackBuilding:
                return _buildings[g.Target] is { IsTaken: false } b && b.Owner == player;
            case GroupOrder.AttackGroup:
                return _groups[g.Target] is { IsEmpty: false } o && o.Owner == player && NearestFarmHouse(player, GroupCenter(o)) <= NearFarm;
        }
        if (Computer(g.Owner) is { Attacking: true } ai && HomeOf(g.Owner) is { } home)
            return (HasMarchedOut(g, home) || WaitsForTheSlow(g, ai, home)) && EnemyBuildingToTake(g.Owner, home) is { } target && target.Owner == player;
        if (IsGoingToHeldPlace(g, player)) return true;
        return g.Order == GroupOrder.Move && NearestFarmHouse(player, g.Anchor) is var near && near <= NearFarm && near < NearestFarmHouse(g.Owner, g.Anchor);
    }

    /// <summary>
    /// På ett slagfält: ska gruppen slåss med någon av spelarens, eller är den över på spelarens halva? Att ordna sina led är inget anfall.
    /// En svår dator som går fram för att ordna leden närmare är på väg med hela armén, också de som stannar längst bak. En lätt som bara
    /// möter den som har kommit nära har inte brutit upp.
    /// </summary>
    private bool IsAdvancing(Group g, byte player)
    {
        if (_players[g.Owner] is { IsComputer: true, Difficulty: Difficulty.Easy } && Computer(g.Owner)?.Battle is { Advancing: false }) return false;
        if (g.Order == GroupOrder.AttackGroup) return _groups[g.Target] is { IsEmpty: false } o && o.Owner == player;
        if (g.Order == GroupOrder.Move && Computer(g.Owner)?.Battle is { Advancing: false, LineUpUntil: > 0 }) return true;
        return g.Order == GroupOrder.Move && Chebyshev(g.Anchor, Battle!.Exits[player]) < Chebyshev(g.Anchor, Battle.Exits[g.Owner]);
    }

    /// <summary>Ligger rutan så nära en plats att den som står där är där för platsens skull?</summary>
    private bool IsNearPlace(TilePoint t)
    {
        foreach (var p in _places)
            if (Chebyshev(p.Tile, t) <= Data.Places!.ClearRadius) return true;
        return false;
    }

    private bool IsWave(Group g) => Mission is { } m && m.Waves.Exists(w => w.Group == g.Id);

    /// <summary>Ska gruppen till platsen som spelaren håller i uppdraget? Den ligger mitt emellan gårdarna, och då är det dit de är på väg och inte hit.</summary>
    internal bool IsGoingToHeldPlace(Group g, byte player)
    {
        if (Mission is null || player != MissionPlayer || g.Order != GroupOrder.Move) return false;
        foreach (var goal in Mission.Mission.Goals)
            if (goal.Kind == GoalKind.Hold && Chebyshev(g.Anchor, goal.At) <= goal.Radius) return true;
        return false;
    }

    private static bool HasMarchedOut(Group g, Building home) => Chebyshev(g.Anchor, home.Entrance) >= 20;

    /// <summary>
    /// Datorn skickar de långsamma först och de snabba när de hinner ikapp. När de första har gått räknas hela vågen, så att
    /// varslet säger hur många som kommer och inte bara att en traktor har åkt.
    /// </summary>
    private bool WaitsForTheSlow(Group g, ComputerState ai, Building home)
    {
        if (!ai.Departures.Exists(d => d.Group == g.Id)) return false;
        foreach (var o in _groups)
            if (o.Owner == g.Owner && o.Id < ai.WaveGroups && !o.IsEmpty && !Data.Units[o.Unit].Server && HasMarchedOut(o, home)) return true;
        return false;
    }

    /// <summary>Ungefär hur många sekunder gruppen har kvar till huset den ska ta, platsen som spelaren håller i uppdraget eller spelarens närmaste hus.</summary>
    internal int SecondsAway(Group g, byte player)
    {
        var at = GroupCenter(g);
        int tiles = IsBattlefield ? Chebyshev(at, g.Order == GroupOrder.AttackGroup ? GroupCenter(_groups[g.Target]) : g.Anchor) : g.Order == GroupOrder.AttackBuilding ? Chebyshev(at, _buildings[g.Target].Entrance) : IsGoingToHeldPlace(g, player) ? Chebyshev(at, g.Anchor) : NearestFarmHouse(player, at);
        // Ingen går rakt fram hela vägen.
        return tiles * 5 / 4 * TerrainRules.StepCost(Terrain.Clearing, MoveClass.Foot) * Pathfinder.Straight * 10 / (IntMath.Max(1, Data.Units[g.Unit].Speed) * TicksPerSecond);
    }

    /// <summary>Rutor till dörren på spelarens närmaste hus.</summary>
    private int NearestFarmHouse(byte player, TilePoint at)
    {
        int nearest = int.MaxValue;
        foreach (var b in _buildings)
            if (b.Owner == player && !b.Def.IsWall && b.Stage != BuildingStage.Ruined) nearest = IntMath.Min(nearest, Chebyshev(b.Entrance, at));
        return nearest;
    }
}
