using System.Collections.Generic;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Determinism;
using Hallonkriget.Sim.Economy;
using Hallonkriget.Sim.Events;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Sim;

/// <summary>
/// Att riva, som i KaM: inget material kommer tillbaka. Byggplatser, gärdsgårdar och staket försvinner
/// genast. Ett färdigt hus tar en halv minut: arbetaren går genast, och bärarna hämtar det som ligger kvar
/// så länge något står. Resten är borta med huset.
/// </summary>
public sealed partial class GameState
{
    /// <summary>Så länge tar det att riva ett färdigt hus.</summary>
    public const int DemolishTicks = 30 * TicksPerSecond;

    /// <summary>Går byggnaden att riva? Inte stugan, och inte det som fienden har tagit.</summary>
    public bool CanDemolish(byte player, Building b) =>
        b.Owner == player && b.Def.Buildable && !b.IsTaken && b.Stage is BuildingStage.Construction or BuildingStage.Done;

    private void Demolish(byte player, int building)
    {
        if (OwnBuilding(player, building) is not { } b || !CanDemolish(player, b)) return;
        SendAway(b);
        if (b.Stage == BuildingStage.Construction || b.Def.IsWall)
        {
            Vanish(b);
            return;
        }
        b.BeginDemolition(DemolishTicks);
    }

    /// <summary>Alla som arbetar i huset, bygger på det eller är på väg dit blir lediga, och inget mer bärs dit.</summary>
    private void SendAway(Building b)
    {
        foreach (var p in _people)
        {
            if (p.Owner != b.Owner) continue;
            if (p.Id == b.WorkerId && p.Job is PersonJob.ToField or PersonJob.Gathering or PersonJob.FromField)
            {
                AbandonTrip(p);
                StopAfterStep(p);
                continue;
            }
            // Målets nummer är husets bara i de här jobben; en bärares mål är leveransen.
            if (p.Target != b.Id || p.Job is not (PersonJob.AtWork or PersonJob.InBarracks or PersonJob.ToWorkplace
                or PersonJob.ToSite or PersonJob.Building or PersonJob.ToRepair or PersonJob.Repairing or PersonJob.ToEat or PersonJob.Eating)) continue;
            LeaveBuilding(p);
            MakeIdle(p);
            StopAfterStep(p);
        }
        b.WorkerId = -1;
        b.HasWorker = false;
        // Den som redan bär något hit går fram och skickas vidare till ett förråd därifrån.
        CancelPickups(d => d.To == b.Id);
    }

    private void CancelPickups(System.Func<Delivery, bool> which)
    {
        for (int i = _deliveries.Count - 1; i >= 0; i--)
        {
            var d = _deliveries[i];
            if (d.PickedUp || !which(d) || FindPerson(d.Carrier) is not { } carrier) continue;
            CancelDelivery(d, carrier);
            StopAfterStep(carrier);
        }
    }

    /// <summary>Går klart steget och stannar där, i stället för att hoppa till rutan.</summary>
    private static void StopAfterStep(Person p)
    {
        if (p.PathIndex + 1 < p.Path.Count) p.Path.RemoveRange(p.PathIndex + 1, p.Path.Count - p.PathIndex - 1);
    }

    private void UpdateDemolitions()
    {
        foreach (var b in _buildings)
            if (b.Stage == BuildingStage.Demolishing && b.AddDemolition(DemolishTicks)) Vanish(b);
    }

    private void Vanish(Building b)
    {
        CancelPickups(d => d.From == b.Id);
        b.Vanish();
        for (int y = b.Origin.Y; y < b.Origin.Y + b.Def.Height; y++)
        for (int x = b.Origin.X; x < b.Origin.X + b.Def.Width; x++)
            Map.SetOccupant(new TilePoint(x, y), 0);
        if (!b.Def.IsWall) Doors[Map.Index(b.Entrance)] = false;
        foreach (var t in Building.FieldTiles(b.Def, b.Origin)) Map.SetTerrain(t, Terrain.Clearing);
        Emit(new GameEvent(GameEventKind.Demolished, b.Owner, Building: b.Id, At: b.Entrance));
    }

    /// <summary>Bär undan det som ligger i husen som rivs, till vilket förråd som helst. Svarar false när bärarna är slut.</summary>
    private bool EmptyDemolished(byte owner)
    {
        foreach (var from in _buildings)
        {
            if (from.Owner != owner || from.Stage != BuildingStage.Demolishing) continue;
            for (int good = 0; good < Data.Goods.Count; good++)
                while (Available(from, good) > 0 && FindStorageWithSpace(owner, from.Entrance, good, except: from.Id) is { } to)
                {
                    if (FindIdleCarrier(owner, from) is not { } carrier)
                    {
                        if (!HasIdleCarrier(owner)) return false;
                        break;
                    }
                    if (!StartDelivery(carrier, good, from, to)) break;
                }
        }
        return true;
    }

    // ---- Stigar ----

    /// <summary>Går stigrutan att ta bort? Den ska vara spelarens egen, eller ligga på mark som ingen äger.</summary>
    public bool CanRemovePath(byte player, TilePoint tile) =>
        Map.Inside(tile) && Map.PathAt(tile) != PathState.None && (Map.OwnerAt(tile) == player || Map.OwnerAt(tile) == GameMap.NoOwner);

    /// <summary>
    /// Hantlangaren som är på väg för att trampa rutan märker att den inte är planerad längre. En stig som väntar på grus
    /// blir av med beställningen och ligger kvar: den som ångrar gruset ska inte mista stigen.
    /// </summary>
    private void RemovePath(byte player, TilePoint tile)
    {
        if (!CanRemovePath(player, tile) || RemoveGravelSite(tile)) return;
        DropPath(tile);
    }

    /// <summary>Tar bort stigen och allt som är beställt på rutan.</summary>
    private void DropPath(TilePoint tile)
    {
        if (Map.PathAt(tile) == PathState.None) return;
        Map.SetPath(tile, PathState.None);
        RemovePlannedPath(tile);
        RemoveGravelSite(tile);
    }
}
