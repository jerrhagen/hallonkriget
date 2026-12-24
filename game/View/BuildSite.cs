using System;
using System.Collections.Generic;
using Godot;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Game.View;

/// <summary>
/// Ett hus som byggs eller rivs. Bilden växer fram bit för bit ur stommen och det färdiga huset efter tidkartan
/// (husbygge.gdshader). Stegen och ställningen reses när taket ska på och tas ner när det ligger, och
/// hantlangarna får veta var de ska stå: på marken, på ställningen eller på taket, vid det som är på gång just nu.
/// När huset rivs går allt baklänges, fort och slarvigt, och en hög växer på tomten.
///
/// Nodens läge är husets nedre vänstra hörn, som BuildingView. Noden är Y-sorterad.
/// </summary>
public partial class BuildSite : Node2D
{
    private const int T = WorldView.Tile;

    private readonly Building _building;
    private readonly WorldView _world;
    private readonly HouseArt _art;
    private readonly HouseShape? _shape;
    private readonly BuildProgress _progress;
    private readonly ShaderMaterial _material;
    private readonly Sprite2D _house;
    private readonly float[] _steps = new float[BuildProgress.Steps];
    private readonly List<Node2D> _doors = new();
    private readonly Node2D? _scaffold, _ladder;
    private readonly Sprite2D? _wood, _stone;
    private readonly float _eave;
    private readonly bool _breaking;
    private readonly RandomNumberGenerator _random = new() { Seed = 1958 };
    private float _raised, _clock, _nextBit;
    private float _seenDone = -1, _seenLevelled = -1;

    /// <summary>
    /// Så stor del av det första skedet är jämningen av marken, när marken var ojämn (GameState.Ground.cs): jorden
    /// banas av medan hantlangarna gräver och stampar, och höjderna under huset flyttar sig. Sedan läggs grunden.
    /// </summary>
    private const float LevelShare = 0.42f;

    /// <summary>Hur stor del av markjämningen som är gjord, 0 till 1. Hela tiden 1 när marken var jämn nog från början.</summary>
    private float Levelled => _building.GroundWorkTotal == 0 ? 1 : 1 - _building.GroundWork / (float)_building.GroundWorkTotal;

    /// <summary>Hur högt över marken man står på ställningen.</summary>
    private float Deck => _eave - 34;

    private float Front => -_art.Foot;

    /// <summary>collapses: någon har brutit sig igenom huset, och CollapseTo säger hur mycket som står kvar.</summary>
    public BuildSite(Building building, GameData data, WorldView world, HouseArt art, bool collapses = false)
    {
        (_building, _world, _art) = (building, world, art);
        _breaking = collapses || building.Stage == BuildingStage.Demolishing;
        _shape = art.Shapes.Length > 0 ? art.Shapes[0] : null;
        bool chimney = art.Smoke.Length > 0;
        _progress = new BuildProgress(building, data, chimney, art.StoneWalls);
        YSortEnabled = true;
        _random.Seed = (ulong)building.Id;

        var frame = art.Frame!;
        _material = new ShaderMaterial { Shader = GD.Load<Shader>("res://Shaders/husbygge.gdshader") };
        _material.SetShaderParameter("fardig", art.Done);
        _material.SetShaderParameter("tid", art.Timemap!);
        if (art.StoneWalls) _material.SetShaderParameter("vagg", new Vector3(0.66f, 0.63f, 0.59f));
        AddChild(_house = BuildingView.Picture(frame, art.Foot));
        _house.Material = _material;

        // Dörren hängs in när hålet är klart
        foreach (var p in art.Parts)
        {
            if (!p.IsDoor) continue;
            var door = new HousePart(p, art.PartSheet, new Vector2(0, Front + 0.3f), 0) { Visible = false };
            var holder = new Node2D { Position = new Vector2(0, Front + 0.3f) };
            holder.AddChild(door);
            AddChild(holder);
            _doors.Add(door);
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
        if (_breaking)
        {
            float width = building.Def.Width * T;
            AddChild(_wood = Heap("rasvirke", new Vector2(width * 0.40f, Front + 26)));
            AddChild(_stone = Heap("rassten", new Vector2(width * 0.72f, Front + 20)));
        }
        if (collapses) CollapseTo(1);
        else Sync();
        _raised = WantsScaffold ? 1 : 0;
        RaiseScaffold(0);
    }

    private Sprite2D Heap(string name, Vector2 at)
    {
        var heap = LifeArt.Node(LifeArt.Pick(name, _building.Id));
        heap.Position = at;
        heap.Visible = false;
        return heap;
    }

    private Node2D Scaffold(HouseShape s)
    {
        float left = s.Left.X - 4, right = s.Right.X + 2, deck = Deck;
        var node = new Node2D { Position = new Vector2(0, Mathf.Max(s.Left.Y, s.Right.Y) + 5) };
        int legs = Mathf.Max(2, Mathf.RoundToInt((right - left) / 78) + 1);
        for (int i = 0; i < legs; i++)
        {
            var leg = LifeArt.Node(LifeArt.Get("stallning"));
            leg.Position = new Vector2(Mathf.Lerp(left, right, i / (legs - 1f)), 0);
            leg.Scale *= new Vector2(1, deck / 100);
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
        var node = new Node2D { Position = new Vector2(LadderX, Mathf.Max(s.Left.Y, s.Right.Y) + 9) };
        var ladder = LifeArt.Node(LifeArt.Get("stege"));
        ladder.Scale *= new Vector2(1, (_eave + 12) / 100);
        ladder.Rotation = -0.09f;
        node.AddChild(ladder);
        return node;
    }

    private float LadderX => _shape!.Right.X + 4;

    // ---- Läget ----

    private int _climbedAt = -10;

    /// <summary>Någon är uppe på ställningen, taket eller stegen just nu. Så länge står de kvar.</summary>
    public void Climbed(int tick) => _climbedAt = tick;

    private bool WantsScaffold => _shape is not null && !_breaking && (_world.Match.State.TickCount - _climbedAt < 3 || _steps[(int)BuildStep.Frame] >= 0.75f && (_steps[(int)BuildStep.Roof] < 1 || _steps[(int)BuildStep.Chimney] < 1)) && _building.Stage == BuildingStage.Construction;

    /// <summary>Varje tick: hur långt varje skede har kommit.</summary>
    public void Sync()
    {
        _progress.Update();
        ShowProgress();
    }

    /// <summary>Raset: så här mycket av huset står kvar, 1 till 0.</summary>
    public void CollapseTo(float left)
    {
        _progress.Backwards(Mathf.Clamp(left, 0, 1));
        ShowProgress();
    }

    private void ShowProgress()
    {
        float levelled = _breaking ? 1 : Levelled;
        if (_seenDone == _progress.Done && _seenLevelled == levelled) return;
        if (_breaking && _seenDone > 0) Tumble();
        (_seenDone, _seenLevelled) = (_progress.Done, levelled);
        for (int i = 0; i < _steps.Length; i++) _steps[i] = _progress[i];
        // Ett bygge på ojämn mark börjar med spaden: först jämningen, sedan grunden på resten av skedet.
        if (!_breaking && _building.GroundWorkTotal > 0) _steps[0] = LevelShare * levelled + (1 - LevelShare) * _steps[0];
        // Ett skede som huset inte har följer med det före, så att inget i bilden hoppar fram.
        if (_art.Smoke.Length == 0) _steps[5] = _steps[4];
        _material.SetShaderParameter("skeden", _steps);
        foreach (var d in _doors) d.Visible = _steps[(int)BuildStep.Openings] >= 0.9f;
        if (_wood is null || _stone is null) return;
        float gone = 1 - _progress.Done;
        Grow(_wood, Mathf.SmoothStep(0.10f, 0.75f, gone));
        Grow(_stone, Mathf.SmoothStep(0.35f, 1.0f, gone));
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
            var at = heap.Position + _building.Origin.CornerOf(_building.Def.Height);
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
        _raised = Mathf.MoveToward(_raised, WantsScaffold ? 1 : 0, seconds * 0.9f);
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
        if (_shape is not { } s) return (new Vector2(_random.RandfRange(0.2f, 0.8f) * width, Front + 6), _random.RandfRange(10, 60));
        float u = _random.Randf();
        var foot = s.Left.Lerp(s.Right, u);
        float height = _progress.Now switch
        {
            BuildStep.Roof or BuildStep.Chimney or BuildStep.Rafters => foot.Y - s.OnRoof(u, _random.Randf()).Y,
            BuildStep.Walls or BuildStep.Paint or BuildStep.Openings => _eave * _random.RandfRange(0.3f, 1),
            _ => _eave * _random.RandfRange(0.1f, 0.6f),
        };
        return (new Vector2(foot.X, Front + _random.RandfRange(4, 20)), height);
    }

    /// <summary>Något lossnar och faller: brädor och pannor, och damm där det slår i.</summary>
    private void Fall()
    {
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
        _house.Position = new Vector2(_random.RandfRange(-2, 2), _house.Position.Y);
    }

    // ---- Hantlangarna ----

    /// <summary>
    /// Var den nummer index av byggarna arbetar just nu: läget på marken, hur högt upp hen är, rörelsen och åt vilket håll
    /// hen tittar. Den första gör det som syns växa. Den andra sågar en stund, bär och hamrar sedan på ett annat ställe.
    /// </summary>
    public (Vector2 At, float Lift, string Motion, int Side) Place(int index, int tick)
    {
        float width = _building.Def.Width * T;
        var step = _progress.Now;
        float t = _steps[(int)step];
        var s = _shape;
        float left = s?.Left.X ?? width * 0.2f, right = s?.Right.X ?? width * 0.75f, foot = Front;
        float ground = foot + 9;
        if (index % 2 == 1)
        {
            int turn = (tick + _building.Id * 37) / 70 % 3;
            if (turn == 0 && step is not (BuildStep.Ground or BuildStep.Paint)) return Sawing(width);
            // Annars på andra sidan, lite efter den första
            t = Mathf.Clamp(t - 0.35f, 0, 1);
        }
        float room = Mathf.Max(20, right - left);
        switch (step)
        {
            case BuildStep.Ground:
            {
                // Gräver, stampar till och lägger stenarna runt kanten
                float x = left + room * (index % 2 == 0 ? Mathf.PosMod(t * 1.0f, 1) : Mathf.PosMod(0.55f + t * 0.5f, 1));
                return t < 0.28f ? (World(new Vector2(x, foot - 22 + 20 * (index % 2))), 0, "grava", index % 2 == 0 ? 1 : -1)
                    : t < 0.45f ? (World(new Vector2(x, foot - 14)), 0, "stampa", 1) : (World(new Vector2(x, ground)), 0, "plocka", 1);
            }
            case BuildStep.Frame:
                return (World(new Vector2(left + room * Mathf.Clamp(t * 1.1f, 0.04f, 0.96f), ground)), 0, "hamra", index % 2 == 0 ? 1 : -1);
            case BuildStep.Rafters when s is not null && _scaffold is not null:
                return OnDeck(s, Mathf.PosMod(t * 1.6f, 1));
            case BuildStep.Walls:
            {
                // Högra sidan först, sedan framsidan från vänster
                float u = t < 0.34f ? 1.04f : (t - 0.34f) / 0.66f;
                return (World(new Vector2(left + room * u, ground - (t < 0.34f ? 10 : 0))), 0, _art.StoneWalls ? "plocka" : "hamra", t < 0.34f ? -1 : 1);
            }
            case BuildStep.Roof when s is not null && _scaffold is not null:
            {
                // Radvis från takfoten: den första lägger, den andra langar från ställningen
                if (index % 2 == 1) return OnDeck(s, Mathf.PosMod(t * 5, 1));
                float rows = 6, on = Mathf.Clamp((t - s.RoofFrom) / (0.92f - s.RoofFrom), 0, 1), v = on * 0.86f, u = Mathf.PosMod(on * rows, 1);
                return OnRoof(s, 0.12f + 0.76f * u, v, "hamra", 1);
            }
            case BuildStep.Chimney when s is not null && _scaffold is not null:
            {
                var top = s.Chimney is { } c ? c : _art.Smoke.Length > 0 ? _art.Smoke[0] : s.OnRoof(0.5f, 0.9f);
                float u = Mathf.Clamp((top.X - s.Roof[3].X) / Mathf.Max(1, s.Roof[2].X - s.Roof[3].X), 0.12f, 0.88f);
                return OnRoof(s, u + (index % 2 == 0 ? -0.14f : 0.16f), 0.74f, index % 2 == 0 ? "plocka" : "hamra", index % 2 == 0 ? 1 : -1);
            }
            case BuildStep.Openings:
                return (World(new Vector2(left + room * Mathf.Clamp(t, 0.06f, 0.94f), ground)), 0, "hamra", 1);
            case BuildStep.Paint:
            {
                float u = t < 0.22f ? 1.02f : Mathf.Clamp((t - 0.22f) / 0.40f, 0, 0.97f);
                if (t > 0.70f) return (World(new Vector2(left + room * Mathf.PosMod(t * 5 + index * 0.4f, 1), foot + 30)), 0, "plocka", index % 2 == 0 ? 1 : -1);
                return (World(new Vector2(left + room * u - 12, ground)), 0, _art.StoneWalls ? "plocka" : "mala", 1);
            }
            default:
                return (World(new Vector2(left + room * Mathf.Clamp(t, 0.05f, 0.95f), ground)), 0, "hamra", 1);
        }
    }

    private (Vector2, float, string, int) OnDeck(HouseShape s, float u)
    {
        float x = Mathf.Lerp(s.Left.X + 8, s.Right.X - 8, u);
        return (World(new Vector2(x, Mathf.Max(s.Left.Y, s.Right.Y) + 6)), Deck, "hamra", u < 0.5f ? 1 : -1);
    }

    private (Vector2, float, string, int) OnRoof(HouseShape s, float u, float v, string motion, int side)
    {
        var at = s.OnRoof(Mathf.Clamp(u, 0.05f, 0.95f), v);
        float ground = Mathf.Max(s.Left.Y, s.Right.Y) + 7;
        return (World(new Vector2(at.X, ground)), ground - at.Y - 3, motion, side);
    }

    private (Vector2, float, string, int) Sawing(float width) => _building.Def.Width switch
    {
        1 => (World(new Vector2(width * 0.30f, -12)), 0, "plocka", 1),
        2 => (World(new Vector2(width * 0.86f - 26, -13)), 0, "saga", 1),
        _ => (World(new Vector2(width * 0.80f - 30, -13)), 0, "saga", 1),
    };

    /// <summary>Var man går upp: stegens fot, i världen. Null när det inte finns någon stege.</summary>
    public Vector2? LadderFoot => _ladder is null ? null : World(_ladder.Position + new Vector2(0, 1));

    /// <summary>Det dammar och flisar där det arbetas.</summary>
    public void WorkDust(Vector2 at, float lift, string motion, int side)
    {
        switch (motion)
        {
            case "hamra":
                if (_progress.Now is BuildStep.Roof or BuildStep.Openings || _random.Randf() < 0.4f) _world.Effects.Chips(at + new Vector2(side * 13, 0), lift + 14, -side, 1);
                break;
            case "saga":
                _world.Effects.Sawdust(at + new Vector2(side * 24, 2), 15, side, 3);
                break;
            case "grava" or "stampa":
                _world.Effects.Puff(at + new Vector2(side * 14, 3), 2, 0.5f, exhaust: false);
                break;
        }
    }
}
