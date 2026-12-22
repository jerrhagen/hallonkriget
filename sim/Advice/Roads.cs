using System.Collections.Generic;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Map;

namespace Hallonkriget.Sim.Advice;

/// <summary>
/// Vilka hus som har en stig. Rådgivaren och gränssnittet frågar; simuleringen klarar sig utan. En planerad
/// stig räknas, för då har spelaren gjort sitt.
/// </summary>
public static class Roads
{
    /// <summary>Har något av spelarens hus av det här slaget en stig hela vägen till ett förråd?</summary>
    public static bool Reaches(GameState s, byte player, int def)
    {
        foreach (var b in s.Buildings)
            if (b.Owner == player && b.Def.Index == def && b.Stage is BuildingStage.Construction or BuildingStage.Done && Reaches(s, b)) return true;
        return false;
    }

    /// <summary>Går det att gå på stig från husets dörr till ett av gårdens förråd?</summary>
    public static bool Reaches(GameState s, Building from)
    {
        var map = s.Map;
        var goals = new bool[map.TileCount];
        foreach (var b in s.Buildings)
            if (b.Owner == from.Owner && b.Def.IsStorage && b.Stage == BuildingStage.Done && b.Id != from.Id) goals[map.Index(b.Entrance)] = true;
        if (map.PathAt(from.Entrance) == PathState.None) return false;
        var seen = new bool[map.TileCount];
        var next = new Queue<TilePoint>();
        next.Enqueue(from.Entrance);
        seen[map.Index(from.Entrance)] = true;
        while (next.TryDequeue(out var at))
        {
            if (goals[map.Index(at)]) return true;
            for (int dy = -1; dy <= 1; dy++)
            for (int dx = -1; dx <= 1; dx++)
            {
                var p = new TilePoint(at.X + dx, at.Y + dy);
                if (!map.Inside(p) || seen[map.Index(p)] || map.PathAt(p) == PathState.None) continue;
                seen[map.Index(p)] = true;
                next.Enqueue(p);
            }
        }
        return false;
    }
}
