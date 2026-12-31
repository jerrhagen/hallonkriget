using System.Collections.Generic;
using System.Linq;
using Godot;
using Hallonkriget.Game.View;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Campaign;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.Military;

namespace Hallonkriget.Game.Ui;

/// <summary>
/// Det som ritas ovanpå kartan medan man arbetar: huset som ska placeras, stigrutan, rutan som väljer
/// grupper, givna order och det som väntar på att spelet ska gå vidare.
/// </summary>
public sealed partial class MapOverlay : Node2D, IStaysSharp
{
    private const int T = WorldView.Tile;
    private static readonly Color Bad = new(0.62f, 0.18f, 0.12f);

    /// <summary>Flaggstångens topp ovanför fötterna.</summary>
    private const float FlagTop = 84;

    private readonly Hud _hud;
    private readonly HashSet<TilePoint> _planned = new(), _gravel = new();
    private readonly Beneath _beneath;
    private readonly StakedOut _staked;
    private readonly KeptInk _marked;
    private int _seen = -1;

    public MapOverlay(Hud hud)
    {
        _hud = hud;
        Name = "Overlay";
        ZIndex = 50;
        Material = Daylight.Untouched;
        TextureFilter = TextureFilterEnum.LinearWithMipmaps;
        // Stenen i husens grund är en rad som går runt
        TextureRepeat = TextureRepeatEnum.Enabled;
        AddChild(_beneath = new Beneath(this));
        _staked = new StakedOut(this);
        _marked = new KeptInk(this, -1);
    }

    public override void _Notification(int what)
    {
        if (what != NotificationPredelete) return;
        _staked.Free();
        _marked.Free();
    }

    /// <summary>
    /// Det som ska ligga under snörena och kritan längs vägarna. De ligger kvar mellan bildrutorna på en egen yta (StakedOut), och ytorna
    /// ritas i tur och ordning: den här, vägarna och sist det andra.
    /// </summary>
    private sealed partial class Beneath : Node2D
    {
        private readonly MapOverlay _over;

        public Beneath(MapOverlay over) => (_over, ShowBehindParent, UseParentMaterial) = (over, true, true);

        public override void _Draw() => _over.DrawBeneath();
    }

    // Gruppen går och spelet ändras under pekaren, så lagret ritas om varje bildruta när det behövs.
    public override void _Process(double delta)
    {
        _hud.Tools.Fade(delta);
        _hud.PlaceWatch.Age(delta);
        _beneath.QueueRedraw();
        QueueRedraw();
    }

    private void DrawBeneath()
    {
        DrawPlaceSigns();
        foreach (var (def, origin) in _hud.Waiting.Houses)
        {
            // Murarna är många och ligger på ytan med vägarna (StakedOut).
            if (def.IsWall) continue;
            Stake(_ink, def, origin);
            _ink.Show(_beneath);
            DrawHouse(_beneath, def, origin, new Color(1, 1, 1, 0.75f));
        }
    }

    public override void _Draw()
    {
        DrawMarked();
        DrawWaiting();
        foreach (var b in _hud.AdvisedHouses().Concat(_hud.Targets())) Circle(b);
        if (_hud.PlaceInAdvice is { } place) Circle(RingAround(place));
        foreach (var army in _hud.Approaching)
            if (army.House >= 0) Circle(_hud.State.Buildings[army.House]);
        foreach (var b in Alarms.Threatened(_hud)) DrawThreat(b);
        DrawSigns();
        DrawNumbers();
        DrawTrail();
        DrawBox();
        DrawGoals();
        DrawOrders();
        if (!_hud.Tools.Shows)
        {
            // Inget finger är nere, så det finns ingen ruta under det.
            if (_hud.Tools.Current == MapTools.Tool.Path) DrawLooseDoors();
            return;
        }
        var hover = _hud.Tools.Hover;
        switch (_hud.Tools.Current)
        {
            case MapTools.Tool.Path:
                // Rutan där det redan är en stig är inget fel: man drar över den.
                DrawLooseDoors();
                Mark(hover, _hud.Tools.CanLayPath(hover) || _hud.Tools.IsThere(hover));
                break;
            case MapTools.Tool.Gravel:
                // Grus som redan ligger eller är beställt är inget fel, som med stigen.
                Mark(hover, _hud.Tools.CanLayGravel(hover) || _hud.Tools.IsThere(hover));
                break;
            case MapTools.Tool.Demolish:
                if (_hud.Tools.CanRemovePath(hover)) Mark(hover, false);
                else if (_hud.Tools.DemolishAt(hover) is { } old) Frame(old);
                break;
            case MapTools.Tool.Trap:
                Mark(hover, _hud.Tools.CanTrap(hover));
                break;
            case MapTools.Tool.March:
                Mark(hover, true);
                break;
            case MapTools.Tool.Point:
                Ring(WorldView.TileCenter(hover), Style.PaperLight);
                break;
            case MapTools.Tool.Attack:
                Mark(hover, false);
                DrawTarget();
                break;
            case MapTools.Tool.None when _hud.SelectedGroups.Count > 0:
                DrawTarget();
                break;
            // Gärdsgården får börja vid den som redan står där.
            case MapTools.Tool.Build when _hud.Tools.IsThere(hover):
                Mark(hover, true);
                break;
            case MapTools.Tool.Build when _hud.Tools.Placing is { } def:
                DrawPlacing(def, MapTools.OriginFor(def, hover));
                break;
        }
    }

    /// <summary>
    /// En rektangel på marken som den syns: varje hörn lyft för sig, så att den följer backen (Lay). Allt i det här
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
        // Snöret mellan pinnarna är starkare medan man drar stigar.
        FindPlannedPaths();
        FindGravel();
        _staked.Show(new StakedOut.Roads(_plannedTurn, _hud.Tools.Current == MapTools.Tool.Path ? 1 : 0.7f, _hud.Waiting.Paths,
            _gravelTurn, _hud.Tools.Current == MapTools.Tool.Gravel ? 1 : 0.7f, _hud.Waiting.Gravel, _hud.Waiting.RemovedPaths,
            _hud.Waiting.Walls, _hud.Waiting.Razed), _planned, _gravel);
        foreach (var p in _hud.Tools.Regretted) Chalk.Cross(_ink, Lay.Point(WorldView.TileCenter(p)), Chalk.Red);
        _ink.Show(this);
        foreach (var p in _hud.Waiting.Traps)
        {
            var s = TerrainArt.Get("rattfalla_planerad");
            DrawTextureRectRegion(s.Texture, new Rect2(Lay.Point(WorldView.TileCenter(p)) - s.Foot, s.Size), s.Region, new Color(1, 1, 1, 0.55f));
        }
    }

    /// <summary>Finns det en egen stigruta som är utlagd och inte upptrampad?</summary>
    public bool HasPlannedPaths => _planned.Count > 0;

    /// <summary>De egna stigrutorna som är planerade men inte trampade. De letas upp på nytt bara när kartan har ändrats.</summary>
    private void FindPlannedPaths()
    {
        var map = _hud.State.Map;
        if (_seen == map.Version) return;
        _seen = map.Version;
        _found.Clear();
        for (int y = 0; y < map.Height; y++)
        for (int x = 0; x < map.Width; x++)
            if (new TilePoint(x, y) is var p && map.PathAt(p) == PathState.Planned && map.OwnerAt(p) == _hud.Me) _found.Add(p);
        if (Renew(_planned)) _plannedTurn++;
    }

    /// <summary>De egna rutorna som ska grusas.</summary>
    private void FindGravel()
    {
        _found.Clear();
        foreach (var site in _hud.State.GravelSites) if (site.Owner == _hud.Me) _found.Add(site.Tile);
        if (Renew(_gravel)) _gravelTurn++;
    }

    private readonly List<TilePoint> _found = new();
    private int _plannedTurn, _gravelTurn;

    /// <summary>Byter rutorna mot dem som just hittades. Falskt om det är samma, i samma ordning.</summary>
    private bool Renew(HashSet<TilePoint> tiles)
    {
        if (tiles.Count == _found.Count && tiles.SequenceEqual(_found)) return false;
        tiles.Clear();
        foreach (var p in _found) tiles.Add(p);
        return true;
    }

    /// <summary>
    /// Strecket man drar, där det går över något som redan finns: blekare, för där byggs inget. Det nya syns som planerat, så här ritas
    /// bara det gamla och skarven dit. Stigens snöre ligger på marken där stigen redan är trampad, för där står inga pinnar.
    /// </summary>
    private void DrawTrail()
    {
        var tools = _hud.Tools;
        if (tools.Trail.Count == 0) return;
        float alpha = Faint * tools.TrailAlpha;
        if (tools.Current != MapTools.Tool.Path)
        {
            _old.Clear();
            foreach (var (tile, old) in tools.Trail) if (old && !_gravel.Contains(tile)) _old.Add(tile);
            if (tools.Current == MapTools.Tool.Gravel) Kerbs(_old, alpha);
            else Chalk.Around(_ink, _old, new Color(Chalk.White, alpha), 4, dashed: true);
            _ink.Show(this);
            return;
        }
        var waiting = _hud.Waiting.Paths;
        bool IsStaked(TilePoint p) => _planned.Contains(p) || waiting.Contains(p);
        Vector2 End(TilePoint p) => IsStaked(p) ? StakedOut.Peg(p) : Lay.Point(TerrainProps.PegFoot(p));
        _drawn.Clear();
        for (int i = 1; i < tools.Trail.Count; i++)
        {
            var (a, b) = (tools.Trail[i - 1].Tile, tools.Trail[i].Tile);
            if (Mathf.Abs(a.X - b.X) + Mathf.Abs(a.Y - b.Y) != 1 || (IsStaked(a) && IsStaked(b))) continue;
            if (_drawn.Add((a, b)) && _drawn.Add((b, a))) Chalk.String(_ink, End(a), End(b), alpha);
        }
        _ink.Show(this);
    }

    /// <summary>Så blekt är strecket där det redan finns en stig, grus eller en gärdsgård.</summary>
    private const float Faint = 0.7f;

    /// <summary>Det som blir långt med vägen ritas i ett svep, så att antalet ting är detsamma för tio rutor och för tusen (StakedOut).</summary>
    private readonly InkBatch _ink = new();
    private readonly HashSet<TilePoint> _old = new();
    private readonly HashSet<(TilePoint, TilePoint)> _drawn = new();

    /// <summary>Var gruset ska ligga: krita längs vägens båda kanter.</summary>
    private void Kerbs(IReadOnlyCollection<TilePoint> tiles, float alpha)
    {
        if (tiles.Count > 0) Chalk.Around(_ink, tiles, StakedOut.KerbColor(alpha), 4, dashed: true);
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

    private readonly List<(Rect2 Tiles, Color Color)> _places = new(), _placesNow = new();
    private (Vector2 Middle, float Far)? _ring;
    private float _placeWidth;

    /// <summary>
    /// Så långt huset ser, och kritstrecket runt platserna som ska hållas. Det är grönt medan vår tid går, och rött medan någon annans gör det.
    /// Strecket runt snåret är framme så fort en grupp är vald och ändras nästan aldrig, så det ligger kvar tills det gör det.
    /// </summary>
    private void DrawMarked()
    {
        _placesNow.Clear();
        if (_hud.ShowsPlacesToHold)
            foreach (var (tiles, holder) in _hud.PlacesToHold())
                _placesNow.Add((tiles, new Color(_hud.IsOurSide(holder) ? Chalk.Green : holder != GameMap.NoOwner ? Chalk.Red : Chalk.White, 0.9f)));
        var ring = _hud.LookoutRing;
        float width = Mathf.Max(5, Pen(3));
        if (ring == _ring && width == _placeWidth && _places.SequenceEqual(_placesNow)) return;
        (_ring, _placeWidth) = (ring, width);
        _places.Clear();
        _places.AddRange(_placesNow);
        _marked.Clear();
        if (ring is { } sight) Chalk.Circle(_marked.Ink, sight.Middle * T, sight.Far * T, new Color(Chalk.White, 0.7f));
        foreach (var (tiles, color) in _places) DrawPlace(tiles, color, width);
        _marked.Leave();
    }

    private void DrawPlace(Rect2 box, Color color, float width)
    {
        var (from, to) = (box.Position * T, box.End * T);
        foreach (var (a, b) in new[] { (from, new Vector2(to.X, from.Y)), (new Vector2(to.X, from.Y), to), (to, new Vector2(from.X, to.Y)), (new Vector2(from.X, to.Y), from) })
        {
            // Ruta för ruta, så att strecket följer marken över kullarna.
            int pieces = Mathf.Max(1, Mathf.RoundToInt(a.DistanceTo(b) / T));
            for (int i = 0; i < pieces; i++)
            {
                var (one, next) = (Lay.Point(a.Lerp(b, i / (float)pieces)), Lay.Point(a.Lerp(b, (i + 1) / (float)pieces)));
                // På långt håll syns inte kritans korn. Då är varannan ruta ett streck.
                if (_hud.Camera.Zoom.X > Overview.Usual - 0.001f) Chalk.Line(_marked.Ink, one, next, color, width, dashed: true);
                else if (i % 2 == 0) _marked.Ink.Line(one, next, color, Pen(2.2f));
            }
        }
    }

    /// <summary>Huset rådgivaren säger att man ska klicka på, inringat som i byggfliken.</summary>
    private void Circle(Building b) => Circle(RingAround(b));

    private void Circle((Vector2 Middle, Vector2 Reach) ring) =>
        DrawPolyline(Style.PencilRing(ring.Middle, ring.Reach), new Color(Style.Pencil, 0.9f), Pen(3.5f), true);

    /// <summary>Rödpennans ring runt ett hus, i bild: mitten och hur långt den når.</summary>
    public static (Vector2 Middle, Vector2 Reach) RingAround(Building b) =>
        (Lay.Point(new Vector2(b.Origin.X + b.Def.Width / 2f, b.Origin.Y + b.Def.Height / 2f - 0.15f) * T), new Vector2(b.Def.Width, b.Def.Height) * T * 0.72f);

    /// <summary>Någon håller på att ta vårt hus: en röd ram som blir hel när det är förlorat.</summary>
    private void DrawThreat(Building b)
    {
        if (Alarms.Danger(_hud, b) is not { } danger) return;
        float share = Mathf.Min(1, danger.Ticks / (float)danger.Limit);
        var box = new Rect2(b.Origin.X * T, b.Origin.Y * T, b.Def.Width * T, b.Def.Height * T).Grow(6);
        // Ruta för ruta, så att ramen följer marken i en backe
        var around = new List<Vector2>();
        void Side(Vector2 from, Vector2 to, int tiles)
        {
            for (int i = 0; i < tiles; i++) around.Add(Lay.Point(from.Lerp(to, i / (float)tiles)));
        }
        var (left, right) = (new Vector2(box.Position.X, box.End.Y), new Vector2(box.End.X, box.Position.Y));
        Side(box.Position, right, b.Def.Width);
        Side(right, box.End, b.Def.Height);
        Side(box.End, left, b.Def.Width);
        Side(left, box.Position, b.Def.Height);
        around.Add(around[0]);
        DrawPolyline(around.ToArray(), new Color(Bad, 0.35f), Pen(3));
        float whole = 0;
        for (int i = 0; i + 1 < around.Count; i++) whole += around[i].DistanceTo(around[i + 1]);
        float rest = share * whole;
        for (int i = 0; i + 1 < around.Count && rest > 0; i++)
        {
            DrawLine(around[i], around[i].MoveToward(around[i + 1], rest), Bad, Pen(4.5f));
            rest -= around[i].DistanceTo(around[i + 1]);
        }
    }

    /// <summary>
    /// En liten skylt ovanför flaggan på den grupp av våra som står still av ett skäl: kaffe, mat, skott eller bensin.
    /// Lika stor på skärmen hur man än har zoomat.
    /// </summary>
    private void DrawSigns()
    {
        // På långt håll står det på gruppens tecken i stället (GroupTokens), siffran också.
        if (_hud.Tokens.Rules) return;
        foreach (var g in _hud.MyGroups)
        {
            if (_hud.Data.Units[g.Unit].Hero || GroupStatus.Of(_hud, g) is not { HasSign: true } status) continue;
            if (_hud.State.People.FirstOrDefault(p => p.Id == g.Members[0]) is not { } leader || _hud.World.PositionOf(leader) is not { } ground) continue;
            var feet = Lay.Point(ground);
            float side = Pen(28);
            var box = new Rect2(feet + new Vector2(-side / 2, -FlagTop - side), side, side);
            Icons.Note(this, box, status.What <= GroupStatus.Kind.Hungry || status.GivesUp ? Bad : Style.Ink, Pen(1.8f));
            DrawTextureRect(Pictures.Get(status.Icon), box.Grow(-Pen(3.5f)), false);
        }
    }

    /// <summary>Siffran som väljer gruppen (GroupKeys), ovanför flaggan eller bredvid skylten där. Lika stor på skärmen hur man än har zoomat.</summary>
    private void DrawNumbers()
    {
        if (_hud.Tokens.Rules) return;
        foreach (var g in _hud.MyGroups)
        {
            if (_hud.Keys.NumbersOf(g.Id).Replace('\n', ' ') is not { Length: > 0 } text) continue;
            if (_hud.State.People.FirstOrDefault(p => p.Id == g.Members[0]) is not { } leader || _hud.World.PositionOf(leader) is not { } ground) continue;
            bool sign = !_hud.Data.Units[g.Unit].Hero && GroupStatus.Of(_hud, g).HasSign;
            var font = Style.FontOf("");
            const int size = Style.TextSize;
            float width = font.GetStringSize(text, HorizontalAlignment.Left, -1, size).X;
            DrawSetTransform(Lay.Point(ground) - new Vector2(0, FlagTop), 0, Vector2.One * Pen(1));
            var at = sign ? new Vector2(-18 - width, -8) : new Vector2(-width / 2, -3);
            DrawStringOutline(font, at, text, HorizontalAlignment.Left, -1, size, 7, Style.PaperLight);
            DrawString(font, at, text, HorizontalAlignment.Left, -1, size, Style.Red);
            DrawSetTransform(Vector2.Zero);
        }
    }

    /// <summary>Röd krita runt huset: det som ska anfallas eller rivas.</summary>
    private void Frame(Building b) => Chalk.Around(this, Footprint(b.Def, b.Origin), Chalk.Red, 8);

    public static HashSet<TilePoint> Footprint(BuildingDef def, TilePoint origin)
    {
        var tiles = new HashSet<TilePoint>();
        for (int y = 0; y < def.Height; y++)
        for (int x = 0; x < def.Width; x++) tiles.Add(new TilePoint(origin.X + x, origin.Y + y));
        return tiles;
    }

    /// <summary>Var ordern gavs, eller där ett hus inte fick plats: ett kryss på marken, och en pil när hållet är utpekat.</summary>
    private void DrawOrders()
    {
        foreach (var m in _hud.Tools.Marks)
        {
            float alpha = Mathf.Clamp((float)m.Left * 1.6f, 0, 1);
            var at = Lay.Point(WorldView.TileCenter(m.Tile));
            Cross(at, new Color(m.Attack ? Bad : Style.PaperLight, alpha), MarkSize);
            if (m.Facing >= 0) Arrow(at, m.Facing, alpha);
        }
        if (_hud.Tools.Aim is { } aim) Arrow(Lay.Point(WorldView.TileCenter(WorldView.TileAt(aim.From))), aim.Facing, 1);
    }

    /// <summary>
    /// Vart de valda grupperna är på väg, så länge de går: ett mindre kryss där var och en ska ställa sig, och ett rött hos den
    /// de anfaller. Krysset efter klicket är borta på en sekund och säger bara var man klickade. Den som är låst i närstrid går ingenstans och
    /// har inget kryss förrän någon kommer loss, och är det bara en del av gruppen är krysset öppet i mitten (Locks).
    /// </summary>
    private void DrawGoals()
    {
        foreach (int id in _hud.SelectedGroups)
        {
            var g = _hud.State.Groups[id];
            if (g.IsEmpty) continue;
            if (_hud.Waiting.GoesTo(g) is { } to)
            {
                var locks = _hud.Locks.Of(g);
                // Det öppna krysset har bara armarnas ändar och är större, så att det syns lika bra på långt håll.
                if (!locks.IsStuck) Cross(Lay.Point(WorldView.TileCenter(to)), new Color(Style.PaperLight, 0.85f), MarkSize * (locks.IsAny ? 1.1f : 0.7f), open: locks.IsAny);
            }
            else if (Attacked(g) is { } foe) Cross(Lay.Point(foe), new Color(Bad, 0.85f), MarkSize * 0.7f);
        }
    }

    /// <summary>Fötterna hos den som går främst i gruppen som anfalls, eller husets dörr. Null när gruppen inte anfaller, eller när ingen ser fienden.</summary>
    private Vector2? Attacked(Group g)
    {
        // Medan en ny order väntar på sitt tick pekar Target på den förra.
        if (g.Target < 0 || _hud.Waiting.Order(g) != g.Order) return null;
        if (g.Order == GroupOrder.AttackBuilding) return WorldView.TileCenter(_hud.State.Buildings[g.Target].Entrance);
        if (g.Order != GroupOrder.AttackGroup || _hud.State.Groups[g.Target] is not { IsEmpty: false } foe || !_hud.Eyes.Sees(foe)) return null;
        return _hud.World.PositionOf(foe.Members[0]);
    }

    /// <summary>Kryssen och pilarna är aldrig mindre på skärmen än i den närhet en match börjar i. Långt ifrån var de några få punkter.</summary>
    private float MarkSize => Mathf.Max(1, 0.5f / _hud.Camera.Zoom.X);

    private void Cross(Vector2 at, Color color, float size, bool open = false)
    {
        DrawSetTransform(at, 0, new Vector2(size, size * 0.6f));
        foreach (var (from, to) in new[] { (new Vector2(-26, -26), new Vector2(26, 26)), (new Vector2(26, -26), new Vector2(-26, 26)) })
        {
            if (open)
            {
                // Bara armarnas yttersta bitar: mitten är tom.
                foreach (var end in new[] { from, to })
                {
                    DrawLine(end * 0.4f, end, new Color(Style.Ink, color.A), 16);
                    DrawLine(end * 0.47f, end * 0.94f, color, 9);
                }
                continue;
            }
            DrawLine(from, to, new Color(Style.Ink, color.A), 16);
            DrawLine(from * 0.94f, to * 0.94f, color, 9);
        }
        DrawSetTransform(Vector2.Zero);
    }

    private void Arrow(Vector2 place, int facing, float alpha)
    {
        var (x, y) = Group.Directions[facing];
        var way = new Vector2(x, y).Normalized();
        var side = way.Orthogonal();
        DrawSetTransform(place, 0, Vector2.One * MarkSize);
        Vector2 a = way * 50, b = way * 118;
        DrawLine(a, b, new Color(Style.Ink, alpha), 18);
        DrawColoredPolygon(new[] { b + side * 32, way * 164, b - side * 32 }, new Color(Style.Ink, alpha));
        DrawLine(a + way * 4, b + way * 4, new Color(Style.PaperLight, alpha), 10);
        DrawColoredPolygon(new[] { b + way * 4 + side * 22, way * 153, b + way * 4 - side * 22 }, new Color(Style.PaperLight, alpha));
        DrawSetTransform(Vector2.Zero);
    }

    /// <summary>Rutan under pekaren: ett kritstreck runt den, eller ett rött kryss där det inte går.</summary>
    private void Mark(TilePoint tile, bool ok)
    {
        if (ok) Chalk.Around(this, new HashSet<TilePoint> { tile }, Chalk.White, 5);
        else Chalk.Cross(this, Lay.Point(WorldView.TileCenter(tile)), Chalk.Red);
    }

    /// <summary>Husets tomt stakas ut med krita, och åkern bredvid med streckad.</summary>
    public static void Stake(InkBatch on, BuildingDef def, TilePoint origin)
    {
        Chalk.Around(on, Footprint(def, origin), Chalk.White, 5);
        var field = Building.FieldTiles(def, origin).ToHashSet();
        if (field.Count > 0) Chalk.Around(on, field, Chalk.White, 4, dashed: true);
    }

    private void DrawPlacing(BuildingDef def, TilePoint origin)
    {
        bool can = _hud.Tools.CanPlace(def, origin);
        // Det huset hämtar ringas in: ängen och den steniga marken är annars svåra att skilja från gräset.
        // Det gör också ängen när ett annat hus står på den: kanten säger var det går att bygga i stället.
        var harvest = _hud.Tools.Harvest(def, origin).ToHashSet();
        Chalk.Around(this, harvest, new Color(Chalk.White, 0.8f), 4, dashed: true);
        if (!can && harvest.Count == 0) Chalk.Around(this, _hud.Tools.MeadowUnder(def, origin), new Color(Chalk.White, 0.8f), 4, dashed: true);
        Stake(_ink, def, origin);
        _ink.Show(this);
        DrawHouse(this, def, origin, can ? new Color(1, 1, 1, 0.8f) : new Color(1, 0.72f, 0.66f, 0.55f));

        // Ett kryss på varje ruta som är i vägen. Är det något annat än en ruta som hindrar står det ett stort kryss över huset.
        bool doorFree = def.IsWall || _hud.Tools.IsDoorFree(def, origin);
        if (!can)
        {
            // En ruta under huset som lutar för mycket är i vägen den också.
            var blocked = Footprint(def, origin).Where(p => _hud.Tools.Obstacle(p) is not null || _hud.Tools.IsTooSteep(def, p))
                .Concat(Building.FieldTiles(def, origin).Where(p => _hud.Tools.Obstacle(p) is not null)).ToList();
            foreach (var p in blocked) Chalk.Cross(this, Lay.Point(WorldView.TileCenter(p)), Chalk.Red);
            if (!doorFree) Chalk.Cross(this, Lay.Point(WorldView.TileCenter(Building.EntranceFor(def, origin))), Chalk.Red);
            else if (blocked.Count == 0) Chalk.Cross(this, Lay.Point(new Vector2(origin.X + def.Width / 2f, origin.Y + def.Height / 2f) * T), Chalk.Red, 44 * def.Width);
        }
        if (def.IsWall) return;

        var door = WorldView.TileCenter(Building.EntranceFor(def, origin));
        if (doorFree) DrawDoor(Lay.Point(door));
        if (def.Gather is { } g) Chalk.Circle(this, door, g.Radius * T, new Color(Chalk.White, 0.7f));
    }

    /// <summary>En pil i krita in mot dörren: hit ska stigen gå.</summary>
    private void DrawDoor(Vector2 at)
    {
        Chalk.Line(this, at + new Vector2(1, 44), at + new Vector2(0, -34), Chalk.White, 7);
        Chalk.Line(this, at + new Vector2(-25, -6), at + new Vector2(0, -36), Chalk.White, 7);
        Chalk.Line(this, at + new Vector2(0, -36), at + new Vector2(26, -4), Chalk.White, 7);
    }

    /// <summary>Medan man drar stigar: dörrarna som ingen stig går till.</summary>
    private void DrawLooseDoors()
    {
        var doors = _hud.MyBuildings.Where(b => !b.Def.IsWall && b.Stage != BuildingStage.Demolishing).Select(b => b.Entrance)
            .Concat(_hud.Waiting.Houses.Where(h => !h.Def.IsWall).Select(h => Building.EntranceFor(h.Def, h.Origin)));
        foreach (var door in doors)
            if (_hud.Tools.CanLayPath(door)) DrawDoor(Lay.Point(WorldView.TileCenter(door)));
    }

    private readonly Dictionary<(int Def, TilePoint Origin), HouseGhost> _ghosts = new();

    /// <summary>De senaste husen som visats ligger kvar: det som väntar i paus, och det man håller i.</summary>
    private HouseGhost GhostOf(BuildingDef def, TilePoint origin, HouseArt art)
    {
        if (_ghosts.TryGetValue((def.Index, origin), out var known)) return known;
        if (_ghosts.Count > _hud.Waiting.Houses.Count() + 8) _ghosts.Clear();
        return _ghosts[(def.Index, origin)] = new HouseGhost(art, origin.CornerOf(def.Height));
    }

    /// <summary>Huset, genomskinligt, på sin grund som det kommer att stå.</summary>
    private void DrawHouse(CanvasItem on, BuildingDef def, TilePoint origin, Color tone)
    {
        if (def.IsWall)
        {
            var s = StakedOut.WallLook(def);
            on.DrawTextureRectRegion(s.Texture, StakedOut.WallPlace(s, origin), s.Region, tone);
            return;
        }
        if (HouseArt.Find(def.Id, _hud.Faction == Sim.Faction.Torpet ? "torpet" : "storgarden", def.Width) is { } art) GhostOf(def, origin, art).Draw(on, tone);
        else if (HouseArt.Site(def.Width) is { } site) on.DrawTextureRect(site, new Rect2(Lay.Point(origin.CornerOf(def.Height)) - new Vector2(0, def.Height * T), new Vector2(def.Width, def.Height) * T), false, tone);
    }
}
