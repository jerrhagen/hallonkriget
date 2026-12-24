using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Determinism;
using Hallonkriget.Sim.Events;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Sim;

/// <summary>
/// Hus som stänger vägen. Hus går inte att slå sönder, och därför kunde en rad av dem stänga ute alla fiender. Den som slår
/// sönder gärdsgårdar (katapulten, traktorn, fläskkavalleriet) bryter sig också igenom ett hus, men bara när ingen väg finns
/// till det soldaten är på väg till, och bara det hus som står på den kortaste vägen dit. Är vägen öppen står alla hus kvar,
/// så ingen kan gå runt och riva grannens gård. Startbyggnaden går aldrig att slå sönder.
/// </summary>
public sealed partial class GameState
{
    /// <summary>Det som står i vägen när det inte går att komma till goal: närmaste gärdsgård, annars huset på den kortaste vägen.</summary>
    private bool WalkToObstacle(Person p, UnitDef u, TilePoint goal)
    {
        if (!u.BreaksWalls) return false;
        return WalkToNearestWall(p, u) || WalkToBreach(p, goal);
    }

    private bool WalkToBreach(Person p, TilePoint goal)
    {
        if (!IsBreaching(p))
        {
            p.Breach = -1;
            // Att leta igenom kartan är dyrt, och svaret ändras inte från ett tick till nästa.
            if ((TickCount + p.Id) % TicksPerSecond != 0) return false;
            if (Paths.FirstObstacle(p.Tile, goal, MoveOf(p), i => IsBreakable(p, i)) is not { } tile) return false;
            p.Breach = Map.OccupantAt(tile) - 1;
            p.BreachTo = goal;
        }
        var b = _buildings[p.Breach];
        // Rutan på husets kant som är närmast soldaten.
        var at = new TilePoint(IntMath.Clamp(p.Tile.X, b.Origin.X, b.Origin.X + b.Def.Width - 1), IntMath.Clamp(p.Tile.Y, b.Origin.Y, b.Origin.Y + b.Def.Height - 1));
        if (PathGoal(p) == at || WalkTo(p, at)) return true;
        p.Breach = -1;
        return false;
    }

    /// <summary>Står huset kvar, och är vägen fortfarande stängd?</summary>
    private bool IsBreaching(Person p) =>
        p.Breach >= 0 && CanBreak(p.Owner, _buildings[p.Breach]) && !CanReach(p, p.BreachTo);

    private bool IsBreakable(Person p, int tile) => Map.OccupantAt(Map.PointOf(tile)) is > 0 and var occupant && CanBreak(p.Owner, _buildings[occupant - 1]);

    private bool CanBreak(byte player, Building b) =>
        AreEnemies(player, b.Owner) && (b.Def.Buildable || b.Def.IsWall) && b.Stage is not BuildingStage.Ruined;

    /// <summary>Avståndet till husets närmaste ruta.</summary>
    private static int DistanceTo(Building b, TilePoint t) => IntMath.Max(
        IntMath.Max(b.Origin.X - t.X, t.X - (b.Origin.X + b.Def.Width - 1)),
        IntMath.Max(IntMath.Max(b.Origin.Y - t.Y, t.Y - (b.Origin.Y + b.Def.Height - 1)), 0));

    /// <summary>Ett slag mot huset i vägen. När det inte håller längre är det borta från kartan, och de som var där inne går ut.</summary>
    private void HitObstacle(Person p, UnitDef u, Building b)
    {
        if (u.IsRanged) p.Shots--;
        b.Damage += u.Attack + (p.Medal ? 1 : 0);
        if (b.Damage < Data.Combat.HouseStrength) return;
        SendAway(b);
        Vanish(b);
        Emit(new GameEvent(GameEventKind.BrokenDown, p.Owner, p.Id, Building: b.Id, At: b.Entrance));
    }
}
