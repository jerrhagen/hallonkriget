using System;
using System.Collections.Generic;
using System.Text.Json;
using Hallonkriget.Sim.Determinism;

namespace Hallonkriget.Sim.Data;

/// <summary>
/// Gården som ett läger börjar med: hela gården i en snabbstartad match (data/snabbstart.json), eller de första husen i en
/// vanlig (data/start.json). People är folket utöver arbetarna, som kommer med husen. Stock är förrådet i startbyggnaden.
/// Är något av dem tomt gäller det som står om startbyggnaden i buildings.json.
/// </summary>
public sealed record QuickStartDef(ProfessionAmount[] People, GoodAmount[] Stock, QuickHouse[] Houses)
{
    internal static QuickStartDef Parse(JsonElement e, string where, Faction side, IReadOnlyList<BuildingDef> buildings,
        IReadOnlyList<ProfessionDef> professions, Func<string, string, int> good, Func<JsonElement, string, string, GoodAmount[]> amounts)
    {
        var people = new List<ProfessionAmount>();
        if (e.TryGetProperty("people", out var folk))
            foreach (var p in folk.EnumerateObject())
        {
            int job = -1;
            foreach (var q in professions) if (q.Id == p.Name) job = q.Index;
            if (job < 0) throw new GameDataException($"{where}: okänt yrke {p.Name}");
            people.Add(new ProfessionAmount(job, p.Value.GetInt32()));
        }

        var houses = new List<QuickHouse>();
        foreach (var h in e.GetProperty("houses").EnumerateArray())
        {
            string id = h.GetProperty("build").GetString() ?? "";
            BuildingDef? def = null;
            foreach (var b in buildings) if (b.Id == id) def = b;
            if (def is null || !def.Buildable || def.IsWall || !def.AllowedFor(side)) throw new GameDataException($"{where}: {id} går inte att bygga");
            int recipe = h.TryGetProperty("recipe", out var r) ? r.GetInt32() : -1;
            if (h.TryGetProperty("buy", out var buy))
            {
                int wanted = good(buy.GetString() ?? "", where), price = good(h.GetProperty("pay").GetString() ?? "", where);
                recipe = Array.FindIndex(def.Recipes, x => x.AllowedFor(side) && x.Out[0].Good == wanted && x.In[0].Good == price);
                if (recipe < 0) throw new GameDataException($"{where}: {id} har inget sådant byte");
            }
            if (recipe >= def.Recipes.Length) throw new GameDataException($"{where}: {id} har inget recept {recipe}");
            houses.Add(new QuickHouse(def.Index, recipe, amounts(h, "stock", where), amounts(h, "in", where)));
        }
        return new QuickStartDef(people.ToArray(), amounts(e, "stock", where), houses.ToArray());
    }

    internal void AddToHash(ref StateHasher h)
    {
        h.Add(People.Length);
        foreach (var p in People)
        {
            h.Add(p.Profession);
            h.Add(p.Count);
        }
        Add(ref h, Stock);
        h.Add(Houses.Length);
        foreach (var b in Houses)
        {
            h.Add(b.Building);
            h.Add(b.Recipe);
            Add(ref h, b.Stock);
            Add(ref h, b.Input);
        }
    }

    private static void Add(ref StateHasher h, GoodAmount[] amounts)
    {
        h.Add(amounts.Length);
        foreach (var a in amounts)
        {
            h.Add(a.Good);
            h.Add(a.Count);
        }
    }
}

/// <summary>Ett färdigt hus i en snabbstartad gård. Recipe är -1 när huset har det som står i buildings.json.</summary>
public sealed record QuickHouse(int Building, int Recipe, GoodAmount[] Stock, GoodAmount[] Input);
