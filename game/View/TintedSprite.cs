using Godot;

namespace Hallonkriget.Game.View;

/// <summary>
/// En bild med en egen ton, som granarna i ett bestånd. Används i stället för Modulate där många står tillsammans: motorn
/// ritar grannar ur samma ark i ett svep, men bryter det för varje nod vars Modulate skiljer sig. En ton i själva
/// ritkommandot bryter det inte. På långt håll var det skillnaden mellan ett ritanrop per gran och ett för hela skogen.
/// </summary>
public partial class TintedSprite : Sprite2D
{
    public Color Tone { get; init; } = Colors.White;

    public override void _Draw()
    {
        // Sprite2D har redan ritat sin bild utan ton. Den byts mot samma bild med.
        RenderingServer.CanvasItemClear(GetCanvasItem());
        DrawTextureRectRegion(Texture, new Rect2(Offset, RegionRect.Size), RegionRect, Tone);
    }
}
