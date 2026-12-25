using System.Collections.Generic;
using System.Globalization;
using System;
using System.IO;
using System.Linq;
using Godot;
using Hallonkriget.Game.Net;
using Hallonkriget.Game.View;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.People;
using SimReplay = Hallonkriget.Sim.Replay.Replay;

namespace Hallonkriget.Game;

/// <summary>
/// Provscen för klippdockorna, utan simulering: alla arbeten på rad, gångarter åt alla håll, djuren,
/// och två grupper som slåss. Körs med
///
///     godot --path game res://Scenes/Figurprov.tscn -- --visa=arbete|gang|djur|strid|hall|varv:sixten
///
/// --visa=match spelar dator mot dator på grannarna (--fro=1), spolar till strax före den första
/// sammandrabbningen med minst --slagna=4 soldater i strid och visar den genom spelets WorldView.
///
/// --skarmbild=fil.png tar en bild och --filma=100 en numrerad bild var tredje bildruta, som i Gard.
/// --zoom=1 och --vanta=30 (bildrutor före bilden).
/// </summary>
public partial class Figurprov : Node2D
{
    private const int Tile = 128;

    private sealed record Actor(Klippdocka Doll, Vector2 Velocity, float StrikeEvery);

    private readonly List<Actor> _actors = new();
    private readonly Dictionary<Actor, float> _timers = new();
    private Node2D _stage = null!;
    private Camera2D _camera = null!;
    private LocalMatch? _match;
    private string? _screenshot;
    private int _wait = 30, _film, _filmed, _counter;
    private float _zoom = 1;

    private static readonly string[] Workers =
    {
        "hantlangare", "skogshuggare", "sagare", "vedhuggare", "stenrojare", "vattenbarare", "bonde", "slatterkarl", "mjolnare", "bagare", "bryggare", "kokerska",
        "honsvakterska", "gasvaktare", "grisskotare", "ladugardspiga", "faraherde", "fiskare", "barplockare", "slaktare", "skrotsamlare", "smed", "snickare", "stickerska",
        "garvare", "handlare", "uppfinnare", "maskinist", "rostare", "vedkastare", "rekryt", "barare",
    };

    public override void _Ready()
    {
        var args = new Dictionary<string, string>();
        foreach (var arg in OS.GetCmdlineUserArgs())
        {
            var a = arg.TrimStart('-').Split('=', 2);
            args[a[0]] = a.Length > 1 ? a[1] : "";
        }
        RenderingServer.SetDefaultClearColor(new Color("a5b46a"));
        _stage = new Node2D { YSortEnabled = true };
        AddChild(_stage);
        float zoom = args.TryGetValue("zoom", out var z) ? float.Parse(z, CultureInfo.InvariantCulture) : 1;
        AddChild(_camera = new Camera2D { AnchorMode = Camera2D.AnchorModeEnum.FixedTopLeft, Zoom = new Vector2(zoom, zoom) });
        if (args.TryGetValue("skarmbild", out var shot)) _screenshot = shot;
        if (args.TryGetValue("filma", out var film)) _film = int.Parse(film);
        if (args.TryGetValue("vanta", out var wait)) _wait = int.Parse(wait);

        if (args.GetValueOrDefault("visa", "").StartsWith("hall") || args.GetValueOrDefault("visa", "").StartsWith("varv")) GetWindow().ContentScaleMode = Window.ContentScaleModeEnum.Disabled;
        float width = GetWindow().Size.X;
        switch (args.GetValueOrDefault("visa", "arbete"))
        {
            case "hall": ShowViews(width); break;
            case var some when some.StartsWith("hall:"):
                _camera.Zoom = Vector2.One;
                ShowClose(some[5..].Split(','), zoom, width);
                break;
            case var some when some.StartsWith("varv:"):
                _camera.Zoom = Vector2.One;
                ShowRounds(some[5..].Split(','), _zoom = zoom, width, args.GetValueOrDefault("gang", ""));
                break;
            case "gang": ShowWalking(); break;
            case "djur": ShowAnimals(); break;
            case "strid": ShowBattle(); break;
            case "match": ShowMatch(int.Parse(args.GetValueOrDefault("fro", "1")), int.Parse(args.GetValueOrDefault("slagna", "4"))); break;
            default: ShowWork(); break;
        }
    }

    private Klippdocka Add(string figure, float x, float y, string? motion = null, Vector2 velocity = default, float strikeEvery = 0, bool left = false)
    {
        var doll = new Klippdocka(figure) { Position = new Vector2(x, y) };
        doll.SetPhase(_actors.Count * 0.37f);
        doll.Face(velocity != default ? velocity : new Vector2(left ? -1 : 1, 0));
        if (velocity != default) doll.Walk();
        else if (motion is not null) doll.Play(motion);
        else doll.Rest();
        _stage.AddChild(doll);
        var actor = new Actor(doll, velocity, strikeEvery);
        _actors.Add(actor);
        _timers[actor] = (_actors.Count * 0.53f) % 2;
        return doll;
    }

    private void ShowWork()
    {
        int i = 0;
        foreach (var prefix in new[] { "t_", "s_" })
            foreach (var w in Workers)
            {
                if (!DollLibrary.Has(prefix + w)) continue;
                Add(prefix + w, 90 + i % 11 * 170, 170 + i / 11 * 180).Work();
                i++;
            }
    }

    private void ShowWalking()
    {
        var goods = new[] { null, "agg", "ved", "sten" };
        var directions = new[] { new Vector2(1, 0), new Vector2(0, 1), new Vector2(0, -1), new Vector2(-1, 0) };
        for (int d = 0; d < 4; d++)
            for (int i = 0; i < 9; i++)
            {
                bool human = i >= 5;
                string figure = human ? new[] { "s_barare", "s_barare_2", "s_ladugardspiga", "s_gubben" }[i - 5]
                    : new[] { "t_barare", "t_barare_2", "t_barare_3", "t_vattenbarare", "t_gubben" }[i];
                Add(figure, 110 + i * 200, 190 + d * 230, velocity: directions[d] * (human ? 102 : 154)).SetGood(i < 4 ? goods[(i + d) % 4] : i == 6 ? "ved" : null);
            }
        // Den som har gett upp, och den som surar
        Add("t_barare", 110, 1090, "ge_upp");
        Add("t_rekryt", 310, 1090, "sur");
        Add("t_rafsbrigaden", 510, 1090, "fika");
        Add("s_rekryt", 800, 1090, "sur");
        Add("s_hogaffelgardet", 1100, 1090, "fika");
        Add("s_barare_3", 1400, 1090, "ge_upp");
    }

    private void ShowAnimals()
    {
        var animals = new[] { "hona", "hona_brun", "honschocktruppen", "gas", "gris", "gris_flackig", "far", "sugga", "ko", "major", "vakthund", "sixten" };
        for (int i = 0; i < animals.Length; i++)
            for (int j = 0; j < 4; j++)
                Add(animals[i], 110 + i % 6 * 310 + j % 2 * 150, 130 + i / 6 * 400 + j / 2 * 180, new[] { "ga", "vila", "ata", "sla" }[j]);
        Add("vedkatapulten", 260, 1080, "ga");
        Add("traktorn", 720, 1080, "ga");
        Add("flaskkavalleriet", 1100, 1080, "galopp");
    }

    /// <summary>Torpet mot Storgården: räfsor och högafflar i mitten, slangbellor, katapult och höns bakom.</summary>
    private void ShowBattle()
    {
        var torp = new Color("c8452f");
        var storgard = new Color("4f77a5");
        for (int row = 0; row < 5; row++)
        {
            float y = 230 + row * 125;
            var a = Add(row % 2 == 0 ? "t_rafsbrigaden" : "t_hogaffelgardet", 850 + row % 2 * 20, y, strikeEvery: 2);
            if (row == 2) a.SetFlag(torp);
            Add(row % 2 == 0 ? "t_hogaffelgardet" : "t_rafsbrigaden", 730, y - 10);
            var b = Add(row % 2 == 1 ? "s_rafsbrigaden" : "s_hogaffelgardet", 985 + row % 2 * 20, y + 8, strikeEvery: 2, left: true);
            if (row == 2) b.SetFlag(storgard);
            Add("t_slangbellepojkarna", 590 - row % 2 * 30, y, strikeEvery: 2.4f);
            Add(row % 2 == 0 ? "s_slangbellepojkarna" : "s_rafsbrigaden", 1140, y, strikeEvery: 2.4f, left: true);
            Add(row % 2 == 0 ? "honschocktruppen" : "honschocktruppen_2", 700 + row * 60, 880 + row % 2 * 40, strikeEvery: 1.6f);
            Add("gas_parad", 1080 + row * 70, 890 + row % 2 * 40, strikeEvery: 1.8f, left: true);
        }
        Add("vedkatapulten", 330, 420, strikeEvery: 3.5f);
        Add("t_gubben", 420, 640, strikeEvery: 3);
        Add("t_kaffedrangen", 300, 760);
        Add("traktorn", 1420, 420, strikeEvery: 3, left: true);
        Add("flaskkavalleriet", 1380, 640, strikeEvery: 2.4f, left: true);
        Add("s_gubben", 1600, 560, strikeEvery: 3, left: true);
        Add("major", 1600, 760, strikeEvery: 2.2f, left: true);
        Add("s_barare", 1760, 700, "ge_upp");
    }

    /// <summary>En riktig match där båda lägren spelas av datorn. Simuleringen är deterministisk, så den går att spela om till strax före slaget.</summary>
    private void ShowMatch(int seed, int fighters)
    {
        var data = GameFiles.LoadData();
        var map = GameFiles.LoadMap("grannarna");
        var setup = MatchSetup.OnMap((ulong)seed, map, data, new PlayerSetup(Faction.Torpet, true, null, Difficulty.Normal), new PlayerSetup(Faction.Storgarden, true, null, Difficulty.Normal));
        var state = GameState.NewMatch(setup);
        var none = Array.Empty<Command>();
        bool Fighting(Person p) => p.Unit >= 0 && p.Foe >= 0 && p.StrikeTimer > 0;
        while (state.Winner < 0 && state.TickCount < 150 * 600)
        {
            state.Tick(none);
            if (state.TickCount % 10 == 0 && Enumerable.Range(0, 2).All(o => state.People.Count(p => p.Owner == o && Fighting(p)) >= fighters)) break;
        }
        var spot = state.People.Where(Fighting).Select(p => WorldView.TileCenter(p.Tile)).DefaultIfEmpty().Aggregate(Vector2.Zero, (a, b) => a + b);
        int count = Math.Max(1, state.People.Count(Fighting));
        GD.Print($"Frö {seed}: strid efter {state.TickCount / 600} minuter vid {spot / count / Tile}, {count} soldater.");

        var replay = new SimReplay((ulong)seed, map, setup.Players, data.Fingerprint);
        var again = GameState.NewMatch(setup);
        while (again.TickCount < state.TickCount - 50)
        {
            again.Tick(none);
            replay.AfterTick(again);
        }
        var path = Path.Combine(OS.GetUserDataDir(), "figurprov.sparat");
        File.WriteAllBytes(path, replay.ToBytes());
        _match = LocalMatch.Load(path, data);
        File.Delete(path);
        var world = new WorldView();
        _stage.AddChild(world);
        world.Attach(_match);
        _camera.AnchorMode = Camera2D.AnchorModeEnum.DragCenter;
        _camera.Position = spot / count;
    }

    public override void _Process(double delta)
    {
        _match?.Update(delta);
        WalkRounds((float)delta, _zoom);
        foreach (var a in _actors)
        {
            // På stället marsch: figurerna går som i spelet men flyttas inte.
            a.Doll.Advance((float)delta, a.Doll.Motion == "ge_upp" ? 50 * (float)delta : a.Velocity != default ? a.Velocity.Length() * (float)delta : 90 * (float)delta);
            if (a.StrikeEvery <= 0) continue;
            _timers[a] -= (float)delta;
            if (_timers[a] > 0) continue;
            _timers[a] = a.StrikeEvery;
            a.Doll.Strike();
        }

        if (_screenshot is null || --_wait > 0) return;
        if (_film > 0)
        {
            if (_counter++ % 3 != 0) return;
            GetViewport().GetTexture().GetImage().SavePng(_screenshot.Replace(".png", $"_{_filmed++:D3}.png"));
            if (_filmed >= _film) GetTree().Quit();
            return;
        }
        GetViewport().GetTexture().GetImage().SavePng(_screenshot);
        GetTree().Quit();
    }
}
