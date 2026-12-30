using System.Collections.Generic;
using Godot;

namespace Hallonkriget.Game.View;

/// <summary>
/// Under soldaternas fötter: kritringen kring dem i den valda gruppen, och en färgdutt i spelarens färg
/// när kartan ses på så långt håll att figurerna inte längre går att skilja åt.
/// </summary>
public partial class Underfoot : Node2D
{
    /// <summary>Under den här zoomen börjar dutten synas, och vid den andra är den helt målad.</summary>
    private const float DabFrom = 0.46f, DabFull = 0.3f;

    private static readonly Vector2[] Ring = MakeRing();

    private readonly List<(Vector2 At, float Width, Color Color, bool Selected)> _feet = new();
    private float _dab, _thick = 1;
    private bool _drew;

    public Underfoot()
    {
        Name = "Underfot";
        Material = Daylight.Untouched;
        TextureFilter = TextureFilterEnum.LinearWithMipmaps;
    }

    public List<(Vector2 At, float Width, Color Color, bool Selected)> Feet => _feet;

    /// <summary>De som någon annan på samma gård har valt: en streckad ring.</summary>
    public List<(Vector2 At, float Width)> Mates { get; } = new();

    /// <summary>Behövs platserna alls vid den här zoomen?</summary>
    public static bool ShowsDabs(float zoom) => zoom < DabFrom;

    public void Show(float zoom)
    {
        _dab = Mathf.Clamp((DabFrom - zoom) / (DabFrom - DabFull), 0, 1);
        // Kritan blir inte tunnare på skärmen när man zoomar ut.
        _thick = Thick(zoom);
        bool any = _feet.Count > 0 || Mates.Count > 0;
        if (any || _drew) QueueRedraw();
        _drew = any;
    }

    public static float Thick(float zoom) => Mathf.Clamp(0.55f / zoom, 1, 2.5f);

    /// <summary>Hela ringen kring en figurs fötter.</summary>
    public static void Circle(CanvasItem on, Vector2 at, float width, float thick)
    {
        var line = new Vector2[Ring.Length];
        for (int i = 0; i < line.Length; i++) line[i] = at + Ring[i] * width * (1 + (thick - 1) * 0.4f);
        ChalkRing.Stroke(on, line, thick * 0.75f);
    }

    /// <summary>En ring dragen med krita för hand: lite ojämn, och ändarna går om varandra.</summary>
    private static Vector2[] MakeRing()
    {
        var r = new TileRandom(3, 7, 61);
        var points = new Vector2[30];
        for (int i = 0; i < points.Length; i++)
        {
            float a = i * Mathf.Tau / 27, size = 1 + r.Range(-0.03f, 0.03f) + (i > 26 ? 0.06f : 0);
            points[i] = new Vector2(Mathf.Cos(a), Mathf.Sin(a) * 0.5f) * size;
        }
        return points;
    }

    public override void _Draw()
    {
        if (_dab > 0)
            foreach (var (at, width, color, _) in _feet)
            {
                float s = width / 50 * (2.1f + _dab * 0.9f);
                DrawSetTransform(at, 0, new Vector2(s, s));
                EffectArt.Draw(this, EffectArt.Get("dutt"), new Color(color, _dab * 0.95f));
            }
        DrawSetTransformMatrix(Transform2D.Identity);
        foreach (var (at, width, _, selected) in _feet)
        {
            if (selected) Circle(this, at, width, _thick);
        }
        foreach (var (at, width) in Mates)
            for (int d = 0; d < 5; d++)
            {
                // Ringen är ett varv på 27 punkter, och sedan går ändarna om varandra. Strecken håller sig till varvet.
                var dash = new Vector2[4];
                for (int j = 0; j < dash.Length; j++) dash[j] = at + Ring[d * 27 / 5 + j] * width * (1 + (_thick - 1) * 0.4f);
                ChalkRing.Stroke(this, dash, _thick * 0.75f);
            }
    }
}
