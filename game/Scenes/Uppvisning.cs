using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Hallonkriget.Game.Net;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Game;

/// <summary>
/// Alla hus i båda lägren uppställda på rad, bemannade och med varor, för att granska bilderna i spelet.
/// Bara för Vyprov: tillståndet ändras med reflektion, förbi spelets regler, så matchen är inget värd efteråt.
/// </summary>
internal static class Uppvisning
{
    private const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

    /// <summary>visa: "klara", "byggen" (var och en olika långt gången) eller "tagna".</summary>
    public static void Fill(LocalMatch match, string show)
    {
        var state = match.State;
        for (byte owner = 0; owner < 2; owner++)
        {
            var defs = match.Data.Buildings.Where(d => d.Buildable && d.AllowedFor(state.Players[owner].Faction)).ToList();
            int n = 0;
            foreach (var def in defs.OrderByDescending(d => d.Height))
            {
                if (Free(state, owner, def) is not { } at) continue;
                match.Submit(CommandType.PlaceBuilding, def.Index, at.X, at.Y);
                if (owner == 0) match.Step();
                else Call(state, "AddBuilding", owner, def, at);
                var b = state.Buildings[^1];
                if (b.Def != def || b.Origin != at) continue;
                if (show == "byggen") Build(b, n++, match.Data);
                else Finish(state, b, n++, match.Data, show == "tagna");
            }
        }
    }

    /// <summary>Första lediga platsen med en ruta luft omkring, rad för rad.</summary>
    private static TilePoint? Free(GameState state, byte owner, BuildingDef def)
    {
        int x0 = owner == 0 ? 2 : 50;
        for (int y = 2; y < state.Map.Height - 5; y++)
        for (int x = x0; x < x0 + 42; x++)
        {
            var at = new TilePoint(x, y);
            if (!state.CanPlace(owner, def, at)) continue;
            bool air = true;
            for (int dy = -1; dy <= def.Height + 1 && air; dy++)
            for (int dx = -1; dx <= def.Width + def.FieldWidth && air; dx++)
            {
                var p = new TilePoint(x + dx, y + dy);
                air = !state.Map.Inside(p) || state.Map.OccupantAt(p) == 0;
            }
            if (air) return at;
        }
        return null;
    }

    private static void Build(Building b, int n, GameData data)
    {
        float done = n % 8 / 8f;
        foreach (var c in b.Def.Cost)
            for (int i = 0; i < Math.Ceiling(c.Count * Math.Min(1, done + 0.3f)); i++) b.DeliverMaterial(c.Good);
        Set(b, nameof(Building.WorkDone), (int)(b.Def.BuildTicks * done));
    }

    internal static void Finish(GameState state, Building b, int n, GameData data, bool taken)
    {
        Call(b, "CompleteAtOnce", (object)Array.Empty<GoodAmount>());
        // Ett hus som står färdigt står på jämnad mark, som de som finns när en match börjar.
        Call(state, "LevelAtOnce", b);
        var output = (int[])typeof(Building).GetField("_output", Any)!.GetValue(b)!;
        for (int g = 0; g < data.Goods.Count && !b.Def.IsStorage; g++)
            for (int i = 0; i < 1 + (n + g) % 5; i++) b.PutInput(g);
        foreach (var r in b.Def.Recipes)
            foreach (var a in r.Out) output[a.Good] = 1 + (n + a.Good) % 5;
        if (b.Def.IsWall) Set(b, nameof(Building.Damage), b.Owner * b.Def.Wall / 2);
        if (taken && n % 2 == 0)
        {
            Call(b, "Plunder", (byte)(1 - b.Owner));
            return;
        }
        if (b.Def.Worker is not { } worker) return;
        Call(state, "SpawnProfession", b.Owner, data.Professions[data.ProfessionIndex(worker)], b.Entrance);
        var person = state.People[^1];
        Set(person, nameof(Person.Inside), true);
        Set(person, nameof(Person.Job), PersonJob.AtWork);
        Set(person, nameof(Person.Target), b.Id);
        (b.WorkerId, b.HasWorker) = (person.Id, true);
        if (b.Def.Recipes.Length == 0) return;
        Set(b, nameof(Building.CurrentRecipe), 0);
        Set(b, nameof(Building.CycleTicksLeft), 6000);
    }

    private static void Set(object target, string property, object value) => target.GetType().GetProperty(property, Any)!.SetValue(target, value);

    private static object? Call(object target, string method, params object[] args) =>
        target.GetType().GetMethods(Any).First(m => m.Name == method && m.GetParameters().Length == args.Length).Invoke(target, args);
}
