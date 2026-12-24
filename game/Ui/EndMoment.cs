using System;
using Godot;
using Hallonkriget.Game.Net;

namespace Hallonkriget.Game.Ui;

/// <summary>
/// Ögonblicket före slutscenen: kameran går till platsen där det avgjordes och stannar där en stund, så att det syns
/// vem som står vid dörren. Matchen står stilla tills man har hunnit se dem, för gässen är snart på väg någon annanstans, och fortsätter sedan.
/// Ett klick eller en tangent går vidare. Hud plockar undan gränssnittet så länge, och berättaren säger en rad.
/// </summary>
public partial class EndMoment : Node
{
    /// <summary>Hur länge kameran är på väg, när matchen går vidare och när bilden kommer. Den som just klickade på något ska inte hoppa över det av misstag.</summary>
    private const double Travel = 1.5, Still = 2.8, Total = 7, Least = 1.0;

    /// <summary>Så nära att det går att räkna dem vid dörren.</summary>
    private const float Close = 0.85f;

    private readonly IMatch _match;
    private readonly Camera2D _camera;
    private readonly Vector2 _to, _from;
    private readonly float _zoomFrom;
    private readonly Action _then;
    private double _time;
    private bool _done;

    public EndMoment(IMatch match, Camera2D camera, Vector2 to, Action then)
    {
        _match = match;
        // Huset står ovanför sin dörr.
        (_camera, _to, _then) = (camera, View.Lay.Point(to) + new Vector2(0, -View.WorldView.Tile * 0.8f), then);
        (_from, _zoomFrom) = (camera.Position, camera.Zoom.X);
    }

    public override void _Process(double delta)
    {
        // Noden lever bildrutan ut efter Finish. Då står matchen redan still bakom slutscenen, och ska göra det.
        if (_done) return;
        _time += delta;
        _match.Speed = _time < Still ? 0 : 1;
        float t = (float)Mathf.SmoothStep(0, 1, Math.Min(1, _time / Travel));
        _camera.Zoom = Vector2.One * Mathf.Lerp(_zoomFrom, Close, t);
        _camera.Position = _from.Lerp(_to, t);
        if (_time >= Total) Finish();
    }

    public override void _Input(InputEvent e)
    {
        if (e is not (InputEventKey or InputEventMouseButton)) return;
        GetViewport().SetInputAsHandled();
        if (_time >= Least && e is InputEventKey { Pressed: true, Echo: false } or InputEventMouseButton { Pressed: true }) Finish();
    }

    public void Finish()
    {
        if (_done) return;
        _done = true;
        QueueFree();
        _then();
    }
}
