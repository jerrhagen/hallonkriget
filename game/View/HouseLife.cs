using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Hallonkriget.Game.View;

/// <summary>
/// Livet i ett färdigt hus: de rörliga delarna (HousePart), det som sprutar, ångar och surrar, dörren som öppnas när
/// någon går in eller ut, och luckorna och lakanet när huset är taget. Allt som hör till arbetet står still när ingen
/// arbetar. Nodens läge är där huset sorteras (HouseStand.Front), strax framför husets bild.
/// </summary>
public partial class HouseLife : Node2D
{
    private const float DoorTime = 0.9f;

    private readonly HouseArt _art;
    private readonly HouseStand _stand;
    private readonly WorldView _world;
    private readonly Vector2 _corner;
    private readonly List<HousePart> _parts = new();
    private readonly float[] _next;
    private readonly List<Swarm> _swarms = new();
    private readonly RandomNumberGenerator _random = new();
    private readonly string _faction;
    private readonly float _phase;
    private readonly (MeshInstance2D Node, int Bit)[] _before;
    private readonly HashSet<string> _inHands;
    private readonly string?[] _sourcePart;
    private string? _holding;
    private Doorway? _doorway;
    private Material? _wall;
    private Node2D? _closed;
    private Sprite2D? _spider;
    private float _waited, _clock, _doorLeft, _open, _shut;
    private bool _taken;

    /// <summary>corner är husets nedre vänstra hörn i världen.</summary>
    public HouseLife(HouseArt art, HouseStand stand, WorldView world, Vector2 corner, string faction, int seed, string house)
    {
        _inHands = WorkPlaces.InHands(house);
        (_art, _stand, _world, _corner, _faction) = (art, stand, world, corner, faction);
        Position = new Vector2(0, stand.Front + 0.3f);
        _random.Seed = (ulong)seed;
        _phase = _random.Randf();
        _clock = _phase * 10;
        _waited = -_phase / Klippdocka.Fps;
        _before = Doorway.InFront(art, stand, WorkPlaces.Before(house, art)).ToArray();
        foreach (var p in art.Parts)
        {
            // Det som hänger på en sak som sorteras för sig följer med den
            Node2D holder = _before.FirstOrDefault(b => b.Bit >= 0 && b.Bit == p.Bit).Node ?? (Node2D)this;
            var part = new HousePart(p, art.PartSheet, holder.Position + new Vector2(0, stand.Up(p.Bit, p.Pivot)), _phase + _parts.Count * 0.37f);
            part.Behind(art, stand, holder.Position);
            _parts.Add(part);
            holder.AddChild(part);
        }
        // Vippan och stången rörs av samma händer
        foreach (var hanging in _parts.Where(p => p.Spec.Motion == "folj"))
            if (_parts.Find(p => p.Spec.Motion == "gung" && p.Spec.Bit == hanging.Spec.Bit) is { } beam)
            {
                hanging.HangFrom(beam);
                if (_inHands.Contains(hanging.Spec.Name)) _inHands.Add(beam.Spec.Name);
            }
        // Det som sprutar där någon håller i något sprutar bara då, och där ett slag tar bara när det tar
        _sourcePart = art.Sources.Select(s => WorkPlaces.At(house).Any(b => b.Spray == s.Kind && b.Hit!.Value.DistanceTo(s.At) < 34) ? "" : s.When != "arbete" ? null
            : art.Parts.FirstOrDefault(p => _inHands.Contains(p.Name) && p.Place.Grow(12).HasPoint(s.At))?.Name).ToArray();
        _next = new float[art.Sources.Length];
        for (int i = 0; i < _next.Length; i++) _next[i] = _random.Randf();
        foreach (var (kind, at, _, bit, _) in art.Sources)
        {
            if (kind is not ("flugor" or "bin" or "fjaril")) continue;
            var swarm = new Swarm(kind, seed) { Position = stand.Seen(bit, at) - Position };
            _swarms.Add(swarm);
            AddChild(swarm);
        }
        // I vart fjärde hus bor det en spindel i ett fönster
        if (seed % 4 == 1 && art.Shapes.Length > 0 && art.Shapes[0].Windows.Length > 0)
        {
            var w = art.Shapes[0].Windows[^1];
            AddChild(_spider = LifeArt.Node(LifeArt.Get("spindel")));
            _spider.Position = stand.Seen(art.Shapes[0].Bit, new Vector2(w.Position.X + w.Size.X * 0.74f, w.Position.Y)) - Position;
        }
    }

    /// <summary>Varorna i husets bild är inte längre desamma: det som hänger på krokar, det som sorteras för sig och väggen runt dörren.</summary>
    public void ShowWares()
    {
        foreach (var p in _parts)
            if (p.Spec.Ware is { } ware) p.Visible = _stand.IsShown(ware);
        foreach (var (node, bit) in _before)
            if (bit >= 0 && _art.Look.Bits[bit] is { } b && (b.Ware is not null || b.Goods.Length > 0))
                HouseStand.Give(node, _stand.Picture(_art.Look, new[] { b }, _art.Done.GetSize(), node.Position.Y));
        _doorway?.Redraw();
    }

    /// <summary>Delen med namnet under punkten i bild, räknad från husets nedre vänstra hörn.</summary>
    public HousePart? PartAt(string name, Vector2 at, float reach) => _taken ? null : _parts.Find(p => p.Spec.Name == name && p.Spec.Place.Grow(reach).HasPoint(at + new Vector2(0, _stand.Up(p.Spec.Bit, p.Spec.Pivot))));

    /// <summary>Delen med namnet, var den än sitter på huset.</summary>
    public HousePart? Part(string name) => _taken ? null : _parts.Find(p => p.Spec.Name == name);

    // ---- Den som arbetar ----

    /// <summary>Handen håller i delen, som går lika många varv som handen (HousePart.InHand). Det som matas in får sina pixlar.</summary>
    public void Hold(string part, float? rounds, float power)
    {
        _holding = rounds is null ? null : part;
        if (_parts.Find(p => p.Spec.Name == part) is not { } it) return;
        if (WorkPlaces.IsFed(part)) it.Feed(rounds ?? _lastFed);
        else it.InHand(rounds, power);
        if (WorkPlaces.IsFed(part) && rounds is { } fed) _lastFed = fed;
    }

    private float _lastFed;

    /// <summary>Var en punkt på en del är nu, i bild från husets nedre vänstra hörn. at är där den sitter när delen är stilla.</summary>
    public Vector2? PointOn(string part, Vector2 at) => _parts.Find(p => p.Spec.Name == part) is { } it ? ((Node2D)it.GetParent()).Position + it.Carried(at) : null;

    /// <summary>En punkt på tomten, i bild från husets nedre vänstra hörn.</summary>
    public Vector2 Seen(Vector2 at) => _stand.Seen(-1, at);

    /// <summary>Så högt över marken i den punkten sitter det som hör till huset, mot hur det är ritat: i en backe står huset på en stenfot.</summary>
    public float Under(Vector2 at) => Mathf.Max(0, _stand.Under(at, HouseAt(at.X)));

    /// <summary>Så högt upp står den som står där, om det är på farstutrappan.</summary>
    public float OnStairs(Vector2 at) => _stand.OnStairs(at);

    /// <summary>Trappan vid en av dörrarna går förbi där, så att den som är uppe vid huset har något att stå på.</summary>
    public bool HasStep(float x) => _art.Look.Bits.Any(b => b.Step is { } s && Mathf.Abs(x - s.At.X) < s.Half + 4);

    /// <summary>Vilket av husen på tomten som har sin framvägg närmast.</summary>
    private int HouseAt(float x)
    {
        int best = 0;
        float near = float.MaxValue;
        foreach (var b in _art.Look.Bits)
        {
            if (!b.IsHouse || b.Walls.Length == 0) continue;
            var w = b.Walls[0];
            float far = Mathf.Max(0, Mathf.Max(Mathf.Min(w.From.X, w.To.X) - x, x - Mathf.Max(w.From.X, w.To.X)));
            if (far < near) (best, near) = (b.House, far);
        }
        return best;
    }

    /// <summary>Slaget tog: källan av det slaget närmast sprutar.</summary>
    public void Spray(string kind, Vector2 at)
    {
        int best = -1;
        for (int i = 0; i < _art.Sources.Length; i++)
            if (_art.Sources[i].Kind == kind && (best < 0 || _art.Sources[i].At.DistanceTo(at) < _art.Sources[best].At.DistanceTo(at))) best = i;
        Emit(kind, at, best >= 0 ? _art.Sources[best].Bit : -1);
    }

    /// <summary>Någon har verktyget i handen: då sitter det inte i kubben.</summary>
    public bool Manned
    {
        set
        {
            foreach (var p in _parts)
                if (p.Spec.When == "vila") p.Visible = !value;
        }
    }

    /// <summary>Någon går in eller ut. Svarar om dörren var stängd.</summary>
    public bool OpenDoor()
    {
        if (_taken) return false;
        bool shut = _doorLeft <= 0;
        _doorLeft = DoorTime;
        return shut;
    }

    /// <summary>
    /// Det som ligger framför folket vid dörren sorteras bland dem och får stå bredvid huset i house. wall är husets material, så att
    /// det som ritas om har samma ljus.
    /// </summary>
    public void Stand(Node2D house, Material wall)
    {
        _wall = wall;
        foreach (var (node, bit) in _before)
        {
            node.Material = wall;
            node.Visible = bit >= 0;
            house.AddChild(node);
        }
    }

    public override void _ExitTree()
    {
        foreach (var (node, _) in _before)
            if (IsInstanceValid(node)) node.QueueFree();
    }

    /// <summary>Öppningen som den som går in eller ut ritas i. Null när huset saknar dörr eller är igenbommat.</summary>
    public Doorway? Doorway
    {
        get
        {
            if (_taken) return null;
            if (_doorway is null && _art.Parts.FirstOrDefault(p => p.IsDoor) is { } door)
            {
                AddChild(_doorway = new Doorway(_art, _stand, door, _corner, new Vector2(0, _stand.Front + 0.3f)) { Wall = _wall });
                MoveChild(_doorway, 0);
            }
            return _doorway;
        }
    }

    /// <summary>Huset skakar: allt som sitter på det följer med.</summary>
    public float Shaken
    {
        set
        {
            Position = new Vector2(value, Position.Y);
            foreach (var (node, _) in _before) node.Position = new Vector2(value, node.Position.Y);
        }
    }

    /// <summary>Håller dörren så här öppen, 0 till 1, tills någon säger null. För provscenen (Husprov).</summary>
    internal void HoldDoor(float? open) => _held = open;

    private float? _held;

    /// <summary>Marken vid dörren, i världen, och hur högt över den tröskeln är.</summary>
    public (Vector2 At, float Up)? Door
    {
        get
        {
            foreach (var p in _art.Parts)
                if (p.IsDoor && new Vector2(p.Pivot.X + p.Width / 2, p.Pivot.Y) is var at) return (_corner + at, _stand.Up(p.Bit, at) - _stand.Ground(at));
            return null;
        }
    }

    /// <summary>På långt håll ritas bara dörren och det som är en del av husets bild (Overview.Draws).</summary>
    public void Thin(float zoom, int id)
    {
        foreach (var p in _parts)
            if (!p.Spec.IsDoor) Overview.Leave(p, Overview.Draws(zoom, id++));
        foreach (var s in _swarms) Overview.Leave(s, Overview.Draws(zoom, id++));
        if (_spider is not null) Overview.Leave(_spider, Overview.Draws(zoom, id));
    }

    public bool Taken
    {
        set
        {
            _taken = value;
            foreach (var p in _parts) p.Tone = value ? BuildingView.TakenTone : Colors.White;
            foreach (var (node, _) in _before) node.SelfModulate = value ? BuildingView.TakenTone : Colors.White;
            if (value && _closed is null) AddChild(_closed = Shutters());
        }
    }

    public void StartAtOnce(bool working, bool fire)
    {
        foreach (var p in _parts)
            if (p.Spec.When == "arbete" && working && !_inHands.Contains(p.Spec.Name) || p.Spec.When == "eld" && fire) p.StartAtOnce();
        if (_taken) _shut = 1;
    }

    /// <summary>Luckorna för fönstren, och ett lakan ur det första.</summary>
    private Node2D Shutters()
    {
        var node = new Node2D();
        var leaf = LifeArt.Get(_faction == "storgarden" ? "lucka_1" : "lucka_0");
        bool sheet = false;
        foreach (var shape in _art.Shapes)
        foreach (var w in shape.Windows)
        {
            for (int side = 0; side < 2; side++)
            {
                var half = LifeArt.Node(leaf);
                half.Position = _stand.Seen(shape.Bit, new Vector2(side == 0 ? w.Position.X - 1 : w.End.X + 1, w.End.Y + 1)) - Position;
                half.SetMeta("full", new Vector2((w.Size.X / 2 + 1.2f) / 12 * (side == 0 ? 1 : -1), (w.Size.Y * 0.84f + 2) / 30) * half.Scale);
                node.AddChild(half);
            }
            // Inte ur en smal springa bredvid ett öppet portblad
            if (sheet || w.Size.X < 10) continue;
            sheet = true;
            var hung = LifeArt.Node(LifeArt.Get("lakan"));
            hung.Position = _stand.Seen(shape.Bit, new Vector2(w.GetCenter().X, w.End.Y - 4)) - Position;
            hung.SetMeta("full", hung.Scale);
            hung.SetMeta("lakan", true);
            node.AddChild(hung);
        }
        return node;
    }

    public void Advance(float seconds, bool working, bool fire, bool table)
    {
        // Tecknad film: tolv bilder i sekunden räcker, och husen byter inte bild samtidigt. Dörren får alla.
        _waited += seconds;
        bool moves = _doorLeft > 0 || _open > 0 || _closed is not null && _shut is > 0 and < 1;
        if (_waited < 1 / Klippdocka.Fps && !moves) return;
        seconds = _waited;
        _waited = 0;
        _clock += seconds;
        float wind = Wind.At(_corner);
        _doorLeft = Mathf.Max(0, _doorLeft - seconds);
        bool wasOpen = _open > 0;
        _open = _held ?? Mathf.MoveToward(_open, _doorLeft > 0.25f ? 1 : 0, seconds * 5);
        foreach (var p in _parts)
            p.Advance(seconds, _clock, p.Spec.When switch { "arbete" => working && !_inHands.Contains(p.Spec.Name), "eld" => fire, _ => true }, _open, wind);
        if (_open > 0 != wasOpen)
            foreach (var (node, bit) in _before)
                if (bit < 0) node.Visible = _open > 0;
        _doorway?.Rest();
        foreach (var s in _swarms) s.Advance(seconds, !_taken);
        if (_spider is not null) _spider.Scale = new Vector2(_spider.Scale.X, _spider.Scale.X * (0.75f + 0.45f * Mathf.Sin(_clock * 0.31f)));
        SwingShutters(seconds);
        for (int i = 0; i < _next.Length; i++)
        {
            var (kind, at, when, bit, ware) = _art.Sources[i];
            if ((_next[i] -= seconds) > 0) continue;
            bool on = (_sourcePart[i] is not { } name || name == _holding && name != "") && when switch { "arbete" => working, "eld" => fire, "bord" => table, _ => !_taken } && (ware is null || _stand.IsShown(ware));
            _next[i] = on ? Emit(kind, at, bit) : 0.4f;
        }
    }

    private void SwingShutters(float seconds)
    {
        if (_closed is null) return;
        float want = _taken ? 1 : 0;
        if (_shut == want && _shut == 1) return;
        _shut = Mathf.MoveToward(_shut, want, seconds * 1.1f);
        int n = _closed.GetChildCount();
        for (int i = 0; i < n; i++)
        {
            var piece = _closed.GetChild<Sprite2D>(i);
            var full = (Vector2)piece.GetMeta("full");
            float t = Mathf.Clamp(_shut * (1 + n * 0.12f) - i * 0.12f, 0, 1);
            // Slår igen med en liten studs
            float swing = t < 0.7f ? t / 0.7f : 1 - 0.12f * Mathf.Sin((t - 0.7f) / 0.3f * Mathf.Pi);
            piece.Visible = t > 0.02f;
            bool sheet = piece.HasMeta("lakan");
            piece.Scale = sheet ? full * new Vector2(1, swing) : full * new Vector2(swing, 1);
        }
        if (_shut > 0) return;
        _closed.QueueFree();
        _closed = null;
    }

    /// <summary>Släpper iväg det källan ger och svarar hur länge det är till nästa gång.</summary>
    private float Emit(string kind, Vector2 at, int bit)
    {
        // Effekterna räknar från marken framför huset och uppåt
        var ground = new Vector2(_corner.X + at.X, Mathf.Max(_corner.Y + at.Y, _corner.Y - _art.Foot + 6));
        float height = ground.Y - (_corner.Y + at.Y) + _stand.Up(bit, at) - _stand.Ground(ground - _corner);
        switch (kind)
        {
            case "span":
                _world.Effects.Sawdust(ground, height, 1, 2);
                return 0.13f;
            case "flis":
                _world.Effects.Chips(ground, height, _random.Randf() < 0.5f ? -1 : 1, 3);
                return 1.17f;
            case "gnistor":
                _world.Life.Critters.Sparks(_corner + _stand.Seen(bit, at), 3 + (int)(_random.Randf() * 5));
                return _random.RandfRange(0.7f, 1.6f);
            case "svets":
                _world.Life.Critters.Sparks(_corner + _stand.Seen(bit, at), 5);
                return _random.Randf() < 0.75f ? 0.09f : _random.RandfRange(1.2f, 2.6f);
            case "anga":
                _world.Effects.Steam(ground, height);
                return _random.RandfRange(0.7f, 1.3f);
            case "mjol":
                _world.Effects.Dust(ground, Mathf.Max(6, height - 22), 0.7f);
                return _random.RandfRange(0.7f, 1.4f);
            case "avgas":
                _world.Effects.Wisp(ground, height, 0.55f);
                return 0.35f;
            case "rok":
                _world.Effects.Wisp(ground, height, 0.3f, low: true);
                return 0.8f;
            case "bubblor":
                _world.Effects.Ripple(new Vector2(_corner.X + at.X + _random.RandfRange(-14, 14), _corner.Y + at.Y + _random.RandfRange(-4, 4)), 0.34f);
                return _random.RandfRange(0.4f, 1.3f);
            case "ringar":
                _world.Effects.Ripple(new Vector2(_corner.X + at.X + _random.RandfRange(-18, 18), _corner.Y + at.Y + _random.RandfRange(-3, 3)), 0.6f);
                return _random.RandfRange(1.6f, 3.4f);
            default:
                return 5;
        }
    }

    /// <summary>Flugorna över gödselstacken, bina i blommorna och fjärilen som inte kan bestämma sig.</summary>
    private sealed partial class Swarm : Node2D
    {
        private readonly string _kind;
        private readonly int _seed, _count;
        private float _clock, _beat, _there = 1;

        public Swarm(string kind, int seed)
        {
            (_kind, _seed) = (kind, seed);
            _count = kind switch { "flugor" => 5, "bin" => 3, _ => 1 };
            _clock = seed * 1.7f % 50;
            TextureFilter = TextureFilterEnum.LinearWithMipmaps;
        }

        public void Advance(float seconds, bool there)
        {
            _clock += seconds;
            _there = Mathf.MoveToward(_there, there ? 1 : 0, seconds * 0.5f);
            _beat += seconds * Klippdocka.Fps;
            if (_beat < 1) return;
            _beat -= (int)_beat;
            QueueRedraw();
        }

        public override void _Draw()
        {
            if (_there <= 0) return;
            var tone = new Color(1, 1, 1, _there);
            for (int i = 0; i < _count; i++)
            {
                float t = _clock * (_kind == "flugor" ? 1.5f : _kind == "bin" ? 0.9f : 0.42f) + i * 2.4f + _seed;
                float reach = _kind == "fjaril" ? 52 : _kind == "bin" ? 30 : 19;
                var at = new Vector2(Mathf.Sin(t * 1.3f + i) + 0.5f * Mathf.Sin(t * 3.1f), 0.5f * Mathf.Cos(t * 1.7f) + 0.35f * Mathf.Sin(t * 4.3f + i)) * reach;
                bool left = Mathf.Cos(t * 1.3f + i) < 0;
                DrawSetTransform(at, _kind == "fjaril" ? 0.3f * Mathf.Sin(t * 2) : 0, new Vector2(left ? -1 : 1, 1));
                LifeArt.Draw(this, _kind == "fjaril" ? LifeArt.Pick("fjaril", _seed % 3 * 2 + ((int)(_clock * 9) & 1)) : LifeArt.Pick("surr", _kind == "bin" ? 1 : 0), tone);
            }
        }
    }
}
