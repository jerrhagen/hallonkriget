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
/// Arbetet vid husen, ett hus i taget i den riktiga simuleringen: var och en är bemannad, får råvaror så fort de tar slut och blir av
/// med det hen har gjort. tools/arbetsark.py startar scenen och lägger bilderna i ark, en rad per hus.
///
///     godot --path game --fixed-fps 24 res://Scenes/Arbetsprov.tscn -- --till=mapp --lager=torpet --hus=smedjan,vedboden
///
/// --bilder=10 och --var=6 är hur många bilder av vart och ett och hur många bildrutor det är mellan dem. --recept=2 väljer recept, och --plats=1 vilket av husets arbetsställen (WorkPlaces).
/// --lage=arbete, vantar (inga råvaror), tomt (ingen som arbetar) eller taget. --mark=sidled|framat|bakat ställer dem i en backe.
/// --zoom=2.2 och --timme=22 som i spelet. --utseenden tar också varianterna. --sekunder=12 --vy=0.3,0.2 filmar i stället för att ta bilder:
/// kameran står på det första huset, flyttad så många rutor, och nästa hus kommer efter lika lång tid. Med --headless --ljudlista står
/// det i loggen vad som hörs vid vart och ett. --hagar=300 ritar ingenting utan låter så många sekunder gå och räknar djur som är på fel
/// sida om gärdsgården eller står på något. --tjarn=6 ställer så många fiskebodar runt en tjärn med vass, och kameran står på var och en av
/// fiskarna när linan ligger i.
/// Tillståndet ändras med reflektion, så matchen är inget värd efteråt.
/// </summary>
public partial class Arbetsprov : Node2D
{
    private const int Wide = 8, High = 8, Across = 14;
    private const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

    private readonly List<Building> _houses = new();
    private readonly List<Task> _saving = new();
    private LocalMatch _match = null!;
    private WorldView _world = null!;
    private Camera2D _camera = null!;
    private string _to = "", _state = "arbete";
    private int _next = -1, _wait, _taken, _pictures, _every, _recipe;
    private double _seconds, _left, _pens;
    private readonly Dictionary<int, (int Seen, int Out, float Far, int On)> _astray = new();
    private Vector2 _aside;
    private float _zoom;
    private const int MostWait = 2400;
    private bool _pond;
    private int _waited;

    public override void _Ready()
    {
        var args = new Dictionary<string, string>();
        foreach (var arg in OS.GetCmdlineUserArgs())
        {
            var a = arg.TrimStart('-').Split('=', 2);
            args[a[0]] = a.Length > 1 ? a[1] : "";
        }
        Daylight.Read(args);
        if (!args.ContainsKey("timme")) (Daylight.FixedHour, Daylight.FixedRain) = (12, 0);
        GetWindow().ContentScaleMode = Window.ContentScaleModeEnum.Disabled;
        (_to, _state, _zoom) = (args.GetValueOrDefault("till", ""), args.GetValueOrDefault("lage", "arbete"), Number(args.GetValueOrDefault("zoom", "2.2")));
        if (args.TryGetValue("plats", out var bench)) Workman.Only = int.Parse(bench);
        (_pictures, _every, _recipe) = (int.Parse(args.GetValueOrDefault("bilder", "10")), int.Parse(args.GetValueOrDefault("var", "6")), int.Parse(args.GetValueOrDefault("recept", "0")));
        _seconds = Number(args.GetValueOrDefault("sekunder", "0"));
        _pens = Number(args.GetValueOrDefault("hagar", "0"));
        // Utan skärm är fönstret 64 punkter, och då är allt utom bild och tyst
        if (_seconds > 0 && DisplayServer.GetName() == "headless") GetWindow().Size = new Vector2I(1280, 720);
        var aside = args.GetValueOrDefault("vy", "0,0").Split(',').Select(Number).ToArray();
        _aside = new Vector2(aside[0], aside[1]) * WorldView.Tile;

        var data = GameFiles.LoadData();
        int anglers = int.Parse(args.GetValueOrDefault("tjarn", "0"));
        _pond = anglers > 0;
        string water = _pond ? """{ "terrain": "water", "ellipse": [30, 30, 6, 4], "rough": 2 }""" : "";
        var map = MapDef.Parse($$"""{ "id": "arbetsprov", "size": [128, 84], "starts": [[122, 70], [122, 76]], "terrain": [{{water}}] }""");
        _match = new LocalMatch(data, map, 1958, args.GetValueOrDefault("lager") == "storgarden" ? Faction.Storgarden : Faction.Torpet);
        var state = _match.State;
        byte owner = _match.LocalPlayer;
        Slope(state.Map, args.GetValueOrDefault("mark", "plan"));
        var only = args.GetValueOrDefault("hus", "").Split(',', StringSplitOptions.RemoveEmptyEntries);
        string camp = state.Players[owner].Faction == Faction.Storgarden ? "storgarden" : "torpet";
        for (int i = 0; i < anglers; i++) AddAngler(i / (double)anglers);
        foreach (var def in _pond ? Enumerable.Empty<BuildingDef>() : only.Length > 0 ? only.Select(id => data.Buildings.First(d => d.Id == id)) : data.Buildings)
        {
            if (def.IsWall || !def.AllowedFor(state.Players[owner].Faction)) continue;
            int looks = args.ContainsKey("utseenden") ? HouseArt.LooksOf($"{def.Id}_{camp}") : 1;
            for (int look = 0; look < looks; look++)
            {
                int n = _houses.Count;
                Call(state, "AddBuilding", owner, def, new TilePoint(2 + n % Across * Wide, 4 + n / Across * High));
                var b = state.Buildings[^1];
                Uppvisning.Finish(state, b, 0, data, taken: false);
                if (_state == "taget") Set(b, nameof(Building.TakenBy), (byte)(1 - owner));
                if (_state == "tomt") (b.WorkerId, b.HasWorker) = (-1, false);
                if (_recipe < def.Recipes.Length) b.SelectRecipe(_recipe);
                _houses.Add(b);
                Stock(b);
                Begin(b, n * 0.37f % 1);
            }
        }
        AddChild(_world = new WorldView());
        _world.Attach(_match);
        Audio.GameAudio.Staged = _match;
        AddChild(_camera = new Camera2D { Zoom = Vector2.One * _zoom });
        _match.Ticked += () =>
        {
            foreach (var b in _houses) Stock(b);
        };
        LookAtNext();
    }

    /// <summary>En fiskebod vid tjärnen, så många varv runt den, med en fiskare som ska ut. around är 0 rakt till höger och 0,25 nedanför.</summary>
    private void AddAngler(double around)
    {
        var (state, data) = (_match.State, _match.State.Data);
        var way = new Vector2((float)Math.Cos(around * Math.Tau), (float)Math.Sin(around * Math.Tau));
        var spot = new Vector2(30, 30);
        while (state.Map.TerrainAt(new TilePoint((int)spot.X, (int)spot.Y)) == Terrain.Water) spot += way * 0.25f;
        spot += way;
        Call(state, "AddBuilding", _match.LocalPlayer, data.Buildings.First(d => d.Id == "fiskeboden"), new TilePoint((int)spot.X, (int)spot.Y));
        var b = state.Buildings[^1];
        Uppvisning.Finish(state, b, 0, data, taken: false);
        Set(b, nameof(Building.CurrentRecipe), -1);
        _houses.Add(b);
    }

    private static float Number(string s) => float.Parse(s, CultureInfo.InvariantCulture);

    /// <summary>Var och en börjar på sitt eget ställe i omgången.</summary>
    private void Begin(Building b, float done)
    {
        if (b.Def.Recipes.Length == 0) return;
        bool works = _state == "arbete" && b.HasWorker || b.Def.Worker is null && _state == "arbete";
        int recipe = Mathf.Min(_recipe, b.Def.Recipes.Length - 1);
        Set(b, nameof(Building.CurrentRecipe), works ? recipe : -1);
        Set(b, nameof(Building.CycleTicksLeft), works ? Mathf.Max(20, (int)(b.Def.Recipes[recipe].Ticks * (1 - done))) : 0);
    }

    /// <summary>Varor in till nästa omgång, och högst ett par omgångar som ligger färdiga.</summary>
    private void Stock(Building b)
    {
        var input = (int[])typeof(Building).GetField("_input", Any)!.GetValue(b)!;
        var output = (int[])typeof(Building).GetField("_output", Any)!.GetValue(b)!;
        for (int g = 0; g < input.Length && !b.Def.IsStorage; g++)
        {
            var recipe = b.Def.Recipes.Length > 0 ? b.Def.Recipes[Mathf.Min(_recipe, b.Def.Recipes.Length - 1)] : null;
            bool used = _state is "arbete" or "tomt" && (b.Def.Table > 0 || recipe is not null && recipe.In.Any(a => a.Good == g));
            // Traktorn tar fyra järn: med färre står maskinisten och väntar i stället
            int enough = Math.Max(2, recipe?.In.Where(a => a.Good == g).Sum(a => a.Count) ?? 0);
            if (!used) input[g] = 0;
            else while (input[g] < enough && b.PutInput(g)) { }
            if (output[g] > 3) output[g] = 1;
        }
    }

    private void Slope(GameMap map, string way)
    {
        if (way == "plan") return;
        var heights = new byte[(map.Width + 1) * (map.Height + 1)];
        for (int y = 0; y <= map.Height; y++)
        for (int x = 0; x <= map.Width; x++)
        {
            int cx = Math.Min((x + Wide - 1) % Wide, 5), cy = Math.Min((y + High - 2) % High, 6);
            heights[y * (map.Width + 1) + x] = (byte)(60 + 8 * (way switch { "sidled" => cx, "framat" => 6 - cy, "bakat" => cy, _ => 0 }));
        }
        map.SetHeights(heights);
    }

    private void LookAtNext()
    {
        if (++_next >= _houses.Count)
        {
            Task.WaitAll(_saving.ToArray());
            GD.Print($"{_saving.Count} bilder av {_houses.Count} hus");
            GetTree().Quit();
            return;
        }
        var b = _houses[_next];
        float wide = b.Def.Width * WorldView.Tile, high = b.Def.Height * WorldView.Tile;
        // Fotavtrycket och väggen: arbetet är nertill, och taket får klippas
        var seen = new Rect2(-34, -high - (b.Def.Width == 1 ? 40 : 10), wide + 68, high + (b.Def.Width == 1 ? 78 : 48));
        _camera.Position = Lay.Point(b.Origin.CornerOf(b.Def.Height)) + (_seconds > 0 ? new Vector2(wide / 2, -high / 2) : seen.GetCenter()) + _aside;
        if (_seconds <= 0)
        {
            var size = (Vector2I)(seen.Size * _zoom).Round();
            if (GetWindow().Size != size) GetWindow().Size = size;
        }
        (_wait, _taken, _left, _waited) = (_next == 0 ? 30 : 14, 0, _seconds, 0);
        if (_pond) GetWindow().Size = new Vector2I(420, 300);
    }

    /// <summary>Metar fiskaren från den boden just nu? Då ställs kameran på platsen, och det gör den en gång.</summary>
    private bool Fishes(Building b)
    {
        var p = _match.State.People[b.WorkerId];
        if (p.Job != Sim.People.PersonJob.Gathering || p.Timer < 40 || !_world.Shores.TryGetValue((p.TargetTile, _match.State.Players[b.Owner].Faction == Faction.Storgarden), out var spot)) return false;
        _camera.Position = Lay.Point((spot.At + spot.Bob) / 2) + new Vector2(0, -22) + _aside;
        return true;
    }

    public override void _Process(double delta)
    {
        if (_next >= _houses.Count) return;
        _match.Update(delta);
        if (_pens > 0)
        {
            CountAstray(delta);
            return;
        }
        if (_seconds > 0)
        {
            if ((_left -= delta) <= 0) LookAtNext();
            return;
        }
        if (_pond && _taken == 0 && _wait > 3 && !Fishes(_houses[_next]))
        {
            RenderingServer.RenderLoopEnabled = false;
            // Får någon ingen plats vid vattnet går provet vidare
            if (++_waited > MostWait) LookAtNext();
            return;
        }
        // Bara bilderna som sparas ritas, och de två innan. Det går för att klockan är låst med --fixed-fps.
        RenderingServer.RenderLoopEnabled = _wait <= 3;
        if (--_wait > 0) return;
        var image = GetViewport().GetTexture().GetImage();
        string file = $"{_to}/{_world.HouseOf(_houses[_next].Id)!.Art!.Name}_{(_pond ? $"{_next}" : _state)}_{_taken:00}.jpg";
        _saving.Add(Task.Run(() => image.SaveJpg(file, 0.95f)));
        _wait = _every;
        if (++_taken >= _pictures) LookAtNext();
    }

    /// <summary>Husen tar sina steg som om de syntes allihop. Varje djur mäts i varje bildruta, i precis den ställning det har.</summary>
    private void CountAstray(double delta)
    {
        foreach (var b in _houses)
        {
            var view = _world.HouseOf(b.Id)!;
            view.Animate((float)delta, new Rect2(-1e6f, -1e6f, 2e6f, 2e6f));
            var n = _astray.GetValueOrDefault(b.Id);
            foreach (var animal in view.Animals)
            {
                var (far, on) = animal.Astray;
                n = (n.Seen + 1, n.Out + (far > 0.5f ? 1 : 0), Mathf.Max(n.Far, far), n.On + (on ? 1 : 0));
            }
            _astray[b.Id] = n;
        }
        if ((_pens -= delta) > 0) return;
        foreach (var b in _houses)
            if (_astray[b.Id] is { Seen: > 0 } n)
                GD.Print($"{b.Def.Id}: {_world.HouseOf(b.Id)!.Animals.Count} djur, utanför {100f * n.Out / n.Seen:0.0} % (som mest {n.Far:0.0} px), på något {100f * n.On / n.Seen:0.0} %");
        GetTree().Quit();
    }

    private static void Set(object target, string property, object value) => target.GetType().GetProperty(property, Any)!.SetValue(target, value);

    private static object? Call(object target, string method, params object[] args) =>
        target.GetType().GetMethods(Any).First(m => m.Name == method && m.GetParameters().Length == args.Length).Invoke(target, args);
}
