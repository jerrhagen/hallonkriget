using System.Linq;
using Godot;

namespace Hallonkriget.Game.Ui;

/// <summary>
/// Lappen under raden överst när spelet står still, så att den som har råkat pausa ser det och vet hur man fortsätter. På en
/// surfplatta är lappen själv knappen. Den säger också att order går att ge under tiden: de ligger i matchens kö och körs när spelet går igen.
/// </summary>
public partial class PauseSign : PanelContainer
{
    private readonly Hud _hud;
    private readonly Label _text = Style.Small("");
    private (float Room, bool Watches)? _said;

    public PauseSign(Hud hud)
    {
        _hud = hud;
        Visible = false;
        MouseFilter = Tablet.IsOn ? MouseFilterEnum.Stop : MouseFilterEnum.Ignore;
        Place();
    }

    private static float Top => Tablet.IsOn ? 72 : 58;

    internal void Place() => Position = new Vector2(Hud.MapLeft + 10, Top);

    public override void _Ready()
    {
        AddThemeStyleboxOverride("panel", Style.Nine("pratbubbla"));
        var row = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        row.AddThemeConstantOverride("separation", 8);
        AddChild(row.With(Style.Text("Paus", Style.HeadSize, Style.Red, Style.Head), _text));
    }

    public override void _GuiInput(InputEvent e)
    {
        if (e is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true }) _hud.TogglePause();
    }

    public override void _Process(double delta)
    {
        Visible = _hud.Match is { Speed: 0, IsNetwork: false } && !_hud.IsReplay && !_hud.Blocked && !_hud.NewsOpen && !_hud.IsOpening;
        if (!Visible) return;
        Say(_hud.CornerLeft - Position.X - 6, _hud.Player.Defeated);
        // Berättarens rad ligger ovanpå och täckte det som står här. Så länge den syns står lappen under den, och under larmen.
        Position = new Vector2(Position.X, Mathf.Max(Top, _hud.NarratorBottom + 4));
    }

    /// <summary>
    /// Den som är ute ur matchen tittar bara på och har inga order att ge. Är det trångt bredvid lappen uppe till höger, som på en telefon
    /// eller med stort gränssnitt, blir det två rader, och räcker inte det står bara hur man fortsätter.
    /// </summary>
    private void Say(float room, bool watches)
    {
        if ((room, watches) == _said) return;
        _said = (room, watches);
        string how = Tablet.Say("Mellanslag fortsätter", "Tryck här för att fortsätta");
        const string orders = "Du kan ge order under tiden.";
        // Den längsta som får plats. Hur man fortsätter står där alltid.
        var texts = watches ? new[] { how } : new[] { $"{how}. {orders}", $"{how}.\n{orders}", how };
        foreach (string text in Phone.IsOn ? texts.Skip(texts.Length - 2) : texts)
        {
            _text.Text = text;
            if (GetCombinedMinimumSize().X <= room) break;
        }
        Size = Vector2.Zero;
    }
}
