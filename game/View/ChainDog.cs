using System;
using Godot;

namespace Hallonkriget.Game.View;

/// <summary>
/// Hunden i sin kedja vid hundkojan. Sitter och vaktar, rusar ut så långt kedjan räcker när simuleringen
/// säger att den biter någon, och går hem när ingen är kvar.
/// </summary>
public partial class ChainDog : Node2D
{
    private const float Run = 330, Trot = 110, Chain = WorldView.Tile * 2.6f;

    private static readonly Color Ink = new("2b2119"), Iron = new("8d9092");

    private readonly Klippdocka _doll;
    private readonly Vector2 _post, _seat;
    private bool _bite;

    /// <summary>post är ringen där bildens kedja slutar och seat var hunden sitter, båda räknat från husets nod.</summary>
    public ChainDog(string figure, Vector2 post, Vector2 seat)
    {
        (_post, _seat) = (post, seat);
        _doll = new Klippdocka(figure) { Scale = Vector2.One * PersonView.ScaleOf(figure) };
        _doll.Hit += () => Bitten?.Invoke();
        _doll.Play("sitta");
        AddChild(_doll);
        Position = seat;
    }

    /// <summary>Den hunden är ute efter, i samma mått som Position, eller null.</summary>
    public Vector2? Prey { get; set; }

    /// <summary>Tänderna är framme.</summary>
    public event Action? Bitten;

    public float Slump { set => _doll.Slump = value; }
    public float Heading => _doll.Mirrored ? -1 : 1;

    public void Bite() => _bite = true;

    public void Advance(float seconds)
    {
        var goal = _seat;
        if (Prey is { } prey)
        {
            float side = prey.X >= Position.X ? -1 : 1;
            goal = prey + new Vector2(side * 30, 1);
            if (goal.DistanceTo(_post) > Chain) goal = _post + (goal - _post).Normalized() * Chain;
        }
        float step = Mathf.Min(Position.DistanceTo(goal), (Prey is null ? Trot : Run) * seconds);
        if (step > 0.4f)
        {
            _doll.Face(goal - Position);
            _doll.Walk();
            Position = Position.MoveToward(goal, step);
        }
        else if (Prey is { } at)
        {
            _doll.Face(new Vector2(at.X - Position.X, 0));
            _doll.Play("vila");
            if (_bite) _doll.Strike();
            _bite = false;
        }
        else
        {
            _bite = false;
            // Hemma sitter den med sidan till, vart den än kom ifrån
            _doll.Face(new Vector2(Heading, 0));
            _doll.Play("sitta");
        }
        _doll.Advance(seconds, step / _doll.Scale.X * 0.7f);
        QueueRedraw();
    }

    public override void _Draw()
    {
        // Kedjan hänger ner i gräset när hunden är nära och spänns när den rusar.
        Vector2 a = _post - Position, b = new(9 * _doll.Nose.X, _doll.Foreshortened ? -21 : -19);
        float slack = Mathf.Clamp(1 - a.DistanceTo(b) / Chain, 0.03f, 1), loose = Mathf.Min(1, 0.25f + a.DistanceTo(b) * 0.012f);
        var line = new Vector2[21];
        for (int i = 0; i < line.Length; i++)
        {
            float t = i / 20f;
            line[i] = a.Lerp(b, t) + new Vector2(Mathf.Sin(t * 9) * 5 * slack, 4 * t * (1 - t) * 26 * Mathf.Min(1, slack * 1.6f)) * loose;
        }
        DrawPolyline(line, Ink, 2.7f, true);
        // På långt håll är en länk mindre än en punkt
        if (Klippdocka.Tiny) return;
        for (int i = 0; i + 1 < line.Length; i++) DrawLine(line[i].Lerp(line[i + 1], 0.12f), line[i].Lerp(line[i + 1], 0.88f), Iron, 1.3f, true);
    }
}
