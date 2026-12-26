using System.Collections.Generic;
using Hallonkriget.Sim.Determinism;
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

    /// <summary>
    /// Har spelaren hus av det här slaget, men inget där det går att dra en stig till dörren? I åttonde speltestet hamnade sågbodens dörr
    /// på ängen, och Major bad om stigen dit gång på gång.
    /// </summary>
    public static bool IsOutOfReach(GameState s, byte player, int def)
    {
        bool any = false;
        foreach (var b in s.Buildings)
        {
            if (b.Owner != player || b.Def.Index != def || b.Stage is not (BuildingStage.Construction or BuildingStage.Done)) continue;
            if (CanReachDoor(s.Map, b.Entrance)) return false;
            any = true;
        }
        return any;
    }

    /// <summary>Går det att dra en stig fram till dörren, eller finns den redan? Inte på ängen, i skogen eller på stenig mark.</summary>
    public static bool CanReachDoor(GameMap map, TilePoint door) => map.CanLayPath(door) || IsPath(map, door);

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

    /// <summary>Så många rutor får stigen fyllas ut med på egen hand fram till en dörr.</summary>
    private const int LastSteps = 6;

    /// <summary>
    /// De sista rutorna till dörren, för den som slutade dra en stig vid ett hus utan att nå fram. Pilen vid dörren är liten, och
    /// den som drar till huset menar dörren: i sjätte speltestet slutade tre stigar en ruta för tidigt, och ingen sade det.
    /// at är där draget började eller slutade, och drawn rutorna som drogs. Tom när det inte är vid ett eget hus, när dörren redan
    /// har en stig, eller när det är för långt dit.
    /// </summary>
    public static List<TilePoint> LastStepsToDoor(GameState s, byte player, TilePoint at, IReadOnlyCollection<TilePoint> drawn)
    {
        var map = s.Map;
        Building? house = null;
        int nearest = int.MaxValue;
        foreach (var b in s.Buildings)
        {
            if (b.Owner != player || b.Def.IsWall || b.Stage is not (BuildingStage.Construction or BuildingStage.Done)) continue;
            // Tomten, dörrens ruta och en ruta till runt om räknas som vid huset.
            var (x0, y0, x1, y1) = (b.Origin.X - 1, b.Origin.Y - 1, b.Origin.X + b.Def.Width, IntMath.Max(b.Entrance.Y, b.Origin.Y + b.Def.Height) + 1);
            if (at.X < x0 || at.X > x1 || at.Y < y0 || at.Y > y1) continue;
            int d = IntMath.Abs(b.Entrance.X - at.X) + IntMath.Abs(b.Entrance.Y - at.Y);
            if (d < nearest) (nearest, house) = (d, b);
        }
        var steps = new List<TilePoint>();
        if (house is null || !map.CanLayPath(house.Entrance) || IsPath(map, house.Entrance) || Has(house.Entrance)) return steps;

        // Från dörren och utåt, rakt före snett, tills en ruta har stigen intill sig.
        var from = new int[map.TileCount]; // rutan man kom från, plus ett
        var next = new Queue<(TilePoint At, int Steps)>();
        next.Enqueue((house.Entrance, 1));
        from[map.Index(house.Entrance)] = map.Index(house.Entrance) + 1;
        while (next.TryDequeue(out var e))
        {
            if (Touches(e.At))
            {
                for (var p = e.At; ; p = map.PointOf(from[map.Index(p)] - 1))
                {
                    steps.Add(p);
                    if (p == house.Entrance) return steps;
                }
            }
            if (e.Steps == LastSteps) continue;
            foreach (var (dx, dy) in Sides)
            {
                var p = new TilePoint(e.At.X + dx, e.At.Y + dy);
                if (!map.Inside(p) || from[map.Index(p)] != 0 || !map.CanLayPath(p) || (map.OwnerAt(p) != GameMap.NoOwner && map.OwnerAt(p) != player)) continue;
                from[map.Index(p)] = map.Index(e.At) + 1;
                next.Enqueue((p, e.Steps + 1));
            }
        }
        return steps;

        bool Has(TilePoint p)
        {
            foreach (var d in drawn) if (d == p) return true;
            return false;
        }
        // Bara den stig som just drogs, inte en annan som råkar gå förbi.
        bool Touches(TilePoint p)
        {
            foreach (var d in drawn) if (IntMath.Abs(d.X - p.X) <= 1 && IntMath.Abs(d.Y - p.Y) <= 1) return true;
            return false;
        }
    }

    private static readonly (int, int)[] Sides = { (0, 1), (-1, 0), (1, 0), (0, -1) };

    /// <summary>En stig, eller landsvägen: där går det också fort, och där går det inte att lägga en stig.</summary>
    public static bool IsPath(GameMap map, TilePoint p) => map.PathAt(p) != PathState.None || map.TerrainAt(p) == Terrain.Road;
}
