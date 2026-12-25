using Godot;

namespace Hallonkriget.Game.Ui;

/// <summary>Lappen under raden överst när spelet står still, så att den som har råkat pausa ser det och vet hur man fortsätter.</summary>
public partial class PauseSign : PanelContainer
{
    private readonly Hud _hud;

    public PauseSign(Hud hud)
    {
        _hud = hud;
        Visible = false;
        MouseFilter = MouseFilterEnum.Ignore;
        Position = new Vector2(Hud.PanelWidth + 10, 58);
    }

    public override void _Ready()
    {
        AddThemeStyleboxOverride("panel", Style.Nine("pratbubbla"));
        var row = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        row.AddThemeConstantOverride("separation", 8);
        AddChild(row.With(Style.Text("Paus", Style.HeadSize, Style.Red, Style.Head), Style.Small(Tablet.Say("Mellanslag fortsätter", "Pilen här ovanför fortsätter"))));
    }

    public override void _Process(double delta) => Visible = _hud.Match is { Speed: 0, IsNetwork: false } && !_hud.IsReplay && !_hud.Blocked && !_hud.NewsOpen && !_hud.IsOpening;
}
