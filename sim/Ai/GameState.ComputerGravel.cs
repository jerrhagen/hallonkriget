using System.Collections.Generic;
using Hallonkriget.Sim.Ai;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Determinism;
using Hallonkriget.Sim.Map;

namespace Hallonkriget.Sim;

/// <summary>
/// Datorn grusar sin huvudgata när den har sten över. Gatan är vägen från stigrutan där flest går
/// hem till stugan: dit går alla stigar som datorn lägger. En gata i taget, med början vid stugan, så att vägen växer utåt.
/// </summary>
public sealed partial class GameState
{
    private void GravelMainStreet(Player player, ComputerPlan plan, Building home)
    {
        if (plan.Gravel is not { } rule || Data.Gravel is not { } cost) return;
        int stone = Stored(player.Id, cost.Stone.Good);
        if (stone < rule.From) return;
        foreach (var s in _gravelSites) if (s.Owner == player.Id) return;
        if (Busiest(player.Id, rule.Traffic) is not { } busiest) return;

        var street = new List<TilePoint>();
        if (!Paths.FindPath(home.Entrance, busiest, MoveClass.Foot, street, IsInTheEast(home))) return;
        int tiles = (stone - rule.Keep) / cost.Stone.Count;
        foreach (var t in street)
        {
            if (tiles <= 0) return;
            // Folk genar över gräset i hörnet av två stigar: där blir det stig först, annars får gatan ett hål.
            if (Map.PathAt(t) == PathState.None && Map.CanLayPath(t)) PlanPath(player.Id, t);
            if (!CanPlanGravel(player.Id, t)) continue;
            PlanGravel(player.Id, t);
            tiles--;
        }
    }

    /// <summary>Spelarens stigruta där flest går, om de är minst så många. Lika många: den första i radordning, från gårdens egen sida.</summary>
    internal TilePoint? Busiest(byte player, int least)
    {
        if (_traffic is null) return null;
        bool mirrored = IsInTheEast(player);
        TilePoint? busiest = null;
        int most = IntMath.Max(1, least) - 1;
        for (int y = 0; y < MapHeight; y++)
        for (int k = 0; k < MapWidth; k++)
        {
            var p = new TilePoint(mirrored ? MapWidth - 1 - k : k, y);
            if (_traffic[Map.Index(p)] <= most || Map.PathAt(p) != PathState.Trodden || Map.OwnerAt(p) != player) continue;
            (most, busiest) = (_traffic[Map.Index(p)], p);
        }
        return busiest;
    }
}
