using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Hallonkriget.Game.Net;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.Places;

namespace Hallonkriget.Game.View;

/// <summary>
/// En plats som Algot och Holger slåss om (sim/Places): kvarndammen, hållplatsen, dansbanan eller jakttornet, med vimpeln.
///
/// Bilden är ritad ur samma byggkit som husen (art/platser), så den står i en backe som ett hus gör: det som är byggt är vågrätt på
/// sin egen fot, och sakerna och marken följer backen (HouseStand). Till skillnad från ett hus går folk in på en plats. Därför
/// sorteras varje bit för sig: golvet på dansbanan ligger bakom alla som står på det, räcket framtill framför dem, och tornets
/// främre bröstvärn framför gubben som är där uppe.
///
/// Platsen är inget pynt (Ornaments): spelaren behöver den. Den och vimpeln syns för alla, också med Bara det man ser. Vem som är där
/// frågar Eyesight. Utan valet Platser finns det inga, och då ritas ingenting och ingenting räknas.
/// </summary>
public sealed partial class Landmark : Node2D, Lay.ILiftsItself
{
    /// <summary>Så många rutor åt varje håll är bilden från rutan i mitten.</summary>
    private const int Room = 1;

    /// <summary>Så stor del av tiden går den gamla vimpeln ner, innan den nya går upp.</summary>
    private const float DownShare = 0.35f;

    private readonly WorldView _world;
    private readonly IMatch _match;
    private readonly List<HousePart> _parts = new();
    private readonly List<(string Kind, Vector2 At, float Next)> _springs = new();
    private readonly MeshInstance2D _ground;
    private readonly Rect2 _reach;
    private readonly float _phase;
    private readonly RandomNumberGenerator _random = new();
    private float _waited, _clock;

    public Place Place { get; }
    public HouseArt Art { get; }
    public HouseStand Stand { get; }
    public Pennant Flag { get; }

    /// <summary>Platserna i en match, när matchen har några och bilderna finns.</summary>
    public static IEnumerable<Landmark> All(IMatch match, WorldView world, Node2D flat)
    {
        foreach (var p in match.State.Places)
            if (HouseArt.OfPlace(p.Def.Id) is { } art) yield return new Landmark(p, art, match, world, flat);
    }

    /// <summary>Hör rutan till bilden av en plats? Där ritas inget annat som växer eller ligger.</summary>
    public static bool Covers(GameState state, TilePoint t)
    {
        foreach (var p in state.Places)
            if (Math.Abs(p.Tile.X - t.X) <= Room && Math.Abs(p.Tile.Y - t.Y) <= Room) return true;
        return false;
    }

    private Landmark(Place place, HouseArt art, IMatch match, WorldView world, Node2D flat)
    {
        (Place, Art, _match, _world) = (place, art, match, world);
        Name = $"Plats{place.Id}";
        YSortEnabled = true;
        Position = new TilePoint(place.Tile.X - Room, place.Tile.Y - Room).CornerOf(2 * Room + 1);
        Stand = new HouseStand(art, Position);
        _random.Seed = (ulong)(place.Id * 977 + 13);
        _phase = _random.Randf();
        _reach = new Rect2(Position - new Vector2(80, art.Look.Size.Y + 220), art.Look.Size + new Vector2(160, 300));
        flat.AddChild(_ground = BuildingView.Ground(Position, art.Ground!, art.Look.Ground, fades: false));

        var bits = art.Look.Bits;
        var nodes = new Node2D?[bits.Length];
        var size = art.Done.GetSize();
        float back = 0;
        for (int i = 0; i < bits.Length; i++)
        {
            var b = bits[i];
            if (b.IsGround && !art.Parts.Any(p => p.Bit == i)) continue;
            float front = b.Front ?? (b.Feet.Length > 0 ? b.Feet.Max(f => f.Y) : 0), y = front - Stand.Up(b, new Vector2(b.Feet.Length > 0 ? b.Feet[0].X : 0, front));
            var node = new MeshInstance2D { Name = $"Bit{i}", Texture = art.Done, Position = new Vector2(0, y), Material = HouseLight.Unlit };
            if (b.Deck > 0) node.Material = DeckOf(b);
            if (!b.IsGround) HouseStand.Give(node, Stand.Picture(art.Look, new[] { b }, size, y));
            AddChild(nodes[i] = node);
            if (b.IsHouse) back = Mathf.Min(back, y);
        }
        // Stenfoten ligger bakom allt som står på den
        if (Stand.Foot(1, back - 1) is { } foot)
        {
            var under = BuildingView.Foot(foot);
            (under.Position, under.ShowBehindParent) = (new Vector2(0, back - 1), false);
            AddChild(under);
        }
        foreach (var p in art.Parts)
        {
            if (p.Bit < 0 || nodes[p.Bit] is not { } holder) continue;
            var part = new HousePart(p, art.PartSheet, holder.Position + new Vector2(0, Stand.Up(p.Bit, p.Pivot)), _phase + _parts.Count * 0.37f);
            part.Behind(art, Stand, holder.Position, bits: false);
            _parts.Add(part);
            holder.AddChild(part);
        }
        foreach (var (kind, at, _, bit, _) in art.Sources)
            if (kind == "lykta") LightLantern(at, bit, bit >= 0 ? nodes[bit] : null);
            else _springs.Add((kind, at, _random.Randf()));

        var marks = art.Look.Marks!.Value;
        bool roof = marks.Floor > 0;
        Flag = new Pennant(roof, _phase);
        if (roof)
        {
            // På taket hör vimpeln till tornets främre halva, som ligger överst
            var top = nodes.Where((n, i) => n is not null && bits[i].IsHouse).MaxBy(n => n!.Position.Y)!;
            Flag.Position = new Vector2(marks.Pole.X, marks.Pole.Y - Stand.Level(0)) - top.Position;
            top.AddChild(Flag);
        }
        else
        {
            Flag.Position = Stand.Seen(-1, marks.Pole);
            AddChild(Flag);
        }
        PoleAt = Position + marks.Pole + new Vector2(0, marks.PoleUp);
        if (roof) PoleUp = marks.PoleUp + Stand.Under(marks.Pole + new Vector2(0, marks.PoleUp));
        Settle();
    }

    /// <summary>Marken under vimpelstången, i världen, och hur högt över den stången börjar: på tornet sitter den på taket.</summary>
    public Vector2 PoleAt { get; }
    public float PoleUp { get; }

    /// <summary>Marken på platsen, i världen, där den som hissar har linan.</summary>
    public Vector2 LineAt => Position + Art.Look.Marks!.Value.Line;

    /// <summary>Golvet i tornet, så högt över marken i mitten av platsen.</summary>
    public float FloorAt => Art.Look.Marks!.Value.Floor + Stand.Level(0) - Lay.Height(WorldView.TileCenter(Place.Tile));

    // ---- Golvet i det fria ----

    private readonly List<ShaderMaterial> _decks = new();
    private int _light = -1;

    private ShaderMaterial DeckOf(HouseBit b)
    {
        var deck = new ShaderMaterial { Shader = Pictures.Shader("dack") };
        deck.SetShaderParameter("horn", Position - new Vector2(0, Art.Look.Size.Y));
        deck.SetShaderParameter("upp", b.Deck + Stand.Under(b.Place.GetCenter(), Art.Look.Together ? 0 : b.House));
        _decks.Add(deck);
        return deck;
    }

    /// <summary>Skuggorna på golvet flyttar sig med solen, som de på marken.</summary>
    private void FollowSun()
    {
        if (_light == Sun.Version || _decks.Count == 0) return;
        _light = Sun.Version;
        foreach (var deck in _decks) deck.SetShaderParameter("langd", Sun.Cast);
    }

    // ---- Lyktorna ----

    private readonly List<Vector2> _lanterns = new();

    private void LightLantern(Vector2 at, int bit, Node2D? holder)
    {
        if (holder is null) return;
        holder.AddChild(new Glow(Stand.Seen(bit, at) - holder.Position, 46, Glow.Flame, 0.62f));
        _lanterns.Add(Position + at);
    }

    /// <summary>Lyktornas sken på marken runt om, i ljuskartans gröna kanal.</summary>
    public void AddPools(Stamps pools)
    {
        if (_lanterns.Count == 0) return;
        float x = Position.X + Art.Look.Size.X / 2;
        foreach (float side in new[] { -110f, 0f, 110f })
            pools.Add(new Vector2(x + side, Position.Y - 150), new Vector2(330, 280), new Color(0.55f * Mathf.Clamp(Daylight.Darkness * 1.6f, 0, 1), 0, 0));
    }

    // ---- Vimpeln ----

    private float _progress;

    /// <summary>Vimpeln som den ska vara nu, utan att den rör sig dit: matchen har just öppnats.</summary>
    private void Settle()
    {
        (_progress, _hung) = (Taking ? Share : 0, Place.Flag);
        ShowFlag();
    }

    /// <summary>Håller någon på att hissa, och får den som tittar veta det? Gubben syns bara där någon ser, och det gör hissandet också.</summary>
    private bool Taking => Place.Taker != GameMap.NoOwner && _world.Eyes.Sees(Place.Tile);

    private float Share => Place.TakeTicks / (float)_match.Data.Places!.TakeTicks;

    /// <summary>Hur mycket som är kvar av hissandet, 0 till 1, eller null när ingen hissar. För gubben som drar i linan.</summary>
    public float? Hoisting => Taking ? _progress : null;

    private void ShowFlag()
    {
        bool empty = Place.Flag == GameMap.NoOwner;
        byte owner = Place.Flag;
        float raised = 1;
        if (_progress > 0)
        {
            byte taker = Taking ? Place.Taker : _taker;
            _taker = taker;
            if (empty) (owner, raised) = (taker, _progress);
            else if (_progress < DownShare) raised = 1 - _progress / DownShare;
            else (owner, raised) = (taker, (_progress - DownShare) / (1 - DownShare));
        }
        Flag.Cloth = owner == GameMap.NoOwner ? null : (_match.State.Players[owner].Faction, PersonView.PlayerColors[owner % PersonView.PlayerColors.Length]);
        Flag.Raised = raised;
    }

    private bool _held;

    /// <summary>Gubben håller i linan där, två punkter i bild. Sägs till varje bildruta så länge han gör det.</summary>
    public void Hold(Vector2 a, Vector2 b)
    {
        var to = new Transform2D(0, Flag.Scale, 0, Position + (Flag.GetParent() == this ? Vector2.Zero : ((Node2D)Flag.GetParent()).Position) + Flag.Position).AffineInverse();
        (a, b) = (to * a, to * b);
        Flag.Held = a.Y < b.Y ? (a, b) : (b, a);
        _held = true;
    }

    private byte _taker = GameMap.NoOwner, _hung = GameMap.NoOwner;

    private void HoistFlag(float seconds)
    {
        if (Place.Flag != _hung)
        {
            // Den är uppe: nu är den nya den som hänger där
            _hung = Place.Flag;
            _progress = 0;
        }
        // Simuleringen räknar en gång i sekunden. Vyn går jämnt dit, och när gubben går därifrån åker allt tillbaka fortare än det kom
        float want = Taking ? Share : 0, pace = _match.Data.Places!.TakeTicks / (float)GameState.TicksPerSecond;
        _progress = Mathf.MoveToward(_progress, want, seconds * (want < _progress ? 0.6f : 1.15f / pace));
        ShowFlag();
    }

    // ---- Varje bildruta ----

    public void Advance(float seconds, float zoom, Rect2 view)
    {
        HoistFlag(seconds);
        if (!_held) Flag.Held = null;
        _held = false;
        bool shown = view.Intersects(_reach);
        if (Visible != shown) Visible = _ground.Visible = shown;
        if (!shown) return;
        FollowSun();
        Flag.Advance(seconds, zoom);
        // Tolv bilder i sekunden, som husens delar
        _waited += seconds;
        if (_waited < 1 / Klippdocka.Fps) return;
        seconds = _waited;
        _waited = 0;
        _clock += seconds;
        float wind = Wind.At(Position);
        foreach (var p in _parts) p.Advance(seconds, _clock, true, 0, wind);
        for (int i = 0; i < _springs.Count; i++)
        {
            var (kind, at, next) = _springs[i];
            if ((next -= seconds) <= 0) next = Spring(kind, Position + at);
            _springs[i] = (kind, at, next);
        }
    }

    /// <summary>Vattnet som rör sig: ringarna där fisken vakar och under hjulet. Svarar hur länge det är till nästa.</summary>
    private float Spring(string kind, Vector2 at)
    {
        if (kind == "fors")
        {
            _world.Effects.Ripple(at + new Vector2(_random.RandfRange(-13, 13), _random.RandfRange(-3, 9)), 0.32f);
            return _random.RandfRange(0.18f, 0.4f);
        }
        _world.Effects.Ripple(at + new Vector2(_random.RandfRange(-10, 10), _random.RandfRange(-3, 3)), 0.55f);
        return _random.RandfRange(1.8f, 4.2f);
    }
}
