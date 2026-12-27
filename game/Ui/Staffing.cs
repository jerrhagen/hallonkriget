using System.Collections.Generic;
using System.Linq;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Game.Ui;

/// <summary>
/// Husen som inte har någon arbetare: de får en skylt på kartan (MapOverlay) och en rad på sin sida (BuildingPage). Den som är ute, äter
/// eller vilar hemma har kvar sitt hus. Klarar sig utan Godot och provas i sim.tests/Diary.
/// </summary>
public static class Staffing
{
    /// <summary>
    /// Spelarens färdiga hus som står utan arbetare, i tur och ordning, och om någon är på väg: en elev i Lillstugans kö (queued) eller någon med
    /// yrket som inte har något hus än. Den som blir färdig går till det närmaste (GameState.FindWorkplace), så det är där det står.
    /// </summary>
    public static List<(Building House, bool IsComing)> Vacant(GameState state, byte player, IEnumerable<(Building School, ProfessionDef Trade)> queued)
    {
        var vacant = new List<(Building House, bool IsComing)>();
        foreach (var b in state.Buildings)
            if (b.Owner == player && b.Stage == BuildingStage.Done && b.Def.Worker is not null && b.WorkerId < 0 && !b.IsTaken && PersonTexts.Awaited(state, b) is null) vacant.Add((b, false));
        if (vacant.Count == 0) return vacant;

        void Comes(string trade, TilePoint from)
        {
            int nearest = -1;
            for (int i = 0; i < vacant.Count; i++)
                if (!vacant[i].IsComing && vacant[i].House.Def.Worker == trade && (nearest < 0 || Apart(vacant[i].House, from) < Apart(vacant[nearest].House, from))) nearest = i;
            if (nearest >= 0) vacant[nearest] = (vacant[nearest].House, true);
        }
        foreach (var p in state.People)
            if (p.Owner == player && p.Role == PersonRole.Worker && p.Job is not (PersonJob.ToHome or PersonJob.Resting) && PersonTexts.Workplace(state, p) is null) Comes(p.Profession, p.Tile);
        foreach (var (school, trade) in queued) Comes(trade.Id, school.Entrance);
        return vacant;
    }

    private static int Apart(Building house, TilePoint from)
    {
        int dx = System.Math.Abs(house.Entrance.X - from.X), dy = System.Math.Abs(house.Entrance.Y - from.Y);
        return System.Math.Max(dx, dy) * 2 + System.Math.Min(dx, dy);
    }
}
