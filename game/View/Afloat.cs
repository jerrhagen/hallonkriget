using System.Collections.Generic;
using Godot;

namespace Hallonkriget.Game.View;

/// <summary>
/// Det som ligger på tjärnens yta: ringarna runt flötet, efter fisken och grodan, och solglimtarna. Vart och ett sorteras på djupet på sin
/// plats, tillsammans med vassen, folket och husen, så att det som växer eller står framför skymmer det. Det som ligger i ett kar vid ett
/// hus hör till husets bild och ritas av effekterna (Effects.Ripple).
///
/// Bilderna används om igen: motorn räknar om ordningen för alla syskon när ett läggs till, och en ring varar bara en dryg sekund.
/// </summary>
public partial class Afloat : Node2D, Lay.IDrawsWholeMap
{
    private const int MostGlints = 16, Most = 80;

    private sealed partial class Spot : Sprite2D
    {
        public float Age, Life, From, To, Alpha;
        public Vector2 Size;
        public bool Glints;
    }

    private readonly List<Spot> _lit = new();
    private readonly Stack<Spot> _spare = new();
    private int _glints;

    public Afloat()
    {
        (Name, YSortEnabled, TextureFilter) = ("Pa vattnet", true, TextureFilterEnum.LinearWithMipmaps);
    }

    public bool HasRoomForGlint => _glints < MostGlints;

    /// <summary>
    /// En ring som vidgas och bleknar. from är den på marken vars höjd den ska ha: fiskaren står på stranden, som kan ligga lite högre än
    /// vattnet, och flötet hänger i spöet. Utan from ligger den på marken där den är.
    /// </summary>
    public void Ring(Vector2 at, float size = 1, Vector2? from = null) =>
        Add(EffectArt.Pick("ring", 0), EffectArt.Texture, at, from ?? at, 0.3f * size, size, 1.3f, 0.9f, glints: false);

    /// <summary>En glimt av solen, som tänds och slocknar.</summary>
    public void Glint(Vector2 at, float life, int look)
    {
        if (HasRoomForGlint) Add(LifeArt.Pick("glimt", look), LifeArt.Texture, at, at, 1, 1, life, 0.8f, glints: true);
    }

    private void Add(EffectSprite art, Texture2D sheet, Vector2 at, Vector2 level, float from, float to, float life, float alpha, bool glints)
    {
        if (_lit.Count >= Most) return;
        if (!_spare.TryPop(out var s)) AddChild(s = new Spot { Centered = false, RegionEnabled = true });
        s.Texture = art.Sheet ?? sheet;
        s.RegionRect = art.Region;
        s.Size = art.Target.Size / art.Region.Size;
        s.Offset = art.Target.Position / s.Size;
        // Strax bakom flötet, som har samma plats på marken
        s.Position = new Vector2(at.X, at.Y - Lay.Height(level) - 0.5f);
        s.Material = glints ? null : Daylight.PeopleMaterial;
        (s.Age, s.Life, s.From, s.To, s.Alpha, s.Glints) = (0, life, from, to, alpha, glints);
        if (glints) _glints++;
        _lit.Add(s);
        Show(s);
    }

    private static void Show(Spot s)
    {
        float t = s.Age / s.Life;
        s.Scale = s.Size * Mathf.Lerp(s.From, s.To, Mathf.Sqrt(t));
        s.Modulate = new Color(1, 1, 1, s.Alpha * (s.Glints ? Mathf.Sin(t * Mathf.Pi) : 1 - Mathf.SmoothStep(0.55f, 1, t)));
        s.Visible = true;
    }

    public void Advance(float seconds)
    {
        if (seconds <= 0) return;
        for (int i = _lit.Count - 1; i >= 0; i--)
        {
            var s = _lit[i];
            if ((s.Age += seconds) < s.Life)
            {
                Show(s);
                continue;
            }
            s.Visible = false;
            if (s.Glints) _glints--;
            _spare.Push(s);
            _lit.RemoveAt(i);
        }
    }
}
