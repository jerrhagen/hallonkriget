using Godot;

namespace Hallonkriget.Game;

/// <summary>
/// Skärmtangentbordet på en surfplatta täcker den nedre halvan av skärmen, och där är både inbjudan i lobbyn och fältet man
/// skriver till de andra i. Medan det är uppe flyttas hela bilden så långt att fältet syns ovanför det. Trycken följer med av sig
/// själva, för Godot räknar om dem med samma flytt.
///
/// --skarmtangentbord=0.45 låtsas på en dator att ett tangentbord täcker så stor del av fönstret.
/// </summary>
public sealed partial class ScreenKeyboard : Node
{
    /// <summary>
    /// Så mycket under fältet ska synas ovanför tangentbordet: där sitter knappen som hör till, Anslut. På en telefon ligger den bredvid
    /// fältet, och varje rad ovanför som får plats behövs: skärmen är låg.
    /// </summary>
    private static readonly float Below = Phone.IsOn ? 8 : 62;

    private readonly float _pretended = Arguments.Parse().TryGetValue("skarmtangentbord", out var part) ? float.Parse(part, System.Globalization.CultureInfo.InvariantCulture) : 0;
    private static readonly bool Exists = DisplayServer.HasFeature(DisplayServer.Feature.VirtualKeyboard);
    private float _lift;

    /// <summary>Någon skriver i ett fält, och tangentbordet är uppe.</summary>
    public static bool IsUp { get; private set; }

    public override void _Ready()
    {
        Name = "Skarmtangentbord";
        ProcessMode = ProcessModeEnum.Always;
    }

    public override void _Process(double delta)
    {
        var root = GetTree().Root;
        float covered = _pretended > 0 || !Exists ? _pretended : (float)DisplayServer.VirtualKeyboardGetHeight() / root.Size.Y, lift = 0;
        IsUp = covered > 0 && root.GuiGetFocusOwner() is LineEdit or TextEdit;
        if (IsUp && root.GuiGetFocusOwner() is { } field)
            lift = Mathf.Max(0, field.GetGlobalRect().End.Y + Below - root.GetVisibleRect().Size.Y * (1 - covered));
        if (Mathf.IsEqualApprox(lift, _lift)) return;
        _lift = lift;
        root.GlobalCanvasTransform = new Transform2D(0, new Vector2(0, -lift));
    }
}
