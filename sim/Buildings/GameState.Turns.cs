using System;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Determinism;

namespace Hallonkriget.Sim;

/// <summary>
/// Hus som turas om mellan flera recept. Ett recept är med när gården har nytta av det: varan går till ett hus, en
/// enhet eller ett yrke som lägret får och uppdraget har låst upp, eller till något av uppdragets mål. Bland dem går
/// det som någon behöver just nu först.
/// </summary>
public sealed partial class GameState
{
    /// <summary>Färre än så här på gården, och det behövs mer också när ingen har frågat efter varan.</summary>
    private const int EnoughOfAGood = Building.StockLimit;

    [Replay.NotSaved] private Func<Building, int, RecipeNeed>? _needFor;

    /// <summary>Per spelare och slags hus: vilka recept spelaren har nytta av. Uträknat ur lägret, uppdraget och husen.</summary>
    private bool[][]?[]? _usefulRecipes;

    /// <summary>Ett nytt hus kan ge gården nytta av en ny vara, men bara där något är låst: i ett uppdrag.</summary>
    private void SetUsefulRecipes(Building building)
    {
        _usefulRecipes ??= new bool[_players.Count][][];
        byte owner = building.Owner;
        if (Mission is not null || _usefulRecipes[owner] is null) _usefulRecipes[owner] = UsefulRecipes(owner);
        var useful = _usefulRecipes[owner]!;
        if (Mission is null) building.Useful = useful[building.Def.Index];
        else
            foreach (var b in _buildings)
                if (b.Owner == owner) b.Useful = useful[b.Def.Index];
    }

    private bool[][] UsefulRecipes(byte player)
    {
        var faction = _players[player].Faction;
        // Husen lägret kan ha: de som får byggas, och de som stod där från början.
        var inPlay = new bool[Data.Buildings.Count];
        foreach (var d in Data.Buildings) inPlay[d.Index] = d.AllowedFor(faction) && IsUnlocked(player, d);
        foreach (var b in _buildings)
            if (b.Owner == player) inPlay[b.Def.Index] = true;

        var useful = new bool[Data.Goods.Count];
        foreach (var d in Data.Buildings)
        {
            if (!inPlay[d.Index]) continue;
            foreach (var c in d.Cost) useful[c.Good] = true;
            // Maten på bordet, veden i vedtraven och kaffet och verktygen i Lillstugan. Logen bara det som blir något.
            foreach (int g in d.AcceptsFor(faction)) useful[g] |= !d.Barracks || IsGear(player, g);
        }
        for (int g = 0; g < useful.Length; g++) useful[g] |= HasWantedGoods(player) && IsWantedGood(g);

        // Det som går in i något nyttigt är också nyttigt, led för led bakåt.
        bool Makes(BuildingDef d, Recipe r)
        {
            if (!inPlay[d.Index] || !r.AllowedFor(faction) || (d.IsTrade && !IsSold(player, r))) return false;
            foreach (var a in r.Out) if (useful[a.Good]) return true;
            return false;
        }
        for (bool more = true; more;)
        {
            more = false;
            foreach (var d in Data.Buildings)
            foreach (var r in d.Recipes)
            {
                if (!Makes(d, r)) continue;
                foreach (var a in r.In)
                {
                    more |= !useful[a.Good];
                    useful[a.Good] = true;
                }
            }
        }

        var recipes = new bool[Data.Buildings.Count][];
        foreach (var d in Data.Buildings) recipes[d.Index] = Array.ConvertAll(d.Recipes, r => Makes(d, r));
        return recipes;
    }

    /// <summary>Hur bråttom det är med receptet: behövs varan, och finns det som ska i den?</summary>
    private RecipeNeed NeedFor(Building b, int recipe)
    {
        var r = b.Def.Recipes[recipe];
        bool needed = false;
        foreach (var a in r.Out) needed |= IsNeeded(b.Owner, a.Good);
        if (!needed) return RecipeNeed.Enough;
        foreach (var a in r.In)
        {
            int here = b.InputCount(a.Good) + b.Incoming[a.Good];
            if (here >= a.Count) continue;
            // Det som ligger i husets eget utlager bärs inte in igen förrän det har varit i ett förråd.
            if (b.IsBlocked(a.Good) || here + Offered(b.Owner, a.Good, b) < a.Count) return RecipeNeed.NoMaterial;
        }
        return RecipeNeed.Needed;
    }

    /// <summary>Finns det för lite av varan på gården, eller mindre än husen och byggena väntar på?</summary>
    private bool IsNeeded(byte player, int good)
    {
        if (HasWantedGoods(player) && IsWantedGood(good)) return true;
        if (OnHand(player, good) < EnoughOfAGood) return true;
        int wanted = 0;
        foreach (var b in _buildings)
        {
            if (b.Owner != player || b.IsTaken) continue;
            if (b.Stage == BuildingStage.Construction || (b.Stage == BuildingStage.Done && !b.Def.IsStorage
                && (b.Def.Worker is null || b.WorkerId >= 0) && b.Uses(good))) wanted += IntMath.Max(0, Wanted(b, good));
        }
        return wanted > Offered(player, good, null);
    }

    /// <summary>Det bärarna kan hämta av varan någonstans på gården, utom i huset except.</summary>
    internal int Offered(byte player, int good, Building? except)
    {
        int n = 0;
        foreach (var b in _buildings)
            if (b.Owner == player && b != except && !b.IsTaken) n += Available(b, good);
        return n;
    }
}
