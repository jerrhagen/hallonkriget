using System.Collections.Generic;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Determinism;
using Hallonkriget.Sim.Economy;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Sim;

/// <summary>
/// Grusvägen: en upptrampad stig som spelaren gör bättre. Varje ruta kostar sten (gravel i buildings.json). Bärare bär
/// stenen dit, efter byggplatserna och högst några åt gången, och en hantlangare lägger den. På grus går det fortare än på
/// stig, och fler ryms på en ruta, så att en grusad huvudgata löser propparna som stigar ger. Här räknas också var
/// folk går mest och var de får vänta: datorn och rådgivaren läser det.
/// </summary>
public sealed partial class GameState
{
    /// <summary>Stenen till vägen bärs när bärarna är vid byggplatserna i Building.Turn, efter husen.</summary>
    private const int GravelTurn = 3;

    /// <summary>Så ofta halveras måtten på trängsel och trafik, så att det gamla glöms.</summary>
    public const int TrafficHalfLife = 60 * TicksPerSecond;

    private readonly List<GravelSite> _gravelSites = new();
    private int[]? _crowding, _traffic;

    /// <summary>Stigrutorna som väntar på grus, i den ordning de beställdes.</summary>
    public IReadOnlyList<GravelSite> GravelSites => _gravelSites;

    /// <summary>
    /// Trängseln på en stigruta: tick som någon har fått vänta på att komma in på den, halverat varje minut. En ruta där
    /// det jämt står en och väntar kommer upp i runt 1 200.
    /// </summary>
    public int CrowdingAt(TilePoint p) => _crowding is null || !Map.Inside(p) ? 0 : _crowding[Map.Index(p)];

    /// <summary>Trafiken på en stigruta: så många som har gått in på den, halverat varje minut.</summary>
    public int TrafficAt(TilePoint p) => _traffic is null || !Map.Inside(p) ? 0 : _traffic[Map.Index(p)];

    /// <summary>Går rutan att grusa? Den ska vara spelarens egen stig, planerad eller upptrampad.</summary>
    public bool CanPlanGravel(byte player, TilePoint tile) =>
        Data.Gravel is not null && player < _players.Count && IsGravelUnlocked(player) && Map.Inside(tile)
        && Map.PathAt(tile) is PathState.Planned or PathState.Trodden
        && (Map.OwnerAt(tile) == player || Map.OwnerAt(tile) == GameMap.NoOwner) && GravelSiteAt(tile) is null;

    private void PlanGravel(byte player, TilePoint tile)
    {
        if (!CanPlanGravel(player, tile)) return;
        Map.SetOwner(tile, player);
        _gravelSites.Add(new GravelSite(player, tile));
    }

    public GravelSite? GravelSiteAt(TilePoint tile)
    {
        foreach (var s in _gravelSites) if (s.Tile == tile) return s;
        return null;
    }

    /// <summary>Tar tillbaka beställningen. Bäraren och hantlangaren märker det när de kommer fram.</summary>
    private bool RemoveGravelSite(TilePoint tile) => GravelSiteAt(tile) is { } site && _gravelSites.Remove(site);

    /// <summary>Så många ryms på stigrutan innan nästa får vänta. Utanför stigarna finns ingen gräns.</summary>
    private int RoomOnPath(TilePoint p) => Map.PathAt(p) switch
    {
        PathState.Trodden => PeoplePerPathTile,
        PathState.Gravel => Data.Gravel?.PeoplePerTile ?? PeoplePerPathTile,
        _ => int.MaxValue,
    };

    private void NoteCrowding(TilePoint p) => (_crowding ??= new int[Map.TileCount])[Map.Index(p)]++;

    private void NoteTraffic(TilePoint p)
    {
        if (Map.IsTrodden(p)) (_traffic ??= new int[Map.TileCount])[Map.Index(p)]++;
    }

    private void FadeTraffic()
    {
        if (TickCount % TrafficHalfLife != 0) return;
        foreach (var measure in new[] { _crowding, _traffic })
            for (int i = 0; i < measure?.Length; i++) measure[i] /= 2;
    }

    // ---- Stenen ----

    /// <summary>Så många stenar till behövs till spelarens vägar, utöver dem som är på väg.</summary>
    private int GravelRoom(byte owner)
    {
        int room = 0;
        foreach (var s in _gravelSites)
            if (s.Owner == owner && CanBringStone(s)) room += Data.Gravel!.Stone.Count - s.Stone;
        foreach (var d in _deliveries)
            if (d.Tile is not null && _buildings[d.From].Owner == owner) room -= d.Count;
        return room;
    }

    /// <summary>Är rutan trampad, och går det en väg dit från stugan? En ruta på en ö ska inte hindra de andra.</summary>
    private bool CanBringStone(GravelSite s) =>
        Map.PathAt(s.Tile) == PathState.Trodden && (HomeOf(s.Owner) is not { } home || Connected(home.Entrance, s.Tile));

    /// <summary>Rutan som ska ha sten härnäst: den som beställdes först, eller närmast en bärare som har sten över.</summary>
    private GravelSite? NextGravelSite(byte owner, TilePoint? near)
    {
        GravelSite? best = null;
        int bestDistance = int.MaxValue;
        foreach (var s in _gravelSites)
        {
            if (s.Owner != owner || !CanBringStone(s)) continue;
            int coming = s.Stone;
            foreach (var d in _deliveries) if (d.Tile == s.Tile) coming += d.Count;
            if (coming >= Data.Gravel!.Stone.Count) continue;
            if (near is not { } from) return s;
            int distance = Distance(from, s.Tile);
            if (distance < bestDistance) (bestDistance, best) = (distance, s);
        }
        return best;
    }

    /// <summary>Skickar bärare med sten till vägarna. Svarar false när det tog slut på lediga bärare.</summary>
    private bool MatchGravel(byte owner)
    {
        if (_gravelSites.Count == 0 || Data.Gravel is not { } rules) return true;
        int under = 0;
        foreach (var d in _deliveries) if (d.Tile is not null && _buildings[d.From].Owner == owner) under++;
        for (; under < rules.Carriers && GravelRoom(owner) > 0; under++)
        {
            if (NextGravelSite(owner, null) is not { } site || FindOffer(owner, rules.Stone.Good, site.Tile, null) is not { } from) return true;
            // Ingen ledig når stenen. Är de slut får resten vänta; står någon ledig på andra sidan vattnet har hen annat att bära.
            if (FindIdleCarrier(owner, from) is not { } carrier) return HasIdleCarrier(owner);
            int count = IntMath.Min(carrier.Load, IntMath.Min(GravelRoom(owner), Available(from, rules.Stone.Good)));
            var d = new Delivery(_nextDeliveryId++, rules.Stone.Good, count, from.Id, -1, carrier.Id) { Tile = site.Tile };
            _deliveries.Add(d);
            from.Outgoing[d.Good] += count;
            carrier.Job = PersonJob.ToPickup;
            carrier.Target = d.Id;
            if (WalkTo(carrier, from.Entrance)) continue;
            CancelDelivery(d, carrier);
            return true;
        }
        return true;
    }

    /// <summary>
    /// Bäraren är framme med stenen. Det som blir över går till nästa ruta som saknar sten, och är beställningen
    /// tillbakatagen tillbaka till ett förråd.
    /// </summary>
    private void DropGravel(Delivery d, Person carrier, TilePoint tile)
    {
        if (carrier.Tile != tile)
        {
            if (!WalkTo(carrier, tile)) Redirect(d, carrier);
            return;
        }
        if (GravelSiteAt(tile) is { } site && site.Owner == carrier.Owner)
            while (d.Count > 0 && site.Stone < Data.Gravel!.Stone.Count)
            {
                site.Stone++;
                d.Count--;
                carrier.CarryingCount--;
            }
        if (d.Count == 0)
        {
            carrier.Carrying = -1;
            _deliveries.Remove(d);
            MakeIdle(carrier);
            return;
        }
        d.Tile = null; // räknas inte själv när nästa ruta letas upp
        var next = NextGravelSite(carrier.Owner, tile);
        d.Tile = next?.Tile ?? tile;
        if (next is null || !WalkTo(carrier, next.Tile)) Redirect(d, carrier);
    }

    // ---- Hantlangaren ----

    /// <summary>Närmaste ruta där all sten ligger framme och som ingen annan är på väg till.</summary>
    private bool FindGravelToLay(Person p)
    {
        GravelSite? best = null;
        int bestDistance = int.MaxValue;
        foreach (var s in _gravelSites)
        {
            if (s.Owner != p.Owner || s.Stone < Data.Gravel!.Stone.Count || Map.PathAt(s.Tile) != PathState.Trodden || TileTaken(s.Tile)) continue;
            int d = Distance(p.Tile, s.Tile);
            if (d < bestDistance && CanReach(p, s.Tile)) (bestDistance, best) = (d, s);
        }
        if (best is null || !WalkTo(p, best.Tile)) return false;
        p.Job = PersonJob.ToGravel;
        p.TargetTile = best.Tile;
        return true;
    }

    private void LayGravel(Person p)
    {
        if (GravelSiteAt(p.TargetTile) is not { } site || site.Owner != p.Owner || p.Tile != site.Tile || site.Stone < Data.Gravel!.Stone.Count)
        {
            MakeIdle(p);
            return;
        }
        if (p.Job == PersonJob.ToGravel)
        {
            p.Job = PersonJob.LayingGravel;
            p.Timer = Data.Gravel.LayTicks;
            return;
        }
        if (--p.Timer > 0) return;
        _gravelSites.Remove(site);
        Map.SetPath(site.Tile, PathState.Gravel);
        MakeIdle(p);
    }

    private void AddGravelToHash(ref StateHasher h)
    {
        h.Add(_gravelSites.Count);
        foreach (var s in _gravelSites) s.AddToHash(ref h);
        if (_crowding is not null) h.AddSparse(_crowding);
        if (_traffic is not null) h.AddSparse(_traffic);
    }
}
