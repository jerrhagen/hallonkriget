using System.Linq;
using System.Collections.Generic;
using System.Globalization;
using Godot;
using Hallonkriget.Game.Net;
using Hallonkriget.Game.Ui;
using Hallonkriget.Game.View;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Map;

namespace Hallonkriget.Game;

/// <summary>
/// Spelet: en gård att bygga på kartan hemmanet, eller på grannarna mot datorn (fas 3).
///
/// Styrning: pilar, WASD eller musen mot skärmens kant flyttar kartan, mellersta musknappen drar den och
/// hjulet zoomar mot muspekaren. H visar den egna gården. Vänsterklick väljer och bygger, högerklick eller
/// Escape avbryter (Escape öppnar menyn när inget är valt). Q är stigverktyget och F1–F4 flikarna.
/// Mellanslag pausar, 1 och 2 väljer hastighet. F5 sparar och F9 laddar snabbsparet.
///
/// Från kommandoraden, efter "--": --karta=hemmanet (grannarna: mot datorn), --svarighet=latt|normal|svar, --lager=storgarden, --byggordning=namn spelar
/// en byggordning åt spelaren, --spola=minuter spolar fram, --skarmbild=fil.png tar en bild och
/// avslutar, --zoom=0.5 och --kamera=x,y (rutor) ställer kameran, --utan-papper, --provspara, --filma=bilder
/// (en bild var tredje bildruta till skarmbild_000.png och framåt), --hastighet=2.
/// För skärmbilder: --flik=bygg|forrad|folk|arme öppnar en flik, --valj=lillstugan (eller byggnadsnummer) öppnar
/// en byggnad, --grupp=0 väljer en grupp i armén, --bygga=id och --mus=x,y (rutor) visar en byggnad som ska placeras.
/// --klicka=x,y;x,y klickar i gränssnittet och --peka=x,y håller musen där (i enheter, fönstret är 720 högt).
/// </summary>
public partial class Gard : Node2D
{
    private LocalMatch _match = null!;
    private WorldView _world = null!;
    private Camera2D _camera = null!;
    private Hud _hud = null!;
    private AdvisorCorner _advisor = new() { Name = "Radgivare" };
    private CanvasLayer _paper = null!;
    private Dictionary<string, string> _args = new();
    private string? _screenshot;
    private int _framesUntilScreenshot = 30;
    private bool _dragging, _mouseInside = true;
    private readonly Queue<Vector2> _clicks = new();
    private Vector2? _point;
    private int _frame;
    private int _filmFrames, _filmed, _frameCounter;

    public LocalMatch Match => _match;
    public WorldView World => _world;
    public Camera2D Camera => _camera;

    public override void _Ready()
    {
        _args = ParseArgs();
        var data = GameFiles.LoadData();
        string mapId = _args.GetValueOrDefault("karta", "hemmanet");
        var faction = _args.GetValueOrDefault("lager") == "storgarden" ? Faction.Storgarden : Faction.Torpet;
        var difficulty = _args.GetValueOrDefault("svarighet") switch
        {
            "latt" => Difficulty.Easy,
            "svar" => Difficulty.Hard,
            _ => Difficulty.Normal,
        };
        _match = new LocalMatch(data, GameFiles.LoadMap(mapId), 1958_07_14UL, faction, difficulty);
        if (_args.TryGetValue("byggordning", out var order))
            _match.Autopilot = new Hallonkriget.Sim.Ai.BuildOrderPlayer(GameFiles.LoadBuildOrder(order, data), 0);
        _advisor.Attach(_match);
        if (_args.TryGetValue("spola", out var minutes))
            _match.FastForward((int)(float.Parse(minutes, CultureInfo.InvariantCulture) * 60 * GameState.TicksPerSecond));

        _world = new WorldView { Name = "Varld" };
        AddChild(_world);
        _world.Attach(_match);

        _camera = new Camera2D { Name = "Kamera" };
        AddChild(_camera);
        _camera.Zoom = Vector2.One * 0.5f;
        ShowHome();
        if (_args.TryGetValue("kamera", out var cam))
        {
            var xy = cam.Split(',');
            _camera.Position = new Vector2(float.Parse(xy[0], CultureInfo.InvariantCulture),
                float.Parse(xy[1], CultureInfo.InvariantCulture)) * WorldView.Tile;
        }
        if (_args.TryGetValue("zoom", out var z))
        {
            _camera.Zoom = Vector2.One * float.Parse(z, CultureInfo.InvariantCulture);
            if (cam is null) ShowHome();
        }

        _hud = new Hud { Name = "Hud" };
        AddChild(_hud);
        _hud.Attach(_match, _world, _camera);
        _advisor.Card = _hud.Card;
        AddChild(_advisor);
        _hud.SaveRequested = Save;
        _hud.LoadRequested = Load;
        if (_args.TryGetValue("valj", out var sel))
            _hud.SelectBuilding(int.TryParse(sel, out int id) ? id : _match.State.Buildings.First(b => b.Def.Id == sel).Id);
        if (_args.TryGetValue("flik", out var tab))
            _hud.ShowTab(tab switch { "forrad" => Hud.Tab.Stock, "folk" => Hud.Tab.People, "arme" => Hud.Tab.Army, _ => Hud.Tab.Build });
        if (_args.TryGetValue("grupp", out var grp)) _hud.SelectGroup(int.Parse(grp));
        if (_args.TryGetValue("bygga", out var place)) _hud.Tools.Place(data.Building(place));
        if (_args.TryGetValue("mus", out var mouse))
        {
            var xy = mouse.Split(',');
            _hud.Tools.MouseMoved(new TilePoint(int.Parse(xy[0]), int.Parse(xy[1])), false);
        }

        if (_args.ContainsKey("provspara")) TrySaveAndLoad();

        AddPaper();
        _paper.Visible = !_args.ContainsKey("utan-papper");
        if (_args.TryGetValue("skarmbild", out var shot)) _screenshot = shot;
        if (_args.TryGetValue("filma", out var film)) _filmFrames = int.Parse(film);
        if (_args.TryGetValue("hastighet", out var speed)) _match.Speed = int.Parse(speed);
        if (_args.TryGetValue("klicka", out var clicks))
            foreach (var c in clicks.Split(';')) _clicks.Enqueue(ParsePoint(c));
        if (_args.TryGetValue("peka", out var point)) _point = ParsePoint(point);
        if (_args.TryGetValue("vanta", out var w)) _framesUntilScreenshot = int.Parse(w);
    }

    /// <summary>Byter till en annan match, när ett sparat spel laddas.</summary>
    public void Replace(LocalMatch match)
    {
        _match = match;
        _world.Attach(match);
        _hud.Attach(match, _world, _camera);
        _advisor.Attach(match);
    }

    private static string QuickSave => System.IO.Path.Combine(GameFiles.SaveDir, "snabbspar.hkr");

    private void Save()
    {
        System.IO.Directory.CreateDirectory(GameFiles.SaveDir);
        _match.Save(QuickSave);
        GD.Print($"Sparat: {QuickSave}");
    }

    /// <summary>--provspara: sparar, laddar och jämför kontrollsumman. Skriver resultatet.</summary>
    private void TrySaveAndLoad()
    {
        ulong before = _match.State.Hash();
        int tick = _match.State.TickCount;
        Save();
        Load();
        GD.Print(_match.State.Hash() == before && _match.State.TickCount == tick
            ? $"Provsparning: samma tillstånd efter laddning, tick {tick}"
            : "Provsparning: FEL, tillståndet skiljer sig efter laddning");
    }

    private void Load()
    {
        if (!System.IO.File.Exists(QuickSave)) return;
        try
        {
            var loaded = LocalMatch.Load(QuickSave, _match.Data);
            loaded.Speed = 0;
            Replace(loaded);
        }
        catch (System.Exception ex)
        {
            GD.PrintErr($"Kunde inte ladda {QuickSave}: {ex.Message}");
        }
    }

    public override void _Process(double delta)
    {
        _match.Update(delta);

        var pan = Vector2.Zero;
        if (Input.IsKeyPressed(Key.Left) || Input.IsKeyPressed(Key.A)) pan.X -= 1;
        if (Input.IsKeyPressed(Key.Right) || Input.IsKeyPressed(Key.D)) pan.X += 1;
        if (Input.IsKeyPressed(Key.Up) || Input.IsKeyPressed(Key.W)) pan.Y -= 1;
        if (Input.IsKeyPressed(Key.Down) || Input.IsKeyPressed(Key.S)) pan.Y += 1;
        if (_screenshot is null) pan += EdgePan();
        _camera.Position += pan.LimitLength(1) * 700 * (float)delta / _camera.Zoom.X;
        ClampCamera();
        PlayMouse();

        if (_screenshot is not null && _filmFrames > 0)
        {
            if (--_framesUntilScreenshot > 0) return;
            // --filma=bilder: en bild var tredje bildruta, numrerade, sedan avslutas spelet.
            if (_frameCounter++ % 3 == 0)
            {
                var path = _screenshot.Replace(".png", $"_{_filmed++:D3}.png");
                GetViewport().GetTexture().GetImage().SavePng(path);
                if (_filmed >= _filmFrames) GetTree().Quit();
            }
            return;
        }
        if (_screenshot is not null && --_framesUntilScreenshot <= 0)
        {
            GetViewport().GetTexture().GetImage().SavePng(_screenshot);
            GD.Print($"Skärmbild sparad: {_screenshot}");
            GetTree().Quit();
        }
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (e is InputEventKey { Pressed: true, Echo: false } key)
        {
            if (key.Keycode == Key.Space) _match.Speed = _match.Speed == 0 ? 1 : 0;
            if (key.Keycode == Key.Key1) _match.Speed = 1;
            if (key.Keycode == Key.Key2) _match.Speed = 2;
            if (key.Keycode is Key.Plus or Key.KpAdd or Key.Equal) ZoomBy(1.25f);
            if (key.Keycode is Key.Minus or Key.KpSubtract) ZoomBy(0.8f);
            if (key.Keycode == Key.F12) _paper.Visible = !_paper.Visible;
            if (key.Keycode == Key.Escape) _hud.Escape();
            if (key.Keycode == Key.H) ShowHome();
            if (key.Keycode == Key.Q) _hud.Tools.Toggle(MapTools.Tool.Path);
            if (key.Keycode is >= Key.F1 and <= Key.F4) _hud.ShowTab((Hud.Tab)(key.Keycode - Key.F1));
            if (key.Keycode == Key.F5) Save();
            if (key.Keycode == Key.F9) Load();
        }
        if (e is InputEventMouseButton mb)
        {
            if (mb.Pressed && mb.ButtonIndex == MouseButton.WheelUp) ZoomBy(1.1f, mb.Position);
            if (mb.Pressed && mb.ButtonIndex == MouseButton.WheelDown) ZoomBy(1 / 1.1f, mb.Position);
            if (mb.ButtonIndex == MouseButton.Middle) _dragging = mb.Pressed;
            if (mb.Pressed && mb.ButtonIndex == MouseButton.Left) _hud.Tools.LeftClick(WorldView.TileAt(ToWorld(mb)), ToWorld(mb), mb.ShiftPressed);
            if (mb.Pressed && mb.ButtonIndex == MouseButton.Right) _hud.Cancel();
        }
        if (e is InputEventMouseMotion motion)
        {
            if (_dragging) _camera.Position -= motion.Relative / _camera.Zoom.X;
            _hud.Tools.MouseMoved(WorldView.TileAt(ToWorld(motion)), (motion.ButtonMask & MouseButtonMask.Left) != 0);
        }
    }

    private Vector2 ToWorld(InputEventMouse e) => GetCanvasTransform().AffineInverse() * e.Position;

    /// <summary>Den egna gården mitt i det som syns bredvid panelen.</summary>
    private void ShowHome()
    {
        var home = _match.State.Buildings.First(b => b.Owner == _match.LocalPlayer);
        var middle = new Vector2(home.Origin.X + home.Def.Width / 2f, home.Origin.Y + home.Def.Height / 2f) * WorldView.Tile;
        _camera.Position = middle - new Vector2(Hud.PanelWidth / 2 / _camera.Zoom.X, 0);
    }

    /// <summary>Musen mot fönstrets kant rullar kartan, när fönstret är aktivt och musen är i det.</summary>
    private Vector2 EdgePan()
    {
        const float edge = 3;
        var window = GetWindow();
        if (_dragging || !window.HasFocus() || !_mouseInside) return Vector2.Zero;
        var at = window.GetMousePosition();
        var size = GetViewportRect().Size;
        return new Vector2(at.X >= size.X - edge ? 1 : at.X <= edge ? -1 : 0, at.Y >= size.Y - edge ? 1 : at.Y <= edge ? -1 : 0);
    }

    public override void _Notification(int what)
    {
        if (what == NotificationWMMouseEnter) _mouseInside = true;
        if (what == NotificationWMMouseExit) _mouseInside = false;
    }

    private void ZoomBy(float factor, Vector2? mouse = null)
    {
        // 0,5 är normal zoom (64 px per ruta på skärmen), 2 är närmast.
        float z = Mathf.Clamp(_camera.Zoom.X * factor, 0.2f, 2.0f);
        if (mouse is { } at)
        {
            // Punkten under muspekaren ska ligga kvar under den.
            var fromCenter = at - GetViewportRect().Size / 2;
            _camera.Position += fromCenter / _camera.Zoom.X - fromCenter / z;
        }
        _camera.Zoom = new Vector2(z, z);
    }

    /// <summary>--klicka och --peka: ett klick var femte bildruta, och sedan musen dit den ska stå.</summary>
    private void PlayMouse()
    {
        if (++_frame % 5 != 0) return;
        if (_clicks.Count > 0)
        {
            var at = _clicks.Dequeue();
            Move(at);
            foreach (bool down in new[] { true, false })
                Input.ParseInputEvent(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = down, Position = ToWindow(at), GlobalPosition = ToWindow(at) });
        }
        else if (_point is { } point)
        {
            Move(point);
        }

        void Move(Vector2 at) => Input.ParseInputEvent(new InputEventMouseMotion { Position = ToWindow(at), GlobalPosition = ToWindow(at) });
        Vector2 ToWindow(Vector2 at) => GetViewport().GetFinalTransform() * at;
    }

    private static Vector2 ParsePoint(string text)
    {
        var xy = text.Split(',');
        return new Vector2(float.Parse(xy[0], CultureInfo.InvariantCulture), float.Parse(xy[1], CultureInfo.InvariantCulture));
    }

    /// <summary>
    /// Kartan fyller det som syns bredvid panelen, med högst en rutas tomt papper utanför kanten. Är
    /// kartan mindre än så står den mitt i.
    /// </summary>
    private void ClampCamera()
    {
        var map = _match.State.Map;
        var size = new Vector2(map.Width, map.Height) * WorldView.Tile;
        if (_args.ContainsKey("kamera"))
        {
            // En skärmbild får titta precis dit den vill.
            _camera.Position = _camera.Position.Clamp(Vector2.Zero, size);
            return;
        }
        var half = GetViewportRect().Size / 2 / _camera.Zoom.X;
        float panel = Hud.PanelWidth / _camera.Zoom.X;
        var min = half - new Vector2(panel + WorldView.Tile, WorldView.Tile);
        var max = size - half + Vector2.One * WorldView.Tile;
        _camera.Position = new Vector2(
            min.X > max.X ? (min.X + max.X) / 2 : Mathf.Clamp(_camera.Position.X, min.X, max.X),
            min.Y > max.Y ? (min.Y + max.Y) / 2 : Mathf.Clamp(_camera.Position.Y, min.Y, max.Y));
    }

    private void AddPaper()
    {
        // Under gränssnittet: panelens material har sitt eget papper, och texten ska vara lätt att läsa.
        _paper = new CanvasLayer { Name = "Papper", Layer = 4 };
        AddChild(_paper);
        var material = new ShaderMaterial { Shader = GD.Load<Shader>("res://Shaders/papper.gdshader") };
        material.SetShaderParameter("paper_texture", GD.Load<Texture2D>("res://art/ui/papper.png"));
        var rect = new ColorRect { Material = material, MouseFilter = Control.MouseFilterEnum.Ignore };
        rect.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        _paper.AddChild(rect);
    }

    private static Dictionary<string, string> ParseArgs()
    {
        var result = new Dictionary<string, string>();
        foreach (var arg in OS.GetCmdlineUserArgs())
        {
            var a = arg.TrimStart('-');
            int eq = a.IndexOf('=');
            if (eq < 0) result[a] = "";
            else result[a[..eq]] = a[(eq + 1)..];
        }
        return result;
    }
}
