using System.Linq;
using Godot;
using Hallonkriget.Game.View;

namespace Hallonkriget.Game.Ui;

/// <summary>
/// Gränssnittet på en telefon (Phone.cs). Kartan har hela skärmen. Till vänster, vid tummen, ligger fem knappar: kartan och de fyra
/// flikarna. En flik drar ut lådan, som är samma panel som på en dator men i skärmens hela höjd, och samma knapp skjuter in den. Ett hus
/// eller en person man trycker på öppnar den också. Den stängs av ett tryck på tom mark, av kryssen och när man tar ett verktyg i handen.
/// Väljer man ett hus i byggfliken ligger den kvar med rutan om huset tills man rör vid kartan (TouchMap).
/// Den som väljer en grupp får sina order vid högra tummen (HandBar), så då ligger lådan kvar som den var.
///
/// Kartknappen lägger minikartan stor över allt. Ett tryck på den tittar dit, att hålla kvar är en order, och sedan går den undan.
///
/// På en dator och på en platta görs ingenting av det här: lådan är alltid öppen, och MapLeft är panelens bredd.
/// </summary>
public partial class Hud
{
    private const float RailKey = 62, RailEdge = 5, SheetEdge = 4;

    /// <summary>Lådan är så mycket bredare än panelen att sidorna får plats bredvid strecket som visar var man är i listan.</summary>
    private static readonly float DrawerWidth = PanelWidth + ControlExtensions.BarWidth + 3;

    /// <summary>
    /// Där kartan börjar, från skärmens vänstra kant: bredvid panelen, och på en telefon bredvid flikarna när lådan är inskjuten. Det som
    /// ligger över kartan och kameran räknar med den.
    /// </summary>
    public static float MapLeft { get; private set; } = PanelWidth;

    /// <summary>Syns panelen? Alltid, utom på en telefon.</summary>
    public bool DrawerOpen { get; private set; } = !Phone.IsOn;

    /// <summary>Ligger minikartan över allt på telefonen?</summary>
    public bool MapOpen => _mapSheet is { Visible: true };

    private Control _panel = null!;
    private VBoxContainer? _rail;
    private IconButton? _mapButton;
    private Control? _mapSheet;

    /// <summary>Lägger upp telefonens delar. tabs är spalten med flikarna, och kartan får sin knapp överst i den.</summary>
    private void BuildPhone(Control root, VBoxContainer tabs)
    {
        _rail = tabs;
        _rail.AddThemeConstantOverride("separation", 8);
        (_rail.AnchorTop, _rail.AnchorBottom, _rail.GrowVertical) = (0.5f, 0.5f, Control.GrowDirection.Both);
        _mapButton = IconButton.WithPicture(new MapIcon(), RailKey, Style.BigButton);
        _mapButton.Caption = "Karta";
        _mapButton.OnPress(() => ShowMap(!MapOpen));
        _rail.AddChild(_mapButton);
        root.AddChild(_rail);

        _mapSheet = new Control { Name = "Kartbladet", Visible = false, MouseFilter = Control.MouseFilterEnum.Stop };
        _mapSheet.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        // Bredvid bladet stänger, som bredvid menyn.
        _mapSheet.GuiInput += e => { if (e is InputEventMouseButton { Pressed: true }) ShowMap(false); };
        _mapSheet.AddChild(_minimap);
        _minimap.Done += () => ShowMap(false);
        _overMap.VisibilityChanged += () => { if (!_overMap.Visible) ShowMap(false); };
        // Medan rutan om ett hus står framme är lådan kvar, så att man kan titta på nästa. Kartan skjuter in den.
        Tools.Changed += () => { if (Tools.Current != MapTools.Tool.None && !Card.IsKept) SetDrawer(false); };
    }

    /// <summary>En flik: ett tryck visar den. På en telefon drar det ut lådan, och ett tryck till skjuter in den.</summary>
    private void PressTab(Tab tab)
    {
        if (!Phone.IsOn)
        {
            // Fliken visar alltid varorna. Bladet om husen som står still är kvar bara för den som kom till ett hus därifrån och stänger det.
            ((StockPage)_pages[Tab.Stock]).CloseSheet();
            ShowTab(tab);
            return;
        }
        ShowMap(false);
        bool same = tab == Current && SelectedBuilding < 0 && SelectedPerson is null;
        // Står fliken redan framme i lådan rullas inte listan upp till toppen igen.
        if (!same) ShowTab(tab);
        SetDrawer(!same || !DrawerOpen);
    }

    /// <summary>Visar fliken med lådan utdragen, för tangenterna och kommandoraden.</summary>
    public void OpenTab(Tab tab)
    {
        ShowTab(tab);
        SetDrawer(true);
    }

    /// <summary>Drar ut lådan med arméfliken för dem som är valda: porträttet vid tummen, eller ett dubbeltryck på en grupp.</summary>
    public void ShowChosen()
    {
        DoneTicking();
        if (_selectedGroups.Count == 0) return;
        SetDrawer(true);
        Uncover(WorldView.TileCenter(State.GroupCenter(State.Groups[_selectedGroups[^1]])), WorldView.Tile);
    }

    /// <summary>
    /// Ett finger tar i kartan, eller huset ställs ut: då är den färdig med rutan om huset i byggfliken, och på en telefon med lådan.
    /// Trycket gör ändå det som det ska på kartan.
    /// </summary>
    public void TouchMap()
    {
        // Porträttet och lappen uppe till höger kan ha lagt undan rutan redan, och lådan är kvar.
        if (!Card.IsKept && !Tools.HasHouse) return;
        Card.PutAway();
        SetDrawer(false);
    }

    /// <summary>Rutan med varor till en lagkamrat är framme, och på en telefon räcker den ner till kanten där rådgivaren sitter.</summary>
    public bool GiftCoversCorner => Phone.IsOn && _gift.Visible;

    /// <summary>Når den utfällda lappen uppe till höger ner till rådet, med tassen ovanför? Med fyra gårdar och ett långt råd gör den det, och då väntar rådet.</summary>
    public bool CornerNoteReaches(Rect2? advice) => Phone.IsOn && advice is { } bubble && CornerNote?.Intersects(bubble.GrowSide(Side.Top, 40)) == true;

    internal void SetDrawer(bool open)
    {
        if (!Phone.IsOn || open == DrawerOpen) return;
        DrawerOpen = open;
        if (open) _gift.Close();
        MarkTabs();
        PlacePhone();
        RefreshSoon();
    }

    /// <summary>Så långt är det kvar innan det valda syns bredvid lådan, i kartans enheter.</summary>
    private float _aside;

    /// <summary>Håller kartan den valda fri från lådan? Tills spelaren själv flyttar den.</summary>
    private bool _keepsClear;

    /// <summary>
    /// Lådan drogs ut för det man tryckte på, och låg det till vänster hamnade det under den. Då glider kartan åt sidan tills det syns.
    /// Går den man har valt åt lådans håll glider den vidare. Det som är utanför bild får vara det.
    /// </summary>
    private void Uncover(Vector2 ground, float half)
    {
        if (!Phone.IsOn) return;
        _keepsClear = true;
        var at = OnScreen(ground);
        float zoom = Camera.Zoom.X, left = at.X - half * zoom;
        _aside = new Rect2(Vector2.Zero, ScreenSize).HasPoint(at) ? Mathf.Max(0, MapLeft + 12 - left) / zoom : 0;
    }

    private void SlideAside(float delta)
    {
        if (_keepsClear && DrawerOpen && Followed is null && SelectedPerson is { } p && World.PositionOf(p) is { } at) Uncover(at, WorldView.Tile / 2f);
        if (_aside <= 0) return;
        float step = _aside < 0.1f ? _aside : _aside * (1 - Mathf.Exp(-9 * delta));
        Camera.Position -= new Vector2(step, 0);
        _aside -= step;
    }

    /// <summary>Den som tar i kartan bestämmer själv var den ska vara.</summary>
    public void LetMapBe() => (_aside, _keepsClear) = (0, false);

    /// <summary>Lägger minikartan över spelet, så stor den får plats, eller tar bort den.</summary>
    private void ShowMap(bool open)
    {
        if (_mapSheet is null || open == MapOpen) return;
        if (open)
        {
            SetDrawer(false);
            Card.PutAway();
            var room = ScreenSize - new Vector2(MapLeft + Phone.Right, 0) - Vector2.One * SheetEdge * 2;
            float scale = Mathf.Min(room.X / _minimap.Size.X, room.Y / _minimap.Size.Y);
            _minimap.Scale = Vector2.One * scale;
            _minimap.Position = (new Vector2(MapLeft, 0) + Vector2.One * SheetEdge + (room - _minimap.Size * scale) / 2).Round();
        }
        _mapSheet.Visible = open;
        _mapButton!.SetChosen(open);
        RefreshSoon();
    }

    /// <summary>Lådan, raden överst och det som ligger vid kartans vänstra kant, när lådan eller telefonens kanter har flyttat sig.</summary>
    private void PlacePhone()
    {
        float rail = Phone.Left + RailEdge;
        (_rail!.OffsetLeft, _rail.OffsetRight) = (rail, rail + RailKey);
        float drawer = rail + RailKey + RailEdge;
        (_panel.OffsetLeft, _panel.OffsetRight) = (drawer, drawer + DrawerWidth);
        MapLeft = DrawerOpen ? drawer + DrawerWidth : drawer;
        _overMap.OffsetRight = -Phone.Right;
        _bar.Position = new Vector2(MapLeft, 0);
        _pause.Place();
        _chat.Place();
        _news.Place();
        _narrator.Place();
        _overMap.GetChildren().OfType<ReplayBar>().FirstOrDefault()?.Place();
    }

    /// <summary>I varje bildruta: menyn och slutet har skärmen för sig själva, och telefonen kan ha vänts.</summary>
    private void KeepPhone()
    {
        if (_rail is null) return;
        if (Phone.Measure(GetViewport())) PlacePhone();
        _rail.Visible = !Blocked;
        _panel.Visible = DrawerOpen && !Blocked;
    }

    /// <summary>
    /// Kartknappen är inringad när det händer något bråttom som inte syns på skärmen, eller när rådet handlar om en plats som inte gör det.
    /// På en dator säger minikartan det.
    /// </summary>
    private void CircleMap()
    {
        if (_mapButton is null) return;
        _mapButton.Circled = !MapOpen && (Alarms.Places(this).Any(p => !Sees(View.WorldView.TileCenter(p))) || Marks?.Places.Any() == true ||
            PlaceInAdvice is { } place && !Sees(View.WorldView.TileCenter(place.Tile)));
    }

    /// <summary>En vikt skifteskarta med gränsen, en egen nål och ett av grannens kryss, som på minikartan.</summary>
    private sealed partial class MapIcon : Control
    {
        private readonly InkBatch _ink = new();

        public MapIcon()
        {
            CustomMinimumSize = Size = new Vector2(38, 34);
            MouseFilter = MouseFilterEnum.Ignore;
        }

        public override void _Draw()
        {
            const float fold = 38f / 3, bend = 3.5f;
            // Tre veck: vartannat lutar in och ligger i skugga.
            for (int i = 0; i < 3; i++)
            {
                float left = i % 2 == 0 ? 2 : 2 + bend, right = i % 2 == 0 ? 2 + bend : 2;
                var part = new Vector2[] { new(i * fold, left), new((i + 1) * fold, right), new((i + 1) * fold, right + 27), new(i * fold, left + 27) };
                DrawColoredPolygon(part, i % 2 == 0 ? new Color("e9dab2") : new Color("d6c391"));
                DrawPolyline(part.Append(part[0]).ToArray(), Style.Ink, 1.3f, true);
            }
            for (int i = 0; i < 4; i++) DrawLine(new Vector2(20 - i * 0.6f, 7 + i * 6), new Vector2(19.7f - i * 0.6f, 10 + i * 6), Style.Red, 1.6f, true);
            MapSheet.Pin(_ink, new Vector2(8.5f, 19), Minimap.Own, 3);
            MapSheet.Cross(_ink, new Vector2(30, 13), Style.Ink, 2.6f);
            _ink.Show(this);
        }
    }
}
