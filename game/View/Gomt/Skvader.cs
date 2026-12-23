using System.Collections.Generic;
using Godot;
using Hallonkriget.Sim.Map;

namespace Hallonkriget.Game.View;

/// <summary>
/// Skvadern i skogsbrynet: hare fram och tjäder bak. I var tredje match sitter den där när någon har zoomat in mot skogen och
/// väntat. Den flyger när musen eller någon annan kommer för nära.
/// </summary>
public sealed class SkvaderSecret : Secret
{
    private const float Size = 0.52f, Shy = 105, Waits = 6, Stays = 40;

    private bool _done;
    private SecretDoll? _doll;
    private float _calm, _age, _hop, _fled = -1;
    private Vector2 _way, _ground;
    private TileRandom _random;

    public SkvaderSecret(Secrets all) : base(all)
    {
        _random = all.Dice(18);
        _done = !_random.Chance(0.34f);
    }

    public override string Name => "skvader";

    /// <summary>Gräs strax nedanför skogen, mitt i bilden och inte under musen.</summary>
    private Vector2? Edge(float fromMouse)
    {
        var spots = new List<Vector2>();
        var view = All.View.Grow(-T);
        var (a, b) = (WorldView.TileAt(view.Position), WorldView.TileAt(view.End));
        for (int y = a.Y; y <= b.Y; y++)
        for (int x = a.X; x <= b.X; x++)
        {
            var p = new TilePoint(x, y);
            var above = new TilePoint(x, y - 1);
            if (!Map.Inside(p) || !Map.Inside(above) || Map.TerrainAt(above) != Terrain.Forest || !All.IsLawn(p, 1, 1)) continue;
            var at = WorldView.TileCenter(p) - new Vector2(0, T * 0.22f);
            if (at.DistanceTo(All.Mouse) > fromMouse && !SomeoneNear(at, 2 * Shy)) spots.Add(at);
        }
        return spots.Count == 0 ? null : spots[(int)(_random.Next() * spots.Count)];
    }

    private bool SomeoneNear(Vector2 at, float within)
    {
        foreach (var p in World.People) if (p.Visible && p.Position.DistanceTo(at) < within) return true;
        return false;
    }

    public override void Show(float seconds)
    {
        if (_doll is not { } doll)
        {
            if (_done) return;
            _calm = All.Zoom >= 0.8f && All.IsCalm && All.Still > 1 ? _calm + seconds : 0;
            if (_calm < Waits) return;
            _calm = 0;
            Sit(Edge(2.2f * Shy));
            return;
        }
        if (seconds <= 0) return;
        _age += seconds;
        if (_fled < 0)
        {
            // Ett skutt då och då, som en hare. Resten av tiden sitter den och är två saker.
            _hop += seconds;
            bool hops = _hop > 7;
            if (hops) _ground += _way * 74 * seconds;
            if (_hop > 7.55f)
            {
                _hop = 0;
                _way = new Vector2(-_way.X, 0);
            }
            if (hops) doll.Doll.Face(_way);
            doll.MoveTo(_ground, seconds, hops ? "ga" : null);
            if (_age < 1.2f || _age < Stays && All.Mouse.DistanceTo(doll.Middle) > Shy && !SomeoneNear(_ground, Shy)) return;
            _fled = 0;
            _way = new Vector2(All.Mouse.X > _ground.X ? -1 : 1, 0);
            doll.Doll.Face(_way);
            Secrets.Sound("vas", _ground, 4, 1.4f);
            World.Effects.KickUp(_ground, 0.7f);
            return;
        }
        _fled += seconds;
        // Upp och bort, fortare och fortare. Skuggan ligger kvar på marken en stund.
        float height = 150 * _fled * _fled;
        _ground += _way * (60 + 190 * _fled) * seconds;
        doll.MoveTo(_ground, seconds, "flyga");
        doll.Doll.Position = new Vector2(0, -height);
        doll.Doll.Rotation = -_way.X * 0.12f;
        doll.Modulate = new Color(1, 1, 1, Mathf.Clamp(2.6f - _fled, 0, 1));
        if (_fled < 2.6f) return;
        doll.QueueFree();
        _doll = null;
    }

    private void Sit(Vector2? at)
    {
        if (at is not { } spot) return;
        (_done, _age, _hop, _fled, _ground) = (true, 0, 0, -1, spot);
        _way = new Vector2(_random.Chance(0.5f) ? 1 : -1, 0);
        World.Objects.AddChild(_doll = new SecretDoll("skvader", Size) { Position = spot });
        _doll.Doll.Face(_way);
    }

    public override string? HintAt(Vector2 at) => _doll is { } d && d.Middle.DistanceTo(at) < 1.45f * Shy ? "skvader" : null;

    public override void Force() => Sit(Edge(0));
}
