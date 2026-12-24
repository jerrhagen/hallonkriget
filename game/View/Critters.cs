using System.Collections.Generic;
using Godot;
using Hallonkriget.Sim.Map;

namespace Hallonkriget.Game.View;

/// <summary>
/// Det lilla livet på kartan: ärlor som letar i gräset och lyfter när någon går förbi, fjärilar över ängen, solglimtar
/// och ringar i vattnet, och gnistorna från smedjan. Bara det som syns i bilden finns; när kameran flyttar sig
/// kommer nya. Inget av det gäller spelet.
/// </summary>
public partial class Critters : Node2D
{
    private const int MostBirds = 3, MostGlints = 16, MostFlies = 4;

    /// <summary>På långt håll syns det bara som skräp.</summary>
    private const float SeenFrom = 0.42f;

    private struct Bird
    {
        public Vector2 At, Velocity;
        public float Height, Clock, Wait;
        public bool Flies, Left;
    }

    private struct Glint
    {
        public Vector2 At;
        public float Age, Life;
        public int Look;
    }

    private struct Butterfly
    {
        public Vector2 Home;
        public float Clock, Left;
        public int Kind;
    }

    private struct Spark
    {
        public Vector2 At, Velocity;
        public float Age, Life;
        public int Look;
    }

    private readonly WorldView _world;
    private readonly List<Bird> _birds = new();
    private readonly List<Glint> _glints = new();
    private readonly List<Butterfly> _flies = new();
    private readonly List<Spark> _sparks = new();
    private readonly RandomNumberGenerator _random = new() { Seed = 1958 };
    private float _beat, _look;
    private bool _drew;

    public Critters(WorldView world)
    {
        _world = world;
        Name = "Smaliv";
        TextureFilter = TextureFilterEnum.LinearWithMipmaps;
    }

    /// <summary>En skur gnistor ur en punkt.</summary>
    public void Sparks(Vector2 at, int count)
    {
        for (int i = 0; i < count && _sparks.Count < 80; i++)
            _sparks.Add(new Spark { At = at, Velocity = new Vector2(_random.RandfRange(-46, 46), _random.RandfRange(-96, -26)), Life = _random.RandfRange(0.35f, 0.8f), Look = i });
    }

    public void Advance(float seconds, Rect2 view, float zoom)
    {
        bool near = zoom >= SeenFrom;
        if (seconds > 0 && (_look -= seconds) <= 0)
        {
            _look = 0.35f;
            if (near) LookAround(view);
        }
        for (int i = _birds.Count - 1; i >= 0; i--)
        {
            var b = _birds[i];
            Fly(ref b, seconds);
            if (!near || !view.Grow(160).HasPoint(b.At) || b.Height > 420) _birds.RemoveAt(i);
            else _birds[i] = b;
        }
        for (int i = _glints.Count - 1; i >= 0; i--)
        {
            var g = _glints[i];
            if ((g.Age += seconds) > g.Life) _glints.RemoveAt(i);
            else _glints[i] = g;
        }
        for (int i = _flies.Count - 1; i >= 0; i--)
        {
            var f = _flies[i];
            f.Clock += seconds;
            f.Left -= seconds;
            if (f.Left <= 0 || !near || !view.Grow(120).HasPoint(f.Home)) _flies.RemoveAt(i);
            else _flies[i] = f;
        }
        for (int i = _sparks.Count - 1; i >= 0; i--)
        {
            var s = _sparks[i];
            s.Velocity += new Vector2(0, 210 * seconds);
            s.At += s.Velocity * seconds;
            if ((s.Age += seconds) > s.Life) _sparks.RemoveAt(i);
            else _sparks[i] = s;
        }
        // Tolv bilder i sekunden som annat tecknat, men gnistorna och en flygande fågel behöver alla
        bool any = _birds.Count + _glints.Count + _flies.Count + _sparks.Count > 0;
        _beat += seconds * Klippdocka.Fps;
        bool quick = _sparks.Count > 0;
        foreach (var b in _birds) quick |= b.Flies;
        if (!quick && _beat < 1 && any) return;
        _beat -= (int)_beat;
        if (any || _drew) QueueRedraw();
        _drew = any;
    }

    /// <summary>Letar efter en plats i bilden för något nytt, några få försök i taget.</summary>
    private void LookAround(Rect2 view)
    {
        var map = _world.Match.State.Map;
        for (int i = 0; i < 6; i++)
        {
            var at = view.Position + new Vector2(_random.Randf(), _random.Randf()) * view.Size;
            var tile = WorldView.TileAt(at);
            if (!map.Inside(tile)) continue;
            var terrain = map.TerrainAt(tile);
            if (terrain == Terrain.Water && _glints.Count < MostGlints && _world.Field.Sample(at / WorldView.Tile, Ground.Water) > 0.60f)
            {
                _glints.Add(new Glint { At = at, Life = _random.RandfRange(0.7f, 1.6f), Look = i });
                if (_random.Randf() < 0.07f) _world.Effects.Ripple(at, 0.8f);
            }
            else if (terrain is Terrain.Meadow or Terrain.RaspberryThicket && _flies.Count < MostFlies && _random.Randf() < 0.25f)
                _flies.Add(new Butterfly { Home = at, Clock = _random.Randf() * 20, Left = _random.RandfRange(14, 40), Kind = (int)(_random.Randf() * 3) });
            else if (terrain is Terrain.Clearing && _birds.Count < MostBirds && _random.Randf() < 0.012f && map.OccupantAt(tile) == 0 && !Disturbed(at, 210))
                _birds.Add(new Bird { At = at, Wait = _random.RandfRange(1, 3), Left = _random.Randf() < 0.5f });
        }
    }

    private bool Disturbed(Vector2 at, float within)
    {
        foreach (var p in _world.People)
            if (p.Visible && p.Position.DistanceSquaredTo(at) < within * within) return true;
        return false;
    }

    private void Fly(ref Bird b, float seconds)
    {
        b.Clock += seconds;
        if (b.Flies)
        {
            // Bågar uppåt, som ärlor flyger
            b.At += b.Velocity * seconds;
            b.Height += (62 + 44 * Mathf.Sin(b.Clock * 5)) * seconds;
            return;
        }
        if ((b.Wait -= seconds) > 0) return;
        b.Wait = 0.25f;
        if (Disturbed(b.At, 105))
        {
            b.Flies = true;
            b.Left = _random.Randf() < 0.35f;
            b.Velocity = new Vector2(b.Left ? -210 : 210, _random.RandfRange(-70, 10));
            return;
        }
        // Några snabba steg och en paus
        if (_random.Randf() < 0.45f)
        {
            b.Left = _random.Randf() < 0.5f;
            b.At += new Vector2(b.Left ? -9 : 9, _random.RandfRange(-3, 3));
        }
    }

    public override void _Draw()
    {
        foreach (var g in _glints)
        {
            DrawSetTransform(Lay.Point(g.At));
            LifeArt.Draw(this, LifeArt.Pick("glimt", g.Look), new Color(1, 1, 1, 0.8f * Mathf.Sin(g.Age / g.Life * Mathf.Pi)));
        }
        foreach (var f in _flies)
        {
            float t = f.Clock * 0.5f;
            var at = f.Home + new Vector2(Mathf.Sin(t * 1.3f) + 0.4f * Mathf.Sin(t * 4.1f), 0.6f * Mathf.Sin(t * 1.9f) + 0.3f * Mathf.Cos(t * 5.3f)) * 62 - new Vector2(0, 26);
            DrawSetTransform(Lay.Point(at), 0.35f * Mathf.Sin(t * 3), Vector2.One);
            LifeArt.Draw(this, LifeArt.Pick("fjaril", f.Kind * 2 + ((int)(f.Clock * 9) & 1)), Colors.White);
        }
        foreach (var b in _birds)
        {
            int look = b.Flies ? 1 + (int)(b.Clock * 12) % 3 : 0;
            // Stjärten vippar när den står
            float tilt = b.Flies ? 0 : 0.09f * Mathf.Max(0, Mathf.Sin(b.Clock * 7));
            DrawSetTransform(Lay.Point(b.At, b.Height), b.Left ? -tilt : tilt, new Vector2(b.Left ? -0.85f : 0.85f, 0.85f));
            LifeArt.Draw(this, LifeArt.Pick("fagel", look), Colors.White);
        }
        foreach (var s in _sparks)
        {
            DrawSetTransform(Lay.Point(s.At), s.Velocity.Angle(), Vector2.One);
            LifeArt.Draw(this, LifeArt.Pick("gnista", s.Look), new Color(1, 1, 1, 1 - s.Age / s.Life));
        }
    }
}
