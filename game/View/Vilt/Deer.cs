using System;
using System.Collections.Generic;
using Godot;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Map;
using static Hallonkriget.Game.View.WorldView;

namespace Hallonkriget.Game.View.Vilt;

/// <summary>
/// Rådjuren kommer ut ur skogen i gryningen och skymningen, betar i brynet och går in igen. Varje morgon och kväll väljer de
/// ett nytt bryn, långt från husen. Kommer någon lyfter alla på huvudet, och kommer hen närmare är de borta i några språng.
/// </summary>
internal sealed class Deer
{
    private const float Hears = 9, Bolts = 6.2f;

    /// <summary>Tider då de är ute, i minuter på dygnet. Matchen börjar klockan sex, och då är de kvar en stund.</summary>
    private static readonly (int From, int To)[] Hours = { (3 * 60, 6 * 60 + 50), (19 * 60, 22 * 60 + 40) };

    private readonly Wildlife _land;
    private readonly int _id;
    private readonly List<TilePoint> _edges;
    private readonly List<Animal> _herd = new();
    private int _visit = -1, _gone;

    private Deer(Wildlife land, int id, List<TilePoint> edges)
    {
        (_land, _id, _edges) = (land, id, edges);
        // En get med kid, en bock för sig eller två getter
        string[] who = land.Random(id, 2).Next() switch { < 0.45f => new[] { "radjur", "radjur_kid" }, < 0.7f => new[] { "radjur_bock" }, _ => new[] { "radjur", "radjur", "radjur_bock" } };
        foreach (string figure in who)
        {
            var animal = new Animal(this, id * 10 + _herd.Count, figure, _herd.Count);
            _herd.Add(animal);
            land.Add(animal);
        }
    }

    public static void Settle(Wildlife land)
    {
        var edges = new List<TilePoint>();
        foreach (var p in land.Map.AllTiles())
            if (land.First.At(p) is Terrain.Clearing or Terrain.Meadow && Forest(land, p) is not null) edges.Add(p);
        if (edges.Count < 6) return;
        int herds = Math.Clamp(land.Map.TileCount / 3600, 1, 4);
        for (int i = 0; i < herds; i++) _ = new Deer(land, 200 + i, edges);
    }

    /// <summary>Riktningen in i skogen från en ruta i brynet, eller null. Två rutor djupt, så att de går att gömma.</summary>
    private static (int X, int Y)? Forest(Wildlife land, TilePoint p)
    {
        foreach (var (x, y) in new[] { (-1, 0), (1, 0), (0, -1), (0, 1) })
            if (Trees(p.X + x, p.Y + y) && Trees(p.X + 2 * x, p.Y + 2 * y)) return (x, y);
        return null;

        bool Trees(int x, int y) => new TilePoint(x, y) is var q && land.Map.Inside(q) && land.Map.TerrainAt(q) == Terrain.Forest && land.Map.StandingTrees(q) >= 2;
    }

    // ---- Besöket ----

    private TilePoint _edge;
    private Vector2 _in;
    private int _leaves;

    /// <summary>Var i gryningen eller skymningen är det? Numret på besöket, eller -1 när de är inne i skogen.</summary>
    private int VisitAt(int clock)
    {
        int minute = GameClock.MinuteOfDay(clock);
        for (int i = 0; i < Hours.Length; i++)
        {
            // Flockarna kommer inte samtidigt
            int late = _id % 4 * 14;
            if (minute >= Hours[i].From + late && minute < Hours[i].To - (3 - _id % 4) * 9) return GameClock.Day(clock) * 2 + i;
        }
        return -1;
    }

    /// <summary>Det första djuret i flocken frågar varje tick.</summary>
    private void Plan(int now)
    {
        int visit = VisitAt(_land.Clock);
        if (visit == _visit || (now % 10 != _id % 10 && _visit >= 0)) return;
        if (visit < 0)
        {
            // Dags att gå in
            foreach (var a in _herd) a.GoIn(now, hurry: false);
            _visit = -1;
            return;
        }
        if (now < _gone) return;
        for (int i = 0; i < 24; i++)
        {
            var r = _land.Random(_id, 5000 + visit * 32 + i);
            var p = _edges[(int)(r.Next() * _edges.Count)];
            if (!_land.Grass(p) || Forest(_land, p) is not { } way || _land.HouseWithin(p, 9) || !_land.Calm(TileCenter(p), Hears + 2)) continue;
            (_edge, _in, _visit) = (p, new Vector2(way.X, way.Y), visit);
            _leaves = now;
            foreach (var a in _herd) a.ComeOut(_land.Random(a.Id, 5000 + visit * 32 + 31), now);
            return;
        }
        // Inget lugnt bryn just nu
        _gone = now + 8 * Wildlife.Second;
    }

    private void Alarm(int now)
    {
        _gone = now + 45 * Wildlife.Second;
        foreach (var a in _herd) a.GoIn(now, hurry: true);
        // De kommer ut igen samma kväll, någon annanstans, om det finns tid
        _visit = -2;
    }

    private sealed class Animal : WildAnimal
    {
        private enum State { Inside, Out, In }

        private readonly Deer _herd;
        private readonly int _place;
        private State _state;
        private Vector2 _door;
        private readonly List<Vector2> _stops = new();
        private int _stop, _wait;
        private bool _hurry;

        public Animal(Deer herd, int id, string figure, int place) : base(herd._land, id, figure, 0.37f)
        {
            (_herd, _place) = (herd, place);
            Seen = 0;
        }

        protected override float Size => Figure == "radjur_kid" ? 0.68f : Figure == "radjur_bock" ? 1.05f : 1;

        public void ComeOut(TileRandom r, int now)
        {
            var side = new Vector2(_herd._in.Y, _herd._in.X);
            var edge = TileCenter(_herd._edge) + side * ((_place - 0.5f) * 66 + r.Range(-14, 14));
            // Dörren in i skogen är en och en halv ruta in under träden
            _door = edge + _herd._in * Tile * 1.45f;
            _stops.Clear();
            var from = _door;
            for (int i = 0; i < 4; i++)
            {
                var at = edge - _herd._in * Tile * (0.5f + 0.75f * i + r.Range(-0.25f, 0.55f)) + side * r.Range(-0.9f, 0.9f) * Tile * (i == 0 ? 0.15f : 1);
                if (!Land.Grass(TileAt(at)) || !Land.Clear(from, at)) break;
                _stops.Add(at);
                from = at;
            }
            if (_stops.Count == 0) return;
            (_state, At, _stop, _wait, Seen, _hurry) = (State.Out, _door, 0, now + _place * 22, 0, false);
        }

        public void GoIn(int now, bool hurry)
        {
            if (_state == State.Inside) return;
            _hurry |= hurry;
            if (_state == State.In) return;
            _state = State.In;
            // Den som blir skrämd reagerar inte i samma ögonblick som den bredvid
            _wait = now + (hurry ? 1 + _place * 3 : _place * 14);
        }

        protected override void Tick(int now)
        {
            if (_place == 0) _herd.Plan(now);
            Moves = false;
            if (_state == State.Inside) return;
            var danger = Land.Nearest(At, Hears, out float distance);
            if (danger is { } person && !_hurry)
            {
                if (distance < Bolts) _herd.Alarm(now);
                else
                {
                    Facing = person - At;
                    Motion = "lyssna";
                    return;
                }
            }
            if (now < _wait)
            {
                if (_state == State.In) Motion = "lyssna";
                return;
            }
            if (_state == State.In)
            {
                // Samma väg som de kom, och den är fri
                bool home = Go(_door, _hurry ? 40 : 6.4f);
                Motion = _hurry ? "spring" : "ga";
                Moves = true;
                Fade();
                if (home) (_state, Seen, _hurry) = (State.Inside, 0, false);
                return;
            }
            Fade();
            if (Go(_stops[_stop], 5.6f))
            {
                Motion = "ata";
                if (_wait < now - 1 || _wait == 0) _wait = 0;
                // Betar en stund och går en bit till
                if ((now + Id * 41) % (13 * Wildlife.Second) == 0 && Land.Random(Id, now).Next() < 0.8f)
                    _stop = Mathf.PosMod(_stop + (Land.Random(Id, now + 1).Next() < 0.65f ? 1 : -1), _stops.Count);
                return;
            }
            Motion = "ga";
            Moves = true;
        }

        /// <summary>Under träden syns de inte, och de tonar fram på den sista rutan.</summary>
        private void Fade() => Seen = Mathf.Clamp(At.DistanceTo(_door) / (Tile * 0.8f), 0, 1);
    }
}
