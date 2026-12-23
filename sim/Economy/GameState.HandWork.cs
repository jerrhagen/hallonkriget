using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Sim;

/// <summary>
/// Arbetet för hand. Startförrådet räcker till några få hus, och den som bygger fel hus först har varken brädor
/// eller något som ger brädor. Då sågar och hugger hantlangarna det som en byggplats väntar på, vid förrådet och
/// långsamt (hand_seconds i buildings.json). Bara det som saknas till en byggplats, bara när gården inte har
/// något av varan och bara när inget hus gör den. Annars vore det ett sätt att slippa sågboden.
/// </summary>
public sealed partial class GameState
{
    /// <summary>Så många led bakåt det räknas på om gården gör en vara: brädor av timmer av granar.</summary>
    private const int ChainDepth = 3;

    /// <summary>Materialet som en byggplats väntar på och som gården varken har eller gör, eller -1.</summary>
    public int MissingMaterial(byte player)
    {
        for (int good = 0; good < Data.Goods.Count; good++)
            if (MissingFor(player, good) > 0) return good;
        return -1;
    }

    /// <summary>Så många av varan saknas till byggplatserna, om gården inte gör den själv. Det som är spärrat i ett förråd finns.</summary>
    private int MissingFor(byte owner, int good)
    {
        int missing = 0;
        foreach (var b in _buildings)
        {
            if (b.Owner != owner) continue;
            if (b.Stage == BuildingStage.Construction) missing += Wanted(b, good);
            else missing -= b.OutputCount(good) - b.Outgoing[good];
        }
        return missing > 0 && !IsMade(owner, good, ChainDepth) ? missing : 0;
    }

    /// <summary>Gör något hus varan: med arbetare, och med råvarorna i förråd, ute på kartan eller från ett annat hus?</summary>
    private bool IsMade(byte owner, int good, int depth)
    {
        if (depth == 0) return false;
        foreach (var b in _buildings)
        {
            if (b.Owner != owner || b.Stage != BuildingStage.Done || b.IsTaken || b.Def.IsTrade) continue;
            if (b.Def.Worker is not null && b.WorkerId < 0) continue;
            for (int r = 0; r < b.Def.Recipes.Length; r++)
            {
                var recipe = b.Def.Recipes[r];
                bool makes = false;
                foreach (var a in recipe.Out) if (a.Good == good) makes = true;
                if (!makes) continue;
                if (b.CurrentRecipe == r) return true;
                if ((recipe.Gather ?? b.Def.Gather) is { } g && !HasSource(b, g)) continue;
                bool fed = true;
                foreach (var a in recipe.In)
                    if (b.InputCount(a.Good) + b.Incoming[a.Good] < a.Count && !IsMade(owner, a.Good, depth - 1)) fed = false;
                if (fed) return true;
            }
        }
        return false;
    }

    /// <summary>Finns det något att hämta inom räckhåll? En skog som växer räknas, för granarna blir stora av sig själva.</summary>
    private bool HasSource(Building b, GatherDef g) =>
        FindGatherTile(b.Entrance, g, -1) is not null || (g.Terrain == Terrain.Forest && AnyTerrainNear(b.Entrance, g.Terrain, g.Radius));

    /// <summary>Hantlangaren som inte har något annat att göra går till närmaste förråd och börjar såga. Kollas en gång i sekunden.</summary>
    private void FindHandWork(Person p)
    {
        if (TickCount % TicksPerSecond != 0) return;
        int good = MissingMaterial(p.Owner);
        if (good < 0) return;
        int busy = 0;
        Building? store = null;
        int best = int.MaxValue;
        foreach (var b in _buildings)
        {
            if (b.Owner != p.Owner || !b.Def.IsStorage || b.Stage != BuildingStage.Done || b.IsTaken) continue;
            busy += CountWithTarget(PersonJob.ToRepair, PersonJob.Repairing, b.Id);
            int d = Distance(p.Tile, b.Entrance);
            if (d < best && CanReach(p, b.Entrance)) (best, store) = (d, b);
        }
        if (store is null || !WalkTo(p, store.Entrance)) return;
        int missing = 0;
        for (int g = 0; g < Data.Goods.Count; g++) missing += MissingFor(p.Owner, g);
        if (busy >= missing)
        {
            StopWalking(p);
            return;
        }
        p.Job = PersonJob.ToRepair;
        p.Target = store.Id;
    }

    /// <summary>Ett tick arbete vid förrådet. Det som blir färdigt läggs där, också när det är fullt.</summary>
    private void WorkByHand(Person p, Building store)
    {
        if (store.Stage != BuildingStage.Done || store.IsTaken)
        {
            MakeIdle(p);
            return;
        }
        if (++p.Timer < Data.Outdoor.HandTicks) return;
        int good = MissingMaterial(p.Owner);
        if (good >= 0)
        {
            store.AddByHand(good);
            _players[p.Owner].Produced[good]++;
        }
        MakeIdle(p);
    }
}
