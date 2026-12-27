using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Godot;
using Hallonkriget.Game.Net;
using Hallonkriget.Game.View;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Map;

namespace Hallonkriget.Game;

/// <summary>
/// Alla hus i alla lägen, ritade av spelet självt, ett i taget: stängt, med dörren på glänt och öppen, medan någon går in, om
/// natten, taget, utan varor och med fulla lager, under bygget och under rivningen. tools/husark.py startar scenen och lägger bilderna i ett ark.
///
///     godot --path game res://Scenes/Husprov.tscn -- --till=mapp --lager=torpet --lagen=stangd,oppen
///
/// --hus=stugan,boden tar bara de husen, --mark=sidled|framat|bakat ställer dem i en backe (plan annars), --lutning=8 är hur många
/// steg den stiger per ruta. Lägena står i Lagen, och kl09, kl12, kl16 och kl20 är huset med sin skugga vid det klockslaget: då syns
/// marken en bit runt om, i lägre förstoring och bara i det första utseendet. Fönstret blir så stort som huset behöver. Tillståndet ändras med reflektion, så matchen är inget värd efteråt.
/// </summary>
public partial class Husprov : Node2D
{
    /// <summary>Så många rutor får vart och ett av husen, och så många världspixlar syns runt fotavtrycket i bilden.</summary>
    private int _wide = 6, _high = 7;
    private float _zoom = 1.5f;
    private bool _shade;
    private const int Air = 40, Above = 124;
    private const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

    private static readonly string[] Lagen = { "stangd", "halv", "oppen", "in", "trosk", "natt", "tagen", "tva", "fullt", "bygge55", "bygge80", "bygge97", "rivning60" };

    private readonly List<Building> _houses = new();
    private LocalMatch _match = null!;
    private WorldView _world = null!;
    private Camera2D _camera = null!;
    private string _to = "", _states = "";
    private int _next = -1, _wait, _frames;
    private long _ms;
    private string _shown = "";
    private int _steep;
    private DoorWalk? _walk;
    private readonly Queue<string> _coming = new();
    private readonly List<Task> _saving = new();

    public override void _Ready()
    {
        var args = new Dictionary<string, string>();
        foreach (var arg in OS.GetCmdlineUserArgs())
        {
            var a = arg.TrimStart('-').Split('=', 2);
            args[a[0]] = a.Length > 1 ? a[1] : "";
        }
        (_to, _states) = (args["till"], args.GetValueOrDefault("lagen", string.Join(',', Lagen)));
        (Daylight.FixedHour, Daylight.FixedRain) = (12, 0);
        GetWindow().ContentScaleMode = Window.ContentScaleModeEnum.Disabled;
        byte owner = (byte)(args.GetValueOrDefault("lager") == "storgarden" ? 1 : 0);
        var data = GameFiles.LoadData();
        _shade = _states.Split(',').Any(IsHour);
        if (_shade) (_wide, _high, _zoom) = (12, 11, 1);
        int across = 126 / _wide;
        var map = MapDef.Parse($$"""{ "id": "husprov", "size": [128, 84], "starts": [[122, 1], [122, 6]], "terrain": [] }""");
        _match = new LocalMatch(data, map, 1958, owner == 0 ? Faction.Torpet : Faction.Storgarden);
        var state = _match.State;
        owner = _match.LocalPlayer;
        string ground = args.GetValueOrDefault("mark", "plan");
        _steep = ground == "plan" ? 0 : int.Parse(args.GetValueOrDefault("lutning", "8"));
        Slope(state.Map, ground);
        var only = args.GetValueOrDefault("hus", "").Split(',', StringSplitOptions.RemoveEmptyEntries);
        foreach (var def in data.Buildings)
        {
            if (def.IsWall || !def.AllowedFor(state.Players[owner].Faction) || only.Length > 0 && !only.Contains(def.Id)) continue;
            string plain = $"{def.Id}_{(state.Players[owner].Faction == Faction.Storgarden ? "storgarden" : "torpet")}";
            int looks = _shade ? 1 : HouseArt.LooksOf(plain);
            for (int look = 0; look < looks; look++)
            {
                int n = _houses.Count;
                Call(state, "AddBuilding", owner, def, new TilePoint((_shade ? 4 : 1) + n % across * _wide, (_shade ? 4 : 3) + n / across * _high));
                var b = state.Buildings[^1];
                Uppvisning.Finish(state, b, 0, data, taken: false);
                _houses.Add(b);
            }
        }
        _houses.Sort((a, b) => (a.Def.Width, a.Id).CompareTo((b.Def.Width, b.Id)));
        AddChild(_world = new WorldView());
        _world.Attach(_match);
        AddChild(_camera = new Camera2D { Zoom = Vector2.One * _zoom });
        GD.Print($"uppställt efter {Time.GetTicksMsec() / 1000} s");
        LookAtNext();
    }

    /// <summary>Marken stiger och sjunker i långa vågor, så att vart och ett av husen står mitt i en jämn backe.</summary>
    private void Slope(GameMap map, string way)
    {
        var heights = new byte[(map.Width + 1) * (map.Height + 1)];
        for (int y = 0; y <= map.Height; y++)
        for (int x = 0; x <= map.Width; x++)
        {
            // Backen hinner bara så långt som ett hus är stort, och faller tillbaka i luften mellan två
            int cx = Math.Min((x + _wide - 1) % _wide, _wide - 2), cy = Math.Min((y + _high - 1) % _high, _high - 2);
            heights[y * (map.Width + 1) + x] = (byte)(60 + _steep * (way switch { "sidled" => cx, "framat" => _high - 2 - cy, "bakat" => cy, _ => 0 }));
        }
        map.SetHeights(heights);
    }

    /// <summary>Husen i tur och ordning, och vart och ett i alla lägen innan kameran går vidare.</summary>
    private void LookAtNext()
    {
        if (++_next >= _houses.Count)
        {
            Task.WaitAll(_saving.ToArray());
            GD.Print($"{_saving.Count} bilder av {_houses.Count} hus, {Time.GetTicksMsec() / 1000} s, {_frames} bildrutor, sparat {_ms} ms");
            GetTree().Quit();
            return;
        }
        var b = _houses[_next];
        var seen = Around(b);
        _camera.Position = seen.GetCenter();
        var size = (Vector2I)(seen.Size * _zoom).Round();
        if (GetWindow().Size != size) GetWindow().Size = size;
        foreach (string state in _states.Split(',')) _coming.Enqueue(state);
        _wait = _next == 0 ? 8 : 4;
    }

    public override void _Process(double delta)
    {
        _frames++;
        if (--_wait > 0 || _next >= _houses.Count) return;
        var b = _houses[_next];
        var view = _world.HouseOf(b.Id)!;
        if (_shown != "")
        {
            // Bilden av läget ritades i förra bildrutan
            var image = GetViewport().GetTexture().GetImage();
            string file = $"{_to}/{view.Art!.Name}_{_shown}.jpg";
            _saving.Add(Task.Run(() => { ulong t = Time.GetTicksMsec(); image.SaveJpg(file, 0.96f); System.Threading.Interlocked.Add(ref _ms, (long)(Time.GetTicksMsec() - t)); }));
            view.Life?.HoldDoor(null);
            _walk?.QueueFree();
            // Flaggan ska vara nere innan nästa läge
            if (_shown == "tagen") Show(b, view, "stangd");
            (_shown, _walk) = ("", null);
        }
        while (_coming.TryDequeue(out var state))
        {
            if (!Show(b, view, state)) continue;
            (_shown, _wait) = (state, _shade ? 3 : 2);
            return;
        }
        LookAtNext();
    }

    private static bool IsHour(string state) => state.StartsWith("kl");

    /// <summary>Ställer huset i läget. Svarar false när det inte har något sådant.</summary>
    private bool Show(Building b, BuildingView view, string state)
    {
        bool builds = state.StartsWith("bygge") || state.StartsWith("rivning");
        if (state is "halv" or "oppen" or "in" or "trosk" && !view.Art!.Parts.Any(p => p.IsDoor) || builds && !view.Art!.HasFrame) return false;
        Set(b, nameof(Building.Stage), !builds ? BuildingStage.Done : state.StartsWith("bygge") ? BuildingStage.Construction : BuildingStage.Demolishing);
        Set(b, nameof(Building.WorkDone), builds ? b.Def.BuildTicks * int.Parse(state[^2..]) / 100 : b.Def.BuildTicks);
        Set(b, nameof(Building.TakenBy), state == "tagen" ? (byte)(1 - b.Owner) : GameMap.NoOwner);
        Stock(b, view, state switch { "fullt" => 5, "tva" => 2, _ => 0 });
        Daylight.FixedHour = state == "natt" ? 22 : IsHour(state) ? int.Parse(state[2..]) : 12;
        // Högarna ses över var tredje gång, och det halvfärdiga ligger kvar en stund efter det förra läget
        view.GetType().GetField("_busyUntil", Any)!.SetValue(view, -1);
        for (int i = 0; i < 3; i++) view.Sync();
        view.Light?.Settle();
        if (state is "in" or "trosk" && view.DoorSill is { } sill)
        {
            _world.Objects.AddChild(_walk = new DoorWalk(view.Art!.IsBigFarm ? "s_barare" : "t_barare", WorldView.TileCenter(b.Entrance), sill.At, sill.Up, view));
            // Tills det är sexton världspixlar kvar till tröskeln, eller tills hen är fyra innanför den
            for (int i = 0; i < 200 && _walk.Left > (state == "in" ? 16 : -4); i++) _walk.Advance(1 / 60f);
        }
        view.Life?.HoldDoor(state switch { "halv" => 0.5f, "oppen" or "in" or "trosk" => 1, _ => 0 });
        // Luckorna hinner slå igen och ställningen resas
        var all = new Rect2(-1e6f, -1e6f, 2e6f, 2e6f);
        for (int i = 0; i < 4; i++) view.Animate(0.6f, all);
        // Den som arbetar och djuren står annars för dörren
        bool folk = state is "natt";
        if (Field(view, "_worker") is Klippdocka worker) worker.Visible = folk;
        foreach (var animal in view.Animals) animal.Visible = folk;
        return true;
    }

    /// <summary>Så många av varje vara huset tar emot och gör, och det som är halvfärdigt i det när det inte är tomt.</summary>
    private void Stock(Building b, BuildingView view, int count)
    {
        var data = _match.Data;
        var ins = b.Def.Recipes.SelectMany(r => r.In).Select(a => a.Good).ToHashSet();
        var outs = b.Def.Recipes.SelectMany(r => r.Out).Select(a => a.Good).ToHashSet();
        foreach (var w in view.Art!.Wares.Where(w => w.Side != "arbete")) (w.Side == "in" ? ins : outs).Add(data.GoodIndex(w.Good));
        var (input, output) = ((int[])Field(b, "_input")!, (int[])Field(b, "_output")!);
        for (int g = 0; g < data.Goods.Count; g++) (input[g], output[g]) = (ins.Contains(g) ? count : 0, outs.Contains(g) ? count : 0);
        var half = view.Art.Wares.FirstOrDefault(w => w.Side == "arbete");
        Set(b, nameof(Building.CurrentRecipe), count > 0 && half is not null ? Array.FindIndex(b.Def.Recipes, r => r.Out.Any(a => data.Goods[a.Good].Id == half.Good)) : -1);
    }

    /// <summary>Det som ska synas av ett hus: fotavtrycket med luft omkring och taket ovanför, och i en backe allt som hamnar högre och lägre.</summary>
    private Rect2 Around(Building b)
    {
        float wide = b.Def.Width * WorldView.Tile, high = b.Def.Height * WorldView.Tile, more = _steep * Relief.StepPixels * b.Def.Height * 0.6f;
        // Skuggan är som längst två och en halv gång husets höjd, och går aldrig nedåt på kartan utom på kvällen
        if (_shade) return new Rect2(Lay.Point(b.Origin.CornerOf(b.Def.Height)) - new Vector2(440, high + 330), new Vector2(wide + 1000, high + 620));
        var middle = Lay.Point(b.Origin.CornerOf(b.Def.Height) + new Vector2(wide / 2, -high / 2));
        return new Rect2(middle.X - wide / 2 - Air, middle.Y - high / 2 - Above - more, wide + 2 * Air, high + Above + Air + 2 * more);
    }

    private static void Set(object target, string property, object value) => target.GetType().GetProperty(property, Any)!.SetValue(target, value);

    private static object? Field(object target, string name) => target.GetType().GetField(name, Any)!.GetValue(target);

    private static object? Call(object target, string method, params object[] args) =>
        target.GetType().GetMethods(Any).First(m => m.Name == method && m.GetParameters().Length == args.Length).Invoke(target, args);
}
