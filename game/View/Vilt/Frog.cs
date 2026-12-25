using System;
using System.Collections.Generic;
using Godot;
using Hallonkriget.Sim.Map;
using static Hallonkriget.Game.View.WorldView;

namespace Hallonkriget.Game.View.Vilt;

/// <summary>
/// Grodan i strandkanten. Den sitter, hoppar en bit längs vattnet och sitter igen. Kommer någon förbi blir det två hopp och ett plums, och
/// efter en stund kryper den upp på samma ställe.
/// </summary>
internal sealed class Frog : WildAnimal
{
    private const float Jumps = 1.7f;
    private const int Leap = 6;

    private readonly Vector2[] _spots;
    private readonly Vector2 _water;
    private int _spot, _until, _leap = -1;
    private Vector2 _from, _to;
    private bool _dives, _under;

    private Frog(Wildlife land, int id, Vector2[] spots, Vector2 water) : base(land, id, "groda", 0.42f)
    {
        (_spots, _water, At) = (spots, water, spots[0]);
        Facing = water - At;
    }

    protected override float SeenFrom => 0.5f;
    public override string Doing => _under ? "under vattnet" : _dives ? "plumsar" : base.Doing;

    public static void Settle(Wildlife land)
    {
        var shore = new List<(Vector2 At, Vector2 Water)>();
        foreach (var p in land.Map.AllTiles())
        {
            if (land.First.At(p) is not (Terrain.Clearing or Terrain.Meadow or Terrain.Bog)) continue;
            foreach (var (x, y) in new[] { (-1, 0), (1, 0), (0, -1), (0, 1) })
            {
                var q = new TilePoint(p.X + x, p.Y + y);
                if (!land.Map.Inside(q) || land.First.At(q) != Terrain.Water) continue;
                // Där den målade stranden går, på den torra sidan
                var way = new Vector2(x, y) * Tile;
                var at = TileCenter(p) - way * 0.4f;
                for (int i = 0; i < 24 && land.Field.Sample(at / Tile, Ground.Water) < 0.34f; i++) at += way * 0.07f;
                if (land.Field.Sample(at / Tile, Ground.Water) is > 0.30f and < 0.40f) shore.Add((at, at + way * 0.45f));
            }
        }
        int wanted = Math.Clamp(shore.Count / 22, shore.Count > 5 ? 1 : 0, 8);
        var taken = new List<Vector2>();
        for (int i = 0; i < wanted * 6 && taken.Count < wanted; i++)
        {
            var r = land.Random(500 + i, 6);
            var (at, water) = shore[(int)(r.Next() * shore.Count)];
            if (taken.Exists(t => t.DistanceTo(at) < 5 * Tile)) continue;
            // Några ställen att välja på, nära varandra längs stranden
            var spots = new List<Vector2> { at };
            foreach (var s in shore)
                if (s.At.DistanceTo(at) is > 30 and < 210 && spots.Count < 4) spots.Add(s.At);
            taken.Add(at);
            land.Add(new Frog(land, 500 + i, spots.ToArray(), water));
        }
    }

    protected override void Tick(int now)
    {
        Moves = false;
        if (_under)
        {
            if (now < _until || !Land.Calm(_spots[_spot], Jumps + 1.6f)) return;
            // Upp ur vattnet igen
            _under = false;
            Jump(_water, _spots[_spot], now);
        }
        if (_leap >= 0)
        {
            float t = (now - _leap) / (float)Leap;
            if (t < 1)
            {
                At = _from.Lerp(_to, t);
                Height = 0;
                Seen = _dives ? 1 : Mathf.Min(1, Seen + 0.4f);
                Motion = "ga";
                Moves = true;
                return;
            }
            (At, _leap) = (_to, -1);
            if (_dives)
            {
                Land.World.Effects.Ripple(At, 0.7f);
                Audio.GameAudio.Hear("groda", At);
                (_dives, _under, Seen, _until) = (false, true, 0, now + (int)(Land.Random(Id, now).Range(22, 48) * Wildlife.Second));
                return;
            }
        }
        Motion = "vila";
        Seen = 1;
        if (!Land.Free(TileAt(At)) || Land.Nearest(At, Jumps, out _) is not null)
        {
            _dives = true;
            Jump(At, _water, now);
            return;
        }
        if (_spots.Length > 1 && (now + Id * 37) % (11 * Wildlife.Second) == 0 && Land.Random(Id, now).Next() < 0.6f)
        {
            // Ett hopp på vägen till nästa ställe. Är det långt blir det flera
            int next = (_spot + 1) % _spots.Length;
            var way = _spots[next] - At;
            if (way.Length() < 62) _spot = next;
            var to = At + way.LimitLength(56);
            if (Land.Field.Sample(to / Tile, Ground.Water) < 0.40f && Land.Free(TileAt(to))) Jump(At, to, now);
        }
    }

    private void Jump(Vector2 from, Vector2 to, int now)
    {
        (_from, _to, _leap, At) = (from, to, now, from);
        Facing = to - from;
    }
}
