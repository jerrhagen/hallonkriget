using Godot;
using Hallonkriget.Sim.Map;
using static Hallonkriget.Game.View.WorldView;

namespace Hallonkriget.Game.View.Vilt;

/// <summary>
/// Flykten till fots: en ruta i taget, bort från den som kom, helst rakt fram, med tvära kast åt sidan och gärna mot skogen.
/// Den går bara över rutor där djuret kan springa, och står det inget sådant att välja på stannar det.
/// </summary>
internal static class Flight
{
    private static readonly (int X, int Y)[] Ways = { (1, 0), (1, 1), (0, 1), (-1, 1), (-1, 0), (-1, -1), (0, -1), (1, -1) };

    /// <summary>Nästa ruta. heading är den förra riktningen (noll i början), from där faran är, wild hur mycket den kastar sig.</summary>
    public static TilePoint? Next(Wildlife land, TilePoint at, Vector2 heading, Vector2 from, ref TileRandom random, float wild)
    {
        TilePoint? best = null;
        float most = float.MinValue;
        var away = (TileCenter(at) - from).Normalized();
        foreach (var (x, y) in Ways)
        {
            float luck = random.Next();
            var to = new TilePoint(at.X + x, at.Y + y);
            if (!land.Walkable(to) || !land.Dry(TileCenter(to))) continue;
            // Snett mellan två hörn går bara om båda är fria
            if (x != 0 && y != 0 && (!land.Walkable(new TilePoint(at.X + x, at.Y)) || !land.Walkable(new TilePoint(at.X, at.Y + y)))) continue;
            var way = new Vector2(x, y).Normalized();
            float score = way.Dot(away) * 1.6f + (heading == Vector2.Zero ? 0 : way.Dot(heading.Normalized()) * 1.1f) + luck * wild;
            // Tänk två rutor till: en återvändsgränd är ingen väg bort
            if (!land.Walkable(new TilePoint(to.X + x, to.Y + y))) score -= 0.5f;
            if (land.Map.TerrainAt(to) == Terrain.Forest) score += 0.4f;
            if (land.Nearest(TileCenter(to), 2.2f, out float d) is not null) score -= 3 - d;
            if (score > most) (most, best) = (score, to);
        }
        return best;
    }
}
