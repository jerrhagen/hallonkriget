using System.Collections.Generic;
using Godot;

namespace Hallonkriget.Game.View;

/// <summary>
/// Ett djur som hör till ett hus och går omkring på gården eller i hagen: några steg, en stund med
/// nosen i backen, några steg till. Bara utseende; simuleringen vet inget om det.
/// </summary>
public partial class YardAnimal : Node2D
{
    private readonly Klippdocka _doll;
    private readonly float _front, _speed;
    private readonly IReadOnlyList<YardAnimal>? _herd;
    private readonly Rect2[] _clear;
    private Rect2 _area;
    private TileRandom _random;
    private Vector2 _at, _goal;
    private float _wait;

    public string Figure { get; }

    /// <summary>Gårdens färg, på det djuret har om halsen.</summary>
    public Color Team { init => _doll.Team = value; }

    /// <summary>
    /// front är husväggens fot: djuret sorteras alltid framför den, också långt in i en hage. herd är de andra i hagen, och det går bra
    /// att de blir fler sedan. clear är där någon arbetar: dit går inget djur av sig självt.
    /// </summary>
    public YardAnimal(string figure, Rect2 area, float front, int seed, IReadOnlyList<YardAnimal>? herd = null, Rect2[]? clear = null)
    {
        Figure = figure;
        _herd = herd;
        _clear = clear ?? System.Array.Empty<Rect2>();
        _area = area;
        _front = front;
        _random = new TileRandom(seed, figure.Length, 60);
        _doll = new Klippdocka(figure) { Scale = Vector2.One * PersonView.ScaleOf(figure) };
        _doll.SetPhase(_random.Next());
        _speed = figure.StartsWith("hon") ? 30 : figure is "ko" or "sugga" ? 14 : 20;
        AddChild(_doll);
        _at = _goal = Spot();
        Stop();
        Place();
    }

    /// <summary>En ledig fläck i hagen, så att de inte ställer sig i varandra. Är det trångt blir det den som har mest plats.</summary>
    private Vector2 Spot()
    {
        var (best, room) = (_area.Position, -1f);
        for (int i = 0; i < 10 && room < Elbow; i++)
        {
            var spot = _area.Position + new Vector2(_random.Next() * _area.Size.X, _random.Next() * _area.Size.Y);
            float free = System.Array.Exists(_clear, c => c.HasPoint(spot)) ? -0.5f : float.MaxValue;
            foreach (var other in _herd ?? System.Array.Empty<YardAnimal>())
                if (other != this) free = Mathf.Min(free, ((other._goal - spot) * new Vector2(1, Behind)).Length());
            if (free > room) (best, room) = (spot, free);
        }
        return best;
    }

    /// <summary>Så långt håller de ifrån varandra, i världspixlar. Den som står lite bakom en annan syns ändå, så djupet räknas mer.</summary>
    private const float Elbow = 46, Behind = 2.2f;

    /// <summary>Dörren gick upp, eller någon kom för nära: djuret springer iväg med en gång.</summary>
    public void Hurry()
    {
        if (_wait > 0) _wait = 0.01f;
        _hurry = 1.6f;
    }

    private float _hurry, _hop, _bite;

    /// <summary>Var det står, räknat från huset, och hur högt det är.</summary>
    public Vector2 At => _at;
    public float Tall => _doll.Figure.Height * _doll.Scale.Y;

    /// <summary>Någon petade på det: det hoppar till och tittar dit.</summary>
    public void Poke(Vector2 from)
    {
        _hop = 1;
        _hurry = 0;
        _wait = 1.6f;
        _doll.Play("vila");
        _doll.Face(new Vector2(from.X - _at.X, 0));
    }

    /// <summary>Står still här, vänt åt det hållet, så länge någon mjölkar eller klipper det.</summary>
    public (Vector2 At, int Way)? Post { get; set; }

    /// <summary>Är framme där det ska stå.</summary>
    public bool IsPosted => Post is { } post && _at.DistanceTo(post.At) < 1;

    private bool _new = true;

    private float StandAtPost(Vector2 post, int way, float seconds)
    {
        // Det som just har kommit in i bild stod där redan
        if (_new) _at = post;
        _goal = post;
        float step = Mathf.Min(_speed * 2 * seconds, _at.DistanceTo(post));
        _at = _at.MoveToward(post, step);
        if (step > 0.01f)
        {
            _doll.Face(post - _at + new Vector2(way * 0.1f, 0));
            _doll.Walk();
        }
        else
        {
            _doll.Face(new Vector2(way, 0));
            _doll.Play("vila");
        }
        _wait = 1;
        Place();
        return step;
    }

    /// <summary>Stannar där det är så länge, i den här rörelsen.</summary>
    public void Stay(string motion, float seconds)
    {
        _wait = seconds;
        _doll.Play(motion);
    }

    /// <summary>Det som djuret är ute efter, räknat från huset. Två rutor utanför hagen ger det upp.</summary>
    public Vector2? Prey { get; set; }

    /// <summary>Är nära nog att nypa.</summary>
    public event System.Action? Bit;

    private float Chase(Vector2 prey, float seconds)
    {
        var reach = _area.Grow(WorldView.Tile * 1.6f);
        _goal = prey.Clamp(reach.Position, reach.End);
        _wait = 0.4f;
        _doll.Face(_goal - _at);
        float step = Mathf.Min(150 * seconds, Mathf.Max(0, _at.DistanceTo(_goal) - 24));
        if (step > 0.2f) _doll.Walk();
        else _doll.Play("vila");
        if ((_bite -= seconds) <= 0 && _at.DistanceTo(_goal) < 70)
        {
            _bite = 1.1f;
            _doll.PlayOnce("sla");
            Bit?.Invoke();
        }
        _at = _at.MoveToward(_goal, step);
        Place();
        return step;
    }

    private void Stop()
    {
        _wait = _random.Range(1.5f, 7);
        // Oftast stannar den som den gick, och ibland vänder den sig om efter något
        if (_random.Chance(0.35f)) _doll.Face(new Vector2(_random.Chance(0.5f) ? 1 : -1, 0));
        _doll.Play(_random.Chance(0.6f) ? "ata" : "vila");
    }

    private void Place()
    {
        Position = new Vector2(_at.X, Mathf.Max(_at.Y, _front + 1));
        _doll.Position = _at - Position;
    }

    public void Advance(float seconds)
    {
        float step = 0;
        if (_hop > 0) _hop = Mathf.Max(0, _hop - seconds * 3.2f);
        if (Prey is { } prey) step = Chase(prey, seconds);
        else if (Post is { } post) step = StandAtPost(post.At, post.Way, seconds);
        else if (_wait > 0)
        {
            _wait -= seconds;
            if (_wait <= 0)
            {
                _goal = Spot();
                _doll.Face(_goal - _at);
                _doll.Walk();
            }
        }
        else
        {
            _hurry -= seconds;
            step = Mathf.Min(_speed * (_hurry > 0 ? 3 : 1) * seconds, _at.DistanceTo(_goal));
            _at = _at.MoveToward(_goal, step);
            Place();
            if (_at.DistanceTo(_goal) < 0.5f) Stop();
        }
        _new = false;
        _doll.Position = _at - Position - new Vector2(0, 11 * Mathf.Sin(_hop * Mathf.Pi));
        _doll.Advance(seconds, step / _doll.Scale.X);
    }
}
