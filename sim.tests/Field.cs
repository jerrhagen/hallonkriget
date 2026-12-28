using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.Military;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Sim.Tests;

/// <summary>Ställer folk på fältet utan att de behöver gå dit.</summary>
internal static class Field
{
    /// <summary>Personen står på rutan, stilla och utan fiende, och gruppen vill inte härifrån. För den som är ensam i sin grupp.</summary>
    public static void Put(GameState s, Person p, TilePoint at)
    {
        // Gubben går med i en grupp först i matchens första tick.
        if (p.Group < 0) s.Tick(System.Array.Empty<Hallonkriget.Sim.Commands.Command>());
        var g = s.Groups.Single(x => x.Id == p.Group);
        (g.Anchor, g.Order, g.Target) = (at, GroupOrder.Idle, -1);
        p.Path.Clear();
        (p.PathIndex, p.StepProgress, p.StepTotal, p.Foe) = (0, 0, 0, -1);
        p.Tile = p.From = at;
    }
}
