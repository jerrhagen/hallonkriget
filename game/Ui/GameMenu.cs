using Godot;

namespace Hallonkriget.Game.Ui;

/// <summary>Menyn: fortsätt, spara, ladda och avsluta. Spelet står still medan den är öppen.</summary>
public partial class GameMenu : Control
{
    private readonly Hud _hud;
    private readonly PanelContainer _panel = new();
    private readonly Button _quit = Text("Avsluta", null);
    private int _speed;
    private bool _sure;

    public GameMenu(Hud hud)
    {
        _hud = hud;
        Visible = false;
        // Täcker hela skärmen, så att ett klick bredvid stänger menyn i stället för att träffa kartan.
        SetAnchorsPreset(LayoutPreset.FullRect);
    }

    public override void _Ready()
    {
        var center = new CenterContainer { MouseFilter = MouseFilterEnum.Ignore, OffsetLeft = Hud.PanelWidth, AnchorRight = 1, AnchorBottom = 1 };
        AddChild(center.With(_panel));
        var rows = new VBoxContainer { CustomMinimumSize = new Vector2(220, 0) };
        rows.AddThemeConstantOverride("separation", 6);
        _panel.AddChild(rows);
        rows.With(
            Text("Fortsätt", null).OnPress(Close),
            Text("Spara (F5)", "spara").OnPress(() => { _hud.SaveRequested?.Invoke(); Close(); }),
            Text("Ladda (F9)", "ladda").OnPress(() => { Close(); _hud.LoadRequested?.Invoke(); }),
            _quit.OnPress(Quit));
    }

    private static Button Text(string text, string? symbol)
    {
        var b = new Button { Text = text, CustomMinimumSize = new Vector2(0, 40), FocusMode = FocusModeEnum.None };
        if (symbol is null) return b;
        b.AddChild(new IconView(Icons.Symbol(symbol), 28) { Position = new Vector2(8, 4) });
        return b;
    }

    public void Open()
    {
        if (Visible) return;
        _speed = _hud.Match.Speed;
        _hud.Match.Speed = 0;
        _sure = false;
        _quit.Text = "Avsluta";
        Visible = true;
        _hud.RefreshSoon();
    }

    public void Close()
    {
        if (!Visible) return;
        Visible = false;
        _hud.Match.Speed = _speed;
        _hud.RefreshSoon();
    }

    /// <summary>Första klicket frågar, det andra avslutar: det som inte är sparat går förlorat.</summary>
    private void Quit()
    {
        if (_sure) GetTree().Quit();
        _sure = true;
        _quit.Text = "Avsluta utan att spara?";
    }

    public override void _GuiInput(InputEvent e)
    {
        if (e is InputEventMouseButton { Pressed: true }) Close();
        AcceptEvent();
    }
}
