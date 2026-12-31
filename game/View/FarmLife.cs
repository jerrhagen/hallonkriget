using System;
using System.Collections.Generic;
using Godot;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Game.View;

/// <summary>
/// Det som lever på gården utöver figurerna själva, samlat på ett ställe för WorldView: vinden, var folk ritas på
/// stigen (PathWalk) och på ett bygge (Crew), dörrarna som öppnas, det som rasar (Debris), högarna efter en rivning och
/// småkrypen (Critters). Läser bara tillståndet.
/// </summary>
public sealed class FarmLife
{
    private const float HeapStays = 22, HeapFades = 4;

    private readonly WorldView _world;
    private readonly Node2D _objects;
    private readonly Crew _crew;
    private readonly Debris _debris;
    private readonly WayWork _ways;
    private readonly Dictionary<TilePoint, BuildingView> _doors = new();
    private readonly List<(Sprite2D Sprite, float Age, Vector2 Size)> _heaps = new();
    private readonly List<DoorWalk> _entering = new();
    private readonly List<BuildingView> _collapsing = new();
    private int _doorsOf = -1;

    public Critters Critters { get; }

    public FarmLife(WorldView world, Node2D objects, Node2D flat)
    {
        (_world, _objects) = (world, objects);
        _crew = new Crew(world, objects);
        flat.AddChild(_ways = new WayWork(world.Field));
        world.AddChild(_debris = new Debris(world.Effects));
        world.AddChild(Critters = new Critters(world));
    }

    private GameState State => _world.Match.State;

    // ---- Varje bildruta ----

    public void Advance(float seconds, Rect2 view, float zoom)
    {
        Ornaments.Let("vinden", _world.Match, seconds, static (match, s) =>
        {
            Wind.Follow(match);
            Wind.Advance(s);
        });
        _ways.Advance(seconds, State.TickCount, view);
        _debris.Advance(seconds);
        Critters.Advance(seconds, view, zoom);
        for (int i = _entering.Count - 1; i >= 0; i--)
        {
            // Rivs huset medan någon står i dörren försvinner hen med det
            bool here = GodotObject.IsInstanceValid(_entering[i]);
            if (here && _entering[i].Advance(seconds)) continue;
            if (here)
            {
                _entering[i].StepOut();
                _entering[i].QueueFree();
            }
            _entering.RemoveAt(i);
        }
        for (int i = _heaps.Count - 1; i >= 0; i--)
        {
            var (sprite, age, size) = _heaps[i];
            age += seconds;
            var tile = WorldView.TileAt(sprite.Position);
            if (age < HeapStays && State.Map.Inside(tile) && State.Map.OccupantAt(tile) != 0) age = HeapStays;
            if (age > HeapStays + HeapFades)
            {
                sprite.QueueFree();
                _heaps.RemoveAt(i);
                continue;
            }
            // Bärs bort: högen sjunker ihop innan den är borta
            float left = 1 - Mathf.Clamp((age - HeapStays) / HeapFades, 0, 1);
            sprite.Scale = size * new Vector2(0.5f + 0.5f * left, left);
            sprite.Modulate = new Color(1, 1, 1, Mathf.Min(1, left * 2));
            _heaps[i] = (sprite, age, size);
        }
        for (int i = _collapsing.Count - 1; i >= 0; i--)
        {
            if (_collapsing[i].Collapse(seconds)) continue;
            LeaveHeaps(_collapsing[i]);
            _collapsing[i].Remove();
            _collapsing.RemoveAt(i);
        }
    }

    public void Tick()
    {
        _crew.Forget(State.TickCount);
        _ways.Tick(State, _world.Eyes);
    }

    /// <summary>Krattas gruset på rutan ut just nu?</summary>
    public bool IsSpreading(TilePoint tile) => _ways.IsSpreading(tile);

    // ---- Folket ----

    /// <summary>
    /// Var personen ritas, räknat från sin plats i simuleringen, när det är stigen eller bygget som bestämmer.
    /// Null: som vanligt. now är där hen är ritad just nu.
    /// </summary>
    public Vector2? Offset(Person p, Vector2 sim, Vector2 now)
    {
        if (p.Unit >= 0) return null;
        if (p.Role == PersonRole.Laborer && _crew.Step(p, State, sim, now) is { } placed) return placed;
        return PathWalk.At(p, State.Map, _world.Field) is { } at ? at - sim : null;
    }

    public float LiftOf(int person, float alpha) => _crew.LiftOf(person, alpha);
    public (string? Motion, int Side)? Doing(int person) => _crew.Doing(person);
    public (string? Motion, int Side)? Waiting(int person) => _crew.Waiting(person);
    public Vector2? Goal(int person) => _crew.Goal(person);
    public bool Swings(int person) => _crew.Swings(person);
    public bool Admires(int person) => _crew.Admires(person, State.TickCount);

    // ---- Dörrarna ----

    /// <summary>
    /// PersonView tar vid när DoorWalk säger till, och aldrig på klockan: då syns hen två gånger i samma bild, en gång i dörren och en
    /// på trappan. Tiden är bara till för den vars dörr försvann, och så här mycket längre än den tar.
    /// </summary>
    private const float Late = 0.4f;

    /// <summary>Någon gick in på (entered) eller ut ur rutan vid en dörr, eller lämnade något där.</summary>
    public void AtDoor(PersonView v, bool entered, bool left)
    {
        if (HouseAt(v.Person.Tile) is not { } house || !_world.Eyes.Sees(house.Building)) return;
        if (left && house.BenchOf(v.Person.Id) is { } bench)
        {
            // Hen stod redan ute vid sitt arbete och går därifrån
            v.ComeFrom(bench, 0, 0);
            return;
        }
        if (house.DoorSill is not { } sill) return;
        house.OpenDoor();
        if (entered)
        {
            // Simuleringen är klar med hen vid dörrutan. I bild går hen de sista stegen in.
            var walk = new DoorWalk(v.Figure, v.Position, sill.At, sill.Up, house) { Person = v.Person.Id };
            v.GoIn(walk);
            _entering.Add(walk);
            _objects.AddChild(walk);
        }
        else if (left)
        {
            bool shows = house.Life?.Doorway is not null;
            if (shows && _entering.Find(w => GodotObject.IsInstanceValid(w) && w.Person == v.Person.Id && !w.IsLeaving) is { } same)
            {
                // Den som bara lämnar av något är ute igen i nästa tick, medan hen ännu är på väg in i bild. Hen vänder innanför dörren.
                v.ComeFrom(sill.At + new Vector2(0, 4), sill.Up, same.TurnBack() + Late);
                same.IsOut = v.StepOut;
                return;
            }
            v.ComeFrom(sill.At + new Vector2(0, 4), sill.Up, shows ? DoorWalk.OutTime + Late : 0);
            if (!shows) return;
            var walk = new DoorWalk(v.Figure, v.Position, sill.At, sill.Up, house, isLeaving: true) { Person = v.Person.Id, IsOut = v.StepOut };
            _entering.Add(walk);
            _objects.AddChild(walk);
        }
    }

    private BuildingView? HouseAt(TilePoint tile)
    {
        if (_doorsOf != _world.HouseCount)
        {
            _doors.Clear();
            foreach (var b in _world.Houses) _doors[b.Building.Entrance] = b;
            _doorsOf = _world.HouseCount;
        }
        return _doors.TryGetValue(tile, out var house) && !house.Building.Demolished ? house : null;
    }

    // ---- Det som rasar ----

    /// <summary>name är "brada", "panna" eller "sten".</summary>
    public void Drop(string name, Vector2 ground, float height, Vector2 velocity)
    {
        if (_world.Eyes.Sees(ground)) _debris.Drop(name, ground, height, velocity);
    }

    /// <summary>En skur av bitar ur något som just gick sönder.</summary>
    public void Burst(string name, Vector2 ground, float height, int count)
    {
        for (int i = 0; i < count; i++)
        {
            float a = i * 2.4f;
            Drop(name, ground + new Vector2(Mathf.Cos(a) * 16, Mathf.Sin(a) * 6), height * (0.4f + 0.6f * (i * 0.37f % 1)), new Vector2(Mathf.Cos(a) * 58, Mathf.Sin(a) * 24 + 8));
        }
    }

    /// <summary>Bygget är klart.</summary>
    public void Finished(Building b) => _crew.Finished(b.Id, State.TickCount);

    /// <summary>Huset är borta ur tillståndet. Revs det i lugn och ro är det redan nere; annars rasar det nu.</summary>
    public void Gone(BuildingView house)
    {
        _doorsOf = -1;
        if (house.BeginCollapse())
        {
            _collapsing.Add(house);
            return;
        }
        LeaveHeaps(house);
        house.Remove();
    }

    private void LeaveHeaps(BuildingView house)
    {
        if (house.Site is null) return;
        foreach (var (heap, at) in house.Site.LeaveHeaps()) Leave(heap, at);
    }

    /// <summary>En hög som ligger kvar en stund.</summary>
    public void LeaveHeap(string name, Vector2 at, float size, int look)
    {
        var heap = LifeArt.Node(LifeArt.Pick(name, look));
        heap.Scale *= size;
        Leave(heap, at);
    }

    private void Leave(Sprite2D heap, Vector2 at)
    {
        heap.Position = at;
        _objects.AddChild(heap);
        _heaps.Add((heap, 0, heap.Scale));
    }
}

/// <summary>
/// Stegen över tröskeln, in eller ut. I simuleringen är den som går in inne redan på rutan framför huset; här går hen ända fram, och
/// dörren hålls öppen så länge. Innanför tröskeln ritas hen i husets dörröppning (Doorway), bakom posterna, tills mörkret tar över.
/// Den som går ut kommer samma väg, tills PersonView tar vid på trappan.
/// </summary>
public partial class DoorWalk : Node2D, Lay.ILiftsItself
{
    private const float Speed = 120, Slow = 62;

    /// <summary>Mörkret innanför dörren.</summary>
    private static readonly Color Dark = new(0.30f, 0.24f, 0.22f);

    /// <summary>Så lång tid tar det att komma ut ur mörkret.</summary>
    public const float OutTime = (Doorway.Deep + 4) / Slow;

    private readonly Klippdocka _doll;
    private readonly Vector2 _sill;
    private readonly float _up;
    private readonly BuildingView _house;
    private bool _out, _turns;
    private Vector2 _at;
    private Doorway? _doorway;

    /// <summary>sill är marken vid tröskeln, och up hur högt över den tröskeln sitter.</summary>
    public DoorWalk(string figure, Vector2 from, Vector2 sill, float up, BuildingView house, bool isLeaving = false)
    {
        (_at, _sill, _up, _house, _out) = (from, sill + new Vector2(0, 4), Mathf.Max(0, up), house, isLeaving);
        if (_out) _at = _sill - new Vector2(0, Doorway.Deep + 4);
        _doll = new Klippdocka(figure) { Scale = Vector2.One * PersonView.ScaleOf(figure) };
        _doll.Face(_out ? new Vector2(0, 1) : sill - from);
        _doll.Walk();
        AddChild(_doll);
        Place();
    }

    /// <summary>Vem det är, så att samma person inte ritas två gånger i dörren.</summary>
    public int Person { get; init; } = -1;

    /// <summary>Den som ska synas i stället när hen är ute på trappan.</summary>
    public Action<Klippdocka>? IsOut { get; set; }

    public void StepOut() => IsOut?.Invoke(_doll);

    /// <summary>Vänd som hen redan var, så att det hen bär inte byter sida på tröskeln.</summary>
    public void FaceLike(Klippdocka doll)
    {
        _doll.FaceLike(doll);
        _doll.Face(_sill - _at);
    }

    /// <summary>På väg ut, eller på väg in för att vända.</summary>
    public bool IsLeaving => _out || _turns;

    /// <summary>Hen ska ut igen så fort hen är inne. Svarar hur länge det dröjer tills hen står på tröskeln.</summary>
    public float TurnBack()
    {
        _turns = true;
        return Mathf.Max(0, Left) / Speed + (Doorway.Deep + 4 + Mathf.Min(0, Left)) / Slow + OutTime;
    }

    /// <summary>Så långt är det kvar till tröskeln, och mindre än noll innanför.</summary>
    public float Left => _at.Y < _sill.Y ? _at.Y - _sill.Y : _at.DistanceTo(_sill);

    /// <summary>Svarar false när hen är inne, eller ute.</summary>
    public bool Advance(float seconds)
    {
        if (!IsInstanceValid(_house)) return false;
        var before = _at;
        float step = Speed * seconds, left = Left;
        if (_out) _at.Y += Slow * seconds;
        else if (left > 0)
        {
            _at = _at.MoveToward(_sill, step);
            if (step > left) _at = _sill - new Vector2(0, 0.01f + (step - left) * Slow / Speed);
        }
        else _at.Y -= Slow * seconds;
        if (_turns && !_out && Left <= -Doorway.Deep - 4)
        {
            _out = true;
            _doll.Face(new Vector2(0, 1));
        }
        if (_out ? Left >= 0 : Left <= -Doorway.Deep - 4) return false;
        if (Left < 0 && _doorway is null)
        {
            // Ett hus som saknar öppning att gå in i: som förut är hen borta vid tröskeln
            if ((_doorway = _house.Life?.Doorway) is null) return false;
            _doorway.Take(this);
            if (!_out) _doll.Face(new Vector2(0, -1));
        }
        Place();
        _doll.Advance(seconds, _at.DistanceTo(before) / _doll.Scale.X);
        _house.OpenDoor();
        return true;
    }

    private void Place()
    {
        if (_doorway is not null)
        {
            // Mörkret innanför tar över steg för steg
            float deep = Mathf.Clamp(-Left / (Doorway.Deep + 4), 0, 1);
            Modulate = Colors.White.Lerp(Dark, Mathf.SmoothStep(0.1f, 0.8f, deep)) with { A = 1 - Mathf.SmoothStep(0.55f, 1, deep) };
            Position = _doorway.Spot(_at);
            _doll.Position = Vector2.Zero;
            return;
        }
        Position = Lay.Point(_at);
        // Uppför trappan
        _doll.Position = new Vector2(0, -_up * Mathf.Clamp(1 - Left / PersonView.Stairs, 0, 1));
    }
}
