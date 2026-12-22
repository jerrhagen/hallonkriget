using System;
using System.Collections.Generic;
using System.Linq;
using Hallonkriget.Game.Net;
using Hallonkriget.Net;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.Military;

namespace Hallonkriget.Game.Ui;

/// <summary>
/// Kommandona som är givna men inte körda. Under spel är det några tiondels sekunder, i paus tills spelet går
/// igen. Sidorna och kartan frågar här i stället för tillståndet, så att ett klick i paus syns direkt.
/// Bara gränssnittets bild av det: kärnan avgör vad som blir av när ticket körs.
/// </summary>
public sealed class Waiting
{
    /// <summary>Until: när tickräknaren har kommit så långt har kommandot körts.</summary>
    private readonly record struct Given(CommandType Type, int A, int B, int C, int Until);

    private readonly List<Given> _given = new();
    private IMatch? _match;

    public void Attach(IMatch match)
    {
        if (_match is not null) _match.Ticked -= OnTick;
        _match = match;
        _given.Clear();
        match.Ticked += OnTick;
    }

    private void OnTick() => _given.RemoveAll(g => State.TickCount >= g.Until);

    /// <summary>I en egen match körs kommandot i nästa tick, mot andra i första ticket två steg senare.</summary>
    public void Add(CommandType type, int a, int b, int c)
    {
        int now = State.TickCount;
        int runs = _match!.IsNetwork ? (now / Lockstep.TicksPerStep + Lockstep.Delay) * Lockstep.TicksPerStep : now;
        _given.Add(new Given(type, a, b, c, runs + 1));
    }

    private GameState State => _match!.State;

    private IEnumerable<Given> Of(CommandType type) => _given.Where(g => g.Type == type);

    // ---- På kartan ----

    public IEnumerable<(BuildingDef Def, TilePoint Origin)> Houses =>
        Of(CommandType.PlaceBuilding).Select(g => (State.Data.Buildings[g.A], new TilePoint(g.B, g.C)));

    public IEnumerable<TilePoint> Paths => Of(CommandType.PlanPath).Select(g => new TilePoint(g.A, g.B));

    public IEnumerable<TilePoint> Traps => Of(CommandType.PlaceTrap).Select(g => new TilePoint(g.A, g.B));

    /// <summary>Rutorna som ett väntande hus tar: huset, dörren och åkern.</summary>
    private static IEnumerable<TilePoint> TilesOf(BuildingDef def, TilePoint origin, bool door)
    {
        for (int y = 0; y < def.Height; y++)
        for (int x = 0; x < def.Width; x++) yield return new TilePoint(origin.X + x, origin.Y + y);
        foreach (var p in Building.FieldTiles(def, origin)) yield return p;
        if (door && !def.IsWall) yield return Building.EntranceFor(def, origin);
    }

    /// <summary>Är platsen fri från det som redan är på väg att byggas?</summary>
    public bool HasRoom(BuildingDef def, TilePoint origin)
    {
        if (_given.Count == 0) return true;
        var mine = TilesOf(def, origin, door: false).ToHashSet();
        var door = Building.EntranceFor(def, origin);
        foreach (var (other, at) in Houses)
        {
            if (TilesOf(other, at, door: true).Any(mine.Contains)) return false;
            if (!def.IsWall && TilesOf(other, at, door: false).Contains(door)) return false;
        }
        return true;
    }

    public bool IsUnderHouse(TilePoint p) => _given.Count > 0 && Houses.Any(h => TilesOf(h.Def, h.Origin, door: false).Contains(p));

    // ---- I husen ----

    public int Recipe(Building b)
    {
        int recipe = b.SelectedRecipe;
        foreach (var g in Of(CommandType.SelectRecipe))
            if (g.A == b.Id) recipe = g.B;
        return recipe;
    }

    public bool IsBlocked(Building b, int good)
    {
        bool blocked = b.IsBlocked(good);
        foreach (var g in Of(CommandType.BlockGood))
            if (g.A == b.Id && g.B == good) blocked = g.C != 0;
        return blocked;
    }

    /// <summary>Lillstugans kö med det som är beställt och borttaget.</summary>
    public IReadOnlyList<ProfessionDef> Queue(Building b)
    {
        if (!_given.Any(g => g.Type is CommandType.Train or CommandType.CancelTraining && g.A == b.Id)) return b.TrainingQueue;
        var queue = b.TrainingQueue.ToList();
        foreach (var g in _given)
        {
            if (g.A != b.Id) continue;
            if (g.Type == CommandType.Train && queue.Count < b.Def.School!.QueueLimit) queue.Add(State.Data.Professions[g.B]);
            // Den som redan lärs upp står först och går inte att ta bort.
            if (g.Type == CommandType.CancelTraining && queue.Count > (b.Training >= 0 ? 1 : 0)) queue.RemoveAt(queue.Count - 1);
        }
        return queue;
    }

    private IEnumerable<UnitDef> Equipping(Building b) => Of(CommandType.Equip).Where(g => g.A == b.Id).Select(g => State.Data.Units[g.B]);

    /// <summary>Rekryterna i logen som inte redan är beställda till en enhet.</summary>
    public int Recruits(Building b) => State.RecruitsIn(b).Count - Equipping(b).Sum(u => u.Recruits);

    /// <summary>Varan i logen som inte redan är beställd till en enhet.</summary>
    public int Gear(Building b, int good) => b.InputCount(good) - Equipping(b).Sum(u => u.Gear.Where(a => a.Good == good).Sum(a => a.Count * u.Squad));

    public bool CanEquip(Building b, UnitDef unit) =>
        Recruits(b) >= unit.Recruits && unit.Gear.All(a => Gear(b, a.Good) >= a.Count * unit.Squad);

    // ---- I armén ----

    public int Columns(Group g)
    {
        int columns = g.Columns;
        foreach (var c in Of(CommandType.SetFormation))
            if (c.A == g.Id) columns = c.B;
        return columns;
    }

    public int Facing(Group g)
    {
        int facing = g.Facing;
        foreach (var c in Of(CommandType.TurnGroup))
            if (c.A == g.Id) facing = c.B;
        return facing;
    }

    /// <summary>Ordern gruppen har, eller den den nyss fick.</summary>
    public GroupOrder Order(Group g)
    {
        var order = g.Order;
        foreach (var c in _given)
        {
            if (c.A != g.Id) continue;
            order = c.Type switch
            {
                CommandType.MoveGroup => GroupOrder.Move,
                CommandType.AttackGroup => GroupOrder.AttackGroup,
                CommandType.AttackBuilding => GroupOrder.AttackBuilding,
                CommandType.HaltGroup => GroupOrder.Idle,
                _ => order,
            };
        }
        return order;
    }

    /// <summary>Väntar gruppen på att delas, eller på att gå in i en annan?</summary>
    public bool IsSplitting(Group g) => Of(CommandType.SplitGroup).Any(c => c.A == g.Id);
    public bool IsMerging(Group g) => Of(CommandType.MergeGroups).Any(c => c.A == g.Id || c.B == g.Id);

    public bool Any => _given.Count > 0;
}
