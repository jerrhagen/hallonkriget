using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Godot;
using Hallonkriget.Game.Net;
using Hallonkriget.Game.View;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Game;

/// <summary>
/// Uppspelade händelser för filmer och granskning, i Vyprov. bygge ställer ut ett hus vid Torpet, och bärarna och
/// hantlangarna bygger det efter spelets regler. ras låter någon bryta sig igenom ett hus. rivning (med --hastighet=2) river ett hus, slår sönder en mur och tar ett hus; där
/// ändras tillståndet med reflektion, som i Uppvisning, så matchen är inget värd efteråt.
/// </summary>
internal static class Filmscen
{
    private const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

    private static int _step;

    /// <summary>
    /// Hur långt in i scenen det är, 0 till 1, för bilderna: hur långt bygget har kommit, med marken. Ska bygget rivas (angra) räknas det
    /// från att någon river det och två sekunder framåt, och före det är det mindre än noll.
    /// </summary>
    public static float Shot(double seconds) => _undo is null ? Progress : _undoneAt < 0 ? -1 : (float)(seconds - _undoneAt) / 2;

    private static float? _undo;
    private static double _undoneAt;

    private static float Progress => _house is not { } b ? 0 : b.Stage != BuildingStage.Construction ? 1 : (b.GroundWorkTotal - b.GroundWork + b.WorkDone) / (float)Math.Max(1, b.GroundWorkTotal + b.Def.BuildTicks);
    private static Building? _house, _taken, _looksAt;
    private static Building[] _walls = Array.Empty<Building>();

    /// <summary>
    /// args för bygget: agare=1 bygger på Storgården, hantlangare=6 är så många där, och virke=bars låter bärarna hämta allt själva,
    /// i omgångar. angra=0.4 river bygget när så stor del är gjord (0: innan någon har börjat). virke=slut är halva virket och sedan inget mer: då tillverkar hantlangarna för hand vid stugan (titta=stugan).
    /// </summary>
    public static void Prepare(LocalMatch match, string scene, IReadOnlyDictionary<string, string> args)
    {
        _step = 0;
        _undo = args.TryGetValue("angra", out var share) ? float.Parse(share, System.Globalization.CultureInfo.InvariantCulture) : null;
        _undoneAt = -1;
        var state = match.State;
        byte owner = byte.Parse(args.GetValueOrDefault("agare", "0"));
        var home = state.Buildings.First(b => b.Owner == owner);
        int way = Array.IndexOf(new[] { "sidled", "framat", "bakat" }, args.GetValueOrDefault("lutar"));
        if (scene.StartsWith("bygge"))
        {
            var def = match.Data.Buildings.First(d => d.Id == (scene.Contains(':') ? scene.Split(':')[1] : "koket"));
            if (!def.Buildable)
            {
                GD.PrintErr($"{def.Id} går inte att bygga");
                ((SceneTree)Engine.GetMainLoop()).Quit(1);
                return;
            }
            var at = way >= 0 && Uppvisning.Steepest(state, owner, def, way, Array.Empty<Building>(), home.Origin) is { } slope ? slope : Near(state, home.Origin, def, 1);
            if (owner == 0) match.Submit(CommandType.PlaceBuilding, def.Index, at.X, at.Y);
            else Call(state, "AddBuilding", owner, def, at);
            match.Step();
            _house = state.Buildings[^1];
            int wanted = int.Parse(args.GetValueOrDefault("hantlangare", "0"));
            var laborers = state.People.Where(p => p.Owner == owner && p.Role == PersonRole.Laborer).ToList();
            for (int i = laborers.Count; i < wanted; i++) Call(state, "SpawnPerson", owner, PersonRole.Laborer, _house.Entrance, "");
            if (wanted > 0) foreach (var p in laborers.Skip(wanted)) Call(state, "RemovePerson", p);
            // Virket ligger framme, så att filmen handlar om bygget och inte om bärarna
            string wood = args.GetValueOrDefault("virke", "framme");
            _looksAt = args.GetValueOrDefault("titta") == "stugan" ? home : _house;
            foreach (var c in def.Cost)
                for (int i = 0; wood != "bars" && i < (wood == "slut" ? (c.Count + 1) / 2 : c.Count); i++) _house.DeliverMaterial(c.Good);
            if (wood == "slut")
                foreach (var b in state.Buildings.Where(b => b.Owner == owner))
                foreach (var c in def.Cost)
                    while (b.TakeOutput(c.Good)) { }
            // Den som ska arbeta där väntar vid tomten
            if (def.Worker is { } worker) Call(state, "SpawnProfession", owner, match.Data.Professions[match.Data.ProfessionIndex(worker)], new TilePoint(_house.Entrance.X + 2, _house.Entrance.Y));
            GD.Print($"{def.Id} på {at}");
            return;
        }
        // Rivningen: ett hus, en bit gärdsgård och ett hus till, på rad
        _house = Ready(match, scene.Contains(':') ? scene.Split(':')[1] : "koket", home.Origin, 2, way);
        _taken = Ready(match, "bagarstugan", home.Origin, 2, way);
        var wall = match.Data.Buildings.First(d => d.Id == "gardsgard");
        var row = Row(state, home.Origin);
        _walls = Enumerable.Range(0, 4).Select(i =>
        {
            Call(state, "AddBuilding", (byte)0, wall, new TilePoint(row.X + i, row.Y));
            var b = state.Buildings[^1];
            Call(b, "CompleteAtOnce", (object)Array.Empty<Sim.Data.GoodAmount>());
            return b;
        }).ToArray();
        GD.Print($"river {_house.Origin}, tar {_taken.Origin}, muren {row}");
    }

    public static void Play(LocalMatch match, string scene, double seconds, Camera2D camera, WorldView world)
    {
        if (_house is null) return;
        if (scene.StartsWith("bygge"))
        {
            camera.Position = Middle(_looksAt!) + (_looksAt == _house ? Vector2.Zero : new Vector2(0, 150));
            if (_undo is { } share && _undoneAt < 0 && seconds > 0.3 && Progress >= share)
            {
                if (_house!.Owner == match.LocalPlayer) match.Submit(CommandType.Demolish, _house.Id);
                else Call(match.State, "Demolish", _house.Owner, _house.Id);
                _undoneAt = seconds;
            }
            if (_undoneAt >= 0) return;
            if (_step > 0 || _house!.Stage != BuildingStage.Done) return;
            _step = 1;
            // Varorna är redan framme, så att arbetet börjar när hen har flyttat in
            foreach (var r in _house.Def.Recipes)
            foreach (var a in r.In)
                for (int i = 0; i < 3 * a.Count; i++) _house.PutInput(a.Good);
            return;
        }
        void At(int step, double when, Action what)
        {
            if (_step != step || seconds < when) return;
            _step++;
            what();
        }
        At(0, 0, () => camera.Position = Middle(_house!));
        if (scene.StartsWith("ras"))
        {
            // Tre slag, och sedan ger huset sig
            for (int i = 0; i < 3; i++) At(1 + i, 1 + i * 0.9, () => world.HouseOf(_house!.Id)?.Shake());
            At(4, 3.7, () => Call(match.State, "Vanish", _house!));
            return;
        }
        At(1, 0.8, () => match.Submit(CommandType.Demolish, _house!.Id));
        At(2, 16.3, () => camera.Position = Lay.Point(WorldView.TileCenter(_walls[1].Origin) + new Vector2(64, 0)));
        for (int i = 0; i < 6; i++)
        {
            int k = i;
            At(3 + i, 16.9 + i * 0.5, () => Hit(match.State, _walls[1 + k / 3], k % 3));
        }
        At(9, 20.6, () => camera.Position = Middle(_taken!));
        At(10, 21.3, () => Call(_taken!, "Plunder", (byte)1));
    }

    private static void Hit(GameState state, Building wall, int blow)
    {
        if (blow < 2) typeof(Building).GetProperty("Damage")!.SetValue(wall, wall.Def.Wall * (1 + blow) / 3 + 1);
        else
        {
            Call(wall, "Ruin");
            state.Map.SetOccupant(wall.Origin, 0);
        }
    }

    private static Vector2 Middle(Building b) => Lay.Point(b.Origin.CornerOf(b.Def.Height) + new Vector2(b.Def.Width * 64, -b.Def.Height * 64)) - new Vector2(0, 10);

    private static Building Ready(LocalMatch match, string id, TilePoint near, int air, int way)
    {
        var def = match.Data.Buildings.First(d => d.Id == id);
        var at = way >= 0 && Uppvisning.Steepest(match.State, 0, def, way, match.State.Buildings, near) is { } slope ? slope : Near(match.State, near, def, air);
        Call(match.State, "AddBuilding", (byte)0, def, at);
        var b = match.State.Buildings[^1];
        Uppvisning.Finish(match.State, b, 3, match.Data, taken: false);
        return b;
    }

    /// <summary>Den lediga plats som ligger närmast near, med luft omkring.</summary>
    private static TilePoint Near(GameState state, TilePoint near, Sim.Data.BuildingDef def, int air) => (
        from y in Enumerable.Range(1, state.Map.Height - def.Height - 2)
        from x in Enumerable.Range(1, state.Map.Width - def.Width - 2)
        let p = new TilePoint(x, y)
        where state.CanPlace(0, def, p) && Free(state, x - air, y - air, x + def.Width + air, y + def.Height + air)
        orderby Math.Abs(x - near.X) + Math.Abs(y - near.Y)
        select p).First();

    private static TilePoint Row(GameState state, TilePoint near) => (
        from y in Enumerable.Range(1, state.Map.Height - 3)
        from x in Enumerable.Range(1, state.Map.Width - 6)
        where Free(state, x - 1, y - 1, x + 5, y + 2)
        orderby Math.Abs(x - near.X) + Math.Abs(y - near.Y)
        select new TilePoint(x, y)).First();

    private static bool Free(GameState state, int x0, int y0, int x1, int y1)
    {
        for (int y = y0; y < y1; y++)
        for (int x = x0; x < x1; x++)
            if (new TilePoint(x, y) is var p && (!state.Map.Inside(p) || state.Map.OccupantAt(p) != 0 || state.Map.TerrainAt(p) != Terrain.Clearing)) return false;
        return true;
    }

    private static object? Call(object target, string method, params object[] args) =>
        target.GetType().GetMethods(Any).First(m => m.Name == method && m.GetParameters().Length == args.Length).Invoke(target, args);
}
