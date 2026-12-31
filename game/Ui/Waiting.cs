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
using Hallonkriget.Sim.People;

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
        Forget();
        match.Ticked += OnTick;
    }

    private void OnTick()
    {
        if (_given.RemoveAll(g => State.TickCount >= g.Until) > 0) Forget();
    }

    /// <summary>I en egen match körs kommandot i nästa tick, mot andra när försprånget har gått.</summary>
    public void Add(CommandType type, int a, int b, int c)
    {
        int runs = _match is NetMatch { Session.Game: { } game } ? game.NextCommandTick : State.TickCount;
        _given.Add(new Given(type, a, b, c, runs + 1));
        Forget();
    }

    private GameState State => _match!.State;

    /// <summary>
    /// Rutorna som väntar, uträknade en gång för varje nytt kommando: kartan och pekaren frågar efter dem många gånger i varje
    /// bildruta, och en lång väg i paus är hundra rutor. En ny mängd varje gång, så att den som har den gamla ser att något har ändrats.
    /// </summary>
    private HashSet<TilePoint>? _paths, _removed, _gravel;

    private List<(BuildingDef Def, TilePoint Origin)>? _houses, _walls;
    private List<Building>? _razed;

    private void Forget()
    {
        _paths = _removed = _gravel = null;
        (_houses, _walls, _razed) = (null, null, null);
    }

    private IEnumerable<Given> Of(CommandType type) => _given.Where(g => g.Type == type);

    // ---- På kartan ----

    /// <summary>Husen och murarna som är givna, i den ordning de gavs.</summary>
    public IReadOnlyList<(BuildingDef Def, TilePoint Origin)> Houses =>
        _houses ??= Of(CommandType.PlaceBuilding).Select(g => (State.Data.Buildings[g.A], new TilePoint(g.B, g.C))).ToList();

    /// <summary>Bara gärdsgårdarna och staketen av dem.</summary>
    public IReadOnlyCollection<(BuildingDef Def, TilePoint Origin)> Walls => _walls ??= Houses.Where(h => h.Def.IsWall).ToList();

    /// <summary>De egna husen och murarna som ska rivas.</summary>
    public IReadOnlyCollection<Building> Razed => _razed ??= Of(CommandType.Demolish).Select(g => State.Buildings[g.A]).Distinct().ToList();

    /// <summary>Stigrutor som är planerade och inte borttagna igen.</summary>
    public IReadOnlyCollection<TilePoint> Paths => _paths ??= PathsLeft(CommandType.PlanPath);

    /// <summary>Stigrutor på kartan som ska bort.</summary>
    public IReadOnlyCollection<TilePoint> RemovedPaths => _removed ??= PathsLeft(CommandType.RemovePath);

    /// <summary>Stigrutor som ska grusas.</summary>
    public IReadOnlyCollection<TilePoint> Gravel => _gravel ??= Of(CommandType.PlanGravel).Select(g => new TilePoint(g.A, g.B)).ToHashSet();

    /// <summary>Rutorna där det sista som sades om stigen var det här kommandot.</summary>
    private HashSet<TilePoint> PathsLeft(CommandType wanted)
    {
        // Bakifrån, så att det sista om varje ruta kommer först. De ligger i den ordning de sades.
        var (seen, tiles) = (new HashSet<TilePoint>(), new List<TilePoint>());
        for (int i = _given.Count - 1; i >= 0; i--)
            if (_given[i] is { Type: CommandType.PlanPath or CommandType.RemovePath } g && seen.Add(new TilePoint(g.A, g.B)) && g.Type == wanted) tiles.Add(new TilePoint(g.A, g.B));
        tiles.Reverse();
        return tiles.ToHashSet();
    }

    public bool IsDemolishing(Building b) => b.Stage == BuildingStage.Demolishing || Of(CommandType.Demolish).Any(g => g.A == b.Id);

    /// <summary>Har spelaren tryckt på den knappen, utan att det har hänt än?</summary>
    public bool IsUsing(HeroTricks.Slot slot) => slot.IsPocket ? Of(CommandType.UsePocket).Any() : Of(CommandType.UseAbility).Any(g => g.A == slot.Index);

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

    /// <summary>Turas handlaren om, när det som är klickat har hunnit fram?</summary>
    public bool TradesInTurn(Building b)
    {
        bool turns = b.TradesInTurn;
        foreach (var g in Of(CommandType.SelectRecipe))
            if (g.A == b.Id) turns = g.B == Building.InTurn;
        return turns;
    }

    public bool IsBlocked(Building b, int good)
    {
        bool blocked = b.IsBlocked(good);
        foreach (var g in Of(CommandType.BlockGood))
            if (g.A == b.Id && g.B == good) blocked = g.C != 0;
        return blocked;
    }

    /// <summary>
    /// Spärrad från början, tills den första som skjuter den kommer till logen (katapultens ved). Den släpper av sig själv,
    /// så det är ingen spärr att visa.
    /// </summary>
    public bool OpensByItself(Building b, int good) => b.Def.Barracks && IsLockedFromStart(b, good);

    /// <summary>Spärrad från början, och ingen har rört låset: då vet spelaren inte varför (kaffet på kafferepet).</summary>
    public bool IsLockedFromStart(Building b, int good) =>
        b.Def.Blocked.Contains(good) && b.IsBlocked(good) && !b.IsLockChosen(good) && !Of(CommandType.BlockGood).Any(g => g.A == b.Id && g.B == good);

    /// <summary>Förrådet lämnar inte ut varan.</summary>
    public bool IsHeld(Building b, int good)
    {
        bool held = b.IsHeld(good);
        foreach (var g in Of(CommandType.HoldGood))
            if (g.A == b.Id && g.B == good) held = g.C != 0;
        return held;
    }

    public Priority PriorityOf(Building b)
    {
        var priority = b.Priority;
        foreach (var g in Of(CommandType.SetPriority))
            if (g.A == b.Id) priority = (Priority)g.B;
        return priority;
    }

    /// <summary>Har spelaren valt prioriteten, eller är det husets egen?</summary>
    public bool IsPriorityChosen(Building b) => b.IsPriorityChosen || Of(CommandType.SetPriority).Any(g => g.A == b.Id);

    /// <summary>Så mycket av varan är på väg att lastas till en lagkamrat.</summary>
    public int Sending(int good) => Of(CommandType.SendGoods).Where(g => g.B == good).Sum(g => g.C);

    /// <summary>Rutan gruppen har fått order att gå till, också i paus, eller null när den gör något annat.</summary>
    public TilePoint? GoesTo(Group g)
    {
        TilePoint? to = g.Order == GroupOrder.Move ? g.Anchor : null;
        foreach (var c in _given)
        {
            if (c.A != g.Id) continue;
            if (c.Type == CommandType.MoveGroup) to = new TilePoint(c.B, c.C);
            else if (c.Type is CommandType.HaltGroup or CommandType.AttackGroup or CommandType.AttackBuilding) to = null;
        }
        return to;
    }

    /// <summary>Pågår en matning som går att ångra? Det sista spelaren tryckte gäller, också i paus.</summary>
    public bool IsBeingFed(Group g)
    {
        bool fed = State.IsBeingFed(g.Owner, g.Id);
        foreach (var c in _given)
        {
            if (c.A != g.Id) continue;
            if (c.Type == CommandType.FeedGroup) fed = true;
            else if (c.Type == CommandType.CancelFeeding) fed = false;
        }
        return fed;
    }

    public bool IsStorming(Group g) => Of(CommandType.StormGroup).Any(c => c.A == g.Id);

    public bool IsRetreating(Group g) => Of(CommandType.RetreatGroup).Any(c => c.A == g.Id);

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
            if (g.Type != CommandType.CancelTraining) continue;
            int place = g.B == 0 ? queue.Count - 1 : g.B - 1;
            if (place >= (b.Training >= 0 ? 1 : 0) && place < queue.Count) queue.RemoveAt(place);
        }
        return queue;
    }

    /// <summary>Logens kö med det som är beställt och borttaget.</summary>
    public IReadOnlyList<UnitOrder> Orders(Building b)
    {
        if (!_given.Any(g => g.Type == CommandType.OrderUnits && g.A == b.Id)) return b.Orders;
        var orders = b.Orders.ToList();
        foreach (var g in Of(CommandType.OrderUnits))
        {
            if (g.A != b.Id) continue;
            int i = orders.FindIndex(o => o.Unit == g.B);
            int count = Math.Min(Building.MostOrdered, (i < 0 ? 0 : orders[i].Count) + g.C);
            if (i < 0 && count > 0) orders.Add(new UnitOrder(g.B, count));
            else if (i >= 0 && count > 0) orders[i] = new UnitOrder(g.B, count);
            else if (i >= 0) orders.RemoveAt(i);
        }
        return orders;
    }

    private IEnumerable<UnitDef> Equipping(Building b) => Of(CommandType.Equip).Where(g => g.A == b.Id).Select(g => State.Data.Units[g.B]);

    /// <summary>Rekryterna i logen som inte redan är beställda till en enhet.</summary>
    public int Recruits(Building b) => State.RecruitsIn(b).Count - Equipping(b).Sum(u => u.Recruits);

    /// <summary>
    /// Rekryterna som är någon annanstans, och hur många av dem som gav upp i en strid och vilar hemma. I speltestet stod det
    /// "0 rekryter väntar" i logen när gården hade femton, och ingenting sade var de var.
    /// </summary>
    public (int Away, int Resting) RecruitsAway(Building b)
    {
        int away = 0, resting = 0;
        foreach (var p in State.People)
        {
            if (p.Owner != b.Owner || p.Role != PersonRole.Recruit || p.Job == PersonJob.InBarracks) continue;
            away++;
            if (p.Job is PersonJob.ToHome or PersonJob.Resting) resting++;
        }
        return (away, resting);
    }

    /// <summary>Tick tills den första av dem som gav upp har vilat klart, eller 0 om ingen vilar. Den som är på väg hem har hela vilan kvar.</summary>
    public int BackIn(byte player)
    {
        int first = 0;
        foreach (var p in State.People)
        {
            if (p.Owner != player || p.Role != PersonRole.Recruit || p.Job is not (PersonJob.ToHome or PersonJob.Resting)) continue;
            int left = p.Job == PersonJob.Resting ? p.Timer : State.Data.Mood.RestTicks;
            if (first == 0 || left < first) first = left;
        }
        return first;
    }

    /// <summary>Varan i logen som inte redan är beställd till en enhet.</summary>
    public int Gear(Building b, int good) => b.InputCount(good) - Equipping(b).Sum(u => u.Gear.Where(a => a.Good == good).Sum(a => a.Count * u.Squad));

    public bool CanEquip(Building b, UnitDef unit) =>
        !State.HasMost(b.Owner, unit) && Recruits(b) >= unit.Recruits && unit.Gear.All(a => Gear(b, a.Good) >= a.Count * unit.Squad);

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
