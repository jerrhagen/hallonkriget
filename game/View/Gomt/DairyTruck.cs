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
/// står på vägens mitt, och bilen är ritad från ett håll för var fjärde grad (art/gomt/mejeribil.py). Resten vrids den, så att den
/// vänder sig genom en kurva utan hopp.
/// </summary>
public sealed partial class DairyTruckSecret : Secret
{
    private const float Speed = 215, Brakes = 420, Starts = 130, Dt = 1f / Second;

    /// <summary>Så länge väntar chauffören innan han kör försiktigt ändå.</summary>
    private const float Patience = 5;

    private readonly Highway? _road;
    private readonly Truck _node = null!;
    private readonly int _early;
    private Traces.Rut? _rut;
    private float _at = -1, _was, _speed, _waited, _honks;
    private int _day = -1, _dust;

    public DairyTruckSecret(Secrets all) : base(all)
    {
        _road = FindRoad();
        if (_road is null) return;
        World.Objects.AddChild(_node = new Truck { Visible = false });
        // Halvvägs klockan åtta: alltså ger den sig av så långt innan.
        float at = 0, speed = Speed;
        for (; at < _road.Length / 2; _early++) at += Drive(ref speed, at, blocked: false) * Dt;
    }

    public override string Name => "bilen";

    private bool Drives => _at >= 0;

    /// <summary>
    /// Landsvägens mitt på marken från kartans vänstra kant till den högra, eller null när den inte går hela vägen.
    /// Lagret som bilen ligger i följer marken, så här räknas inget lyft.
    /// </summary>
    private Highway? FindRoad()
    {
        var rows = new List<float>();
        float? last = null;
        for (int x = 0; x < Map.Width; x++)
        {
            float? best = null;
            for (int y = 0; y < Map.Height; y++)
            {
                if (Map.TerrainAt(new TilePoint(x, y)) != Terrain.Road) continue;
                int low = y;
                while (low + 1 < Map.Height && Map.TerrainAt(new TilePoint(x, low + 1)) == Terrain.Road) low++;
                float middle = (y + low) / 2f;
                if (best is null || last is { } l && Mathf.Abs(middle - l) < Mathf.Abs(best.Value - l)) best = middle;
                y = low;
            }
            if (best is not { } row || last is { } before && Mathf.Abs(row - before) > 3) return null;
            rows.Add(row);
            last = row;
        }
        return new Highway(rows, World.Field);
    }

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
    private bool IsBlocked(in Stance stands)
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

    /// <summary>Hur bilen står på vägen: axlarnas mitt på marken, punkten mitt under bilen och åt vilket håll den är vänd i bild.</summary>
    private readonly record struct Stance(Vector2 Rear, Vector2 Front)
    {
        public Vector2 Way => (Front - Rear).Normalized();
        public Vector2 Middle => Rear.Lerp(Front, -Truck.Rear / (Truck.Front - Truck.Rear));

        /// <summary>De två bakhjulen på marken, det som är närmast oss först.</summary>
        public (Vector2 Near, Vector2 Far, Vector2 Way) BackWheels
        {
            get
            {
                var way = Way;
                var side = Truck.Across(way) * Truck.Side;
                return (Rear + side, Rear - side, way);
            }
        }
    }

    /// <summary>Landsvägens mitt som en mjuk linje, och hur fort man kör på den.</summary>
    private sealed class Highway
    {
        /// <summary>Så många punkter per ruta, och så många rutor fortsätter vägen utanför kartan åt varje håll.</summary>
        private const int Fine = 8, Outside = 2;

        /// <summary>Linjen jämnas över så många punkter åt varje håll. Då går den som mest en sjättedels ruta från den målade vägens mitt.</summary>
        private const int Slack = 14;

        /// <summary>Så många pixlar innan en kurva lättar han på gasen, och så mycket långsammare kör han i den tvärare.</summary>
        private const int Ahead = 260;
        private const float Easing = 0.32f, SharpBend = 0.24f;

        private readonly Trail _line;
        private readonly float[] _ease;

        public Highway(List<float> rows, MarkField field)
        {
            // Vägens rutor ligger i trappsteg. Jämnat över några rutor blir det mitten som den är målad.
            int w = rows.Count;
            float Row(int x) => x < 0 ? rows[0] : x >= w ? rows[^1] : rows[x];
            float Even(int x)
            {
                float sum = 0;
                for (int k = -3; k <= 3; k++) sum += Row(x + k) * (4 - Math.Abs(k));
                return sum / 16;
            }
            var points = new List<Vector2>();
            for (int i = -Outside * Fine; i <= (w + Outside) * Fine; i++)
            {
                float x = i / (float)Fine - 0.5f;
                int at = Mathf.FloorToInt(x);
                float f = x - at, g = 1 - f;
                // En kubisk B-spline: varken riktningen eller kröken gör hopp
                float row = (g * g * g * Even(at - 1) + (3 * f * f * f - 6 * f * f + 4) * Even(at) + (3 * g * g * g - 6 * g * g + 4) * Even(at + 1) + f * f * f * Even(at + 2)) / 6;
                points.Add(field.Shown(new Vector2(x + 0.5f, row + 0.5f), Ground.Road) * T);
            }
            // Vägkanten slingrar sig mer än någon rattar: linjen genar lite i de tväraste krökarna
            var even = new List<Vector2>(points.Count);
            for (int i = 0; i < points.Count; i++)
            {
                int reach = Math.Min(Slack, Math.Min(i, points.Count - 1 - i));
                var (sum, weights) = (Vector2.Zero, 0);
                for (int k = -reach; k <= reach; k++) (sum, weights) = (sum + points[i + k] * (reach + 1 - Math.Abs(k)), weights + reach + 1 - Math.Abs(k));
                even.Add(sum / weights);
            }
            _line = new Trail(even);
            _ease = new float[(int)(_line.Length / 32) + 2];
            for (int i = 0; i < _ease.Length; i++)
            {
                // Den tväraste kurvan från strax bakom bilen och en bit fram
                float sharpest = 0;
                for (float ahead = -100; ahead <= Ahead; ahead += 40)
                {
                    float at = i * 32 + ahead;
                    sharpest = Mathf.Max(sharpest, Mathf.Abs((_line.At(at) - _line.At(at - 120)).AngleTo(_line.At(at + 120) - _line.At(at))) * (1 - Mathf.Max(0, ahead) / (Ahead * 1.6f)));
                }
                _ease[i] = 1 - Easing * Mathf.Min(1, sharpest / SharpBend);
            }
        }

        public float Length => _line.Length;

        public float Nearest(Vector2 to) => _line.Nearest(to);

        /// <summary>Hur stor del av farten han håller där: 1 på en raksträcka.</summary>
        public float Ease(float at)
        {
            at = Mathf.Clamp(at / 32, 0, _ease.Length - 1.001f);
            return Mathf.Lerp(_ease[(int)at], _ease[(int)at + 1], at - (int)at);
        }

        /// <summary>Båda axlarna på linjen. På väg uppåt eller nedåt i bild ses bilen kortare, och då står de närmare varandra.</summary>
        public Stance Stands(float at)
        {
            var way = Vector2.Right;
            var stance = default(Stance);
            for (int i = 0; i < 3; i++)
            {
                float length = Truck.Along(way).Length();
                stance = new Stance(_line.At(at + Truck.Rear * length), _line.At(at + Truck.Front * length));
                way = stance.Way;
            }
            return stance;
        }
    }

    /// <summary>
    /// Bilen i bild. Måtten är modellens i art/gomt/mejeribil.py: x framåt från mitten, hjulen Side ut åt varje håll, och marken sedd så
    /// snett att hälften av djupet syns (Depth).
    /// </summary>
    private sealed partial class Truck : Node2D
    {
        public const float Rear = -64, Front = 66, Side = 22;
        private const float Wheel = 11, Rim = 25, Depth = 0.5f;
        private const int Steepest = 36, Turn = 4;

        private readonly Sprite2D[] _seen = new Sprite2D[2 * Steepest / Turn + 1];
        private readonly Sprite2D _front, _back;
        private readonly Node2D _body;
        private int _shown = Steepest / Turn;
        private float _clock;

        /// <summary>Hur mycket den lutar på skärmen: så många pixlar ner per pixel åt höger.</summary>
        public float Slope { get; private set; }

        public Truck()
        {
            AddChild(_body = new Node2D());
            for (int i = 0; i < _seen.Length; i++)
            {
                _body.AddChild(_seen[i] = SecretArt.Node($"bil_{i * Turn - Steepest}"));
                _seen[i].Visible = i == _shown;
            }
            _body.AddChild(_back = SecretArt.Node("hjul"));
            _body.AddChild(_front = SecretArt.Node("hjul"));
        }

        /// <summary>En längdenhet framåt i modellen, i bild, när bilen är vänd åt way.</summary>
        public static Vector2 Along(Vector2 way) => way / Mathf.Sqrt(way.X * way.X + way.Y * way.Y / (Depth * Depth));

        /// <summary>En längdenhet åt sidan i modellen, mot oss.</summary>
        public static Vector2 Across(Vector2 way)
        {
            var along = Along(way);
            return new Vector2(-along.Y / Depth, along.X * Depth);
        }

        public void Show(in Stance stands, float driven, float speed, float seconds)
        {
            Position = stands.Middle;
            var (rear, front) = (Lay.Point(stands.Rear), Lay.Point(stands.Front));
            int near = Mathf.Clamp(Mathf.RoundToInt(Mathf.RadToDeg(stands.Way.Angle()) / Turn) + Steepest / Turn, 0, _seen.Length - 1);
            // Lite tröghet, så att den inte byter fram och tillbaka mitt emellan två bilder
            if (near != _shown && Mathf.Abs(Mathf.RadToDeg(stands.Way.Angle()) - (_shown * Turn - Steepest)) > Turn * 0.55f)
            {
                (_seen[_shown].Visible, _seen[near].Visible) = (false, true);
                _shown = near;
            }
            var drawn = Vector2.FromAngle(Mathf.DegToRad(_shown * Turn - Steepest));
            var (along, across) = (Along(drawn), Across(drawn));
            // Båda axlarna på marken, också där den lutar: bilden vrids efter linjen mellan dem
            float lean = (front - rear).Angle() - drawn.Angle();
            Slope = (front.Y - rear.Y) / (front.X - rear.X);
            _clock += seconds;
            float shakes = speed > 20 ? Mathf.Sin(driven * 0.13f) * 0.35f : Mathf.Sin(_clock * 30) * 0.3f;
            _body.Rotation = lean;
            _body.Position = (rear + front) / 2 - Lay.Point(Position) - (along * ((Rear + Front) / 2)).Rotated(lean) + new Vector2(0, shakes);
            foreach (var (rim, x) in new[] { (_back, Rear), (_front, Front) })
                rim.Transform = new Transform2D(along, new Vector2(0, 1), along * x + across * Rim - new Vector2(0, Wheel)) * new Transform2D(driven / Wheel, Vector2.One * 0.5f, 0, Vector2.Zero);
        }
    }
}
