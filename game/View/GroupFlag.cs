using Godot;
using Hallonkriget.Sim;

namespace Hallonkriget.Game.View;

/// <summary>
/// En flagga på en stång: gruppens vid ledaren, eller den som hissas vid ett hus som håller på att tas.
/// Torpets är en trekantig vimpel och Storgårdens en tvåtungad fana, i spelarens färg.
/// </summary>
public partial class GroupFlag : Node2D
{
    private const float Pole = 75, Cloth = 19;

    private readonly EffectSprite[] _cloth;
    private readonly Color _color;
    private float _clock, _raised = 1;
    private int _frame;
    private float _pace = 5, _dip;

    public GroupFlag(Faction faction, Color color, float phase)
    {
        TextureFilter = TextureFilterEnum.LinearWithMipmaps;
        Material = Daylight.PeopleMaterial;
        _cloth = EffectArt.All(faction == Faction.Storgarden ? "vimpel_storgarden" : "vimpel_torpet");
        _color = color;
        _clock = phase * 3;
    }

    /// <summary>Hur högt duken är hissad, 0–1.</summary>
    public float Raised
    {
        get => _raised;
        set
        {
            if (Mathf.IsEqualApprox(_raised, value)) return;
            _raised = value;
            QueueRedraw();
        }
    }

    /// <summary>Vimpeln går ner en bit och upp igen: ordern är hörd.</summary>
    public void Dip() => _dip = 1;

    public void Advance(float seconds)
    {
        if (_dip > 0)
        {
            _dip = Mathf.Max(0, _dip - seconds * 2.5f);
            QueueRedraw();
        }
        _clock += seconds * _pace;
        int frame = (int)_clock % _cloth.Length;
        if (frame == _frame) return;
        _frame = frame;
        _pace = 2 + 7 * Wind.At(GlobalPosition);
        QueueRedraw();
    }

    /// <summary>
    /// Vimpeln flyger åt vindens håll men blir aldrig smal eller hängande: spelaren ska kunna läsa vems grupp det är också en stilla kväll.
    /// </summary>
    private static float Way => Wind.Heading.X < 0 ? -1 : 1;

    public override void _Draw()
    {
        EffectArt.Draw(this, EffectArt.Get("stang"), Colors.White);
        DrawSetTransform(new Vector2(1, -Cloth - 2 - (Pole - Cloth - 4) * _raised + 26 * Mathf.Sin(_dip * _dip * Mathf.Pi)), 0, new Vector2(Way, 1));
        EffectArt.Draw(this, _cloth[_frame], _color);
    }
}
