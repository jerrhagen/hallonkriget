using Godot;

namespace Hallonkriget.Game.View;

/// <summary>
/// Någon som simuleringen redan har tagit bort: gåsen eller hönan som springer hem, suggan utan ryttare,
/// och traktorn eller katapulten som blir stående. Bara ett efterspel; bleknar bort efter några sekunder.
/// Och cykeln som står på stödet medan cyklisten slåss (Waits): den står kvar tills hen tar den eller lämnar den.
/// </summary>
public partial class Runaway : Node2D
{
    private const float Fade = 1.2f;

    private readonly Klippdocka _doll;
    private readonly Vector2 _velocity;
    private float _left;

    /// <summary>home är vart den springer, eller null för den som blir stående.</summary>
    public Runaway(string figure, Vector2 at, Vector2? home, float speed, float seconds, Color? team = null)
    {
        Position = at;
        _left = seconds;
        _doll = new Klippdocka(figure) { Scale = Vector2.One * PersonView.ScaleOf(figure), Crewless = true, Team = team ?? Colors.White };
        AddChild(_doll);
        if (home is not { } goal || goal.DistanceTo(at) < 8) return;
        _velocity = (goal - at).Normalized() * speed;
        _left = Mathf.Min(seconds, goal.DistanceTo(at) / speed + 0.2f);
        _doll.Face(_velocity);
        _doll.Walk();
    }

    /// <summary>Det på hjul står kvar som det stod: lutat efter backen och vänt åt samma håll.</summary>
    public Klippdocka Stands
    {
        init
        {
            _doll.Transform = value.Transform;
            _doll.FaceLike(value);
        }
    }

    /// <summary>Någon kommer tillbaka till den.</summary>
    public bool Waits { get; set; }

    /// <summary>Ingen kommer tillbaka: den bleknar som allt annat som blir stående.</summary>
    public void Leave() => Waits = false;

    /// <summary>Sitter räfsan på ramen?</summary>
    public bool HasTool
    {
        set => _doll.EmptyHanded = !value;
    }

    public Klippdocka Doll => _doll;

    /// <summary>Svarar false när den är borta.</summary>
    public bool Advance(float seconds)
    {
        if (Waits) return true;
        _left -= seconds;
        Position += _velocity * seconds;
        _doll.Advance(seconds, _velocity.Length() * seconds / _doll.Scale.X * 0.6f);
        Modulate = new Color(1, 1, 1, Mathf.Clamp(_left / Fade, 0, 1));
        return _left > 0;
    }
}
