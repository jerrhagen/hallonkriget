using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Hallonkriget.Game.View;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Handbook;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Game.Ui;

/// <summary>
/// Gårdsboken: handboken inne i spelet. Fem flikar, till vänster bilderna av allt på fliken och till höger sidan om det valda
/// (BookArticle). Allt som har en egen sida går att klicka på, så att en kedja går att följa från hus till hus, och Tillbaka går
/// samma väg hem. Innehållet är sim/Handbook, detsamma som i det tryckta häftet.
///
/// Boken är ett blad i menyn (GameMenu, MainMenu). I spelet öppnas den också med knappen överst, med B och med skift och klick
/// på ett hus i byggfliken.
/// </summary>
public partial class BookPage : Sheet
{
    private const float Widest = 960, Tallest = 684;

    private static Book? _book;

    /// <summary>Uppslaget som var framme när boken stängdes.</summary>
    private static BookTopic? _last;

    /// <summary>Handboken, läst en gång.</summary>
    public static Book Read(GameData data) => _book?.Data == data ? _book : _book = Book.Read(data, GameFiles.ReadText);

    private readonly GameData _data;
    private readonly Faction? _faction;
    private readonly Action _close;
    private readonly Dictionary<BookTab, Button> _tabs = new();
    private readonly Dictionary<BookTopic, Button> _entries = new();
    private readonly Stack<BookTopic> _way = new();
    private readonly Button _back = MenuParts.Button("Tillbaka", Phone.Tall(32));
    private readonly VBoxContainer _index = new();
    private readonly VBoxContainer _article = new();
    private readonly ScrollContainer _indexScroll = new() { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
    private readonly ScrollContainer _articleScroll = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled }.Fill();
    private readonly Card.NameTag _tag = new() { TopLevel = true };
    private float _cell;

    /// <summary>Så många bilder i rad till vänster. Med stort gränssnitt färre, så att kedjorna till höger får plats.</summary>
    private int _columns = 8;
    private int _gap = 20;
    private BookTab? _shownTab;
    private BookTopic _topic;

    /// <summary>Är platserna, och gubbens kamrater, med i matchen? I huvudmenyn är de det, för så börjar valet.</summary>
    public bool WithPlaces { get; }

    /// <summary>faction är spelarens läger, eller null i huvudmenyn: då visas det som gäller för båda. onField: på ett slagfält finns inga hus, så den som inte har läst något än börjar bland soldaterna. places: är platserna med i matchen? Annars nämns inte gubbens kamrater.</summary>
    public BookPage(GameData data, Faction? faction, BookTopic? topic, Action close, bool onField = false, bool places = true) : base("Gårdsboken", 0, close)
    {
        (_data, _faction, _close, WithPlaces) = (data, faction, close, places);
        _topic = topic ?? _last ?? First(onField ? BookTab.Army : BookTab.Houses);
    }

    public override void _Ready()
    {
        // På en stor skärm är boken lika stor som i det lilla fönstret; med stort gränssnitt blir den det som får plats.
        var room = GetViewportRect().Size;
        // På en telefon ligger ingen panel bredvid medan man läser, och bladet står mitt på skärmen, fritt från kameran.
        float beside = Phone.IsOn ? 2 * Mathf.Max(Phone.Left, Phone.Right) : Hud.PanelWidth;
        CustomMinimumSize = new Vector2(Mathf.Min(Widest, room.X - beside - 16), Mathf.Min(Tallest, room.Y - 20));
        _cell = Phone.Tall(CustomMinimumSize.X > 900 ? 42 : 36);
        bool narrow = CustomMinimumSize.X < 760;
        // En telefon i 16:9 med det största gränssnittet. Då tar flikarna och knapparna hela raden överst.
        bool tiny = CustomMinimumSize.X < 670;
        if (narrow) (_columns, _gap) = (tiny ? 5 : 6, 12);
        // Listan är lika bred på telefonen, med färre och större bilder i rad.
        if (Phone.IsOn) _columns = tiny ? 4 : narrow ? 5 : 6;

        var top = (HBoxContainer)Rows.GetChild(0);
        // Bladets eget namn är skrivet med spelets vanliga bokstäver.
        var name = BookText.Title(tiny ? "" : "Gårdsboken").Fill();
        top.GetChild(0).Free();
        top.With(name);
        top.MoveChild(name, 0);
        var tabs = new HBoxContainer { SizeFlagsVertical = SizeFlags.ShrinkCenter };
        tabs.AddThemeConstantOverride("separation", 3);
        foreach (var (tab, label) in new[] { (BookTab.Houses, "Hus"), (BookTab.Goods, "Varor"), (BookTab.Folk, "Folk"), (BookTab.Army, "Armé"), (BookTab.Advice, "Råd") })
        {
            var b = MenuParts.Button(label, Phone.Tall(32));
            b.CustomMinimumSize = new Vector2(narrow ? 72 : 84, Phone.Tall(32));
            b.OnPress(() => Open(First(tab)));
            tabs.AddChild(_tabs[tab] = b);
        }
        top.AddThemeConstantOverride("separation", narrow ? 12 : 16);
        top.With(tabs, _back);
        top.MoveChild(tabs, 1);
        top.MoveChild(_back, 2);
        // Tillbaka tar sin plats också när det inte finns något att gå tillbaka till, så att inget flyttar sig.
        _back.OnPress(() => Show(_way.Pop()));

        float index = _columns * (_cell + 3) - 3 + ControlExtensions.BarWidth + 3;
        _indexScroll.CustomMinimumSize = new Vector2(index, 0);
        _index.AddThemeConstantOverride("separation", 4);
        _article.AddThemeConstantOverride("separation", 12);
        var body = new HBoxContainer { SizeFlagsVertical = SizeFlags.ExpandFill };
        body.AddThemeConstantOverride("separation", _gap);
        Rows.AddChild(body.With(_indexScroll.Rolling(_index.Fill()), _articleScroll.Rolling(_article.Fill())));
        AddChild(_tag);
        Show(_topic);
        Current = this;
    }

    public override void _ExitTree()
    {
        _last = _topic;
        if (Current == this) Current = null;
    }

    /// <summary>Slår upp en sida. Den som var framme går att komma tillbaka till.</summary>
    public void Open(BookTopic topic)
    {
        if (topic == _topic) return;
        _way.Push(_topic);
        Show(topic);
    }

    private void Show(BookTopic topic)
    {
        _topic = topic;
        _back.Disabled = _way.Count == 0;
        _tag.Visible = false;
        if (_shownTab != topic.Tab) BuildIndex(topic.Tab);
        foreach (var (tab, b) in _tabs) MenuParts.SetChosen(b, tab == topic.Tab);
        foreach (var (entry, b) in _entries) MenuParts.SetChosen(b, entry == topic);
        _article.Clear();
        float width = CustomMinimumSize.X - 36 - _indexScroll.CustomMinimumSize.X - _gap - ControlExtensions.BarWidth - 3;
        new BookArticle(this, _data, Read(_data), _faction, _article, width).Write(topic);
        _articleScroll.ScrollVertical = 0;
    }

    /// <summary>Boken som är uppslagen, för provet som bläddrar igenom den (Regi, steget bokprov).</summary>
    public static BookPage? Current { get; private set; }

    public IEnumerable<BookTopic> Topics() => _data.Buildings.Select(BookTopic.Of).Concat(_data.Goods.Select(BookTopic.Of)).Concat(_data.Professions.Select(BookTopic.Of))
        .Concat(_data.Units.Select(BookTopic.Of)).Concat(BookTopic.Pages(Read(_data)).Select(p => p.Topic));

    /// <summary>Hur mycket bredare sidan är än sin plats på bladet. Noll när allt får plats.</summary>
    public float TooWide => Mathf.Max(0, Size.X - CustomMinimumSize.X);

    /// <summary>Sidan en flik börjar på: den första bilden, och i armén den första enheten på den egna gården.</summary>
    private BookTopic First(BookTab tab)
    {
        var book = Read(_data);
        return tab switch
        {
            BookTab.Houses => new(tab, book.HouseGroups[0].Items[0]),
            BookTab.Goods => new(tab, book.GoodGroups[0].Items[0]),
            BookTab.Folk => BookTopic.Of(_data.Professions.First(p => p.Role != PersonRole.Worker)),
            BookTab.Army => BookTopic.Of(_data.Units.First(u => u.Fixed is null && u.AllowedFor(_faction ?? Faction.Torpet))),
            _ => new(tab, BookTopic.Steps),
        };
    }

    /// <summary>Finns enheten i en match som den här?</summary>
    public bool IsHere(UnitDef unit) => WithPlaces || !unit.Gang;

    // ---- Bilderna till vänster ----

    private void BuildIndex(BookTab tab)
    {
        _shownTab = tab;
        _index.Clear();
        _entries.Clear();
        _indexScroll.ScrollVertical = 0;
        var book = Read(_data);
        switch (tab)
        {
            case BookTab.Houses:
                foreach (var g in book.HouseGroups) Group(g.Title, g.Items.Select(i => Marked(HouseButton(_data.Buildings[i], _cell), _data.Buildings[i].Faction)));
                break;
            case BookTab.Goods:
                foreach (var g in book.GoodGroups) Group(g.Title, g.Items.Select(i => Marked(GoodButton(i, _cell), Links.Owner(_data, i))));
                break;
            case BookTab.Folk:
                // Yrkena står i samma ordning som husen de arbetar i.
                Group("Överallt", _data.Professions.Where(p => p.Role != PersonRole.Worker).Select(p => FolkButton(p, _cell)));
                foreach (var g in book.HouseGroups)
                    Group(g.Title, g.Items.Select(i => _data.Buildings[i].Worker).Where(w => w is not null).Distinct().Select(w => _data.Professions[_data.ProfessionIndex(w!)])
                        .Select(p => Marked(FolkButton(p, _cell), Links.Workplace(_data, p)?.Faction ?? FactionRule.Both)));
                break;
            case BookTab.Army:
                // Det båda gårdarna har visas med bådas figurer i samma ruta, två rutor i rad.
                // Är rutorna inte högre än så syns alla sex raderna utan att rulla.
                float full = _columns * (_cell + 3), high = Mathf.Min(78, full / 4 - 3);
                foreach (var g in Links.Army(_data, _faction))
                    if (g.Camp is { } camp) Group(g.Title, g.Units.Where(IsHere).Select(u => UnitButton(u, high)), 4, camp);
                    else Group(g.Title, g.Units.Where(IsHere).Select(u => PairButton(u, new Vector2(full / 2 - 3, high))), 2);
                break;
            default:
                foreach (var (topic, title) in BookTopic.Pages(book))
                {
                    var b = new Button { ThemeTypeVariation = Style.FlatButton, FocusMode = FocusModeEnum.None, CustomMinimumSize = new Vector2(0, Phone.Tall(31)) };
                    b.Containing(BookText.Text(title), 10);
                    b.OnPress(() => Open(topic));
                    _entries[topic] = b;
                    _index.AddChild(b);
                }
                _index.AddThemeConstantOverride("separation", 1);
                return;
        }
        if (tab != BookTab.Army) Legend();
        _index.AddThemeConstantOverride("separation", 4);
    }

    /// <summary>Ett märke i hörnet på det som bara den ena gården har.</summary>
    private static (BookTopic Topic, IconButton Button) Marked((BookTopic Topic, IconButton Button) entry, FactionRule rule)
    {
        if (rule == FactionRule.Both) return entry;
        var mark = new FarmMark(rule == FactionRule.Torpet ? Faction.Torpet : Faction.Storgarden);
        (mark.AnchorLeft, mark.AnchorRight) = (1, 1);
        (mark.OffsetLeft, mark.OffsetTop, mark.OffsetRight, mark.OffsetBottom) = (-15, 3, -3, 15);
        entry.Button.AddChild(mark);
        return entry;
    }

    /// <summary>Under bilderna: vilket märke som är vilken gård.</summary>
    private void Legend()
    {
        var rows = new HFlowContainer();
        rows.AddThemeConstantOverride("h_separation", 18);
        foreach (var camp in Links.Camps(FactionRule.Both, _faction)) rows.AddChild(Only(camp));
        _index.With(new Control { CustomMinimumSize = new Vector2(0, 6) }, rows);
    }

    private static HBoxContainer Only(Faction camp)
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 6);
        return row.With(new FarmMark(camp) { SizeFlagsVertical = SizeFlags.ShrinkCenter }, BookText.Small("Bara på " + Catalog.Name(camp)));
    }

    private void Group(string title, IEnumerable<(BookTopic Topic, IconButton Button)> entries, int columns = 0, Faction? camp = null)
    {
        var grid = new GridContainer { Columns = columns > 0 ? columns : _columns };
        foreach (var (topic, button) in entries)
        {
            _entries[topic] = button;
            grid.AddChild(button);
        }
        if (_index.GetChildCount() > 0) _index.AddChild(new Control { CustomMinimumSize = new Vector2(0, 2) });
        _index.With(camp is { } only ? Only(only) : BookText.Small(title), grid);
    }

    // ---- Knapparna, som sidorna och kedjorna också använder ----

    /// <summary>Lägret vars bild visas för något som bara det ena lägret har, eller båda.</summary>
    public Faction Side(FactionRule rule) => rule switch
    {
        FactionRule.Torpet => Faction.Torpet,
        FactionRule.Storgarden => Faction.Storgarden,
        _ => _faction ?? Faction.Torpet,
    };

    public static string Picture(BuildingDef def, Faction side) => def.IsWall ? Icons.Symbol(def.Id) : Icons.House(def, side) ?? Icons.Symbol("bygg");

    public (BookTopic Topic, IconButton Button) HouseButton(BuildingDef def, float side, string? badge = null) =>
        Linked(BookTopic.Of(def), def.Name, new IconButton(Picture(def, Side(def.Faction)), side) { IconSize = side - 10, Badge = badge, BadgeSize = side * 0.48f });

    public (BookTopic Topic, IconButton Button) GoodButton(int good, float side) =>
        Linked(BookTopic.Of(_data.Goods[good]), _data.Goods[good].Name, new IconButton(Icons.Good(_data, good), side) { IconSize = side - 10 });

    public (BookTopic Topic, IconButton Button) FolkButton(ProfessionDef profession, float side) =>
        Linked(BookTopic.Of(profession), profession.Name, IconButton.WithPicture(new DollIcon(Icons.Figure(profession, SideOf(profession)), side - 8), side));

    public (BookTopic Topic, IconButton Button) UnitButton(UnitDef unit, float side)
    {
        string name = unit.NameIn(Side(unit.Faction));
        if (unit.Fixed is { } house) return Linked(BookTopic.Of(unit), name, new IconButton(Picture(_data.Building(house), Side(unit.Faction)), side) { IconSize = side - 10 });
        return Linked(BookTopic.Of(unit), name, IconButton.WithPicture(Icons.Unit(_data, unit, Side(unit.Faction), side - 10), side));
    }

    /// <summary>En enhet som båda gårdarna har: bådas figurer bredvid varandra, den egna först, och båda namnen när man pekar.</summary>
    private (BookTopic Topic, IconButton Button) PairButton(UnitDef unit, Vector2 size)
    {
        var pair = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore, Alignment = BoxContainer.AlignmentMode.Center };
        pair.AddThemeConstantOverride("separation", 4);
        float each = Mathf.Min(size.Y - 8, size.X / 2 - 8);
        foreach (var camp in Links.Camps(unit.Faction, _faction))
            pair.AddChild(unit.Fixed is { } house ? new IconView(Picture(_data.Building(house), camp), each) : Icons.Unit(_data, unit, camp, each));
        pair.CustomMinimumSize = new Vector2(each * 2 + 4, each);
        var b = IconButton.WithPicture(pair, size.Y);
        b.CustomMinimumSize = size;
        return Linked(BookTopic.Of(unit), Both(unit), b);
    }

    /// <summary>Enhetens namn på båda gårdarna, det egna först: "Krattkompaniet och Räfsbrigaden".</summary>
    public string Both(UnitDef unit) => string.Join(" och ", Links.Camps(unit.Faction, _faction).Select(f => unit.NameIn(f)).Distinct());

    /// <summary>Lägret där yrket finns: uppfinnaren bara på Torpet.</summary>
    public Faction SideOf(ProfessionDef profession) => Links.Workplace(_data, profession) is { } house ? Side(house.Faction) : _faction ?? Faction.Torpet;

    private (BookTopic, IconButton) Linked(BookTopic topic, string name, IconButton b)
    {
        // Rutan är fyrkantig också när raden bryts och blir hög.
        b.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        return (topic, Pointed(b, name).OnPress(() => Open(topic)));
    }

    /// <summary>Namnet på en lapp ovanför det man pekar på, för bilder som saknar text.</summary>
    public T Pointed<T>(T control, string name) where T : Control
    {
        control.MouseEntered += () => _tag.Show(name, control.GetGlobalRect(), GetViewportRect().Size.X);
        control.MouseExited += () => _tag.Visible = false;
        return control;
    }

    /// <summary>B stänger boken igen, som den öppnade den.</summary>
    public override void _UnhandledKeyInput(InputEvent e)
    {
        if (e is not InputEventKey { Pressed: true, Echo: false, Keycode: Key.B }) return;
        GetViewport().SetInputAsHandled();
        _close();
    }
}

/// <summary>Gårdens märke i Gårdsboken: en prick i färgen på gårdens tak, röd för Torpet och blå för Storgården.</summary>
public partial class FarmMark : Control
{
    private static readonly Color Torpet = new("b5452f"), Storgarden = new("55799c");
    private readonly Color _color;

    public FarmMark(Faction camp)
    {
        _color = camp == Faction.Torpet ? Torpet : Storgarden;
        CustomMinimumSize = new Vector2(12, 12);
        MouseFilter = MouseFilterEnum.Ignore;
    }

    public override void _Draw()
    {
        DrawCircle(Size / 2, 6, Style.Ink, antialiased: true);
        DrawCircle(Size / 2, 4.6f, _color, antialiased: true);
    }
}
