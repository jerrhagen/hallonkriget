using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Hallonkriget.Sim.Map;

namespace Hallonkriget.Game.Ui;

/// <summary>Ett blad med rubrik och stängknapp, som menyns sidor och loggen ligger på. note är en liten rad bredvid stängknappen.</summary>
public partial class Sheet : PanelContainer
{
    public VBoxContainer Rows { get; } = new();

    /// <summary>Bladet är så stort som platsen tillåter, vad som än ligger på det. Bara på en telefon (PhoneSheet.cs).</summary>
    public bool FillsPlace { get; protected set; }

    public Sheet(string title, float width, Action? close, string note = "")
    {
        CustomMinimumSize = new Vector2(width, 0);
        Rows.AddThemeConstantOverride("separation", 14);
        AddChild(Rows);
        var top = new HBoxContainer();
        top.AddThemeConstantOverride("separation", 10);
        top.AddChild(Style.Title(title).Fill());
        if (note.Length > 0) top.AddChild(Style.Small(note));
        if (close is not null)
        {
            var b = new IconButton(Icons.Symbol("stang"), Phone.Tall(32)) { IconSize = 20 };
            b.OnPress(close);
            top.AddChild(b);
        }
        Rows.AddChild(top);
    }
}

/// <summary>
/// Platsen där menyernas blad ligger: mitt i, och lite mindre om bladet är högre än fönstret, som när gränssnittet är stort.
/// Då syns alltid knappen längst ner.
/// </summary>
public partial class SheetPlace : Control
{
    private const float Margin = 6;

    public SheetPlace()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        ChildEnteredTree += node =>
        {
            CallDeferred(MethodName.Fit);
            if (_open && node is Control sheet) PaperLay.On(sheet, new Vector2(-18, 30), 0.014f);
        };
    }

    /// <summary>Det som ligger framme redan när menyn visas första gången läggs inte dit. Det kommer med menyn.</summary>
    private bool _open;

    public override void _Ready() => CallDeferred(MethodName.Open);

    private void Open() => _open = true;

    public override void _Process(double delta) => Fit();

    private void Fit()
    {
        foreach (var node in GetChildren())
        {
            if (node is not Control sheet) continue;
            if (sheet is Sheet { FillsPlace: true }) sheet.CustomMinimumSize = new Vector2(Mathf.Min(PhoneSheet.Widest, Size.X - 2 * Margin), Size.Y - 2 * Margin);
            var needed = sheet.GetCombinedMinimumSize();
            if (needed.X <= 0 || needed.Y <= 0) continue;
            float scale = Mathf.Min(1, Mathf.Min((Size.X - 2 * Margin) / needed.X, (Size.Y - 2 * Margin) / needed.Y));
            var at = ((Size - needed * scale) / 2).Round();
            if (sheet.Size.IsEqualApprox(needed) && sheet.Position.IsEqualApprox(at) && Mathf.IsEqualApprox(sheet.Scale.X, scale)) continue;
            (sheet.Scale, sheet.Size, sheet.Position) = (Vector2.One * scale, needed, at);
        }
    }
}

/// <summary>Några knappar i rad där en är vald.</summary>
public partial class Choice<T> : HBoxContainer where T : notnull
{
    private readonly List<(T Value, Button Button)> _buttons = new();

    public T Value { get; private set; }

    public Choice(T value, Action<T>? changed, params (T Value, string Text)[] options) : this(value, changed, 100, options) { }

    public Choice(T value, Action<T>? changed, float width, params (T Value, string Text)[] options)
    {
        Value = value;
        AddThemeConstantOverride("separation", 3);
        foreach (var (option, text) in options)
        {
            var b = MenuParts.Button(text, Phone.Tall(34));
            b.CustomMinimumSize = new Vector2(Phone.Tall(width), Phone.Tall(34));
            b.OnPress(() =>
            {
                Value = option;
                Mark();
                changed?.Invoke(option);
            });
            b.AddToGroup(Valprov.Group);
            _buttons.Add((option, b));
            AddChild(b);
        }
        Mark();
    }

    /// <summary>Den sista knappen får så mycket mer av bredden, och den första lika mycket mindre: för en text som annars går ända ut i ramen.</summary>
    public Choice<T> WidenLast(float by)
    {
        _buttons[0].Button.CustomMinimumSize -= new Vector2(by, 0);
        _buttons[^1].Button.CustomMinimumSize += new Vector2(by, 0);
        return this;
    }

    private void Mark()
    {
        foreach (var (value, button) in _buttons) MenuParts.SetChosen(button, value.Equals(Value));
    }
}

/// <summary>
/// Raden om det som är valt. Raderna för alla valen ligger på samma plats och bara den valdas syns. Då är platsen alltid så stor
/// som den längsta behöver, och ingenting på bladet flyttar sig när man väljer något annat.
/// </summary>
public partial class ChoiceLine<[MustBeVariant] T> : MarginContainer where T : notnull
{
    private readonly List<(T Value, Label Line)> _lines = new();

    public ChoiceLine(float width, IEnumerable<(T Value, string Text)> lines)
    {
        MouseFilter = MouseFilterEnum.Ignore;
        foreach (var (value, text) in lines)
        {
            var line = Style.Wrapped(Style.Small(text), width);
            // Överst, också när en annan rad är längre: en text ställer sig annars i mitten av platsen.
            (line.VerticalAlignment, line.SizeFlagsVertical, line.Modulate) = (VerticalAlignment.Top, SizeFlags.Fill, Colors.Transparent);
            _lines.Add((value, line));
            AddChild(line);
        }
    }

    public T Chosen
    {
        set
        {
            foreach (var (of, line) in _lines) line.Modulate = of.Equals(value) ? Colors.White : Colors.Transparent;
        }
    }
}

/// <summary>
/// Reglerna som inte betyder något på en del kartor. Då syns en rubrik och en rad i stället på samma plats, eller ingenting, och
/// platsen är lika stor hela tiden, så att bladet ligger still när man väljer karta.
/// </summary>
public partial class Covered : MarginContainer
{
    private readonly Control _rules;
    private readonly VBoxContainer _instead = new() { MouseFilter = MouseFilterEnum.Ignore };

    public Covered(Control rules, string heading = "", string words = "", float width = 0)
    {
        _rules = rules;
        _instead.AddThemeConstantOverride("separation", 6);
        if (heading.Length > 0) _instead.AddChild(Style.Heading(heading));
        if (words.Length > 0) _instead.AddChild(width > 0 ? Style.Wrapped(Style.Small(words), width) : Style.Small(words));
        this.With(rules, _instead);
        IsCovered = false;
    }

    public bool IsCovered
    {
        set
        {
            (_rules.Modulate, _instead.Modulate) = value ? (Colors.Transparent, Colors.White) : (Colors.White, Colors.Transparent);
            // Det som inte syns ska inte heller gå att trycka på, varken med musen eller tangenterna.
            _instead.MouseFilter = value ? MouseFilterEnum.Stop : MouseFilterEnum.Ignore;
            Reach(_rules, value ? FocusModeEnum.None : FocusModeEnum.All);
        }
    }

    private static void Reach(Node part, FocusModeEnum focus)
    {
        if (part is Button b) b.FocusMode = focus;
        foreach (var child in part.GetChildren()) Reach(child, focus);
    }
}

/// <summary>En volym: mätaren går att dra i, och knapparna ändrar den ett steg.</summary>
public partial class Volume : HBoxContainer
{
    private const int Step = 10;
    private int _value;
    private readonly Meter _meter = new("gron", 200) { MouseFilter = MouseFilterEnum.Stop, SizeFlagsHorizontal = SizeFlags.ShrinkBegin };
    private readonly Label _text = Style.Text("");
    private readonly Action<int> _changed;

    public Volume(int value, Action<int> changed)
    {
        _value = value;
        _changed = changed;
        AddThemeConstantOverride("separation", 8);
        _text.CustomMinimumSize = new Vector2(30, 0);
        _text.HorizontalAlignment = HorizontalAlignment.Right;
        Control meter = _meter;
        if (Phone.IsOn)
        {
            // Mätaren är två millimeter hög. Ett finger får ta i den en bit ovanför och under.
            meter = new Control { CustomMinimumSize = new Vector2(200, Phone.Finger), MouseFilter = MouseFilterEnum.Stop };
            _meter.MouseFilter = MouseFilterEnum.Ignore;
            float half = _meter.CustomMinimumSize.Y / 2;
            (_meter.AnchorRight, _meter.AnchorTop, _meter.AnchorBottom, _meter.OffsetTop, _meter.OffsetBottom) = (1, 0.5f, 0.5f, -half, half);
            meter.AddChild(_meter);
        }
        meter.GuiInput += OnMeter;
        this.With(Nudge("−", -Step), meter, Nudge("+", Step), _text);
        Show(value);
    }

    private Button Nudge(string sign, int step)
    {
        var b = MenuParts.Button(sign, 32);
        b.CustomMinimumSize = new Vector2(34, 32);
        return b.OnPress(() => Set(_value + step));
    }

    private void OnMeter(InputEvent e)
    {
        bool click = e is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true };
        bool drag = e is InputEventMouseMotion m && (m.ButtonMask & MouseButtonMask.Left) != 0;
        if (click || drag) Set(Mathf.RoundToInt(((InputEventMouse)e).Position.X / _meter.Size.X * 100 / 5) * 5);
    }

    private void Set(int value)
    {
        value = Math.Clamp(value, 0, 100);
        if (value == _value) return;
        Show(value);
        _changed(value);
    }

    private void Show(int value)
    {
        _value = value;
        _meter.Value = value;
        _text.Text = value.ToString();
    }
}

/// <summary>
/// Kartväljaren i Nytt spel och i lobbyn: namnen till vänster, och till höger den valda kartan med en rad om
/// hur den är. Kartor som inte rymmer alla går inte att välja. Utan changed visas bara den valda.
/// </summary>
public partial class MapPicker : HBoxContainer
{
    private static readonly Vector2 Room = new(300, 150);

    private readonly Dictionary<string, Button> _buttons = new();
    private readonly CenterContainer _picture = new() { CustomMinimumSize = Room };
    private readonly ChoiceLine<string> _about;
    private readonly int _own;
    private readonly IReadOnlyList<Color>? _colors;

    public MapInfo? Chosen { get; private set; }

    /// <param name="colors">Gårdarnas färger i lobbyn, i startplatsernas ordning.</param>
    public MapPicker(string map, Action<MapInfo>? changed, int own = 0, int needs = 2, IReadOnlyList<Color>? colors = null)
    {
        (_own, _colors) = (own, colors);
        AddThemeConstantOverride("separation", 20);
        var maps = MapInfo.ForMatch();
        var names = new VBoxContainer().Fill();
        names.AddThemeConstantOverride("separation", 4);
        var chosen = maps.FirstOrDefault(m => m.Map.Id == map);
        if (changed is null) names.With(Style.Heading("Karta"), Style.Text(chosen?.Name ?? MapInfo.NameOf(map)), Players(map.Length > 0 ? chosen : null));
        else
        {
            // På en telefon står de i två spalter: sju rader krymper bladet så att knapparna blir för små för ett finger.
            int rows = Phone.IsOn ? (maps.Count + 1) / 2 : maps.Count;
            var columns = new HBoxContainer();
            columns.AddThemeConstantOverride("separation", 6);
            VBoxContainer? column = null;
            foreach (var info in maps)
            {
                if (_buttons.Count % rows == 0)
                {
                    columns.AddChild(column = new VBoxContainer().Fill());
                    column.AddThemeConstantOverride("separation", 4);
                }
                // På en dator är raderna lite lägre, så att alla kartorna får plats bredvid bilden.
                var b = MenuParts.Button("", Tablet.IsOn ? Phone.Tall(34) : 28);
                b.Disabled = info.Map.Starts.Length < needs;
                var ink = b.Disabled ? Style.Faded : Style.Ink;
                b.Containing(new HBoxContainer().With(Style.Text(info.Name, color: ink).Fill(), Style.Text(Sides(info), Style.SmallSize, Style.Faded)), 8);
                b.OnPress(() => { Show(info); changed(info); });
                b.AddToGroup(Valprov.Group);
                _buttons[info.Map.Id] = b;
                column!.AddChild(b);
            }
            names.AddChild(columns);
        }
        var right = new VBoxContainer();
        right.AddThemeConstantOverride("separation", 6);
        // 38 är luften ner till det som står under. Behöver en karta fler rader än två växer platsen av sig själv, för alla kartorna.
        _about = new(Room.X, maps.Select(m => (m.Map.Id, m.Map.About))) { CustomMinimumSize = new Vector2(Room.X, 38) };
        this.With(names, right.With(_picture, _about));
        if ((chosen ?? (changed is null ? null : maps.FirstOrDefault())) is { } first) Show(first);
    }

    private static Label Players(MapInfo? info) => Style.Small(info is null ? "" : Sides(info));

    private static string Sides(MapInfo info) => $"{info.Map.Starts.Length} {(info.Map.IsBattlefield ? "arméer" : "gårdar")}";

    private void Show(MapInfo info)
    {
        Chosen = info;
        _picture.Clear();
        _picture.AddChild(new MapThumb(info.Map, Room, _own, _colors));
        _about.Chosen = info.Map.Id;
        foreach (var (id, b) in _buttons) MenuParts.SetChosen(b, id == info.Map.Id);
    }
}

/// <summary>Småsaker som flera av menyns sidor använder.</summary>
public static class MenuParts
{
    public static Button Button(string text, float height = 40)
    {
        var b = new Button { Text = text, CustomMinimumSize = new Vector2(0, height), FocusMode = Control.FocusModeEnum.All };
        return b;
    }

    /// <summary>Knappen ser nedtryckt ut så länge den är vald.</summary>
    public static void SetChosen(Button button, bool chosen)
    {
        button.ToggleMode = chosen;
        button.SetPressedNoSignal(chosen);
    }

    /// <summary>En inställning: vad den heter till vänster och kontrollen till höger.</summary>
    public static HBoxContainer Line(string name, Control control, float nameWidth = 150)
    {
        var label = Style.Text(name);
        label.CustomMinimumSize = new Vector2(nameWidth, 34);
        control.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 10);
        return row.With(label, control);
    }

    /// <summary>Barnen i en knapp ligger ovanpå den och ska inte ta emot musen.</summary>
    public static Button Containing(this Button button, Control content, float margin = 10)
    {
        content.MouseFilter = Control.MouseFilterEnum.Ignore;
        content.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        (content.OffsetLeft, content.OffsetTop, content.OffsetRight, content.OffsetBottom) = (margin, margin - 2, -margin, -margin - 1);
        button.AddChild(content);
        return button;
    }
}

/// <summary>Skylten medan en sparad match spelas upp.</summary>
public partial class LoadingSign : CanvasLayer
{
    private readonly Label _text = Style.Heading("Laddar …");
    private volatile float _part;

    /// <summary>Hur långt det har kommit, 0–1. Får sättas från tråden som räknar.</summary>
    public float Part { set => _part = value; }

    public LoadingSign() => Layer = 40;

    public override void _Process(double delta) => _text.Text = _part > 0 ? $"Laddar … {_part * 100:F0} %" : "Laddar …";

    public override void _Ready()
    {
        var root = new CenterContainer { Theme = Style.Build() };
        root.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        var panel = new PanelContainer();
        _text.CustomMinimumSize = new Vector2(200, 40);
        _text.HorizontalAlignment = HorizontalAlignment.Center;
        AddChild(root.With(panel.With(_text)));
    }
}
