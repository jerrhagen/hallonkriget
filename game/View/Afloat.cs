using System.Collections.Generic;
using System.Linq;
using Godot;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Game.View;

/// <summary>
/// Det som ligger på tjärnens yta: ringarna runt flötet, efter fisken och grodan, och solglimtarna. Vart och ett sorteras på djupet på sin
/// plats, tillsammans med vassen, folket och husen, så att det som växer eller står framför skymmer det. Det som ligger i ett kar vid ett
/// hus hör till husets bild och ritas av effekterna (Effects.Ripple).
///
/// Med regeln Bara det man ser finns här bara det som syns (Eyesight): fiskarens ringar när fiskaren gör det, och allt annat där någon av
/// de egna ser vattnet. Annars hade ringarna berättat att någon står vid tjärnen.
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
        public Vector2 Ground;
        public Person? Angler;
    }

    private readonly List<Spot> _lit = new();
    private readonly Stack<Spot> _spare = new();
    private readonly Eyesight _eyes;
    private int _glints;

    public Afloat(Eyesight eyes)
    {
        _eyes = eyes;
        (Name, YSortEnabled, TextureFilter) = ("Pa vattnet", true, TextureFilterEnum.LinearWithMipmaps);
    }

    public bool HasRoomForGlint => _glints < MostGlints;

    /// <summary>
    /// En ring som vidgas och bleknar. Runt ett flöte är angler den som fiskar, och from där hen står: ringen har den höjden, för stranden
    /// kan ligga lite högre än vattnet, och flötet hänger i spöet. Annars ligger den på marken där den är.
    /// </summary>
    public void Ring(Vector2 at, float size = 1, Person? angler = null, Vector2? from = null) =>
        Add(EffectArt.Pick("ring", 0), EffectArt.Texture, at, from ?? at, 0.3f * size, size, 1.3f, 0.9f, glints: false, angler);

    /// <summary>En glimt av solen, som tänds och slocknar.</summary>
    public void Glint(Vector2 at, float life, int look)
    {
        if (HasRoomForGlint) Add(LifeArt.Pick("glimt", look), LifeArt.Texture, at, at, 1, 1, life, 0.8f, glints: true);
    }

    private void Add(EffectSprite art, Texture2D sheet, Vector2 at, Vector2 level, float from, float to, float life, float alpha, bool glints, Person? angler = null)
    {
        if (_lit.Count >= Most || !Sees(at, angler)) return;
        if (!_spare.TryPop(out var s)) AddChild(s = new Spot { Centered = false, RegionEnabled = true });
        s.Texture = art.Sheet ?? sheet;
        s.RegionRect = art.Region;
        s.Size = art.Target.Size / art.Region.Size;
        s.Offset = art.Target.Position / s.Size;
        // Strax bakom flötet, som har samma plats på marken
        s.Position = new Vector2(at.X, at.Y - Lay.Height(level) - 0.5f);
        s.Material = glints ? null : Daylight.PeopleMaterial;
        (s.Ground, s.Angler) = (at, angler);
        (s.Age, s.Life, s.From, s.To, s.Alpha, s.Glints) = (0, life, from, to, alpha, glints);
        if (glints) _glints++;
        _lit.Add(s);
        Show(s);
    }

    private bool Sees(Vector2 at, Person? angler) => angler is null ? _eyes.Sees(at) : _eyes.Sees(angler);

    /// <summary>Så många syns fast de inte borde det, för provet (Scenes/Siktprov.cs).</summary>
    internal int Telling => _lit.Count(s => s.Visible && !Sees(s.Ground, s.Angler));

    /// <summary>Efter varje tick: det som gick ur sikte slocknar, också när någon har pausat strax efter.</summary>
    public void Tick()
    {
        if (!_eyes.IsOn) return;
        for (int i = _lit.Count - 1; i >= 0; i--)
            if (!Sees(_lit[i].Ground, _lit[i].Angler)) PutOut(i);
    }

    private void PutOut(int i)
    {
        var s = _lit[i];
        (s.Visible, s.Angler) = (false, null);
        if (s.Glints) _glints--;
        _spare.Push(s);
        _lit.RemoveAt(i);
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
            if ((s.Age += seconds) < s.Life) Show(s);
            else PutOut(i);
        }
    }
}
