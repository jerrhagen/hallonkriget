using System.Collections.Generic;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Determinism;
using Hallonkriget.Sim.Economy;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Sim;

/// <summary>
/// Leveranssystemet, som i designdokumentet: byggnader med plats i inlagret (och byggplatser som
/// saknar material) begär varor, byggnader med något i utlagret erbjuder dem. Var 5:e tick paras
/// de ihop: för varje begäran, närmaste erbjudande och den lediga bärare som står närmast varan.
/// Producenter går före förråd. Det som ingen begär bärs till närmaste förråd med plats.
/// </summary>
public sealed partial class GameState
{
    public const int DeliveryInterval = 5;

    /// <summary>
    /// Ett förråd tar emot överskott av en vara bara upp till en fjärdedel av sin plats, och aldrig mer
    /// än SurplusMax (boden 25, stugan 7). Annars fyller det som görs i överflöd, som vatten, upp förrådet så att inget annat får plats.
    /// Det som någon begär går alltid direkt dit.
    /// </summary>
    public const int SurplusShareDivisor = 4;

    /// <summary>Mer överskott än så av en vara bärs inte till samma förråd: bärarna behövs till annat.</summary>
    public const int SurplusMax = 25;

    /// <summary>
    /// Överskott bärs till ett förråd först när så många ligger färdiga vid huset, eller när nästa omgång
    /// inte får plats (då allt på en gång). Det som snart behövs någon annanstans bärs då en gång i stället för två.
    /// </summary>
    public const int SurplusFrom = 3;

    private readonly List<Delivery> _deliveries = new();
    private int _nextDeliveryId;

    public IReadOnlyList<Delivery> Deliveries => _deliveries;

    private void MatchDeliveries()
    {
        if (TickCount % DeliveryInterval != 0) return;
        for (byte owner = 0; owner < _players.Count; owner++)
        {
            if (!HasIdleCarrier(owner) || !MatchRequests(owner)) continue;
            // I ett uppdrag bärs det som målen räknar undan först, så att bärarna inte fyller boden med vatten i stället.
            if (HasWantedGoods(owner) && !MoveSurplusToStorage(owner, IsWantedGood)) continue;
            MoveSurplusToStorage(owner, null);
        }
    }

    /// <summary>
    /// Byggplatser först, i den ordning de placerades: hela materialet till den första innan nästa
    /// får något, annars kan brädorna spridas ut så att inget bygge blir klart (och sågboden aldrig
    /// kommer igång). Sedan färdiga byggnader i omgångar, en vara per byggnad och omgång, så att två
    /// som vill ha samma knappa vara (sågboden och vedboden vill båda ha timmer) delar på den.
    /// Returnerar false när det tog slut på lediga bärare.
    /// </summary>
    private bool MatchRequests(byte owner)
    {
        var goods = new List<int>();
        foreach (var site in _buildings)
        {
            if (site.Owner != owner || site.Stage != BuildingStage.Construction) continue;
            RequestedGoods(site, goods);
            foreach (int good in goods)
            {
                while (Wanted(site, good) > 0)
                {
                    var from = FindOffer(owner, good, site);
                    if (from is null) break;
                    var carrier = FindIdleCarrier(owner, from);
                    if (carrier is null) return false;
                    // Kommer bäraren inte fram försöker vi igen nästa omgång, inte nu.
                    if (!StartDelivery(carrier, good, from, site)) break;
                }
            }
        }

        // Hus med hög prioritet (kafferepet, logen, Lillstugan, lanthandeln) får sitt före de andra.
        return MatchHouses(owner, first: true, goods) && MatchHouses(owner, first: false, goods);
    }

    private bool MatchHouses(byte owner, bool first, List<int> goods)
    {
        int n = _buildings.Count;
        if (n == 0) return true;
        int start = (TickCount / DeliveryInterval) % n;
        bool progress = true;
        while (progress)
        {
            progress = false;
            for (int k = 0; k < n; k++)
            {
                var to = _buildings[(start + k) % n];
                if (to.Owner != owner || to.Stage != BuildingStage.Done || to.Def.HighPriority != first) continue;
                RequestedGoods(to, goods);
                foreach (int good in goods)
                {
                    if (Wanted(to, good) <= 0) continue;
                    var from = FindOffer(owner, good, to);
                    if (from is null) continue;
                    var carrier = FindIdleCarrier(owner, from);
                    if (carrier is null) return false;
                    progress |= StartDelivery(carrier, good, from, to);
                }
            }
        }
        return true;
    }

    /// <summary>Svarar false när det tog slut på lediga bärare. Med only bara de varor som den säger ja till.</summary>
    private bool MoveSurplusToStorage(byte owner, System.Func<int, bool>? only)
    {
        // Husen turas om i ett uppdrag. Annars går de äldsta alltid först, och med få bärare töms de nyaste aldrig.
        int n = _buildings.Count, first = Mission is null || n == 0 ? 0 : TickCount / DeliveryInterval % n;
        for (int k = 0; k < n; k++)
        {
            var from = _buildings[(first + k) % n];
            if (from.Owner != owner || from.Stage != BuildingStage.Done || from.Def.IsStorage) continue;
            for (int good = 0; good < Data.Goods.Count; good++)
            {
                if (only is not null && !only(good)) continue;
                while (Available(from, good) is var left and > 0 && (only is not null || left >= SurplusFrom || from.IsHeldUpBy(good)))
                {
                    var to = FindStorageWithSpace(owner, from.Entrance, except: -1, surplusOf: good);
                    if (to is null) break; // inget förråd vill ha mer av den här varan
                    var carrier = FindIdleCarrier(owner, from);
                    if (carrier is null) return false;
                    if (!StartDelivery(carrier, good, from, to)) break;
                }
            }
        }
        return true;
    }

    private void RequestedGoods(Building b, List<int> goods)
    {
        goods.Clear();
        if (b.Stage == BuildingStage.Construction)
        {
            foreach (var c in b.Def.Cost) goods.Add(c.Good);
            return;
        }
        if (b.Def.IsStorage) return;
        // En byggnad som ingen arbetare har tagit begär inget, så att varorna inte fastnar där.
        if (b.Def.Worker is not null && b.WorkerId < 0) return;
        for (int good = 0; good < Data.Goods.Count; good++)
            if (b.Uses(good)) goods.Add(good);
    }

    private static int Wanted(Building b, int good) =>
        b.Stage == BuildingStage.Construction ? b.MaterialNeeded(good) - b.Incoming[good] : b.RequestSpace(good);

    private static int Available(Building b, int good) =>
        b.Stage == BuildingStage.Done ? b.OutputCount(good) - b.Outgoing[good] : 0;

    private static int StorageFree(Building b)
    {
        int incoming = 0;
        foreach (int c in b.Incoming) incoming += c;
        return b.Def.Storage - b.StoredTotal - incoming;
    }

    /// <summary>Närmaste producent som har varan, annars närmaste förråd som har den.</summary>
    private Building? FindOffer(byte owner, int good, Building to)
    {
        Building? producer = null, storage = null;
        int bestProducer = int.MaxValue, bestStorage = int.MaxValue;
        foreach (var b in _buildings)
        {
            if (b.Owner != owner || b == to || Available(b, good) <= 0) continue;
            int d = Distance(b.Entrance, to.Entrance);
            if (b.Def.IsStorage)
            {
                if (d < bestStorage) (bestStorage, storage) = (d, b);
            }
            else if (d < bestProducer)
            {
                (bestProducer, producer) = (d, b);
            }
        }
        return producer ?? storage;
    }

    private Building? FindStorageWithSpace(byte owner, TilePoint near, int except, int surplusOf = -1)
    {
        Building? best = null;
        int bestDistance = int.MaxValue;
        // Det ett uppdrag räknar får ta sin fjärdedel, hur stort förrådet än är.
        int most = surplusOf >= 0 && HasWantedGoods(owner) && IsWantedGood(surplusOf) ? int.MaxValue : SurplusMax;
        foreach (var b in _buildings)
        {
            if (b.Owner != owner || b.Id == except || !b.Def.IsStorage || b.Stage != BuildingStage.Done || StorageFree(b) <= 0) continue;
            if (surplusOf >= 0 && b.OutputCount(surplusOf) + b.Incoming[surplusOf] >= IntMath.Min(most, b.Def.Storage / SurplusShareDivisor)) continue;
            int d = Distance(near, b.Entrance);
            if (d < bestDistance) (bestDistance, best) = (d, b);
        }
        return best;
    }

    /// <summary>Utan ledig bärare finns inget att para ihop, och det är vanligast.</summary>
    private bool HasIdleCarrier(byte owner)
    {
        foreach (var p in _people)
            if (p.Owner == owner && p.Role == PersonRole.Carrier && p.Job == PersonJob.Idle && !p.IsMoving) return true;
        return false;
    }

    private Person? FindIdleCarrier(byte owner, Building near)
    {
        Person? best = null;
        int bestDistance = int.MaxValue;
        foreach (var p in _people)
        {
            if (p.Owner != owner || p.Role != PersonRole.Carrier || p.Job != PersonJob.Idle || p.IsMoving) continue;
            int d = Distance(p.Tile, near.Entrance);
            if (d < bestDistance) (bestDistance, best) = (d, p);
        }
        return best;
    }

    /// <summary>Skickar bäraren. Svarar false om det inte finns någon väg till varan.</summary>
    private bool StartDelivery(Person carrier, int good, Building from, Building to)
    {
        // Så många som bäraren orkar, som finns och som får plats. Överskott till ett förråd begränsas av platsen där.
        int count = IntMath.Max(1, IntMath.Min(carrier.Load, IntMath.Min(RoomFor(to, good), Available(from, good))));
        var d = new Delivery(_nextDeliveryId++, good, count, from.Id, to.Id, carrier.Id);
        _deliveries.Add(d);
        from.Outgoing[good] += count;
        to.Incoming[good] += count;
        carrier.Job = PersonJob.ToPickup;
        carrier.Target = d.Id;
        if (WalkTo(carrier, from.Entrance)) return true;
        CancelDelivery(d, carrier);
        return false;
    }

    /// <summary>Hur många till av varan som får plats där framme, med det som redan är på väg.</summary>
    private static int RoomFor(Building to, int good) =>
        to.Def.IsStorage && to.Stage == BuildingStage.Done ? StorageFree(to) : Wanted(to, good);

    private Delivery? FindDelivery(int id)
    {
        foreach (var d in _deliveries) if (d.Id == id) return d;
        return null;
    }

    private void CancelDelivery(Delivery d, Person carrier)
    {
        if (!d.PickedUp) _buildings[d.From].Outgoing[d.Good] -= d.Count;
        _buildings[d.To].Incoming[d.Good] -= d.Count;
        _deliveries.Remove(d);
        MakeIdle(carrier);
    }

    private void ArriveAtPickup(Person carrier)
    {
        var d = FindDelivery(carrier.Target)!;
        var from = _buildings[d.From];
        if (carrier.Tile != from.Entrance)
        {
            // Vägen blev stängd på vägen dit.
            if (!WalkTo(carrier, from.Entrance)) CancelDelivery(d, carrier);
            return;
        }
        // Har det blivit fler färdiga medan bäraren gick hit tar hen med dem också, om de får plats där framme.
        var dest = _buildings[d.To];
        while (d.Count < carrier.Load && Available(from, d.Good) > 0 && RoomFor(dest, d.Good) > 0)
        {
            d.Count++;
            from.Outgoing[d.Good]++;
            dest.Incoming[d.Good]++;
        }
        from.Outgoing[d.Good] -= d.Count;
        d.PickedUp = true; // reservationen är släppt
        int taken = 0;
        while (taken < d.Count && from.TakeOutput(d.Good)) taken++;
        if (taken == 0)
        {
            CancelDelivery(d, carrier);
            return;
        }
        _buildings[d.To].Incoming[d.Good] -= d.Count - taken;
        d.Count = taken;
        carrier.Carrying = d.Good;
        carrier.CarryingCount = taken;
        carrier.Job = PersonJob.ToDropoff;
        if (!WalkTo(carrier, _buildings[d.To].Entrance)) Redirect(d, carrier);
    }

    private void ArriveAtDropoff(Person carrier)
    {
        var d = FindDelivery(carrier.Target)!;
        var to = _buildings[d.To];
        if (carrier.Tile != to.Entrance)
        {
            if (!WalkTo(carrier, to.Entrance)) Redirect(d, carrier);
            return;
        }
        while (d.Count > 0 && (to.Stage == BuildingStage.Construction ? to.DeliverMaterial(d.Good) : to.PutInput(d.Good)))
        {
            to.Incoming[d.Good]--;
            d.Count--;
            carrier.CarryingCount--;
        }
        if (d.Count > 0)
        {
            Redirect(d, carrier);
            return;
        }
        carrier.Carrying = -1;
        _deliveries.Remove(d);
        MakeIdle(carrier);
    }

    /// <summary>Mottagaren tar inte emot varan längre. Bär den till närmaste förråd, eller vänta och försök igen.</summary>
    private void Redirect(Delivery d, Person carrier)
    {
        var storage = FindStorageWithSpace(carrier.Owner, carrier.Tile, except: d.To);
        if (storage is null) return; // står kvar och försöker igen nästa tick
        _buildings[d.To].Incoming[d.Good] -= d.Count;
        d.To = storage.Id;
        storage.Incoming[d.Good] += d.Count;
        WalkTo(carrier, storage.Entrance);
    }

    private void AddDeliveriesToHash(ref StateHasher h)
    {
        h.Add(_nextDeliveryId);
        h.Add(_deliveries.Count);
        foreach (var d in _deliveries) d.AddToHash(ref h);
    }
}
