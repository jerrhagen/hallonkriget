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
    private const float KeepRight = 11;

    /// <summary>Den ritade platsen, eller null när personen står still.</summary>
    public static Vector2? At(Person p, GameMap map, MarkField field)
    {
        if (p.StepTotal <= 0 || !p.IsMoving) return null;
        float f = Mathf.Clamp(p.StepProgress / (float)p.StepTotal, 0, 1);
        var a = p.From;
        var b = p.Tile;
        if (a == b) return null;
        var (before, after) = p.Around;

        var (ca, cb) = (Mid(a), Mid(b));
        var half = (ca + cb) / 2;
        // Två bågar per steg: runt rutan man kommer från och runt rutan man är på väg till
        Vector2 at, ahead;
        if (f < 0.5f) (at, ahead) = Curve((Mid(before) + ca) / 2, ca, half, 0.5f + f);
        else (at, ahead) = Curve(half, cb, (cb + Mid(after)) / 2, f - 0.5f);

        float onPath = Mathf.Lerp(Firm(map, a), Firm(map, b), Mathf.SmoothStep(0, 1, f));
        var right = new Vector2(-ahead.Y, ahead.X).Normalized();
        float lane = Mathf.Lerp(3, KeepRight + (p.Id % 5 - 2) * 1.6f, onPath);
        var shown = onPath > 0 ? at.Lerp(field.Shown(at, map.TerrainAt(b) == Terrain.Road ? Ground.Road : Ground.Path), onPath) : at;
        return shown * WorldView.Tile + right * lane;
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
