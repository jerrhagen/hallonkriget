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

    /// <summary>
    /// Husen med de här namnen där kartan är som brantast, färdiga: vart och ett i en backe som lutar i sidled, en som faller mot
    /// den som tittar och en som faller bort. "gard" ställer i stället tio hus intill varandra i kartans brantaste sluttning. Svarar var de står. visa som i Fill, camp är den som ska äga dem.
    /// </summary>
    public static List<Building> OnSlopes(LocalMatch match, string houses, string show, int camp = -1)
    {
        var (state, map, placed) = (match.State, match.State.Map, new List<Building>());
        if (houses == "gard") return FarmOnSlope(match, show);
        foreach (string id in houses.Split(','))
        {
            var def = match.Data.Buildings.First(d => d.Id == id);
            byte owner = (byte)(def.AllowedFor(state.Players[0].Faction) ? placed.Count % 2 : 1);
            if (camp >= 0) owner = (byte)camp;
            if (!def.AllowedFor(state.Players[owner].Faction)) continue;
            for (int way = 0; way < 3; way++)
            {
                if (Steepest(state, owner, def, way, placed) is not { } spot) continue;
                Call(state, "AddBuilding", owner, def, spot);
                var b = state.Buildings[^1];
                if (show == "byggen") Build(b, placed.Count + 1, match.Data);
                else Finish(state, b, placed.Count, match.Data, show == "tagna");
                placed.Add(b);
                Godot.GD.Print($"i backe: {id} {(way == 0 ? "i sidled" : way == 1 ? "faller framåt" : "faller bakåt")} ruta {spot.X},{spot.Y}");
            }
        }
        return placed;
    }

    /// <summary>Den brantaste platsen för huset, i sidled (0), fallande framåt (1) eller bakåt (2), en bit från de som redan står. near: högst 30 rutor därifrån.</summary>
    internal static TilePoint? Steepest(GameState state, byte owner, BuildingDef def, int way, IReadOnlyList<Building> placed, TilePoint? near = null)
    {
        var map = state.Map;
        TilePoint? best = null;
        int most = 0;
        for (int y = 3; y < map.Height - def.Height - 3; y++)
        for (int x = 3; x < map.Width - def.Width - 3; x++)
        {
            var at = new TilePoint(x, y);
            int H(int cx, int cy) => map.NaturalHeightAt(x + cx, y + cy);
            int aside = Math.Abs(H(0, 0) + H(0, def.Height) - H(def.Width, 0) - H(def.Width, def.Height)), down = H(0, 0) + H(def.Width, 0) - H(0, def.Height) - H(def.Width, def.Height);
            int steep = way switch { 0 => aside - Math.Abs(down), 1 => down - aside, _ => -down - aside };
            if (steep <= most || near is { } n && Math.Abs(n.X - x) + Math.Abs(n.Y - y) > 30) continue;
            if (placed.Any(b => Math.Abs(b.Origin.X - x) < 7 && Math.Abs(b.Origin.Y - y) < 6) || !state.CanPlace(owner, def, at, ignoreBuildable: near is null)) continue;
            (best, most) = (at, steep);
        }
        return best;
    }

    private static readonly string[] Farm = { "stugan", "ladugarden", "boden", "smedjan", "kvarnen", "bagarstugan", "sagboden", "honshuset", "grisstian", "vedboden" };

    private static List<Building> FarmOnSlope(LocalMatch match, string show)
    {
        var (state, map, placed) = (match.State, match.State.Map, new List<Building>());
        const int wide = 20, high = 13;
        int Rough(int x0, int y0)
        {
            int sum = 0, other = 0;
            for (int y = y0; y < y0 + high; y++)
            for (int x = x0; x < x0 + wide; x++)
            {
                if (map.TerrainAt(new TilePoint(x, y)) is not (Terrain.Clearing or Terrain.Meadow) && ++other > 30) return 0;
                sum += Math.Abs(map.NaturalHeightAt(x + 1, y) - map.NaturalHeightAt(x, y)) + Math.Abs(map.NaturalHeightAt(x, y + 1) - map.NaturalHeightAt(x, y));
            }
            return sum;
        }
        var best = (X: 0, Y: 0, Rough: 0);
        for (int y = 3; y < map.Height - high - 3; y++)
        for (int x = 3; x < map.Width - wide - 3; x++)
            if (Rough(x, y) is var r && r > best.Rough) best = (x, y, r);
        Godot.GD.Print($"gård i backe: mitt på ruta {best.X + wide / 2},{best.Y + high / 2}, i snitt {best.Rough / (float)(wide * high):0.0} steg per ruta");
        foreach (string id in Farm)
        {
            var def = match.Data.Buildings.First(d => d.Id == id);
            var spots = from y in Enumerable.Range(best.Y, high - def.Height) from x in Enumerable.Range(best.X, wide - def.Width) select new TilePoint(x, y);
            foreach (var at in spots.OrderBy(p => Math.Abs(p.X - best.X - wide / 2) + Math.Abs(p.Y - best.Y - high / 2)))
            {
                if (placed.Any(b => at.X <= b.Origin.X + b.Def.Width && b.Origin.X <= at.X + def.Width && at.Y <= b.Origin.Y + b.Def.Height + 1 && b.Origin.Y <= at.Y + def.Height + 1) || !state.CanPlace(0, def, at, ignoreBuildable: true)) continue;
                Call(state, "AddBuilding", (byte)0, def, at);
                if (show == "byggen") Build(state.Buildings[^1], placed.Count + 1, match.Data);
                else Finish(state, state.Buildings[^1], placed.Count, match.Data, show == "tagna");
                placed.Add(state.Buildings[^1]);
                break;
            }
        }
        return placed;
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
