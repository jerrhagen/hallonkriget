using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using Hallonkriget.Game.Net;
using Hallonkriget.Game.Ui;
using Hallonkriget.Sim;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Game.View;

/// <summary>
/// Provscen för rörelserna på kartan: letar upp någon som gör det man vill titta på och lägger en rad
/// bilder av hen i ett och samma ark. Kameran står still, så att man ser om fötterna gör det.
///
///     godot --path game --fixed-fps 60 res://View/Putsprov.tscn -- --yrke=skogshuggare --jobb=arbetar --ark=ut.png
///
/// --timme=13 låser ljuset (förvalet är klockan ett på dagen).
/// --jobb=arbetar|gar|bygger|stig|lagar, --lager=torpet|storgarden, --karta=grannarna, --spola=40 (minuter), --bilder=12, --var=5 (bildrutor mellan
/// bilderna), --ruta=200x160 (pixlar per bild), --kolumner=6, --zoom=2, --vantar=0 (bildrutor efter att hen hittats),
/// Den som arbetar visas från början av arbetet, med --slutet från strax innan det är klart.
/// </summary>
public partial class Putsprov : Node2D
{
    private LocalMatch _match = null!;
    private WorldView _world = null!;
    private Camera2D _camera = null!;
    private Dictionary<string, string> _args = new();
    private readonly List<Image> _pictures = new();
    private readonly HashSet<int> _before = new();
    private Person? _who;
    private int _wait, _every, _frame, _searched;

    private string Arg(string name, string usual) => _args.GetValueOrDefault(name, usual);

    public override void _Ready()
    {
        foreach (var arg in OS.GetCmdlineUserArgs())
        {
            var a = arg.TrimStart('-').Split('=', 2);
            _args[a[0]] = a.Length > 1 ? a[1] : "";
        }
        Daylight.Read(_args.ContainsKey("timme") ? _args : new Dictionary<string, string>(_args) { ["timme"] = "13" });
        var data = GameFiles.LoadData();
        var faction = Arg("lager", "torpet") == "storgarden" ? Faction.Storgarden : Faction.Torpet;
        _match = new MatchChoice(Arg("karta", "grannarna"), faction, Difficulty.Normal, ulong.Parse(Arg("fro", "1")), MatchChoice.Everyone).StartPosed(data, computer: true, System.Array.Empty<byte>());
        _match.FastForward((int)(float.Parse(Arg("spola", "40"), CultureInfo.InvariantCulture) * 600));
        AddChild(_world = new WorldView());
        _world.Attach(_match);
        AddChild(_camera = new Camera2D { Zoom = Vector2.One * float.Parse(Arg("zoom", "2"), CultureInfo.InvariantCulture) });
        _every = int.Parse(Arg("var", "5"));
        _wait = int.Parse(Arg("vantar", "0"));
    }

    private bool Fits(Person p)
    {
        if (p.Owner != 0 || p.Inside || (_args.TryGetValue("yrke", out var profession) && p.Profession != profession && p.Role.ToString() != profession)) return false;
        return Arg("jobb", "arbetar") switch
        {
            "gar" => p.IsMoving && p.StepTotal > 0 && (Arg("led", "") switch { "snett" => p.From.X != p.Tile.X && p.From.Y != p.Tile.Y, "ner" => p.Tile.Y > p.From.Y && p.Tile.X == p.From.X, "upp" => p.Tile.Y < p.From.Y && p.Tile.X == p.From.X, _ => p.From.Y == p.Tile.Y }),
            "bygger" => p.Job == PersonJob.Building,
            "stig" => p.Job == PersonJob.Treading,
            "lagar" => p.Job == PersonJob.Repairing,
            _ => p.Job == PersonJob.Gathering && (_args.ContainsKey("slutet") ? p.Timer < 25 : !_before.Contains(p.Id)),
        };
    }

    public override void _Process(double delta)
    {
        if (_who is null)
        {
            for (int i = 0; i < 40 && _who is null; i++)
            {
                _who = _match.State.People.FirstOrDefault(Fits);
                if (_who is not null) break;
                _before.Clear();
                foreach (var p in _match.State.People)
                    if (p.Job == PersonJob.Gathering) _before.Add(p.Id);
                _match.Step();
            }
            if (_who is null)
            {
                if (_searched++ < 200) return;
                GD.PrintErr("Hittade ingen som gör det.");
                GetTree().Quit();
                return;
            }
            GD.Print($"{_world.ViewOf(_who.Id)?.Figure} på {_who.Tile}, {_who.Job}");
            _wait = Math.Max(_wait, 24);
        }
        if (_wait > 0)
        {
            var ahead = Arg("jobb", "") == "gar" ? new Vector2(_who.Tile.X - _who.From.X, _who.Tile.Y - _who.From.Y) * 40 : Vector2.Zero;
            _camera.Position = Lay.Point(_world.ViewOf(_who.Id)!.Position) + ahead - new Vector2(0, float.Parse(Arg("upp", "14"), CultureInfo.InvariantCulture));
            if (_wait == 1) GD.Print($"timer {_who.Timer} {_who.Job}");
        }
        _match.Update(delta);
        if (--_wait > 0 || _frame++ % _every != 0) return;
        var size = Arg("ruta", "200x160").Split('x').Select(int.Parse).ToArray();
        var whole = GetViewport().GetTexture().GetImage();
        var cut = whole.GetRegion(new Rect2I((whole.GetWidth() - size[0]) / 2, (whole.GetHeight() - size[1]) / 2, size[0], size[1]));
        _pictures.Add(cut);
        if (_pictures.Count < int.Parse(Arg("bilder", "12"))) return;
        int columns = int.Parse(Arg("kolumner", "6"));
        var sheet = Image.CreateEmpty(size[0] * columns, size[1] * Mathf.CeilToInt(_pictures.Count / (float)columns), false, cut.GetFormat());
        for (int i = 0; i < _pictures.Count; i++) sheet.BlitRect(_pictures[i], new Rect2I(Vector2I.Zero, cut.GetSize()), new Vector2I(i % columns * size[0], i / columns * size[1]));
        sheet.SavePng(Arg("ark", "putsprov.png"));
        GetTree().Quit();
    }
}
