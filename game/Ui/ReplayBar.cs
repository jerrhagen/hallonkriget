using System;
using System.Linq;
using Godot;
using Hallonkriget.Game.Net;
using Hallonkriget.Sim;

namespace Hallonkriget.Game.Ui;

/// <summary>
/// Det man styr en repris med, längst ner på kartan: paus och fart, tiden som ett streck att klicka och dra i, och vems ögon
/// man ser med. Menyn har en knapp här också, med sitt namn: det är på raden man tittar, och när reprisen är slut är det dit man ska.
/// Bara i en repris (ReplayMatch). Bakåt räknas matchen från närmaste bild (ReplayMatch.Moment).
/// </summary>
public partial class ReplayBar : PanelContainer
{
    private const float Wide = 640, TimeWide = 340, MenuWide = 84, AllWide = 60, SeeAsWide = 60;

    /// <summary>Så smalt får strecket bli på en telefon, när lådan är framme.</summary>
    private const float LeastTimeWide = 60;

    /// <summary>Knapparnas höjd: minst sju millimeter på en telefon.</summary>
    private static float High => Phone.Tall(32);

    private readonly Hud _hud;
    private readonly Label _time = Style.Text(""), _under = Style.Small("");
    private readonly System.Collections.Generic.List<(int Speed, Button Button)> _speeds = new();
    private readonly Control _line = new() { CustomMinimumSize = new Vector2(Phone.IsOn ? LeastTimeWide : TimeWide, High - 2), MouseDefaultCursorShape = CursorShape.PointingHand };
    private readonly System.Collections.Generic.List<Button> _eyes = new();
    private readonly Label _seeAs = Style.Text("Se som");
    private HBoxContainer? _play;
    private float _dragged = -1;

    public ReplayBar(Hud hud) => _hud = hud;

    private ReplayMatch? Match => _hud.Match as ReplayMatch;

    /// <summary>Speltiden i minuter och sekunder, som en klocka man känner igen.</summary>
    public static string Time(int ticks)
    {
        int seconds = ticks / GameState.TicksPerSecond;
        return seconds < 3600 ? $"{seconds / 60}:{seconds % 60:D2}" : $"{seconds / 3600}:{seconds / 60 % 60:D2}:{seconds % 60:D2}";
    }

    internal void Place()
    {
        if (_play is null || Match is not { } match) return;
        float wide = Wide;
        // Bredvid lådan på en telefon är det smalare än så. Rutans egen kant är också med.
        if (Phone.IsOn) wide = Mathf.Min(Wide, _hud.ScreenSize.X - Hud.MapLeft - Phone.Right - 12 - GetThemeStylebox("panel").GetMinimumSize().X);
        // I den största storleken, bredvid lådan, ryms inte tiden i siffror. Strecket säger ändå ungefär var man är.
        _time.Visible = !Phone.IsOn || wide >= High * (ReplayMatch.Speeds.Length + 1) + LeastTimeWide + 132;
        _play.CustomMinimumSize = new Vector2(wide, 0);
        int several = match.State.Players.Count;
        float names = wide - MenuWide - (match.State.Sight == SightRule.Seen ? AllWide + 4 : 0);
        // Är det så smalt att namnen inte går att träffa får orden framför dem vika.
        _seeAs.Visible = !Phone.IsOn || (names - SeeAsWide) / several - 4 >= Phone.Finger;
        foreach (var b in _eyes) b.CustomMinimumSize = new Vector2(Mathf.Min(150, (names - (_seeAs.Visible ? SeeAsWide : 0)) / several - 4), High);
        // Sist: rutan växer åt båda håll från mitten av det som syns av kartan.
        (OffsetLeft, OffsetRight, OffsetTop, OffsetBottom) = (Hud.MapLeft / 2, Hud.MapLeft / 2, -10, -10);
    }

    public override void _Ready()
    {
        Visible = Match is not null;
        if (Match is not { } match) return;
        AddThemeStyleboxOverride("panel", Style.Nine("pratbubbla"));
        (AnchorLeft, AnchorRight, AnchorTop, AnchorBottom) = (0.5f, 0.5f, 1, 1);
        (GrowHorizontal, GrowVertical) = (GrowDirection.Both, GrowDirection.Begin);
        var rows = new VBoxContainer();
        rows.AddThemeConstantOverride("separation", 6);
        AddChild(rows);

        var play = _play = new HBoxContainer();
        play.AddThemeConstantOverride("separation", 4);
        var pause = new IconButton(Icons.Symbol("paus"), High) { IconSize = Phone.IsOn ? 26 : 20 };
        pause.OnPress(_hud.TogglePause);
        _hud.Card.Explain(pause, c => c.Title("Paus (mellanslag)"));
        _speeds.Add((0, pause));
        play.AddChild(pause);
        foreach (int speed in ReplayMatch.Speeds)
        {
            var b = MenuParts.Button($"{speed}×", High);
            b.CustomMinimumSize = new Vector2(Phone.Tall(38), High);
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
        eyes.AddChild(_seeAs);
        int several = match.State.Players.Count;
        bool bySight = match.State.Sight == SightRule.Seen;
        if (bySight)
        {
            var all = MenuParts.Button("Allt", High);
            all.CustomMinimumSize = new Vector2(AllWide, High);
            MenuParts.SetChosen(all, match.SeesAll);
            all.OnPress(() => { if (!match.SeesAll) _hud.EyesRequested?.Invoke(-1); });
            _hud.Card.Explain(all, c => c.Title("Se allt").Line("Hela kartan, också det som ingen av spelarna såg."));
            eyes.AddChild(all);
        }
        foreach (var p in match.State.Players)
        {
            byte id = p.Id;
            bool chosen = id == _hud.Me && !match.SeesAll;
            var b = MenuParts.Button("");
            _eyes.Add(b);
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
        var menu = MenuParts.Button("Meny", High);
        menu.CustomMinimumSize = new Vector2(MenuWide, High);
        menu.OnPress(_hud.OpenMenu);
        _hud.Card.Explain(menu, c => c.Title(Tablet.Say("Meny (Esc)", "Meny")).Line("Till repriserna, huvudmenyn eller inställningarna."), onlyHeld: true);
        eyes.With(new Control { MouseFilter = MouseFilterEnum.Ignore }.Fill(), menu);
        rows.With(eyes, _under);
        // Raden kommer när reprisen är slut, och ska inte ta plats innan dess.
        _under.Visible = false;
        Place();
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
        // Menyn täcker mitten av en telefon, och där når den ner till raden.
        if (Phone.IsOn) Visible = !_hud.Blocked;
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
