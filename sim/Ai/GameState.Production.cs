using System.Collections.Generic;
using Hallonkriget.Sim.Ai;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Determinism;

namespace Hallonkriget.Sim;

/// <summary>
/// Datorspelarens val av recept och byten. Planens "stock" säger hur mycket av varje vara gården vill
/// ha liggande. Ett hus med flera recept (smedjan, snickarboden, köket, åkern, grisstian, hönshuset,
/// bärplockarstugan) gör det som det är ont om, räknat i andel av målet, bland det som går att göra.
/// Regeln är densamma för alla hus: vad som är viktigt står i datan.
/// </summary>
public sealed partial class GameState
{
    /// <summary>Så ofta väljer datorn om recept.</summary>
    private const int RecipeTicks = 5 * TicksPerSecond;

    /// <summary>Så många procentenheter bättre ska ett annat recept vara innan huset byter.</summary>
    private const int SwitchMargin = 20;

    private void ChooseRecipes(Player player, ComputerPlan plan)
    {
        if ((TickCount + player.Id * 3) % RecipeTicks != 0) return;
        var stock = plan.StockFor(player.Faction);
        // Det husen som redan har valt gör härnäst räknas med, så att alla smedjor inte byter till samma sak.
        var coming = new int[Data.Goods.Count];
        foreach (var b in _buildings)
        {
            if (b.Owner != player.Id || b.Stage != BuildingStage.Done || b.IsTaken || b.Def.IsTrade || b.Def.Recipes.Length == 0) continue;
            int best = -1, bestShare = int.MaxValue, current = int.MaxValue, waiting = -1, waitingShare = 100;
            bool wanted = false, planned = false;
            for (int r = 0; r < b.Def.Recipes.Length; r++)
            {
                var recipe = b.Def.Recipes[r];
                int good = recipe.Out[0].Good;
                if (stock[good] <= 0) continue;
                planned = true;
                int share = (OnHand(player.Id, good) + OutInTheField(player.Id, good) + coming[good]) * 100 / stock[good];
                wanted |= share < 100;
                if (!CanMake(player.Id, b, recipe))
                {
                    if (share < waitingShare) (waitingShare, waiting) = (share, r);
                    continue;
                }
                if (r == b.SelectedRecipe) current = share;
                if (share < bestShare || (share == bestShare && plan.StockOrder[good] < plan.StockOrder[b.Def.Recipes[best].Out[0].Good])) (bestShare, best) = (share, r);
            }
            // Nog av det som går att göra nu, men inte av det andra: då samlar huset material till det. Traktorn behöver fyra järn, och
            // de blir aldrig liggande i förrådet på en gång.
            if (bestShare >= 100 && waiting >= 0) (best, bestShare, current) = (waiting, waitingShare, int.MaxValue);
            // Nog av allt huset kan göra: det som går in spärras, så att materialet går till annat.
            if (planned) Pause(b, !wanted);
            if (best < 0 || b.Def.Recipes.Length == 1) continue;
            if (current == int.MaxValue || bestShare == current || bestShare + SwitchMargin <= current) b.SelectRecipe(best);
            var chosen = b.Def.Recipes[b.SelectedRecipe >= 0 ? b.SelectedRecipe : best].Out[0];
            coming[chosen.Good] += chosen.Count;
        }
    }

    /// <summary>
    /// Maskinerna och de stora djuren som redan är ute. De räknas som om de låg i logen: annars gör verkstan en katapult till
    /// av järnet som skulle bli en ångpiska.
    /// </summary>
    private int OutInTheField(byte player, int good)
    {
        var rules = Data.Combat;
        if (good >= rules.GearEnough.Length || rules.GearEnough[good] == 0 || rules.GearPerRecruit[good]) return 0;
        int n = 0;
        foreach (var u in Data.Units)
            if (u.GroupMax == 1 && System.Array.Exists(u.Gear, a => a.Good == good)) n += UnitCount(player, u.Index);
        return n;
    }

    /// <summary>Spärrar eller öppnar allt som husets recept tar in, som när en spelare klickar på varorna.</summary>
    private static void Pause(Building b, bool pause)
    {
        foreach (var r in b.Def.Recipes)
        foreach (var a in r.In)
            b.SetBlocked(a.Good, pause);
    }

    /// <summary>Finns allt receptet behöver, i huset eller någonstans på gården, och något att hämta ute?</summary>
    private bool CanMake(byte player, Building b, Recipe recipe)
    {
        foreach (var a in recipe.In)
            if (b.InputCount(a.Good) + b.Incoming[a.Good] + Available(player, a.Good) < a.Count) return false;
        return recipe.Gather is not { } g || FindGatherTile(b, g, b.WorkerId) is not null;
    }

    /// <summary>
    /// Varan där den ligger färdig: i förråden, i husen som gör den, och hos dem som använder den utan
    /// att göra något nytt av den (logen, kafferepet, Lillstugan).
    /// </summary>
    private int OnHand(byte player, int good)
    {
        int n = 0;
        foreach (var b in _buildings)
        {
            if (b.Owner != player || b.Stage != BuildingStage.Done || b.IsTaken) continue;
            n += b.OutputCount(good);
            if (b.Def.Barracks || b.Def.Table > 0 || b.Def.School is not null) n += b.InputCount(good) + b.Incoming[good];
        }
        return n;
    }

    // ---- Lanthandeln ----

    /// <summary>
    /// Verktyg när det finns färre än två och inte fler än kaffe. Bensin när gården har en traktor eller
    /// kan göra en och bensinen är på väg att ta slut. Utrustning (cyklarna) när det fattas och gården har råd. Annars
    /// kaffe. Det betalas med det gården har mest av, räknat i hur många byten det räcker till, med veden först när två är lika.
    /// </summary>
    private void Trade(Player player, ComputerPlan plan)
    {
        if ((TickCount + player.Id * 3) % (RecipeTicks / 5 * 2) != 0) return;
        var stock = plan.StockFor(player.Faction);
        int tools = Data.GoodIndex("verktyg"), coffee = Data.GoodIndex("kaffe");
        int haveTools = Available(player.Id, tools), haveCoffee = Available(player.Id, coffee);
        int buy = haveTools < 2 && haveTools <= haveCoffee ? tools : coffee;
        int gear = -1;
        if (buy == coffee && haveCoffee >= 2)
        {
            if (NeededFuel(player, stock) is >= 0 and var fuel) buy = fuel;
            else gear = GearForSale(player, stock);
        }
        foreach (var b in _buildings)
        {
            if (b.Owner != player.Id || !b.Def.IsTrade || b.Stage != BuildingStage.Done || b.CurrentRecipe >= 0) continue;
            var (best, times) = gear >= 0 ? BestTrade(b, gear, stock) : (-1, 0);
            if (times < 1) (best, _) = BestTrade(b, buy, stock);
            if (best >= 0 && best != b.SelectedRecipe) b.SelectRecipe(best);
        }
    }

    /// <summary>Bytet som ger varan och som gården har råd att göra flest gånger, och hur många. Inget byte: -1.</summary>
    private (int Recipe, int Times) BestTrade(Building shop, int buy, int[] stock)
    {
        int best = -1, bestTimes = -1;
        for (int r = 0; r < shop.Def.Recipes.Length; r++)
        {
            var recipe = shop.Def.Recipes[r];
            if (recipe.Out[0].Good != buy) continue;
            int times = int.MaxValue;
            foreach (var a in recipe.In)
            {
                // Det som gården själv vill ha liggande säljs inte, utom det som redan är burit hit.
                int spare = shop.InputCount(a.Good) + shop.Incoming[a.Good] + IntMath.Max(0, Available(shop.Owner, a.Good) - stock[a.Good]);
                times = IntMath.Min(times, spare / a.Count);
            }
            if (times > bestTimes) (bestTimes, best) = (times, r);
        }
        return (best, bestTimes);
    }

    /// <summary>Utrustning som handlaren säljer till lägret och som planen vill ha mer av, när det finns en loge att lämna den i. Annars -1.</summary>
    private int GearForSale(Player player, int[] stock)
    {
        if (NearestOwn(player.Id, b => b.Def.Barracks && b.Stage == BuildingStage.Done && !b.IsTaken) is null) return -1;
        foreach (var u in Data.Units)
        {
            if (!u.AllowedFor(player.Faction) || u.Hero || u.Fixed is not null) continue;
            foreach (var a in u.Gear)
                if (a.Good != u.Fuel?.Good && IsForSale(player.Faction, a.Good) && OnHand(player.Id, a.Good) < stock[a.Good]) return a.Good;
        }
        return -1;
    }

    private bool IsForSale(Faction faction, int good)
    {
        foreach (var d in Data.Buildings)
        {
            if (!d.IsTrade) continue;
            foreach (var r in d.Recipes) if (r.Out[0].Good == good && r.AllowedFor(faction)) return true;
        }
        return false;
    }

    /// <summary>Bränslet till en enhet lägret har eller snart har, om det finns mindre av det än planen vill. Annars -1.</summary>
    private int NeededFuel(Player player, int[] stock)
    {
        foreach (var u in Data.Units)
        {
            if (u.Fuel is not { } fuel || !u.AllowedFor(player.Faction) || OnHand(player.Id, fuel.Good) >= stock[fuel.Good]) continue;
            if (UnitCount(player.Id, u.Index) > 0) return fuel.Good;
            foreach (var a in u.Gear)
                if (a.Good != fuel.Good && OnHand(player.Id, a.Good) > 0) return fuel.Good;
        }
        return -1;
    }
}
