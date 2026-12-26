using System;
using System.Collections.Generic;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Determinism;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Sim;

/// <summary>
/// Husen som gör utrustning och maskiner slutar när gården har nog av det ("gear_enough" i units.json). Annars gör
/// Uppfinnarverkstan katapulter av allt järn så länge någon tar emot dem. Det ett uppdrags mål räknar har ingen gräns.
/// </summary>
public sealed partial class GameState
{
    /// <summary>
    /// Per spelare och vara med gräns: det som ligger färdigt på gården, bärs eller håller på att göras. Räknas om i början
    /// av varje tick och igen före produktionen, så det behövs inte i Hash().
    /// </summary>
    private int[]? _gear;
    private List<int>? _limited; // varorna som har en gräns
    [Replay.NotSaved] private Func<Building, int, bool>? _hasEnough;

    /// <summary>Har gården nog av det receptet ger, så att huset inte gör mer av det just nu?</summary>
    public bool HasEnough(Building b, int recipe) => MoreToMake(b, b.Def.Recipes[recipe]) <= 0 || IsPassedOver(b, recipe);

    /// <summary>Så många av varan får ligga färdiga på gården innan husen väntar, eller noll när det inte finns någon gräns.</summary>
    public int GearLimit(byte player, int good)
    {
        var rules = Data.Combat;
        if (good >= rules.GearEnough.Length || rules.GearEnough[good] is 0 || (HasWantedGoods(player) && IsWantedGood(good))) return 0;
        int limit = rules.GearEnough[good];
        if (rules.GearPerRecruit[good])
            foreach (var p in _people)
                if (p.Owner == player && p.Role == PersonRole.Recruit) limit++;
        return limit;
    }

    /// <summary>
    /// Enheten som varan bara går till, när gården redan har så många av den som den får ha, eller null. En ko till görs
    /// först när Rosa har gått hem: annars äter hon upp höet åt fåren medan hon väntar.
    /// </summary>
    public UnitDef? OnlyOneFor(byte player, int good) =>
        good < Data.Combat.GearOnlyFor.Length && Data.Combat.GearOnlyFor[good] is >= 0 and var unit && HasMost(player, Data.Units[unit]) ? Data.Units[unit] : null;

    /// <summary>Hur många omgångar till av receptet som får göras.</summary>
    private int MoreToMake(Building b, Recipe recipe)
    {
        byte player = b.Owner;
        int good = recipe.Out[0].Good, limit = GearLimit(player, good);
        if (limit == 0 && b.Def.IsTrade) limit = TradeLimit(player, good);
        if (limit == 0) return int.MaxValue;
        if (OnlyOneFor(player, good) is not null) return 0;
        if (_gear is null) CountGear();
        int missing = limit - _gear![player * Data.Goods.Count + good];
        return missing <= 0 ? 0 : (missing + recipe.Out[0].Count - 1) / recipe.Out[0].Count;
    }

    private void CountGear()
    {
        if (_limited is null)
        {
            _limited = new List<int>();
            for (int g = 0; g < Data.Combat.GearEnough.Length; g++)
                if (Data.Combat.GearEnough[g] > 0 || Data.Trade.EnoughOf(g) > 0) _limited.Add(g);
        }
        _gear ??= new int[_players.Count * Data.Goods.Count];
        Array.Clear(_gear);
        foreach (var b in _buildings)
        {
            if (b.IsTaken || b.Stage != BuildingStage.Done) continue;
            int first = b.Owner * Data.Goods.Count;
            foreach (int g in _limited)
                _gear[first + g] += b.OutputCount(g) + (b.Def.Barracks ? b.InputCount(g) : 0);
            if (b.CurrentRecipe >= 0) NoteGear(b, b.CurrentRecipe);
        }
        foreach (var p in _people)
            if (p.Carrying >= 0) _gear[p.Owner * Data.Goods.Count + p.Carrying] += p.CarryingCount;
    }

    private void NoteGear(Building b, int recipe)
    {
        foreach (var a in b.Def.Recipes[recipe].Out) _gear![b.Owner * Data.Goods.Count + a.Good] += a.Count * b.Times;
    }

    /// <summary>
    /// Hur många till av varan huset har användning för innan gården har nog: det som ska i en katapult till, och inte i
    /// fem. Utan gräns för det huset gör, eller när varan går till annat också, spelar det ingen roll.
    /// </summary>
    private int GearRoom(Building b, int good)
    {
        if (b.Def.Recipes.Length == 0) return int.MaxValue;
        foreach (int g in b.Accepts) if (g == good) return int.MaxValue;
        int wanted = 0;
        for (int r = 0; r < b.Def.Recipes.Length; r++)
        {
            if (!b.TakesTurn(r) || IsPassedOver(b, r)) continue;
            foreach (var a in b.Def.Recipes[r].In)
            {
                if (a.Good != good) continue;
                int more = MoreToMake(b, b.Def.Recipes[r]);
                if (more == int.MaxValue) return int.MaxValue;
                wanted += more * a.Count;
            }
        }
        return IntMath.Max(0, wanted - b.InputCount(good) - b.Incoming[good]);
    }

    // ---- Det logens kö väntar på ----

    /// <summary>
    /// Hoppas receptet över av ett hus som turas om? Det gör utrustning som ingen i logens kö väntar på, medan någon där väntar
    /// på något annat som huset kan göra. I uppdrag 9 blev det sista järnet tio syfingerborgar till, och högaffeln fick vänta.
    /// </summary>
    public bool IsPassedOver(Building b, int recipe)
    {
        if (b.SelectedRecipe >= 0 || b.Def.IsTrade || b.Def.Recipes.Length < 2 || !AnyOrders(b.Owner)) return false;
        int good = b.Def.Recipes[recipe].Out[0].Good;
        if (!Data.IsOnlyGear(good) || IsWaitedFor(b.Owner, good)) return false;
        for (int r = 0; r < b.Def.Recipes.Length; r++)
            if (r != recipe && b.TakesTurn(r) && IsWaitedFor(b.Owner, b.Def.Recipes[r].Out[0].Good)) return true;
        return false;
    }

    private bool AnyOrders(byte player)
    {
        foreach (var b in _buildings) if (b.Owner == player && b.Orders.Count > 0) return true;
        return false;
    }

    /// <summary>Är något beställt i logen som varan fattas till? Det som ligger i logen eller är på väg dit räknas av.</summary>
    private bool IsWaitedFor(byte player, int good)
    {
        foreach (var b in _buildings)
        {
            if (b.Owner != player || b.Orders.Count == 0) continue;
            int wanted = 0;
            foreach (var o in b.Orders)
            {
                var u = Data.Units[o.Unit];
                foreach (var a in u.Gear) if (a.Good == good) wanted += a.Count * u.Squad * o.Count;
            }
            if (wanted > b.InputCount(good) + b.Incoming[good]) return true;
        }
        return false;
    }
}
