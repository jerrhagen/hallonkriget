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

namespace Hallonkriget.Game.Ui;

/// <summary>
/// Gränssnittet: sätter ihop delarna och håller reda på vad som är valt. Panelen till vänster har
/// minikartan överst och under den fyra flikar; ett valt hus ersätter flikens innehåll. Delarna:
///
///     Minimap, TopBar, GameMenu, Card               de fasta delarna och rutan med förklaringar
///     Narrator, NewsPanel, NarratorLines            berättaren, loggen och texterna i data/berattaren.json
///     BuildPage, StockPage, PeoplePage, ArmyPage    flikarna
///     BuildingPage                                  ett valt hus
///     MapTools, MapOverlay                          det man gör på kartan
///     GroupStatus, Alarms                           vad en grupp gör och varför den står still, och var det är bråttom
///     Waiting                                       kommandon som är givna men inte körda, så att de syns i paus
///     ReplayBar                                     i en repris: farten, tiden och vems ögon man ser med
///     NetSign, PlayersNote, GiftBox, ChatBox        mot andra: förbindelsen, vilka som är med, varor till en lagkamrat, pratet
///     MapMarks, Farms                               namnen vid arméerna och det någon pekar på, och vad gårdarna kallas
///     EndMoment                                     ögonblicket före slutet: kameran går till platsen där det avgjordes
///     EndScene, DiaryPage                           slutscenen, och uppslaget i dagboken
///     MatchMemory, DiaryWriter                      det som hände under matchen, och raderna om det (data/dagboken.json)
///     BookPage, BookArticle, ChainView              Gårdsboken: bladet, sidorna och kedjorna (sim/Handbook)
///     GoalNote, MissionEnd                          kampanjen: målen under spelet och beskedet efter ett uppdrag
///     ThicketNote                                   läget vid hallonsnåret i en vanlig match
///     Style, Icons, Widgets, Catalog                utseende, ikoner, byggstenar, namn och ordning
///
/// Utanför matchen: MainMenu och MenuPicture är huvudmenyn, MenuPages, LobbyPage och MenuWidgets dess sidor
/// (Inställningar och Ladda används också i GameMenu), Settings, SaveFiles och MatchChoice det de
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

    /// <summary>Så mycket av skärmens högra kant tar lappen om hallonsnåret, eller noll när den inte finns.</summary>
    public float CornerWidth => _thicket is { Visible: true } note ? note.Size.X + 12 : _players is { Visible: true } names ? names.Size.X + 12 : 0;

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

    /// <summary>Allt som ligger över kartan. Går undan medan Gårdsboken är uppe, för den tar samma plats.</summary>
    private readonly Control _overMap = new() { Name = "Over kartan", MouseFilter = Control.MouseFilterEnum.Ignore };
    private GameMenu _menu = null!;
    private Narrator _narrator = null!;
    private NewsPanel _news = null!;
    private NetSign _notice = null!;
    private PlayersNote _players = null!;
    private GiftBox _gift = null!;
    private ChatBox _chat = null!;
    private GoalNote _goals = null!;
    private ThicketNote _thicket = null!;
    private MapOverlay? _overlay;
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

    /// <summary>Namnen och pekningarna på kartan, när flera spelar.</summary>
    public MapMarks? Marks { get; private set; }

    public GameState State => Match.State;
    public GameData Data => Match.Data;
    public byte Me => Match.LocalPlayer;
    public Player Player => State.Players[Me];
    public Faction Faction => Player.Faction;

    public Tab Current { get; private set; }
    public int SelectedBuilding { get; private set; } = -1;

    /// <summary>De valda grupperna, i den ordning de valdes.</summary>
    public IReadOnlyList<int> SelectedGroups => _selectedGroups;
    private readonly List<int> _selectedGroups = new();

    /// <summary>Spara till och ladda från en fil; sätts av scenen, liksom det som lämnar matchen.</summary>
    public Action<string>? SaveRequested, LoadRequested;
    /// <summary>I en repris: hoppa till ett tick, och se med någon annans ögon. Scenen byter då gården mot en ny.</summary>
    public Action<int>? JumpRequested;
    public Action<byte>? EyesRequested;

    /// <summary>En repris: allt går att titta på och inget går att ändra.</summary>
    public bool IsReplay => Match is ReplayMatch;

    public Action? LeaveRequested, QuitRequested, AgainRequested, LobbyRequested;

    /// <summary>Det berättaren säger, för den som spelar genom Regi.cs.</summary>
    public event Action<string>? Spoken;

    /// <summary>Rådet som väntar på att bli följt, från rådgivaren.</summary>
    public Func<Lesson?>? Advice;

    /// <summary>Det rådgivaren just har varnat för, eller null.</summary>
    public Func<WarningKind?>? Warns;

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

    public Hud()
    {
        Layer = 5;
        Tools = new MapTools(this);
        Tools.Changed += RefreshSoon;
        Card = new Card(this);
    }

    /// <summary>Kopplar gränssnittet till en match. Görs om när ett sparat spel laddas.</summary>
    public void Attach(IMatch match, WorldView world, Camera2D camera)
    {
        (Match, World, Camera) = (match, world, camera);
        // Vyn ritar kritringarna och läser samma lista som sidorna.
        World.SelectedGroups = _selectedGroups;
        SelectedBuilding = -1;
        _selectedGroups.Clear();
        Waiting.Attach(match);
        Tools.Reset();
        CloseEnd();
        _watching = false;
        if (_overlay is not null && IsInstanceValid(_overlay)) _overlay.QueueFree();
        _overlay = new MapOverlay(this);
        World.AddChild(_overlay);
        if (Marks is not null && IsInstanceValid(Marks)) Marks.QueueFree();
        World.AddChild(Marks = new MapMarks(this));
        if (_minimap is null) BuildLayout();
        if (IsReplay && Current == Tab.Build) Current = Tab.Stock;
        _gift.Close();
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
        var stack = new VBoxContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill }.Fill();
        _scroll.Rolling(stack).GetVScrollBar().CustomMinimumSize = new Vector2(14, 0);
        // Arméflikens lista fyller det som blir över på höjden.
        stack.GetParent<Control>().SizeFlagsVertical = Control.SizeFlags.ExpandFill;
        column.AddChild(new Fitted(_scroll, stack) { SizeFlagsVertical = Control.SizeFlags.ExpandFill });
        _buildingPage = new BuildingPage(this) { Visible = false };
        foreach (var page in _pages.Values) stack.AddChild(page);
        stack.AddChild(_buildingPage);

        _menu = new GameMenu(this) { Name = "Meny" };
        _narrator = new Narrator(this) { Name = "Berattare" };
        _narrator.Spoken += line => Spoken?.Invoke(line);
        _news = new NewsPanel(this, _narrator) { Name = "Logg" };
        _bar = new TopBar(this, _menu, _news) { Name = "Overst", Position = new Vector2(PanelWidth, 0) };
        _notice = new NetSign(this) { Name = "Besked" };
        _gift = new GiftBox(this) { Name = "Lass" };
        _players = new PlayersNote(this, _gift) { Name = "Spelare" };
        _chat = new ChatBox(this) { Name = "Prat" };
        _goals = new GoalNote(this) { Name = "Mal" };
        _thicket = new ThicketNote(this) { Name = "Snaret" };
        _overMap.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        _overMap.With(new MapHint(this) { Name = "Varfor" }, _goals, _thicket, _players, _gift, _chat, new ReplayBar(this) { Name = "Repris" }, _narrator, _news, _bar, _notice);
        root.With(_overMap, _menu, Card);

        GetTree().Root.SizeChanged += OnWindowResized;
        Settings.Changed += OnWindowResized;
    }

    private void AddTab(HBoxContainer tabs, Tab tab, string symbol, string name, string key, Page page)
    {
        // Folket på Storgården är inga pysslingar.
        var b = (tab == Tab.People && Faction == Faction.Storgarden ? IconButton.WithPicture(Icons.Folk(Faction, 38), 52, Style.TabButton)
            : new IconButton(Icons.Symbol(symbol), 52, Style.TabButton) { IconSize = 38 }).Fill();
        b.OnPress(() => ShowTab(tab));
        Card.Explain(b, c => c.Title($"{name} ({key})"));
        tabs.AddChild(b);
        _tabButtons[tab] = b;
        // Byggfliken är bara till för den som spelar.
        b.Visible = tab != Tab.Build || !IsReplay;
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

    public override void _Process(double delta)
    {
        if (Match is null || IsDeciding) return;
        _overMap.Visible = !Reading;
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
        _bar.Refresh();
        _news.Refresh();
        _notice.Refresh();
        _goals.Refresh();
        _thicket.Refresh();
        _players.Refresh();
        _gift.Refresh();
        Approaching = Lookout.Approaching(State, Me);
        _minimap.Refresh();
        SeesFight = Alarms.Fighters(this).Any(p => World.PositionOf(p) is { } at && Sees(at));
        CircleTab();
        if (SelectedBuilding >= 0 && State.Buildings[SelectedBuilding].Demolished) CloseBuilding();
        if (SelectedBuilding >= 0) _buildingPage.Refresh();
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
            var last = State.People.FirstOrDefault(p => State.HasWon(p.Owner) && p.Unit >= 0 && !p.Inside && State.IsAtThicket(p.Tile))?.Tile ?? new TilePoint((a.X0 + a.X1) / 2, (a.Y0 + a.Y1) / 2);
            string said = _narrator.Lines.Say(State.HasWon(Me) ? "avgorandet_snaret_vinst" : "avgorandet_snaret_forlust", 0, ("tid", Catalog.Clock(State.TickCount).Split(' ')[1].Replace(':', '.')));
            Decide(last, Show);
            _narrator.Announce(State.TickCount, said, last);
            return;
        }
        // Den som föll sist är den det handlar om.
        var loser = State.Players.Where(p => p.Defeated).MaxBy(p => p.DefeatedAt);
        if (_end is not null || loser is null || Match.Memory.BlowTo(loser.Id) is not { } blow)
        {
            Show();
            return;
        }
        string key = !State.AreEnemies(loser.Id, Me) ? "avgorandet_forlust" : State.HasWon(Me) ? "avgorandet_vinst" : "avgorandet_andra";
        if (key != "avgorandet_andra" && blow.House is null) key += "_man";
        string line = _narrator.Lines.Say(key, blow.Tick / GameState.TicksPerSecond, ("tid", Catalog.Clock(blow.Tick).Split(' ')[1].Replace(':', '.')), ("plats", blow.Place),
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
        // Allt utom berättaren går undan, och kommer tillbaka som det var.
        var hidden = _narrator.GetParent().GetChildren().OfType<Control>().Where(c => c != _narrator && c.Visible).ToList();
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
        GameAudio.Instance?.Play("klick");
        if (group >= 0) World.Answer(State.Groups[group]);
    }

    /// <summary>Ett besked överst på skärmen, som att spelet är sparat.</summary>
    public void Notify(string line) => _narrator.Notify(line);

    // ---- Vad som är valt ----

    public void ShowTab(Tab tab)
    {
        Current = tab;
        SelectedBuilding = -1;
        World.SetSelected(-1);
        if (tab != Tab.Army) DropGroup();
        // Byggflikens verktyg hör till den: den som har gått vidare ska inte råka ställa ut ett hus.
        if (tab != Tab.Build && Tools.Current is MapTools.Tool.Build or MapTools.Tool.Path or MapTools.Tool.Demolish) Tools.Use(MapTools.Tool.None);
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

    /// <summary>Öppnar huset med rivknappen redan tryckt en gång.</summary>
    public void AskToDemolish(int id)
    {
        SelectBuilding(id);
        _buildingPage.AskToDemolish();
    }

    /// <summary>Stänger det valda huset och visar fliken igen.</summary>
    public void CloseBuilding()
    {
        if (SelectedBuilding >= 0) ShowTab(Current);
    }

    /// <summary>Väljer en grupp och öppnar arméfliken.</summary>
    public void SelectGroup(int id) => SelectGroups(new[] { id });

    /// <summary>Väljer grupperna och öppnar arméfliken, eller släpper alla när det inte är någon.</summary>
    public void SelectGroups(IEnumerable<int> ids)
    {
        var wanted = ids.Where(id => id >= 0 && id < State.Groups.Count && !State.Groups[id].IsEmpty).Distinct().ToList();
        ShowTab(Tab.Army);
        _selectedGroups.Clear();
        _selectedGroups.AddRange(wanted);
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
        if (SelectedBuilding >= 0) CloseBuilding();
        Tools.Use(MapTools.Tool.None);
        World.ScoutSelected = ScoutSelected = true;
    }

    public void DropScout() => World.ScoutSelected = ScoutSelected = false;

    private void DropGroup()
    {
        DropScout();
        _selectedGroups.Clear();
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

    // ---- Gårdsboken ----

    /// <summary>Ligger boken uppe?</summary>
    public bool Reading => _menu.Reading;

    /// <summary>Slår upp en sida i Gårdsboken. Spelet står still så länge.</summary>
    public void OpenBook(BookTopic? topic)
    {
        if (!Blocked) _menu.OpenBook(topic);
    }

    /// <summary>Det B slår upp: det musen pekar på, i panelen eller på kartan, annars det valda huset. Null är där man var sist.</summary>
    public BookTopic? PointedTopic()
    {
        if (Card.Topic is { } topic) return topic;
        if (Tools.Placing is { } placing) return BookTopic.Of(placing);
        // Över panelen pekar musen inte på kartan, fast den ligger bakom.
        if (GetViewport().GuiGetHoveredControl() is null)
        {
            if (World.PersonAt(Tools.Mouse) is { } p)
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
        else if (SelectedBuilding >= 0) CloseBuilding();
        else return false;
        return true;
    }

    /// <summary>Escape: stänger det som ligger överst, annars avbryter, och öppnar menyn när det inte finns något att avbryta.</summary>
    public void Escape()
    {
        if (IsDeciding || _end is not null || _missionEnd is not null) return;
        if (_menu.Visible) _menu.Back();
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

    /// <summary>Husen på kartan som rådet säger att man ska klicka på: där något ska väljas eller beställas.</summary>
    public IEnumerable<Building> AdvisedHouses()
    {
        // Rekryter eller utrustning som står och väntar mitt i en strid.
        if (Warns?.Invoke() is WarningKind.RecruitsReady or WarningKind.RecruitsWithoutGear)
            foreach (var b in MyBuildings)
                if (b.Id != SelectedBuilding && b.Def.Barracks && b.Stage == BuildingStage.Done && !b.IsTaken) yield return b;
        if (Advice?.Invoke() is not { } advice) yield break;
        foreach (var b in MyBuildings)
            if (b.Id != SelectedBuilding && b.Stage == BuildingStage.Done && !b.IsTaken && ShouldTakeTurns(b)) yield return b;
        var wanted = advice.Until.Where(c => !State.Meets(Me, c)).ToList();
        if (advice.Choose >= 0 && !wanted.Any(c => c.Kind == ConditionKind.Made)) wanted.Add(new MissionCondition(ConditionKind.Made, advice.Choose, 1));
        foreach (var c in wanted)
        foreach (var b in MyBuildings)
        {
            if (b.Id == SelectedBuilding || b.Stage != BuildingStage.Done || b.IsTaken) continue;
            bool Chosen() => Waiting.Recipe(b) is >= 0 and var i && b.Def.Recipes[i].Out.Any(a => a.Good == c.Index);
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

    /// <summary>Namnet på gruppen eller huset under musen och hur det är med den, för raden vid musen.</summary>
    public (string Name, string Status, Color Color)? Hovered()
    {
        if (Tools.Current is not (MapTools.Tool.None or MapTools.Tool.Attack) || Tools.Box is not null) return null;
        if (World.PersonAt(Tools.Mouse) is { Role: Hallonkriget.Sim.People.PersonRole.Soldier, Group: >= 0 } soldier)
        {
            var g = State.Groups[soldier.Group];
            string who = Catalog.UnitName(Data.Units[g.Unit], State.Players[g.Owner].Faction) + (g.Members.Count > 1 ? $", {g.Members.Count}" : "");
            if (g.Owner != Me) return (who, Odd(soldier) is { } odd ? $"{this.Whose(g.Owner)}. {odd}" : this.Whose(g.Owner), Style.Faded);
            var now = GroupStatus.Of(this, g);
            return (who, Odd(soldier) ?? now.Text, now.Color);
        }
        if (MascotAt(Tools.Mouse) is { } mascot) return (mascot.Called, mascot.Doing, Style.Faded);
        if (World.PersonAt(Tools.Mouse) is { Unit: < 0 } person && Odd(person) is { } why) return (NameOf(person), why, Style.Faded);
        if (World.DroppedAt(Tools.Mouse) is { } lost) return (Data.Goods[lost.Good].Name, "Ligger på marken. Den som kommer först tar det.", Style.Faded);
        if (Tools.HoveredHouse is not { Def.IsWall: false } b || b.Id == SelectedBuilding) return null;
        var (status, color) = _buildingPage.Status(b);
        return (b.Def.Name, status, color);
    }

    /// <summary>Varför någon beter sig konstigt just nu, eller null när hen inte gör det.</summary>
    private string? Odd(Sim.People.Person p) => p.Pause switch
    {
        Sim.People.PauseKind.Pipe => $"Röker en pipa. Klar om {p.PauseTicks / 10 + 1} sekunder. Han står i vägen.",
        Sim.People.PauseKind.Potato => "Suggan äter potatis. Det går inte att resonera med henne.",
        Sim.People.PauseKind.Nap => "Sover på stående fot. På för dåligt humör för att vara vaken.",
        Sim.People.PauseKind.CatOnTable => "Väntar. Det sitter en katt på bordet.",
        _ when State.IsInChurch(p) => "Kyrktid. Slår ingen förrän klockorna har tystnat.",
        _ when State.IsHappy(p) => "Bär pannkakor. Går långsamt och är lycklig.",
        _ when p.Job == Sim.People.PersonJob.Scared => "Blev skrämd och springer.",
        _ => null,
    };

    private string NameOf(Sim.People.Person p) => p.Role switch
    {
        Sim.People.PersonRole.Carrier => "Bärare",
        Sim.People.PersonRole.Laborer => "Hantlangare",
        Sim.People.PersonRole.Recruit => "Rekryt",
        _ => Data.Professions.FirstOrDefault(j => j.Id == p.Profession)?.Name ?? "",
    };

    /// <summary>Sixten eller Major under musen. Långt ifrån behöver man inte pricka dem på pixeln.</summary>
    public Mascot? MascotAt(Vector2 world) => World.Mascots.At(world, Mathf.Max(24, 13 / Camera.Zoom.X));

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

    /// <summary>Ligger det rådet handlar om på en annan flik är fliken inringad.</summary>
    private void CircleTab()
    {
        Tab? wanted = null;
        if (Advice?.Invoke() is { } advice)
        {
            if (advice.PathTo >= 0) wanted = Tab.Build;
            else if (advice.Recruits > 0) wanted = Tab.People;
            foreach (var c in advice.Until)
                if (wanted is null && !State.Meets(Me, c) && !IsGiven(c))
                    wanted = c.Kind switch { ConditionKind.Placed or ConditionKind.Gravel => Tab.Build, ConditionKind.Profession => Tab.People, ConditionKind.Traps => Tab.Army, ConditionKind.Blocked => Tab.Stock, _ => null };
        }
        foreach (var (tab, button) in _tabButtons) button.Circled = tab == wanted && !(SelectedBuilding < 0 ? tab == Current : tab == Tab.People && State.Buildings[SelectedBuilding].Def.School is not null);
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

    /// <summary>Syns platsen på skärmen, bredvid panelen?</summary>
    public bool Sees(Vector2 world)
    {
        var at = GetViewport().GetCanvasTransform() * world;
        var screen = GetViewport().GetVisibleRect().Size;
        return at.X > PanelWidth && at.X < screen.X && at.Y > 0 && at.Y < screen.Y;
    }

    /// <summary>En annan vy av kartan: minikartan har flyttat kameran.</summary>
    public void LookAt(Vector2 world) =>
        Camera.Position = world - new Vector2(PanelWidth / 2 / Camera.Zoom.X, 0);
}
