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
    private float _pace = 5;

    public GroupFlag(Faction faction, Color color, float phase)
    {
        TextureFilter = TextureFilterEnum.LinearWithMipmaps;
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

    public void Advance(float seconds)
    {
        _clock += seconds * _pace;
        int frame = (int)_clock % _cloth.Length;
        if (frame == _frame) return;
        _frame = frame;
        _pace = 2.5f + 5 * Wind.At(GlobalPosition);
        QueueRedraw();
    }

    public override void _Draw()
    {
        EffectArt.Draw(this, EffectArt.Get("stang"), Colors.White);
        DrawSetTransform(new Vector2(1, -Cloth - 2 - (Pole - Cloth - 4) * _raised));
        EffectArt.Draw(this, _cloth[_frame], _color);
    }
}
