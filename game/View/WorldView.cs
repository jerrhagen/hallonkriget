using System.Collections.Generic;
using System.Linq;
using Godot;
using Hallonkriget.Game.Net;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Game.View;

/// <summary>
/// Ritar spelet från GameState: marken och det som växer på den, murarna, byggnaderna och personerna.
/// Vyn läser bara; allt spelaren gör går som kommandon genom LocalMatch. Personerna ritas mittemellan
/// två tick. Marken målas av GroundView, och TerrainProps bestämmer vad som står på varje ruta.
/// En ruta är 128 världspixlar (1×-grafiken); kameran zoomar.
/// </summary>
public partial class WorldView : Node2D
{
    public const int Tile = 128;

    private LocalMatch _match = null!;
    private MarkField _field = null!;
    private TerrainProps _props = null!;
    private GroundView _ground = null!;
    private Node2D _flat = null!;
    private Node2D _trapLayer = null!;
    private Node2D _objects = null!;

    /// <summary>Hur varje ruta såg ut när den ritades senast, så att bara det som ändrats ritas om.</summary>
    private ulong[] _drawn = System.Array.Empty<ulong>();
    private List<Sprite2D>?[] _standing = System.Array.Empty<List<Sprite2D>?>();
    private readonly List<TilePoint> _changed = new();

    /// <summary>Hur många av tillståndets byggnader som har fått en vy: antingen ett hus eller en mur.</summary>
    private int _seenBuildings;
    private readonly List<BuildingView> _buildings = new();
    private readonly List<WallView> _walls = new();
    private readonly Dictionary<TilePoint, (bool Armed, Sprite2D Sprite)> _traps = new();
    private readonly Dictionary<int, PersonView> _people = new();

    public LocalMatch Match => _match;

    public void Attach(LocalMatch match)
    {
        _match = match;
        foreach (var child in GetChildren()) child.QueueFree();
        _buildings.Clear();
        _walls.Clear();
        _people.Clear();
        _traps.Clear();
        _seenBuildings = 0;

        var map = match.State.Map;
        _drawn = new ulong[map.TileCount];
        _standing = new List<Sprite2D>?[map.TileCount];
        _field = new MarkField(map.Width, map.Height);
        _props = new TerrainProps(map, _field);
        _ground = new GroundView { Name = "Mark" };
        AddChild(_ground);
        _ground.Attach(map, _field, _props);
        _flat = new Node2D { Name = "Tomter" };
        AddChild(_flat);
        _trapLayer = new Node2D { Name = "Rattfallor" };
        AddChild(_trapLayer);
        _objects = new Node2D { Name = "Objekt", YSortEnabled = true };
        AddChild(_objects);

        _match.Ticked += OnTicked;
        SyncAll(snap: true);
    }

    public override void _ExitTree()
    {
        if (_match is not null) _match.Ticked -= OnTicked;
    }

    private void OnTicked() => SyncAll(snap: false);

    public override void _Process(double delta)
    {
        if (_match is null) return;
        float alpha = Mathf.Clamp(_match.Alpha, 0, 1);
        foreach (var p in _people.Values) p.Interpolate(alpha);
        float seconds = Mathf.Min((float)delta, 0.25f) * _match.Speed;
        var view = GetCanvasTransform().AffineInverse() * GetViewportRect();
        foreach (var b in _buildings) b.Animate(seconds, view);
    }

    /// <summary>Markerar den valda byggnaden, eller ingen med -1.</summary>
    public void SetSelected(int buildingId)
    {
        foreach (var b in _buildings) b.Selected = b.Building.Id == buildingId;
        foreach (var w in _walls) w.Selected = w.Building.Id == buildingId;
    }

    /// <summary>Världskoordinat för mitten av en ruta.</summary>
    public static Vector2 TileCenter(TilePoint p) => new((p.X + 0.5f) * Tile, (p.Y + 0.5f) * Tile);

    public static TilePoint TileAt(Vector2 world) => new(Mathf.FloorToInt(world.X / Tile), Mathf.FloorToInt(world.Y / Tile));

    private void SyncAll(bool snap)
    {
        var state = _match.State;
        SyncMap();
        SyncTraps();

        foreach (var person in state.People)
        {
            if (!_people.TryGetValue(person.Id, out var view))
            {
                view = new PersonView(person, _match.Data);
                _people[person.Id] = view;
                _objects.AddChild(view);
                view.Sync(snap: true);
                continue;
            }
            view.Sync(snap);
        }

        // Soldater som gett upp och djur som sprungit hem finns inte längre i tillståndet.
        if (_people.Count > state.People.Count)
        {
            var alive = new HashSet<int>();
            foreach (var p in state.People) alive.Add(p.Id);
            foreach (var id in _people.Keys.Where(id => !alive.Contains(id)).ToList())
            {
                _people[id].QueueFree();
                _people.Remove(id);
            }
        }

        while (_seenBuildings < state.Buildings.Count)
        {
            var building = state.Buildings[_seenBuildings++];
            if (building.Def.IsWall)
            {
                var wall = new WallView(building, state);
                _walls.Add(wall);
                _objects.AddChild(wall);
                continue;
            }
            var view = new BuildingView(building, state, _match.Data, _flat, PersonById);
            _buildings.Add(view);
            _objects.AddChild(view);
        }
        foreach (var b in _buildings) b.Sync();
        foreach (var w in _walls) w.Sync();
    }

    private Person? PersonById(int id) => _people.TryGetValue(id, out var view) ? view.Person : null;

    /// <summary>Den synliga person som står närmast punkten, inom en halv ruta.</summary>
    public Person? PersonAt(Vector2 world)
    {
        Person? best = null;
        float bestDistance = Tile * 0.45f;
        foreach (var view in _people.Values)
        {
            if (!view.Visible) continue;
            float d = (view.Position + new Vector2(0, -Tile * 0.2f)).DistanceTo(world);
            if (d < bestDistance) (bestDistance, best) = (d, view.Person);
        }
        return best;
    }

    /// <summary>Var personens fötter ritas just nu, eller null när hen är inomhus.</summary>
    public Vector2? PositionOf(Person p) => _people.TryGetValue(p.Id, out var view) && view.Visible ? view.Position : null;

    /// <summary>
    /// Letar upp rutorna som ändrats sedan sist och ritar om dem. Kartans Version räcker inte som
    /// signal: den ökar inte när ett träd fälls eller en sten tas ur en ruta.
    /// </summary>
    private void SyncMap()
    {
        var map = _match.State.Map;
        _changed.Clear();
        for (int y = 0; y < map.Height; y++)
        for (int x = 0; x < map.Width; x++)
        {
            var p = new TilePoint(x, y);
            // Plus ett, så att en ruta som aldrig ritats alltid räknas som ändrad.
            ulong look = 1 + (ulong)map.TerrainAt(p) + ((ulong)map.PathAt(p) << 8) + ((ulong)map.OwnerAt(p) << 16)
                + ((ulong)map.TakenAt(p) << 24) + ((ulong)map.OccupantAt(p) << 32) + ((ulong)map.GrowthLook(p) << 48);
            int i = map.Index(p);
            if (_drawn[i] == look) continue;
            _drawn[i] = look;
            _changed.Add(p);
        }
        if (_changed.Count == 0) return;

        _field.Read(map, HasHouse, IsUnderDoor);
        _ground.Rebuild(_changed);
        // Det som står på en ruta beror också på grannarna: vassen på vattnet, bråten på husen.
        var stale = new SortedSet<int>();
        foreach (var p in _changed)
        for (int dy = -1; dy <= 1; dy++)
        for (int dx = -1; dx <= 1; dx++)
        {
            var q = new TilePoint(p.X + dx, p.Y + dy);
            if (map.Inside(q)) stale.Add(map.Index(q));
        }
        foreach (int i in stale)
        {
            if (_standing[i] is { } old)
                foreach (var sprite in old) sprite.QueueFree();
            var sprites = new List<Sprite2D>();
            _props.AddStanding(map.PointOf(i), sprites);
            foreach (var sprite in sprites) _objects.AddChild(sprite);
            _standing[i] = sprites.Count > 0 ? sprites : null;
        }
    }

    private bool HasHouse(TilePoint p) =>
        _match.State.Map.OccupantAt(p) is > 0 and var id && !_match.State.Buildings[id - 1].Def.IsWall;

    /// <summary>Är rutan den nedre husrutan ovanför en stig till dörren? Då går stigen ända fram till väggen.</summary>
    private bool IsUnderDoor(TilePoint p)
    {
        var map = _match.State.Map;
        if (!HasHouse(p)) return false;
        var below = new TilePoint(p.X, p.Y + 1);
        return map.Inside(below) && map.PathAt(below) == PathState.Trodden
            && _match.State.Buildings[map.OccupantAt(p) - 1].Entrance == below;
    }

    /// <summary>Spelarens egna råttfällor. Fiendens syns inte. En planerad fälla ritas blek tills den är gillrad.</summary>
    private void SyncTraps()
    {
        var gone = new HashSet<TilePoint>(_traps.Keys);
        foreach (var trap in _match.State.Traps)
        {
            if (trap.Owner != _match.LocalPlayer) continue;
            gone.Remove(trap.Tile);
            if (_traps.TryGetValue(trap.Tile, out var seen))
            {
                if (seen.Armed == trap.Armed) continue;
                seen.Sprite.QueueFree();
            }
            var sprite = TerrainArt.Stand(TerrainArt.Get(trap.Armed ? "rattfalla_gillrad" : "rattfalla_planerad"), TileCenter(trap.Tile));
            if (!trap.Armed) sprite.Modulate = new Color(1, 1, 1, 0.55f);
            _trapLayer.AddChild(sprite);
            _traps[trap.Tile] = (trap.Armed, sprite);
        }
        foreach (var tile in gone)
        {
            _traps[tile].Sprite.QueueFree();
            _traps.Remove(tile);
        }
    }
}
