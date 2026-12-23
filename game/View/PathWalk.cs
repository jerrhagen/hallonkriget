using Godot;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Game.View;

/// <summary>
/// Var en gående ritas mellan två rutor. Simuleringen går i raka steg från ruta till ruta, men stigen är målad som ett
/// band som slingrar. Den som går på stigen följer bandets mitt (MarkField.Shown, samma brus som målar det), tar hörnen
/// mjukt och håller till höger, så att två som möts går om varandra. Läget i tillståndet är detsamma.
/// </summary>
public static class PathWalk
{
    /// <summary>Så långt till höger om stigens mitt går man, i världspixlar. Stigen är ungefär sjuttio bred.</summary>
    private const float KeepRight = 9;

    /// <summary>Den ritade platsen, eller null när personen står still.</summary>
    public static Vector2? At(Person p, GameMap map, MarkField field)
    {
        if (p.StepTotal <= 0 || !p.IsMoving) return null;
        float f = Mathf.Clamp(p.StepProgress / (float)p.StepTotal, 0, 1);
        var a = p.From;
        var b = p.Tile;
        if (a == b) return null;
        var (before, after) = p.Around;

        // Punkterna runt steget. Ett snett steg mellan två stigrutor går runt hörnet när stigen gör det.
        var (from, to) = (Mid(a), Mid(b));
        var (behind, ahead) = (Mid(Corner(map, before, a) ?? before), Mid(Corner(map, b, after) ?? after));
        float along = f;
        if (Corner(map, a, b) is { } corner)
        {
            if (f < 0.5f) (ahead, to, along) = (to, Mid(corner), f * 2);
            else (behind, from, along) = (from, Mid(corner), f * 2 - 1);
        }
        // Två bågar per steg: runt punkten man kommer från och runt den man är på väg till
        var half = (from + to) / 2;
        var (at, way) = along < 0.5f ? Curve((behind + from) / 2, from, half, 0.5f + along) : Curve(half, to, (to + ahead) / 2, along - 0.5f);

        float onPath = Mathf.Lerp(Firm(map, a), Firm(map, b), Mathf.SmoothStep(0, 1, f));
        var right = new Vector2(-way.Y, way.X).Normalized();
        float lane = Mathf.Lerp(3, KeepRight + (p.Id % 5 - 2) * 1.2f, onPath);
        var shown = onPath > 0 ? at.Lerp(field.Shown(at, map.TerrainAt(b) == Terrain.Road ? Ground.Road : Ground.Path), onPath) : at;
        return Lay.Point(shown * WorldView.Tile + right * lane);
    }

    /// <summary>Stigrutan i hörnet mellan två stigrutor som ligger snett intill varandra, som i PathNet.</summary>
    private static TilePoint? Corner(GameMap map, TilePoint a, TilePoint b)
    {
        if (a.X == b.X || a.Y == b.Y || !map.IsTrodden(a) || !map.IsTrodden(b)) return null;
        var one = new TilePoint(b.X, a.Y);
        var other = new TilePoint(a.X, b.Y);
        return map.IsTrodden(one) ? one : map.IsTrodden(other) ? other : null;
    }

    private static Vector2 Mid(TilePoint p) => new(p.X + 0.5f, p.Y + 0.5f);

    private static float Firm(GameMap map, TilePoint p) => map.IsTrodden(p) || map.TerrainAt(p) == Terrain.Road ? 1 : 0;

    /// <summary>En punkt på bågen från a till c med hörnet i b, och riktningen där.</summary>
    private static (Vector2 At, Vector2 Ahead) Curve(Vector2 a, Vector2 b, Vector2 c, float t)
    {
        var (ab, bc) = (a.Lerp(b, t), b.Lerp(c, t));
        var ahead = bc - ab;
        return (ab.Lerp(bc, t), ahead.LengthSquared() > 1e-6f ? ahead : c - a);
    }
}
