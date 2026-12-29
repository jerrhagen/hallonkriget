using System.Collections.Generic;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Determinism;
using Hallonkriget.Sim.Economy;
using Hallonkriget.Sim.Events;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Sim;

/// <summary>
/// Det som ligger på marken: en skrämd pyssling har tappat det, eller Sixten när han blev jagad. Närmaste lediga bärare
/// går och hämtar det och bär det till sitt eget förråd, vilken gård hen än hör till. Sixten kan också hämta det.
/// </summary>
public sealed partial class GameState
{
    private readonly List<DroppedGood> _dropped = new();
    private int _nextDroppedId;

    public IReadOnlyList<DroppedGood> Dropped => _dropped;

    internal void Drop(TilePoint tile, int good, int count)
    {
        if (good < 0 || count <= 0) return;
        foreach (var d in _dropped)
            if (d.Tile == tile && d.Good == good)
            {
                d.Count += count;
                return;
            }
        _dropped.Add(new DroppedGood(_nextDroppedId++, good, count, tile));
    }

    /// <summary>
    /// Det som ligger där ett hus ställs ut flyttas till dörren. Mitt under ett stort hus kommer ingen åt det, och då låg det
    /// kvar för alltid. En mur har ingen dörr, och det som ligger under den nås från sidan.
    /// </summary>
    private void MoveDroppedFromUnder(Building b)
    {
        if (b.Def.IsWall) return;
        MoveLostThingsFromUnder(b);
        for (int i = _dropped.Count - 1; i >= 0; i--)
        {
            var d = _dropped[i];
            if (!b.Covers(d.Tile)) continue;
            _dropped.RemoveAt(i);
            Drop(b.Entrance, d.Good, d.Count);
        }
    }

    private DroppedGood? FindDropped(int id)
    {
        foreach (var d in _dropped) if (d.Id == id) return d;
        return null;
    }

    private DroppedGood? DroppedNear(TilePoint tile, int radius, int good = -1)
    {
        foreach (var d in _dropped)
            if ((good < 0 || d.Good == good) && Chebyshev(d.Tile, tile) <= radius) return d;
        return null;
    }

    /// <summary>Tar count av det som ligger där.</summary>
    private void TakeDropped(DroppedGood d, int count)
    {
        d.Count -= count;
        if (d.Count <= 0) _dropped.Remove(d);
    }

    private void FetchDropped()
    {
        if (_dropped.Count == 0 || Data.Humor is not { } rules) return;
        foreach (var d in _dropped)
        {
            Person? best = null;
            bool taken = false;
            int bestDistance = rules.Fright.FetchRadius * Pathfinder.Straight + 1;
            foreach (var p in _people)
            {
                if (p.Role != PersonRole.Carrier) continue;
                if (p.Job == PersonJob.ToDropped && p.Target == d.Id) taken = true;
                if (p.Job != PersonJob.Idle || p.IsMoving) continue;
                int away = Distance(p.Tile, d.Tile);
                if (away < bestDistance && CanReach(p, d.Tile) && IsQuietAt(p.Owner, d.Tile, rules) && StoreForDropped(p, d) is not null) (bestDistance, best) = (away, p);
            }
            if (taken || best is null || !WalkTo(best, d.Tile)) continue;
            best.Job = PersonJob.ToDropped;
            best.Target = d.Id;
        }
    }

    /// <summary>Ingen går och hämtar ett vedträ mitt i ett slag, eller hos hunden som just skrämde den som bar det.</summary>
    private bool IsQuietAt(byte owner, TilePoint tile, HumorRules rules)
    {
        foreach (var q in _people)
            if (AreEnemies(owner, q.Owner) && q.Role == PersonRole.Soldier && q.Job == PersonJob.Soldiering && Chebyshev(q.Tile, tile) <= Data.Combat.Sight + 2) return false;
        foreach (var s in _scouts)
            if (s is { IsCat: false, IsOut: true } && AreEnemies(owner, s.Owner) && Chebyshev(s.Tile, tile) <= rules.Scouts.FearRadius + 2) return false;
        return true;
    }

    private Building? StoreForDropped(Person p, DroppedGood d) => FindStorageWithSpace(p.Owner, d.Tile, d.Good, except: -1);

    /// <summary>Framme vid det som ligger där. Har någon annan hunnit före är det inget att göra åt.</summary>
    private void PickUp(Person p)
    {
        if (FindDropped(p.Target) is not { } d || p.Tile != d.Tile || StoreForDropped(p, d) is not { } store)
        {
            MakeIdle(p);
            return;
        }
        int count = IntMath.Min(p.Load, d.Count);
        TakeDropped(d, count);
        var delivery = new Delivery(_nextDeliveryId++, d.Good, count, -1, store.Id, p.Id) { PickedUp = true };
        _deliveries.Add(delivery);
        store.Incoming[d.Good] += count;
        p.Carrying = d.Good;
        p.CarryingCount = count;
        p.Job = PersonJob.ToDropoff;
        p.Target = delivery.Id;
        Emit(new GameEvent(GameEventKind.PickedUp, p.Owner, p.Id, At: p.Tile, Good: d.Good));
        if (!WalkTo(p, store.Entrance)) Redirect(delivery, p);
    }
}
