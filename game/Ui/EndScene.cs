using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;
using Hallonkriget.Sim;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Game.Ui;

/// <summary>
/// Slutscenen, designdokumentet (Seger och förlust): de två gubbarna på gärdsgården, en termos och en kopp
/// för varje soldat som vinnaren har kvar, och berättaren som sammanfattar kriget. Därefter statistiken
/// (DiaryPage). Den visas när matchen har en vinnare, och matchen står stilla. Med fler än två gårdar visas
/// den också för den som är ute medan de andra håller på (Undecided), och då går det att titta på resten.
/// </summary>
public partial class EndScene : CanvasLayer
{
    /// <summary>I stället för en vinnare: spelaren är ute men kriget är inte slut.</summary>
    public const int Undecided = 255;

    private readonly Hud _hud;
    private readonly NarratorLines _lines;
    private readonly byte _winner;
    private readonly CenterContainer _place = new();

    public EndScene(Hud hud, NarratorLines lines, byte winner)
    {
        (_hud, _lines, _winner) = (hud, lines, winner);
        Layer = 20;
    }

    public bool Decided => _winner != Undecided;

    public override void _Ready()
    {
        var root = new Control { Theme = Style.Build() };
        root.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        AddChild(root);
        var shade = new ColorRect { Color = new Color(Style.Ink, 0.55f), MouseFilter = Control.MouseFilterEnum.Ignore };
        shade.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        _place.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        root.With(shade, _place);
        ShowPicture();
    }

    private void ShowPicture()
    {
        var state = _hud.State;
        // Djuren och gubben dricker inte ur kopparna på muren.
        int cups = state.People.Count(p => p.Owner == _winner && p.Role == PersonRole.Soldier && p.Unit >= 0 && _hud.Data.Units[p.Unit].Recruits > 0);
        var text = Style.Wrapped(Style.Text(Story(cups), 16), EndPicture.Wide);
        text.HorizontalAlignment = HorizontalAlignment.Center;

        var rows = new VBoxContainer();
        rows.AddThemeConstantOverride("separation", 12);
        _place.Clear();
        _place.AddChild(new PanelContainer().With(rows));
        rows.With(new EndPicture(cups), text, Buttons(("Dagboken", ShowDiary)));
    }

    public void ShowDiary()
    {
        _place.Clear();
        var rows = new VBoxContainer();
        rows.AddThemeConstantOverride("separation", 10);
        _place.AddChild(rows);
        rows.With(new DiaryPage(_hud, _lines, _winner), Buttons(("Tillbaka", ShowPicture)));
    }

    private HBoxContainer Buttons((string Text, Action Press) first)
    {
        var row = new HBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter };
        row.AddThemeConstantOverride("separation", 8);
        var again = ("Spela igen", (Action)(() => _hud.AgainRequested?.Invoke()));
        var leave = ("Till huvudmenyn", (Action)(() => _hud.LeaveRequested?.Invoke()));
        // Mot andra börjar en ny match i lobbyn.
        var watch = ("Titta på", (Action)_hud.WatchOn);
        var all = new List<(string, Action)> { first };
        if (!Decided) all.Add(watch);
        else if (!_hud.Match.IsNetwork) all.Add(again);
        all.Add(leave);
        foreach (var (text, press) in all)
        {
            var b = MenuParts.Button(text);
            b.CustomMinimumSize = new Vector2(168, 40);
            row.AddChild(b.OnPress(press));
        }
        return row;
    }

    /// <summary>Förlusterna i journalfilmston: hur länge det varade, vilka som gick hem och vilka som stod kvar.</summary>
    private string Story(int cups)
    {
        var state = _hud.State;
        if (!Decided) return _lines.Say("slut_ute", 0, ("tid_slut", Length(state.TickCount)));
        bool won = _winner == _hud.Me;
        // Med flera grannar räcker inte lägret som namn: två av dem kan ha samma som vi.
        string other = state.Players.Count > 2 ? "" : Catalog.Name(_hud.Faction == Faction.Torpet ? Faction.Storgarden : Faction.Torpet);
        int animals = state.Players.Sum(p => p.AnimalsLost), men = state.Players.Sum(p => p.SoldiersLost) - animals;
        var parts = new[]
        {
            _lines.Say(won ? "slut_vinst" : "slut_forlust", 0, ("tid_slut", Length(state.TickCount)), ("fiende", other == "" ? "grannarna" : other), ("fiendens", other == "" ? "grannens" : other + "s")),
            _lines.Count("slut_hem", men),
            _lines.Count("slut_djur", animals),
            _lines.Count(won ? "slut_koppar_vinst" : "slut_koppar_forlust", cups),
            _lines.Say("slut_sist", 0),
        };
        return string.Join(" ", parts.Where(p => p != ""));
    }

    /// <summary>Hur länge det varade i spelets dagar: "en vecka och tre dagar".</summary>
    public static string Length(int tick)
    {
        int days = Math.Max(1, GameClock.Day(tick)), weeks = days / 7;
        days %= 7;
        string w = weeks == 0 ? "" : weeks == 1 ? "en vecka" : $"{NarratorLines.Word(weeks)} veckor";
        string d = days == 0 ? "" : days == 1 ? "en dag" : $"{NarratorLines.Word(days)} dagar";
        return w != "" && d != "" ? $"{w} och {d}" : w + d;
    }
}

/// <summary>
/// Bilden (art/ui/slutscen.py). Bakgrunden är målad; kopparna ställs ut på platserna i slutscen.json, och
/// gubbarna tar en klunk då och då.
/// </summary>
public partial class EndPicture : Control
{
    public const float Wide = 800;

    /// <summary>En klunk: bilderna i gubbarnas ark och hur länge var och en visas, i sekunder.</summary>
    private static readonly (int Frame, double Seconds)[] Sip =
    {
        (0, 4.2), (1, 0.13), (2, 0.13), (3, 0.13), (4, 1.3), (5, 0.16), (2, 0.13), (1, 0.13),
    };

    private readonly Texture2D _back = Load("slutscen"), _algot = Load("slutscen_algot"), _holger = Load("slutscen_holger"), _cup = Load("slutscen_kopp");
    private readonly List<Vector2> _cups = new();
    private readonly Vector2 _size, _frame, _algotAt, _holgerAt;
    private double _clock;
    private (int, int) _drawn = (-1, -1);

    private static Texture2D Load(string name) => GD.Load<Texture2D>(Icons.Symbol(name));

    public EndPicture(int cups)
    {
        using var doc = JsonDocument.Parse(FileAccess.GetFileAsString("res://art/ui/slutscen.json"));
        Vector2 Pair(JsonElement e) => new(e[0].GetSingle(), e[1].GetSingle());
        var root = doc.RootElement;
        (_size, _frame) = (Pair(root.GetProperty("storlek")), Pair(root.GetProperty("ruta")));
        (_algotAt, _holgerAt) = (Pair(root.GetProperty("algot")), Pair(root.GetProperty("holger")));
        foreach (var slot in root.GetProperty("koppar").EnumerateArray().Take(cups)) _cups.Add(Pair(slot));
        // De bakre raderna ritas först.
        _cups.Sort((a, b) => a.Y != b.Y ? a.Y.CompareTo(b.Y) : a.X.CompareTo(b.X));
        CustomMinimumSize = _size;
        TextureFilter = TextureFilterEnum.LinearWithMipmaps;
        MouseFilter = MouseFilterEnum.Ignore;
    }

    /// <summary>De dricker inte i takt.</summary>
    private (int Algot, int Holger) Frames() => (FrameAt(_clock), FrameAt(_clock * 0.87 + 2.6));

    private static int FrameAt(double clock)
    {
        clock %= Sip.Sum(s => s.Seconds);
        foreach (var (frame, seconds) in Sip)
        {
            if (clock < seconds) return frame;
            clock -= seconds;
        }
        return 0;
    }

    public override void _Process(double delta)
    {
        _clock += delta;
        if (Frames() != _drawn) QueueRedraw();
    }

    public override void _Draw()
    {
        _drawn = Frames();
        DrawTextureRect(_back, new Rect2(Vector2.Zero, _size), false);
        foreach (var at in _cups) DrawTextureRect(_cup, new Rect2(at - new Vector2(10, 20), 22, 22), false);
        Man(_algot, _algotAt, _drawn.Item1);
        Man(_holger, _holgerAt, _drawn.Item2);
        DrawRect(new Rect2(Vector2.Zero, _size), Style.Ink, false, 1.5f);
    }

    private void Man(Texture2D sheet, Vector2 at, int frame) =>
        DrawTextureRectRegion(sheet, new Rect2(at, _frame), new Rect2(frame * _frame.X * 2, 0, _frame * 2));
}
