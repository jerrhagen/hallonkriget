using System;
using System.Collections.Generic;
using Godot;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Sight;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Game.View;

/// <summary>
/// Ett hus som byggs eller rivs. Bilden växer fram bit för bit ur stommen och det färdiga huset efter tidkartan
/// (husbygge.gdshader). Stegen och ställningen reses när taket ska på och tas ner när det ligger, och
/// hantlangarna får veta var de ska stå: på marken, på ställningen eller på taket, vid det som är på gång just nu.
/// När huset rivs går allt baklänges, fort och slarvigt, och en hög växer på tomten.
///
/// Först kommer grunden (HouseStand.Foot): jorden banas av där huset ska stå, och stenen läggs i vågräta skift från det
/// lägsta hörnet tills den är plan. Sedan reses huset på den. Har marken jämnats i simuleringen är det den tiden som syns så.
///
/// Nodens läge är husets nedre vänstra hörn, som BuildingView. Noden är Y-sorterad.
/// </summary>
public partial class BuildSite : Node2D
{
    private const int T = WorldView.Tile;

    private readonly Building _building;
    private readonly WorldView _world;
    private readonly HouseArt _art;
    private readonly HouseStand _stand;
    private readonly HouseShape? _shape;
    private readonly BuildProgress _progress;
    private readonly List<ShaderMaterial> _materials = new();
    private readonly Node2D _house, _soil;
    private readonly MeshInstance2D? _foot;

    /// <summary>Det som ligger på tomten under bygget, och det färdiga husets saker, som ställs dit en och en i slutet.</summary>
    private readonly List<MeshInstance2D> _clutter = new();
    private readonly List<(CanvasItem Node, float From)> _things = new();
    private readonly float[] _steps = new float[BuildProgress.Steps];
    private readonly List<Node2D> _doors = new();
    private readonly Node2D? _scaffold, _ladder;
    private Sprite2D? _wood, _stone;
    private readonly float _eave;
    private bool _breaking;

    /// <summary>Så långt hade bygget kommit när det revs, huset och marken under det. Null för allt annat.</summary>
    private (float Done, float Levelled)? _undone;
    private readonly RandomNumberGenerator _random = new() { Seed = 1958 };
    private float _raised, _clock, _nextBit;
    private float _seenDone = -1, _seenLevelled = -1, _seenFoot = -1;

    /// <summary>
    /// Så stor del av det första skedet är grunden, när marken var ojämn och simuleringen jämnar den (GameState.Ground.cs), och
    /// när den nästan var jämn. Resten av skedet är det som ligger på grunden.
    /// </summary>
    private const float FootShare = 0.42f, LowFootShare = 0.25f;

    /// <summary>Hur stor del av grunden som är lagd på ojämn mark, 0 till 1. Hela tiden 1 när marken var jämn nog från början.</summary>
    private float Levelled => _building.GroundWorkTotal == 0 ? 1 : 1 - (_progress.Remembered?.GroundWork ?? _building.GroundWork) / (float)_building.GroundWorkTotal;

    /// <summary>Bygget som någon såg det sist, eller null medan det syns.</summary>
    public HouseMemory? Remembered { set => _progress.Remembered = value; }

    /// <summary>Hur högt över marken man står på ställningen.</summary>
    private float Deck => _eave - 34;

    /// <summary>Husets framkant.</summary>
    private float Edge => -_art.Foot;

    /// <summary>collapses: någon har brutit sig igenom huset, och CollapseTo säger hur mycket som står kvar. remembered: ingen ser bygget nu, och så här såg det ut sist.</summary>
    public BuildSite(Building building, GameData data, WorldView world, HouseArt art, HouseStand stand, Node2D flat, bool collapses = false, HouseMemory? remembered = null)
    {
        (_building, _world, _art, _stand) = (building, world, art, stand);
        _breaking = collapses || (remembered?.Stage ?? building.Stage) == BuildingStage.Demolishing;
        _shape = art.Shapes.Length > 0 ? art.Shapes[0] : null;
        bool chimney = art.Smoke.Length > 0;
        _progress = new BuildProgress(building, data, chimney, art.StoneWalls) { Remembered = remembered };
        YSortEnabled = true;
        _random.Seed = (ulong)building.Id;

        AddChild(_house = new Node2D { Position = new Vector2(0, stand.Front) });
        if (stand.HasFoot) _house.AddChild(_foot = BuildingView.Foot(null));
        flat.AddChild(_soil = new Yard { Position = World(Vector2.Zero) });
        TreeExiting += _soil.QueueFree;
        AddPieces();

        // Kvarnens vingar kommer upp när dörren hängs in
        if (art.Mill is { } mill)
        {
            var vanes = new Vanes(mill.Vanes, stand.Seen(mill.Hub.Bit, mill.Hub.At), stand.Front) { Visible = false };
            AddChild(vanes);
            _doors.Add(vanes);
        }

        if (_shape is { } s)
        {
            _eave = Mathf.Max(s.Left.Y - s.EaveLeft.Y, s.Right.Y - s.EaveRight.Y);
            if (_eave > 40)
            {
                AddChild(_scaffold = Scaffold(s));
                AddChild(_ladder = Ladder(s));
            }
        }
        if (_breaking) AddHeaps();
        if (collapses) CollapseTo(1);
        else Sync();
        _raised = WantsScaffold ? 1 : 0;
        RaiseScaffold(0);
    }

    private void AddHeaps()
    {
        AddChild(_wood = Heap("rasvirke", new Vector2(Width * 0.40f, Edge + 26)));
        AddChild(_stone = Heap("rassten", new Vector2(Width * 0.72f, Edge + 20)));
    }

    /// <summary>Bygget revs innan det var klart. Det som står faller, från där det var (CollapseTo).</summary>
    public void Undo()
    {
        (_undone, _breaking) = ((_progress.Done, _seenLevelled), true);
        AddHeaps();
    }

    /// <summary>Står något rest på grunden?</summary>
    public bool Stands => _steps[(int)BuildStep.Frame] > 0;

    /// <summary>
    /// Stommen och det färdiga huset, bit för bit i den ordning de ligger bakom varandra: varje hus för sig med sitt eget
    /// material, det som ligger på tomten under bygget, och de färdiga sakerna.
    /// </summary>
    private void AddPieces()
    {
        HouseLook frame = _art.FrameLook!, done = _art.Look;
        Texture2D bare = _art.Frame!, whole = _art.Done, time = _art.Timemap!;
        int houses = 0;
        foreach (var b in done.Bits) if (b.IsHouse) houses++;
        for (int house = 0; house <= houses; house++)
        {
            // Det som ligger bakom hus nummer house, och framför det förra
            var clutter = Between(frame, house);
            if (clutter.Count > 0) _clutter.Add(Add(bare, _stand.Picture(frame, clutter, bare.GetSize()), HouseLight.Unlit));
            foreach (var thing in Between(done, house))
            {
                float when = 0.68f + 0.28f * thing.Time;
                _things.Add((Add(whole, _stand.Picture(done, new[] { thing }, whole.GetSize()), HouseLight.Unlit), when));
                // Det som rör sig på saken kommer med den: trädets krona och tvätten på linan
                foreach (var p in _art.Parts)
                    if (!p.IsDoor && p.Ware is null && p.Bit == Array.IndexOf(done.Bits, thing)) _things.Add((Hang(p), when));
            }
            if (house == houses) break;
            HouseBit raw = Array.Find(frame.Bits, b => b.House == house) ?? frame.Bits[0], ready = Array.Find(done.Bits, b => b.House == house)!;
            var material = new ShaderMaterial { Shader = Pictures.Shader("husbygge") };
            Show("stomme", bare, raw.Sheet, raw.At);
            Show("fardig", whole, ready.Sheet, ready.At);
            Show("tid", time, ready.TimeSheet, ready.TimeAt);
            if (_art.StoneWalls) material.SetShaderParameter("vagg", new Vector3(0.66f, 0.63f, 0.59f));
            _materials.Add(material);
            Add(null, _stand.Blank(done, house, raw.IsHouse ? ready.Place.Merge(raw.Place) : ready.Place), material);
            // Dörren hängs in när hålet är klart. Det som står framför huset ställs dit efteråt, framför den
            foreach (var p in _art.Parts)
            {
                if (!p.IsDoor || p.Bit != Array.IndexOf(done.Bits, ready)) continue;
                var door = Hang(p);
                door.Visible = false;
                _doors.Add(door);
            }
            var soil = new MeshInstance2D { Texture = HouseStand.Stone.Texture, Material = Daylight.OnGround };
            HouseStand.Give(soil, _stand.Soil(house));
            _soil.AddChild(soil);

            void Show(string name, Texture2D texture, Rect2 sheet, Vector2 at)
            {
                material.SetShaderParameter(name, texture);
                material.SetShaderParameter(name + "_matt", texture.GetSize());
                material.SetShaderParameter(name + "_ark", new Vector4(sheet.Position.X, sheet.Position.Y, sheet.Size.X, sheet.Size.Y));
                material.SetShaderParameter(name + "_vid", at + new Vector2(0, done.Size.Y));
            }
        }

        MeshInstance2D Add(Texture2D? texture, Mesh mesh, Material material)
        {
            var node = new MeshInstance2D { Texture = texture, Material = material };
            HouseStand.Give(node, mesh);
            _house.AddChild(node);
            return node;
        }

        // En rörlig del, som ligger framför det som redan är ditställt och bakom det som är målat framför den
        HousePart Hang(PartSpec p)
        {
            var part = new HousePart(p, _art.PartSheet, _house.Position + new Vector2(0, _stand.Up(p.Bit, p.Pivot)), 0);
            part.Behind(_art, _stand, _house.Position, bits: false);
            _house.AddChild(part);
            return part;
        }

        static List<HouseBit> Between(HouseLook look, int house)
        {
            var found = new List<HouseBit>();
            int seen = 0;
            foreach (var b in look.Bits)
                if (b.IsHouse) seen++;
                else if (!b.IsGround && b.Ware is null && seen == house) found.Add(b);      // varorna kommer när huset är klart
            return found;
        }
    }

    /// <summary>Lagret för den avbanade jorden, som ligger under allt som står.</summary>
    private sealed partial class Yard : Node2D, Lay.ILiftsItself
    {
    }

    /// <summary>Hur långt en punkt på marken vid huset ligger under det golv som huset står på.</summary>
    private float Under(float x, float y) => _stand.Under(new Vector2(x, y), _shape is { } s ? _art.Look.HouseOf(s.Bit) : 0);

    /// <summary>Där högarna ligger på marken, räknat från huset.</summary>
    private readonly Dictionary<Sprite2D, Vector2> _heapAt = new();

    private Sprite2D Heap(string name, Vector2 at)
    {
        var heap = LifeArt.Node(LifeArt.Pick(name, _building.Id));
        _heapAt[heap] = at;
        heap.Position = at - new Vector2(0, _stand.Ground(at));
        heap.Visible = false;
        return heap;
    }

    private Node2D Scaffold(HouseShape s)
    {
        float left = s.Left.X - 4, right = s.Right.X + 2, deck = Deck;
        // Plankan är vågrät och i höjd med väggen, och benen räcker ner till marken var de än står
        float foot = Mathf.Max(s.Left.Y, s.Right.Y) + 5;
        var node = new Node2D { Position = new Vector2(0, _stand.Front + 0.6f) };
        deck += _stand.Level(_art.Look.HouseOf(s.Bit)) + node.Position.Y - foot;
        int legs = Mathf.Max(2, Mathf.RoundToInt((right - left) / 78) + 1);
        for (int i = 0; i < legs; i++)
        {
            var leg = LifeArt.Node(LifeArt.Get("stallning"));
            float x = Mathf.Lerp(left, right, i / (legs - 1f)), y = foot - _stand.Ground(new Vector2(x, foot)) - node.Position.Y;
            leg.Position = new Vector2(x, y);
            leg.Scale *= new Vector2(1, (y + deck) / 100);
            node.AddChild(leg);
        }
        var plank = LifeArt.Node(LifeArt.Get("planka"));
        plank.Position = new Vector2((left + right) / 2, -deck);
        plank.Scale *= new Vector2((right - left + 26) / 100, 1);
        node.AddChild(plank);
        return node;
    }

    private Node2D Ladder(HouseShape s)
    {
        var at = LadderAt(s);
        var node = new Node2D { Position = at - new Vector2(0, _stand.Ground(at)) };
        var ladder = LifeArt.Node(LifeArt.Get("stege"));
        ladder.Scale *= new Vector2(1, (_eave + 12 + Mathf.Max(0, Under(at.X, at.Y))) / 100);
        ladder.Rotation = -0.09f;
        node.AddChild(ladder);
        return node;
    }

    private static Vector2 LadderAt(HouseShape s) => new(s.Right.X + 4, Mathf.Max(s.Left.Y, s.Right.Y) + 9);

    // ---- Läget ----

    private int _climbedAt = -10;

    /// <summary>Någon är uppe på ställningen, taket eller stegen just nu. Så länge står de kvar.</summary>
    public void Climbed(int tick) => _climbedAt = tick;

    private bool WantsScaffold => _shape is not null && !_breaking && (_world.Match.State.TickCount - _climbedAt < 3 || _steps[(int)BuildStep.Frame] >= 0.75f && (_steps[(int)BuildStep.Roof] < 1 || _steps[(int)BuildStep.Chimney] < 1));

    /// <summary>Hur mycket av huset som skuggar, 0 till 1: väggarna och sedan taket. Grunden och den glesa stommen släpper igenom ljuset.</summary>
    public float Shade => 0.6f * _steps[(int)BuildStep.Walls] + 0.4f * _steps[(int)BuildStep.Roof];

    /// <summary>Varje tick: hur långt varje skede har kommit.</summary>
    public void Sync()
    {
        _progress.Update();
        ShowProgress();
    }

    /// <summary>Raset: så här mycket står kvar av huset, eller av det som var byggt, 1 till 0.</summary>
    public void CollapseTo(float left)
    {
        left = Mathf.Clamp(left, 0, 1);
        if (_undone is { } was) _progress.TakeDown(was.Done * left);
        else _progress.Backwards(left);
        _left = left;
        ShowProgress();
    }

    private float _left = 1;

    private void ShowProgress()
    {
        // Rivs ett bygge går marken sist, när det som stod på den är nere
        float levelled = _undone is { } was ? was.Levelled * Mathf.Min(1, was.Done > 0 ? 3 * _left : _left) : _breaking ? 1 : Levelled;
        if (_seenDone == _progress.Done && _seenLevelled == levelled) return;
        if (_breaking && _seenDone > 0) Tumble();
        (_seenDone, _seenLevelled) = (_progress.Done, levelled);
        for (int i = 0; i < _steps.Length; i++) _steps[i] = _progress[i];
        // Ett bygge på ojämn mark börjar med grunden, och resten av skedet är det som ligger på den.
        float share = _building.GroundWorkTotal > 0 ? FootShare : _foot is not null ? LowFootShare : 0;
        if ((!_breaking || _undone is not null) && _building.GroundWorkTotal > 0) _steps[0] = share * levelled + (1 - share) * _steps[0];
        // Ett skede som huset inte har följer med det före, så att inget i bilden hoppar fram.
        if (_art.Smoke.Length == 0) _steps[5] = _steps[4];
        Begun = _steps[0];
        float foot = share == 0 ? 1 : Mathf.Clamp((Begun / share - 0.18f) / 0.82f, 0, 1), last = _steps[(int)BuildStep.Paint];
        if (_foot is not null && (_seenFoot < 0 || Mathf.Abs(foot - _seenFoot) > 0.03f || foot is 0 or 1 && foot != _seenFoot)) HouseStand.Give(_foot, _stand.Foot(_seenFoot = foot));
        _soil.Modulate = new Color(1, 1, 1, Mathf.SmoothStep(0, 0.12f, Begun) * (1 - Mathf.SmoothStep(0.3f, 0.7f, last)));
        var inside = (float[])_steps.Clone();
        inside[0] = Mathf.Clamp((Begun - share) / (1 - share), 0, 1);
        foreach (var material in _materials)
        {
            material.SetShaderParameter("skeden", inside);
            material.SetShaderParameter("golv", share == 0 ? Mathf.SmoothStep(0, 0.35f, Begun) : Mathf.SmoothStep(share * 0.94f, share * 1.06f, Begun));
        }
        foreach (var c in _clutter) Fade(c, Mathf.SmoothStep(0, 0.35f, Begun) * (1 - Mathf.SmoothStep(0.62f, 0.76f, last)));
        foreach (var (node, from) in _things) Fade(node, Mathf.SmoothStep(from - 0.03f, from + 0.01f, last));
        foreach (var d in _doors)
        {
            d.Visible = _steps[(int)BuildStep.Openings] >= 0.9f;
            if (d is HousePart door && d.Visible) door.BehindWhatStands(_art, inside);
        }
        if (_wood is null || _stone is null) return;
        float gone = (_undone?.Done ?? 1) - _progress.Done;
        Grow(_wood, Mathf.SmoothStep(0.10f, 0.75f, gone));
        Grow(_stone, Mathf.SmoothStep(0.35f, 1.0f, gone));
    }

    /// <summary>Hur långt det allra första skedet har kommit, 0 till 1: grunden och golvet.</summary>
    public float Begun { get; private set; }

    private static void Fade(CanvasItem node, float alpha)
    {
        node.Visible = alpha > 0;
        node.Modulate = new Color(1, 1, 1, alpha);
    }

    private void Grow(Sprite2D heap, float size)
    {
        heap.Visible = size > 0.05f;
        float full = _building.Def.Width switch { 1 => 0.62f, 2 => 0.95f, _ => 1.25f };
        heap.Scale = Vector2.One * 0.5f * full * Mathf.Sqrt(size);
    }

    /// <summary>Högarna som blir kvar när huset är borta: bild, läge i världen och storlek.</summary>
    public IEnumerable<(Sprite2D Heap, Vector2 At)> LeaveHeaps()
    {
        foreach (var heap in new[] { _wood, _stone })
        {
            if (heap is not { Visible: true }) continue;
            var at = World(_heapAt[heap]);
            RemoveChild(heap);
            yield return (heap, at);
        }
    }

    // ---- Varje bildruta ----

    public void Advance(float seconds)
    {
        _clock += seconds;
        float want = WantsScaffold ? 1 : 0;
        if (_raised != want) RaiseScaffold(seconds);
        if (_breaking && (_nextBit -= seconds) <= 0 && _progress.Done is > 0.02f and < 0.98f)
        {
            _nextBit = _random.RandfRange(0.10f, 0.32f);
            Fall();
        }
    }

    private void RaiseScaffold(float seconds)
    {
        if (_scaffold is null || _ladder is null) return;
        _raised = Mathf.MoveToward(_raised, WantsScaffold ? 1 : 0, seconds * (_undone is null ? 0.9f : 1.6f));
        _scaffold.Visible = _ladder.Visible = _raised > 0.02f;
        // Benen reses ett i taget, sedan läggs plankan på
        int n = _scaffold.GetChildCount();
        for (int i = 0; i < n; i++)
        {
            var piece = _scaffold.GetChild<Node2D>(i);
            float t = Mathf.Clamp(_raised * (n + 1) - i, 0, 1);
            piece.Visible = t > 0;
            piece.Rotation = (1 - t) * (i == n - 1 ? 0.5f : 1.3f);
        }
        _ladder.Rotation = (1 - Mathf.Clamp(_raised * 2, 0, 1)) * 1.4f;
    }

    // ---- Rivningen ----

    private Vector2 World(Vector2 inHouse) => _building.Origin.CornerOf(_building.Def.Height) + inHouse;

    /// <summary>En punkt på huset där det håller på att rivas, och hur högt den sitter.</summary>
    private (Vector2 Ground, float Height) Loose()
    {
        float width = _building.Def.Width * T;
        if (_shape is not { } s) return (new Vector2(_random.RandfRange(0.2f, 0.8f) * width, Edge + 6), _random.RandfRange(10, 60));
        float u = _random.Randf();
        var foot = s.Left.Lerp(s.Right, u);
        float height = _progress.Now switch
        {
            BuildStep.Roof or BuildStep.Chimney or BuildStep.Rafters => foot.Y - s.OnRoof(u, _random.Randf()).Y,
            BuildStep.Walls or BuildStep.Paint or BuildStep.Openings => _eave * _random.RandfRange(0.3f, 1),
            _ => _eave * _random.RandfRange(0.1f, 0.6f),
        };
        var ground = new Vector2(foot.X, Edge + _random.RandfRange(4, 20));
        return (ground, Mathf.Max(4, height + Under(ground.X, ground.Y)));
    }

    /// <summary>Något lossnar och faller: brädor och pannor, och damm där det slår i.</summary>
    private void Fall()
    {
        // Av ett bygge som bara har kommit till grunden finns inget som kan falla
        if (_undone is not null && _progress.Now == BuildStep.Ground) return;
        var (ground, height) = Loose();
        string what = _progress.Now switch
        {
            BuildStep.Roof when _random.Randf() < 0.6f => "panna",
            BuildStep.Chimney or BuildStep.Ground => "sten",
            _ => "brada",
        };
        _world.Life.Drop(what, World(ground), height, new Vector2(_random.RandfRange(-46, 46), _random.RandfRange(4, 26)));
    }

    /// <summary>Ett ryck i hela huset när en större bit ger sig.</summary>
    private void Tumble()
    {
        if ((int)(_seenDone * 9) == (int)(_progress.Done * 9)) return;
        for (int i = 0; i < 5; i++) Fall();
        var (ground, _) = Loose();
        _world.Effects.Thud(World(ground), 1.4f);
        // Raset har sitt eget brak, en gång. Det som rivs knakar för varje stycke som ger sig.
        if (_building.Stage == BuildingStage.Demolishing) Audio.GameAudio.Hear("bryta", World(ground));
        _house.Position = new Vector2(_random.RandfRange(-2, 2), _house.Position.Y);
    }

    // ---- Hantlangarna ----

    /// <summary>En plats att arbeta på: i husets rum, hur högt upp, rörelsen och åt vilket håll man är vänd.</summary>
    private readonly record struct Spot(float X, float Y, float Lift, string Motion, int Side)
    {
        /// <summary>Hammaren och spaden går ut framför den som håller dem.</summary>
        public bool Swings => Motion is "hamra" or "grava";
    }

    /// <summary>Så långt framför sig behöver den som slår, till mitten av nästa person, och så nära får två stå utan att skymma varandra.</summary>
    private const float Reach = 66, Beside = 38;

    /// <summary>
    /// Var den nummer index av byggarna arbetar just nu: läget på marken, hur högt upp hen är, rörelsen och åt vilket håll
    /// hen tittar. Den första gör det som syns växa. Den andra tar en plats där ingen av dem har den andre inom räckhåll för
    /// hammaren, och finns ingen sådan sågar hen och plockar virke. Man står kvar på en plats och slår några slag innan man byter.
    /// </summary>
    public (Vector2 At, float Lift, string Motion, int Side) Place(int index, int tick)
    {
        var spot = First();
        if (index > 0) spot = Second(spot, tick);
        return (World(new Vector2(spot.X, spot.Y)), spot.Lift, spot.Motion, spot.Side);
    }

    private float Width => _building.Def.Width * T;
    private float Left => _shape?.Left.X ?? Width * 0.2f;
    private float Room => Mathf.Max(20, (_shape?.Right.X ?? Width * 0.75f) - Left);
    private bool Climbs => _shape is not null && _scaffold is not null;
    private string Hits => _art.StoneWalls && _progress.Now is BuildStep.Walls ? "plocka" : "hamra";

    /// <summary>Halva avståndet mellan två som böjer sig mot varandra: på en liten tomt står de utanför hörnen, annars slår de ihop huvudena.</summary>
    private float Bent => Mathf.Max(0.39f, 58 / Room);

    /// <summary>Framför väggen, u från vänster till höger, vänd längs med den.</summary>
    private Spot Front(float u, string motion, int side = 1) => new(Left + Room * u, Edge + 9, 0, motion, side);

    /// <summary>Utanför hörnet, vänd mot huset. Till höger är gaveln, och där står stegen.</summary>
    private Spot Corner(int side, string motion) => side > 0 ? new(Left - 17, Edge + 9, 0, motion, 1) : new(Left + Room + (Climbs ? 24 : 17), Edge + 1, 0, motion, -1);

    /// <summary>Vilken plats i ordningen: skedet delas så att man hinner stå några sekunder på varje.</summary>
    private int Stop(float t, float share, int most)
    {
        int n = Mathf.Clamp(Mathf.RoundToInt(_progress.Seconds(_progress.Now) * share / 2.4f), 1, most);
        return Mathf.Clamp((int)(t * n), 0, n - 1);
    }

    /// <summary>Så stor del av det första skedet går åt till spaden. Där marken lutar är resten av tiden stenen i grunden.</summary>
    private float Digs => _building.GroundWorkTotal > 0 ? 0.14f : FootShare;

    private Spot First()
    {
        var step = _progress.Now;
        float t = _steps[(int)step];
        switch (step)
        {
            case BuildStep.Ground:
                // Gräver åt var sitt håll, lägger grunden när marken lutar, stampar till och lägger stenarna runt kanten.
                // Vid framkanten: längre in skymmer marken dem.
                return t < Digs ? Front(0.30f, "grava", -1) : t < FootShare ? Front(0.5f - Bent, "plocka") : t < 0.58f ? Front(0.24f, "stampa", -1) : Front(0.5f - Bent, "plocka");
            case BuildStep.Rafters when Climbs:
                return OnDeck(Stop(t, 1, 2) == 0 ? 0.06f : 0.5f, 1);
            case BuildStep.Walls:
                // Högra sidan först, sedan framsidan från vänster
                if (t < 0.34f) return Corner(-1, Hits);
                return Stop((t - 0.34f) / 0.66f, 0.66f, 3) switch { 0 => Corner(1, Hits), 1 => Front(0.30f, Hits), _ => Front(0.58f, Hits) };
            case BuildStep.Roof when Climbs:
            {
                // Radvis från takfoten: åt höger på den första raden och tillbaka på nästa
                float on = Mathf.Clamp((t - _shape!.RoofFrom) / (0.92f - _shape.RoofFrom), 0, 1);
                int n = Mathf.Clamp(Mathf.RoundToInt(_progress.Seconds(step) / 2.4f), 1, 6), k = Mathf.Min(n - 1, (int)(on * n));
                bool west = k % 4 is 0 or 3;
                return OnRoof(west ? 0.24f : 0.72f, 0.84f * (k + 0.5f) / n, "hamra", west ? 1 : -1);
            }
            case BuildStep.Chimney when Climbs:
            {
                var s = _shape!;
                var top = s.Chimney is { } c ? c : _art.Smoke.Length > 0 ? _art.Smoke[0].At : s.OnRoof(0.5f, 0.9f);
                float u = Mathf.Clamp((top.X - s.Roof[3].X) / Mathf.Max(1, s.Roof[2].X - s.Roof[3].X), 0.12f, 0.88f);
                return OnRoof(u - 0.14f, 0.74f, "plocka", 1);
            }
            case BuildStep.Openings:
                return Front(Stop(t, 1, 2) == 0 ? 0.10f : 0.52f, "hamra");
            case BuildStep.Paint:
                if (t > 0.70f) return Tidy(0.2f);
                string paints = _art.StoneWalls ? "plocka" : "mala";
                if (t < 0.22f) return Corner(-1, paints);
                return Stop((t - 0.22f) / 0.48f, 0.48f, 3) switch { 0 => Corner(1, paints), 1 => Front(0.28f, paints), _ => Front(0.6f, paints) };
            default:
                return Stop(t, 1, 2) == 0 ? Corner(1, "hamra") : Front(0.36f, "hamra");
        }
    }

    /// <summary>Kamraten: hellre med vid huset än vid virket, men ibland måste någon såga.</summary>
    private Spot Second(Spot first, int tick)
    {
        var step = _progress.Now;
        float t = _steps[(int)step];
        Spot? helps = step switch
        {
            BuildStep.Ground => t < Digs ? Front(0.74f, "grava") : t < FootShare ? Front(0.5f + Bent, "plocka", -1) : t < 0.58f ? Front(0.80f, "stampa") : Front(0.5f + Bent, "plocka", -1),
            BuildStep.Frame or BuildStep.Walls => Corner(-1, Hits),
            BuildStep.Rafters or BuildStep.Roof when Climbs && Room > 200 => OnDeck(first.X < Left + Room / 2 ? 0.94f : 0.06f, first.X < Left + Room / 2 ? -1 : 1),
            BuildStep.Openings => Front(0.92f, "hamra", -1),
            BuildStep.Paint => Tidy(0.8f),
            _ => null,
        };
        int turn = (tick + _building.Id * 37) / 80 % 4;
        var other = turn % 2 == 0 ? Sawing() : Stacking();
        var last = turn % 2 == 0 ? Stacking() : Sawing();
        if (step == BuildStep.Ground) (other, last) = (helps!.Value, Stacking());
        // Var fjärde gång är det virket som är viktigast.
        if (turn == 3 && step != BuildStep.Paint && Clear(first, other)) return other;
        if (helps is { } help && Clear(first, help)) return help;
        return Clear(first, other) ? other : Clear(first, last) ? last : Aside(first);
    }

    /// <summary>Har de plats för varandra, så att ingen slår mot den andre och ingen skymmer den andre? I bild, så den som är uppe räknas där hen syns.</summary>
    private static bool Clear(Spot a, Spot b)
    {
        float x = b.X - a.X, y = b.Y - b.Lift - (a.Y - a.Lift);
        if (Mathf.Abs(x) < Beside && Mathf.Abs(y) < 54) return false;
        return !(a.Swings && Struck(x * a.Side, y)) && !(b.Swings && Struck(-x * b.Side, y));
    }

    private static bool Struck(float ahead, float y) => ahead is > -10 and < Reach && Mathf.Abs(y) < 44;

    /// <summary>Plockar upp spillet framför huset.</summary>
    private Spot Tidy(float u) => new(Left + Room * u, Edge + 30, 0, "plocka", u < 0.5f ? 1 : -1);

    /// <summary>Hämtar virke ur högen (BuildingView.InPlaces).</summary>
    private Spot Stacking() => new(_building.Def.Width switch { 1 => 24, 2 => 100, _ => 122 } + 32, -7, 0, "plocka", -1);

    /// <summary>Vid sågbocken. En liten tomt har ingen, och då är det stenen till höger som ska bäras undan.</summary>
    private Spot Sawing() => _building.Def.Width switch
    {
        1 => new(Width * 0.90f, -7, 0, "plocka", 1),
        2 => new(Width * 0.86f - 26, -13, 0, "kapa", 1),
        _ => new(Width * 0.80f - 30, -13, 0, "kapa", 1),
    };

    /// <summary>Ingen av platserna går: står på andra sidan av tomten.</summary>
    private Spot Aside(Spot first) => first.X < Left + Room / 2 ? new(Width - 6, -6, 0, "plocka", -1) : new(6, -6, 0, "plocka", 1);

    private Spot OnDeck(float u, int side)
    {
        var s = _shape!;
        float x = Mathf.Lerp(s.Left.X + 8, s.Right.X - 8, u), y = Mathf.Max(s.Left.Y, s.Right.Y) + 6;
        return new(x, y, Deck + Under(x, y), "hamra", side);
    }

    private Spot OnRoof(float u, float v, string motion, int side)
    {
        var s = _shape!;
        var at = s.OnRoof(Mathf.Clamp(u, 0.05f, 0.95f), v);
        float ground = Mathf.Max(s.Left.Y, s.Right.Y) + 7;
        return new(at.X, ground, ground - at.Y - 3 + Under(at.X, ground), motion, side);
    }

    /// <summary>Var man går upp: stegens fot, i världen. Null när det inte finns någon stege.</summary>
    public Vector2? LadderFoot => _ladder is null ? null : World(LadderAt(_shape!) + new Vector2(0, 1));

    /// <summary>Det dammar och flisar där det arbetas.</summary>
    public void WorkDust(Vector2 at, float lift, string motion, int side)
    {
        switch (motion)
        {
            case "hamra":
                if (_progress.Now is BuildStep.Roof or BuildStep.Openings || _random.Randf() < 0.4f) _world.Effects.Chips(at + new Vector2(side * 13, 0), lift + 14, -side, 1);
                break;
            case "kapa":
                _world.Effects.Sawdust(at + new Vector2(side * 24, 2), 15, side, 3);
                break;
            case "grava" or "stampa":
                _world.Effects.Puff(at + new Vector2(side * 14, 3), 2, 0.5f, exhaust: false);
                break;
        }
    }
}
