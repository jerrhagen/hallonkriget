using Godot;
using Hallonkriget.Game.View;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Map;

namespace Hallonkriget.Game.Ui;

/// <summary>Det som ritas ovanpå kartan medan man arbetar: huset som ska placeras, stigrutan och den valda gruppen.</summary>
public sealed partial class MapOverlay : Node2D
{
    private const int T = WorldView.Tile;
    private static readonly Color Good = new(0.36f, 0.45f, 0.2f);
    private static readonly Color Bad = new(0.62f, 0.18f, 0.12f);

    private readonly Hud _hud;

    public MapOverlay(Hud hud)
    {
        _hud = hud;
        Name = "Overlay";
        ZIndex = 50;
        TextureFilter = TextureFilterEnum.LinearWithMipmaps;
    }

    // Gruppen går och spelet ändras under pekaren, så lagret ritas om varje bildruta när det behövs.
    public override void _Process(double delta) => QueueRedraw();

    public override void _Draw()
    {
        DrawGroup();
        var hover = _hud.Tools.Hover;
        switch (_hud.Tools.Current)
        {
            case MapTools.Tool.Path:
                // Rutan där det redan är en stig är inget fel: man drar över den.
                Mark(hover, _hud.Tools.CanLayPath(hover) || (_hud.State.Map.Inside(hover) && _hud.State.Map.PathAt(hover) != PathState.None));
                break;
            case MapTools.Tool.Trap:
                Mark(hover, _hud.State.Map.Inside(hover) && _hud.State.Map.OccupantAt(hover) == 0);
                break;
            case MapTools.Tool.March:
                Mark(hover, true);
                break;
            case MapTools.Tool.Attack:
                Mark(hover, false);
                break;
            case MapTools.Tool.Build when _hud.Tools.Placing is { } def:
                DrawPlacing(def, MapTools.OriginFor(def, hover));
                break;
        }
    }

    private void DrawGroup()
    {
        if (_hud.SelectedGroup < 0 || _hud.State.Groups[_hud.SelectedGroup] is not { IsEmpty: false } chosen) return;
        foreach (var p in _hud.State.People)
        {
            if (p.Group != chosen.Id || _hud.World.PositionOf(p) is not { } feet) continue;
            DrawSetTransform(feet, 0, new Vector2(1, 0.5f));
            DrawArc(Vector2.Zero, T * 0.3f, 0, Mathf.Tau, 28, new Color(Style.PaperLight, 0.95f), 6);
        }
        DrawSetTransform(Vector2.Zero);
    }

    private void Mark(TilePoint tile, bool ok)
    {
        var rect = new Rect2(tile.X * T + 6, tile.Y * T + 6, T - 12, T - 12);
        DrawRect(rect, new Color(ok ? Good : Bad, 0.35f));
        DrawRect(rect, new Color(ok ? Good : Bad, 0.9f), false, 4);
    }

    private void DrawPlacing(BuildingDef def, TilePoint origin)
    {
        bool can = _hud.Tools.CanPlace(def, origin);
        foreach (var p in Building.FieldTiles(def, origin)) Mark(p, can);
        for (int y = 0; y < def.Height; y++)
        for (int x = 0; x < def.Width; x++)
            Mark(new TilePoint(origin.X + x, origin.Y + y), can);

        // Huset självt, genomskinligt. Bildens bredd och underkant är fotavtryckets.
        string art = Icons.House(def, _hud.Faction) ?? (def.IsWall ? "" : $"res://art/buildings/byggplats_{def.Width}x{def.Height}.png");
        if (ResourceLoader.Exists(art))
        {
            var texture = GD.Load<Texture2D>(art);
            float width = def.Width * T, height = width * texture.GetHeight() / texture.GetWidth();
            DrawTextureRect(texture, new Rect2(origin.X * T, (origin.Y + def.Height) * T - height, width, height), false,
                can ? new Color(1, 1, 1, 0.8f) : new Color(1, 0.6f, 0.55f, 0.6f));
        }
        if (def.IsWall) return;

        var door = WorldView.TileCenter(Building.EntranceFor(def, origin));
        // En pil in mot dörren: hit ska stigen gå.
        DrawColoredPolygon(new[] { door + new Vector2(-20, 14), door + new Vector2(0, -20), door + new Vector2(20, 14) }, new Color(Style.Ink, 0.75f));
        if (def.Gather is { } g) DrawArc(door, g.Radius * T, 0, Mathf.Tau, 96, new Color(Style.Ink, 0.45f), 5);
    }
}
