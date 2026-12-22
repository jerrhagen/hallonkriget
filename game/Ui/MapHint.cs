using Godot;

namespace Hallonkriget.Game.Ui;

/// <summary>En kort rad vid musen medan ett hus ska placeras: varför det inte går att ställa där, eller vad som saknas.</summary>
public partial class MapHint : PanelContainer
{
    private readonly Hud _hud;
    private readonly Label _text = Style.Text("", 13, Style.Red);

    public MapHint(Hud hud)
    {
        _hud = hud;
        Visible = false;
        MouseFilter = MouseFilterEnum.Ignore;
    }

    public override void _Ready()
    {
        AddThemeStyleboxOverride("panel", Style.Nine("pratbubbla"));
        AddChild(_text);
    }

    public override void _Process(double delta)
    {
        string hint = _hud.Blocked ? "" : _hud.Tools.PlacingHint();
        Visible = hint != "";
        if (!Visible) return;
        _text.Text = hint;
        Size = GetCombinedMinimumSize();
        var screen = GetViewportRect().Size;
        var at = GetViewport().GetCanvasTransform() * _hud.Tools.Mouse + new Vector2(18, 26);
        // Musen är över panelen eller utanför: då finns inget hus att säga något om.
        Position = at.Clamp(new Vector2(Hud.PanelWidth + 4, 4), (screen - Size - Vector2.One * 4).Max(new Vector2(Hud.PanelWidth + 4, 4)));
    }
}
