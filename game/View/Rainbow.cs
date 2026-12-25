using Godot;

namespace Hallonkriget.Game.View;

/// <summary>
/// Regnbågen när regnet drar bort (Storm.Bow): en tunn lavering i luften över gården, under regnet och gränssnittet. Den står mitt emot
/// solen och följer den som tittar, som en riktig regnbåge, men trögt: när kartan flyttas blir den efter en bit.
/// Bågen går över bildens övre del och tonar ut mot fötterna, så att mitten av bilden är fri.
/// </summary>
public partial class Rainbow : CanvasLayer
{
    private readonly ColorRect _bow = new() { Name = "Bage", MouseFilter = Control.MouseFilterEnum.Ignore, Visible = false };
    private readonly ShaderMaterial _material = new() { Shader = Pictures.Shader("regnbage") };
    private Vector2 _from;

    /// <summary>Så stor del av kartans rörelse följer den med i, och så långt, i delar av fönstrets höjd.</summary>
    private const float Follows = 0.22f, Farthest = 0.28f;

    public Rainbow()
    {
        (Name, Layer) = ("Regnbage", 2);
        _material.SetShaderParameter("brus", Pictures.Get("res://art/terrain/mark_brus.png"));
        _bow.Material = _material;
        _bow.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        AddChild(_bow);
    }

    public void Show(Vector2 screen, Vector2 middle, float zoom)
    {
        var (strength, sun) = Daylight.Bow;
        if (strength > 0 && !_bow.Visible) _from = middle;
        _bow.Visible = strength > 0;
        if (!_bow.Visible) return;
        var shift = (_from - middle) * zoom * Follows / screen.Y;
        _material.SetShaderParameter("styrka", strength);
        _material.SetShaderParameter("bredd", screen.X / screen.Y);
        // Solen i väster ger en båge i öster
        _material.SetShaderParameter("mitt", new Vector2(screen.X / screen.Y * (0.5f - 0.17f * sun), 1.14f) + shift.Clamp(-Vector2.One * Farthest, Vector2.One * Farthest));
    }
}
