using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Determinism;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Sim;

/// <summary>
/// Lanthandeln slutar köpa när gården har nog, lämnar ved åt de andra husen och kan turas om mellan kaffe och verktyg.
/// I femte speltestet blev all ved kaffe medan köket stod utan, och verktygen glömdes bort. Talen står i data/trade.json.
/// </summary>
public sealed partial class GameState
{
    /// <summary>Så många av varan får ligga på gården innan handlaren slutar köpa, eller noll utan gräns. Det ett uppdrags mål räknar har ingen.</summary>
    public int TradeLimit(byte player, int good)
    {
        int limit = HasWantedGoods(player) && IsWantedGood(good) ? 0 : Data.Trade.EnoughOf(good), each = Data.Trade.PerSoldierOf(good);
        if (limit == 0 || each == 0) return limit;
        // De som sitter ner på rasten: folket under vapen och rekryterna, inte djuren.
        foreach (var p in _people)
            if (p.Owner == player && (p.Role == PersonRole.Recruit || (p.Role == PersonRole.Soldier && p.Unit >= 0 && Data.Units[p.Unit].Recruits > 0))) limit += each;
        return limit;
    }

    /// <summary>Köper handlaren varan, som sitt valda byte eller när han turas om?</summary>
    public bool Buys(Building shop, int good) => shop.TradesInTurn ? System.Array.IndexOf(Data.Trade.Turns, good) >= 0
        : shop.SelectedRecipe >= 0 && shop.Def.Recipes[shop.SelectedRecipe].Out[0].Good == good;

    /// <summary>Så mycket av betalningen lämnar handlaren i förråden, när något annat hus på gården använder den. Annars inget.</summary>
    public int LeftForOthers(Building shop, int good)
    {
        int leave = Data.Trade.LeaveOf(good);
        if (leave == 0 || !shop.Def.IsTrade) return 0;
        foreach (var b in _buildings) if (LeavesFor(shop, b, good)) return leave;
        return 0;
    }

    /// <summary>Är det här ett av husen som handlaren lämnar det sista åt?</summary>
    internal bool LeavesFor(Building shop, Building b, int good) =>
        Data.Trade.LeaveOf(good) > 0 && b.Owner == shop.Owner && b != shop && b.Stage == BuildingStage.Done && !b.IsTaken && !b.Def.IsStorage && !b.Def.IsTrade
            && (b.Def.Worker is null || b.WorkerId >= 0) && b.Uses(good);

    /// <summary>Så mycket till av betalningen får handlaren hämta just nu.</summary>
    private int TradeRoom(Building shop, int good) =>
        LeftForOthers(shop, good) is > 0 and var leave ? IntMath.Max(0, Offered(shop.Owner, good, shop) - leave) : int.MaxValue;

    /// <summary>
    /// Den som turas om väljer sitt nästa byte: varan gården har minst av mot sin gräns, och betalningen som räcker till flest
    /// byten. Det valda bytet får stå kvar så länge det går, annars samlas lite av varje betalning i handeln.
    /// </summary>
    private void ChooseTrade(Building shop)
    {
        if (!shop.TradesInTurn || shop.CurrentRecipe >= 0) return;
        int buy = -1, have = 0;
        foreach (int good in Data.Trade.Turns)
        {
            int now = OnHand(shop.Owner, good);
            if (HasEnoughTraded(shop, good) || BestPay(shop, good).Times < 1) continue;
            if (buy >= 0 && now * Data.Trade.Enough[buy] >= have * Data.Trade.Enough[good]) continue;
            (buy, have) = (good, now);
        }
        if (buy < 0) return;
        if (shop.SelectedRecipe >= 0 && shop.Def.Recipes[shop.SelectedRecipe].Out[0].Good == buy && TimesPaid(shop, shop.SelectedRecipe) >= 1) return;
        shop.TradeNext(BestPay(shop, buy).Recipe);
    }

    private bool HasEnoughTraded(Building shop, int good)
    {
        foreach (var r in shop.Def.Recipes) if (r.Out[0].Good == good) return MoreToMake(shop, r) <= 0;
        return true;
    }

    private (int Recipe, int Times) BestPay(Building shop, int buy)
    {
        var faction = _players[shop.Owner].Faction;
        int best = -1, most = 0;
        for (int r = 0; r < shop.Def.Recipes.Length; r++)
        {
            var recipe = shop.Def.Recipes[r];
            if (recipe.Out[0].Good != buy || !recipe.AllowedFor(faction) || !IsSold(shop.Owner, recipe)) continue;
            int times = TimesPaid(shop, r);
            if (times > most) (most, best) = (times, r);
        }
        return (best, most);
    }

    /// <summary>Så många byten räcker det till: det som är i handeln eller på väg dit, och det han får hämta.</summary>
    internal int TimesPaid(Building shop, int recipe)
    {
        int times = int.MaxValue;
        foreach (var a in shop.Def.Recipes[recipe].In)
        {
            int own = shop.IsBlocked(a.Good) ? 0 : IntMath.Max(0, Offered(shop.Owner, a.Good, shop) - LeftForOthers(shop, a.Good));
            times = IntMath.Min(times, (shop.InputCount(a.Good) + shop.Incoming[a.Good] + own) / a.Count);
        }
        return times;
    }

    private void UpdateTrades()
    {
        if (TickCount % TicksPerSecond != 0) return;
        foreach (var b in _buildings)
            if (b.TradesInTurn && b.Stage == BuildingStage.Done && !b.IsTaken) ChooseTrade(b);
    }
}
