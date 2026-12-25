using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Godot;
using Hallonkriget.Game.Net;
using Hallonkriget.Game.View;
using Hallonkriget.Game.View.Vilt;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Map;
using SimReplay = Hallonkriget.Sim.Replay.Replay;

namespace Hallonkriget.Game;

/// <summary>
/// Provscen för de vilda djuren (game/View/Vilt): dator mot dator, utan gränssnitt.
///
///     godot --headless --path game res://Scenes/Viltprov.tscn -- --karta=slatten --spola=10 --kontroll=20
///     godot --path game res://Scenes/Viltprov.tscn -- --visa=hare --nar=flyr --zoom=1.7 --sekunder=9 --skarmbild=hare.png
///
/// --kontroll=20 spelar så många minuter och kontrollerar i varje tick att djuren står där de kan stå. Sist skrivs hur ofta de var
/// framme, hur nära folk de kom och en summa av alla platser: två körningar ska ge samma summa.
/// --visa=hare|radjur|kraka|svala|groda ställer kameran vid ett sådant djur, och med --nar=flyr (eller flyger, plumsar, spring) spelas matchen
/// till det händer och börjar om --fore=4 sekunder innan, så att filmen får med det. --aker tar bara djur på en åker, --folj=2 låter kameran
/// följa efter (högre är snabbare), --djur=105 väljer vilket och --lugn=6 kräver att det har varit i fred så många sekunder innan. --visa=trampat|hjulspar letar upp spår i stället (--mycket=40 --sen=20). --skarmbild tar en bild i sekunden (--bilder=3 i sekunden).
/// För filmer: kör Godot med --write-movie fil.avi --fixed-fps 30.
/// </summary>
public partial class Viltprov : Node2D
{
    private Dictionary<string, string> _args = new();
    private LocalMatch _match = null!;
    private WorldView _world = null!;
    private Camera2D _camera = null!;
    private int _from, _checked;
    private bool _searching, _shows;
    private string _kind = "", _when = "";
    private double _played, _shot;
    private int _shots, _followed;

    public override void _Ready()
    {
        foreach (var arg in OS.GetCmdlineUserArgs())
        {
            var a = arg.TrimStart('-').Split('=', 2);
            _args[a[0]] = a.Length > 1 ? a[1] : "";
        }
        AddChild(_camera = new Camera2D());
        (_kind, _when) = (_args.GetValueOrDefault("visa", ""), _args.GetValueOrDefault("nar", ""));
        Open();
        _searching = _kind != "";
        Daylight.Read(_args);
        // Letandet ska inte vänta på bilder som ingen ser
        _world.Visible = !_searching;
        if (_kind == "" && !_args.ContainsKey("kontroll")) GetTree().Quit();
    }

    private float Number(string key, float otherwise) => _args.TryGetValue(key, out var s) ? float.Parse(s, CultureInfo.InvariantCulture) : otherwise;

    private void Open()
    {
        _world?.QueueFree();
        var data = GameFiles.LoadData();
        var map = GameFiles.LoadMap(_args.GetValueOrDefault("karta", "grannarna"));
        ulong seed = ulong.Parse(_args.GetValueOrDefault("fro", "1"));
        var setup = MatchSetup.OnMap(seed, map, data, new PlayerSetup(Faction.Torpet, true), new PlayerSetup(Faction.Storgarden, true));
        var state = GameState.NewMatch(setup);
        var replay = new SimReplay(seed, map, setup.Players, data.Fingerprint);
        _from = (int)(Number("spola", 0) * 600);
        while (state.TickCount < _from && state.Winner < 0)
        {
            state.Tick(Array.Empty<Command>());
            replay.AfterTick(state);
        }
        var path = Path.Combine(OS.GetUserDataDir(), $"viltprov_{OS.GetProcessId()}.sparat");
        File.WriteAllBytes(path, replay.ToBytes());
        _match = LocalMatch.Load(path, data);
        File.Delete(path);
        AddChild(_world = new WorldView());
        _world.Attach(_match);
        Audio.GameAudio.Staged = _match;
    }

    public override void _Process(double delta)
    {
        if (_args.ContainsKey("kontroll")) Check();
        else if (_searching) Search();
        else if (_shows) Film(delta);
    }

    // ---- Kontrollen ----

    private sealed class Tally
    {
        public int Ticks, Wrong;
        public float Nearest = float.MaxValue;
        public readonly SortedDictionary<string, int> Doing = new();
        public string Where = "";
    }

    private readonly SortedDictionary<string, Tally> _tallies = new();
    private ulong _sum = 14695981039346656037;

    private void Check()
    {
        int wanted = (int)(Number("kontroll", 10) * 600);
        for (int i = 0; i < (int)Number("klump", 400) && _checked < wanted; i++, _checked++)
        {
            _match.FastForward(1);
            foreach (var a in _world.Wild.Out()) Look(a);
        }
        if (_checked < wanted) return;
        foreach (var (kind, t) in _tallies)
            GD.Print($"{kind,-13} framme {t.Ticks / 10.0 / wanted * 10:F2} i snitt, fel plats {t.Wrong}, närmast folk {t.Nearest:F1} rutor; {string.Join(", ", t.Doing.Select(d => $"{d.Key} {100.0 * d.Value / t.Ticks:F0} %"))}{t.Where}");
        GD.Print($"summa {_sum:x16} efter {wanted} tick");
        GD.Print($"spåren {_world.Traces.Sum():x16}");
        GetTree().Quit();
    }

    private void Look(WildAnimal a)
    {
        if (!_tallies.TryGetValue(a.Figure, out var t)) _tallies[a.Figure] = t = new Tally();
        t.Ticks++;
        t.Doing[a.Doing] = t.Doing.GetValueOrDefault(a.Doing) + 1;
        foreach (int v in new[] { a.Id, (int)a.At.X, (int)a.At.Y, (int)a.Height }) _sum = (_sum ^ (uint)v) * 1099511628211;
        if (a.Height > 0) return;
        var map = _match.State.Map;
        var p = WorldView.TileAt(a.At);
        // Haren och rådjuren får inte vara i vattnet, och grodan bara när den plumsar i
        float water = _world.Field.Sample(a.At / WorldView.Tile, Ground.Water);
        bool frog = a.Figure == "groda";
        bool wrong = !map.Inside(p) || map.OccupantAt(p) != 0 || map.TerrainAt(p) == Terrain.Cliff || (!frog && map.TerrainAt(p) == Terrain.Water) || (water > 0.40f && a.Doing != "plumsar" && a.Doing != "ga");
        if (wrong)
        {
            t.Wrong++;
            if (t.Where.Length < 160) t.Where += $"\n    fel: {a.Doing} {a.At.X / WorldView.Tile:F1},{a.At.Y / WorldView.Tile:F1} vatten {water:F2} hus {(map.Inside(p) ? map.OccupantAt(p) : -1)} tick {_match.State.TickCount}";
        }
        foreach (var person in _match.State.People)
            if (!person.Inside) t.Nearest = Mathf.Min(t.Nearest, WorldView.TileCenter(person.Tile).DistanceTo(a.At) / WorldView.Tile);
    }

    // ---- Filmen ----

    /// <summary>--visa=trampat|hjulspar: spelar tills det finns så mycket spår på ett ställe (--mycket=40), och sedan --sen=20 sekunder till.</summary>
    private void SearchTraces()
    {
        bool wheels = _kind == "hjulspar";
        for (int i = 0; i < 300; i++)
        {
            _match.FastForward(1);
            var (at, much) = _world.Traces.Busiest(wheels);
            bool late = _match.State.TickCount - _from > Number("hogst", 40) * 600;
            if (much < Number("mycket", 40) && !late) continue;
            _match.FastForward((int)(Number("sen", 0) * 10));
            GD.Print($"{_kind} {much:F0} vid {at.X / WorldView.Tile:F1},{at.Y / WorldView.Tile:F1} tick {_match.State.TickCount}");
            _world.Visible = true;
            _camera.Position = Lay.Point(at);
            _camera.Zoom = Vector2.One * Number("zoom", 1);
            (_searching, _shows) = (false, true);
            return;
        }
    }

    private void Search()
    {
        if (_kind is "trampat" or "hjulspar")
        {
            SearchTraces();
            return;
        }
        for (int i = 0; i < 300; i++)
        {
            if (Found() is { } it)
            {
                GD.Print($"{it.Figure} {it.Id} {it.Doing} vid {it.At.X / WorldView.Tile:F1},{it.At.Y / WorldView.Tile:F1} tick {_match.State.TickCount}");
                int tick = _match.State.TickCount, before = _when == "" ? 0 : (int)(Number("fore", 4) * 10);
                var at = it.At;
                Open();
                _match.FastForward(Math.Max(0, tick - before - _match.State.TickCount));
                _world.Visible = true;
                _camera.Position = Lay.Point(at + new Vector2(Number("dx", 0), Number("dy", 0)) * WorldView.Tile) - new Vector2(0, 30);
                _camera.Zoom = Vector2.One * Number("zoom", 1.7f);
                (_searching, _shows, _followed) = (false, true, it.Id);
                return;
            }
            _match.FastForward(1);
            if (_match.State.TickCount - _from <= Number("hogst", 40) * 600) continue;
            GD.Print($"Ingen {_kind} {_when} på {Number("hogst", 40)} minuter");
            GetTree().Quit();
            return;
        }
    }

    /// <summary>När varje djur senast flydde eller flög: --lugn=6 tar bara den som har varit i fred så många sekunder.</summary>
    private readonly Dictionary<int, int> _stirred = new();

    private WildAnimal? Found()
    {
        int now = _match.State.TickCount;
        var it = Wanted(now - (int)(Number("lugn", 0) * 10));
        foreach (var a in _world.Wild.Out())
            if (a.Doing is "flyr" or "flyger" or "lyfter" or "spring" or "plumsar") _stirred[a.Id] = now;
        return it;
    }

    private WildAnimal? Wanted(int since) => _world.Wild.Out().FirstOrDefault(a => a.Figure.StartsWith(_kind) && (_when == "" || a.Doing == _when) && _match.State.TickCount - _from > 50 && _stirred.GetValueOrDefault(a.Id, _from) <= since
        && (!_args.TryGetValue("djur", out var id) || a.Id.ToString() == id)
        && (!_args.ContainsKey("aker") || _match.State.Map.TerrainAt(WorldView.TileAt(a.At)) == Terrain.Field));

    private void Film(double delta)
    {
        _match.Update(delta);
        _played += delta;
        if (_args.ContainsKey("folj") && _world.Wild.Out().FirstOrDefault(a => a.Id == _followed) is { } it)
            _camera.Position = _camera.Position.Lerp(Lay.Point(it.At) - new Vector2(0, 30), 1 - Mathf.Exp(-(float)delta * Number("folj", 2)));
        if (_args.TryGetValue("skarmbild", out var file) && _played >= _shot)
        {
            GetViewport().GetTexture().GetImage().SavePng(file.Replace(".png", $"_{_shots++}.png"));
            _shot += 1.0 / Number("bilder", 1);
        }
        if (_played >= Number("sekunder", 8)) GetTree().Quit();
    }
}
