using Godot;

namespace Hallonkriget.Game.View;

/// <summary>
/// Kvarnens vingar: en egen bild som snurrar kring axeln medan kvarnen maler, i tolv bilder per sekund
/// som allt annat. De tar fart när arbetet börjar och rullar ut när det slutar.
/// </summary>
public partial class Vanes : Node2D
{
    /// <summary>Lagom fart, i radianer per sekund: ett varv på sju sekunder.</summary>
    private const float Full = Mathf.Tau / 7;

    private readonly Sprite2D _vanes, _shadow;
    private float _speed, _angle, _clock;

    public bool Turning { get; set; }

    /// <summary>Var kvarnen står i världen, för vinden.</summary>
    public Vector2 At { get; init; }

    /// <summary>at är axeln och front husväggens fot, som vingarna sorteras strax framför.</summary>
    public Vanes(Texture2D picture, Vector2 at, float front)
    {
        Position = new Vector2(at.X, front + 0.5f);
        var hub = at - Position;
        AddChild(_shadow = new Sprite2D { Texture = picture, Scale = Vector2.One * 0.5f, Position = hub + new Vector2(6, 9), Modulate = new Color(0.12f, 0.08f, 0.12f, 0.2f) });
        AddChild(_vanes = new Sprite2D { Texture = picture, Scale = Vector2.One * 0.5f, Position = hub });
    }

    /// <summary>Huset är taget: samma bleka färg som det.</summary>
    public Color Tone { set => _vanes.Modulate = value; }

    /// <summary>Redan i gång när spelet börjar visas.</summary>
    public void StartAtOnce(float angle)
    {
        _angle = angle;
        _speed = Full;
        Turn();
    }

    /// <summary>En knuff. Svarar hur fort de går, i gånger det vanliga.</summary>
    public float Push()
    {
        _speed = Mathf.Min(_speed + Full * 1.5f, Full * 9);
        return _speed / Full;
    }

    public void Advance(float seconds)
    {
        // I en by går den nästan dubbelt så fort som i lä. Efter en knuff rullar den länge.
        _speed = Mathf.MoveToward(_speed, Turning ? Full * (0.7f + 0.9f * Wind.At(At)) : 0, seconds * Mathf.Max(Full, _speed * 0.8f) / 4);
        if (_speed <= 0) return;
        _angle = Mathf.PosMod(_angle + _speed * seconds, Mathf.Tau);
        _clock += seconds * Klippdocka.Fps;
        if (_clock < 1) return;
        _clock -= (int)_clock;
        Turn();
    }

    private void Turn() => _vanes.Rotation = _shadow.Rotation = _angle;
}
