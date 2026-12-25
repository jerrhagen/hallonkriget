using System.Collections.Generic;
using Godot;
using Hallonkriget.Sim.Map;

namespace Hallonkriget.Game.View;

/// <summary>
/// Fisken i tjärnen. Mest syns bara ringarna när den tar något i ytan, två eller tre efter varandra. Ibland hoppar den: en båge, ett
/// plask och ringar där den gick ner. Den vakar mest i gryningen och skymningen, och alltid långt från folk.
/// </summary>
public sealed partial class Fish : Node2D
{
    /// <summary>På längre håll än så syns det inte att det är en fisk.</summary>
    private const float SeenFrom = 0.42f, HeardFrom = 0.7f;

    /// <summary>Sekunder mellan två, när det finns vatten i bild: mitt på dagen och när ljuset är lågt.</summary>
    private const float Rarely = 17, Often = 7;

    /// <summary>Så öppet ska vattnet vara, så nära får folk vara, och så länge och högt varar ett hopp.</summary>
    private const float Deep = 0.70f, Shy = 260, Airborne = 0.85f, High = 34;

    private struct Leap
    {
        public Vector2 From, To;
        public float Age;
    }

    private readonly WorldView _world;
    private readonly RandomNumberGenerator _random = new() { Seed = 1959 };
    private readonly List<(Vector2 At, float In, float Size)> _rings = new();
    private readonly List<Leap> _leaps = new();
    private float _wait = 3;

    public Fish(WorldView world)
    {
        _world = world;
        (Name, TextureFilter) = ("Fisk", TextureFilterEnum.LinearWithMipmaps);
    }

    public void Advance(float seconds, Rect2 view, float zoom)
    {
        if (seconds <= 0) return;
        if ((_wait -= seconds) <= 0)
        {
            _wait = 0.6f;
            if (zoom >= SeenFrom && Spot(view) is { } at)
            {
                Rise(at, zoom);
                float low = 4 * Daylight.Darkness * (1 - Daylight.Darkness);
                _wait = Mathf.Lerp(Rarely, Often, low) * _random.RandfRange(0.6f, 1.5f);
            }
        }
        for (int i = _rings.Count - 1; i >= 0; i--)
        {
            var (at, left, size) = _rings[i];
            if ((left -= seconds) > 0) _rings[i] = (at, left, size);
            else
            {
                _world.Effects.Ripple(at, size);
                _rings.RemoveAt(i);
            }
        }
        for (int i = _leaps.Count - 1; i >= 0; i--)
        {
            var leap = _leaps[i];
            leap.Age += seconds;
            if (leap.Age < Airborne) _leaps[i] = leap;
            else
            {
                Splash(leap.To, 1.5f);
                Audio.GameAudio.Hear("plask", Lay.Point(leap.To), Audio.SoundKind.Work, quieter: 5);
                _leaps.RemoveAt(i);
            }
            QueueRedraw();
        }
    }

    /// <summary>En plats i bild där vattnet är öppet åt alla håll och ingen är i närheten, några få försök i taget.</summary>
    private Vector2? Spot(Rect2 view)
    {
        var map = _world.Match.State.Map;
        for (int i = 0; i < 8; i++)
        {
            var at = view.Position + new Vector2(_random.RandfRange(0.08f, 0.92f), _random.RandfRange(0.10f, 0.94f)) * view.Size;
            var tile = WorldView.TileAt(at);
            if (!map.Inside(tile) || map.TerrainAt(tile) != Terrain.Water || !Open(at) || !Open(at + new Vector2(-90, 0)) || !Open(at + new Vector2(90, 0))) continue;
            bool alone = true;
            foreach (var p in _world.People) alone &= !p.Visible || p.Position.DistanceSquaredTo(at) > Shy * Shy;
            if (alone) return at;
        }
        return null;

        bool Open(Vector2 p) => _world.Field.Sample(p / WorldView.Tile, Ground.Water) > Deep;
    }

    private void Rise(Vector2 at, float zoom)
    {
        if (zoom >= HeardFrom && _random.Randf() < 0.30f)
        {
            float way = _random.Randf() < 0.5f ? -1 : 1;
            _leaps.Add(new Leap { From = at, To = at + new Vector2(way * _random.RandfRange(46, 74), _random.RandfRange(-8, 10)) });
            Splash(at, 0.9f);
            return;
        }
        Splash(at, _random.RandfRange(0.8f, 1.1f));
    }

    /// <summary>Tre ringar efter varandra, var och en vidare än den förra.</summary>
    private void Splash(Vector2 at, float size)
    {
        _world.Effects.Ripple(at, size * 0.8f);
        _rings.Add((at, 0.34f, size * 1.25f));
        _rings.Add((at, 0.78f, size * 1.7f));
    }

    public override void _Draw()
    {
        foreach (var leap in _leaps)
        {
            float t = leap.Age / Airborne, height = 4 * High * t * (1 - t);
            var way = leap.To - leap.From;
            float side = Mathf.Sign(way.X), slope = Mathf.Atan2(-4 * High * (1 - 2 * t), Mathf.Abs(way.X));
            DrawSetTransform(Lay.Point(leap.From.Lerp(leap.To, t), height), slope, new Vector2(side, 1) * 0.95f);
            // Den kommer upp ur ytan och går ner i den: nosen först, stjärten sist
            MomentArt.Draw(this, "fisk", t < 0.5f ? 0 : 1, new Color(1, 1, 1, Mathf.Min(1, Mathf.Min(t, 1 - t) * 9)));
        }
    }
}
