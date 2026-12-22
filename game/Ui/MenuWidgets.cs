using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Hallonkriget.Sim.Map;

namespace Hallonkriget.Game.Ui;

/// <summary>Ett blad med rubrik och stängknapp, som menyns sidor och loggen ligger på.</summary>
public partial class Sheet : PanelContainer
{
    public VBoxContainer Rows { get; } = new();

    public Sheet(string title, float width, Action? close)
    {
        CustomMinimumSize = new Vector2(width, 0);
        Rows.AddThemeConstantOverride("separation", 14);
        AddChild(Rows);
        var top = new HBoxContainer();
        top.AddChild(Style.Title(title).Fill());
        if (close is not null)
        {
            var b = new IconButton(Icons.Symbol("stang"), 32) { IconSize = 20 };
            b.OnPress(close);
            top.AddChild(b);
        }
        Rows.AddChild(top);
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
            var b = MenuParts.Button(text, 34);
            b.CustomMinimumSize = new Vector2(width, 34);
            b.OnPress(() =>
            {
                Value = option;
                Mark();
                changed?.Invoke(option);
            });
            _buttons.Add((option, b));
            AddChild(b);
        }
        Mark();
    }

    private void Mark()
    {
        foreach (var (value, button) in _buttons) MenuParts.SetChosen(button, value.Equals(Value));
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
        _meter.GuiInput += OnMeter;
        this.With(Nudge("−", -Step), _meter, Nudge("+", Step), _text);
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
/// En karta i litet format: marken i minikartans färger och en ruta för varje gård, i samma färger som på
/// minikartan.
/// </summary>
public partial class MapThumb : Control
{
    private readonly ImageTexture _texture;
    private readonly MapDef _map;

    private readonly int _own;

    /// <summary>own är startplatsen som är spelarens egen.</summary>
    public MapThumb(MapDef map, Vector2 room, int own = 0)
    {
        _own = own;
        _map = map;
        MouseFilter = MouseFilterEnum.Ignore;
        TextureFilter = TextureFilterEnum.Linear;
        float scale = Mathf.Min(room.X / map.Width, room.Y / map.Height);
        CustomMinimumSize = new Vector2(map.Width, map.Height) * scale;
        SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
        var image = Image.CreateEmpty(map.Width, map.Height, false, Image.Format.Rgb8);
        image.Fill(Minimap.Ground(Terrain.Clearing));
        foreach (var a in map.Areas)
            image.FillRect(new Rect2I(a.X0, a.Y0, a.X1 - a.X0 + 1, a.Y1 - a.Y0 + 1), Minimap.Ground(a.Terrain));
        // Fyra gånger så stor med skarpa rutor och sedan mjukt till rätt storlek: annars blir rutorna olika breda.
        image.Resize(map.Width * 4, map.Height * 4, Image.Interpolation.Nearest);
        _texture = ImageTexture.CreateFromImage(image);
    }

    public override void _Draw()
    {
        DrawTextureRect(_texture, new Rect2(Vector2.Zero, Size), false);
        float tile = Size.X / _map.Width;
        // Tomtgränsen, som på skifteskartan.
        foreach (var t in _map.Territories)
        {
            var line = new Color(Style.Ink, 0.6f);
            if (t.X0 > 0) DrawDashedLine(new Vector2(t.X0, t.Y0) * tile, new Vector2(t.X0, t.Y1 + 1) * tile, line, 1.5f, 5);
            if (t.Y0 > 0) DrawDashedLine(new Vector2(t.X0, t.Y0) * tile, new Vector2(t.X1 + 1, t.Y0) * tile, line, 1.5f, 5);
        }
        for (int i = 0; i < _map.Starts.Length; i++)
        {
            var at = new Rect2(_map.Starts[i].X * tile - 2, _map.Starts[i].Y * tile - 2, 3 * tile + 4, 3 * tile + 4);
            DrawRect(at, Style.PaperLight);
            DrawRect(at.Grow(-2), Minimap.ColorOf(i, _own, _map.Starts.Length));
        }
        DrawRect(new Rect2(Vector2.Zero, Size), Style.Ink, false, 1.5f);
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
    private readonly Label _about = Style.Small("");
    private readonly int _own;

    public MapInfo? Chosen { get; private set; }

    public MapPicker(string map, Action<MapInfo>? changed, int own = 0, int needs = 2)
    {
        _own = own;
        AddThemeConstantOverride("separation", 20);
        var maps = MapInfo.ForMatch();
        var names = new VBoxContainer().Fill();
        names.AddThemeConstantOverride("separation", 4);
        var chosen = maps.FirstOrDefault(m => m.Map.Id == map);
        if (changed is null) names.With(Style.Heading("Karta"), Style.Text(chosen?.Name ?? MapInfo.NameOf(map)), Players(map.Length > 0 ? chosen : null));
        else
        {
            foreach (var info in maps)
            {
                var b = MenuParts.Button("", 34);
                b.Disabled = info.Map.Starts.Length < needs;
                var ink = b.Disabled ? Style.Faded : Style.Ink;
                b.Containing(new HBoxContainer().With(Style.Text(info.Name, 15, ink).Fill(), Style.Text($"{info.Map.Starts.Length} gårdar", 13, Style.Faded)), 8);
                b.OnPress(() => { Show(info); changed(info); });
                _buttons[info.Map.Id] = b;
                names.AddChild(b);
            }
        }
        var right = new VBoxContainer();
        right.AddThemeConstantOverride("separation", 6);
        var words = Style.Wrapped(_about, Room.X);
        words.CustomMinimumSize = new Vector2(Room.X, 38);
        words.VerticalAlignment = VerticalAlignment.Top;
        this.With(names, right.With(_picture, words));
        if ((chosen ?? (changed is null ? null : maps.FirstOrDefault())) is { } first) Show(first);
    }

    private static Label Players(MapInfo? info) => Style.Small(info is null ? "" : $"{info.Map.Starts.Length} gårdar");

    private void Show(MapInfo info)
    {
        Chosen = info;
        _picture.Clear();
        _picture.AddChild(new MapThumb(info.Map, Room, _own));
        _about.Text = info.Map.About;
        foreach (var (id, b) in _buttons) MenuParts.SetChosen(b, id == info.Map.Id);
    }
}

/// <summary>Småsaker som flera av menyns sidor använder.</summary>
public static class MenuParts
{
    public static Button Button(string text, float height = 40)
    {
        var b = new Button { Text = text, CustomMinimumSize = new Vector2(0, height), FocusMode = Control.FocusModeEnum.None };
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
    public LoadingSign() => Layer = 40;

    public override void _Ready()
    {
        var root = new CenterContainer { Theme = Style.Build() };
        root.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        var panel = new PanelContainer();
        var text = Style.Heading("Laddar …");
        text.CustomMinimumSize = new Vector2(200, 40);
        text.HorizontalAlignment = HorizontalAlignment.Center;
        AddChild(root.With(panel.With(text)));
    }
}
