using Godot;
using Hallonkriget.Game.View;

namespace Hallonkriget.Game;

/// <summary>Pysslingen i stilprovet: bäraren ur riggen, som går av sig själv när noden flyttas.</summary>
public partial class Pyssling : Klippdocka
{
    private Vector2 _last;

    public Pyssling() : base("t_barare") { }

    public override void _Ready() => _last = Position;

    /// <summary>Gå åt höger (1) eller vänster (-1). Noll betyder stå still.</summary>
    public void SetWalking(int direction)
    {
        if (direction == 0) Rest();
        else
        {
            Face(new Vector2(direction, 0));
            Walk();
        }
    }

    public void SetCarryingEgg(bool carrying) => SetGood(carrying ? "agg" : null);

    public override void _Process(double delta)
    {
        Advance((float)delta, Position.DistanceTo(_last));
        _last = Position;
    }
}
