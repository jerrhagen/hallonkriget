using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Hallonkriget.Game.Audio;
using Hallonkriget.Game.Net;
using Hallonkriget.Game.View;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Advice;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Campaign;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.Military;
using Hallonkriget.Sim.Places;

namespace Hallonkriget.Game.Ui;

/// <summary>
/// Gränssnittet: sätter ihop delarna och håller reda på vad som är valt. Panelen till vänster har
/// minikartan överst och under den fyra flikar; ett valt hus ersätter flikens innehåll. Delarna:
///
///     Minimap, TopBar, GameMenu, Card               de fasta delarna och rutan med förklaringar
///     Hud.Phone                                     telefonen: panelen som en låda och minikartan bakom en knapp
///     Attention                                     ordningen: larm, besked och småprat, och vem som får tala när
///     AlarmBar, AlarmBook                           larmen överst: vad som går förlorat nu, och hur länge det syns
///     Narrator, NewsPanel, NarratorLines            berättaren, loggen och texterna i data/berattaren.json
///     BuildPage, StockPage, PeoplePage, ArmyPage    flikarna
///     IdleSheet, Bottlenecks                        bladet i förrådsfliken om husen som har stått still, och räkningen bakom det
///     FarmPage, FarmBooks                           Hela gården: husens tid, varornas väg och kurvorna, och räkningen bakom det
///     BuildingPage                                  ett valt hus
///     Idleness                                      varför ett hus inte arbetar, för husets sida och för bladet
///     PersonPage, PersonNames, PersonTexts          en vald person: vem det är och vad hen gör (namnen i data/namn.json)
///     MapTools, MapOverlay                          det man gör på kartan
///     MapTools.Fingers, HandBar                     samma sak med fingrarna på en surfplatta, och knapparna som hör till
///     GroupTokens                                   grupperna som tecken på kartan, när kameran står långt ut (View/Overview.cs)
///     GroupStatus, Alarms                           vad en grupp gör och varför den står still, och var det är bråttom
///     Waiting                                       kommandon som är givna men inte körda, så att de syns i paus
///     Staffing                                      de egna husen som står utan arbetare, och vilka som har en elev på väg
///     ReplayBar                                     i en repris: farten, tiden och vems ögon man ser med
///     NetSign, PlayersNote, GiftBox, ChatBox        mot andra: förbindelsen, vilka som är med, varor till en lagkamrat, pratet
///     MapMarks, Farms                               namnen vid arméerna och det någon pekar på, och vad gårdarna kallas
///     EndMoment                                     ögonblicket före slutet: kameran går till platsen där det avgjordes
///     EndScene, DiaryPage                           slutscenen, och uppslaget i dagboken
///     MatchMemory, DiaryWriter                      det som hände under matchen, och raderna om det (data/dagboken.json)
///     BookPage, BookArticle, ChainView              Gårdsboken: bladet, sidorna och kedjorna (sim/Handbook)
///     GoalNote, MissionEnd                          kampanjen: målen under spelet och beskedet efter ett uppdrag
///     ThicketNote                                   läget vid hallonsnåret i en vanlig match
///     PauseSign, Pointer, KeyFocus, OpeningView     skylten i paus, muspekaren, rödpennans ring i menyerna, och början på en match
///     RecipeRow, TradeButton                        ett recept på en rad, och ett byte i handeln
///     Style, Icons, Widgets, Catalog                utseende, ikoner, byggstenar, namn och ordning
///
/// Utanför matchen: MainMenu och MenuPicture är huvudmenyn, MenuFit hur glest dess rader står, MenuPages, LobbyPage och MenuWidgets dess sidor
/// (Inställningar och Ladda används också i GameMenu), PhoneSheet samma sidor på en telefon, Settings, SaveFiles och MatchChoice det de
/// läser och ger ifrån sig. CampaignTable och TableArt är kampanjens kartbord. Storybook är berättelsen mellan uppdragen, med
/// NewspaperPage och CreditsPage, Typeface som sätter dem, NewspaperWriter som skriver tidningen och CampaignLog som minns hur det gick.
///
/// Gränssnittet läser bara tillståndet. Allt spelaren gör blir kommandon genom Submit.
/// </summary>
public partial class Hud : CanvasLayer
{
    public enum Tab { Build, Stock, People, Army }

    /// <summary>Panelens bredd i enheter (fönstret är 720 enheter högt).</summary>
    public const float PanelWidth = 288;

    /// <summary>Hur långt ner berättarens papper når, eller 0 när det inte syns.</summary>
    public float NarratorBottom => _narrator is { Visible: true } n ? Mathf.Max(AlarmBottom, n.Position.Y + n.Size.Y) : AlarmBottom;

    /// <summary>Hur långt ner larmen når, eller 0 när inga syns. Allt annat överst på kartan ligger under dem.</summary>
    public float AlarmBottom => _alarms is { Visible: true } a ? a.Position.Y + a.Size.Y : 0;

    /// <summary>Vem som får säga vad och när. Berättaren och rådgivaren frågar här.</summary>
    public Attention Order { get; private set; } = new();

    /// <summary>Berättarens texter, också de på larmen.</summary>
    public NarratorLines Lines => _narrator.Lines;

    /// <summary>
    /// Så mycket av skärmens högra kant tar lappen om hallonsnåret, eller noll när den inte finns. På en telefon slutar den oftast ovanför
    /// berättarens rad, och då tar den ingenting från den.
    /// </summary>
    public float CornerWidth => CornerNote is { } note && !(Phone.IsOn && note.End.Y <= Narrator.Top) ? note.Size.X + 12 : 0;

    /// <summary>Lappen uppe till höger, om hallonsnåret eller om alla gårdarna, med den om platsen under, eller null när ingen av dem syns.</summary>
    public Rect2? CornerNote => _placeNote is { Visible: true } place ? TopNote?.Merge(place.GetRect()) ?? place.GetRect() : TopNote;

    /// <summary>Där lappen uppe till höger börjar, från vänster, också den om målen i ett uppdrag. Utan lapp är det skärmens kant.</summary>
    public float CornerLeft => Mathf.Min(CornerNote?.Position.X ?? ScreenSize.X, _goals is { Visible: true } ? _goals.Position.X : ScreenSize.X);

    private Rect2? TopNote => (_thicket is { Visible: true } ? _thicket : _players is { Visible: true } ? _players : (Control?)null)?.GetRect();

    /// <summary>Hur långt ner en lapp i hörnet uppe till höger börjar: under raden överst när de inte ryms bredvid varandra.</summary>
    public float CornerTop(float width) =>
        _bar.GetViewportRect().Size.X - Phone.Right - width - 16 < _bar.Position.X + _bar.Size.X ? _bar.Size.Y + 4 : 8;

    /// <summary>Var en lapp till i hörnet börjar: under den om snåret eller spelarna, när den finns.</summary>
    public float UnderCornerNote(float width) =>
        TopNote is { } note ? note.End.Y + 4 : CornerTop(width);

    /// <summary>Hur långt ner raden överst når vid x på skärmen, eller noll bredvid den.</summary>
    public float BarBottom(float x) => x > _bar.Position.X - 30 && x < _bar.Position.X + _bar.Size.X + 30 ? _bar.Position.Y + _bar.Size.Y : 0;

    /// <summary>Hur långt ner det som ligger överst når någonstans mellan två x på skärmen: raden, larmen och lappen om snåret. Noll vid sidan av dem.</summary>
    public float CoverBottom(float left, float right)
    {
        float corner = TopNote is { } note && right > note.Position.X ? note.End.Y : 0;
        return Mathf.Max(corner, Mathf.Max(Mathf.Max(BarBottom(left), BarBottom(right)), _alarms.BottomBetween(left, right)));
    }

    /// <summary>Är Algot eller Holger bland de valda?</summary>
    public bool HeroSelected => _selectedGroups.Any(id => State.Groups[id] is { IsEmpty: false } g && Data.Units[g.Unit].Hero);

    /// <summary>Bredden inuti panelens ram.</summary>
    public const float InnerWidth = 252;

    private const float MapHeight = 176;
    private const double RefreshSeconds = 0.2;

    private readonly Dictionary<Tab, IconButton> _tabButtons = new();
    private readonly Dictionary<Tab, Page> _pages = new();
    private BuildingPage _buildingPage = null!;
    private PersonPage _personPage = null!;
    private readonly PersonNames _names = PersonNames.Parse(GameFiles.ReadText("namn.json"));
    private ScrollContainer _scroll = null!;
    private Minimap _minimap = null!;
    public Minimap Minimap => _minimap;
    private TopBar _bar = null!;

    /// <summary>Allt som ligger över kartan. Går undan medan Gårdsboken är uppe, för den tar samma plats.</summary>
    private readonly Control _overMap = new() { Name = "Over kartan", MouseFilter = Control.MouseFilterEnum.Ignore };
    private GameMenu _menu = null!;
    private Narrator _narrator = null!;
    private AlarmBar _alarms = null!;
    private NewsPanel _news = null!;
    private PauseSign _pause = null!;
    private NetSign _notice = null!;
    private PlayersNote _players = null!;
    private GiftBox _gift = null!;
    private ChatBox _chat = null!;
    private GoalNote _goals = null!;
    private ThicketNote _thicket = null!;
    /// <summary>Är bara Algot eller Holger vald, och inga andra?</summary>
    public bool HeroAlone => HeroSelected && _selectedGroups.All(id => State.Groups[id] is var g && (g.IsEmpty || Data.Units[g.Unit].Hero));

    /// <summary>Kan någon av de valda ta ett hus? Algot, Holger, deras gäng och kaffedrängen gör det inte.</summary>
    public bool TakesHouses => _selectedGroups.Any(id => State.Groups[id] is { IsEmpty: false } g && Data.Units[g.Unit] is { Household: false, Server: false });

    /// <summary>Slåss någon av de valda? Kaffedrängen gör det inte.</summary>
    public bool CanFight => new GroupOrders(this, GroupOrders.Chosen(this)).CanFight;

    public string TakesNoHouses => $"{(HeroSelected ? Catalog.HeroName(Data, Faction) : Catalog.UnitName(Data.Units[State.Groups[_selectedGroups[0]].Unit], Faction))} tar inga hus. Det gör folket.";

    private PlaceNote _placeNote = null!;
    private MapOverlay? _overlay;

    /// <summary>Finns det något utlagt som ett tryck tar bort, med verktyget man har i handen?</summary>
    public bool HasLaidOut => Tools.Current switch
    {
        MapTools.Tool.Path => _overlay is { HasPlannedPaths: true } || Waiting.Paths.Any(),
        MapTools.Tool.Gravel => State.GravelSites.Any(g => g.Owner == Me) || Waiting.Gravel.Any(),
        MapTools.Tool.Build when Tools.Placing is { IsWall: true } wall => MyBuildings.Any(b => b.Def == wall && b.Stage == BuildingStage.Construction),
        _ => false,
    };

    /// <summary>Knapparna till det man har i handen, när man spelar med fingrarna. Null på en dator.</summary>
    public HandBar? Hand { get; private set; }
    private EndMoment? _moment;
    private Action? _putBack;
    private EndScene? _end;
    private MissionEnd? _missionEnd;
    private bool _watching;
    private double _refresh;

    public IMatch Match { get; private set; } = null!;
    public WorldView World { get; private set; } = null!;
    public Camera2D Camera { get; private set; } = null!;
    public MapTools Tools { get; }
    public Card Card { get; }
    public Waiting Waiting { get; } = new();
    public PlaceWatch PlaceWatch { get; }

    /// <summary>De egna husen som har stått still, sedan gränssnittet kopplades till matchen.</summary>
    public Bottlenecks Bottlenecks { get; } = new();

    /// <summary>Vad som har gjorts och gått åt på gården, och kurvorna över matchen.</summary>
    public FarmBooks Books { get; } = new();
    public HeroTricks Tricks { get; }
    public HeroHome Home { get; }
    public GroupKeys Keys { get; }
    public Locks Locks { get; }

    /// <summary>Namnen och pekningarna på kartan, när flera spelar.</summary>
    public MapMarks? Marks { get; private set; }

    /// <summary>Gruppernas tecken på långt håll.</summary>
    public GroupTokens Tokens { get; }

    public GameState State => Match.State;
    public GameData Data => Match.Data;
    public byte Me => Match.LocalPlayer;
    public Player Player => State.Players[Me];
    public Faction Faction => Player.Faction;

    public Tab Current { get; private set; }
    public int SelectedBuilding { get; private set; } = -1;

    /// <summary>
    /// Så långt ser utkiken man har valt, medan vedkastaren är på plats, och så långt kommer den man håller i att se när den har fått en:
    /// mitten och radien i rutor. Den räknas från väggen, som i sim/Sight. Null för alla andra hus, och när allt syns.
    /// </summary>
    public (Vector2 Middle, float Far)? LookoutRing
    {
        get
        {
            if (!Eyes.IsOn) return null;
            if (Tools.Current == MapTools.Tool.Build && Tools.Placing is { } def) return Tools.Shows ? Ring(def, MapTools.OriginFor(def, Tools.Hover)) : null;
            return SelectedBuilding >= 0 && State.Buildings[SelectedBuilding] is { IsTaken: false } b && !State.AreEnemies(b.Owner, Me) && Eyes.IsLookingOut(b) ? Ring(b.Def, b.Origin) : null;

            (Vector2, float)? Ring(BuildingDef d, TilePoint at) =>
                Eyes.Lookout(d) is > 0 and var far ? (new Vector2(at.X + d.Width / 2f, at.Y + d.Height / 2f), far + Mathf.Max(d.Width, d.Height) / 2f) : null;
        }
    }

    /// <summary>Den som visas på personens sida, eller null.</summary>
    public Sim.People.Person? SelectedPerson { get; private set; }

    /// <summary>Den i den valda gruppen som man klickade på.</summary>
    public Sim.People.Person? SelectedSoldier { get; private set; }

    /// <summary>Den som kameran följer. Man slutar följa genom att flytta kartan själv.</summary>
    public Sim.People.Person? Followed { get; private set; }

    public event Action? FollowChanged;

    /// <summary>De valda grupperna, i den ordning de valdes.</summary>
    public IReadOnlyList<int> SelectedGroups => _selectedGroups;
    private readonly List<int> _selectedGroups = new();

    /// <summary>Spara till och ladda från en fil; sätts av scenen, liksom det som lämnar matchen.</summary>
    public Action<string>? SaveRequested, LoadRequested;
    /// <summary>
    /// Kartan ska gå så många gånger närmare, kring en punkt på skärmen, och flytta sig så långt på marken. Scenen har kameran och låter
    /// den glida dit.
    /// </summary>
    public Action<float, Vector2, Vector2>? ViewRequested;
    /// <summary>I en repris: hoppa till ett tick, och se med någon annans ögon. Scenen byter då gården mot en ny.</summary>
    public Action<int>? JumpRequested;
    public Action<int>? EyesRequested;

    /// <summary>I en repris: tillbaka till listan över dem.</summary>
    public Action? ReplaysRequested;

    /// <summary>En repris: allt går att titta på och inget går att ändra.</summary>
    public bool IsReplay => Match is ReplayMatch;

    /// <summary>Ett slagfält: arméer och inga gårdar (sim/Battlefield). Då finns bara arméfliken, och det som handlar om gården är borta.</summary>
    public bool IsField => State.IsBattlefield;

    /// <summary>Byggfliken är bara till för den som spelar, och på ett slagfält finns inget annat än armén.</summary>
    private bool Has(Tab tab) => IsField ? tab == Tab.Army : tab != Tab.Build || !IsReplay;

    public Action? LeaveRequested, QuitRequested, AgainRequested, LobbyRequested;

    /// <summary>Det berättaren säger, för den som spelar genom Regi.cs.</summary>
    public event Action<string>? Spoken;

    /// <summary>Det som syns för den som spelar. Allt om någon annans gård ska frågas här.</summary>
    public Eyesight Eyes => World.Eyes;

    /// <summary>Rådet som väntar på att bli följt, från rådgivaren.</summary>
    public Func<Lesson?>? Advice;

    /// <summary>Det rådgivarens porträtt och bubbla tar upp av skärmen, för det som annars skulle hamna ovanpå.</summary>
    public Func<IEnumerable<Rect2>>? Taken;

    /// <summary>Det rådgivaren just har varnat för, eller null.</summary>
    public Func<WarningKind?>? Warns;

    /// <summary>Huset som varningen gäller, eller -1.</summary>
    public Func<int>? WarnsAbout;

    /// <summary>Huset i kedjan som ett bygge eller ett annat hus hänger på, eller det som tar handelns ved, medan rådgivaren talar om det.</summary>
    public Building? WarnedHouse => Warns?.Invoke() is WarningKind.SiteWaits or WarningKind.HouseWaits or WarningKind.TradeWaits && WarnsAbout?.Invoke() is >= 0 and var id ? State.Buildings[id] : null;

    /// <summary>Till kampanjens kartbord. Bara i ett uppdrag.</summary>
    public Action? TableRequested;

    /// <summary>Vidare i berättelsen, när uppdraget är klarat.</summary>
    public Action? StoryRequested;

    /// <summary>Uppdraget som spelas, eller null i en vanlig match.</summary>
    public Mission? Mission => State.Mission?.Mission;

    /// <summary>Menyn eller slutscenen ligger över spelet: tangenterna gäller inte kartan.</summary>
    public bool Blocked => _menu.Visible || _moment is not null || _end is not null || _missionEnd is not null;

    /// <summary>Matchen är just avgjord och kameran är på väg dit det hände: bara kartan och berättaren syns.</summary>
    public bool IsDeciding => _moment is not null;

    /// <summary>Slutscenen eller sidan efter ett uppdrag visas.</summary>
    public bool Ended => _end is not null || _missionEnd is not null;

    public bool NewsOpen => _news.Visible;

    /// <summary>Loggen, från menyn på en telefon. På en dator har den sin knapp i raden överst.</summary>
    public void ToggleNews() => _news.Toggle();

    /// <summary>Kameran visar uppdragets mål och är på väg hem.</summary>
    public OpeningView? Opening { get; set; }
    public bool IsOpening => IsInstanceValid(Opening);

    /// <summary>Det som syntes när menyn öppnades, eller null när den är stängd. Sparlistans bild tas ur den.</summary>
    public Image? BeforeMenu => _menu.Behind;

    public Hud()
    {
        Layer = 5;
        Tools = new MapTools(this);
        Tools.Changed += RefreshSoon;
        Card = new Card(this);
        PlaceWatch = new PlaceWatch(this);
        Tokens = new GroupTokens(this);
        Locks = new Locks(this);
        Tricks = new HeroTricks(this);
        Home = new HeroHome(this);
        Keys = new GroupKeys(this);
    }

    /// <summary>Kopplar gränssnittet till en match. Görs om när ett sparat spel laddas.</summary>
    public void Attach(IMatch match, WorldView world, Camera2D camera)
    {
        _objected.Clear();
        _refused.Clear();
        _back = null;
        (Match, World, Camera) = (match, world, camera);
        // Vyn ritar kritringarna och läser samma lista som sidorna.
        World.SelectedGroups = _selectedGroups;
        SelectedBuilding = -1;
        ForgetPerson();
        Follow(null);
        _selectedGroups.Clear();
        Waiting.Attach(match);
        PlaceWatch.Attach(match);
        if (_counted is not null) _counted.Ticked -= CountIdle;
        Bottlenecks.Clear();
        Books.Clear();
        _counted = match;
        match.Ticked += CountIdle;
        Tricks.Attach(match);
        Tools.Reset();
        Tokens.Reset();
        CloseEnd();
        _watching = false;
        if (_overlay is not null && IsInstanceValid(_overlay)) _overlay.QueueFree();
        _overlay = new MapOverlay(this);
        World.AddChild(_overlay);
        if (Marks is not null && IsInstanceValid(Marks)) Marks.QueueFree();
        World.AddChild(Marks = new MapMarks(this));
        if (_minimap is null) BuildLayout();
        if (!Has(Current)) Current = IsField ? Tab.Army : Tab.Stock;
        _gift.Close();
        SetDrawer(false);
        _minimap!.Attach();
        Order = new Attention();
        _alarms.Attach();
        _narrator.Attach();
        foreach (var page in _pages.Values) page.Reset();
        _buildingPage.Reset();
        _personPage.Reset();
        ShowTab(Current);
    }

    private IMatch? _counted;

    /// <summary>
    /// När det är avgjort, eller vi är ute, stannar räkningen, så att Hela gården på slutscenen visar matchen som den var. Mot andra går den
    /// annars vidare bakom.
    /// </summary>
    private void CountIdle()
    {
        if (State.Winner >= 0 || Player.Defeated || State.Mission is { Outcome: not MissionOutcome.Ongoing }) return;
        Bottlenecks.Update(State, Me);
        Books.Update(State, Me);
    }

    private void BuildLayout()
    {
        var root = new Control { Name = "Rot", Theme = Style.Build(), MouseFilter = Control.MouseFilterEnum.Ignore };
        root.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        AddChild(root);

        _minimap = new Minimap(this) { Name = "Minikarta", Size = new Vector2(PanelWidth, MapHeight) };
        if (!Phone.IsOn) root.AddChild(_minimap);

        var panel = new PanelContainer { Name = "Panel", OffsetTop = Phone.IsOn ? 0 : MapHeight - 4, OffsetRight = PanelWidth, AnchorBottom = 1 };
        _panel = panel;
        root.AddChild(panel);
        var column = new VBoxContainer();
        column.AddThemeConstantOverride("separation", 8);
        panel.AddChild(column);

        BoxContainer tabs;
        if (Phone.IsOn) BuildPhone(root, (VBoxContainer)(tabs = new VBoxContainer { Name = "Flikar" }));
        else
        {
            tabs = new HBoxContainer();
            tabs.AddThemeConstantOverride("separation", -1);
            column.AddChild(tabs);
            // En enda flik är ingen flik. På telefonen är den knappen till lådan.
            tabs.Visible = !IsField;
        }
        AddTab(tabs, Tab.Build, "bygg", "Bygg", "F1", new BuildPage(this));
        AddTab(tabs, Tab.Stock, "forrad", "Förråd", "F2", new StockPage(this));
        AddTab(tabs, Tab.People, "folk", "Folk", "F3", new PeoplePage(this));
        AddTab(tabs, Tab.Army, "arme", "Armé", "F4", new ArmyPage(this));

        _scroll = new ScrollContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        var stack = new VBoxContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill }.Fill();
        _scroll.Rolling(stack);
        // Arméflikens lista fyller det som blir över på höjden.
        stack.GetParent<Control>().SizeFlagsVertical = Control.SizeFlags.ExpandFill;
        column.AddChild(new Fitted(_scroll, stack) { SizeFlagsVertical = Control.SizeFlags.ExpandFill });
        _buildingPage = new BuildingPage(this) { Visible = false };
        foreach (var page in _pages.Values) stack.AddChild(page);
        _personPage = new PersonPage(this) { Visible = false };
        stack.With(_buildingPage, _personPage);

        _menu = new GameMenu(this) { Name = "Meny" };
        _narrator = new Narrator(this) { Name = "Berattare" };
        _narrator.Spoken += line => Spoken?.Invoke(line);
        _alarms = new AlarmBar(this) { Name = "Larm" };
        _alarms.Spoken += line => Spoken?.Invoke(line);
        _news = new NewsPanel(this, _narrator) { Name = "Logg" };
        _bar = new TopBar(this, _menu, _news) { Name = "Overst", Position = new Vector2(MapLeft, 0) };
        _notice = new NetSign(this) { Name = "Besked" };
        _gift = new GiftBox(this) { Name = "Lass" };
        _players = new PlayersNote(this, _gift) { Name = "Spelare" };
        _chat = new ChatBox(this) { Name = "Prat" };
        _goals = new GoalNote(this) { Name = "Mal" };
        _thicket = new ThicketNote(this) { Name = "Snaret" };
        _placeNote = new PlaceNote(this) { Name = "Platsen" };
        _overMap.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        _pause = new PauseSign(this) { Name = "Paus" };
        _overMap.With(_pause, _goals, _thicket, _players, _placeNote, _gift, _chat);
        // Bara i en repris: annars blir delarna som den aldrig lägger ut kvar i minnet efter varje match.
        if (Match is ReplayMatch) _overMap.AddChild(new ReplayBar(this) { Name = "Repris" });
        if (Tablet.IsOn) _overMap.AddChild(Hand = new HandBar(this) { Name = "Handen" });
        _overMap.With(_narrator, _news, _bar, _notice, new MapHint(this) { Name = "Varfor" }, _alarms);
        root.With(_overMap, _menu, Card);
        // Tecknen underst, också under panelen: de hör till kartan.
        root.AddChild(Tokens);
        root.MoveChild(Tokens, 0);
        if (_mapSheet is not null)
        {
            // Över allt som hör till kartan, men under flikarna: de går att trycka på medan den är framme.
            root.AddChild(_mapSheet);
            root.MoveChild(_mapSheet, _overMap.GetIndex() + 1);
            root.MoveChild(_rail, _mapSheet.GetIndex() + 1);
            Phone.Measure(GetViewport());
            PlacePhone();
        }

        GetTree().Root.SizeChanged += OnWindowResized;
        Settings.Changed += OnWindowResized;
    }

    private void AddTab(BoxContainer tabs, Tab tab, string symbol, string name, string key, Page page)
    {
        // Folket på Storgården är inga pysslingar.
        string picture = tab == Tab.People ? Icons.Symbol(symbol, Faction) : Icons.Symbol(symbol);
        var b = Phone.IsOn ? new IconButton(picture, RailKey, Style.BigButton) { IconSize = 38, Caption = name }
            : new IconButton(picture, 52, Style.TabButton) { IconSize = Tablet.IsOn ? 31 : 38, Caption = Tablet.IsOn ? name : "" }.Fill();
        b.KeyName = key;
        b.OnPress(() => PressTab(tab));
        // På en telefon står namnet redan på knappen, och lappen skulle ligga över kartan.
        if (!Phone.IsOn) Card.Explain(b, c => c.Title($"{name} ({key})"));
        tabs.AddChild(b);
        _tabButtons[tab] = b;
        b.Visible = Has(tab);
        _pages[tab] = page;
    }

    public override void _ExitTree()
    {
        GetTree().Root.SizeChanged -= OnWindowResized;
        Settings.Changed -= OnWindowResized;
    }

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

    /// <summary>Handen över panelerna och i menyn, och på kartan det som är i handen just nu.</summary>
    private void ShowPointer()
    {
        bool onMap = !Blocked && GetViewport().GuiGetHoveredControl() is null;
        Pointer.Show(!onMap ? Pointer.Kind.Hand : Tools.Current switch
        {
            MapTools.Tool.Build or MapTools.Tool.Path or MapTools.Tool.Gravel => Pointer.Kind.Spade,
            MapTools.Tool.Demolish => Pointer.Kind.Crowbar,
            _ => Tools.WouldAttack ? Pointer.Kind.Rake : Pointer.Kind.Hand,
        }, _bar.GetViewport().GetFinalTransform().X.X);
    }

    public override void _Process(double delta)
    {
        if (Match is null || IsDeciding) return;
        ShowPointer();
        KeepPhone();
        _overMap.Visible = !Reading;
        Order.Update(delta, _alarms.Visible, _anyFights || _alarms.Any, Match.Speed > 0);
        _refresh -= delta;
        if (_refresh > 0) return;
        _refresh = RefreshSeconds;
        Refresh();
    }

    /// <summary>Uppdaterar i nästa bildruta. Används efter ett klick, så att knappen inte byggs om mitt i sin egen signal.</summary>
    public void RefreshSoon() => _refresh = 0;

    private void Refresh()
    {
        // En grupp kan ha gått hem eller gått in i en annan.
        _selectedGroups.RemoveAll(id => State.Groups[id].IsEmpty || State.Groups[id].Owner != Me);
        Keys.Refresh();
        _bar.Refresh();
        _news.Refresh();
        _notice.Refresh();
        _goals.Refresh();
        _thicket.Refresh();
        _players.Refresh();
        _placeNote.Refresh();
        _gift.Refresh();
        Approaching = Lookout.Approaching(State, Me);
        if (_mapSheet is null || MapOpen) _minimap.Refresh();
        CircleMap();
        var fighters = Alarms.Fighters(this).ToList();
        _anyFights = fighters.Count > 0;
        Fights = fighters.Any(p => p.Unit < 0 || Advisor.HoldsAdvice(Data.Units[p.Unit]));
        SeesFight = fighters.Any(p => World.PositionOf(p) is { } at && Sees(at));
        _alarms.Refresh(fighters);
        CircleTab();
        if (SelectedBuilding >= 0 && !Eyes.Of(State.Buildings[SelectedBuilding]).Stands) CloseBuilding();
        // Den som har gått hem för gott finns inte att titta på.
        if (Followed is { } followed && !State.People.Contains(followed)) Follow(null);
        if (SelectedSoldier is { } soldier && (!_selectedGroups.Contains(soldier.Group) || !State.People.Contains(soldier))) SelectedSoldier = null;
        if (SelectedPerson is { } person && (!State.People.Contains(person) || !Eyes.Sees(person))) CloseBuilding();
        if (SelectedPerson is not null) _personPage.Refresh();
        else if (SelectedBuilding >= 0) _buildingPage.Refresh();
        else _pages[Current].Refresh();
        // En repris stannar där den slutar, och raden längst ner säger hur det gick.
        if (IsReplay) return;
        if (State.Mission is { } mission)
        {
            // I ett uppdrag är det målen som avgör, inte vem som har förråd kvar.
            if (mission.Outcome != MissionOutcome.Ongoing) EndMission(mission);
        }
        else if (State.Winner >= 0)
        {
            if (_end is not { Decided: true }) End();
        }
        else if (State.Players[Me].Defeated && !_watching && _end is null) End();
    }

    /// <summary>
    /// Matchen är avgjord, eller vi är ute. Kameran går först till platsen där det hände och berättaren säger vem som
    /// stod där. Den som redan satt vid slutscenen när kriget tog slut får svaret direkt.
    /// </summary>
    private void End()
    {
        void Show() => ShowEnd(State.Winner >= 0 ? State.Winner : EndScene.Undecided);
        if (_end is null && State.WonAtThicket && State.Thicket is { } a)
        {
            // Kameran går till dem som står kvar i snåret.
            var last = Sim.Advice.ThicketWatch.Crowd(State) ?? new TilePoint((a.X0 + a.X1) / 2, (a.Y0 + a.Y1) / 2);
            string said = _narrator.Lines.Say(State.HasWon(Me) ? "avgorandet_snaret_vinst" : "avgorandet_snaret_forlust", 0, ("tid", Catalog.Clock(State.Clock).Split(' ')[1].Replace(':', '.')));
            Decide(last, Show);
            _narrator.Announce(State.TickCount, said, last);
            return;
        }
        // Den som föll sist är den det handlar om.
        var loser = State.Players.Where(p => p.Defeated && p.Id != State.Winner).MaxBy(p => p.DefeatedAt);
        if (_end is not null || loser is null || Match.Memory.BlowTo(loser.Id) is not { } blow)
        {
            Show();
            return;
        }
        string key = !State.AreEnemies(loser.Id, Me) ? "avgorandet_forlust" : State.HasWon(Me) ? "avgorandet_vinst" : "avgorandet_andra";
        if (IsField || key != "avgorandet_andra" && blow.House is null) key += "_man";
        string line = _narrator.Lines.Say(key, blow.Tick / GameState.TicksPerSecond, ("tid", Catalog.Clock(State.ClockAt(blow.Tick)).Split(' ')[1].Replace(':', '.')), ("plats", blow.Place),
            ("vilka", blow.House is { } house ? _narrator.Lines.Units(State, house.Unit, house.Count, house.By) : ""));
        Decide(blow.At, Show);
        _narrator.Announce(blow.Tick, line, blow.At);
    }

    /// <summary>I ett uppdrag är det ögonblicket bara till när ett hus avgjorde det. Berättaren har då redan sagt sin vanliga rad.</summary>
    private void EndMission(MissionState mission)
    {
        if (_missionEnd is not null) return;
        // Den som stänger fönstret under tiden ska ändå ha klarat det.
        if (mission.Outcome == MissionOutcome.Won)
        {
            CampaignProgress.Complete(mission.Mission, mission.EndedAt);
            CampaignLog.Write(mission.Mission, MissionResult.Of(State, Match.Memory));
        }
        if (Match.Memory.Taken.LastOrDefault() is { } house && house.Tick >= mission.EndedAt - 2 * GameState.TicksPerSecond) Decide(house.At, ShowMissionEnd);
        else ShowMissionEnd();
    }

    private void Decide(TilePoint at, Action then)
    {
        _menu.Close();
        if (_news.Visible) _news.Toggle();
        // Allt utom berättaren går undan, och kommer tillbaka som det var. Är Gårdsboken uppe är lagret över kartan gömt, och ska fram.
        _overMap.Visible = true;
        var hidden = _overMap.GetChildren().Concat(_overMap.GetParent().GetChildren()).OfType<Control>().Where(c => c != _narrator && c != _overMap && c.Visible).ToList();
        foreach (var c in hidden) c.Visible = false;
        _overlay!.Visible = false;
        _narrator.IsAlone = true;
        _putBack = () =>
        {
            foreach (var c in hidden) c.Visible = true;
            if (IsInstanceValid(_overlay)) _overlay!.Visible = true;
            _narrator.IsAlone = false;
            _moment = null;
        };
        _moment = new EndMoment(Match, Camera, WorldView.TileCenter(at), () =>
        {
            _putBack();
            then();
        }) { Name = "Avgorandet" };
        AddChild(_moment);
    }

    /// <summary>Slutscenen med en vinnare, eller EndScene.Undecided när bara den egna gården är ute. Matchen stannar.</summary>
    public void ShowEnd(int winner)
    {
        // Den som satt kvar vid "ute" när kriget tog slut får se hur det gick.
        if (_end is { Decided: false } && winner != EndScene.Undecided) CloseEnd();
        if (_end is not null) return;
        // Mot andra fortsätter matchen bakom slutscenen; det är bara den egna som stannar.
        _menu.Close();
        Match.Speed = 0;
        _end = new EndScene(this, _narrator.Lines, (byte)winner) { Name = "Slutscen" };
        AddChild(_end);
    }

    /// <summary>Uppdraget är avgjort: sidan med hur det gick. Matchen stannar.</summary>
    public void ShowMissionEnd()
    {
        if (_missionEnd is not null) return;
        _menu.Close();
        Match.Speed = 0;
        _missionEnd = new MissionEnd(this, _narrator.Lines) { Name = "Efter" };
        AddChild(_missionEnd);
    }

    private void CloseEnd()
    {
        if (_moment is { } moment)
        {
            _putBack!();
            moment.QueueFree();
        }
        _missionEnd?.QueueFree();
        _missionEnd = null;
        _end?.QueueFree();
        _end = null;
    }

    /// <summary>Den som är ute tittar på medan de andra gör upp.</summary>
    public void WatchOn()
    {
        _watching = true;
        CloseEnd();
        Match.Speed = 1;
    }

    /// <summary>Statistiken direkt, för skärmbilder.</summary>
    public void ShowDiary()
    {
        ShowEnd(Math.Max(0, State.Winner));
        _end!.ShowDiary();
    }

    /// <summary>Mellanslag och pausknappen. Mot andra gäller pausen alla, och det syns vem som tryckte.</summary>
    public void TogglePause()
    {
        if (Match is NetMatch net) net.TogglePause();
        else Match.Speed = Match.Speed == 0 ? 1 : 0;
    }

    /// <summary>Till lobbyn igen med samma grupp. Värden öppnar den, och de andra följer efter när det är gjort.</summary>
    public void ToLobby()
    {
        if (Match is NetMatch net && net.GoToLobby()) LobbyRequested?.Invoke();
    }

    /// <summary>Enter: fältet att skriva i, mot andra.</summary>
    public void OpenChat() => _chat.Open();

    /// <summary>
    /// En order är given. Den körs lite senare, mot andra när försprånget har gått, men svaret kommer genast: ett klick hörs och
    /// gruppens vimpel doppar.
    /// </summary>
    public void Answered(int group)
    {
        if (group >= 0) _objected.Remove(group);
        _refused.Remove(group);
        Answer(group, VoiceMood.Ordered);
    }

    /// <summary>
    /// En order att anfalla. Är gruppen så trött att den snart går hem muttrar den i stället, och det står ett ord över den. Den går ändå.
    /// Bara en gång per order: den som klickar på samma fiende igen har redan fått svaret.
    /// </summary>
    public void AnsweredAttack(int group, int foe, int house)
    {
        _refused.Remove(group);
        var g = State.Groups[group];
        if (Data.Units[g.Unit].Server || !GroupStatus.IsTired(this, g))
        {
            Answered(group);
            return;
        }
        // Den som står still har fått ny order sedan dess, om den inte bara väntar på att den ska köras.
        bool again = _objected.TryGetValue(group, out var last) && (last.Group, last.House) == (foe, house) && (g.Order != GroupOrder.Idle || State.TickCount - last.Tick < 2 * GameState.TicksPerSecond);
        _objected[group] = (foe, house, State.TickCount);
        Answer(group, again ? VoiceMood.Ordered : VoiceMood.Grumbling);
        if (!again) PlaceWatch.Show(new PlaceWatch.Sign(g.Members[0], State.GroupCenter(g), "", Style.PaperLight) { Text = GroupStatus.TiredWord(this), Above = true });
    }

    /// <summary>
    /// En order att gå till rutan. Den som är låst i närstrid stannar vad ordern än säger. Då muttrar gruppen
    /// och det står ett ord över den, en gång per order. Den som klickar runt i en strid får det inte för varje klick.
    /// </summary>
    public void AnsweredMove(int group, TilePoint to)
    {
        var g = State.Groups[group];
        if (Locks.Of(g).Word is not { Length: > 0 } word)
        {
            Answered(group);
            return;
        }
        _objected.Remove(group);
        bool again = _refused.TryGetValue(group, out var last) && (last.To == to && g.Order == GroupOrder.Move || State.TickCount - last.Tick < 3 * GameState.TicksPerSecond);
        // Tiden räknas från när ordet kom, så att den som fortsätter klicka får se det igen.
        _refused[group] = (to, again ? last.Tick : State.TickCount);
        Answer(group, again ? VoiceMood.Ordered : VoiceMood.Grumbling);
        if (!again) PlaceWatch.Show(new PlaceWatch.Sign(g.Members[0], State.GroupCenter(g), "", Style.PaperLight) { Text = word, Above = true });
    }

    /// <summary>Vart de låsta grupperna senast fick order att gå, och när de fick ordet över sig.</summary>
    private readonly Dictionary<int, (TilePoint To, int Tick)> _refused = new();

    /// <summary>Vad de trötta grupperna senast fick order att anfalla, och när.</summary>
    private readonly Dictionary<int, (int Group, int House, int Tick)> _objected = new();

    private void Answer(int group, VoiceMood mood)
    {
        GameAudio.Instance?.Play("klick");
        if (group >= 0) World.Answer(State.Groups[group], mood);
    }

    /// <summary>En rad som bara står i loggen.</summary>
    public void Report(string line, TilePoint? at) => _narrator.Report(line, at);

    /// <summary>En rad från Sixten eller Major som inte fick plats. Den står i loggen.</summary>
    public void Missed(int tick, string line) => _narrator.Missed(tick, ScoutName, line);

    /// <summary>Klockan som berättaren säger den: "14.10".</summary>
    public string ClockNow() => Catalog.Clock(State.Clock).Split(' ')[1].Replace(':', '.');

    /// <summary>Ett besked överst på skärmen, som att spelet är sparat.</summary>
    public void Notify(string line) => _narrator.Notify(line);

    // ---- Vad som är valt ----

    public void ShowTab(Tab tab)
    {
        if (IsField) tab = Tab.Army;
        // Logens sida öppnades härifrån, och nu är den stängd: det som var valt är valt igen.
        var back = tab == Current ? _back : null;
        _back = null;
        Current = tab;
        SelectedBuilding = -1;
        _buildingPage?.ForgetQuestion();
        ForgetPerson();
        World.SetSelected(-1);
        if (tab != Tab.Army) DropGroup();
        // Byggflikens verktyg hör till den: den som har gått vidare ska inte råka ställa ut ett hus eller grusa. Fällan hör till arméfliken.
        if (tab != Tab.Build && Tools.Current is MapTools.Tool.Build or MapTools.Tool.Path or MapTools.Tool.Demolish or MapTools.Tool.Gravel) Tools.Use(MapTools.Tool.None);
        if (tab != Tab.Army && Tools.Current == MapTools.Tool.Trap) Tools.Use(MapTools.Tool.None);
        if (back is { } before) PickAgain(before);
        ShowPages();
    }

    public void SelectBuilding(int id)
    {
        if (id < 0 || id >= State.Buildings.Count) return;
        SelectedBuilding = id;
        _back = null;
        _buildingPage?.ForgetQuestion();
        ForgetPerson();
        DropGroup();
        World.SetSelected(id);
        ShowPages();
        SetDrawer(true);
        var (corner, def) = (State.Buildings[id].Origin, State.Buildings[id].Def);
        Uncover(new Vector2(corner.X + def.Width / 2f, corner.Y + def.Height / 2f) * WorldView.Tile, def.Width * WorldView.Tile / 2f);
    }

    /// <summary>Öppnar huset med rivknappen redan tryckt en gång.</summary>
    public void AskToDemolish(int id)
    {
        SelectBuilding(id);
        _buildingPage.AskToDemolish();
    }

    /// <summary>Stänger det valda huset eller personen och visar fliken igen.</summary>
    public void CloseBuilding()
    {
        // Från logens sida kommer man tillbaka till arméfliken, och på en telefon ligger den i lådan.
        if (_back is null) SetDrawer(false);
        if (SelectedBuilding < 0 && SelectedPerson is null) return;
        if (SelectedPerson == Followed) Follow(null);
        ShowTab(Current);
    }

    // ---- Logen från arméfliken ----

    /// <summary>Det som var valt när logens sida öppnades med OpenLodge, tills den stängs eller man väljer något annat.</summary>
    private (List<int> Groups, Sim.People.Person? Soldier, bool Scout)? _back;

    /// <summary>
    /// Den egna logen där en ny beställning blir klar fortast: den med flest rekryter över när kön har fått sina, och är det lika den med
    /// kortast kö. Null när gården inte har någon färdig, och i en repris, där det inte går att beställa något.
    /// </summary>
    public Building? Lodge => IsReplay ? null : MyBuildings.Where(IsLodge).MinBy(b =>
        (Waiting.Orders(b).Sum(o => o.Count * Data.Units[o.Unit].Recruits) - Waiting.Recruits(b), Waiting.Orders(b).Sum(o => o.Count), b.Id));

    private static bool IsLodge(Building b) => b.Def.Barracks && b.Stage == BuildingStage.Done && !b.IsTaken;

    /// <summary>
    /// Öppnar logens sida var kameran än står, och den står kvar där. En gång till stänger den, och då är man tillbaka på samma flik med
    /// samma grupper valda.
    /// </summary>
    public void OpenLodge()
    {
        if (IsReplay) return;
        if (SelectedBuilding >= 0 && State.Buildings[SelectedBuilding] is var open && open.Owner == Me && IsLodge(open))
        {
            CloseBuilding();
            return;
        }
        if (Lodge is not { } lodge) return;
        // Var redan ett hus eller någon på kartan uppe är det fliken man kommer tillbaka till.
        var back = (_selectedGroups.ToList(), SelectedSoldier, ScoutSelected);
        Tools.Use(MapTools.Tool.None);
        SelectBuilding(lodge.Id);
        // Ett hus man trycker på får kartan att glida undan för telefonens låda. Den här syns kanske inte ens.
        LetMapBe();
        _back = back;
    }

    /// <summary>Det som är kvar av det som var valt. Ingen svarar: de har redan gjort det.</summary>
    private void PickAgain((List<int> Groups, Sim.People.Person? Soldier, bool Scout) before)
    {
        _selectedGroups.Clear();
        _selectedGroups.AddRange(before.Groups.Where(id => id < State.Groups.Count && !State.Groups[id].IsEmpty));
        if (before.Soldier is { } p && State.People.Contains(p) && _selectedGroups.Contains(p.Group)) SelectedSoldier = p;
        World.ScoutSelected = ScoutSelected = before.Scout && _selectedGroups.Count == 0 && State.CanSendScout(Me);
    }

    // ---- Folket ----

    /// <summary>Visar en person. En egen soldat visas bland gruppens kommandon i arméfliken, för det är där man ger order.</summary>
    public void SelectPerson(int id)
    {
        if (State.People.FirstOrDefault(p => p.Id == id) is not { } p) return;
        if (p.Owner == Me && p.Group >= 0)
        {
            SelectGroups(new[] { p.Group }, p);
            SelectedSoldier = p;
            return;
        }
        SelectedBuilding = -1;
        _back = null;
        World.SetSelected(-1);
        DropGroup();
        World.SelectedPerson = SelectedPerson = p;
        World.Answer(p, VoiceMood.Picked);
        ShowPages();
        SetDrawer(true);
        if (World.PositionOf(p) is { } at) Uncover(at, WorldView.Tile / 2f);
    }

    private void ForgetPerson()
    {
        SelectedPerson = SelectedSoldier = null;
        World.SelectedPerson = null;
    }

    /// <summary>Vad hen heter.</summary>
    public string NameOf(Sim.People.Person p) => _names.Of(State, p);

    /// <summary>Kameran följer personen, eller ingen.</summary>
    public void Follow(Sim.People.Person? p)
    {
        if (Followed == p) return;
        Followed = p;
        FollowChanged?.Invoke();
    }

    /// <summary>Flyttar kameran mjukt efter den som följs. Är hen inomhus står den över huset.</summary>
    public void KeepUp(double delta)
    {
        SlideAside((float)delta);
        if (Followed is not { } p) return;
        var at = World.PositionOf(p) ?? WorldView.TileCenter(p.Tile);
        Camera.Position = Camera.Position.Lerp(Beside(at), 1 - Mathf.Exp(-6 * (float)delta));
    }

    /// <summary>Väljer en grupp och öppnar arméfliken.</summary>
    public void SelectGroup(int id) => SelectGroups(new[] { id });

    /// <summary>
    /// Väljer grupperna och öppnar arméfliken, eller släpper alla när det inte är någon. Den man klickade på svarar, annars
    /// ledaren för den grupp som kom till sist. Med ticking samlar man ihop dem i arméflikens lista, och den ligger kvar som den är.
    /// </summary>
    public void SelectGroups(IEnumerable<int> ids, Sim.People.Person? clicked = null, bool ticking = false)
    {
        var wanted = ids.Where(id => id >= 0 && id < State.Groups.Count && !State.Groups[id].IsEmpty).Distinct().ToList();
        _back = null;
        ShowTab(Tab.Army);
        // Med Sixten också vald gick varje högerklick till honom, och gruppen fick aldrig sin order.
        if (wanted.Count > 0) DropScout();
        if (clicked is not null) World.Answer(clicked, VoiceMood.Picked);
        else if (wanted.Except(_selectedGroups).Any()) World.Answer(State.Groups[wanted[^1]], VoiceMood.Picked);
        // Anfall eller Gå som väntar på ett klick gällde de förra. Låg den kvar skulle nästa högerklick bara avbryta den. Med ett finger är
        // trycket på kartan själva ordern, och där är den som förut.
        if (!Tablet.Fingers && Tools.Current is MapTools.Tool.March or MapTools.Tool.Attack && !wanted.ToHashSet().SetEquals(_selectedGroups)) Tools.Use(MapTools.Tool.None);
        _selectedGroups.Clear();
        _selectedGroups.AddRange(wanted);
        Ticking = ticking && wanted.Count > 0;
        RefreshSoon();
    }

    /// <summary>Grupperna samlas ihop i arméflikens lista, en i taget. Deras sida väntar så länge, annars flyttar den listan under fingret.</summary>
    public bool Ticking { get; private set; }

    /// <summary>En tangent till de valda grupperna: samma sak som knappen i arméfliken där den står.</summary>
    public void PressOrder(Key key) => ((ArmyPage)_pages[Tab.Army]).Press(key);

    /// <summary>De är hopsamlade: arméfliken visar sidan om dem.</summary>
    public void DoneTicking()
    {
        Ticking = false;
        RefreshSoon();
    }

    /// <summary>Den egna Sixten eller Major är vald: ett högerklick på kartan skickar honom.</summary>
    public bool ScoutSelected { get; private set; }

    public string ScoutName => Faction == Faction.Torpet ? "Sixten" : "Major";

    /// <summary>Väljer den egna katten eller hunden, från kartan eller porträttet.</summary>
    public void SelectScout()
    {
        if (State.ScoutOf(Me) is null || Player.Defeated) return;
        if (_selectedGroups.Count > 0) SelectGroups(Array.Empty<int>());
        _back = null;
        CloseBuilding();
        Tools.Use(MapTools.Tool.None);
        World.ScoutSelected = ScoutSelected = true;
        GameAudio.Instance?.Play(State.ScoutOf(Me)!.IsCat ? "jama" : "hund");
    }

    /// <summary>Den egna Sixten eller Major på kartan, så länge vi är med.</summary>
    public Mascot? Pet => Player.Defeated || State.ScoutOf(Me) is null ? null : World.Mascots.All.FirstOrDefault(m => m.Player == Me && m.Post is not null);

    public void PetIsAway() => Notify($"{ScoutName} har dragit sig tillbaka och går inte att skicka just nu.");

    public void DropScout() => World.ScoutSelected = ScoutSelected = false;

    private void DropGroup()
    {
        DropScout();
        _selectedGroups.Clear();
        if (Tools.Current is MapTools.Tool.March or MapTools.Tool.Attack) Tools.Use(MapTools.Tool.None);
    }

    private void ShowPages()
    {
        bool building = SelectedBuilding >= 0 || SelectedPerson is not null;
        _buildingPage.Visible = SelectedBuilding >= 0;
        _personPage.Visible = SelectedPerson is not null;
        foreach (var (tab, page) in _pages) page.Visible = !building && tab == Current;
        MarkTabs();
        _scroll.ScrollVertical = 0;
        RefreshSoon();
    }

    private void MarkTabs()
    {
        bool shows = DrawerOpen && SelectedBuilding < 0 && SelectedPerson is null;
        foreach (var (tab, button) in _tabButtons) button.SetChosen(shows && tab == Current);
    }

    // ---- Gårdsboken ----

    /// <summary>Ligger boken uppe?</summary>
    public bool Reading => _menu.Reading;

    /// <summary>Öppnar menyn, som Escape när inget är valt.</summary>
    public void OpenMenu()
    {
        if (!Blocked) _menu.Open();
    }

    /// <summary>Slår upp en sida i Gårdsboken. Spelet står still så länge.</summary>
    public void OpenBook(BookTopic? topic)
    {
        if (!Blocked) _menu.OpenBook(topic);
    }

    /// <summary>Översikten över hela gården (FarmPage).</summary>
    public void OpenFarm()
    {
        if (!Blocked && !IsField) _menu.OpenFarm();
    }

    /// <summary>Det B slår upp: det musen pekar på, i panelen eller på kartan, annars det valda huset. Null är där man var sist.</summary>
    public BookTopic? PointedTopic()
    {
        if (Card.Topic is { } topic) return topic;
        if (Tools.Placing is { } placing) return BookTopic.Of(placing);
        // Över panelen pekar musen inte på kartan, fast den ligger bakom.
        if (GetViewport().GuiGetHoveredControl() is null)
        {
            if ((Tokens.PersonAt(Tools.Mouse) ?? World.PersonAt(Tools.Mouse)) is { } p)
                return p.Unit >= 0 ? BookTopic.Of(Data.Units[p.Unit]) : Data.Professions.FirstOrDefault(x => x.Role == p.Role && (p.Role != Sim.People.PersonRole.Worker || x.Id == p.Profession)) is { } job ? BookTopic.Of(job) : null;
            if (World.DroppedAt(Tools.Mouse) is { } lost) return BookTopic.Of(Data.Goods[lost.Good]);
            if (Tools.HoveredHouse is { } house) return BookTopic.Of(house.Def);
        }
        return SelectedBuilding >= 0 ? BookTopic.Of(State.Buildings[SelectedBuilding].Def) : null;
    }

    /// <summary>Lägger undan verktyget, annars släpper grupperna eller stänger huset. Svarar false om inget var valt.</summary>
    public bool Cancel()
    {
        if (Tools.Current != MapTools.Tool.None) Tools.Use(MapTools.Tool.None);
        else if (_selectedGroups.Count > 0) SelectGroups(Array.Empty<int>());
        else if (ScoutSelected) DropScout();
        else if (SelectedBuilding < 0 && SelectedPerson is null && Current == Tab.Stock && (!Phone.IsOn || DrawerOpen) && ((StockPage)_pages[Tab.Stock]).CloseSheet()) return true;
        else if (SelectedBuilding >= 0 || SelectedPerson is not null || Phone.IsOn && DrawerOpen) CloseBuilding();
        else return false;
        return true;
    }

    /// <summary>Escape: stänger det som ligger överst, annars avbryter, och öppnar menyn när det inte finns något att avbryta.</summary>
    public void Escape()
    {
        if (IsDeciding) return;
        if (Ended)
        {
            _end?.PutAwayPage();
            _missionEnd?.PutAwayFarm();
            return;
        }
        if (_menu.Visible) _menu.Back();
        else if (MapOpen) ShowMap(false);
        else if (Card.IsHeld) Card.PutAway();
        else if (_gift.Close()) return;
        else if (_news.Visible) _news.Toggle();
        else if (!Cancel()) _menu.Open();
    }

    // ---- Rådet ----

    /// <summary>Handlar rådet som väntar om det här huset eller yrket, och är det inte gjort än?</summary>
    public bool IsAdvised(ConditionKind kind, int index) =>
        Advice?.Invoke() is { } advice && (kind == ConditionKind.Made && advice.Choose == index || kind == ConditionKind.Profession && advice.Recruits > 0 && Data.Professions[index].Role == Hallonkriget.Sim.People.PersonRole.Recruit || advice.Until.Any(c => c.Kind == kind && c.Index == index && !State.Meets(Me, c) && !IsGiven(c)));

    /// <summary>Ber rådet om att huset ska turas om? Det gör man med ett klick till på det valda receptet.</summary>
    public bool ShouldTakeTurns(Building b) =>
        Advice?.Invoke() is { Turns: >= 0 } advice && b.Def.Index == advice.Turns && !MyBuildings.Any(o => o.Def.Index == advice.Turns && Waiting.Recipe(o) < 0);

    /// <summary>Platsen som rådet säger att gubben ska gå till, tills han är på väg dit.</summary>
    public Place? PlaceInAdvice => Advice?.Invoke() is { } advice && advice.PlaceOf(State, Me) is { } place && !advice.IsFollowed(State, Me) ? place : null;

    /// <summary>Husen på kartan som rådet säger att man ska klicka på: där något ska väljas eller beställas.</summary>
    public IEnumerable<Building> AdvisedHouses()
    {
        // Rekryter eller utrustning som står och väntar mitt i en strid.
        if (Warns?.Invoke() is WarningKind.RecruitsReady or WarningKind.RecruitsWithoutGear)
            foreach (var b in MyBuildings)
                if (b.Id != SelectedBuilding && b.Def.Barracks && b.Stage == BuildingStage.Done && !b.IsTaken) yield return b;
        if (WarnedHouse is { } waits && waits.Id != SelectedBuilding) yield return waits;
        if (Advice?.Invoke() is not { } advice) yield break;
        foreach (var b in MyBuildings)
            if (b.Id != SelectedBuilding && b.Stage == BuildingStage.Done && !b.IsTaken && ShouldTakeTurns(b)) yield return b;
        var wanted = advice.Until.Where(c => !State.Meets(Me, c)).ToList();
        if (advice.Choose >= 0 && !wanted.Any(c => c.Kind == ConditionKind.Made)) wanted.Add(new MissionCondition(ConditionKind.Made, advice.Choose, 1));
        foreach (var c in wanted)
        foreach (var b in MyBuildings)
        {
            if (b.Id == SelectedBuilding || b.Stage != BuildingStage.Done || b.IsTaken) continue;
            bool Chosen() => (Waiting.TradesInTurn(b) && Data.Trade.Turns.Contains(c.Index)) || (Waiting.Recipe(b) is >= 0 and var i && b.Def.Recipes[i].Out.Any(a => a.Good == c.Index));
            bool here = c.Kind switch
            {
                // Det som köps görs också, men bara i Lanthandeln när inget eget hus gör det.
                ConditionKind.Made when b.Def.IsTrade => !Chosen() && b.Def.Recipes.Any(r => Catalog.AllowedFor(r, Faction) && r.Out.Any(a => a.Good == c.Index)) &&
                    !MyBuildings.Any(o => !o.Def.IsTrade && o.Def.Recipes.Any(r => r.Out.Any(a => a.Good == c.Index))),
                ConditionKind.Made => b.Def.Recipes.Count(r => r.Out.Any(a => IsUseful(a.Good))) > 1 && b.Def.Recipes.Any(r => r.Out.Any(a => a.Good == c.Index)) && !Chosen(),
                ConditionKind.Trades => b.Def.IsTrade && !Chosen(),
                ConditionKind.Equipped => b.Def.Barracks && !Waiting.Orders(b).Any(o => o.Unit == c.Index),
                _ => false,
            };
            if (here) yield return b;
        }
    }

    /// <summary>Grannens hus som uppdraget går ut på att ta, och som inte är tagna än.</summary>
    public IEnumerable<Building> Targets()
    {
        for (int i = 0; i < (Mission?.Goals.Length ?? 0); i++)
        {
            var goal = Mission!.Goals[i];
            if (goal.Kind != GoalKind.Take || State.Progress(i).Met) continue;
            foreach (var b in State.Buildings)
                if (b.Owner != Me && b.Def.Index == goal.Index && b.TakenBy != Me && b.Stage == BuildingStage.Done) yield return b;
        }
    }

    /// <summary>
    /// Platserna det gäller att hålla, i rutor, och vem som gör det: uppdragets så länge det är tid kvar, och hallonsnåret i en
    /// vanlig match. Holder är NoOwner när ingen håller den.
    /// </summary>
    public IEnumerable<(Rect2 Tiles, byte Holder)> PlacesToHold()
    {
        for (int i = 0; i < (Mission?.Goals.Length ?? 0); i++)
            if (Mission!.Goals[i] is { Kind: GoalKind.Hold } hold && !State.Progress(i).Met)
                yield return (new Rect2(hold.At.X - hold.Radius, hold.At.Y - hold.Radius, hold.Radius * 2 + 1, hold.Radius * 2 + 1), State.IsHeld(hold) ? Me : GameMap.NoOwner);
        if (State.HasThicketVictory && State.Winner < 0 && State.Thicket is { } a)
            yield return (new Rect2(a.X0, a.Y0, a.X1 - a.X0 + 1, a.Y1 - a.Y0 + 1), State.ThicketHolder);
    }

    /// <summary>
    /// Ska platserna ritas på marken? I ett uppdrag alltid. Snåret i en vanlig match först när det händer något där, när det
    /// finns soldater att skicka dit eller när man pekar på lappen: innan dess är det bara ett streck i gräset.
    /// </summary>
    public bool ShowsPlacesToHold => Mission is not null || State.ThicketHolder != GameMap.NoOwner || _thicket.IsPointedAt || _players.IsPointedAt || _selectedGroups.Count > 0 || State.Players.Any(p => p.ThicketTicks > 0);

    /// <summary>Grannarnas arméer som är på väg hit just nu.</summary>
    public IReadOnlyList<Approach> Approaching { get; private set; } = Array.Empty<Approach>();

    /// <summary>Slåss våra soldater på den del av kartan som syns?</summary>
    public bool SeesFight { get; private set; }

    /// <summary>Slåss någon av våra soldater eller gubben, i bild eller inte? Gubbens gäng räknas inte (Advisor.HoldsAdvice).</summary>
    public bool Fights { get; private set; }

    /// <summary>Också gubbens gäng. Då är det inte lugnt nog för småprat.</summary>
    private bool _anyFights;

    /// <summary>R och ett tryck på larmet: till det viktigaste som syns. Svarar false när inga larm gör det.</summary>
    public bool FollowAlarm() => _alarms.Follow();

    /// <summary>Det som står på larmen just nu.</summary>
    public string AlarmText => _alarms.Said;

    /// <summary>Låtsas att de larmen pågår (--larm).</summary>
    public void PretendAlarms(string[] keys) => _alarms.Pretended = keys;

    /// <summary>Vem eller vad som är under musen och hur det är med det, för raden vid musen.</summary>
    public (string Name, string Status, Color Color)? Hovered()
    {
        if (Tools.Current is not (MapTools.Tool.None or MapTools.Tool.Attack) || Tools.Box is not null) return null;
        var person = Tools.PersonUnder();
        if (person is { Group: >= 0 } soldier)
        {
            var g = State.Groups[soldier.Group];
            var seen = SeenOf(g);
            string who = Catalog.UnitName(Data.Units[g.Unit], State.Players[g.Owner].Faction) + (seen.Count > 1 ? $", {seen.Count}" : "");
            string? odd = PersonTexts.Odd(State, soldier);
            if (g.Owner != Me) return (who, $"{this.Whose(g.Owner)}. {odd ?? GroupStatus.MoodWord(this, g, seen)}", Style.Faded);
            var now = GroupStatus.Of(this, g);
            return (who, odd ?? now.Text, now.Color);
        }
        if (Tokens.PersonAt(Tools.Mouse) is null && MascotAt(Tools.Mouse) is { } mascot) return (mascot.Called, mascot.Doing, Style.Faded);
        if (World.Secrets?.HintAt(Tools.Mouse) is { } secret) return (secret.Name, secret.Text, Style.Faded);
        if (person is { Unit: < 0 })
        {
            string who = $"{NameOf(person)}, {NarratorLines.Small(PersonTexts.Trade(State, person))}";
            return (who, person.Owner == Me ? PersonTexts.Doing(State, person) : PersonTexts.Odd(State, person) is { } odd ? $"{this.Whose(person.Owner)}. {odd}" : this.Whose(person.Owner), Style.Faded);
        }
        if (World.DroppedAt(Tools.Mouse) is { } lost) return (Data.Goods[lost.Good].Name, "Ligger på marken. Den som kommer först tar det.", Style.Faded);
        if (State.LostThings.FirstOrDefault(l => l.Tile == Tools.Hover) is { } thing && Eyes.Sees(thing.Tile))
            return (Data.Heroes.Pocket[thing.Thing].Name, "Ligger på marken. Den som kommer först av gubbarna, Sixten och Major tar det.", Style.Faded);
        if (State.Slings.FirstOrDefault(s => s.Tile == Tools.Hover) is { } sling && Eyes.Sees(sling.Tile))
            return (Data.Heroes.Abilities.First(t => t.Kind == Sim.Data.TrickKind.Sling).Name, $"{(sling.Owner == Me ? "Vår" : this.Whose(sling.Owner))}. {GroupStatus.Seconds((sling.Until - State.TickCount + GameState.TicksPerSecond - 1) / GameState.TicksPerSecond)} kvar.", Style.Faded);
        if (Tools.HoveredHouse is null && State.Places.FirstOrDefault(p => Alarms.Apart(p.Tile, Tools.Hover) <= 1) is { } place)
            return (place.Def.Name, $"{(place.Flag == Sim.Map.GameMap.NoOwner ? "Ingen har tagit den." : place.Flag == Me ? "Vår vimpel." : $"{this.Whose(place.Flag)} vimpel.")} {Catalog.Describe(Data, place.Def, Faction, shortly: true)}", Style.Faded);
        if (Tools.HoveredHouse is not { Def.IsWall: false } b || b.Id == SelectedBuilding) return null;
        var (status, color) = _buildingPage.Status(b);
        string more = b.Owner == Me ? _buildingPage.Why(b) : string.Join(" ", new[] { _buildingPage.LastSeen(b), _selectedGroups.Count > 0 && !TakesHouses && Tools.EnemyHouseAt(Tools.Hover) is not null ? TakesNoHouses : _buildingPage.Stakes(b) }.Where(line => line.Length > 0));
        return (b.Def.Name, more.Length > 0 ? $"{status}. {more}" : status, color);
    }

    /// <summary>De i gruppen som syns. Av en egen är det alla, och av grannens dem som någon av oss ser.</summary>
    public IReadOnlyList<Sim.People.Person> SeenOf(Group g) => State.People.Where(p => p.Group == g.Id && p.Unit >= 0 && (g.Owner == Me || Eyes.Sees(p))).ToList();

    /// <summary>Sixten eller Major under musen. Långt ifrån behöver man inte pricka dem på pixeln.</summary>
    public Mascot? MascotAt(Vector2 world) => Tokens.PetAt(world) ?? World.Mascots.At(world, Mathf.Max(24, 13 / Camera.Zoom.X));

    /// <summary>Är det redan gjort men inte kört, i paus?</summary>
    private bool IsGiven(MissionCondition c) => c.Kind switch
    {
        ConditionKind.Placed => Waiting.Houses.Any(h => h.Def.Index == c.Index),
        ConditionKind.Profession => MyBuildings.Any(b => b.Def.School is not null && Waiting.Queue(b).Any(p => p.Index == c.Index)),
        _ => false,
    };

    /// <summary>Handlar rådet om att dra en stig?</summary>
    public bool IsPathAdvised => Advice?.Invoke() is { PathTo: >= 0 };

    /// <summary>Handlar rådet om att grusa en stig?</summary>
    public bool IsGravelAdvised => Advice?.Invoke() is { } advice && advice.Until.Any(c => c.Kind == ConditionKind.Gravel && !State.Meets(Me, c));

    /// <summary>
    /// Ligger det rådet handlar om på en annan flik är fliken inringad. På en telefon går lådan in när man har valt ett hus eller ett
    /// verktyg. Då är det på kartan man ska trycka, inte på fliken en gång till.
    /// </summary>
    private void CircleTab()
    {
        Tab? wanted = null;
        if (!(Phone.IsOn && Tools.Current != MapTools.Tool.None) && Advice?.Invoke() is { } advice)
        {
            if (advice.PathTo >= 0) wanted = Tab.Build;
            else if (advice.Recruits > 0) wanted = Tab.People;
            foreach (var c in advice.Until)
                if (wanted is null && !State.Meets(Me, c) && !IsGiven(c))
                    wanted = c.Kind switch { ConditionKind.Placed or ConditionKind.Gravel => Tab.Build, ConditionKind.Profession => Tab.People, ConditionKind.Traps => Tab.Army, ConditionKind.Blocked => Tab.Stock, _ => null };
        }
        foreach (var (tab, button) in _tabButtons) button.Circled = tab == wanted && !(SelectedBuilding < 0 ? tab == Current && DrawerOpen : tab == Tab.People && State.Buildings[SelectedBuilding].Def.School is not null);
    }

    // ---- Det sidorna behöver ----

    public void Submit(CommandType type, int a = 0, int b = 0, int c = 0)
    {
        if (IsReplay)
        {
            Notify("Det här är en repris. Den går bara att titta på.");
            return;
        }
        Match.Submit(type, a, b, c);
        Waiting.Add(type, a, b, c);
        RefreshSoon();
    }

    public IEnumerable<Building> MyBuildings => State.Buildings.Where(b => b.Owner == Me && b.Stage != BuildingStage.Ruined);

    /// <summary>De egna husen utan arbetare, och om någon är på väg dit.</summary>
    public List<(Building House, bool IsComing)> Vacant() =>
        Staffing.Vacant(State, Me, MyBuildings.Where(b => b.Def.School is not null).SelectMany(b => Waiting.Queue(b).Select(trade => (b, trade))));

    public IEnumerable<Group> MyGroups => State.Groups.Where(g => g.Owner == Me && !g.IsEmpty);

    /// <summary>Finns huset i den här matchen: går det att bygga, eller står det redan på gården?</summary>
    public bool InPlay(BuildingDef def) => def.AllowedFor(Faction) &&
        (Mission is null || State.IsUnlocked(Me, def) || State.Buildings.Any(b => b.Owner == Me && b.Def == def));

    /// <summary>Kan varan komma till gården och göra nytta? I ett uppdrag räknas bara husen och enheterna som är med.</summary>
    public bool IsUseful(int good) => Catalog.IsUseful(Data, good, Faction) && (Mission is null || InStorage(good) > 0 || (CanGet(good) && Data.Buildings.Any(b => InPlay(b) &&
        (b.Cost.Any(c => c.Good == good) || (b.Barracks ? State.IsGear(Me, good) : Catalog.UsesGood(Data, b, good, Faction))))));

    /// <summary>Finns varan, eller gör något av husen i matchen den?</summary>
    public bool CanGet(int good) => Mission is null || InStorage(good) > 0 ||
        Data.Buildings.Any(b => InPlay(b) && b.Recipes.Any(r => Catalog.AllowedFor(r, Faction) && r.Out.Any(a => a.Good == good)));

    /// <summary>Hur mycket av varan som ligger i stugan och bodarna.</summary>
    public int InStorage(int good) => Idleness.InStorage(State, Me, good);

    /// <summary>Finns varan ingenstans på gården, varken i ett förråd eller färdig vid ett hus?</summary>
    public bool IsGone(int good) => !State.Buildings.Any(b => b.Owner == Me && !b.IsTaken && b.OutputCount(good) > 0);

    /// <summary>
    /// Har gården med varan att göra än: ligger den i ett förråd, eller finns ett hus som gör den eller gör något av den? De
    /// andra visas små, sist, så att det som finns går att hitta. Det alla börjar med har sin plats även när det är slut.
    /// </summary>
    public bool IsAround(int good) => InStorage(good) > 0 || Catalog.Basics.Contains(Data.Goods[good].Id) || MyBuildings.Any(b => b.Stage == BuildingStage.Done && Doing(b).Any(r =>
        r.In.Concat(r.Out).Any(a => a.Good == good)));

    /// <summary>Recepten huset håller på med: i handeln bara bytet som är valt.</summary>
    private IEnumerable<Recipe> Doing(Building b) => b.Def.Recipes.Where((r, i) => b.Def.IsTrade ? i == Waiting.Recipe(b) : Catalog.AllowedFor(r, Faction));

    /// <summary>
    /// Det som ligger i förrådet och inte är lovat bort: byggena som pågår och husen som väntar i paus ska ha sitt först. Det
    /// som en bärare redan har i famnen är taget ur förrådet.
    /// </summary>
    public int ToSpare(int good)
    {
        int promised = 0;
        foreach (var b in MyBuildings)
            if (b.Stage == BuildingStage.Construction) promised += b.MaterialNeeded(good);
        foreach (var d in State.Deliveries)
            if (d.Good == good && d.PickedUp && d.To >= 0 && State.Buildings[d.To] is { Stage: BuildingStage.Construction } site && site.Owner == Me) promised -= d.Count;
        foreach (var (def, _) in Waiting.Houses) promised += def.Cost.Where(c => c.Good == good).Sum(c => c.Count);
        return Math.Max(0, InStorage(good) - Math.Max(0, promised));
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

    /// <summary>Syns platsen på skärmen, bredvid panelen?</summary>
    public bool Sees(Vector2 world)
    {
        var at = GetViewport().GetCanvasTransform() * Lay.Point(world);
        var screen = GetViewport().GetVisibleRect().Size;
        return at.X > MapLeft && at.X < screen.X && at.Y > 0 && at.Y < screen.Y;
    }

    /// <summary>Syns platsen när kameran är där den just ställdes? Sees frågar bilden som den ritades sist.</summary>
    public bool Shows(Vector2 world) => new Rect2(MapLeft, 0, ScreenSize.X - MapLeft, ScreenSize.Y).HasPoint(OnScreen(world));

    /// <summary>Punkten på marken under en punkt på skärmen, och tvärtom, med kameran där den är nu.</summary>
    public Vector2 GroundAt(Vector2 screen) => Lay.Ground(Camera.Position + (screen - ScreenSize / 2) / Camera.Zoom.X);
    public Vector2 OnScreen(Vector2 ground) => (Lay.Point(ground) - Camera.Position) * Camera.Zoom.X + ScreenSize / 2;
    public Vector2 ScreenSize => GetViewport().GetVisibleRect().Size;

    /// <summary>En annan vy av kartan: minikartan har flyttat kameran.</summary>
    public void LookAt(Vector2 world)
    {
        Follow(null);
        LetMapBe();
        Camera.Position = Beside(world);
    }

    /// <summary>Visar en plats som en tangent har bett om. Syns hela kartan flyttar sig inget, och då får platsen en ring.</summary>
    public void GoTo(Vector2 world)
    {
        LookAt(world);
        Tokens.Ring(world);
    }

    /// <summary>Kamerans plats när punkten ska vara mitt i det som syns bredvid panelen.</summary>
    private Vector2 Beside(Vector2 world) => Lay.Point(world) - new Vector2(MapLeft / 2 / Camera.Zoom.X, 0);
}
