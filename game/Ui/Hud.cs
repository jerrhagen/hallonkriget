using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Hallonkriget.Game.Net;
using Hallonkriget.Game.View;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Military;

namespace Hallonkriget.Game.Ui;

/// <summary>
/// Gränssnittet: sätter ihop delarna och håller reda på vad som är valt. Panelen till vänster har
/// minikartan överst och under den fyra flikar; ett valt hus ersätter flikens innehåll. Delarna:
///
///     Minimap, TopBar, GameMenu, Narrator, Card     de fasta delarna och rutan med förklaringar
///     BuildPage, StockPage, PeoplePage, ArmyPage    flikarna
///     BuildingPage                                  ett valt hus
///     MapTools, MapOverlay                          det man gör på kartan
///     Style, Icons, Widgets, Catalog                utseende, ikoner, byggstenar, namn och ordning
///
/// Gränssnittet läser bara tillståndet. Allt spelaren gör blir kommandon genom Submit.
/// </summary>
public partial class Hud : CanvasLayer
{
    public enum Tab { Build, Stock, People, Army }

    /// <summary>Panelens bredd i enheter (fönstret är 720 enheter högt).</summary>
    public const float PanelWidth = 288;

    /// <summary>Bredden inuti panelens ram.</summary>
    public const float InnerWidth = 252;

    private const float MapHeight = 176;
    private const double RefreshSeconds = 0.2;

    private readonly Dictionary<Tab, IconButton> _tabButtons = new();
    private readonly Dictionary<Tab, Page> _pages = new();
    private BuildingPage _buildingPage = null!;
    private ScrollContainer _scroll = null!;
    private Minimap _minimap = null!;
    private TopBar _bar = null!;
    private GameMenu _menu = null!;
    private Narrator _narrator = null!;
    private MapOverlay? _overlay;
    private EndScene? _end;
    private double _refresh;

    public LocalMatch Match { get; private set; } = null!;
    public WorldView World { get; private set; } = null!;
    public Camera2D Camera { get; private set; } = null!;
    public MapTools Tools { get; }
    public Card Card { get; }

    public GameState State => Match.State;
    public GameData Data => Match.Data;
    public byte Me => Match.LocalPlayer;
    public Player Player => State.Players[Me];
    public Faction Faction => Player.Faction;

    public Tab Current { get; private set; }
    public int SelectedBuilding { get; private set; } = -1;
    public int SelectedGroup { get; private set; } = -1;

    /// <summary>Spara och ladda; sätts av scenen.</summary>
    public Action? SaveRequested, LoadRequested;

    public Hud()
    {
        Layer = 5;
        Tools = new MapTools(this);
        Tools.Changed += RefreshSoon;
        Card = new Card(this);
    }

    /// <summary>Kopplar gränssnittet till en match. Görs om när ett sparat spel laddas.</summary>
    public void Attach(LocalMatch match, WorldView world, Camera2D camera)
    {
        (Match, World, Camera) = (match, world, camera);
        SelectedBuilding = SelectedGroup = -1;
        Tools.Use(MapTools.Tool.None);
        _end?.QueueFree();
        _end = null;
        if (_overlay is not null && IsInstanceValid(_overlay)) _overlay.QueueFree();
        _overlay = new MapOverlay(this);
        World.AddChild(_overlay);
        if (_minimap is null) BuildLayout();
        _minimap!.Attach();
        _narrator.Attach();
        foreach (var page in _pages.Values) page.Reset();
        _buildingPage.Reset();
        ShowTab(Current);
    }

    private void BuildLayout()
    {
        var root = new Control { Name = "Rot", Theme = Style.Build(), MouseFilter = Control.MouseFilterEnum.Ignore };
        root.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        AddChild(root);

        _minimap = new Minimap(this) { Name = "Minikarta", Size = new Vector2(PanelWidth, MapHeight) };
        root.AddChild(_minimap);

        var panel = new PanelContainer { Name = "Panel", OffsetTop = MapHeight - 4, OffsetRight = PanelWidth, AnchorBottom = 1 };
        root.AddChild(panel);
        var column = new VBoxContainer();
        column.AddThemeConstantOverride("separation", 8);
        panel.AddChild(column);

        var tabs = new HBoxContainer();
        tabs.AddThemeConstantOverride("separation", -1);
        column.AddChild(tabs);
        AddTab(tabs, Tab.Build, "bygg", "Bygg", "F1", new BuildPage(this));
        AddTab(tabs, Tab.Stock, "forrad", "Förråd", "F2", new StockPage(this));
        AddTab(tabs, Tab.People, "folk", "Folk", "F3", new PeoplePage(this));
        AddTab(tabs, Tab.Army, "arme", "Armé", "F4", new ArmyPage(this));

        _scroll = new ScrollContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        _scroll.GetVScrollBar().CustomMinimumSize = new Vector2(14, 0);
        column.AddChild(_scroll);
        var stack = new VBoxContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill }.Fill();
        _scroll.AddChild(stack);
        _buildingPage = new BuildingPage(this) { Visible = false };
        foreach (var page in _pages.Values) stack.AddChild(page);
        stack.AddChild(_buildingPage);

        _menu = new GameMenu(this) { Name = "Meny" };
        _bar = new TopBar(this, _menu) { Name = "Overst", Position = new Vector2(PanelWidth, 0) };
        _narrator = new Narrator(this) { Name = "Berattare" };
        root.With(_bar, _narrator, _menu, Card);

        GetTree().Root.SizeChanged += OnWindowResized;
    }

    private void AddTab(HBoxContainer tabs, Tab tab, string symbol, string name, string key, Page page)
    {
        var b = new IconButton(Icons.Symbol(symbol), 52, Style.TabButton) { IconSize = 38 }.Fill();
        b.OnPress(() => ShowTab(tab));
        Card.Explain(b, c => c.Title($"{name} ({key})"));
        tabs.AddChild(b);
        _tabButtons[tab] = b;
        _pages[tab] = page;
    }

    public override void _ExitTree() => GetTree().Root.SizeChanged -= OnWindowResized;

    /// <summary>Ikonerna räknas om till den nya storleken i skärmpunkter.</summary>
    private void OnWindowResized()
    {
        Icons.Forget();
        Redraw(this);

        static void Redraw(Node node)
        {
            if (node is Control c) c.QueueRedraw();
            foreach (var child in node.GetChildren()) Redraw(child);
        }
    }

    public override void _Process(double delta)
    {
        if (Match is null) return;
        _refresh -= delta;
        if (_refresh > 0) return;
        _refresh = RefreshSeconds;
        Refresh();
    }

    /// <summary>Uppdaterar i nästa bildruta. Används efter ett klick, så att knappen inte byggs om mitt i sin egen signal.</summary>
    public void RefreshSoon() => _refresh = 0;

    private void Refresh()
    {
        if (SelectedGroup >= 0 && State.Groups[SelectedGroup] is var g && (g.IsEmpty || g.Owner != Me)) SelectGroup(-1);
        _bar.Refresh();
        _minimap.Refresh();
        if (SelectedBuilding >= 0) _buildingPage.Refresh();
        else _pages[Current].Refresh();
        if (State.Winner < 0 || _end is not null) return;
        _end = new EndScene { Name = "Slutscen" };
        AddChild(_end);
        _end.Show(State, Data, Me);
        Match.Speed = 0;
    }

    // ---- Vad som är valt ----

    public void ShowTab(Tab tab)
    {
        Current = tab;
        SelectedBuilding = -1;
        World.SetSelected(-1);
        if (tab != Tab.Army) DropGroup();
        ShowPages();
    }

    public void SelectBuilding(int id)
    {
        if (id < 0 || id >= State.Buildings.Count) return;
        SelectedBuilding = id;
        DropGroup();
        World.SetSelected(id);
        ShowPages();
    }

    /// <summary>Stänger det valda huset och visar fliken igen.</summary>
    public void CloseBuilding()
    {
        if (SelectedBuilding >= 0) ShowTab(Current);
    }

    /// <summary>Väljer en grupp och öppnar arméfliken, eller släpper gruppen med -1.</summary>
    public void SelectGroup(int id)
    {
        if (id >= State.Groups.Count) return;
        ShowTab(Tab.Army);
        SelectedGroup = id;
        RefreshSoon();
    }

    private void DropGroup()
    {
        SelectedGroup = -1;
        if (Tools.Current is MapTools.Tool.March or MapTools.Tool.Attack) Tools.Use(MapTools.Tool.None);
    }

    private void ShowPages()
    {
        bool building = SelectedBuilding >= 0;
        _buildingPage.Visible = building;
        foreach (var (tab, page) in _pages)
        {
            page.Visible = !building && tab == Current;
            _tabButtons[tab].SetChosen(!building && tab == Current);
        }
        _scroll.ScrollVertical = 0;
        RefreshSoon();
    }

    /// <summary>Högerklick: lägger undan verktyget, annars släpper gruppen eller stänger huset. Svarar false om inget var valt.</summary>
    public bool Cancel()
    {
        if (_menu.Visible) _menu.Close();
        else if (Tools.Current != MapTools.Tool.None) Tools.Use(MapTools.Tool.None);
        else if (SelectedGroup >= 0) SelectGroup(-1);
        else if (SelectedBuilding >= 0) CloseBuilding();
        else return false;
        return true;
    }

    /// <summary>Escape: som högerklick, och öppnar menyn när det inte finns något att avbryta.</summary>
    public void Escape()
    {
        if (!Cancel()) _menu.Open();
    }

    // ---- Det sidorna behöver ----

    public void Submit(CommandType type, int a = 0, int b = 0, int c = 0)
    {
        Match.Submit(type, a, b, c);
        RefreshSoon();
    }

    public IEnumerable<Building> MyBuildings => State.Buildings.Where(b => b.Owner == Me && b.Stage != BuildingStage.Ruined);

    public IEnumerable<Group> MyGroups => State.Groups.Where(g => g.Owner == Me && !g.IsEmpty);

    /// <summary>Hur mycket av varan som ligger i stugan och bodarna.</summary>
    public int InStorage(int good)
    {
        int n = 0;
        foreach (var b in State.Buildings)
            if (b.Owner == Me && b.Def.IsStorage && b.Stage == BuildingStage.Done) n += b.OutputCount(good);
        return n;
    }

    /// <summary>Humöret i snitt i procent av vad var och en kan ha. Gubben och soldaterna har högre tak än 100.</summary>
    public int MoodPercent(IEnumerable<Hallonkriget.Sim.People.Person> people)
    {
        int n = 0, sum = 0;
        foreach (var p in people)
        {
            n++;
            sum += p.Mood * 100 / Math.Max(1, State.MaxMood(p));
        }
        return n == 0 ? 0 : Math.Min(100, sum / n);
    }

    /// <summary>En annan vy av kartan: minikartan har flyttat kameran.</summary>
    public void LookAt(Vector2 world) =>
        Camera.Position = world - new Vector2(PanelWidth / 2 / Camera.Zoom.X, 0);
}
