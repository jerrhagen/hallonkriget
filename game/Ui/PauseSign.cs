using Godot;

namespace Hallonkriget.Game.Ui;

/// <summary>
/// Lappen under raden överst när spelet står still, så att den som har råkat pausa ser det och vet hur man fortsätter. På en
/// surfplatta är lappen själv knappen.
/// </summary>
public partial class PauseSign : PanelContainer
{
    private readonly Hud _hud;

    public PauseSign(Hud hud)
    {
        _hud = hud;
        Visible = false;
        MouseFilter = Tablet.IsOn ? MouseFilterEnum.Stop : MouseFilterEnum.Ignore;
        Place();
    }

    internal void Place() => Position = new Vector2(Hud.MapLeft + 10, Tablet.IsOn ? 72 : 58);

    public override void _Ready()
    {
        AddThemeStyleboxOverride("panel", Style.Nine("pratbubbla"));
        var row = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        row.AddThemeConstantOverride("separation", 8);
        AddChild(row.With(Style.Text("Paus", Style.HeadSize, Style.Red, Style.Head), Style.Small(Tablet.Say("Mellanslag fortsätter", "Tryck här för att fortsätta"))));
    }

    public override void _GuiInput(InputEvent e)
    {
        if (e is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true }) _hud.TogglePause();
    }

    public override void _Process(double delta)
    {
        Visible = _hud.Match is { Speed: 0, IsNetwork: false } && !_hud.IsReplay && !_hud.Blocked && !_hud.NewsOpen && !_hud.IsOpening;
        // Ett larm får inget ligga på.
        if (!Phone.IsOn && Visible) Position = new Vector2(Position.X, Mathf.Max(Tablet.IsOn ? 72 : 58, _hud.AlarmBottom + 4));
        // På en telefon räcker berättarens rad över hela kartan. Då står lappen under den.
        if (Phone.IsOn && Visible) Position = new Vector2(Position.X, Mathf.Max(72, _hud.NarratorBottom + 4));
    }
}
