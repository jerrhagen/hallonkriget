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
        if (!IsPath(map, from.Entrance)) return false;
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
                if (!map.Inside(p) || seen[map.Index(p)] || !IsPath(map, p)) continue;
                seen[map.Index(p)] = true;
                next.Enqueue(p);
            }
        }
        return false;
    }

    /// <summary>En stig, eller landsvägen: där går det också fort, och där går det inte att lägga en stig.</summary>
    public static bool IsPath(GameMap map, TilePoint p) => map.PathAt(p) != PathState.None || map.TerrainAt(p) == Terrain.Road;
}
