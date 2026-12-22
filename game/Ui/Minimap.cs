using Godot;
using Hallonkriget.Game.View;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Game.Ui;

/// <summary>
/// Minikartan: marken i dämpade färger, egna hus i rött och grannens i bläck, soldaterna som små
/// prickar och kamerans ruta. Med fler än två gårdar har var och en samma färg som sina flaggor.
/// Klick och drag flyttar kameran.
/// </summary>
public partial class Minimap : Control
{
    private const float Frame = 12;

    private readonly Hud _hud;
    private readonly StyleBoxTexture _back = Style.Nine("panel"), _frame = Style.Nine("ram_karta");
    private Image _ground = null!;
    private ImageTexture _texture = null!;
    private int _version = -1;
    private Rect2 _paper;
    private float _tile = 1;

    public static readonly Color Own = new("a8402c");
    public static readonly Color Enemy = new("2b2119");
    private static readonly Color Path = new("cdb48a");

    /// <summary>En gårds färg på kartorna och i dagboken.</summary>
    public static Color ColorOf(int player, int me, int players) =>
        players > 2 ? PersonView.PlayerColors[player % PersonView.PlayerColors.Length] : player == me ? Own : Enemy;

    public Minimap(Hud hud)
    {
        _hud = hud;
        _frame.DrawCenter = false;
        TextureFilter = TextureFilterEnum.Nearest;
    }

    /// <summary>En ny match: en ny karta att rita.</summary>
    public void Attach()
    {
        var map = _hud.State.Map;
        _ground = Image.CreateEmpty(map.Width, map.Height, false, Image.Format.Rgb8);
        _texture = ImageTexture.CreateFromImage(_ground);
        _version = -1;
        // Kartan får plats i ramen med samma skala på höjden och bredden, mitt i.
        var room = Size - Vector2.One * Frame * 2;
        _tile = Mathf.Min(room.X / map.Width, room.Y / map.Height);
        var size = new Vector2(map.Width, map.Height) * _tile;
        _paper = new Rect2(((Size - size) / 2).Round(), size);
        Refresh();
    }

    /// <summary>Marken målas bara om när kartan har ändrats.</summary>
    public void Refresh()
    {
        var map = _hud.State.Map;
        if (map.Version == _version) return;
        _version = map.Version;
        foreach (var p in map.AllTiles())
            _ground.SetPixel(p.X, p.Y, map.PathAt(p) == PathState.Trodden ? Path : Ground(map.TerrainAt(p)));
        _texture.Update(_ground);
    }

    public static Color Ground(Terrain t) => t switch
    {
        Terrain.Forest => new Color("5e7350"),
        Terrain.Meadow => new Color("c0bd72"),
        Terrain.Bog => new Color("8b8557"),
        Terrain.Water => new Color("8caabb"),
        Terrain.Stony => new Color("a9a493"),
        Terrain.ScrapHeap => new Color("a27a5b"),
        Terrain.RaspberryThicket => new Color("a86f70"),
        Terrain.PlumTree => new Color("7f9150"),
        Terrain.Road => new Color("d9c39a"),
        Terrain.Field => new Color("c2a56b"),
        _ => new Color("a3b076"),
    };

    // Kameran och soldaterna rör sig hela tiden.
    public override void _Process(double delta) => QueueRedraw();

    public override void _Draw()
    {
        DrawStyleBox(_back, new Rect2(Vector2.Zero, Size));
        DrawTextureRect(_texture, _paper, false);
        int players = _hud.State.Players.Count;
        foreach (var b in _hud.State.Buildings)
        {
            if (b.Stage == BuildingStage.Ruined) continue;
            var color = ColorOf(b.Owner, _hud.Me, players);
            var rect = new Rect2(_paper.Position + new Vector2(b.Origin.X, b.Origin.Y) * _tile, new Vector2(b.Def.Width, b.Def.Height) * _tile);
            // En byggplats är bara konturen.
            if (b.Stage == BuildingStage.Construction && !b.Def.IsWall) DrawRect(rect.Grow(-0.5f), color, false, 1);
            else DrawRect(rect, color);
        }
        foreach (var p in _hud.State.People)
        {
            if (p.Role != PersonRole.Soldier || p.Inside) continue;
            var at = _paper.Position + new Vector2(p.Tile.X + 0.5f, p.Tile.Y + 0.5f) * _tile;
            DrawCircle(at, 2.2f, Style.PaperLight);
            DrawCircle(at, 1.6f, ColorOf(p.Owner, _hud.Me, players));
        }
        DrawView();
        DrawStyleBox(_frame, new Rect2(Vector2.Zero, Size));
    }

    /// <summary>Den del av kartan som syns bredvid panelen.</summary>
    private void DrawView()
    {
        var screen = GetViewportRect().Size;
        var zoom = _hud.Camera.Zoom.X;
        var corner = _hud.Camera.GetScreenCenterPosition() - screen / 2 / zoom + new Vector2(Hud.PanelWidth / zoom, 0);
        var view = new Rect2(ToMap(corner), (screen - new Vector2(Hud.PanelWidth, 0)) / zoom / WorldView.Tile * _tile).Intersection(_paper);
        if (view.HasArea()) DrawRect(view.Grow(-1), Style.PaperLight, false, 2);
    }

    private Vector2 ToMap(Vector2 world) => _paper.Position + world / WorldView.Tile * _tile;

    public override void _GuiInput(InputEvent e)
    {
        bool click = e is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true };
        bool drag = e is InputEventMouseMotion m && (m.ButtonMask & MouseButtonMask.Left) != 0;
        if (!click && !drag) return;
        var at = ((InputEventMouse)e).Position.Clamp(_paper.Position, _paper.End);
        _hud.LookAt((at - _paper.Position) / _tile * WorldView.Tile);
        AcceptEvent();
    }
}
