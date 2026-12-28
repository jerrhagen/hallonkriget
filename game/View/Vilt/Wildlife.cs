using System;
using System.Collections.Generic;
using Godot;
using Hallonkriget.Game.Net;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.People;
using Hallonkriget.Sim.Scouts;
using static Hallonkriget.Game.View.WorldView;

namespace Hallonkriget.Game.View.Vilt;

/// <summary>
/// Vardagens djur: haren i ängen, rådjuren i brynet när det skymmer och gryr, kråkorna på åkern, svalorna kring ladan och
/// grodan vid tjärnen. De gör inget ovanligt (det gömda finns i Gomt), och reglerna vet inte om att de finns.
///
/// De räknas en gång per tick ur kartan, matchens frö, ticket och var folk är, och aldrig ur klockan på väggen eller kameran.
/// Därför gör de samma sak hos alla i en nätmatch och när samma match ses om. Den som laddar en sparad match börjar om från
/// det djuren brukar göra vid den tiden: det de flydde från nyss minns de inte.
///
/// De håller sig undan folk, och längre undan när det är strid. Ett djur står bara där det går att stå: Walkable frågas för
/// varje ruta på vägen, och det som byggs där de står flyttar på dem.
/// </summary>
public sealed class Wildlife
{
    public const int Second = GameState.TicksPerSecond;

    private readonly IMatch _match;
    private readonly WorldView _world;
    private readonly Node2D _layer;
    private readonly List<WildAnimal> _animals = new();
    private readonly List<(Vector2 At, bool Fights)> _people = new();
    private readonly HashSet<int> _barns = new();
    private int _houses = -1;

    internal GameMap Map { get; }
    internal MarkField Field { get; }
    internal FirstMap First { get; private set; } = null!;
    internal WorldView World => _world;
    internal int Now => _match.State.TickCount;
    internal int Clock => _match.State.Clock;

    /// <summary>layer är lagret med allt som står på kartan.</summary>
    public Wildlife(IMatch match, WorldView world, MarkField field, Node2D layer)
    {
        (_match, _world, _layer, Map, Field) = (match, world, layer, match.State.Map, field);
        Safely(match.Replay.Map, static (all, map) =>
        {
            all.First = new FirstMap(all.Map, map);
            all.Look();
            Hare.Settle(all);
            Deer.Settle(all);
            Crow.Settle(all);
            Frog.Settle(all);
            all.Barns();
        });
    }

    /// <summary>Går något djur sönder är alla borta tills nästa gård öppnas, och gården går vidare (Ornaments).</summary>
    private void Safely<TWith>(TWith with, Action<Wildlife, TWith> how)
    {
        const string name = "djuren";
        Ornaments.Let(name, this, with, how);
        if (Ornaments.IsBroken(name))
            foreach (var a in _animals) a.Hide();
    }

    internal void Add(WildAnimal animal) => _animals.Add(animal);

    /// <summary>Slumptal som bara beror på kartan, matchens frö, djuret och vad det gäller.</summary>
    internal TileRandom Random(int animal, int about) => new(animal, about, 200 + TerrainProps.Salt);

    /// <summary>Varje tick i simuleringen, när folket har flyttat sig.</summary>
    public void Tick() => Safely(0, static (all, _) =>
    {
        all.Look();
        if (all.Now % (4 * Second) == 0) all.Barns();
        foreach (var a in all._animals) a.Step();
    });

    /// <summary>Varje bildruta. near är det av marken som syns, med lite till.</summary>
    public void Show(float alpha, float seconds, Rect2 near, float zoom) => Safely((alpha, seconds, near, zoom), static (all, s) =>
    {
        foreach (var a in all._animals) a.Show(all._layer, s.alpha, s.seconds, s.near, s.zoom);
    });

    /// <summary>De djur som är framme just nu, för den som ska filma eller granska dem (Viltprov).</summary>
    public IEnumerable<WildAnimal> Out()
    {
        foreach (var a in _animals)
            if (a.IsOut) yield return a;
    }

    // ---- Folk ----

    private void Look()
    {
        _people.Clear();
        foreach (var p in _match.State.People)
            if (!p.Inside) _people.Add((TileCenter(p.Tile), p.CombatTicks > 0));
        // Sixten och Major när de är skickade. Hemma bestämmer vyn var de är, och den vet bara den här datorn: då låtsas djuren inte om dem.
        for (int i = 0; i < _match.State.Players.Count; i++)
            if (_match.State.ScoutOf(i) is { State: not (ScoutState.Home or ScoutState.Hiding) } s) _people.Add((TileCenter(s.Tile), s.State is ScoutState.Chasing or ScoutState.Charging));
    }

    /// <summary>Den närmaste människan inom så många rutor, eller null. Den som slåss märks på dubbelt så långt håll.</summary>
    internal Vector2? Nearest(Vector2 at, float tiles, out float distance)
    {
        Vector2? found = null;
        distance = tiles;
        foreach (var (person, fights) in _people)
        {
            var way = person - at;
            float reach = distance * Tile * (fights ? 2 : 1);
            if (Mathf.Abs(way.X) > reach || Mathf.Abs(way.Y) > reach) continue;
            float d = way.Length() / Tile / (fights ? 2 : 1);
            if (d < distance) (distance, found) = (d, person);
        }
        return found;
    }

    internal bool Calm(Vector2 at, float tiles) => Nearest(at, tiles, out _) is null;

    // ---- Marken ----

    /// <summary>Kan ett djur stå på rutan? Inte i vatten eller myr, på berg eller i hus, och inte på en stig.</summary>
    internal bool Grass(TilePoint p) =>
        Map.Inside(p) && Map.OccupantAt(p) == 0 && Map.PathAt(p) == PathState.None && Map.TerrainAt(p) is Terrain.Clearing or Terrain.Meadow;

    /// <summary>Kan det springa över rutan?</summary>
    internal bool Walkable(TilePoint p) =>
        Map.Inside(p) && Map.OccupantAt(p) == 0 && Map.TerrainAt(p) is Terrain.Clearing or Terrain.Meadow or Terrain.Forest or Terrain.Road or Terrain.Stony;

    /// <summary>Ligger rutan på kartan, och är den obebyggd?</summary>
    internal bool Free(TilePoint p) => Map.Inside(p) && Map.OccupantAt(p) == 0;

    /// <summary>Är punkten fri, också från det målade vattnet, som slingrar sig utanför rutorna?</summary>
    internal bool Dry(Vector2 at) => Field.Sample(at / Tile, Ground.Water) < 0.25f && Field.Sample(at / Tile, Ground.Cliff) < 0.25f;

    /// <summary>Går det att gå rakt från den ena punkten till den andra?</summary>
    internal bool Clear(Vector2 from, Vector2 to)
    {
        int steps = Mathf.CeilToInt(from.DistanceTo(to) / (Tile * 0.2f));
        // En handsbredd på var sida, så att vägen inte skär ett hörn
        var side = (to - from).Orthogonal().Normalized() * Tile * 0.12f;
        for (int i = 0; i <= steps; i++)
        {
            var at = steps == 0 ? to : from.Lerp(to, (float)i / steps);
            if (!Walkable(TileAt(at + side)) || !Walkable(TileAt(at - side)) || !Dry(at)) return false;
        }
        return true;
    }

    /// <summary>Hur långt det är till närmaste hus, i rutor, upp till within.</summary>
    internal bool HouseWithin(TilePoint p, int within)
    {
        foreach (var b in _match.State.Buildings)
        {
            if (b.Stage == Sim.Buildings.BuildingStage.Ruined) continue;
            var d = b.Entrance;
            if (Math.Abs(d.X - p.X) <= within && Math.Abs(d.Y - p.Y) <= within) return true;
        }
        return false;
    }

    // ---- Ladorna ----

    /// <summary>Svalorna bor i ladugården och på logen, och flyttar in när huset är färdigt.</summary>
    private void Barns()
    {
        if (_houses == _match.State.Buildings.Count && Now % (20 * Second) != 0) return;
        _houses = _match.State.Buildings.Count;
        foreach (var b in _match.State.Buildings)
            if (b.Def.Id is "ladugarden" or "logen" && _world.Eyes.Of(b) is { IsKnown: true, Stage: Sim.Buildings.BuildingStage.Done } && _barns.Add(b.Id)) Swallow.MoveIn(this, b);
    }
}

/// <summary>
/// Ett vilt djur. Step räknar ut var det är i nästa tick, och Show ritar det däremellan. Dockan finns bara medan djuret syns.
/// </summary>
public abstract class WildAnimal
{
    private readonly float _scale;
    private Flyer? _node;
    private Vector2 _was;
    private float _wasHeight, _wasSeen;
    private bool _fresh = true;

    protected Wildlife Land { get; }

    /// <summary>Numret bland de vilda djuren: det egna fröet.</summary>
    public int Id { get; }

    public string Figure { get; protected set; }
    public Vector2 At { get; protected set; }

    /// <summary>Hur högt över marken, i världspixlar.</summary>
    public float Height { get; protected set; }

    /// <summary>Hur mycket av djuret som syns, 0 till 1. Det tonar bara där något annat skymmer det: under granarna, i vattenbrynet, högt över skogen.</summary>
    protected float Seen { get; set; } = 1;

    /// <summary>Gångarten när det rör sig, och annars det det gör.</summary>
    protected string Motion { get; set; } = "vila";
    protected bool Moves { get; set; }
    protected Vector2 Facing { get; set; } = Vector2.Right;

    /// <summary>Lutningen i flykten, i radianer uppåt.</summary>
    protected float Pitch { get; set; }

    /// <summary>Syns bara när man är nära nog för att se vad det är.</summary>
    protected virtual float SeenFrom => 0.24f;

    public bool IsOut => Seen > 0.02f;
    public virtual string Doing => Motion;

    protected WildAnimal(Wildlife land, int id, string figure, float scale) => (Land, Id, Figure, _scale) = (land, id, figure, scale);

    public void Step()
    {
        (_was, _wasHeight, _wasSeen) = (At, Height, Seen);
        Tick(Land.Now);
        if (!_fresh && At.DistanceSquaredTo(_was) < Tile * Tile) return;
        // Första gången, eller en förflyttning som ingen ska se
        (_was, _wasHeight, _wasSeen) = (At, Height, Seen);
        _fresh = false;
    }

    protected abstract void Tick(int now);

    public void Show(Node2D layer, float alpha, float seconds, Rect2 near, float zoom)
    {
        float seen = Mathf.Lerp(_wasSeen, Seen, alpha);
        var at = _was.Lerp(At, alpha);
        float height = Mathf.Lerp(_wasHeight, Height, alpha);
        if (_fresh || seen < 0.02f || zoom < SeenFrom || !near.Grow(Tile + height).HasPoint(at))
        {
            Hide();
            return;
        }
        if (_node is null) layer.AddChild(_node = new Flyer(Figure, _scale * Size));
        _node.Visible = true;
        _node.Modulate = new Color(1, 1, 1, seen);
        _node.Doll.SetFigure(Figure);
        // Rådjuren går sakta och syns länge, så de vrider sig. De andra är små eller snabba, och ritas bara från sidan.
        _node.Doll.Face(Facing);
        _node.Show(at, height, Pitch, seconds, Motion, Moves);
    }

    public void Hide()
    {
        if (_node is not null) _node.Visible = false;
    }

    /// <summary>Storleken jämfört med artens: killingen är mindre.</summary>
    protected virtual float Size => 1;

    /// <summary>Går mot målet med så många världspixlar per tick. Svaret är sant när det är framme.</summary>
    protected bool Go(Vector2 to, float speed)
    {
        var way = to - At;
        float left = way.Length();
        if (left > 1) Facing = way;
        if (left <= speed)
        {
            At = to;
            return true;
        }
        At += way / left * speed;
        return false;
    }
}

/// <summary>Dockan på sin plats på marken. Den som flyger lyfts, och skuggan ligger kvar (Shadows).</summary>
public partial class Flyer : Node2D
{
    private Vector2? _drawn;

    public Klippdocka Doll { get; }

    public Flyer(string figure, float scale)
    {
        Doll = new Klippdocka(figure) { Scale = Vector2.One * scale, Quiet = true };
        AddChild(Doll);
    }

    public void Show(Vector2 at, float height, float pitch, float seconds, string motion, bool moves)
    {
        float moved = _drawn is { } from ? at.DistanceTo(from) : 0;
        _drawn = Position = at;
        Doll.Position = new Vector2(0, -height);
        Doll.Rotation = Doll.Mirrored ? pitch : -pitch;
        // Den som är i luften ligger framför husen den flyger över
        ZIndex = height > 12 ? 1 : 0;
        Doll.Aloft = height > 2 ? height : 0;
        if (Doll.Can(motion)) Doll.Play(motion);
        else Doll.Rest();
        Doll.Advance(seconds, moves ? moved / Doll.Scale.X : 0);
    }
}
