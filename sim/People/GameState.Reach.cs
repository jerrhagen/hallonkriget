using Hallonkriget.Sim.Determinism;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.Military;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Sim;

/// <summary>
/// Grupper som inte kan komma fram. En grupp på marsch slåss inte och äter inte, så den får inte bli stående med sin order
/// för alltid när den skickas ut i sjön, eller när en av platserna i ledet ligger på andra sidan bäcken.
/// </summary>
public sealed partial class GameState
{
    /// <summary>Så långt från rutan spelaren pekade på får gruppen stanna, när ingen kan stå där.</summary>
    private const int StopWithin = 24;

    /// <summary>Rutan gruppen går till: den spelaren pekade på, eller den närmaste som gruppen når. Null när det inte finns någon.</summary>
    private TilePoint? PlaceToStop(Group g, TilePoint wanted)
    {
        if (!Map.Inside(wanted)) return null;
        // Utgå från någon som är ute i fält, inte den som är hemma och äter.
        Person? from = null;
        foreach (int m in g.Members)
            if (FindPerson(m) is { } p && (from is null || (from.Job != PersonJob.Soldiering && p.Job == PersonJob.Soldiering))) from = p;
        if (from is null) return null;
        // Den som slår sönder murar får en order bakom en: då är det muren hen går mot.
        bool breaks = Data.Units[g.Unit].BreaksWalls;
        bool Good(TilePoint t) => Map.IsWalkable(t, MoveOf(from)) && (breaks || CanReach(from, t));
        return Good(wanted) ? wanted : NearestTile(wanted, StopWithin, Good, g.FromTheEast);
    }

    /// <summary>En gång i sekunden: den marsch är slut där ingen av dem som inte är framme har någon väg till sin plats.</summary>
    private void StopThoseWhoCannotArrive()
    {
        if (TickCount % TicksPerSecond != 0) return;
        foreach (var g in _groups)
            if (g.Order == GroupOrder.Move && !g.IsEmpty && NobodyCanArrive(g)) g.Order = GroupOrder.Idle;
    }

    private bool NobodyCanArrive(Group g)
    {
        if (AllAtTheTable(g)) return false;
        for (int i = 0; i < g.Members.Count; i++)
        {
            if (FindPerson(g.Members[i]) is not { } p || p.Job != PersonJob.Soldiering) continue;
            if (p.IsMoving || (Data.Units[g.Unit].BreaksWalls && HasWallToBreak(p))) return false;
            var slot = SlotFor(g, i, p);
            if (p.Tile != slot && CanReach(p, slot)) return false;
        }
        return true;
    }

    /// <summary>Samma räckvidd som WalkToNearestWall.</summary>
    private bool HasWallToBreak(Person p)
    {
        foreach (var b in _targets)
            if (b.Def.IsWall && Chebyshev(b.Origin, p.Tile) <= 20 && CanHit(p, Data.Units[p.Unit], b)) return true;
        return false;
    }
}
