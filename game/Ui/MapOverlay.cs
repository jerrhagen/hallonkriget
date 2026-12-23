using System.Collections.Generic;
using System.Linq;
using Godot;
using Hallonkriget.Game.View;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Campaign;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Map;

namespace Hallonkriget.Game.Ui;

/// <summary>
/// Det som ritas ovanpå kartan medan man arbetar: huset som ska placeras, stigrutan, rutan som väljer
/// grupper, givna order och det som väntar på att spelet ska gå vidare.
/// </summary>
public sealed partial class MapOverlay : Node2D
{
    private const int T = WorldView.Tile;
    private static readonly Color Shingle = new(0.80f, 0.77f, 0.70f);
    private static readonly Color Good = new(0.36f, 0.45f, 0.2f);
    private static readonly Color Trail = new(0.62f, 0.47f, 0.29f);
    private static readonly Color Bad = new(0.62f, 0.18f, 0.12f);

    /// <summary>Flaggstångens topp ovanför fötterna.</summary>
    private const float FlagTop = 84;

    private readonly Hud _hud;
    private readonly Dictionary<string, Texture2D?> _houses = new();
    private readonly List<TilePoint> _planned = new();
    private int _seen = -1;

    public MapOverlay(Hud hud)
    {
        _hud = hud;
        Name = "Overlay";
        ZIndex = 50;
        TextureFilter = TextureFilterEnum.LinearWithMipmaps;
    }

    // Gruppen går och spelet ändras under pekaren, så lagret ritas om varje bildruta när det behövs.
    public override void _Process(double delta)
    {
        _hud.Tools.Fade(delta);
        QueueRedraw();
    }

    public override void _Draw()
    {
        if (_hud.ShowsPlacesToHold) foreach (var (tiles, holder) in _hud.PlacesToHold()) DrawPlace(tiles, holder);
        DrawWaiting();
        foreach (var b in _hud.AdvisedHouses().Concat(_hud.Targets())) Circle(b);
        foreach (var army in _hud.Approaching)
            if (army.House >= 0) Circle(_hud.State.Buildings[army.House]);
        foreach (var b in Alarms.Threatened(_hud)) DrawThreat(b);
        DrawSigns();
        DrawBox();
        DrawOrders();
        var hover = _hud.Tools.Hover;
        switch (_hud.Tools.Current)
        {
            case MapTools.Tool.Path:
                // Rutan där det redan är en stig är inget fel: man drar över den.
                DrawLooseDoors();
                Mark(hover, _hud.Tools.CanLayPath(hover) || (_hud.State.Map.Inside(hover) && _hud.State.Map.PathAt(hover) != PathState.None) || _hud.Waiting.Paths.Contains(hover));
                break;
            case MapTools.Tool.Gravel:
                // Grus som redan ligger eller är beställt är inget fel, som med stigen.
                var map = _hud.State.Map;
                Mark(hover, _hud.Tools.CanLayGravel(hover) || (map.Inside(hover) && (map.PathAt(hover) == PathState.Gravel || _hud.State.GravelSiteAt(hover) is not null)) || _hud.Waiting.Gravel.Contains(hover));
                break;
            case MapTools.Tool.Demolish:
                if (_hud.Tools.CanRemovePath(hover)) Mark(hover, false);
                else if (_hud.Tools.DemolishAt(hover) is { } old) Frame(old);
                break;
            case MapTools.Tool.Trap:
                Mark(hover, _hud.State.Map.Inside(hover) && _hud.State.Map.OccupantAt(hover) == 0);
                break;
            case MapTools.Tool.March:
                Mark(hover, true);
                break;
            case MapTools.Tool.Attack:
                Mark(hover, false);
                DrawTarget();
                break;
            case MapTools.Tool.None when _hud.SelectedGroups.Count > 0:
                DrawTarget();
                break;
            case MapTools.Tool.Build when _hud.Tools.Placing is { } def:
                DrawPlacing(def, MapTools.OriginFor(def, hover));
                break;
        }
    }

    /// <summary>
    /// En rektangel på marken som den syns: varje hörn lyft för sig, så att den följer backen (Relief). Allt i det här
    /// lagret räknas på marken och lyfts när det ritas.
    /// </summary>
    private static Vector2[] OnGround(Rect2 r) =>
        new[] { Lay.Point(r.Position), Lay.Point(new Vector2(r.End.X, r.Position.Y)), Lay.Point(r.End), Lay.Point(new Vector2(r.Position.X, r.End.Y)) };

    private static readonly Vector2[] NoUv = new Vector2[4];

    private void Fill(Rect2 ground, Color color) => DrawPrimitive(OnGround(ground), new[] { color, color, color, color }, NoUv);

    private void Outline(Rect2 ground, Color color, float width)
    {
        var c = OnGround(ground);
        DrawPolyline(new[] { c[0], c[1], c[2], c[3], c[0] }, color, width);
    }

    /// <summary>En linje som är lika tjock på skärmen hur man än har zoomat.</summary>
    private float Pen(float width) => width / _hud.Camera.Zoom.X;

    /// <summary>Det som är givet men inte har hänt än, för det mesta i paus: hus, stigar och fällor.</summary>
    private void DrawWaiting()
    {
        foreach (var (def, origin) in _hud.Waiting.Houses)
        {
            foreach (var p in Building.FieldTiles(def, origin)) Mark(p, true);
            DrawHouse(def, origin, new Color(1, 1, 1, 0.75f));
        }
        // Tydligare medan man drar stigar, annars bara så att det syns att de väntar på en hantlangare.
        DrawPlannedPaths(_hud.Tools.Current == MapTools.Tool.Path ? 0.55f : 0.4f);
        foreach (var p in _hud.Waiting.Paths)
        {
            Plank(p, 0.55f);
            Peg(p);
        }
        float light = _hud.Tools.Current == MapTools.Tool.Gravel ? 0.6f : 0.35f;
        foreach (var s in _hud.State.GravelSites) if (s.Owner == _hud.Me) Plank(s.Tile, light, Shingle);
        foreach (var p in _hud.Waiting.Gravel) Plank(p, 0.6f, Shingle);
        foreach (var p in _hud.Waiting.RemovedPaths) Mark(p, false);
        foreach (var b in _hud.MyBuildings)
            if (b.Stage != BuildingStage.Demolishing && _hud.Waiting.IsDemolishing(b)) Frame(b);
        foreach (var p in _hud.Waiting.Traps)
        {
            var s = TerrainArt.Get("rattfalla_planerad");
            DrawTextureRectRegion(s.Texture, new Rect2(Lay.Point(WorldView.TileCenter(p)) - s.Foot, s.Size), s.Region, new Color(1, 1, 1, 0.55f));
        }
    }

    /// <summary>Var stigen ska gå. Pinnarna syns knappt när man har zoomat ut.</summary>
    private void Plank(TilePoint p, float alpha, Color? color = null) => Fill(new Rect2(p.X * T + 14, p.Y * T + 14, T - 28, T - 28), new Color(color ?? Trail, alpha));

    /// <summary>De egna stigrutorna som är planerade men inte trampade. De letas upp på nytt bara när kartan har ändrats.</summary>
    private void DrawPlannedPaths(float alpha)
    {
        var map = _hud.State.Map;
        if (_seen != map.Version)
        {
            _seen = map.Version;
            _planned.Clear();
            FindPlannedPaths(map);
        }
        foreach (var p in _planned) Plank(p, alpha);
    }

    private void FindPlannedPaths(GameMap map)
    {
        for (int y = 0; y < map.Height; y++)
        for (int x = 0; x < map.Width; x++)
            if (new TilePoint(x, y) is var p && map.PathAt(p) == PathState.Planned && map.OwnerAt(p) == _hud.Me) _planned.Add(p);
    }

    /// <summary>Samma pinnar som marken får när stigen är planerad.</summary>
    private void Peg(TilePoint p)
    {
        foreach (var (at, name) in new[] { (new Vector2(0.30f, 0.45f), "pinne_0"), (new Vector2(0.72f, 0.78f), "pinne_1") })
        {
            var s = TerrainArt.Get(name);
            DrawTextureRectRegion(s.Texture, new Rect2(Lay.Point((new Vector2(p.X, p.Y) + at) * T) - s.Foot, s.Size), s.Region);
        }
    }

    private void DrawBox()
    {
        if (_hud.Tools.Box is not { } box) return;
        Fill(box, new Color(Style.PaperLight, 0.15f));
        Outline(box, Style.Ink, Pen(3));
        Outline(box, Style.PaperLight, Pen(1.5f));
    }

    private void Ring(Vector2 feet, Color color)
    {
        DrawSetTransform(Lay.Point(feet), 0, new Vector2(1, 0.5f));
        DrawArc(Vector2.Zero, T * 0.17f, 0, Mathf.Tau, 24, color, 5);
        DrawSetTransform(Vector2.Zero);
    }

    /// <summary>Det ett högerklick skulle anfalla just nu.</summary>
    private void DrawTarget()
    {
        if (_hud.Tools.TargetAt(_hud.Tools.Hover, _hud.Tools.Mouse) is not { } target) return;
        if (target.Group >= 0)
        {
            foreach (var p in _hud.State.People)
                if (p.Group == target.Group && _hud.World.PositionOf(p) is { } feet) Ring(feet, Bad);
            return;
        }
        Frame(_hud.State.Buildings[target.Building]);
    }

    /// <summary>Kritstrecket runt platsen som ska hållas. Det är grönt medan vår tid går, och rött medan någon annans gör det.</summary>
    private void DrawPlace(Rect2 box, byte holder)
    {
        var (from, to) = (box.Position * T, box.End * T);
        var color = new Color(holder == _hud.Me ? Good : holder != GameMap.NoOwner ? Bad : Style.PaperLight, 0.85f);
        foreach (var (a, b) in new[] { (from, new Vector2(to.X, from.Y)), (new Vector2(to.X, from.Y), to), (to, new Vector2(from.X, to.Y)), (new Vector2(from.X, to.Y), from) })
        {
            // Ruta för ruta, så att strecket följer marken över kullarna.
            int pieces = Mathf.Max(1, Mathf.RoundToInt(a.DistanceTo(b) / T));
            for (int i = 0; i < pieces; i++)
                DrawDashedLine(Lay.Point(a.Lerp(b, i / (float)pieces)), Lay.Point(a.Lerp(b, (i + 1) / (float)pieces)), color, Pen(3), T * 0.4f);
        }
    }

    /// <summary>Huset rådgivaren säger att man ska klicka på, inringat som i byggfliken.</summary>
    private void Circle(Building b)
    {
        var middle = new Vector2(b.Origin.X + b.Def.Width / 2f, b.Origin.Y + b.Def.Height / 2f - 0.15f) * T;
        DrawPolyline(Style.PencilRing(Lay.Point(middle), new Vector2(b.Def.Width, b.Def.Height) * T * 0.72f), new Color(Style.Pencil, 0.9f), Pen(3.5f), true);
    }

    /// <summary>Någon håller på att ta vårt hus: en röd ram som blir hel när det är förlorat.</summary>
    private void DrawThreat(Building b)
    {
        if (Alarms.Danger(_hud, b) is not { } danger) return;
        float share = Mathf.Min(1, danger.Ticks / (float)danger.Limit);
        var box = new Rect2(b.Origin.X * T, b.Origin.Y * T, b.Def.Width * T, b.Def.Height * T).Grow(6);
        var corners = OnGround(box);
        var around = new[] { corners[0], corners[1], corners[2], corners[3], corners[0] };
        DrawPolyline(around, new Color(Bad, 0.35f), Pen(3));
        float left = share * (box.Size.X + box.Size.Y) * 2;
        for (int i = 0; i < 4 && left > 0; i++)
        {
            float side = around[i].DistanceTo(around[i + 1]);
            DrawLine(around[i], around[i].MoveToward(around[i + 1], left), Bad, Pen(4.5f));
            left -= side;
        }
    }

    /// <summary>
    /// En liten skylt ovanför flaggan på den grupp av våra som står still av ett skäl: kaffe, mat, skott eller bensin.
    /// Lika stor på skärmen hur man än har zoomat.
    /// </summary>
    private void DrawSigns()
    {
        foreach (var g in _hud.MyGroups)
        {
            if (_hud.Data.Units[g.Unit].Hero || GroupStatus.Of(_hud, g) is not { HasSign: true } status) continue;
            if (_hud.State.People.FirstOrDefault(p => p.Id == g.Members[0]) is not { } leader || _hud.World.PositionOf(leader) is not { } ground) continue;
            var feet = Lay.Point(ground);
            float side = Pen(28);
            var box = new Rect2(feet + new Vector2(-side / 2, -FlagTop - side), side, side);
            var paper = new[] { box.Position + new Vector2(0, side * 0.05f), new Vector2(box.End.X, box.Position.Y), box.End - new Vector2(side * 0.04f, 0), new Vector2(box.Position.X + side * 0.03f, box.End.Y - side * 0.03f) };
            DrawColoredPolygon(paper, Style.PaperLight);
            DrawPolyline(paper.Append(paper[0]).ToArray(), status.What <= GroupStatus.Kind.Hungry ? Bad : Style.Ink, Pen(1.8f), true);
            DrawTextureRect(GD.Load<Texture2D>(status.Icon), box.Grow(-Pen(3.5f)), false);
        }
    }

    /// <summary>En röd ram runt huset: det som ska anfallas eller rivas.</summary>
    private void Frame(Building b) =>
        Outline(new Rect2(b.Origin.X * T, b.Origin.Y * T, b.Def.Width * T, b.Def.Height * T).Grow(-4), Bad, 7);

    /// <summary>Var ordern gavs, eller där ett hus inte fick plats: ett kryss på marken, och en pil när hållet är utpekat.</summary>
    private void DrawOrders()
    {
        foreach (var m in _hud.Tools.Marks)
        {
            float alpha = Mathf.Clamp((float)m.Left * 1.6f, 0, 1);
            var at = Lay.Point(WorldView.TileCenter(m.Tile));
            var color = new Color(m.Attack ? Bad : Style.PaperLight, alpha);
            DrawSetTransform(at, 0, new Vector2(1, 0.6f));
            foreach (var (from, to) in new[] { (new Vector2(-26, -26), new Vector2(26, 26)), (new Vector2(26, -26), new Vector2(-26, 26)) })
            {
                DrawLine(from, to, new Color(Style.Ink, alpha), 16);
                DrawLine(from * 0.94f, to * 0.94f, color, 9);
            }
            DrawSetTransform(Vector2.Zero);
            if (m.Facing >= 0) Arrow(at, m.Facing, alpha);
        }
        if (_hud.Tools.Aim is { } aim) Arrow(Lay.Point(WorldView.TileCenter(WorldView.TileAt(aim.From))), aim.Facing, 1);
    }

    private void Arrow(Vector2 at, int facing, float alpha)
    {
        var (x, y) = Hallonkriget.Sim.Military.Group.Directions[facing];
        var way = new Vector2(x, y).Normalized();
        var side = way.Orthogonal();
        Vector2 a = at + way * 50, b = at + way * 118;
        DrawLine(a, b, new Color(Style.Ink, alpha), 18);
        DrawColoredPolygon(new[] { b + side * 32, at + way * 164, b - side * 32 }, new Color(Style.Ink, alpha));
        DrawLine(a + way * 4, b + way * 4, new Color(Style.PaperLight, alpha), 10);
        DrawColoredPolygon(new[] { b + way * 4 + side * 22, at + way * 153, b + way * 4 - side * 22 }, new Color(Style.PaperLight, alpha));
    }

    private void Mark(TilePoint tile, bool ok)
    {
        var rect = new Rect2(tile.X * T + 6, tile.Y * T + 6, T - 12, T - 12);
        Fill(rect, new Color(ok ? Good : Bad, 0.35f));
        Outline(rect, new Color(ok ? Good : Bad, 0.9f), 4);
    }

    private void DrawPlacing(BuildingDef def, TilePoint origin)
    {
        bool can = _hud.Tools.CanPlace(def, origin);
        // Det huset hämtar syns inom räckvidden: ängen och den steniga marken är annars svåra att skilja från gräset.
        foreach (var p in _hud.Tools.Harvest(def, origin)) Fill(new Rect2(p.X * T, p.Y * T, T, T), new Color(Style.PaperLight, 0.22f));
        var tiles = Building.FieldTiles(def, origin).ToList();
        for (int y = 0; y < def.Height; y++)
        for (int x = 0; x < def.Width; x++)
            tiles.Add(new TilePoint(origin.X + x, origin.Y + y));
        // Bara de rutor som är i vägen blir röda. Är det något annat än en ruta som hindrar är alla röda.
        bool doorFree = def.IsWall || _hud.Tools.IsDoorFree(def, origin);
        // En ruta som är för brant under själva huset är i vägen den också.
        bool InTheWay(TilePoint p) => _hud.Tools.Obstacle(p) is not null
            || (p.X >= origin.X && p.X < origin.X + def.Width && p.Y >= origin.Y && p.Y < origin.Y + def.Height && _hud.Tools.IsTooSteep(def, p));
        bool some = !can && (!doorFree || tiles.Any(InTheWay));
        foreach (var p in tiles) Mark(p, some ? !InTheWay(p) : can);
        if (!doorFree) Mark(Building.EntranceFor(def, origin), false);

        DrawHouse(def, origin, can ? new Color(1, 1, 1, 0.8f) : new Color(1, 0.6f, 0.55f, 0.6f));
        if (def.IsWall) return;

        var door = Lay.Point(WorldView.TileCenter(Building.EntranceFor(def, origin)));
        DrawDoor(door);
        if (def.Gather is { } g) DrawArc(door, g.Radius * T, 0, Mathf.Tau, 96, new Color(Style.Ink, 0.45f), 5);
    }

    /// <summary>En pil in mot dörren: hit ska stigen gå.</summary>
    private void DrawDoor(Vector2 at)
    {
        DrawColoredPolygon(new[] { at + new Vector2(-34, 26), at + new Vector2(0, -34), at + new Vector2(34, 26) }, Style.Ink);
        DrawColoredPolygon(new[] { at + new Vector2(-21, 18), at + new Vector2(0, -20), at + new Vector2(21, 18) }, Style.PaperLight);
    }

    /// <summary>Medan man drar stigar: dörrarna som ingen stig går till.</summary>
    private void DrawLooseDoors()
    {
        var doors = _hud.MyBuildings.Where(b => !b.Def.IsWall && b.Stage != BuildingStage.Demolishing).Select(b => b.Entrance)
            .Concat(_hud.Waiting.Houses.Where(h => !h.Def.IsWall).Select(h => Building.EntranceFor(h.Def, h.Origin)));
        foreach (var door in doors)
            if (_hud.Tools.CanLayPath(door)) DrawDoor(Lay.Point(WorldView.TileCenter(door)));
    }

    /// <summary>Husets bild, genomskinlig. Bredden och underkanten är fotavtryckets.</summary>
    private void DrawHouse(BuildingDef def, TilePoint origin, Color tone)
    {
        if (def.IsWall)
        {
            var s = TerrainArt.Get(def.Id == "staket" ? "staket_bygge" : "mur_bygge");
            DrawTextureRectRegion(s.Texture, new Rect2(Lay.Point(WorldView.TileCenter(origin)) - s.Foot, s.Size), s.Region, tone);
            return;
        }
        string art = Icons.House(def, _hud.Faction) ?? $"res://art/buildings/byggplats_{def.Width}x{def.Height}.png";
        if (!_houses.TryGetValue(art, out var texture)) _houses[art] = texture = ResourceLoader.Exists(art) ? HouseArt.Whole(art) : null;
        if (texture is null) return;
        float width = def.Width * T, height = width * texture.GetHeight() / texture.GetWidth();
        // Som det färdiga huset: foten står på marken i fotavtryckets nedre vänstra hörn.
        var foot = Lay.Point(new Vector2(origin.X, origin.Y + def.Height) * T);
        DrawTextureRect(texture, new Rect2(foot.X, foot.Y - height, width, height), false, tone);
    }
}
