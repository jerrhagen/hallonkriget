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
    private readonly Dictionary<int, Vector2> _tracks = new();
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
        Wind.Advance(seconds);
        _ways.Advance(seconds, State.TickCount);
        _debris.Advance(seconds);
        Critters.Advance(seconds, view, zoom);
        for (int i = _entering.Count - 1; i >= 0; i--)
        {
            if (_entering[i].Advance(seconds)) continue;
            _entering[i].QueueFree();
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
        _ways.Tick(State);
    }

    /// <summary>Krattas gruset på rutan ut just nu?</summary>
    public bool IsSpreading(TilePoint tile) => _ways.IsSpreading(tile);

    /// <summary>Det som är tungt och har hjul gör två spår i gräset som ligger kvar en stund. En cykel gör ett.</summary>
    public void Rolled(int person, Vector2 at, bool single)
    {
        if (!_tracks.TryGetValue(person, out var last))
        {
            _tracks[person] = at;
            return;
        }
        if (at.DistanceTo(last) < 26) return;
        _world.Effects.Marks.AddTrack(last, at, 16, single);
        _tracks[person] = at;
    }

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

    /// <summary>Någon gick in på (entered) eller ut ur rutan vid en dörr, eller lämnade något där.</summary>
    public void AtDoor(PersonView v, bool entered, bool left)
    {
        if (HouseAt(v.Person.Tile) is not { DoorSill: { } sill } house) return;
        house.OpenDoor();
        if (entered)
        {
            // Simuleringen är klar med hen vid dörrutan. I bild går hen de sista stegen in.
            var walk = new DoorWalk(v.Figure, v.Position, sill + new Vector2(0, 4), house);
            _entering.Add(walk);
            _objects.AddChild(walk);
        }
        else if (left) v.ComeFrom(sill + new Vector2(0, 4));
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
    public void Drop(string name, Vector2 ground, float height, Vector2 velocity) => _debris.Drop(name, ground, height, velocity);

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
/// De sista stegen in genom dörren. I simuleringen är den som går in inne redan på rutan framför huset; här går hen
/// ända fram, och dörren hålls öppen så länge.
/// </summary>
public partial class DoorWalk : Node2D
{
    private const float Speed = 120;

    private readonly Klippdocka _doll;
    private readonly Vector2 _to;
    private readonly BuildingView _house;

    public DoorWalk(string figure, Vector2 from, Vector2 to, BuildingView house)
    {
        (Position, _to, _house) = (from, to, house);
        _doll = new Klippdocka(figure) { Scale = Vector2.One * PersonView.ScaleOf(figure) };
        _doll.Face(to - from);
        _doll.Walk();
        AddChild(_doll);
    }

    /// <summary>Svarar false när hen är inne.</summary>
    public bool Advance(float seconds)
    {
        float left = Position.DistanceTo(_to), step = Mathf.Min(left, Speed * seconds);
        Position = Position.MoveToward(_to, step);
        _doll.Advance(seconds, step / _doll.Scale.X);
        if (IsInstanceValid(_house)) _house.OpenDoor();
        // Mörkret innanför tar över på det sista steget
        Modulate = new Color(1, 1, 1, Mathf.Clamp(left / 12, 0, 1));
        return left > 1;
    }
}
