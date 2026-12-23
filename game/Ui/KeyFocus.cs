using System.Collections.Generic;
using Godot;

namespace Hallonkriget.Game.Ui;

/// <summary>
/// Tangentbordet i menyerna: pilarna och tabb går mellan knapparna, och retur eller mellanslag trycker. Knappen man står på
/// är inringad med rödpennan. Den som använder musen ser ingen ring, och då finns heller ingen knapp som mellanslag trycker på.
/// Läggs i roten till en meny; den börjar vid den första knappen.
/// </summary>
public partial class KeyFocus : Node
{
    private static bool _byKey;

    public override void _Input(InputEvent e)
    {
        if (GetParent() is not Control { } root || !root.IsVisibleInTree()) return;
        var owner = GetViewport().GuiGetFocusOwner();
        if (e is InputEventMouseButton { Pressed: false })
        {
            // Ett fält som man skriver i ska få behålla markören.
            _byKey = false;
            // Klicket kan ha bytt sida, och då är knappen redan borta.
            if (owner is BaseButton) Callable.From(() => { if (IsInstanceValid(owner) && owner.IsInsideTree()) owner.ReleaseFocus(); }).CallDeferred();
            return;
        }
        if (e is not InputEventKey { Pressed: true }) return;
        bool moves = e.IsAction("ui_down") || e.IsAction("ui_up") || e.IsAction("ui_left") || e.IsAction("ui_right") || e.IsAction("ui_focus_next") || e.IsAction("ui_focus_prev");
        if (!moves) return;
        _byKey = true;
        if (owner is not null && owner.IsVisibleInTree()) return;
        if (First(root) is not { } first) return;
        first.GrabFocus();
        GetViewport().SetInputAsHandled();
    }

    private static Control? First(Node node)
    {
        foreach (var child in Below(node))
            if (child is BaseButton { Disabled: false, FocusMode: Control.FocusModeEnum.All } b && b.IsVisibleInTree()) return b;
        return null;

        static IEnumerable<Node> Below(Node n)
        {
            foreach (var c in n.GetChildren())
            {
                yield return c;
                foreach (var d in Below(c)) yield return d;
            }
        }
    }

    /// <summary>Rödpennans ring som temats ruta för den knapp som har fokus.</summary>
    public partial class Ring : StyleBox
    {
        public override void _Draw(Rid toCanvasItem, Rect2 rect)
        {
            if (!_byKey) return;
            var points = Style.PencilRing(rect.GetCenter(), rect.Size / 2 + Vector2.One, square: true);
            RenderingServer.CanvasItemAddPolyline(toCanvasItem, points, new[] { new Color(Style.Pencil, 0.9f) }, 2.6f, true);
        }
    }
}
