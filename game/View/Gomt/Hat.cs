using Godot;
using Hallonkriget.Sim.Map;

namespace Hallonkriget.Game.View;

/// <summary>
/// En hatt blåser förbi, och en man springer efter. När byn tar slut ligger den still, precis så länge att han nästan hinner fram.
/// I två matcher av tre, och då två gånger: han är inte färdig med den.
/// </summary>
public sealed class HatSecret : Secret
{
    /// <summary>En by: så många sekunder och så långt. Hatten flyger de första tre fjärdedelarna och ligger sedan.</summary>
    private const float Gust = 4, Reach = 640, Flies = 0.74f;

    private readonly int _first, _again;
    private int _next;
    private Trail? _way;
    private Sprite2D? _hat;
    private SecretDoll? _man;
    private float _clock;

    public HatSecret(Secrets all) : base(all)
    {
        var random = all.Dice(19);
        _first = (int)(random.Range(5, 22) * Minute);
        _again = (int)(random.Range(9, 15) * Minute);
        _next = !random.Chance(0.67f) ? int.MaxValue : Now < _first ? _first : Now < _first + _again ? _first + _again : int.MaxValue;
    }

    public override string Name => "hatten";

    public override void Tick()
    {
        if (Now < _next || _way is not null) return;
        // Är det strid just nu får den blåsa förbi om en stund.
        if (!All.IsCalm)
        {
            _next = Now + 20 * Second;
            return;
        }
        _next = _next == _first ? _first + _again : int.MaxValue;
        Blow();
    }

    private void Blow()
    {
        var view = All.View;
        int row = WorldView.TileAt(new Vector2(0, view.Position.Y + view.Size.Y * 0.6f)).Y;
        int from = WorldView.TileAt(view.Position).X - 3, to = WorldView.TileAt(view.End).X + 6;
        TilePoint? Free(int x) => Mascots.NearestFree(Map, new TilePoint(Mathf.Clamp(x, 1, Map.Width - 2), Mathf.Clamp(row, 1, Map.Height - 2)), 6);
        if (Free(from) is not { } start || Free(to) is not { } end || start.X >= end.X || All.Way(start, end) is not { } line) return;
        _way = new Trail(line);
        _clock = 0;
        World.Objects.AddChild(_hat = SecretArt.Node("hatt"));
        World.Objects.AddChild(_man = new SecretDoll("hattlos"));
        _hat.Position = _man.Position = line[0];
    }

    /// <summary>Hur långt hatten har kommit efter så lång tid.</summary>
    private static float HatAt(float clock)
    {
        float gusts = Mathf.Floor(clock / Gust), t = clock / Gust - gusts;
        return (gusts + Mathf.SmoothStep(0, Flies, t)) * Reach;
    }

    public override void Show(float seconds)
    {
        if (_way is not { } way || _hat is not { } hat || _man is not { } man || seconds <= 0) return;
        _clock += seconds;
        float t = _clock / Gust % 1, along = HatAt(_clock), up = t < Flies ? Mathf.Sin(t / Flies * Mathf.Pi) : 0;
        var at = way.At(along);
        // Tre skutt i varje by, det mittersta högst, och ett slag runt i vart och ett
        float bounce = t < Flies ? Mathf.Abs(Mathf.Sin(t / Flies * Mathf.Pi * 3)) * (14 + 44 * up) : 0;
        hat.Position = at;
        hat.Offset = _offset ??= hat.Offset;
        hat.Rotation = t < Flies ? t / Flies * Mathf.Tau * 3 : 0;
        hat.Position = at + new Vector2(0, 1);
        hat.Offset = _offset.Value + new Vector2(0, -bounce / hat.Scale.Y).Rotated(-hat.Rotation);
        // Han håller jämn fart och når fram i samma ögonblick som nästa by
        float chase = (_clock / Gust - 1) * Reach + Reach - 26 - Reach * 0.12f * Mathf.Max(0, 1 - _clock / 2);
        chase = Mathf.Min(chase, along - 16);
        bool runs = chase > 0;
        man.Visible = runs;
        if (runs)
        {
            man.Doll.Face(new Vector2(way.Heading(chase).X, 0));
            man.MoveTo(way.At(chase) + new Vector2(0, -3), seconds, "spring_fri");
            if (Now % 5 == 0 && _dust != Now) World.Effects.KickUp(man.Position, 0.45f);
            _dust = Now;
        }
        if (chase < way.Length - 10) return;
        hat.QueueFree();
        man.QueueFree();
        (_way, _hat, _man, _offset) = (null, null, null, null);
    }

    private Vector2? _offset;
    private int _dust;

    public override string? HintAt(Vector2 at) =>
        _hat is { } hat && hat.Position.DistanceTo(at) < 34 ? "hatt" : _man is { Visible: true } man && man.Middle.DistanceTo(at) < 34 ? "hattlos" : null;

    public override Sight? SightFrom(Vector2 from, bool fights) => _hat is { } hat && !fights && hat.Position.DistanceTo(from) < 2 * T ? new Sight(hat.Position, false) : null;

    public override void Force()
    {
        if (_way is null) Blow();
    }
}
