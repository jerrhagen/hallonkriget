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
/// Producenter går före förråd. Det som ingen begär bärs till närmaste förråd med plats. Hus med hög
/// prioritet får sitt först, och ett förråd kan spärra varor in (IsBlocked) och ut (IsHeld).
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
        FetchDropped();
        for (byte owner = 0; owner < _players.Count; owner++)
        {
            if (!HasIdleCarrier(owner)) continue;
            // Det som ligger i ett hus som rivs är borta om en halv minut.
            if (!EmptyDemolished(owner)) continue;
            if (!MatchRequests(owner)) continue;
            // I ett uppdrag bärs det som målen räknar undan först, så att bärarna inte fyller boden med vatten i stället.
            if (HasWantedGoods(owner) && !MoveSurplusToStorage(owner, IsWantedGood)) continue;
            MoveSurplusToStorage(owner, null);
        }
    }

    /// <summary>
    /// Husen i turordning efter prioriteten, se Building.Turn. Returnerar false när det tog slut
    /// på lediga bärare: då får resten vänta.
    /// </summary>
    private bool MatchRequests(byte owner)
    {
        var goods = new List<int>();
        for (int turn = Building.HighestTurn; turn >= 0; turn--)
        {
            if (turn == Building.HighestTurn - 1 && !MatchFees(owner)) return false;
            if (!MatchSites(owner, turn, goods) || (turn == GravelTurn && !MatchGravel(owner)) || !MatchHouses(owner, turn, goods)) return false;
        }
        return true;
    }

    /// <summary>Kaffet och verktyget till den som står först i Lillstugans kö, före de vanliga byggplatserna.</summary>
    private bool MatchFees(byte owner)
    {
        foreach (var school in OwnBuildings(owner))
        {
            if (school.Def.School is null || school.Stage != BuildingStage.Done || school.IsTaken) continue;
            for (int good = 0; good < Data.Goods.Count; good++)
                while (school.FeeSpace(good) > 0)
                {
                    if (FindOffer(owner, good, school) is not { } from) break;
                    if (FindIdleCarrier(owner, from) is not { } carrier)
                    {
                        if (!HasIdleCarrier(owner)) return false;
                        break;
                    }
                    if (!StartDelivery(carrier, good, from, school)) break;
                }
        }
        return true;
    }

    /// <summary>
    /// Byggplatserna i den ordning de placerades: hela materialet till den första innan nästa får något,
    /// annars kan brädorna spridas ut så att inget bygge blir klart (och sågboden aldrig kommer igång).
    /// </summary>
    private bool MatchSites(byte owner, int turn, List<int> goods)
    {
        foreach (var site in OwnBuildings(owner))
        {
            if (site.Turn != turn || site.Stage != BuildingStage.Construction) continue;
            RequestedGoods(site, goods);
            foreach (int good in goods)
            {
                while (Wanted(site, good) > 0)
                {
                    var from = FindOffer(owner, good, site);
                    if (from is null) break;
                    if (FindIdleCarrier(owner, from) is not { } carrier)
                    {
                        if (!HasIdleCarrier(owner)) return false;
                        break;
                    }
                    // Kommer bäraren inte fram försöker vi igen nästa omgång, inte nu.
                    if (!StartDelivery(carrier, good, from, site)) break;
                }
            }
        }
        return true;
    }

    /// <summary>
    /// Färdiga byggnader i omgångar, en vara per byggnad och omgång, så att två som vill ha samma knappa
    /// vara (sågboden och vedboden vill båda ha timmer) delar på den. Det hus som står helt utan går först.
    /// </summary>
    private bool MatchHouses(byte owner, int turn, List<int> goods)
    {
        var own = OwnBuildings(owner);
        int n = own.Count;
        if (n == 0) return true;
        // Turen går runt bland allas hus: den börjar med det första egna från och med det som står på tur.
        int turnOf = (TickCount / DeliveryInterval) % _buildings.Count, start = 0;
        while (start < n && own[start].Id < turnOf) start++;
        // I den första omgången bara det som ett hus står helt utan. Annars fyller de som redan har fyra vedträn på till
        // fem, medan slakteriet står med grisarna och väntar på sitt första.
        bool progress = true;
        for (int round = 0; progress || round <= 1; round++)
        {
            progress = false;
            for (int k = 0; k < n; k++)
            {
                var to = own[(start + k) % n];
                if (to.Turn != turn || to.Stage != BuildingStage.Done) continue;
                RequestedGoods(to, goods);
                foreach (int good in goods)
                {
                    if (Wanted(to, good) <= 0 || (round == 0 && to.InputCount(good) + to.Incoming[good] > 0)) continue;
                    var from = FindOffer(owner, good, to);
                    if (from is null) continue;
                    if (FindIdleCarrier(owner, from) is not { } carrier)
                    {
                        if (!HasIdleCarrier(owner)) return false;
                        continue;
                    }
                    progress |= StartDelivery(carrier, good, from, to);
                }
            }
        }
        return true;
    }

    /// <summary>
    /// Husen turas om, annars går de äldsta alltid först och med få bärare töms de nyaste aldrig.
    /// Svarar false när det tog slut på lediga bärare. Med only bara de varor som den säger ja till.
    /// </summary>
    private bool MoveSurplusToStorage(byte owner, System.Func<int, bool>? only)
    {
        // Bara de egna räknas i turordningen, annars får den som står efter grannens hus i listan fler turer.
        var houses = _sending;
        houses.Clear();
        foreach (var b in OwnBuildings(owner))
            if (b.Stage == BuildingStage.Done && !b.Def.IsStorage) houses.Add(b);
        for (int k = 0; k < houses.Count; k++)
        {
            var from = houses[(TickCount / DeliveryInterval + k) % houses.Count];
            for (int good = 0; good < Data.Goods.Count; good++)
            {
                if (only is not null && !only(good)) continue;
                while (Available(from, good) is var left and > 0 && (only is not null || left >= SurplusFrom || from.IsHeldUpBy(good)))
                {
                    var to = FindStorageWithSpace(owner, from.Entrance, good, except: -1, surplus: true);
                    if (to is null) break; // inget förråd vill ha mer av den här varan
                    if (FindIdleCarrier(owner, from) is not { } carrier)
                    {
                        if (!HasIdleCarrier(owner)) return false;
                        break;
                    }
                    if (!StartDelivery(carrier, good, from, to)) break;
                }
            }
        }
        return true;
    }

    private readonly List<Building> _sending = new();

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

    internal int Wanted(Building b, int good) =>
        b.Stage == BuildingStage.Construction ? b.MaterialNeeded(good) - b.Incoming[good] : IntMath.Min(IntMath.Min(b.RequestSpace(good), GearRoom(b, good)), TradeRoom(b, good));

    private static int Available(Building b, int good) => IntMath.Max(0, b.CanGive(good) - b.Outgoing[good]);

    private static int StorageFree(Building b)
    {
        int incoming = 0;
        foreach (int c in b.Incoming) incoming += c;
        return b.Def.Storage - b.StoredTotal - incoming;
    }

    /// <summary>Närmaste producent som har varan, annars närmaste förråd som har den. Bara hus som det går en väg ifrån.</summary>
    private Building? FindOffer(byte owner, int good, Building to) => FindOffer(owner, good, to.Entrance, to);

    private Building? FindOffer(byte owner, int good, TilePoint near, Building? to)
    {
        Building? producer = null, storage = null;
        int bestProducer = int.MaxValue, bestStorage = int.MaxValue;
        foreach (var b in OwnBuildings(owner))
        {
            if (b == to || Available(b, good) <= 0 || !Connected(b.Entrance, near)) continue;
            int d = Distance(b.Entrance, near);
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

    /// <summary>Närmaste egna förråd som tar emot varan och går att nå. surplus: bara upp till sin andel av den, se SurplusShareDivisor.</summary>
    private Building? FindStorageWithSpace(byte owner, TilePoint near, int good, int except, bool surplus = false, bool evenIfBlocked = false, bool evenIfFull = false)
    {
        Building? best = null;
        int bestDistance = int.MaxValue;
        // Det ett uppdrag räknar får ta sin fjärdedel, hur stort förrådet än är.
        int most = surplus && HasWantedGoods(owner) && IsWantedGood(good) ? int.MaxValue : SurplusMax;
        foreach (var b in OwnBuildings(owner))
        {
            if (b.Id == except || !b.Def.IsStorage || b.Stage != BuildingStage.Done || b.IsTaken || (StorageFree(b) <= 0 && !evenIfFull)) continue;
            if (b.IsBlocked(good) && !evenIfBlocked) continue;
            if (surplus && b.OutputCount(good) + b.Incoming[good] >= IntMath.Min(most, b.Def.Storage / SurplusShareDivisor)) continue;
            int d = Distance(near, b.Entrance);
            if (d < bestDistance && Connected(near, b.Entrance)) (bestDistance, best) = (d, b);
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

    /// <summary>
    /// Den lediga bärare som står närmast och kommer fram. Null betyder inte att de är slut: de som är lediga kan stå på
    /// andra sidan av något. Fråga HasIdleCarrier innan resten får vänta.
    /// </summary>
    private Person? FindIdleCarrier(byte owner, Building near)
    {
        Person? best = null;
        int bestDistance = int.MaxValue;
        foreach (var p in _people)
        {
            if (p.Owner != owner || p.Role != PersonRole.Carrier || p.Job != PersonJob.Idle || p.IsMoving) continue;
            int d = Distance(p.Tile, near.Entrance);
            if (d < bestDistance && CanReach(p, near.Entrance)) (bestDistance, best) = (d, p);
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
    private int RoomFor(Building to, int good) =>
        to.Def.IsStorage && to.Stage == BuildingStage.Done ? StorageFree(to) : Wanted(to, good);

    private Delivery? FindDelivery(int id)
    {
        foreach (var d in _deliveries) if (d.Id == id) return d;
        return null;
    }

    private void CancelDelivery(Delivery d, Person carrier)
    {
        if (!d.PickedUp) _buildings[d.From].Outgoing[d.Good] -= d.Count;
        if (d.Tile is null) _buildings[d.To].Incoming[d.Good] -= d.Count;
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
        var dest = d.Tile is null ? _buildings[d.To] : null;
        while (d.Count < carrier.Load && Available(from, d.Good) > 0 && (dest is null ? GravelRoom(carrier.Owner) : RoomFor(dest, d.Good)) > 0)
        {
            d.Count++;
            from.Outgoing[d.Good]++;
            if (dest is not null) dest.Incoming[d.Good]++;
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
        if (dest is not null) dest.Incoming[d.Good] -= d.Count - taken;
        d.Count = taken;
        carrier.Carrying = d.Good;
        carrier.CarryingCount = taken;
        carrier.Job = PersonJob.ToDropoff;
        if (!WalkTo(carrier, d.Tile ?? _buildings[d.To].Entrance)) Redirect(d, carrier);
    }

    private void ArriveAtDropoff(Person carrier)
    {
        var d = FindDelivery(carrier.Target)!;
        if (d.Tile is { } tile)
        {
            DropGravel(d, carrier, tile);
            return;
        }
        var to = _buildings[d.To];
        if (carrier.Tile != to.Entrance)
        {
            if (!WalkTo(carrier, to.Entrance)) Redirect(d, carrier);
            return;
        }
        while (d.Count > 0 && (to.Stage == BuildingStage.Construction ? to.DeliverMaterial(d.Good) : to.PutInput(d.Good) || to.PutOnTop(d.Good)))
        {
            to.Incoming[d.Good]--;
            WelcomeGear(to, d.Good);
            d.Count--;
            carrier.CarryingCount--;
        }
        if (to is { Stage: BuildingStage.Construction, TimberSince: < 0 } && to.WorkAllowed >= to.Def.BuildTicks) to.TimberSince = TickCount;
        if (d.Count > 0)
        {
            Redirect(d, carrier);
            return;
        }
        carrier.Carrying = -1;
        _deliveries.Remove(d);
        MakeIdle(carrier);
    }

    /// <summary>
    /// Mottagaren tar inte emot varan längre. Bär den till närmaste förråd som vill ha den, annars till ett som
    /// har plats fast varan är spärrad där, och till sist till ett som är fullt: där ställs den ovanpå. Annars blev bäraren
    /// stående vid dörren med varan i händerna tills någon hämtade något. Är alla förråd tagna: vänta och försök igen.
    /// </summary>
    private void Redirect(Delivery d, Person carrier)
    {
        var storage = FindStorageWithSpace(carrier.Owner, carrier.Tile, d.Good, except: d.To)
            ?? FindStorageWithSpace(carrier.Owner, carrier.Tile, d.Good, except: d.To, evenIfBlocked: true)
            ?? FindStorageWithSpace(carrier.Owner, carrier.Tile, d.Good, except: d.To, evenIfBlocked: true, evenIfFull: true);
        if (storage is null)
        {
            // Står kvar och försöker igen nästa tick. Skulle varan till ett hus som är rivet är den borta med huset.
            if (d.Tile is null && !_buildings[d.To].Demolished) return;
            carrier.Carrying = -1;
            carrier.CarryingCount = 0;
            CancelDelivery(d, carrier);
            return;
        }
        if (d.Tile is null) _buildings[d.To].Incoming[d.Good] -= d.Count;
        d.Tile = null;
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
