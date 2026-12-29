using Godot;

namespace Hallonkriget.Game.Ui;

/// <summary>
/// Det som på en dator är en liten text vid musen (TooltipText), som förklaringarna i Inställningar. Med fingrarna visas den på en lapp
/// ovanför fingret, när man trycker på en rad eller håller kvar på en knapp, tills man trycker nästa gång. Fingers visar den.
/// </summary>
public partial class TouchNote : PanelContainer
{
    private const float TextWidth = 300;
    private readonly Label _text = Style.Text("", Style.SmallSize);

    public TouchNote()
    {
        Visible = false;
        MouseFilter = MouseFilterEnum.Ignore;
    }

    public override void _Ready()
    {
        // Den ligger i ett eget lager och ärver inget tema.
        Theme = Style.Build();
        AddThemeStyleboxOverride("panel", Style.Nine("pratbubbla"));
        AddChild(Style.Wrapped(_text, TextWidth));
    }

    /// <summary>Texten som hör till det man trycker på: dess egen, knappens den ligger i eller det som står på samma rad.</summary>
    public static string TextFor(Control? what)
    {
        for (int up = 0; what is not null && up < 4; up++, what = what.GetParent() as Control)
        {
            if (what.TooltipText != "") return what.TooltipText;
            if (what is not HBoxContainer) continue;
            foreach (var child in what.GetChildren()) if (child is Control { TooltipText: not "" } beside) return beside.TooltipText;
        }
        return "";
    }

    /// <summary>Lägger lappen ovanför fingret. Utan text ligger den undan.</summary>
    public void Show(string text, Vector2 finger)
    {
        Visible = text != "";
        if (!Visible) return;
        _text.Text = Tablet.Words(text);
        Size = Vector2.Zero;
        Size = GetCombinedMinimumSize();
        var screen = GetViewportRect().Size;
        Position = new Vector2(finger.X - Size.X / 2, finger.Y - Size.Y - 34).Clamp(new Vector2(4, 4), screen - Size - new Vector2(4, 4));
    }
}
