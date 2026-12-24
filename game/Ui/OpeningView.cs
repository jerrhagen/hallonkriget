using System.Linq;
using Godot;
using Hallonkriget.Game.Net;
using Hallonkriget.Game.View;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Campaign;

namespace Hallonkriget.Game.Ui;

/// <summary>
/// Början på ett uppdrag som handlar om en plats en bit bort, som snåret: kameran visar platsen först och går sedan hem till
/// gården. Matchen står stilla så länge. Ett klick eller en tangent går hem direkt.
/// </summary>
public partial class OpeningView : Node
{
    private const double Still = 2.2, Travel = 1.8;

    private readonly IMatch _match;
    private readonly Camera2D _camera;
    private readonly Vector2 _goal, _home;
    private readonly int _speed;
    private double _time;

    private OpeningView(IMatch match, Camera2D camera, Vector2 goal)
    {
        (_match, _camera, _goal, _home) = (match, camera, goal, camera.Position);
        _speed = match.Speed;
        Name = "Oppning";
    }

    /// <summary>Öppningen för matchen, eller null när målet redan syns hemifrån. Kameran står hemma när den anropas.</summary>
    public static OpeningView? For(IMatch match, Camera2D camera, Vector2 screen)
    {
        if (match.State.TickCount > 0 || match.State.Mission?.Mission.Goals.FirstOrDefault(g => g.Kind == GoalKind.Hold) is not { } hold) return null;
        var goal = WorldView.TileCenter(hold.At) - new Vector2(Hud.PanelWidth / 2 / camera.Zoom.X, 0);
        var away = (goal - camera.Position).Abs() * camera.Zoom.X;
        return away.X < (screen.X - Hud.PanelWidth) / 3 && away.Y < screen.Y / 3 ? null : new OpeningView(match, camera, goal);
    }

    public override void _Ready() => (_match.Speed, _camera.Position) = (0, _goal);

    public override void _Process(double delta)
    {
        // Den första bildrutan är lång, för då laddas allt.
        _time += Mathf.Min(delta, 0.05);
        _camera.Position = _goal.Lerp(_home, (float)Mathf.SmoothStep(0, 1, Mathf.Clamp((_time - Still) / Travel, 0, 1)));
        if (_time >= Still + Travel) Finish();
    }

    public override void _Input(InputEvent e)
    {
        if (e is not (InputEventKey { Pressed: true } or InputEventMouseButton { Pressed: true })) return;
        GetViewport().SetInputAsHandled();
        Finish();
    }

    private void Finish()
    {
        if (IsQueuedForDeletion()) return;
        (_match.Speed, _camera.Position) = (_speed, _home);
        QueueFree();
    }
}
