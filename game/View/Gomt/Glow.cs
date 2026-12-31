using Godot;

namespace Hallonkriget.Game.View;

/// <summary>
/// Skenet runt något litet som lyser: lyktan, luciakronan, månen av papper, skalan på radion. Det syns bara när det är mörkt.
/// Hur mörkt det är säger klockan (Daylight). Skenet ligger ovanpå allt på kartan, på Layer, och materialet är utan
/// ljussättning, så att nattens ton inte släcker det.
/// </summary>
public sealed partial class Glow : Sprite2D
{
    private static readonly CanvasItemMaterial Shine = new() { BlendMode = CanvasItemMaterial.BlendModeEnum.Add, LightMode = CanvasItemMaterial.LightModeEnum.Unshaded };
    private static readonly GradientTexture2D Soft = new()
    {
        Width = 128, Height = 128, Fill = GradientTexture2D.FillEnum.Radial, FillFrom = new Vector2(0.5f, 0.5f), FillTo = new Vector2(1, 0.5f),
        Gradient = new Gradient { Offsets = new[] { 0, 0.12f, 0.45f, 1 }, Colors = new[] { new Color(1, 1, 1), new Color(1, 1, 1, 0.62f), new Color(1, 1, 1, 0.17f), new Color(1, 1, 1, 0) } },
    };

    /// <summary>Stearinljus och fotogen, och solen på något som är mycket högt upp.</summary>
    public static readonly Color Flame = new(1, 0.72f, 0.34f), Sun = new(0.86f, 0.93f, 1);

    /// <summary>Lagret som skenet ritas på.</summary>
    public const int Layer = 60;

    private readonly float _strength, _flicker, _phase;
    private bool _lit;

    /// <summary>Hur mörkt det är, 0 till 1.</summary>
    public static float Darkness => Daylight.Darkness;

    /// <summary>Är det mörkt nog för dem som kommer på natten? Den som har valt alltid dag får se dem ändå.</summary>
    public static bool IsNight => Darkness > 0.6f || Daylight.Still;

    /// <summary>radius är i pixlar i noden den hänger i. flicker är hur mycket lågan fladdrar.</summary>
    public Glow(Vector2 at, float radius, Color color, float strength = 0.6f, float flicker = 0.12f)
    {
        (Position, Scale, Texture, Material) = (at, Vector2.One * radius / 64, Soft, Shine);
        (_strength, _flicker, _phase) = (strength, flicker, at.X * 0.37f + radius);
        Modulate = color with { A = 0 };
        (Visible, ZIndex, ZAsRelative) = (false, Layer, false);
    }

    public override void _Process(double delta)
    {
        // På dagen är det mörkt i alla, och de är många: motorn får bara veta när de tänds och släcks
        bool lit = Darkness > 0.01f;
        if (lit != _lit) Visible = _lit = lit;
        if (!lit) return;
        float t = Wind.Time * 7 + _phase, flame = 1 - _flicker * (0.5f + 0.3f * Mathf.Sin(t) + 0.2f * Mathf.Sin(t * 2.7f));
        Modulate = Modulate with { A = _strength * flame * Darkness };
    }
}
