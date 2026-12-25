using System.Linq;
using Godot;
using Hallonkriget.Game.Net;
using Hallonkriget.Game.View;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Campaign;
using Hallonkriget.Sim.Map;

namespace Hallonkriget.Game.Ui;

/// <summary>
/// Början på en match: kameran visar det som den handlar om och går sedan hem till gården. I en vanlig match är det
/// hallonsnåret mitt på kartan, sett en bit ifrån så att man känner igen kartan, och i ett uppdrag platsen man ska hålla.
/// Matchen står stilla så länge. Ett klick eller en tangent går hem direkt. Mot andra finns den inte: där går tiden, den som
/// har en långsam dator är inte framme när matchen börjar, och lobbyns karta har redan visat var snåret ligger.
/// </summary>
public partial class OpeningView : Node
{
    private const double Still = 2.0, Travel = 2.2;

    /// <summary>Så mycket längre bort står kameran vid snåret än hemma, och så stor del av vyn får snåret högst fylla.</summary>
    private const float Wide = 0.72f, Fills = 0.8f;

    private readonly IMatch _match;
    private readonly Camera2D _camera;
    private readonly Vector2 _goal, _home;
    private readonly float _far, _near;
    private readonly int _speed;
    private double _time;
    private int _frames;

    /// <summary>goal och hemmet är mitt på den del av kartan som syns bredvid panelen, så att de går att blanda fast zoomen ändras.</summary>
    private OpeningView(IMatch match, Camera2D camera, Vector2 goal, float far)
    {
        (_match, _camera, _goal, _near, _far) = (match, camera, goal, camera.Zoom.X, far);
        _home = camera.Position + Beside(_near);
        _speed = match.Speed;
        Name = "Oppning";
    }

    /// <summary>Öppningen för matchen, eller null när målet redan syns hemifrån. Kameran står hemma när den anropas.</summary>
    public static OpeningView? For(IMatch match, Camera2D camera, Vector2 screen)
    {
        var state = match.State;
        if (state.TickCount > 0 || match.IsNetwork) return null;
        Vector2 ground;
        if (state.Mission is { } mission)
        {
            if (mission.Mission.Goals.FirstOrDefault(g => g.Kind == GoalKind.Hold) is not { } hold) return null;
            ground = WorldView.TileCenter(hold.At);
        }
        else if (state.Thicket is { } t) ground = (WorldView.TileCenter(new TilePoint(t.X0, t.Y0)) + WorldView.TileCenter(new TilePoint(t.X1, t.Y1))) / 2;
        else return null;
        float zoom = camera.Zoom.X, far = zoom;
        if (state.Mission is null && state.Thicket is { } wide)
            far = Mathf.Min(zoom * Wide, Fills / WorldView.Tile * Mathf.Min((screen.X - Hud.PanelWidth) / (wide.X1 - wide.X0 + 1), screen.Y / (wide.Y1 - wide.Y0 + 1)));
        var goal = Lay.Point(ground);
        var away = (goal - camera.Position - Beside(zoom)).Abs() * zoom;
        if (away.X < (screen.X - Hud.PanelWidth) / 3 && away.Y < screen.Y / 3) return null;
        return new OpeningView(match, camera, goal, far);
    }

    private static Vector2 Beside(float zoom) => new(Hud.PanelWidth / 2 / zoom, 0);

    public override void _Ready()
    {
        _match.Speed = 0;
        Show(0);
        // Gånglåten kommer när kameran börjar gå hem.
        Audio.GameAudio.Instance?.MusicIn(Still);
    }

    public override void _Process(double delta)
    {
        // De första bildrutorna är långa, för då laddas allt. Sedan gäller klockan, också på en långsam dator.
        _time += Mathf.Min(delta, _frames++ < 4 ? 0.05 : 0.5);
        Show((float)Mathf.SmoothStep(0, 1, Mathf.Clamp((_time - Still) / Travel, 0, 1)));
        if (_time >= Still + Travel) Finish();
    }

    /// <summary>Kameran så här långt på väg hem, 0 till 1.</summary>
    private void Show(float way)
    {
        float zoom = _far * Mathf.Pow(_near / _far, way);
        _camera.Zoom = Vector2.One * zoom;
        _camera.Position = _goal.Lerp(_home, way) - Beside(zoom);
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
        _match.Speed = _speed;
        Show(1);
        QueueFree();
    }
}
