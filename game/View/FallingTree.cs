using Godot;

namespace Hallonkriget.Game.View;

/// <summary>En gran som har fällts: den lutar, faller från den som högg, slår i och ligger kvar en stund innan den kapas och är borta.</summary>
public partial class FallingTree : Node2D
{
    private const float Fall = 1.15f, Lie = 2.4f, Fade = 0.8f, Flat = 1.5f;

    private readonly Sprite2D _tree;
    private readonly WorldView _world;
    private readonly int _side;
    private readonly float _tall;
    private float _age, _clock;
    private readonly Vector2 _foot;
    private bool _down;

    /// <summary>tree är trädet där det stod. Det ritas om som stubbe; här används dess bild.</summary>
    public FallingTree(Sprite2D tree, int side, WorldView world)
    {
        (_side, _world) = (side, world);
        _tree = new Sprite2D { Texture = tree.Texture, RegionEnabled = true, RegionRect = tree.RegionRect, Centered = false, Offset = tree.Offset, Scale = tree.Scale, Modulate = tree is TintedSprite tinted ? tinted.Tone with { A = 1 } : Colors.White };
        // Trädet faller stelt: vinden får inte tag i det längre
        _tall = tree.RegionRect.Size.Y * tree.Scale.Y;
        _foot = tree.Position;
        // Stubben står på samma ställe och ska ritas framför, så djupet är en hårsmån mindre än stubbens. Själva bilden ligger högre upp.
        Position = tree.Position - new Vector2(0, 0.5f);
        _tree.Position = new Vector2(0, -4.5f);
        AddChild(_tree);
    }

    /// <summary>
    /// Slagskuggan, från samma fot och lika lång som när trädet stod. En punkt på stammen har kommit så långt åt sidan som trädet
    /// lutar, och det som är kvar av höjden kastar resten. Skuggan svänger alltså in under trädet och ligger där när det har landat.
    /// </summary>
    public void AddCast(Stamps stamps)
    {
        var sun = Sun.Cast;
        if (_tree.Texture != TerrainArt.Tall || sun.Length() < 0.01f) return;
        var (look, own) = Standing.TreeCast(_tree);
        float lean = _tree.Rotation;
        var along = new Vector2(Mathf.Sin(lean), 0) + sun * Mathf.Cos(lean);
        // Faller det mot solen är skuggan som kortast på väg förbi, men aldrig kortare än kronan är tjock.
        float shortest = 0.5f * look.R / look.G;
        if (along.Length() < shortest) along = (along.LengthSquared() < 1e-6f ? Vector2.Up : along.Normalized()) * shortest;
        // Skuggaren lägger ut fyrkanten längs sun. Här vrids den till along och får dess längd; bredden är densamma.
        var turned = new Transform2D(along.Angle(), Vector2.Zero) * Transform2D.Identity.Scaled(new Vector2(along.Length() / sun.Length(), 1)) * new Transform2D(-sun.Angle(), Vector2.Zero);
        // Den som ligger har kronan under sig, och stammen är en bit upp från marken.
        turned.Origin = _foot + sun * (look.R * 0.15f * Mathf.Abs(Mathf.Sin(lean)));
        look.B = 0.49f * (1 - _tree.SelfModulate.A);
        stamps.Add(turned, look, own);
    }

    /// <summary>Svarar false när den är borta.</summary>
    public bool Advance(float seconds)
    {
        // Ljudet börjar när trädet ger sig: det knakar, och dunsen ligger 1,15 sekunder in, när kronan slår i. Går spelet fortare faller
        // trädet fortare, och då börjar ljudet längre in, så att dunsen ändå kommer rätt.
        if (_age == 0 && seconds > 0) Audio.GameAudio.Hear("trad_faller", Position, from: Fall - Fall / _world.Match.Speed);
        _age += seconds;
        _clock += seconds * Klippdocka.Fps;
        if (_age > Fall + Lie + Fade) return false;
        if (_clock < 1) return true;
        _clock -= (int)_clock;
        float t = Mathf.Min(1, _age / Fall);
        float bounce = _age > Fall ? Mathf.Max(0, Mathf.Sin((_age - Fall) * 14)) * Mathf.Exp(-(_age - Fall) * 9) * 0.1f : 0;
        _tree.Rotation = _side * (Flat * Mathf.Pow(t, 2.6f) - bounce);
        _tree.SelfModulate = new Color(1, 1, 1, Mathf.Clamp((Fall + Lie + Fade - _age) / Fade, 0, 1));
        if (_down || _age < Fall) return true;
        _down = true;
        foreach (float along in new[] { 0.3f, 0.55f, 0.72f, 0.95f }) _world.Effects.Puff(Position + new Vector2(_side * _tall * along, 8), 2, 0.55f, exhaust: false);
        return true;
    }
}
