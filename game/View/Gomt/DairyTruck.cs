using System;
using System.Collections.Generic;
using Godot;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Map;

namespace Hallonkriget.Game.View;

/// <summary>
/// Mejeribilen, som rådgivarna alltid har talat om: varje morgon utom söndag går den längs landsvägen, så att den är halvvägs när
/// klockan är åtta. Den väntar på den som står i vägen och tutar. Den tutar också på den som klickar.
///
/// Den kör i tick, som allt annat, och ritas mitt emellan två: då är bilen och dess hjulspår på samma ställe hos alla. Båda axlarna
/// står på vägens mitt (Highway och RoadCar, som bussen till hållplatsen också har).
/// </summary>
public sealed partial class DairyTruckSecret : Secret
{
    private const float Speed = 215, Brakes = 420, Starts = 130, Dt = 1f / Second;

    /// <summary>Så länge väntar chauffören innan han kör försiktigt ändå.</summary>
    private const float Patience = 5;

    private readonly Highway? _road;
    private readonly RoadCar _node = null!;
    private readonly int _early;
    private Traces.Rut? _rut;
    private float _at = -1, _was, _speed, _waited, _honks;
    private int _day = -1, _dust;

    public DairyTruckSecret(Secrets all) : base(all)
    {
        _road = Highway.Of(Map, World.Field);
        if (_road is null) return;
        World.Objects.AddChild(_node = new RoadCar(SecretArt.Node, "bil_", "hjul") { Visible = false });
        // Halvvägs klockan åtta: alltså ger den sig av så långt innan.
        float at = 0, speed = Speed;
        for (; at < _road.Length / 2; _early++) at += Drive(ref speed, at, blocked: false) * Dt;
    }

    public override string Name => "bilen";

    private bool Drives => _at >= 0;

    public override void Tick()
    {
        if (_road is null) return;
        if (!Drives)
        {
            int then = Now + _early;
            if (!GameClock.IsDairyTime(then) || GameClock.Day(then) == _day) return;
            _day = GameClock.Day(then);
            Start(0);
        }
        bool blocked = IsBlocked(_road.Stands(_at));
        if (blocked && _waited < Patience)
        {
            if (_waited <= 0) Honk();
            _waited += Dt;
        }
        else if (!blocked) _waited = Mathf.Max(0, _waited - Dt * 2);
        _was = _at;
        _at += Drive(ref _speed, _at, blocked) * Dt;
        if (_was >= _road.Length)
        {
            _rut?.Lift(done: true);
            (_rut, _at, _node.Visible) = (null, -1, false);
            if (Audio.GameAudio.Instance is { } audio) audio.DairyTruck = null;
            return;
        }
        var (near, far, way) = _road.Stands(_was).BackWheels;
        _rut?.Roll(near, far, way);
    }

    private void Start(float at)
    {
        (_at, _was, _speed, _waited) = (at, at, Speed, 0);
        _rut?.Lift(done: true);
        _rut = World.Traces.Open(narrow: false, one: false);
    }

    /// <summary>Farten efter ett tick till. Han lättar på gasen inför en kurva, och bromsar för den som är i vägen.</summary>
    private float Drive(ref float speed, float at, bool blocked)
    {
        float wanted = !blocked ? Speed * _road!.Ease(at) : _waited < Patience ? 0 : 60;
        return speed = Mathf.MoveToward(speed, wanted, (wanted < speed ? Brakes : Starts) * Dt);
    }

    public override void Show(float seconds)
    {
        if (!Drives) return;
        float at = Mathf.Lerp(_was, _at, All.Match.Alpha);
        var stands = _road!.Stands(at);
        _honks = Mathf.Max(0, _honks - seconds);
        _node.Visible = All.View.Grow(2 * T).HasPoint(Lay.Point(stands.Middle));
        _node.Show(stands, at, _speed, seconds);
        _rut?.Reach(stands.BackWheels.Near, stands.BackWheels.Far, stands.BackWheels.Way);
        if (Audio.GameAudio.Instance is { } audio) audio.DairyTruck = stands.Middle;
        if (_node.Visible && _speed > 120 && Now % 3 == 0 && _dust != Now) World.Effects.KickUp(stands.BackWheels.Near - stands.Way * 14, 0.7f);
        _dust = Now;
    }

    /// <summary>Står eller går någon på vägen strax framför bilen?</summary>
    private bool IsBlocked(in RoadCar.Stance stands)
    {
        foreach (var p in State.People)
        {
            if (p.Inside) continue;
            var to = PersonView.StandsAt(p) - stands.Middle;
            if (to.Dot(stands.Way) is > 70 and < 235 && Mathf.Abs(to.Dot(stands.Way.Orthogonal())) < 32) return true;
        }
        return false;
    }

    private void Honk()
    {
        if (_honks > 0) return;
        _honks = 0.9f;
        // Tutan har han köpt av någon som också sålde gäss.
        var nose = _road!.Stands(_was);
        Secrets.Sound("gas", nose.Middle, 1, 0.62f);
        World.Effects.Sound("vas", nose.Middle + nose.Way * 108, 34, 1);
    }

    private bool IsUnder(Vector2 at)
    {
        if (!Drives || !_node.Visible) return false;
        var to = at - _node.Position;
        return Mathf.Abs(to.X) < 94 && to.Y - to.X * _node.Slope is > -76 and < 8;
    }

    public override Vector2? Greeted => Drives ? _road!.Stands(_at).Middle : null;

    public override void Click(Vector2 at)
    {
        if (IsUnder(at)) Honk();
    }

    public override string? HintAt(Vector2 at) => IsUnder(at) ? "bil" : null;

    public override void Force()
    {
        if (_road is null) return;
        Start(Mathf.Max(0, _road.Nearest(Lay.Ground(All.View.GetCenter())) - All.View.Size.X / 2 - 120));
    }
}
