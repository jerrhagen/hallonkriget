using Godot;

namespace Hallonkriget.Game.View;

/// <summary>
/// Skenet runt något litet som lyser: lyktan, luciakronan, månen av papper, skalan på radion. Det syns bara när det är mörkt.
/// Dygnets ljus (F15) sätter Darkness i varje bildruta, 0 mitt på dagen och 1 när det är som mörkast, och behöver inte veta
/// mer om det gömda. Skenet läggs på efter mörkret, hur det än görs: det ligger på Layer, ovanför en mörk hinna på ett lägre
/// lager, och materialet är utan ljussättning, så att en CanvasModulate inte släcker det.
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

    /// <summary>Lagret som skenet ritas på. Mörkret ska ligga under det.</summary>
    public const int Layer = 60;

    private readonly float _strength, _flicker, _phase;

    /// <summary>Hur mörkt det är, 0 till 1.</summary>
    public static float Darkness { get; set; }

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
        Visible = Darkness > 0.01f;
        if (!Visible) return;
        float t = Wind.Time * 7 + _phase, flame = 1 - _flicker * (0.5f + 0.3f * Mathf.Sin(t) + 0.2f * Mathf.Sin(t * 2.7f));
        Modulate = Modulate with { A = _strength * flame * Darkness };
    }
}

/// <summary>
/// Natt för den som granskar det gömda (--morker=0.7): en blå hinna över det som syns. En CanvasModulate räcker inte, för
/// marken, skogen och tvätten har egna skuggare utan ljussättning och förblir ljusa. Ersätts av dygnets ljus i F15.
/// </summary>
public sealed partial class Dusk : Node2D
{
    private readonly Secrets _all;

    public Dusk(Secrets all)
    {
        (_all, ZIndex, ZAsRelative) = (all, Glow.Layer - 1, false);
        Material = new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Mul };
    }

    public override void _Process(double delta) => QueueRedraw();
    public override void _Draw() => DrawRect(_all.View.Grow(400), Colors.White.Lerp(new Color(0.24f, 0.30f, 0.50f), Glow.Darkness));
}
