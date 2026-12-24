using Godot;

namespace Hallonkriget.Game.Ui;

/// <summary>
/// Raden vid musen på kartan. Medan ett hus ska placeras säger den varför det inte går att ställa där, eller vad som
/// saknas. Annars säger den vad huset under musen heter och hur det är med det, när musen har stått still en stund.
/// </summary>
public partial class MapHint : PanelContainer
{
    private const double Rest = 0.35;

    private readonly Hud _hud;
    private readonly Label _name = Style.Text("", Style.HeadSize, kind: Style.Head), _text = Style.Text("", Style.SmallSize);
    private Vector2 _at;
    private double _still;

    public MapHint(Hud hud)
    {
        _hud = hud;
        Visible = false;
        MouseFilter = MouseFilterEnum.Ignore;
    }

    public override void _Ready()
    {
        AddThemeStyleboxOverride("panel", Style.Nine("pratbubbla"));
        var rows = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        rows.AddThemeConstantOverride("separation", 0);
        AddChild(rows.With(_name, _text));
    }

    public override void _Process(double delta)
    {
        // Raden hör till kartan: ligger panelen, menyn eller Sixten under musen säger den inget.
        // Knappen man just klickade på kan ha försvunnit, och då pekar musen på ingenting fast den är över panelen.
        bool onMap = !_hud.Blocked && GetViewport().GuiGetHoveredControl() is null && GetViewport().GetMousePosition().X > Hud.PanelWidth;
        _still = onMap && _hud.Tools.Mouse == _at ? _still + delta : 0;
        _at = _hud.Tools.Mouse;
        if (!onMap || !Fill())
        {
            Visible = false;
            return;
        }
        Visible = true;
        _text.AddThemeFontSizeOverride("font_size", Style.Reading(Style.SmallSize));
        Size = GetCombinedMinimumSize();
        var screen = GetViewportRect().Size;
        var mouse = GetViewport().GetCanvasTransform() * View.Lay.Point(_at);
        var at = mouse + new Vector2(18, 26);
        var least = new Vector2(Hud.PanelWidth + 4, 4);
        at = at.Clamp(least, (screen - Size - Vector2.One * 4).Max(least));
        // I nedre högra hörnet står rådgivaren med sin bubbla. Där flyttar raden sig åt vänster.
        foreach (var box in _hud.Taken?.Invoke() ?? System.Array.Empty<Rect2>())
            if (box.Intersects(new Rect2(at, Size))) at.X = Mathf.Max(least.X, box.Position.X - Size.X - 6);
        Position = at;
    }

    private bool Fill()
    {
        if (_hud.Tools.PlacingHint() is { Length: > 0 } hint) return Set("", hint, Style.Red);
        if (_hud.Tools.PlacingNote() is { Length: > 0 } note) return Set("", note, Style.Faded);
        if (_hud.Tools.Current == MapTools.Tool.Point && _hud.Marks is { } marks && _hud.State.Map.Inside(_hud.Tools.Hover))
            return Set(MapMarks.TextOf(marks.KindAt(_hud.Tools.Hover, _hud.Tools.Mouse)), "", Style.Ink);
        if ((Visible || _still > Rest) && _hud.Tools.ScoutHint() is { Length: > 0 } scout) return Set(_hud.ScoutName, scout, Style.Faded);
        // Rutan får inte hoppa fram över varje hus man far förbi.
        return (Visible || _still > Rest) && _hud.Hovered() is { } house && Set(house.Name, house.Status, house.Color);
    }

    private bool Set(string name, string text, Color color)
    {
        (_name.Visible, _text.Visible) = (name != "", text != "");
        (_name.Text, _text.Text) = (name, text);
        _text.AddThemeColorOverride("font_color", color);
        return true;
    }
}
