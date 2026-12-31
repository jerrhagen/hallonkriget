using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Hallonkriget.Game.View;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Game.Ui;

/// <summary>
/// Minikartan: en skifteskarta i laverad färg och bläck (MapSheet) med egna hus som knappnålar och
/// grannens som små kryss med blyerts. Soldaterna är prickar, med en vimpel för varje grupp, och det som
/// syns på skärmen har en tunn ram. Med fler än två gårdar har var och en samma färg som sina flaggor.
/// Klick och drag flyttar kameran.
///
/// I ett uppdrag har huset som ska tas och platsen som ska hållas en röd ring tills det är gjort. I en vanlig match har
/// hallonsnåret en ring, i gårdens färg medan någon håller det.
///
/// Platserna som Algot och Holger tar är stänger med gårdens vimpel, och utan när ingen har dem.
///
/// Medan man håller i ett hus som måste stå vid något (skog, sten, vatten, landsvägen) är det närmaste stället inringat.
///
/// En lagkamrats hus är nålar som de egna, och det någon pekar på (MapMarks) får en ring i hens färg.
///
/// En rödpennering slår runt det som är bråttom (Alarms): striderna, och husen som någon håller på att ta.
///
/// Ser man bara det man ser (Eyesight) är kartan som den är känd: husen som de såg ut sist, fiendens soldater bara medan någon ser dem,
/// och en tunn skugga över det som ingen ser just nu.
///
/// Fem lager, så att bara det som ändrats ritas om: marken, husen, soldaterna, ringarna och kamerans ram.
/// </summary>
public partial class Minimap : Control
{
    private const float Frame = 12;

    /// <summary>Så här ofta ses marken över. En ny stigruta får vänta ett par sekunder på att komma med på kartan.</summary>
    private const int GroundTicks = 25;

    private readonly Hud _hud;
    private readonly StyleBoxTexture _back = Style.Nine("panel"), _frame = Style.Nine("ram_karta");
    private readonly Control _houses, _wanted, _soldiers, _alarms, _view;
    private BuildingDef? _held;
    private List<TilePoint> _spots = new();
    private MapSheet? _sheet;
    private Shade? _shade;
    private int _lookedAt = -1;
    private ulong _groundLook, _houseLook;
    private bool _shaded;
    private int _drawnTick = -1;
    private Rect2 _paper, _drawnView;
    private List<TilePoint> _places = new();
    private double _pulse;
    private float _tile = 1;

    /// <summary>Allt i ett lager i ett enda ritanrop.</summary>
    private readonly InkBatch _ink = new();

    public static readonly Color Own = new("a8402c");
    public static readonly Color Enemy = new("2b2119");
    private static readonly Color Pencil = new("3d3b3c");

    /// <summary>En gårds färg på kartorna och i dagboken.</summary>
    public static Color ColorOf(int player, int me, int players) =>
        players > 2 || Paint.Chosen ? PersonView.PlayerColors[player % PersonView.PlayerColors.Length] : player == me ? Own : Enemy;

    /// <summary>Fingret har tittat dit eller gett ordern. På en telefon går kartan undan då.</summary>
    public event Action? Done;

    public Minimap(Hud hud)
    {
        _hud = hud;
        _frame.DrawCenter = false;
        ClipContents = true;
        _houses = Layer(DrawHouses);
        _wanted = Layer(DrawWanted);
        _soldiers = Layer(DrawSoldiers);
        _alarms = Layer(DrawAlarms);
        _view = Layer(DrawView);
        Layer(DrawFrame);

        Control Layer(Action<Control> draw)
        {
            var layer = new Control { MouseFilter = MouseFilterEnum.Ignore };
            layer.SetAnchorsPreset(LayoutPreset.FullRect);
            layer.Draw += () => draw(layer);
            AddChild(layer);
            return layer;
        }
    }

    private GameState State => _hud.State;

    /// <summary>En ny match: en ny karta att rita.</summary>
    public void Attach()
    {
        var map = State.Map;
        // Kartan får plats i ramen med samma skala på höjden och bredden, mitt i.
        var room = Size - Vector2.One * Frame * 2;
        _tile = Mathf.Min(room.X / map.Width, room.Y / map.Height);
        var size = new Vector2(map.Width, map.Height) * _tile;
        _paper = new Rect2(((Size - size) / 2).Round(), size);
        _sheet?.QueueFree();
        _sheet = new MapSheet(map.Width, map.Height, _tile) { Position = _paper.Position };
        AddChild(_sheet);
        MoveChild(_sheet, 0);
        _shade?.QueueFree();
        _shade = null;
        if (_hud.Eyes.IsOn)
        {
            AddChild(_shade = new Shade(_hud.Eyes) { Position = _paper.Position, Size = _paper.Size });
            MoveChild(_shade, 1);
        }
        (_lookedAt, _groundLook, _houseLook, _drawnTick, _drawnView) = (-1, 0, 0, -1, default);
        LookForSoldiers();
        _soldiers.QueueRedraw();
        _shaded = false;
        Refresh();
    }

    /// <summary>Marken målas bara om när kartan har ändrats, och husen när något av dem har det.</summary>
    public void Refresh()
    {
        if (_sheet is null) return;
        _places = Alarms.Places(_hud);
        if (_held != _hud.Tools.Placing)
        {
            _held = _hud.Tools.Placing;
            _spots = _held is null ? new() : Spots(_held).ToList();
            _wanted.QueueRedraw();
        }
        _shade?.Refresh();
        var map = _hud.Eyes.Map;
        if (_lookedAt < 0 || State.TickCount - _lookedAt >= GroundTicks)
        {
            _lookedAt = State.TickCount;
            ulong ground = 14695981039346656037;
            for (int y = 0; y < map.Height; y++)
            for (int x = 0; x < map.Width; x++)
            {
                var p = new TilePoint(x, y);
                ground = (ground ^ ((ulong)map.TerrainAt(p) | (_hud.World.IsPath(x, y) ? 256ul : 0) | (_hud.World.IsGravel(x, y) ? 512ul : 0) | (ulong)map.OwnerAt(p) << 16)) * 1099511628211;
            }
            if (ground != _groundLook) _sheet.Paint(map.TerrainAt, _hud.World.IsPath, map.OwnerAt, _hud.World.IsGravel);
            _groundLook = ground;
            // Marken som den ligger i vyn (Relief): den ändras inte när den jämnas under ett bygge
            if (!_shaded) _sheet.Shade(map.NaturalHeightAt);
            _shaded = true;
        }
        ulong look = (ulong)State.Buildings.Count + 1 + ((ulong)_hud.PlacesToHold().Count() << 32) + ((ulong)State.ThicketHolder << 40);
        foreach (var b in State.Buildings) look = (look ^ (_hud.Eyes.Of(b) is var seen && seen.Stands ? (ulong)seen.Stage + (seen.IsTaken ? 16ul + seen.TakenBy : 0) : 8)) * 1099511628211;
        foreach (var p in State.Places) look = (look ^ (p.Flag + 32ul)) * 1099511628211;
        look = (look ^ (ulong)((_hud.PlaceInAdvice?.Id ?? -1) + 1)) * 1099511628211;
        if (look == _houseLook) return;
        _houseLook = look;
        _houses.QueueRedraw();
    }

    public override void _Process(double delta)
    {
        if (_sheet is null) return;
        if (_drawnTick != State.TickCount)
        {
            _drawnTick = State.TickCount;
            if (LookForSoldiers()) _soldiers.QueueRedraw();
        }
        bool busy = _places.Count > 0 || _hud.Marks?.Places.Any() == true;
        if (busy || _pulse > 0)
        {
            _pulse = busy ? _pulse + delta : 0;
            _alarms.QueueRedraw();
        }
        var view = View();
        var ring = _hud.LookoutRing;
        if (view == _drawnView && ring == _drawnRing) return;
        (_drawnView, _drawnRing) = (view, ring);
        _view.QueueRedraw();
    }

    public override void _Draw() => DrawStyleBox(_back, new Rect2(Vector2.Zero, Size));

    private void DrawFrame(Control on) => on.DrawStyleBox(_frame, new Rect2(Vector2.Zero, Size));

    private Vector2 OnPaper(float x, float y) => _paper.Position + new Vector2(x, y) * _tile;

    private void DrawHouses(Control on)
    {
        int players = State.Players.Count;
        foreach (var b in State.Buildings)
        {
            if (_hud.Eyes.Of(b) is not { Stands: true, Stage: not BuildingStage.Ruined } seen) continue;
            var color = ColorOf(b.Owner, _hud.Me, players);
            var at = OnPaper(b.Origin.X + b.Def.Width / 2f, b.Origin.Y + b.Def.Height / 2f);
            // Gärdsgården är en rad prickar, som tillsammans blir ett streck.
            if (b.Def.IsWall)
            {
                _ink.Disc(at, 0.8f, new Color(MapSheet.Sepia, 0.85f));
                continue;
            }
            float size = b.Def.Width >= 3 ? 2.2f : b.Def.Width == 2 ? 1.7f : 1.35f;
            if (State.AreEnemies(b.Owner, _hud.Me)) MapSheet.Cross(_ink, at, players > 2 ? color.Darkened(0.15f) : Pencil, size);
            // En byggplats är nålen som inte är satt än.
            else if (seen.Stage == BuildingStage.Construction) _ink.Ring(at, size, 12, color, 1);
            else MapSheet.Pin(_ink, at, color, size);
        }
        foreach (var p in State.Places)
        {
            // En stång på sin fot, med gårdens vimpel. Större än gruppernas, och den står still. Duken har samma form som på kartan:
            // Torpets har en spets och Storgårdens två.
            var foot = OnPaper(p.Tile.X + 0.5f, p.Tile.Y + 0.5f);
            _ink.Disc(foot, 3.4f, Style.Ink);
            _ink.Disc(foot, 2.5f, p.Flag == GameMap.NoOwner ? Style.PaperLight : ColorOf(p.Flag, _hud.Me, players));
            var top = foot - new Vector2(0, 12);
            _ink.Line(foot, top, Style.Ink, 0.9f);
            if (p.Flag == GameMap.NoOwner) continue;
            if (State.Players[p.Flag].Faction == Faction.Torpet)
            {
                var pointed = new[] { top, top + new Vector2(11, 3.2f), top + new Vector2(0, 6.4f) };
                _ink.Shape(pointed, ColorOf(p.Flag, _hud.Me, players));
                _ink.Line(pointed, Style.Ink, 0.4f);
                continue;
            }
            var cloth = new[] { top, top + new Vector2(10, 0.6f), top + new Vector2(7.5f, 3.2f), top + new Vector2(10, 5.8f), top + new Vector2(0, 6.4f) };
            _ink.Shape(new[] { cloth[0], cloth[1], cloth[2], cloth[4] }, ColorOf(p.Flag, _hud.Me, players));
            _ink.Shape(new[] { cloth[2], cloth[3], cloth[4] }, ColorOf(p.Flag, _hud.Me, players));
            _ink.Line(cloth, Style.Ink, 0.4f);
        }
        // Samma ring som runt platsen på kartan, medan rådet väntar.
        if (_hud.PlaceInAdvice is { } wanted) _ink.Line(Style.PencilRing(OnPaper(wanted.Tile.X + 0.5f, wanted.Tile.Y + 0.5f) - new Vector2(0, 5), new Vector2(12, 11)), Style.Pencil, 1.6f);
        foreach (var b in _hud.Targets())
            _ink.Ring(OnPaper(b.Origin.X + b.Def.Width / 2f, b.Origin.Y + b.Def.Height / 2f), 5.5f, 24, Style.Pencil, 1.4f);
        foreach (var (tiles, holder) in _hud.PlacesToHold())
        {
            var middle = tiles.GetCenter();
            var color = _hud.Mission is not null || holder == GameMap.NoOwner ? Style.Pencil : ColorOf(holder, _hud.Me, players);
            _ink.Line(Style.PencilRing(OnPaper(middle.X, middle.Y), tiles.Size / 2 * _tile), color, holder == GameMap.NoOwner ? 1.4f : 1.9f);
        }
        _ink.Show(on);
    }

    /// <summary>Det närmaste stället på den egna marken med det huset behöver, ett för varje slags mark.</summary>
    private IEnumerable<TilePoint> Spots(BuildingDef def)
    {
        if (_hud.MyBuildings.FirstOrDefault(b => b.Def.IsStorage) is not { } home) yield break;
        var wanted = MapTools.Gathers(def).Select(g => g.Terrain).ToList();
        if (def.NextTo is { } next) wanted = new() { next };
        var map = State.Map;
        foreach (var terrain in wanted.Distinct())
        {
            var found = new List<TilePoint>();
            for (int y = 0; y < map.Height; y++)
            for (int x = 0; x < map.Width; x++)
                if (new TilePoint(x, y) is var p && map.TerrainAt(p) == terrain && (map.OwnerAt(p) == GameMap.NoOwner || map.OwnerAt(p) == _hud.Me)) found.Add(p);
            if (found.Count == 0) continue;
            var nearest = found.MinBy(p => Far(p, home.Entrance));
            // Mitt i det som ligger där, inte på kanten av det.
            var there = found.Where(p => Alarms.Apart(p, nearest) <= 4).ToList();
            yield return new TilePoint((int)there.Average(p => p.X), (int)there.Average(p => p.Y));
        }

        static int Far(TilePoint a, TilePoint b) => (a.X - b.X) * (a.X - b.X) + (a.Y - b.Y) * (a.Y - b.Y);
    }

    private void DrawWanted(Control on)
    {
        foreach (var p in _spots)
            on.DrawPolyline(Style.PencilRing(OnPaper(p.X + 0.5f, p.Y + 0.5f), Vector2.One * 9), Style.Pencil, 1.8f, true);
    }

    private List<(TilePoint At, byte Owner)> _dots = new(), _dotsBefore = new();
    private List<(TilePoint At, byte Owner, bool Chosen)> _pennants = new(), _pennantsBefore = new();

    /// <summary>Har någon soldat bytt ruta, eller har en annan grupp valts? En armé som står still behöver inte ritas om tio gånger i sekunden.</summary>
    private bool LookForSoldiers()
    {
        (_dots, _dotsBefore, _pennants, _pennantsBefore) = (_dotsBefore, _dots, _pennantsBefore, _pennants);
        _dots.Clear();
        _pennants.Clear();
        foreach (var p in State.People)
            if (p.Role == PersonRole.Soldier && !p.Inside && _hud.Eyes.Sees(p)) _dots.Add((p.Tile, p.Owner));
        foreach (var g in State.Groups)
            if (!g.IsEmpty && _hud.Eyes.Sees(g)) _pennants.Add((State.GroupCenter(g), g.Owner, _hud.SelectedGroups.Contains(g.Id)));
        return !_dots.SequenceEqual(_dotsBefore) || !_pennants.SequenceEqual(_pennantsBefore);
    }

    private void DrawSoldiers(Control on)
    {
        int players = State.Players.Count;
        foreach (var (tile, owner) in _dots)
        {
            var at = OnPaper(tile.X + 0.5f, tile.Y + 0.5f);
            _ink.Disc(at, 1.7f, Style.PaperLight);
            _ink.Disc(at, 1.1f, ColorOf(owner, _hud.Me, players));
        }
        foreach (var (tile, owner, chosen) in _pennants)
        {
            var foot = OnPaper(tile.X + 0.5f, tile.Y + 0.5f);
            var top = foot - new Vector2(0, 9.5f);
            var color = ColorOf(owner, _hud.Me, players);
            if (chosen)
            {
                // Den valda gruppen syns här, också när kameran tittar någon annanstans: det är den som ett högerklick skickar.
                _ink.Disc(foot, 4.6f, Style.Ink);
                _ink.Disc(foot, 3.8f, Style.PaperLight);
                _ink.Disc(foot, 2f, color);
            }
            _ink.Line(foot, top, Style.Ink, 0.5f);
            var cloth = new[] { top, top + new Vector2(7.5f, 2.3f), top + new Vector2(0, 4.6f) };
            _ink.Shape(cloth, color);
            _ink.Line(cloth, Style.Ink, 0.3f);
        }
        _ink.Show(on);
    }

    /// <summary>Ringen drar ihop sig mot platsen en gång i sekunden.</summary>
    private void DrawAlarms(Control on)
    {
        float turn = (float)(_pulse % 1);
        foreach (var p in _places)
        {
            var at = OnPaper(p.X + 0.5f, p.Y + 0.5f);
            on.DrawArc(at, 13 - 5 * turn, 0, Mathf.Tau, 28, new Color(Style.PaperLight, 0.8f), 4, true);
            on.DrawArc(at, 13 - 5 * turn, 0, Mathf.Tau, 28, Style.Pencil, 2, true);
        }
        foreach (var (tile, color, age) in _hud.Marks?.Places ?? Enumerable.Empty<(TilePoint, Color, float)>())
        {
            var at = OnPaper(tile.X + 0.5f, tile.Y + 0.5f);
            float radius = 15 - 9 * (age % 1);
            on.DrawArc(at, radius, 0, Mathf.Tau, 28, new Color(Style.PaperLight, 0.9f), 5, true);
            on.DrawArc(at, radius, 0, Mathf.Tau, 28, color, 3, true);
        }
    }

    /// <summary>Den del av kartan som syns bredvid panelen.</summary>
    private Rect2 View()
    {
        var screen = GetViewportRect().Size;
        var zoom = _hud.Camera.Zoom.X;
        var corner = _hud.Camera.GetScreenCenterPosition() - screen / 2 / zoom + new Vector2(Hud.MapLeft / zoom, 0);
        return new Rect2(ToMap(Lay.Ground(corner)), (screen - new Vector2(Hud.MapLeft, 0)) / zoom / WorldView.Tile * _tile).Intersection(_paper);
    }

    private void DrawView(Control on)
    {
        // Utkiken ser längre än det som ryms på skärmen, så här syns hela ringen.
        if (_drawnRing is { } sight)
        {
            const int dashes = 40;
            Vector2 At(float turn) => OnPaper(sight.Middle.X, sight.Middle.Y) + Vector2.FromAngle(Mathf.Tau * turn / dashes) * sight.Far * _tile;
            for (int i = 0; i < dashes; i++)
            {
                if (!_paper.HasPoint(At(i)) || !_paper.HasPoint(At(i + 0.6f))) continue;
                on.DrawLine(At(i), At(i + 0.6f), new Color(Style.PaperLight, 0.8f), 3, true);
                on.DrawLine(At(i), At(i + 0.6f), Style.Ink, 1.3f, true);
            }
        }
        if (!_drawnView.HasArea()) return;
        on.DrawRect(_drawnView.Grow(-0.5f), new Color(Style.PaperLight, 0.7f), false, 2.6f);
        on.DrawRect(_drawnView.Grow(-0.5f), Style.Ink, false, 1.1f);
    }

    private (Vector2 Middle, float Far)? _drawnRing;

    private Vector2 ToMap(Vector2 world) => _paper.Position + world / WorldView.Tile * _tile;

    /// <summary>Punkten på marken under en punkt på skärmen, och tvärtom. För proven, som klickar här.</summary>
    public Vector2 GroundAt(Vector2 screen) => (screen - GlobalPosition - _paper.Position) / _tile * WorldView.Tile;
    public Vector2 OnScreen(Vector2 ground) => GlobalPosition + ToMap(ground);

    public override void _GuiInput(InputEvent e)
    {
        if (e is InputEventMouseButton { Pressed: false, ButtonIndex: MouseButton.Left or MouseButton.Right }) Done?.Invoke();
        bool click = e is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true };
        bool drag = e is InputEventMouseMotion m && (m.ButtonMask & MouseButtonMask.Left) != 0;
        // Hallonsnåret är inringat här och inte på kartan, och det är hit rådgivaren säger att man ska skicka folk.
        if (e is InputEventMouseButton { ButtonIndex: MouseButton.Right, Pressed: true } order && _paper.HasPoint(order.Position))
        {
            _hud.Tools.OrderTo((order.Position - _paper.Position) / _tile * WorldView.Tile, onMinimap: true);
            AcceptEvent();
            return;
        }
        if (!click && !drag) return;
        var at = ((InputEventMouse)e).Position.Clamp(_paper.Position, _paper.End);
        if (_hud.Tools.Current == MapTools.Tool.Point)
        {
            var world = (at - _paper.Position) / _tile * WorldView.Tile;
            if (click) _hud.Tools.PointOnMinimap(world);
            AcceptEvent();
            return;
        }
        _hud.LookAt((at - _paper.Position) / _tile * WorldView.Tile);
        AcceptEvent();
    }

    /// <summary>Den tunna skuggan över det som ingen ser just nu, en bildpunkt per ruta och mjuk i kanten.</summary>
    private sealed partial class Shade : TextureRect
    {
        private const byte Dark = 78;

        private readonly Eyesight _eyes;
        private readonly byte[] _pixels;
        private readonly Image _image;

        public Shade(Eyesight eyes)
        {
            _eyes = eyes;
            (MouseFilter, ExpandMode, StretchMode, TextureFilter) = (MouseFilterEnum.Ignore, ExpandModeEnum.IgnoreSize, StretchModeEnum.Scale, TextureFilterEnum.Linear);
            SelfModulate = MapSheet.Sepia;
            _pixels = new byte[eyes.Lit.Length * 2];
            Paint();
            _image = Image.CreateFromData(eyes.Map.Width, eyes.Map.Height, false, Image.Format.La8, _pixels);
            Texture = ImageTexture.CreateFromImage(_image);
        }

        public void Refresh()
        {
            if (!Paint()) return;
            _image.SetData(_image.GetWidth(), _image.GetHeight(), false, Image.Format.La8, _pixels);
            ((ImageTexture)Texture).Update(_image);
        }

        /// <summary>Vitt överallt, och skuggan som genomskinlighet. Svarar om något har ändrats.</summary>
        private bool Paint()
        {
            bool changed = false;
            var lit = _eyes.Lit;
            for (int i = 0; i < lit.Length; i++)
            {
                byte dark = lit[i] ? (byte)0 : Dark;
                changed |= _pixels[i * 2 + 1] != dark;
                (_pixels[i * 2], _pixels[i * 2 + 1]) = (255, dark);
            }
            return changed;
        }
    }
}
