using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Godot;
using Hallonkriget.Game.Net;
using Hallonkriget.Game.View;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.People;
using SimReplay = Hallonkriget.Sim.Replay.Replay;

namespace Hallonkriget.Game;

/// <summary>
/// Provscen för byggnadsvyn: dator mot dator på grannarna, utan gränssnitt. Torpet ligger i väster och
/// Storgården i öster.
///
///     godot --path game res://Scenes/Vyprov.tscn -- --spola=40 --skarmbild=gard.png --vyer=11,24,0.5;82,24,1
///
/// --vyer=x,y,zoom;... är en bild per vy (rutor); med fler än en får filen ett nummer. --karta=slatten, --fro=1,
/// --svarighet=latt|normal|svar, --vanta=90 bildrutor före första bilden, --valj=byggnadsnummer,
/// --scen=bygge|rivning|ras spelar upp ett bygge, en rivning eller ett hus som någon bryter sig igenom vid Torpet (Filmscen.cs), --hastighet=2, --sekunder=20 avslutar efter så lång tid,
/// --steg=12 tar så många bilder av bygget (eller scenen) medan det går, --lutar=sidled|framat|bakat ställer huset i en backe,
/// --stigmatt skriver ut hur stor del av dem som går från stigruta till stigruta som också ritas på den målade stigen.
/// Vyerna visas då lika länge var, och --folj låter i stället kameran glida från den första till den andra. För filmer: kör Godot med --write-movie fil.avi --fixed-fps 30.
/// --strid=16 spelar vidare från --spola tills så många soldater slåss på nära håll och ställer kameran där (--vyer=0,0,1 ger då förskjutningen
/// i rutor och zoomen), --bord=6 likadant tills så många sitter och äter vid samma kafferep, --alla=klara|byggen|tagna ställer upp alla hus i båda lägren (ta --spola=0), --backe=gard ställer tio hus i den brantaste sluttningen, --backe=stugan,vedboden ställer de husen där kartan är som brantast, i sidled, framåt och bakåt, och tar en vy av vart och ett (--visa=klara|byggen|tagna, --zoom=1.4), --lista skriver ut byggnaderna, --dygn=06,12,15r,20.5,23 tar varje vy vid de timmarna, och r är regn (--utan-folk gömmer alla, för tools/lasbarhet.py) (--timme=21.5 låser en, --timme=dag ger samma dagsljus jämt och --regn=1 regnar), --matt=5 mäter bilder per sekund i varje vy i så många sekunder.
/// </summary>
public partial class Vyprov : Node2D
{
    private LocalMatch _match = null!;
    private Camera2D _camera = null!;
    private readonly List<(Vector2 At, float Zoom)> _views = new();
    private string _screenshot = "";
    private string[] _hours = Array.Empty<string>();
    private int _hour;
    private int _wait, _view;
    private bool _nobody;
    private double _measure, _measured, _worst, _slowestTick;
    private int _frames, _slow;
    private double _cpu, _gpu;
    private string _scene = "";
    private double _seconds, _played;
    private bool _glides, _measuresPaths;
    private WorldView _world = null!;
    private long _onTiles, _onPaint;
    private Hammarvakt? _hammers;
    private bool _tellsHammers;
    private int _steps, _stepsSeen;

    private void MeasurePaths()
    {
        var map = _match.State.Map;
        foreach (var v in _world.People)
        {
            var p = v.Person;
            if (!v.Visible || p.Unit >= 0 || !p.IsMoving || !map.IsTrodden(p.From) || !map.IsTrodden(p.Tile)) continue;
            _onTiles++;
            var at = v.Position / WorldView.Tile;
            if (Math.Max(_world.Field.Sample(at, Ground.Path), _world.Field.Sample(at, Ground.Gravel)) > 0.585f) _onPaint++;
        }
    }

    public override void _Ready()
    {
        var args = new Dictionary<string, string>();
        foreach (var arg in OS.GetCmdlineUserArgs())
        {
            var a = arg.TrimStart('-').Split('=', 2);
            args[a[0]] = a.Length > 1 ? a[1] : "";
        }
        Daylight.Read(args);
        if (args.TryGetValue("dygn", out var hours))
        {
            _hours = hours.Split(',');
            ShowHour(0);
        }
        _scene = args.GetValueOrDefault("scen", "");
        _match = Play(args.GetValueOrDefault("karta", "grannarna"), ulong.Parse(args.GetValueOrDefault("fro", "1")), (int)(Number(args.GetValueOrDefault("spola", "40")) * 600),
            args.GetValueOrDefault("svarighet") switch { "latt" => Difficulty.Easy, "svar" => Difficulty.Hard, _ => Difficulty.Normal }, computers: _scene == "",
            fighting: int.Parse(args.GetValueOrDefault("strid", "0")), eating: int.Parse(args.GetValueOrDefault("bord", "0")),
            sight: args.GetValueOrDefault("sikt") == "ser" ? SightRule.Seen : SightRule.All, places: args.ContainsKey("platser"));
        _match.Speed = int.Parse(args.GetValueOrDefault("hastighet", "1"));
        _seconds = Number(args.GetValueOrDefault("sekunder", "0"));
        _steps = int.Parse(args.GetValueOrDefault("steg", "0"));
        _glides = args.ContainsKey("folj");
        if (_scene != "") Filmscen.Prepare(_match, _scene, args);
        if (args.ContainsKey("smasaker"))
            Fidgets.Watch = (doll, motion, at) => GD.Print($"småsak {_match.State.TickCount} {doll.Figure.Name} {motion} {(int)(at.X / WorldView.Tile)},{(int)(at.Y / WorldView.Tile)}");
        if (args.TryGetValue("hoppa", out var skipped)) _match.FastForward((int)(Number(skipped) * GameState.TicksPerSecond));
        if (args.TryGetValue("hammare", out var tells)) (_hammers, _tellsHammers) = (new Hammarvakt(), tells != "tyst");
        if (args.TryGetValue("alla", out var show)) Uppvisning.Fill(_match, show);
        if (args.TryGetValue("backe", out var houses))
            foreach (var b in Uppvisning.OnSlopes(_match, houses, args.GetValueOrDefault("visa", "klara"), int.Parse(args.GetValueOrDefault("agare", "-1"))))
                if (!args.ContainsKey("vyer")) _views.Add((new Vector2(b.Origin.X + b.Def.Width / 2f, b.Origin.Y + b.Def.Height * 0.4f) * WorldView.Tile, Number(args.GetValueOrDefault("zoom", "1.4"))));
        var world = new WorldView();
        AddChild(world);
        world.Attach(_match);
        Audio.GameAudio.Staged = _match;
        if (args.TryGetValue("valj", out var chosen)) world.SetSelected(int.Parse(chosen));
        if (args.ContainsKey("lista")) GD.Print($"står i varandra: {world.Places.Overlaps} par");
        if (args.ContainsKey("lista"))
            foreach (var p in _match.State.People.Where(p => !p.Inside && !p.IsMoving))
                GD.Print($"står: {p.Id} ägare {p.Owner} {p.Role} {p.Profession} ruta {p.Tile.X},{p.Tile.Y} {p.Job} humör {p.Mood}");
        if (args.ContainsKey("lista"))
            foreach (var b in _match.State.Buildings)
                GD.Print($"{b.Id} {b.Def.Id} ägare {b.Owner} ruta {b.Origin.X},{b.Origin.Y} {b.Stage} recept {b.CurrentRecipe} arbete {b.WorkDone}/{b.Def.BuildTicks} tagen {b.IsTaken} skada {b.Damage}");

        foreach (var v in args.GetValueOrDefault("vyer", _views.Count > 0 ? "" : "11,24,0.5").Split(';', StringSplitOptions.RemoveEmptyEntries))
        {
            var n = v.Split(',').Select(Number).ToArray();
            _views.Add((new Vector2(n[0], n[1]) * WorldView.Tile + (args.ContainsKey("strid") ? Battle(_match.State) : args.ContainsKey("bord") ? Table(_match.State) : Vector2.Zero), n[2]));
        }
        (_world, _measuresPaths, _nobody) = (world, args.ContainsKey("stigmatt"), args.ContainsKey("utan-folk"));
        AddChild(_camera = new Camera2D());
        AddPaper();
        Show(0);
        _screenshot = args.GetValueOrDefault("skarmbild", "");
        _wait = int.Parse(args.GetValueOrDefault("vanta", "90"));
        if (args.TryGetValue("matt", out var seconds))
        {
            _measure = Number(seconds);
            DisplayServer.WindowSetVsyncMode(DisplayServer.VSyncMode.Disabled);
        }
    }

    private void ShowHour(int i)
    {
        string hour = _hours[_hour = i];
        Daylight.FixedHour = Number(hour.TrimEnd('r'));
        if (hour.EndsWith('r')) Daylight.FixedRain = 1;
        else if (Daylight.FixedRain == 1 && Array.Exists(_hours, h => h.EndsWith('r'))) Daylight.FixedRain = null;
    }

    private static float Number(string s) => float.Parse(s, CultureInfo.InvariantCulture);

    /// <summary>Spelar matchen och går genom en sparfil, som är det enda sättet att ge LocalMatch två datorer.</summary>
    private static LocalMatch Play(string mapId, ulong seed, int ticks, Difficulty difficulty, bool computers, int fighting, int eating, SightRule sight, bool places)
    {
        var data = GameFiles.LoadData();
        var map = GameFiles.LoadMap(mapId);
        var setup = MatchSetup.OnMap(seed, map, data, new PlayerSetup(Faction.Torpet, computers, null, difficulty), new PlayerSetup(Faction.Storgarden, computers, null, difficulty)) with { Sight = sight, Places = places ? PlaceRule.Places : PlaceRule.None };
        var state = GameState.NewMatch(setup);
        var replay = SimReplay.For(setup);
        while ((state.TickCount < ticks || Fighters(state).Count() < fighting || eating > 0 && !state.Buildings.Any(b => b.Def.Table > 0 && state.SeatsTaken(b) >= eating)) && state.Winner < 0)
        {
            state.Tick(Array.Empty<Command>());
            replay.AfterTick(state);
        }
        GD.Print($"Efter {state.TickCount / 600} minuter: {state.Buildings.Count(b => b.Stage == BuildingStage.Done)} hus, {state.People.Count} personer, vinnare {state.Winner}");
        var path = Path.Combine(OS.GetUserDataDir(), $"vyprov_{OS.GetProcessId()}.sparat");
        File.WriteAllBytes(path, replay.ToBytes());
        var match = LocalMatch.Load(path, data);
        File.Delete(path);
        return match;
    }

    /// <summary>De som har en fiende intill sig.</summary>
    private static IEnumerable<Person> Fighters(GameState state) => state.People.Where(p => p.Unit >= 0 && p.CombatTicks > 0 && p.Foe >= 0
        && state.People.Any(q => q.Id == p.Foe && q.Unit >= 0 && Math.Max(Math.Abs(q.Tile.X - p.Tile.X), Math.Abs(q.Tile.Y - p.Tile.Y)) <= 1));

    /// <summary>Det bord där flest sitter.</summary>
    private static Vector2 Table(GameState state)
    {
        if (state.Buildings.Where(b => b.Def.Table > 0).MaxBy(state.SeatsTaken) is not { } b) return Vector2.Zero;
        GD.Print($"Bordet: {state.SeatsTaken(b)} äter och {state.WaitingForSeat(b)} väntar vid {b.Origin.X},{b.Origin.Y} efter {state.TickCount / 600.0:F2} minuter");
        return new Vector2(b.Origin.X + 1, b.Origin.Y + 1) * WorldView.Tile;
    }

    /// <summary>Var i bilden varje person står: vänster, överkant, bredd och höjd i bildpunkter (för tools/lasbarhet.py).</summary>
    private void ListPeople()
    {
        var view = _world.GetCanvasTransform();
        GD.Print($"BILD {_view}");
        foreach (var p in _world.People)
        {
            var foot = view * Lay.Point(p.Position);
            var size = new Vector2(p.FootWidth, p.Tall) * view.Scale;
            GD.Print(string.Create(CultureInfo.InvariantCulture, $"PERSON {foot.X - size.X / 2:F0} {foot.Y - size.Y:F0} {size.X:F0} {size.Y:F0}"));
        }
    }

    /// <summary>Mitten av den tätaste striden.</summary>
    private static Vector2 Battle(GameState state)
    {
        var at = Fighters(state).Select(p => WorldView.TileCenter(p.Tile)).ToList();
        if (at.Count == 0) return Vector2.Zero;
        var near = at.Select(a => at.Where(b => b.DistanceTo(a) < WorldView.Tile * 5).ToList()).MaxBy(l => l.Count)!;
        var middle = near.Aggregate(Vector2.Zero, (a, b) => a + b / near.Count);
        GD.Print($"Striden: {near.Count} slåss vid {middle.X / WorldView.Tile:F1},{middle.Y / WorldView.Tile:F1} efter {state.TickCount / 600.0:F2} minuter");
        return middle;
    }

    private void Show(int view)
    {
        _view = view;
        _camera.Position = Lay.Point(_views[view].At);
        _camera.Zoom = Vector2.One * _views[view].Zoom;
    }

    private void AddPaper()
    {
        var layer = new CanvasLayer { Layer = 10 };
        AddChild(layer);
        var material = new ShaderMaterial { Shader = Pictures.Shader("papper") };
        material.SetShaderParameter("paper_texture", Pictures.Get("res://art/ui/papper.png"));
        var rect = new ColorRect { Material = material, MouseFilter = Control.MouseFilterEnum.Ignore };
        rect.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        layer.AddChild(rect);
    }

    public override void _Process(double delta)
    {
        var watch = System.Diagnostics.Stopwatch.StartNew();
        _match.Update(delta);
        _slowestTick = Math.Max(_slowestTick, watch.Elapsed.TotalMilliseconds);
        if (_scene != "") Filmscen.Play(_match, _scene, _played, _camera, _world);
        if (_steps > 0 && _screenshot != "" && (_scene.StartsWith("bygge") ? Filmscen.Shot(_played) : (float)(_played / _seconds)) * _steps >= _stepsSeen && --_wait <= 0)
        {
            GetViewport().GetTexture().GetImage().SavePng(_screenshot.Replace(".png", $"_{_stepsSeen:00}.png"));
            if (++_stepsSeen > _steps) GetTree().Quit();
        }
        if (_measuresPaths) MeasurePaths();
        _hammers?.Look(_world, _match.State, _tellsHammers);
        if (_seconds > 0)
        {
            _played += delta;
            if (_glides && _views.Count > 1)
            {
                float t = Mathf.SmoothStep(0, 1, (float)(_played / _seconds));
                _camera.Position = Lay.Point(_views[0].At.Lerp(_views[1].At, t));
                _camera.Zoom = Vector2.One * Mathf.Lerp(_views[0].Zoom, _views[1].Zoom, t);
            }
            else if (_scene == "" && Math.Min(_views.Count - 1, (int)(_played / _seconds * _views.Count)) is var shot && shot != _view) Show(shot);
            if (_played >= _seconds)
            {
                if (_measuresPaths) GD.Print($"På den målade stigen: {100.0 * _onPaint / Math.Max(1, _onTiles):F1} % av {_onTiles} mätningar");
                _hammers?.Report();
                GetTree().Quit();
            }
            return;
        }
        if (_nobody)
            foreach (var p in _world.People) p.Modulate = Colors.Transparent;
        if (--_wait > 0) return;
        if (_measure > 0)
        {
            var screen = GetViewport().GetViewportRid();
            RenderingServer.ViewportSetMeasureRenderTime(screen, true);
            _cpu += RenderingServer.ViewportGetMeasuredRenderTimeCpu(screen);
            _gpu += RenderingServer.ViewportGetMeasuredRenderTimeGpu(screen);
            _measured += delta;
            _worst = Math.Max(_worst, delta);
            _frames++;
            if (delta > 1 / 60.0) _slow++;
            if (_measured < _measure) return;
            GD.Print($"Vy {_view}: {_frames / _measured:F0} bilder/s i snitt, {_slow} av {_frames} över 16,7 ms, sämsta {_worst * 1000:F1} ms, sämsta tick {_slowestTick:F1} ms, {Performance.GetMonitor(Performance.Monitor.RenderTotalDrawCallsInFrame)} ritanrop, ritning på processorn {_cpu / _frames:F2} ms, på grafikkortet {_gpu / _frames:F2} ms");
            (_cpu, _gpu) = (0, 0);
            (_measured, _frames, _worst, _slow, _slowestTick) = (0, 0, 0, 0, 0);
        }
        else if (_screenshot != "")
        {
            string name = _views.Count > 1 ? _screenshot.Replace(".png", $"_{_view}.png") : _screenshot;
            if (_hours.Length > 0) name = name.Replace(".png", $"_kl{_hours[_hour]}.png");
            GetViewport().GetTexture().GetImage().SavePng(name);
            if (_hours.Length > 0 && _hour == 0) ListPeople();
        }
        else return;
        if (_hour + 1 < _hours.Length)
        {
            ShowHour(_hour + 1);
            _wait = 4;
            return;
        }
        if (_hours.Length > 0) ShowHour(0);
        if (_view + 1 >= _views.Count)
        {
            GetTree().Quit();
            return;
        }
        Show(_view + 1);
        _wait = 12;
    }
}
