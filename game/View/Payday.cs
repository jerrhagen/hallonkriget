using System.Collections.Generic;
using System.Linq;
using Godot;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Events;
using Hallonkriget.Sim.Map;

namespace Hallonkriget.Game.View;

/// <summary>
/// Det som händer när en plats betalar: bussen kommer till hållplatsen, och spelmannen spelar på dansbanan. Bara när någons vimpel
/// hänger där. Tiden kommer alltid ur reglerna (GameState.TicksToPayment), så bussen bromsar in i samma tick som kaffet är framme.
///
/// Det här är pynt (Ornaments, namnet är bussen): gåvan kommer ändå. Platsen och vimpeln är det inte, och de ligger i Landmark.
/// Bussen kör som mejeribilen (Highway och RoadCar), i tick, och ritas mitt emellan två.
/// </summary>
public sealed partial class Payday : Node
{
    private const float Speed = 230, Brakes = 150, Starts = 90, Dt = 1f / GameState.TicksPerSecond;

    /// <summary>Så länge står bussen vid hållplatsen, och så länge spelar spelmannen innan och efter att platsen har betalat, i tick.</summary>
    private const int Stops = 60, TunesUp = 40, PlaysOn = 260;

    private readonly WorldView _world;
    private readonly List<Bus> _buses = new();
    private readonly List<Musician> _musicians = new();

    public Payday(WorldView world)
    {
        _world = world;
        Name = "Betaldag";
        Highway? road = null;
        foreach (var l in world.Landmarks)
        {
            if (l.Place.Def.Id == "hallplatsen" && (road ??= Highway.Of(world.Match.State.Map, world.Field)) is { } way && Bus.Reaches(way, l)) _buses.Add(new Bus(world, l, way));
            if (l.Place.Def.Id == "dansbanan") _musicians.Add(new Musician(world, l));
        }
    }

    public void Tick()
    {
        foreach (var b in _buses) b.Tick();
        foreach (var m in _musicians) m.Tick();
    }

    public void Show(float alpha, float seconds, Rect2 near)
    {
        foreach (var b in _buses) b.Show(alpha, seconds, near);
        foreach (var m in _musicians) m.Show(seconds);
    }

    /// <summary>En plats betalade. Humöret syns på folket: några av dem gnolar.</summary>
    public void Paid(GameEvent e)
    {
        if (e.Good >= 0) return;
        foreach (var p in _world.People)
            if (p.Visible && p.Person.Owner == e.Player && new TileRandom(p.Person.Id, _world.Match.State.TickCount, 82).Chance(0.35f)) _world.Effects.Float("not", p.Position, p.Tall + 4);
    }

    /// <summary>Tick till den betalar, eller -1 när ingen vimpel hänger där.</summary>
    private static int Left(WorldView world, Landmark l) => l.Place.Flag == GameMap.NoOwner ? -1 : world.Match.State.TicksToPayment(l.Place);

    private sealed class Bus
    {
        private readonly WorldView _world;
        private readonly Landmark _stop;
        private readonly Highway _road;
        private readonly RoadCar _node;

        /// <summary>Var bussen är, ett läge per tick, från kartans kant tills den står stilla vid hållplatsen.</summary>
        private readonly List<float> _way = new();
        private Traces.Rut? _rut;
        private float _at = -1, _was, _speed;
        private int _waits;

        /// <summary>Står hållplatsen vid landsvägen?</summary>
        public static bool Reaches(Highway road, Landmark stop)
        {
            var at = WorldView.TileCenter(stop.Place.Tile);
            return road.Stands(road.Nearest(at)).Middle.DistanceTo(at) < WorldView.Tile * 4;
        }

        public Bus(WorldView world, Landmark stop, Highway road)
        {
            (_world, _stop, _road) = (world, stop, road);
            world.Objects.AddChild(_node = new RoadCar(PlaceArt.Bus.Node, "buss_", "busshjul") { Visible = false });
            float halt = road.Nearest(WorldView.TileCenter(stop.Place.Tile)), at = 0, speed = Speed;
            while (at < halt - 0.5f)
            {
                _way.Add(at);
                // Så fort att den precis hinner stanna
                float wanted = Mathf.Min(Speed * road.Ease(at), Mathf.Sqrt(2 * Brakes * (halt - at)) * 0.98f);
                speed = Mathf.Max(6, Mathf.MoveToward(speed, wanted, (wanted < speed ? Brakes * 1.4f : Starts) * Dt));
                at = Mathf.Min(halt, at + speed * Dt);
            }
            _way.Add(halt);
        }

        public void Tick()
        {
            if (_at < 0)
            {
                if (_way.Count < 2 || Left(_world, _stop) is var left && (left <= 0 || left >= _way.Count)) return;
                // Från kartans kant, eller mitt på vägen när vimpeln hissades sent eller matchen just har öppnats
                (_at, _was, _waits, _speed) = (_way[^(left + 1)], _way[^(left + 1)], Stops, 0);
                _node.Modulate = new Color(1, 1, 1, left == _way.Count - 1 ? 1 : 0);
                _rut?.Lift(done: true);
                _rut = _world.Traces.Open(narrow: false, one: false);
                return;
            }
            _was = _at;
            if (_at < _way[^1])
            {
                int next = Left(_world, _stop);
                // Den räknar ner tick för tick. Är betalningen redan förbi är den framme
                _at = next > 0 && next < _way.Count ? _way[^(next + 1)] : _way[^1];
            }
            else if (_waits > 0)
            {
                if (_waits-- == Stops) Audio.GameAudio.Hear("bussdorr", _road.Stands(_at).Middle);
            }
            else
            {
                _speed = Mathf.MoveToward(_speed, Speed * _road.Ease(_at), Starts * Dt);
                _at += _speed * Dt;
            }
            if (_was >= _road.Length)
            {
                _rut?.Lift(done: true);
                (_rut, _at, _node.Visible) = (null, -1, false);
                if (Audio.GameAudio.Instance is { } quiet) quiet.Bus = null;
                return;
            }
            var (near, far, way) = _road.Stands(_was).BackWheels;
            _rut?.Roll(near, far, way);
        }

        public void Show(float alpha, float seconds, Rect2 view)
        {
            if (_at < 0) return;
            float at = Mathf.Lerp(_was, _at, alpha);
            var stands = _road.Stands(at);
            _node.Visible = view.Grow(2 * WorldView.Tile).HasPoint(Lay.Point(stands.Middle));
            if (_node.Modulate.A < 1) _node.Modulate = new Color(1, 1, 1, Mathf.Min(1, _node.Modulate.A + seconds * 2));
            float speed = (_at - _was) / Dt;
            if (Audio.GameAudio.Instance is { } audio) audio.Bus = stands.Middle;
            _node.Show(stands, at, speed, seconds);
            _rut?.Reach(stands.BackWheels.Near, stands.BackWheels.Far, stands.BackWheels.Way);
            if (_node.Visible && speed > 120 && _world.Match.State.TickCount is var now && now % 3 == 0 && _dust != now)
            {
                _dust = now;
                _world.Effects.KickUp(stands.BackWheels.Near - stands.Way * 14, 0.7f);
            }
        }

        private int _dust;
    }

    /// <summary>Spelmannen på dansbanans estrad, med dragspelet. Han kommer strax innan det börjar och går när han har spelat klart.</summary>
    private sealed class Musician
    {
        private readonly WorldView _world;
        private readonly Landmark _place;
        private readonly Klippdocka _doll;
        private readonly Vector2 _at;
        private int _until = -1;

        /// <summary>Så högt över framkanten är estradens golv där han står, i världspixlar.</summary>
        private const float StageFloor = 19;

        public Musician(WorldView world, Landmark place)
        {
            (_world, _place) = (world, place);
            var stage = place.Art.Look.Bits.First(b => b.Name == "estrad");
            // Han sorteras strax framför estraden, bakom alla som dansar, och står på dess golv
            float front = stage.Front!.Value + 0.5f;
            _at = new Vector2(168, front);
            var holder = new Node2D { Name = "Spelman", Position = _at - new Vector2(0, place.Stand.Up(stage, _at)) };
            _doll = new Klippdocka("s_kusk") { Visible = false, Position = new Vector2(0, -StageFloor), Scale = Vector2.One * PersonView.ScaleOf("s_kusk") };
            _doll.Face(Vector2.Right);
            holder.AddChild(_doll);
            place.AddChild(holder);
        }

        public void Tick()
        {
            int now = _world.Match.State.TickCount, left = Left(_world, _place);
            if (left >= 0 && left <= TunesUp) _until = now + left + PlaysOn;
            bool plays = _until > now;
            if (plays && !_doll.Visible) (_doll.Visible, _doll.Modulate) = (true, new Color(1, 1, 1, 0));
            if (!plays) return;
            if (left > TunesUp || left == 0)
            {
                _doll.Play("spelar_dragspel");
                Audio.GameAudio.Accordion(_place.Position + _at);
            }
            else _doll.Rest();
            if (_doll.Motion == "spelar_dragspel" && now % 9 == 0) _world.Effects.Float("not", _place.Position + _at + new Vector2(now % 18 == 0 ? 26 : -26, 0), StageFloor + 58);
        }

        public void Show(float seconds)
        {
            if (!_doll.Visible) return;
            float alpha = Mathf.MoveToward(_doll.Modulate.A, _until > _world.Match.State.TickCount ? 1 : 0, seconds * 3);
            _doll.Modulate = new Color(1, 1, 1, alpha);
            _doll.OnScreen = _place.Visible;
            _doll.Advance(seconds, 0);
            if (alpha <= 0) _doll.Visible = false;
        }
    }
}
