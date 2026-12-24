using System;
using System.Collections.Generic;
using Godot;
using Hallonkriget.Sim.Map;
using static Hallonkriget.Game.View.WorldView;

namespace Hallonkriget.Game.View.Vilt;

/// <summary>
/// Haren i ängen. Den betar, skuttar en bit och betar igen. Kommer någon på håll reser den sig och lyssnar, kommer hen närmare
/// trycker den mot marken, och när det är för nära sätter den av i sicksack bort över ängen eller in i skogen.
/// </summary>
internal sealed class Hare : WildAnimal
{
    private const float Hears = 5.2f, Hides = 3.9f, Bolts = 2.7f;

    private enum State { Grazes, Listens, Bolts, Gone }

    private readonly TilePoint _home;
    private State _state;
    private TilePoint _place;
    private Vector2 _goal, _heading, _danger;
    private int _until, _epoch = -1, _run;
    private TileRandom _luck;

    private Hare(Wildlife land, int id, TilePoint home) : base(land, id, "hare", 0.42f)
    {
        (_home, _place) = (home, home);
        At = _goal = Spot(home, land.Random(id, 0));
        Motion = "ata";
    }

    public override string Doing => _state == State.Bolts ? "flyr" : base.Doing;

    /// <summary>En hare på ungefär tolvhundra rutor, i ängarna och de öppna backarna en bit från husen.</summary>
    public static void Settle(Wildlife land)
    {
        var places = new List<TilePoint>();
        var homes = new List<TilePoint>();
        foreach (var p in land.Map.AllTiles())
        {
            if (land.First.At(p) is not (Terrain.Meadow or Terrain.Clearing) || !land.Grass(p)) continue;
            // Ängen är bäst: den räknas fyra gånger
            for (int i = land.First.At(p) == Terrain.Meadow ? 4 : 1; i > 0; i--) places.Add(p);
        }
        int wanted = Math.Clamp(land.Map.TileCount / 1200, 3, 12);
        for (int i = 0; i < wanted * 30 && homes.Count < wanted && places.Count > 0; i++)
        {
            var r = land.Random(1000 + i, 1);
            var p = places[(int)(r.Next() * places.Count)];
            if (land.HouseWithin(p, 5) || homes.Exists(h => Math.Abs(h.X - p.X) + Math.Abs(h.Y - p.Y) < 9)) continue;
            // Två av tre bor nära en gård, där spelaren ser dem och där folk går förbi
            if (homes.Count % 3 != 2 && i < wanted * 24 && !land.HouseWithin(p, 9)) continue;
            homes.Add(p);
            land.Add(new Hare(land, 100 + homes.Count, p));
        }
    }

    private static Vector2 Spot(TilePoint p, TileRandom r) => new((p.X + r.Range(0.25f, 0.75f)) * Tile, (p.Y + r.Range(0.3f, 0.8f)) * Tile);

    protected override void Tick(int now)
    {
        Moves = false;
        switch (_state)
        {
            case State.Gone:
                if (now < _until || !Return(now)) return;
                break;
            case State.Bolts:
                Run(now);
                return;
        }
        Seen = Mathf.Min(1, Seen + 0.2f);
        if (Land.Nearest(At, Hears, out float distance) is { } person)
        {
            if (distance < Bolts || !Land.Walkable(TileAt(At)))
            {
                Start(person, now);
                return;
            }
            if (_state != State.Listens) (_state, _until) = (State.Listens, now + 2 * Wildlife.Second);
            Facing = person - At;
            Motion = distance < Hides ? "tryck" : "lyssna";
            return;
        }
        if (_state == State.Listens)
        {
            if (now < _until) return;
            _state = State.Grazes;
        }
        if (!Land.Walkable(TileAt(At)))
        {
            // Någon har byggt här
            Start(At + new Vector2(0, 40), now);
            return;
        }
        Graze(now);
    }

    /// <summary>En ny plats var tjugonde sekund ungefär, i korta skutt med pauser.</summary>
    private void Graze(int now)
    {
        int epoch = (now + Id * 67) / (17 * Wildlife.Second);
        if (epoch != _epoch)
        {
            _epoch = epoch;
            var r = Land.Random(Id, 10 + epoch);
            // Den dras sakta hemåt
            var toward = new Vector2(_home.X - _place.X, _home.Y - _place.Y).LimitLength(2);
            var p = new TilePoint(_place.X + Mathf.RoundToInt(toward.X + r.Range(-3, 3)), _place.Y + Mathf.RoundToInt(toward.Y + r.Range(-2.4f, 2.4f)));
            var to = Spot(p, r);
            if (Land.Grass(p) && Land.Clear(At, to) && Land.Calm(to, Hears + 0.6f)) (_place, _goal) = (p, to);
        }
        if (At.DistanceSquaredTo(_goal) < 4)
        {
            Motion = (now + Id * 31) / (6 * Wildlife.Second) % 4 == 0 ? "vila" : "ata";
            return;
        }
        // Två skutt och en paus
        bool hops = (now + Id * 13) % 23 < 14;
        Motion = hops ? "ga" : "vila";
        Moves = hops;
        if (hops) Go(_goal, 6.0f);
    }

    private void Start(Vector2 from, int now)
    {
        (_state, _danger, _heading, _run) = (State.Bolts, from, Vector2.Zero, 0);
        _luck = Land.Random(Id, now);
        _goal = At;
        Run(now);
    }

    private void Run(int now)
    {
        const float speed = 40;
        Figure = "hare_spring";
        Motion = "ga";
        Moves = true;
        if (Land.Nearest(At, 7, out _) is { } person) _danger = person;
        float left = speed;
        for (int guard = 0; guard < 3 && left > 0; guard++)
        {
            float to = At.DistanceTo(_goal);
            if (to > left)
            {
                Go(_goal, left);
                break;
            }
            At = _goal;
            left -= to;
            var here = TileAt(At);
            bool forest = Land.Map.Inside(here) && Land.Map.TerrainAt(here) == Terrain.Forest;
            if (forest && _run > 3 && Deep(here))
            {
                // In under granarna, och borta en stund
                (_state, Seen, _until) = (State.Gone, 0, now + (int)(_luck.Range(35, 70) * Wildlife.Second));
                Rest();
                return;
            }
            bool safe = _danger.DistanceTo(At) > 8.5f * Tile;
            if ((_run >= 8 && safe && Land.Grass(here)) || _run > 26 || Flight.Next(Land, here, _heading, _danger, ref _luck, _run % 3 == 2 ? 2.4f : 0.7f) is not { } next)
            {
                // Stannar tvärt, reser sig och ser efter
                Rest();
                (_state, _until, _place, _goal, Motion) = (State.Listens, now + 4 * Wildlife.Second, here, At, "lyssna");
                Facing = _danger - At;
                return;
            }
            _heading = new Vector2(next.X - here.X, next.Y - here.Y);
            _goal = TileCenter(next) + new Vector2(_luck.Range(-22, 22), _luck.Range(-22, 22));
            if (!Land.Dry(_goal)) _goal = TileCenter(next);
            _run++;
        }
        if (Seen < 1) Seen = Mathf.Min(1, Seen + 0.3f);
    }

    private void Rest()
    {
        Figure = "hare";
        Moves = false;
    }

    /// <summary>Är det skog på alla sidor, så att granarna skymmer?</summary>
    private bool Deep(TilePoint p) =>
        Land.Map.Inside(new TilePoint(p.X, p.Y + 1)) && Land.Map.TerrainAt(new TilePoint(p.X, p.Y + 1)) == Terrain.Forest && Land.Map.StandingTrees(new TilePoint(p.X, p.Y + 1)) >= 3;

    /// <summary>Tillbaka i ängen, om det är lugnt där. Annars väntar den en stund till.</summary>
    private bool Return(int now)
    {
        var r = Land.Random(Id, now);
        for (int i = 0; i < 6; i++)
        {
            var p = new TilePoint(_home.X + Mathf.RoundToInt(r.Range(-5, 5)), _home.Y + Mathf.RoundToInt(r.Range(-5, 5)));
            if (!Land.Grass(p) || !Land.Calm(TileCenter(p), Hears + 3)) continue;
            (_state, _place, At, Seen) = (State.Grazes, p, Spot(p, r), 0);
            _goal = At;
            return true;
        }
        _until = now + 20 * Wildlife.Second;
        return false;
    }
}
