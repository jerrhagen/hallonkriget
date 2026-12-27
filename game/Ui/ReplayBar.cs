using System;
using System.Linq;
using Godot;
using Hallonkriget.Game.Net;
using Hallonkriget.Sim;

namespace Hallonkriget.Game.Ui;

/// <summary>
/// Det man styr en repris med, längst ner på kartan: paus och fart, tiden som ett streck att klicka och dra i, och vems ögon
/// man ser med. Bara i en repris (ReplayMatch). Bakåt räknas matchen från närmaste bild (ReplayMatch.Moment).
/// </summary>
public partial class ReplayBar : PanelContainer
{
    private const float Wide = 640, TimeWide = 340;

    private readonly Hud _hud;
    private readonly Label _time = Style.Text(""), _under = Style.Small("");
    private readonly System.Collections.Generic.List<(int Speed, Button Button)> _speeds = new();
    private readonly Control _line = new() { CustomMinimumSize = new Vector2(TimeWide, 30), MouseDefaultCursorShape = CursorShape.PointingHand };
    private float _dragged = -1;

    public ReplayBar(Hud hud) => _hud = hud;

    private ReplayMatch? Match => _hud.Match as ReplayMatch;

    /// <summary>Speltiden i minuter och sekunder, som en klocka man känner igen.</summary>
    public static string Time(int ticks)
    {
        int seconds = ticks / GameState.TicksPerSecond;
        return seconds < 3600 ? $"{seconds / 60}:{seconds % 60:D2}" : $"{seconds / 3600}:{seconds / 60 % 60:D2}:{seconds % 60:D2}";
    }

    internal void Place() => (OffsetLeft, OffsetRight, OffsetTop, OffsetBottom) = (Hud.MapLeft / 2, Hud.MapLeft / 2, -10, -10);

    public override void _Ready()
    {
        Visible = Match is not null;
        if (Match is not { } match) return;
        AddThemeStyleboxOverride("panel", Style.Nine("pratbubbla"));
        (AnchorLeft, AnchorRight, AnchorTop, AnchorBottom) = (0.5f, 0.5f, 1, 1);
        Place();
        (GrowHorizontal, GrowVertical) = (GrowDirection.Both, GrowDirection.Begin);
        var rows = new VBoxContainer();
        rows.AddThemeConstantOverride("separation", 6);
        AddChild(rows);

        var play = new HBoxContainer { CustomMinimumSize = new Vector2(Wide, 0) };
        play.AddThemeConstantOverride("separation", 4);
        var pause = new IconButton(Icons.Symbol("paus"), 32) { IconSize = 20 };
        pause.OnPress(_hud.TogglePause);
        _hud.Card.Explain(pause, c => c.Title("Paus (mellanslag)"));
        _speeds.Add((0, pause));
        play.AddChild(pause);
        foreach (int speed in ReplayMatch.Speeds)
        {
            var b = MenuParts.Button($"{speed}×", 32);
            b.CustomMinimumSize = new Vector2(38, 32);
            b.OnPress(() => match.Speed = speed);
            _hud.Card.Explain(b, c => c.Title($"{(speed == 1 ? "Vanlig fart" : $"{NarratorLines.Capital(NarratorLines.Word(speed))} gånger så fort")} ({speed switch { 1 => 1, 2 => 2, 4 => 3, _ => 4 }})"));
            _speeds.Add((speed, b));
            play.AddChild(b);
        }
        _line.Draw += DrawLine;
        _line.GuiInput += OnLine;
        _hud.Card.Explain(_line, c => c.Title("Hoppa i matchen").Line("Klicka eller dra."));
        _time.HorizontalAlignment = HorizontalAlignment.Right;
        _time.CustomMinimumSize = new Vector2(96, 0);
        play.With(new Control { CustomMinimumSize = new Vector2(4, 0) }, _line.Fill(), _time);
        rows.AddChild(play);

        // Ögonen: samma ordning och färger som i matchen.
        var eyes = new HBoxContainer();
        eyes.AddThemeConstantOverride("separation", 4);
        eyes.AddChild(Style.Text("Se som"));
        int several = match.State.Players.Count;
        bool bySight = match.State.Sight == SightRule.Seen;
        if (bySight)
        {
            var all = MenuParts.Button("Allt", 32);
            all.CustomMinimumSize = new Vector2(60, 32);
            MenuParts.SetChosen(all, match.SeesAll);
            all.OnPress(() => { if (!match.SeesAll) _hud.EyesRequested?.Invoke(-1); });
            _hud.Card.Explain(all, c => c.Title("Se allt").Line("Hela kartan, också det som ingen av spelarna såg."));
            eyes.AddChild(all);
        }
        foreach (var p in match.State.Players)
        {
            byte id = p.Id;
            bool chosen = id == _hud.Me && !match.SeesAll;
            var b = MenuParts.Button("", 32);
            b.CustomMinimumSize = new Vector2(Mathf.Min(150, (Wide - (bySight ? 124 : 60)) / several - 4), 32);
            var color = new ColorRect { Color = Minimap.ColorOf(id, _hud.Me, several), CustomMinimumSize = new Vector2(6, 18), SizeFlagsVertical = SizeFlags.ShrinkCenter, MouseFilter = MouseFilterEnum.Ignore };
            var name = Style.Text(_hud.NameOf(id) ?? Catalog.Name(p.Faction));
            name.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
            name.CustomMinimumSize = new Vector2(20, 0);
            b.Containing(new HBoxContainer().With(color, name.Fill()), 6);
            MenuParts.SetChosen(b, chosen);
            b.OnPress(() => { if (!chosen) _hud.EyesRequested?.Invoke(id); });
            _hud.Card.Explain(b, c => c.Title($"Se med {Farms.Genitive(_hud.NameOf(id) ?? Catalog.Name(p.Faction))} ögon").Line(bySight ? "Man ser det som den gården såg." : "Förrådet, folket och armén till vänster är då den gårdens."));
            eyes.AddChild(b);
        }
        rows.With(eyes, _under);
    }

    private float Part => Match is not { Length: > 0 } match ? 0 : _dragged >= 0 ? _dragged : match.State.TickCount / (float)match.Length;

    private void DrawLine()
    {
        float y = _line.Size.Y / 2, wide = _line.Size.X - 16, at = 8 + wide * Part;
        _line.DrawLine(new Vector2(8, y), new Vector2(8 + wide, y), new Color(Style.Faded, 0.55f), 3, true);
        _line.DrawLine(new Vector2(8, y), new Vector2(at, y), Style.Red, 4, true);
        _line.DrawCircle(new Vector2(at, y), 8, Style.Ink, true, -1, true);
        _line.DrawCircle(new Vector2(at, y), 5.5f, Style.PaperLight, true, -1, true);
    }

    private void OnLine(InputEvent e)
    {
        if (e is not InputEventMouse mouse || Match is not { } match) return;
        float part = Mathf.Clamp((mouse.Position.X - 8) / (_line.Size.X - 16), 0, 1);
        if (e is InputEventMouseButton { ButtonIndex: MouseButton.Left } b)
        {
            _dragged = b.Pressed ? part : -1;
            if (!b.Pressed) _hud.JumpRequested?.Invoke((int)(part * match.Length));
        }
        else if (_dragged >= 0) _dragged = part;
        _line.QueueRedraw();
    }

    public override void _Process(double delta)
    {
        if (Match is not { } match) return;
        foreach (var (speed, b) in _speeds)
            if (b is IconButton icon) icon.SetChosen(match.Speed == 0);
            else MenuParts.SetChosen(b, match.Speed == speed);
        _time.Text = $"{Time((int)(Part * match.Length))} / {Time(match.Length)}";
        _under.Text = match.WrongAt >= 0 ? $"Reprisen stämmer inte efter {Time(match.WrongAt)}. Det som visas är inte längre matchen som spelades." : match.AtEnd ? Ending(match) : "";
        _under.Visible = _under.Text != "";
        _line.QueueRedraw();
    }

    private string Ending(ReplayMatch match)
    {
        var state = match.State;
        if (state.Winner < 0) return "Här slutar reprisen. Matchen blev inte avgjord.";
        var won = state.Players.Where(p => state.HasWon(p.Id)).SelectMany(p => Farms.PeopleOn(match.Replay, p.Id).DefaultIfEmpty(Catalog.Name(p.Faction))).ToList();
        return $"Här slutar reprisen. {Farms.Listed(won)} vann.";
    }
}
