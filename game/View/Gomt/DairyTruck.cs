using System.Collections.Generic;
using Godot;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Map;

namespace Hallonkriget.Game.View;

/// <summary>
/// Mejeribilen, som rådgivarna alltid har talat om: varje morgon utom söndag går den längs landsvägen, så att den är halvvägs när
/// klockan är åtta. Den väntar på den som står i vägen och tutar. Den tutar också på den som klickar.
/// </summary>
public sealed partial class DairyTruckSecret : Secret
{
    private const float Speed = 215, Brakes = 420, Starts = 130, Wheel = 11;

    /// <summary>Så länge väntar chauffören innan han kör försiktigt ändå.</summary>
    private const float Patience = 5;

    private readonly Trail? _road;
    private readonly Truck _node;
    private float _at = -1, _speed, _waited, _honks;
    private int _day = -1;

    public DairyTruckSecret(Secrets all) : base(all)
    {
        _road = FindRoad();
        World.Objects.AddChild(_node = new Truck { Visible = false });
    }

    public override string Name => "bilen";

    private bool Drives => _at >= 0;

    /// <summary>
    /// Landsvägens mitt på marken från kartans vänstra kant till den högra, eller null när den inte går hela vägen.
    /// Lagret som bilen ligger i följer marken, så här räknas inget lyft.
    /// </summary>
    private Trail? FindRoad()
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
        var points = new List<Vector2> { new(-2 * T, (rows[0] + 0.5f) * T) };
        for (int x = 0; x < rows.Count; x += 3)
        {
            float sum = 0;
            int n = 0;
            for (int k = Mathf.Max(0, x - 3); k <= Mathf.Min(rows.Count - 1, x + 3); k++, n++) sum += rows[k];
            points.Add(new Vector2((x + 0.5f) * T, (sum / n + 0.62f) * T));
        }
        points.Add(new Vector2((Map.Width + 2) * T, (rows[^1] + 0.5f) * T));
        return new Trail(points);
    }

    public override void Tick()
    {
        if (_road is null || Drives) return;
        // Halvvägs klockan åtta: alltså ger den sig av så långt innan.
        int early = (int)(_road.Length / 2 / Speed * Second), then = Now + early;
        if (!GameClock.IsDairyTime(then) || GameClock.Day(then) == _day) return;
        _day = GameClock.Day(then);
        (_at, _speed, _waited) = (0, Speed, 0);
    }

    public override void Show(float seconds)
    {
        if (!Drives) return;
        var at = _road!.At(_at);
        bool blocked = Blocked(at) is { } who;
        if (blocked && _waited < Patience)
        {
            if (_waited <= 0) Honk();
            _waited += seconds;
            _speed = Mathf.MoveToward(_speed, 0, Brakes * seconds);
        }
        else
        {
            if (!blocked) _waited = Mathf.Max(0, _waited - seconds * 2);
            _speed = Mathf.MoveToward(_speed, blocked ? 60 : Speed, Starts * seconds);
        }
        // Ett stycke hjulspår i gruset för var trettioandra pixel, bakom bakhjulen
        for (int piece = (int)((_at - 70) / 32); piece >= 1 && piece < (int)((_at - 70 + _speed * seconds) / 32); piece++)
            World.Traces.Roll(_road.At(piece * 32) - new Vector2(0, 8), _road.At(piece * 32 + 32) - new Vector2(0, 8), 11, narrow: false);
        _at += _speed * seconds;
        _honks = Mathf.Max(0, _honks - seconds);
        _node.Visible = All.View.Grow(2 * T).HasPoint(Lay.Point(at));
        _node.Position = _road.At(_at);
        _node.Turn(_speed * seconds / Wheel, seconds, _speed > 20);
        if (Audio.GameAudio.Instance is { } audio) audio.DairyTruck = _at < _road.Length ? at : null;
        if (_node.Visible && _speed > 120 && Now % 3 == 0 && _dust != Now) World.Effects.KickUp(_node.Position - new Vector2(86, 2), 0.7f);
        _dust = Now;
        if (_at < _road.Length) return;
        _at = -1;
        _node.Visible = false;
    }

    private int _dust;

    /// <summary>Den som står eller går på vägen strax framför bilen.</summary>
    private PersonView? Blocked(Vector2 at)
    {
        foreach (var p in World.People)
            if (p.Visible && p.Position.X - at.X is > 70 and < 235 && p.Position.Y - at.Y is > -34 and < 26) return p;
        return null;
    }

    private void Honk()
    {
        if (_honks > 0) return;
        _honks = 0.9f;
        // Tutan har han köpt av någon som också sålde gäss.
        Secrets.Sound("gas", _node.Position, 1, 0.62f);
        World.Effects.Sound("vas", _node.Position + new Vector2(108, 0), 34, 1);
    }

    private bool IsUnder(Vector2 at) => Drives && _node.Visible && new Rect2(_node.Position + new Vector2(-92, -76), new Vector2(186, 82)).HasPoint(at);

    public override void Click(Vector2 at)
    {
        if (IsUnder(at)) Honk();
    }

    public override string? HintAt(Vector2 at) => IsUnder(at) ? "bil" : null;

    public override void Force()
    {
        if (_road is null) return;
        _at = Mathf.Max(0, _road.Nearest(Lay.Ground(All.View.GetCenter())) - All.View.Size.X / 2 - 120);
        (_speed, _waited) = (Speed, 0);
    }

    private sealed partial class Truck : Node2D
    {
        private readonly Sprite2D _body, _front, _back;
        private float _clock;

        public Truck()
        {
            AddChild(_body = SecretArt.Node("bil"));
            AddChild(_back = SecretArt.Node("hjul"));
            AddChild(_front = SecretArt.Node("hjul"));
            (_back.Position, _front.Position) = (new Vector2(-64, -Wheel), new Vector2(66, -Wheel));
        }

        public void Turn(float angle, float seconds, bool moves)
        {
            _clock += seconds;
            _front.Rotation += angle;
            _back.Rotation += angle;
            _body.Position = new Vector2(0, moves ? Mathf.Round(Mathf.Sin(_clock * 17)) * 0.8f : Mathf.Sin(_clock * 30) * 0.35f);
        }
    }
}
