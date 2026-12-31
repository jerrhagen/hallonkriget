using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Hallonkriget.Game.View;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Advice;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.Military;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Game.Ui;

/// <summary>
/// Det spelaren gör på kartan: placerar hus, drar stigar och murar, lägger råttfällor, väljer hus och
/// grupper och ger order. Varje klick blir ett kommando.
///
/// Vänster väljer: ett klick på en soldat eller ett hus, eller ett drag runt flera grupper (skift lägger
/// till). Höger ger de valda grupperna order: på en fiende anfaller de, på ett fiendehus tar de det, annars
/// går de dit. Den som drar med höger knapp bestämmer åt vilket håll de ska stå. Är Sixten eller Major vald skickar höger
/// honom till rutan eller huset. Vad fingrarna på en surfplatta gör står i MapTools.Fingers.cs.
/// </summary>
public sealed partial class MapTools
{
    public enum Tool { None, Build, Path, Gravel, Demolish, Trap, March, Attack, Point }

    /// <summary>Kortare än så (i skärmens enheter) är ett klick och inget drag.</summary>
    private const float DragLength = 10;

    /// <summary>En given order som ska synas en stund på kartan: rutan, eller fienden som ska anfallas.</summary>
    public sealed class OrderMark
    {
        public required TilePoint Tile { get; init; }
        public required bool Attack { get; init; }
        public int Facing { get; init; } = -1;
        public double Left { get; set; } = 1.2;
    }

    private readonly Hud _hud;
    private Vector2? _leftFrom, _rightFrom;

    /// <summary>
    /// Verktyget sattes i marken med ett tryck på kartan och hålls fortfarande nere. Utan det drog ett klick på minikartan en
    /// stig, eller rev en, från rutan där musen lämnade kartan till den som hamnade där när kameran hoppade.
    /// </summary>
    private bool _working;

    /// <summary>Rutorna som det pågående draget har gett en stig, eller där det redan gick en, i den ordning musen kom till dem. Och var det började.</summary>
    private readonly List<TilePoint> _stroke = new();
    private TilePoint _strokeFrom;

    /// <summary>Den utlagda rutan som trycket började på, så länge det inte har blivit ett drag, och punkten.</summary>
    private (TilePoint Tile, Vector2 At)? _pressed;

    /// <summary>
    /// Strecket som det syns: rutorna i draget där något lades, och där det redan fanns något, i den ordning musen kom till dem. Det
    /// ligger kvar en stund efter släppet, för fingret skymmer rutan det slutar på.
    /// </summary>
    private readonly List<(TilePoint Tile, bool Old)> _trail = new();
    private double _trailLeft;
    private const double TrailStays = 1.2;
    private readonly List<OrderMark> _marks = new();

    public MapTools(Hud hud) => _hud = hud;

    public Tool Current { get; private set; }

    /// <summary>Huset som ska placeras, när verktyget är Build.</summary>
    public BuildingDef? Placing { get; private set; }

    /// <summary>Muspekaren på kartan, och rutan under den.</summary>
    public Vector2 Mouse { get; private set; }
    public TilePoint Hover { get; private set; }

    /// <summary>Rutan som dras runt grupper just nu.</summary>
    public Rect2? Box => _leftFrom is { } from && IsDrag(from) ? new Rect2(from, Mouse - from).Abs() : null;

    /// <summary>Hållet som dras ut med höger knapp: varifrån och åt vilket av de åtta hållen.</summary>
    public (Vector2 From, int Facing)? Aim => _rightFrom is { } from && IsDrag(from) ? (from, FacingFrom(from)) : null;

    public IReadOnlyList<OrderMark> Marks => _marks;

    /// <summary>Strecket som dras just nu, eller nyss drogs. Old är en ruta där det redan fanns: där byggs inget och där kostar det inget.</summary>
    public IReadOnlyList<(TilePoint Tile, bool Old)> Trail => _trail;

    /// <summary>Hur starkt strecket syns: helt medan man drar, och sedan bleknar det.</summary>
    public float TrailAlpha => _working ? 1 : Mathf.Min(1, (float)(_trailLeft / TrailStays) * 1.5f);

    public event Action? Changed;

    private GameState State => _hud.State;

    /// <summary>Glömmer drag och markeringar, när en annan match visas.</summary>
    public void Reset()
    {
        (_leftFrom, _rightFrom) = (null, null);
        _marks.Clear();
        _picked.Group = -1;
        Use(Tool.None);
    }

    /// <summary>Markeringarna bleknar när spelet går. I paus ligger de kvar, för då väntar ordern. Strecket bleknar också i paus.</summary>
    public void Fade(double delta)
    {
        TakeBack();
        _picked.Ago += delta;
        if (!_working && _trail.Count > 0 && (_trailLeft -= delta) <= 0) _trail.Clear();
        if (_hud.Waiting.Any) return;
        foreach (var m in _marks) m.Left -= delta;
        _marks.RemoveAll(m => m.Left <= 0);
    }

    public void Use(Tool tool)
    {
        if (_hud.IsReplay || _hud.IsField && tool is Tool.Build or Tool.Path or Tool.Gravel or Tool.Demolish or Tool.Trap) tool = Tool.None;
        Current = tool;
        if (tool != Tool.Build) Placing = null;
        _leftFrom = null;
        _working = false;
        _strokes.Clear();
        _trail.Clear();
        Changed?.Invoke();
    }

    /// <summary>Väljer verktyget, eller lägger undan det om det redan är valt.</summary>
    public void Toggle(Tool tool) => Use(Current == tool ? Tool.None : tool);

    public void Place(BuildingDef? def)
    {
        bool held = Placing is { IsWall: false };
        Placing = def;
        Use(def is null ? Tool.None : Tool.Build);
        if (Tablet.Fingers && Placing is { IsWall: false } house) SetDownInView(house, held);
    }

    /// <summary>Övre vänstra rutan när musen pekar på en ruta: huset centreras på muspekaren.</summary>
    public static TilePoint OriginFor(BuildingDef def, TilePoint mouse) => new(mouse.X - (def.Width - 1) / 2, mouse.Y - (def.Height - 1) / 2);

    public bool CanPlace(BuildingDef def, TilePoint origin) =>
        State.CanPlace(_hud.Me, def, origin) && _hud.Waiting.HasRoom(def, origin) && !IsOneTooMany(def);

    /// <summary>Kärnan räknar bara husen som finns. Det som väntar räknas här.</summary>
    public bool IsOneTooMany(BuildingDef def) => def.MaxFor(_hud.Faction) is > 0 and var most &&
        _hud.MyBuildings.Count(b => b.Def == def) + _hud.Waiting.Houses.Count(h => h.Def == def) >= most;

    /// <summary>Vad som hindrar att huset står just här på rutan, eller null.</summary>
    public string? Obstacle(TilePoint p)
    {
        // Bara det man har sett
        var map = _hud.Eyes.Map;
        if (!map.Inside(p)) return "Utanför kartan.";
        if (_hud.Waiting.IsUnderHouse(p)) return "Här ska det redan stå ett hus.";
        if (map.OwnerAt(p) != GameMap.NoOwner && map.OwnerAt(p) != _hud.Me) return $"Det här är {_hud.WhoseSmall(map.OwnerAt(p))} mark.";
        if (map.OccupantAt(p) != 0) return "Det står redan något här.";
        if (map.PathAt(p) == PathState.Gravel) return "Här går en grusväg. Riv den först.";
        if (!TerrainRules.IsBuildable(map.TerrainAt(p))) return Catalog.InTheWay(map.TerrainAt(p));
        return State.Buildings.Any(b => b.Entrance == p && !b.Def.IsWall && _hud.Eyes.Of(b) is { Stands: true, Stage: not BuildingStage.Ruined }) ? "Här går folk in och ut." : null;
    }

    /// <summary>
    /// Finns det redan på rutan, det som verktyget drar? Då får strecket börja där och gå över den, men inget byggs och inget kostar.
    /// Landsvägen räknas: dit går stigarna.
    /// </summary>
    public bool IsThere(TilePoint p) => State.Map.Inside(p) && Current switch
    {
        // Bara det man har sett, som i Obstacle
        Tool.Path => (Roads.IsPath(_hud.Eyes.Map, p) && !_hud.Waiting.RemovedPaths.Contains(p)) || _hud.Waiting.Paths.Contains(p),
        Tool.Gravel => _hud.Eyes.Map.PathAt(p) == PathState.Gravel || State.Map.TerrainAt(p) == Terrain.Road || State.GravelSiteAt(p) is not null || _hud.Waiting.Gravel.Contains(p),
        Tool.Build => Placing is { IsWall: true } && (BuildingAt(p) is { Def.IsWall: true } wall && wall.Owner == _hud.Me || _hud.Waiting.Houses.Any(h => h.Def.IsWall && h.Origin == p)),
        _ => false,
    };

    /// <summary>
    /// Är rutan bara utlagd, med verktyget man har i handen? Då tar ett tryck på den bort den. Det som är upptrampat, grusat eller
    /// färdigbyggt rör bara kofoten.
    /// </summary>
    public bool CanTakeBack(TilePoint p) => Current switch
    {
        Tool.Path => CanRemovePath(p) && (State.Map.PathAt(p) == PathState.Planned || _hud.Waiting.Paths.Contains(p)),
        Tool.Gravel => CanRemovePath(p) && !_hud.Waiting.RemovedPaths.Contains(p) && (State.GravelSiteAt(p) is not null || _hud.Waiting.Gravel.Contains(p)),
        Tool.Build when Placing is { IsWall: true } wall => !_regretted.Contains(p)
            && (DemolishAt(p) is { Stage: BuildingStage.Construction } site && site.Def == wall || _hud.Waiting.Houses.Any(h => h.Def == wall && h.Origin == p)),
        _ => false,
    };

    /// <summary>Tar bort den utlagda rutan, som kofoten gör. Ångra lägger ut den igen.</summary>
    private void TakeBack(TilePoint p)
    {
        _trail.Clear();
        if (Current == Tool.Build)
        {
            _regretted.Add(p);
            TakeBack();
            Remember(CommandType.Demolish, p);
            return;
        }
        // Kommandot tar i första hand gruset. Med stigen i handen är det rutan som ska bort.
        if (Current == Tool.Path && (State.GravelSiteAt(p) is not null || _hud.Waiting.Gravel.Contains(p))) _hud.Submit(CommandType.RemovePath, p.X, p.Y);
        Draw(CommandType.RemovePath, p);
    }

    /// <summary>Lutar rutan för mycket för att ett hus ska kunna stå på den? Murar och åkerns odlingsrutor följer marken.</summary>
    public bool IsTooSteep(BuildingDef def, TilePoint p) =>
        !def.IsWall && State.Map.Inside(p) && State.Map.NaturalSlopeAt(p) > TerrainRules.MaxBuildSlope;

    /// <summary>Kommer någon fram till dörren?</summary>
    public bool IsDoorFree(BuildingDef def, TilePoint origin)
    {
        var door = Building.EntranceFor(def, origin);
        return State.Map.Inside(door) && State.Map.IsWalkable(door, MoveClass.Foot) && !_hud.Waiting.IsUnderHouse(door);
    }

    /// <summary>Raden vid musen när ett hus ska placeras: varför det inte går, eller vad som saknas i närheten. Tom när allt är bra.</summary>
    public string PlacingHint()
    {
        if (Current == Tool.Gravel && State.Map.Inside(Hover) && State.Map.PathAt(Hover) == PathState.None && !_hud.Waiting.Paths.Contains(Hover))
            return State.Map.TerrainAt(Hover) == Terrain.Road ? "Landsvägen är redan grusad." : "Bara en stig går att grusa.";
        if (Current != Tool.Build || Placing is not { } def || IsThere(Hover)) return "";
        var origin = OriginFor(def, Hover);
        if (!CanPlace(def, origin))
        {
            for (int y = 0; y < def.Height; y++)
            for (int x = 0; x < def.Width; x++)
            {
                var p = new TilePoint(origin.X + x, origin.Y + y);
                if (Obstacle(p) is not { } why) continue;
                bool wanted = State.Map.Inside(p) && State.Map.OccupantAt(p) == 0 && (def.NextTo == State.Map.TerrainAt(p) || Gathers(def).Any(g => g.Terrain == State.Map.TerrainAt(p)));
                return wanted ? $"{why} Ställ huset bredvid." : why;
            }
            if (State.IsTooSteep(def, origin)) return "Här är för brant för ett hus. Bygg där marken är flackare.";
            if (Building.FieldTiles(def, origin).Any(p => Obstacle(p) is not null)) return "Åkern får inte plats här.";
            if (IsOneTooMany(def)) return "Det går inte att bygga fler av det här huset.";
            if (!IsDoorFree(def, origin)) return "Ingen kommer fram till dörren.";
            return def.NextTo is not null ? Catalog.Needs(def) : "Här går det inte att bygga.";
        }
        if (ShutsIn(def, origin) is { Length: > 0 } shut) return shut;
        // Det går att bygga ändå, men då står arbetaren still.
        if (Gathers(def).Any() && !Harvest(def, origin).Any()) return Catalog.Needs(def);
        return "";
    }

    /// <summary>
    /// Det som är bra att veta om platsen när inget hindrar. Det får inte se ut som ett nej. En stig under huset försvinner,
    /// och i femte speltestet klippte en loge av vägen till fiskarna utan att någon sade det.
    /// </summary>
    public string PlacingNote()
    {
        // Medan man drar, och strax efter, är det strecket som ska synas.
        if (!_working && _trail.Count == 0 && CanTakeBack(Hover))
            return $"{Tablet.Point("Klicka", "Tryck")} för att ta bort {(Current == Tool.Gravel ? "gruset" : Current == Tool.Path ? "rutan" : "den")}.";
        if (Current != Tool.Build || Placing is not { IsWall: false } def || OriginFor(def, Hover) is var origin && !CanPlace(def, origin)) return "";
        var door = Building.EntranceFor(def, origin);
        if (!Roads.CanReachDoor(State.Map, door)) return $"Det går bra, men dörren hamnar {Catalog.Where(State.Map.TerrainAt(door))}, och dit går ingen stig.";
        for (int y = 0; y < def.Height; y++)
        for (int x = 0; x < def.Width; x++)
        {
            var tile = new TilePoint(origin.X + x, origin.Y + y);
            if (State.Map.IsTrodden(tile)) return "Det går bra, men stigen under huset försvinner.";
            if (IsStaked(tile)) return "Det går bra, men stigen som ska trampas här bryts.";
        }
        // I åttonde speltestet lade sig åkern över gårdens enda stig till landsvägen, och ingen sade det.
        foreach (var tile in Building.FieldTiles(def, origin))
            if (State.Map.IsTrodden(tile) || IsStaked(tile)) return "Det går bra, men stigen under åkern försvinner.";
        if (_hud.Eyes.Lookout(def) is > 0 and var far) return $"Det går bra. Med en vedkastare ser man {NarratorLines.Word(far)} rutor härifrån.";
        return State.Unevenness(def, origin) > TerrainRules.EvenEnough ? "Det går bra. Hantlangarna lägger grunden först." : "";
    }

    /// <summary>Är rutan utstakad för en stig, också en som är dragen i paus?</summary>
    private bool IsStaked(TilePoint p) =>
        (State.Map.PathAt(p) == PathState.Planned && State.Map.OwnerAt(p) == _hud.Me) || _hud.Waiting.Paths.Contains(p);

    private (BuildingDef Def, TilePoint Origin, int Version, string Text) _shut;

    /// <summary>Vad som blir instängt om huset ställs där, eller en tom rad. Det går att bygga så ändå. Räknas ut en gång per plats.</summary>
    private string ShutsIn(BuildingDef def, TilePoint origin)
    {
        if (_shut.Def == def && _shut.Origin == origin && _shut.Version == State.Map.Version) return _shut.Text;
        var shut = State.WouldShutIn(_hud.Me, def, origin);
        string text = shut.Kind switch
        {
            EnclosureKind.NewDoor => "Ingen kommer hit: dörren hamnar på fel sida om det som redan står.",
            EnclosureKind.House => $"Då kommer ingen till {NarratorLines.Small(State.Buildings[shut.Building].Def.Name)}.",
            EnclosureKind.People => $"Då blir {NarratorLines.Word(shut.People)} av oss inbyggd{(shut.People == 1 ? "" : "a")} och kommer inte hem.",
            EnclosureKind.Farm => "Då är gården stängd: ingen kommer ut, och ingen in.",
            _ => "",
        };
        _shut = (def, origin, State.Map.Version, text);
        return text;
    }

    /// <summary>Det huset hämtar ute på marken.</summary>
    public static IEnumerable<GatherDef> Gathers(BuildingDef def) =>
        def.Gather is { } own ? new[] { own } : def.Recipes.Where(r => r.Gather is not null).Select(r => r.Gather!);

    private readonly HashSet<TilePoint> _meadow = new();
    private int _meadowVersion = -1;

    /// <summary>
    /// Ängen eller den steniga marken som huset hamnar på, hela vägen till kanten. Tom när inget av dem är i vägen. I femte
    /// speltestet nekades fyra hus i rad av en äng som såg ut som gräs. Räknas ut en gång per äng.
    /// </summary>
    public HashSet<TilePoint> MeadowUnder(BuildingDef def, TilePoint origin)
    {
        var map = State.Map;
        bool IsHard(TilePoint p) => map.Inside(p) && (map.TerrainAt(p) is Terrain.Meadow or Terrain.Stony);
        var under = Enumerable.Range(0, def.Width * def.Height).Select(i => new TilePoint(origin.X + i % def.Width, origin.Y + i / def.Width)).Where(IsHard).ToList();
        if (under.Count > 0 && _meadowVersion == map.Version && under.All(_meadow.Contains)) return _meadow;
        _meadow.Clear();
        _meadowVersion = map.Version;
        var next = new Queue<TilePoint>(under);
        foreach (var p in under) _meadow.Add(p);
        while (next.TryDequeue(out var p))
            foreach (var q in new TilePoint[] { new(p.X + 1, p.Y), new(p.X - 1, p.Y), new(p.X, p.Y + 1), new(p.X, p.Y - 1) })
                if (IsHard(q) && map.TerrainAt(q) == map.TerrainAt(p) && _meadow.Add(q)) next.Enqueue(q);
        return _meadow;
    }

    /// <summary>Rutorna som huset skulle kunna hämta från om det stod här.</summary>
    public IEnumerable<TilePoint> Harvest(BuildingDef def, TilePoint origin)
    {
        var door = Building.EntranceFor(def, origin);
        return Gathers(def).SelectMany(g => TilesToGather(g, door));
    }

    /// <summary>Rutorna med den marken inom räckhåll från en dörr.</summary>
    public IEnumerable<TilePoint> TilesToGather(GatherDef g, TilePoint door)
    {
        for (int dy = -g.Radius; dy <= g.Radius; dy++)
        for (int dx = -g.Radius; dx <= g.Radius; dx++)
        {
            var p = new TilePoint(door.X + dx, door.Y + dy);
            if (dx * dx + dy * dy <= g.Radius * g.Radius && State.Map.Inside(p) && State.Map.TerrainAt(p) == g.Terrain) yield return p;
        }
    }

    public bool CanLayPath(TilePoint p) =>
        State.Map.Inside(p) && State.Map.CanLayPath(p) && (State.Map.PathAt(p) == PathState.None || _hud.Waiting.RemovedPaths.Contains(p)) &&
        (State.Map.OwnerAt(p) == GameMap.NoOwner || State.Map.OwnerAt(p) == _hud.Me) &&
        !_hud.Waiting.IsUnderHouse(p) && !_hud.Waiting.Paths.Contains(p);

    /// <summary>Går stigen på rutan att grusa? Också en som just är dragen, i paus.</summary>
    public bool CanLayGravel(TilePoint p) =>
        (State.CanPlanGravel(_hud.Me, p) || (_hud.Waiting.Paths.Contains(p) && State.IsGravelUnlocked(_hud.Me)))
        && !_hud.Waiting.RemovedPaths.Contains(p) && !_hud.Waiting.IsUnderHouse(p) && !_hud.Waiting.Gravel.Contains(p);

    /// <summary>Det rivverktyget tar på rutan: en mur, en stig eller ett hus. Null när det inte finns något eget där.</summary>
    public Building? DemolishAt(TilePoint p) =>
        BuildingAt(p) is { } b && State.CanDemolish(_hud.Me, b) && !_hud.Waiting.IsDemolishing(b) ? b : null;

    public bool CanRemovePath(TilePoint p) =>
        State.Map.Inside(p) && ((State.CanRemovePath(_hud.Me, p) && !_hud.Waiting.RemovedPaths.Contains(p)) || _hud.Waiting.Paths.Contains(p));

    private bool IsDrag(Vector2 from) => from.DistanceTo(Mouse) * _hud.Camera.Zoom.X > DragLength;

    private int FacingFrom(Vector2 from)
    {
        // Direction räknar från norr och medurs i åttondelar.
        float angle = (Mouse - from).Angle() + Mathf.Pi / 2;
        return Mathf.PosMod(Mathf.RoundToInt(angle / (Mathf.Pi / 4)), 8);
    }

    // ---- Musen ----

    public void MouseMoved(Vector2 world, MouseButtonMask held)
    {
        Mouse = world;
        // Knappen kan ha släppts utanför kartan, över panelen.
        if ((held & MouseButtonMask.Left) == 0) (_leftFrom, _working) = (null, false);
        if ((held & MouseButtonMask.Right) == 0) _rightFrom = null;
        var tile = WorldView.TileAt(world);
        if (tile == Hover) return;
        var from = Hover;
        Hover = tile;
        _pressed = null;
        if (!_working) return;
        // Musen kan hoppa över rutor. Stigen och muren ska ändå bli hela.
        while (from != tile)
        {
            int dx = tile.X - from.X, dy = tile.Y - from.Y;
            from = Math.Abs(dx) >= Math.Abs(dy) ? new TilePoint(from.X + Math.Sign(dx), from.Y) : new TilePoint(from.X, from.Y + Math.Sign(dy));
            Drag(from);
        }
    }

    private void Drag(TilePoint tile)
    {
        Follow(tile);
        if (Current == Tool.Path)
        {
            if (CanLayPath(tile)) LayPath(tile);
            else if (State.Map.Inside(tile) && State.Map.PathAt(tile) != PathState.None) _stroke.Add(tile);
        }
        if (Current == Tool.Gravel && CanLayGravel(tile)) Draw(CommandType.PlanGravel, tile);
        if (Current == Tool.Build && Placing is { IsWall: true } wall && CanPlace(wall, tile))
        {
            _hud.Submit(CommandType.PlaceBuilding, wall.Index, tile.X, tile.Y);
            Remember(CommandType.PlaceBuilding, tile);
        }
        if (Current != Tool.Demolish) return;
        if (CanRemovePath(tile)) Draw(CommandType.RemovePath, tile);
        else if (DemolishAt(tile) is { Def.IsWall: true } old) _hud.Submit(CommandType.Demolish, old.Id);
    }

    /// <summary>Strecket går hit, om det finns något på rutan eller blir något. En ruta som draget redan har varit på är som den var då.</summary>
    private void Follow(TilePoint tile)
    {
        bool there = IsThere(tile);
        bool lays = !there && (Current == Tool.Path ? CanLayPath(tile) : Current == Tool.Gravel ? CanLayGravel(tile) : Placing is { IsWall: true } wall && CanPlace(wall, tile));
        if (!there && !lays) return;
        _trailLeft = TrailStays;
        _trail.Add((tile, there && !_trail.Contains((tile, false))));
    }

    private void LayPath(TilePoint tile)
    {
        Draw(CommandType.PlanPath, tile);
        _stroke.Add(tile);
    }

    private void Draw(CommandType type, TilePoint tile)
    {
        _hud.Submit(type, tile.X, tile.Y);
        Remember(type, tile);
    }

    /// <summary>
    /// Draget är slut. Började eller slutade det vid ett eget hus utan att nå dörren läggs de sista rutorna dit. Ett ensamt klick är inget drag:
    /// då är det precis den rutan man vill ha.
    /// </summary>
    private void ReachTheDoors()
    {
        if (Current == Tool.Path && _stroke.Count > 0 && _strokeFrom != Hover)
            foreach (var end in new[] { _strokeFrom, Hover })
            foreach (var step in Roads.LastStepsToDoor(State, _hud.Me, end, _stroke))
                if (CanLayPath(step)) LayPath(step);
        _stroke.Clear();
    }

    public void Left(bool pressed, Vector2 world, bool shift)
    {
        Mouse = world;
        Hover = WorldView.TileAt(world);
        if (!pressed && _working)
        {
            ReachTheDoors();
            if (_pressed is { } it && it.Tile == Hover && !IsDrag(it.At) && CanTakeBack(Hover)) TakeBack(Hover);
        }
        _pressed = pressed && CanTakeBack(Hover) ? (Hover, world) : null;
        if (pressed)
        {
            _strokeFrom = Hover;
            _stroke.Clear();
            _trail.Clear();
        }
        _working = pressed && Current != Tool.None;
        if (Current != Tool.None)
        {
            if (pressed) UseTool(Hover, world, shift);
            return;
        }
        if (pressed)
        {
            _leftFrom = world;
            return;
        }
        if (_leftFrom is null) return;
        var box = Box;
        _leftFrom = null;
        if (box is { } area) SelectIn(area, shift);
        else Select(Hover, world, shift);
    }

    public void Right(bool pressed, Vector2 world, bool shift)
    {
        Mouse = world;
        Hover = WorldView.TileAt(world);
        if (_hud.IsReplay) return;
        if (pressed)
        {
            // Med ett verktyg i handen, eller utan någon vald grupp, är höger att avbryta.
            if (Current == Tool.None && _hud.ScoutSelected) SendScout(Hover);
            else if (Current != Tool.None || _hud.SelectedGroups.Count == 0) _hud.Cancel();
            else _rightFrom = world;
            return;
        }
        if (_rightFrom is not { } from) return;
        int facing = Aim?.Facing ?? -1;
        _rightFrom = null;
        var tile = WorldView.TileAt(from);
        // Ett tecken vid kartans kant kan sticka ut utanför den.
        if ((facing >= 0 || !Attack(tile, from)) && State.Map.Inside(tile)) March(tile, facing);
    }

    /// <summary>
    /// En order till platsen, till grupperna eller den katt eller hund som är vald: ett finger på kartan, eller ett högerklick på
    /// minikartan. Där pekar man på marken, och då räknas inte gruppernas tecken, som är många rutor breda och kan ligga en bit från gruppen.
    /// </summary>
    public void OrderTo(Vector2 world, bool onMinimap = false)
    {
        var tile = WorldView.TileAt(world);
        if (_hud.IsReplay || Current != Tool.None) return;
        if (_hud.ScoutSelected) SendScout(tile);
        else if (_hud.SelectedGroups.Count > 0 && !Attack(tile, world, onMinimap: onMinimap) && State.Map.Inside(tile)) March(tile, -1);
    }

    /// <summary>Att peka för de andra på minikartan. Också där är det platsen som gäller.</summary>
    public void PointOnMinimap(Vector2 world)
    {
        var tile = WorldView.TileAt(world);
        if (Current != Tool.Point || !State.Map.Inside(tile)) return;
        _hud.Marks?.Point(tile, world, onMinimap: true);
        Use(Tool.None);
    }

    private void UseTool(TilePoint tile, Vector2 world, bool shift)
    {
        switch (Current)
        {
            case Tool.Path or Tool.Gravel:
                Drag(tile);
                return;
            case Tool.Demolish:
                // Ett hus öppnas i panelen med frågan ställd. Murar och stigar rivs direkt.
                if (!CanRemovePath(tile) && DemolishAt(tile) is { Def.IsWall: false } house)
                {
                    Use(Tool.None);
                    _hud.AskToDemolish(house.Id);
                }
                else Drag(tile);
                return;
            case Tool.Trap:
                if (!CanTrap(tile)) return;
                _hud.Submit(CommandType.PlaceTrap, tile.X, tile.Y);
                if (!shift) Use(Tool.None);
                return;
            case Tool.Build when Placing is not null:
                if (Placing.IsWall) Follow(tile);
                var origin = OriginFor(Placing, tile);
                if (!CanPlace(Placing, origin))
                {
                    // Den som redan har flyttat musen ser varken de röda rutorna eller raden vid den.
                    if (Placing.IsWall) return;
                    _hud.Notify($"{Placing.Name} ställdes inte ut. {PlacingHint()}");
                    _marks.Add(new OrderMark { Tile = tile, Attack = true, Left = 3 });
                    return;
                }
                if (ShutsIn(Placing, origin) is { Length: > 0 } shut) _hud.Notify($"{Placing.Name}: {NarratorLines.Small(shut)}");
                _hud.Submit(CommandType.PlaceBuilding, Placing.Index, origin.X, origin.Y);
                if (Placing.IsWall) Remember(CommandType.PlaceBuilding, origin);
                if (!shift && !Placing.IsWall) Place(null);
                return;
            case Tool.March when State.Map.Inside(tile):
                March(tile, -1);
                Use(Tool.None);
                return;
            case Tool.Attack:
                if (Attack(tile, world, chase: true)) Use(Tool.None);
                return;
            case Tool.Point when State.Map.Inside(tile):
                _hud.Marks?.Point(tile, world);
                Use(Tool.None);
                return;
        }
    }

    /// <summary>
    /// Går det att lägga en råttfälla på rutan? Samma villkor som kärnan har (GameState.PlanTrap), så att rutan inte är grön där
    /// inget händer. Utom ett: en ruta där grannen redan har en fälla visas som ledig, annars vore verktyget ett sätt att leta upp dem.
    /// </summary>
    public bool CanTrap(TilePoint tile) =>
        State.Map.Inside(tile) && State.Map.IsWalkable(tile, MoveClass.Foot)
        && (State.Map.OwnerAt(tile) == GameMap.NoOwner || State.Map.OwnerAt(tile) == _hud.Me)
        && State.Traps.All(t => t.Tile != tile || t.Owner != _hud.Me) && State.Traps.Count(t => t.Owner == _hud.Me) < GameState.MaxTraps;

    // ---- Välja ----

    /// <summary>
    /// Personen under musen. Den som går förbi framför ett hus måste man pricka, så att huset fortfarande är lätt att
    /// träffa. Soldater går före: dem ska man kunna välja mitt i en strid.
    /// </summary>
    public Person? PersonUnder()
    {
        // På långt håll är det tecknet man pekar på.
        if (_hud.Tokens.PersonAt(Mouse) is { } sign) return sign;
        if (_hud.World.PersonAt(Mouse) is not { } p) return null;
        return p.Group >= 0 || BuildingAt(Hover) is null ? p : _hud.World.PersonAt(Mouse, WorldView.Tile * 0.2f);
    }

    private void Select(TilePoint tile, Vector2 world, bool shift)
    {
        var person = PersonUnder();
        if (person is null && !State.Map.Inside(tile)) return;
        if (person is { Group: >= 0 } own && own.Owner == _hud.Me)
        {
            if (shift) _hud.SelectGroups(_hud.SelectedGroups.Append(own.Group));
            else _hud.SelectPerson(own.Id);
            return;
        }
        // Ett tecken ligger ovanpå allt på kartan, också Sixten.
        if (_hud.Tokens.PersonAt(world) is null && _hud.MascotAt(world) is { } mascot && mascot.Player == _hud.Me)
        {
            _hud.SelectScout();
            return;
        }
        if (person is not null) _hud.SelectPerson(person.Id);
        else if (BuildingAt(tile) is { } building) _hud.SelectBuilding(building.Id);
        else if (_hud.SelectedGroups.Count > 0) _hud.SelectGroups(Array.Empty<int>());
        else if (_hud.ScoutSelected) _hud.DropScout();
        else _hud.CloseBuilding();
    }

    /// <summary>Alla egna grupper som har någon i rutan.</summary>
    private void SelectIn(Rect2 box, bool shift)
    {
        var found = new List<int>(shift ? _hud.SelectedGroups : Array.Empty<int>());
        // På långt håll drar man rutan runt tecknen, och de kan ligga en bit från gruppen. Längst ut är det bara de som räknas: där är
        // figurerna några punkter, och den som ringar in tre tecken ska ha de tre.
        found.AddRange(_hud.Tokens.In(box).Except(found).ToList());
        bool figures = !_hud.Tokens.Rules || Overview.Thinning(_hud.Camera.Zoom.X) == 0;
        foreach (var p in State.People)
        {
            if (!figures || p.Owner != _hud.Me || p.Group < 0 || found.Contains(p.Group)) continue;
            // Mitt på kroppen, inte fötterna.
            if (_hud.World.PositionOf(p) is { } feet && box.HasPoint(feet - new Vector2(0, WorldView.Tile * 0.2f))) found.Add(p.Group);
        }
        if (found.Count > 0) _hud.SelectGroups(found);
    }

    // ---- Order ----

    /// <summary>Skickar den egna katten eller hunden till huset eller rutan under musen.</summary>
    private void SendScout(TilePoint tile)
    {
        if (!State.Map.Inside(tile)) return;
        if (!State.CanSendScout(_hud.Me))
        {
            _hud.PetIsAway();
            if (Tablet.Fingers) _hud.DropScout();
            return;
        }
        var house = BuildingAt(tile) is { Def.IsWall: false } b ? b : null;
        _hud.Submit(CommandType.SendScout, tile.X, tile.Y, house?.Id ?? -1);
        _marks.Add(new OrderMark { Tile = house?.Entrance ?? tile, Attack = house is not null && State.AreEnemies(house.Owner, _hud.Me) });
        _hud.Answered(-1);
        // Med fingrarna är det ett ärende i taget. Var han vald längre fick raden över kartan stängas efter varje.
        if (Tablet.Fingers) _hud.DropScout();
    }

    /// <summary>Vad ett högerklick här skulle be Sixten eller Major om.</summary>
    public string ScoutHint()
    {
        if (!_hud.ScoutSelected || Current != Tool.None || !State.Map.Inside(Hover)) return "";
        // Han svarar den som klickade. Då är det hans rad som gäller.
        if (_hud.MascotAt(Mouse) is { Says: not null }) return "";
        if (!State.CanSendScout(_hud.Me)) return $"{_hud.ScoutName} är borta en stund.";
        bool cat = _hud.Faction == Faction.Torpet;
        if (BuildingAt(Hover) is not { Def.IsWall: false, Stage: BuildingStage.Done } b)
            return State.Dropped.Any(d => d.Tile == Hover) && cat ? "Högerklicka: hämta det som ligger här." : "";
        string name = b.Def.Name;
        if (b.Owner == _hud.Me) return b.Def.IsStorage ? "Högerklicka: gå hem." : !cat && b.Def.Id == "hundkojan" ? "Högerklicka: hämta hunden. Kojan står tom så länge." : "";
        if (!cat) return $"Högerklicka: skräm folk vid {name}.";
        return b.Def.Table > 0 ? "Högerklicka: sätt dig på bordet. Då äter ingen." : b.Def.IsStorage ? $"{name} är låst." : $"Högerklicka: ta något ur {name}.";
    }

    /// <summary>
    /// Skickar de valda grupperna till rutan. Flera grupper ställer sig bredvid varandra med rutan i mitten,
    /// i samma ordning som de står, så att de inte korsar varandra. De som skjuter eller bär kaffe går i ett led
    /// bakom de andra, och är de många blir det flera led (sim/Military/Lineup.cs). Den vars plats är upptagen av ett träd eller vatten
    /// får en egen intill (StandingRoom).
    /// </summary>
    private void March(TilePoint to, int facing)
    {
        var groups = _hud.SelectedGroups.Select(id => State.Groups[id]).ToList();
        if (groups.Count > 0) March(groups, to, facing);
    }

    /// <summary>Skickar en enda grupp, vald eller inte, som ett högerklick på rutan.</summary>
    public void Send(Group g, TilePoint to) => March(new List<Group> { g }, to, -1);

    private void March(List<Group> groups, TilePoint to, int facing)
    {
        LineUp(groups, to, facing);
        if (_hud.IsReplay) return;
        OrdersGiven++;
        // Står alla låsta i närstrid går ingen dit. Då säger ordet över dem det, och inget kryss.
        if (groups.Any(g => !_hud.Locks.Of(g).IsStuck)) _marks.Add(new OrderMark { Tile = to, Attack = false, Facing = facing });
        foreach (var g in groups) _hud.AnsweredMove(g.Id, to);
    }

    private void LineUp(List<Group> groups, TilePoint to, int facing)
    {
        var middle = new TilePoint((int)groups.Average(g => State.GroupCenter(g).X), (int)groups.Average(g => State.GroupCenter(g).Y));
        int toward = facing >= 0 ? facing : Group.DirectionTo(middle, to, groups[0].Facing);
        var (fx, fy) = Group.Directions[toward];
        var (rx, ry) = (-fy, fx);
        groups.Sort((a, b) =>
        {
            int Side(Group g) => State.GroupCenter(g).X * rx + State.GroupCenter(g).Y * ry;
            return Side(a) != Side(b) ? Side(a).CompareTo(Side(b)) : a.Id.CompareTo(b.Id);
        });

        int Wide(Group g) => Math.Max(1, Math.Min(_hud.Waiting.Columns(g), g.Members.Count));
        bool StaysBehind(Group g) => _hud.Data.Units[g.Unit] is { IsRanged: true } or { Server: true };
        var tiles = StandingRoom.For(State.Map, to, toward, groups.Select(g => (Wide(g), (g.Members.Count + Wide(g) - 1) / Wide(g), StaysBehind(g))).ToList());
        for (int i = 0; i < groups.Count; i++)
        {
            _hud.Submit(CommandType.MoveGroup, groups[i].Id, tiles[i].X, tiles[i].Y);
            // Utan ett utpekat håll ställer sig en ensam grupp som den går. Flera ska stå på linje.
            if (facing >= 0 || groups.Count > 1) _hud.Submit(CommandType.TurnGroup, groups[i].Id, toward);
        }
    }

    /// <summary>
    /// Anfaller fienden eller fiendehuset på rutan med alla valda grupper. Svarar false om det inte står någon där. Den som
    /// högerklickar på grannen i hallonsnåret vill ha snåret: de går dit och stannar, i stället för att följa efter hen
    /// (sim/Advice/ThicketOrders.cs). Chase är knappen Anfall, och då följer de efter en bit.
    /// </summary>
    private bool Attack(TilePoint tile, Vector2 world, bool chase = false, bool onMinimap = false)
    {
        if (!_hud.TakesHouses && EnemyHouseAt(tile) is { } door && TargetAt(tile, world, onMinimap) is null)
        {
            // Med musen står det vid pekaren. Med fingrarna finns ingen rad där.
            if (Tablet.Fingers) _hud.Notify(_hud.TakesNoHouses);
            March(door.Entrance, -1);
            return true;
        }
        if (TargetAt(tile, world, onMinimap) is not { } target) return false;
        var stays = new List<Group>();
        foreach (int id in _hud.SelectedGroups)
        {
            // Algot, Holger och deras gäng tar inga hus. De följer med till dörren.
            if (target.Building >= 0 && _hud.Data.Units[State.Groups[id].Unit].Household) _hud.Submit(CommandType.MoveGroup, id, State.Buildings[target.Building].Entrance.X, State.Buildings[target.Building].Entrance.Y);
            else if (!chase && target.Group >= 0 && ThicketOrders.TakesThePlace(State, State.Groups[id], State.Groups[target.Group])) stays.Add(State.Groups[id]);
            // Kaffedrängen slåss inte. Han stannar där han är, i stället för att följa med in i striden.
            else if (!_hud.Data.Units[State.Groups[id].Unit].Server) _hud.Submit(target.Group >= 0 ? CommandType.AttackGroup : CommandType.AttackBuilding, id, target.Group >= 0 ? target.Group : target.Building);
        }
        if (stays.Count > 0) LineUp(stays, State.IsAtThicket(tile) ? tile : State.GroupCenter(State.Groups[target.Group]), -1);
        _marks.Add(new OrderMark { Tile = target.Group >= 0 ? State.GroupCenter(State.Groups[target.Group]) : State.Buildings[target.Building].Entrance, Attack = true });
        foreach (int id in _hud.SelectedGroups) _hud.AnsweredAttack(id, target.Group, target.Building);
        OrdersGiven++;
        return true;
    }

    /// <summary>Huset på rutan, om det är en fiendes och inte redan taget av oss.</summary>
    public Building? EnemyHouseAt(TilePoint tile) =>
        BuildingAt(tile) is { } b && State.AreEnemies(b.Owner, _hud.Me) && !(b.IsTaken && _hud.IsOurSide(b.TakenBy)) ? b : null;

    /// <summary>Fiendegruppen eller fiendehuset under musen, det som ett högerklick skulle anfalla. På minikartan räknas bara de som står på platsen.</summary>
    public (int Group, int Building)? TargetAt(TilePoint tile, Vector2 world, bool onMinimap = false)
    {
        var under = onMinimap ? Tablet.Fingers ? _hud.World.PersonNear(world, Near, IsEnemy)?.Person : _hud.World.PersonAt(world)
            : Tablet.Fingers ? EnemyNear(world) : _hud.Tokens.PersonAt(world) ?? _hud.World.PersonAt(world);
        if (under is { Role: PersonRole.Soldier, Group: >= 0 } enemy && State.AreEnemies(enemy.Owner, _hud.Me) && _hud.CanFight) return (enemy.Group, -1);
        if (_hud.TakesHouses && EnemyHouseAt(tile) is { } b) return (-1, b.Id);
        return null;
    }

    /// <summary>Skulle ett högerklick här anfalla, eller är verktyget till för det?</summary>
    public bool WouldAttack => Current == Tool.Attack || (Current == Tool.None && _hud.SelectedGroups.Count > 0 && TargetAt(Hover, Mouse) is not null);

    /// <summary>Huset under musen, eller null.</summary>
    public Building? HoveredHouse => BuildingAt(Hover);

    public Building? BuildingAt(TilePoint tile)
    {
        if (!State.Map.Inside(tile)) return null;
        if (_hud.Eyes.Map.OccupantAt(tile) is > 0 and var occupant) return State.Buildings[occupant - 1];
        // Dörrutan och åkerns odlingsrutor hör också till huset.
        return State.Buildings.FirstOrDefault(b => _hud.Eyes.Of(b) is { IsKnown: true, Stage: not BuildingStage.Ruined } &&
            (b.Entrance == tile || (b.Def.FieldWidth > 0 && Building.FieldTiles(b.Def, b.Origin).Contains(tile))));
    }
}
