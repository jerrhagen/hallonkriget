using Godot;

namespace Hallonkriget.Game.Ui;

/// <summary>
/// En rityta under resten av MapOverlay som ligger kvar mellan bildrutorna, för det som ändras sällan: vägarna som väntar (StakedOut) och
/// strecket runt snåret. Den som äger den säger till med Clear när något har ändrats, ritar i Ink och lägger det på ytan med Leave.
/// </summary>
public sealed class KeptInk
{
    public readonly Rid Item = RenderingServer.CanvasItemCreate();
    public readonly InkBatch Ink = new();

    /// <summary>order: ytorna och noderna under ritas i den ordningen, och noderna har noll och uppåt.</summary>
    public KeptInk(CanvasItem under, int order)
    {
        RenderingServer.CanvasItemSetParent(Item, under.GetCanvasItem());
        RenderingServer.CanvasItemSetDrawBehindParent(Item, true);
        RenderingServer.CanvasItemSetUseParentMaterial(Item, true);
        RenderingServer.CanvasItemSetDrawIndex(Item, order);
        RenderingServer.CanvasItemSetDefaultTextureFilter(Item, RenderingServer.CanvasItemTextureFilter.LinearWithMipmaps);
        RenderingServer.CanvasItemSetDefaultTextureRepeat(Item, RenderingServer.CanvasItemTextureRepeat.Enabled);
    }

    public void Clear() => RenderingServer.CanvasItemClear(Item);

    public void Leave() => Ink.Leave(Item);

    public void Free() => RenderingServer.FreeRid(Item);
}
