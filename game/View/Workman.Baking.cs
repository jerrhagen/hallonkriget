using Godot;

namespace Hallonkriget.Game.View;

/// <summary>
/// Bagaren vid ugnen. Brödet ligger på spadens blad, och det som är på bladet byts bara inne i ugnen: första varvet in med degen och ut
/// tom, andra varvet in tom och ut med brödet. Vid pallen glider brödet ner i korgen, och nästa deg kommer upp på bladet.
/// </summary>
public partial class Workman
{
    private Node2D? _loaf;

    /// <summary>I varvet: när bladet är i ugnen, och när brödet lämnar bladet och degen kommer.</summary>
    private const float InOven = 0.42f, BreadOff = 0.72f, BreadDown = 0.80f, DoughUp = 0.88f, DoughOn = 0.97f;

    private void Bake(Bench bench)
    {
        float t = Doll.Rounds % 1;
        bool second = (Mathf.FloorToInt(Doll.Rounds) & 1) == 1;
        int on = second switch
        {
            false => t < InOven ? 1 : 0,
            true when t < InOven => 0,
            true when t < BreadOff => 2,
            true => t < DoughOn ? 0 : 1,
        };
        Doll.TakeUp(LifeArt.Held("grissla_" + on));
        if (_loaf is null || bench.Bakes is not { } to) return;
        bool down = second && t is >= BreadOff and < BreadDown, up = second && t is >= DoughUp and < DoughOn;
        _loaf.Visible = down || up;
        if (!_loaf.Visible) return;
        for (int i = 0; i < 2; i++) _loaf.GetChild<Node2D>(i).Visible = i == (down ? 1 : 0);
        var motion = Doll.Find(bench.Motion)!;
        var blade = Doll.ToolAt(bench.Motion, Mathf.Min((int)(t * motion.Frames), motion.Frames - 1), new Vector2(-1.8f, -51) * Bigger) * PersonView.FigureScale;
        blade = Position + Doll.Position + new Vector2(blade.X * bench.Way, blade.Y);
        // Pallen står på marken där den är, och bladet är där hen är
        var pall = down ? to.Bread : to.Dough;
        pall.Y += Lift(_loaf.Position) - Lift(new Vector2(pall.X, _post.At.Y));
        float k = down ? (t - BreadOff) / (BreadDown - BreadOff) : 1 - (t - DoughUp) / (DoughOn - DoughUp);
        var at = blade.Lerp(pall, k) - new Vector2(0, 5 * Mathf.Sin(k * Mathf.Pi)) - _loaf.Position;
        foreach (var child in _loaf.GetChildren()) ((Node2D)child).Position = at;
    }

    /// <summary>Människans spade är större än pysslingens, och brödet med den.</summary>
    private float Bigger => Doll.Figure.Height > 120 ? 1.28f : 1;

    /// <summary>Degen och brödet i luften, en i taget.</summary>
    private Node2D Loaf(Vector2 at)
    {
        var loaf = new Node2D { Position = at, Visible = false };
        for (int i = 0; i < 2; i++)
        {
            var sprite = LifeArt.Node(LifeArt.Get("limpa_" + i));
            sprite.Scale *= Bigger;
            loaf.AddChild(sprite);
        }
        return loaf;
    }
}
