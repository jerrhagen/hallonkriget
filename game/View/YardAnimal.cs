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
    private Rect2 _area;
    private TileRandom _random;
    private Vector2 _at, _goal;
    private float _wait;

    public string Figure { get; }

    /// <summary>Gårdens färg, på det djuret har om halsen.</summary>
    public Color Team { init => _doll.Team = value; }

    /// <summary>front är husväggens fot: djuret sorteras alltid framför den, också långt in i en hage.</summary>
    public YardAnimal(string figure, Rect2 area, float front, int seed)
    {
        Figure = figure;
        _area = area;
        _front = front;
        _random = new TileRandom(seed, figure.Length, 60);
        _doll = new Klippdocka(figure) { Scale = Vector2.One * PersonView.ScaleOf(figure) };
        _doll.SetPhase(_random.Next());
        _speed = figure.StartsWith("hon") ? 30 : figure is "ko" or "sugga" ? 14 : 20;
        AddChild(_doll);
        _at = Spot();
        Stop();
        Place();
    }

    private Vector2 Spot() => _area.Position + new Vector2(_random.Next() * _area.Size.X, _random.Next() * _area.Size.Y);

    /// <summary>Dörren gick upp, eller någon kom för nära: djuret springer iväg med en gång.</summary>
    public void Hurry()
    {
        if (_wait > 0) _wait = 0.01f;
        _hurry = 1.6f;
    }

    private float _hurry;

    private void Stop()
    {
        _wait = _random.Range(1.5f, 7);
        _doll.Face(new Vector2(_random.Chance(0.5f) ? 1 : -1, 0));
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
        if (_wait > 0)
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
        _doll.Advance(seconds, step / _doll.Scale.X);
    }
}
