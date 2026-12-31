using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Hallonkriget.Game.Audio;
using Hallonkriget.Game.View;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Map;

namespace Hallonkriget.Game.Ui;

/// <summary>Nytt spel: karta, läger, svårighetsgrad, frö och på de större kartorna hur många grannar.</summary>
public partial class NewGamePage : Sheet
{
    private readonly MapPicker _maps;
    private readonly VBoxContainer _several = new();
    private readonly Dictionary<Faction, Button> _factions = new();
    private readonly Dictionary<Faction, ChoiceLine<string>> _camps = new();
    private readonly ChoiceColumn<Difficulty> _level;
    /// <summary>Starten, hur man vinner och platserna. På ett slagfält gäller de inte.</summary>
    private readonly Covered _begin, _taken;
    /// <summary>Fältet med fröet, bakom Mer på en dator och en platta. På telefonen finns det inte, och då slumpas fröet.</summary>
    private LineEdit? _seed;
    private int _neighbours = 3;
    private Faction _faction = Faction.Torpet;
    private Difficulty _difficulty = Difficulty.Normal;
    private MatchStart _start = MatchStart.Normal;
    private VictoryRule _victory = VictoryRule.ThicketOrStores;
    private SightRule _sight = SightRule.All;
    private PlaceRule _places = PlaceRule.Places;

    public NewGamePage(GameData data, Action<MatchChoice> start, Action close) : base("Nytt spel", 640, close)
    {
        Rows.AddThemeConstantOverride("separation", 10);
        _maps = new MapPicker("", _ => Mark());
        _level = new ChoiceColumn<Difficulty>("Svårighet", _difficulty, d => _difficulty = d, 258, 84, 0,
            (Difficulty.Easy, "Lätt", "Grannen bygger långsamt och anfaller inte först."),
            (Difficulty.Normal, "Normal", "Grannen anfaller när han har folk nog."),
            (Difficulty.Hard, "Svår", "Grannen bygger fort, samlar en större styrka och har en reserv hemma.")) 
            { Fields = (MapInfo.ForMatch().Select(m => m.Map).Where(m => m.IsBattlefield).ToList(), Catalog.OnField) };
        _several.AddThemeConstantOverride("separation", 6);
        _several.With(Style.Heading("Grannar"), new Choice<int>(_neighbours, n => _neighbours = n, 38, (1, "1"), (2, "2"), (3, "3")));
        // Den smalaste telefonen har plats för två spalter på 280.
        const float half = 280, button = 116;
        var begin = new ChoiceColumn<MatchStart>("Start", _start, s => _start = s, Phone.IsOn ? half : 187, Phone.IsOn ? button : 92, 0,
            (MatchStart.Normal, "Vanlig", Catalog.Describe(MatchStart.Normal)), (MatchStart.Quick, "Snabbstart", Catalog.Describe(MatchStart.Quick)));
        var victory = new ChoiceColumn<VictoryRule>("Så vinner man", _victory, v => _victory = v, Phone.IsOn ? half : 215, Phone.IsOn ? button : 106, 0,
            (VictoryRule.ThicketOrStores, "Med hallonen", Catalog.Describe(data, VictoryRule.ThicketOrStores)), (VictoryRule.StoresOnly, "Bara bodarna", Catalog.Describe(data, VictoryRule.StoresOnly)));
        // Bara det man ser är längst. Platserna står rakt ovanför och delas likadant.
        float longer = Phone.IsOn ? 0 : 14;
        var sight = new ChoiceColumn<SightRule>("Sikt", _sight, s => _sight = s, Phone.IsOn ? half : 247, Phone.IsOn ? 132 : 122, longer,
            (SightRule.All, Catalog.Name(SightRule.All), Catalog.Describe(SightRule.All)), (SightRule.Seen, Catalog.Name(SightRule.Seen), Catalog.Describe(SightRule.Seen)));
        var places = new ChoiceColumn<PlaceRule>("Platser", _places, p => _places = p, Phone.IsOn ? half : 247, Phone.IsOn ? button : 122, longer,
            (PlaceRule.Places, Catalog.Name(PlaceRule.Places), Catalog.Describe(PlaceRule.Places)), (PlaceRule.None, Catalog.Name(PlaceRule.None), Catalog.Describe(PlaceRule.None)));
        var ruled = new HBoxContainer();
        ruled.AddThemeConstantOverride("separation", Phone.IsOn ? 20 : 16);
        _begin = new Covered(ruled.With(begin, victory), "Så vinner man", Catalog.OnTheField, 400);
        _taken = new Covered(places);
        var (torpet, storgarden) = (FactionButton(data, Faction.Torpet), FactionButton(data, Faction.Storgarden));
        var go = MenuParts.Button("Starta", 44);
        go.ThemeTypeVariation = Style.MenuButton;
        go.CustomMinimumSize = new Vector2(180, 44);
        go.SizeFlagsHorizontal = SizeFlags.ShrinkEnd;
        go.Disabled = _maps.Chosen is null;
        go.OnPress(() => start(new MatchChoice(_maps.Chosen!.Map.Id, _faction, _difficulty, Seed(), _neighbours) { Start = _start, Victory = _victory, Sight = _sight, Places = _places }));

        if (Phone.IsOn)
        {
            FillsPlace = true;
            PhoneSheet.Divide(this, go,
                ("Karta", _maps),
                ("Gårdar", PhoneSheet.Beside(PhoneSheet.Under(6, torpet, storgarden), PhoneSheet.Under(10, _level, _several))),
                ("Regler", PhoneSheet.Under(12, _begin, PhoneSheet.Beside(sight, _taken))));
            PhoneSheet.Enlarge(this);
        }
        else LayOnOneSheet(sight, torpet, storgarden, go);
        Mark();
    }

    /// <summary>Allt på ett blad, på en dator och en platta.</summary>
    private void LayOnOneSheet(Control sight, Control torpet, Control storgarden, Control go)
    {
        Rows.AddChild(_maps);
        var settings = new HBoxContainer();
        settings.AddThemeConstantOverride("separation", 20);
        // Platserna står ovanför sikten. Grannarna står emellan, och deras plats är kvar när kartan bara har en.
        var middle = new VBoxContainer().Fill();
        Rows.AddChild(settings.With(_level, middle.With(_several), _taken));

        // Sida vid sida: sidan är redan så hög som fönstret.
        var rules = new HBoxContainer();
        rules.AddThemeConstantOverride("separation", 16);
        Rows.AddChild(rules.With(_begin, sight));

        var factions = new HBoxContainer();
        factions.AddThemeConstantOverride("separation", 8);
        Rows.AddChild(factions.With(torpet.Fill(), storgarden.Fill()));
        // Fröet är för den som vill spela om samma match, så det visas först när man ber om det.
        var seed = new VBoxContainer { Visible = false };
        seed.AddThemeConstantOverride("separation", 6);
        seed.AddChild(MenuParts.Line("Frö", SeedRow(), 34));
        var more = MenuParts.Button("Mer", 34);
        (more.CustomMinimumSize, more.SizeFlagsVertical, more.TooltipText) = (new Vector2(70, 34), SizeFlags.ShrinkCenter, "Fröet, för den som vill spela samma match igen.");
        more.AddToGroup(Valprov.Group);
        var same = Style.Small("Samma frö ger samma match.");
        same.Visible = false;
        var last = new HBoxContainer();
        last.AddThemeConstantOverride("separation", 10);
        go.SizeFlagsHorizontal |= SizeFlags.Expand;
        Rows.AddChild(last.With(more.OnPress(() => (more.Visible, seed.Visible, same.Visible) = (false, true, true)), seed, same, go));
    }

    private HBoxContainer SeedRow()
    {
        var field = _seed = new LineEdit { MaxLength = 18, CustomMinimumSize = new Vector2(110, 34) };
        field.Text = MatchChoice.RandomSeed().ToString();
        field.TextChanged += text =>
        {
            // Bara siffror. Markören stannar där den var.
            string digits = string.Concat(text.Split(new[] { ' ' })).Trim();
            var kept = new System.Text.StringBuilder();
            foreach (char c in digits) if (c is >= '0' and <= '9') kept.Append(c);
            if (kept.ToString() == text) return;
            int at = field.CaretColumn;
            field.Text = kept.ToString();
            field.CaretColumn = Math.Max(0, at - 1);
        };
        var another = MenuParts.Button("Nytt", 34);
        another.CustomMinimumSize = new Vector2(70, 34);
        another.OnPress(() => field.Text = MatchChoice.RandomSeed().ToString());
        return new HBoxContainer().With(field, another);
    }

    /// <summary>Slumpgeneratorn vill inte ha noll.</summary>
    private ulong Seed() => ulong.TryParse(_seed?.Text, out ulong seed) && seed > 0 ? seed : MatchChoice.RandomSeed();

    private Button FactionButton(GameData data, Faction faction)
    {
        const float height = 96, house = 70, room = 298;
        var b = MenuParts.Button("", height);
        b.CustomMinimumSize = new Vector2(room, height);
        string home = faction == Faction.Torpet ? "stugan" : "mangardsbyggnaden";
        // Huset med husbonden framför, och orden bredvid.
        var picture = new Control { CustomMinimumSize = new Vector2(house + 26, house), MouseFilter = MouseFilterEnum.Ignore };
        picture.Draw += () => Icons.Draw(picture, Icons.House(data.Building(home), faction)!, new Rect2(0, 2, house, house));
        picture.AddChild(new DollIcon(faction == Faction.Torpet ? "t_gubben" : "s_gubben", 56, whole: true) { Position = new Vector2(52, 22) });
        var words = new VBoxContainer();
        words.AddThemeConstantOverride("separation", 0);
        words.With(Style.Heading(Catalog.Name(faction)), _camps[faction] = new(room - house - 26 - 28, MapInfo.ForMatch().Where(m => m.Map.IsBattlefield).Select(m => (m.Map.Id, Catalog.OnField(faction, m.Map))).Prepend(("", Catalog.Describe(faction)))));
        b.Containing(new HBoxContainer().With(picture, words), 8);
        b.OnPress(() => { _faction = faction; Mark(); });
        b.AddToGroup(Valprov.Group);
        _factions[faction] = b;
        return b;
    }

    private void Mark()
    {
        // På en karta för två finns bara en granne.
        _several.Visible = _maps.Chosen?.Map.Starts.Length > 2;
        string field = _maps.Chosen?.Map is { IsBattlefield: true } map ? map.Id : "";
        (_begin.IsCovered, _taken.IsCovered, _level.Field) = (field != "", field != "", field);
        foreach (var line in _camps.Values) line.Chosen = field;
        foreach (var (faction, b) in _factions) MenuParts.SetChosen(b, faction == _faction);
    }
}

/// <summary>Ett val och raden om vad det betyder: hur bra grannen är, hur matchen börjar och hur man vinner den.</summary>
public partial class ChoiceColumn<[MustBeVariant] T> : VBoxContainer where T : notnull
{
    private readonly ChoiceLine<T> _meaning;
    private readonly MarginContainer _lines = new() { MouseFilter = MouseFilterEnum.Ignore };
    private readonly T[] _options;
    private readonly float _width;
    private readonly List<(string Map, ChoiceLine<T> Line)> _onFields = new();
    private T _chosen;

    public ChoiceColumn(string heading, T chosen, Action<T> choose, float width, float button, float widenLast, params (T Value, string Text, string Meaning)[] options)
    {
        CustomMinimumSize = new Vector2(width, 0);
        AddThemeConstantOverride("separation", 6);
        (_width, _chosen, _options) = (width, chosen, options.Select(o => o.Value).ToArray());
        _meaning = new ChoiceLine<T>(width, options.Select(o => (o.Value, o.Meaning))) { Chosen = chosen };
        void Choose(T value)
        {
            _meaning.Chosen = _chosen = value;
            foreach (var (_, line) in _onFields) line.Chosen = value;
            choose(value);
        }
        this.With(Style.Heading(heading), new Choice<T>(chosen, Choose, button, options.Select(o => (o.Value, o.Text)).ToArray()).WidenLast(widenLast), _lines.With(_meaning));
    }

    /// <summary>Raderna när kartan är ett slagfält, för varje sådan karta. De ligger på samma plats som de andra.</summary>
    public (IReadOnlyList<MapDef> Maps, Func<T, MapDef, string> Line) Fields
    {
        init
        {
            foreach (var map in value.Maps)
            {
                var line = new ChoiceLine<T>(_width, _options.Select(o => (o, value.Line(o, map)))) { Chosen = _chosen, Modulate = Colors.Transparent };
                _onFields.Add((map.Id, line));
                _lines.AddChild(line);
            }
        }
    }

    /// <summary>Slagfältet som är valt, eller ingenting när kartan har gårdar.</summary>
    public string Field
    {
        set
        {
            foreach (var (map, line) in _onFields) line.Modulate = map == value ? Colors.White : Colors.Transparent;
            _meaning.Modulate = _onFields.Exists(f => f.Map == value) ? Colors.Transparent : Colors.White;
        }
    }
}

/// <summary>Ladda: alla sparfiler, nyast först. Eller repriserna, som är samma slags filer att titta på.</summary>
public partial class LoadPage : Sheet
{
    private readonly bool _replays;
    private readonly GameData _data;
    private readonly Action<string> _load;
    private readonly VBoxContainer _list = new VBoxContainer().Fill();
    private string? _removing;

    public LoadPage(GameData data, Action<string> load, Action close, bool replays = false) : base(replays ? "Repriser" : "Ladda", 560, close)
    {
        (_data, _load, _replays) = (data, load, replays);
        _list.AddThemeConstantOverride("separation", 3);
        // På en telefon får listan det som blir över av skärmen.
        var scroll = new ScrollContainer { CustomMinimumSize = new Vector2(0, Phone.IsOn ? 0 : 380), HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        if (Phone.IsOn) (FillsPlace, scroll.SizeFlagsVertical) = (true, SizeFlags.ExpandFill);
        Rows.AddChild(scroll.Rolling(_list));
        var open = MenuParts.Button("Visa filerna", 34);
        open.CustomMinimumSize = new Vector2(120, 34);
        open.Visible = !Tablet.IsOn; // där finns ingen filhanterare att visa dem i
        open.OnPress(() => { if (!Regi.Active) OS.ShellShowInFileManager(replays ? ReplayFiles.Folder : GameFiles.SaveDir, true); });
        Rows.AddChild(new HBoxContainer().With(Style.Small(replays ? "En match sparas här när den är slut. De senaste trettio ligger kvar." : "Sparade spel ligger kvar när du byter version.").Fill(), open));
        Fill();
    }

    private void Fill()
    {
        _list.Clear();
        var files = _replays ? ReplayFiles.All(_data) : SaveFiles.All(_data);
        if (files.Count == 0) _list.AddChild(Style.Small(_replays ? "Här finns inget att se än. Spela en match till slut, så ligger den här." : "Inget är sparat än."));
        foreach (var f in files) _list.AddChild(Row(f));
        if (Phone.IsOn) PhoneSheet.Enlarge(this);
    }

    private Control Row(SaveFile file)
    {
        var row = new HBoxContainer().Fill();
        const float height = 62;
        var b = MenuParts.Button("", height).Fill();
        b.Disabled = file.Problem is not null;
        var words = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center }.Fill();
        words.AddThemeConstantOverride("separation", -2);
        // Namnet på en match med många val är långt: hellre tre prickar än utanför raden.
        var title = Style.Text(file.Title);
        (title.TextOverrunBehavior, title.ClipText) = (TextServer.OverrunBehavior.TrimEllipsis, true);
        words.With(title, file.Problem is { } problem ? Style.Wrapped(Style.Small(problem), 240) : Style.Small(_replays ? $"{ReplayBar.Time(file.Clock)} lång" : file.How == "" ? file.Progress : $"{file.Progress}, {file.How}"));
        var saved = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        saved.AddThemeConstantOverride("separation", -2);
        foreach (string format in new[] { "HH:mm", "yyyy-MM-dd" }) saved.AddChild(Style.Small(file.Saved.ToString(format)).Aligned(HorizontalAlignment.Right));
        var line = new HBoxContainer();
        line.AddThemeConstantOverride("separation", 10);
        if (!_replays) line.AddChild(Picture(file, height - 14));
        b.Containing(line.With(words, saved), 6);
        b.OnPress(() => _load(file.Path));

        var remove = _removing == file.Path ? MenuParts.Button("Ta bort", height) : new IconButton(Icons.Symbol("stang"), 32) { IconSize = 18 };
        if (_removing == file.Path) remove.CustomMinimumSize = new Vector2(78, height);
        remove.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        remove.OnPress(() =>
        {
            // Första klicket frågar. Filen hamnar i papperskorgen, utom när Regi spelar: då är den bara skräp.
            if (_removing == file.Path) SaveFiles.Remove(file.Path, trash: !Regi.Active);
            _removing = _removing == file.Path ? null : file.Path;
            Fill();
        });
        return row.With(b, remove);
    }

    /// <summary>Bilden av gården, eller ett tomt papper när spelet sparades utan. En repris har ingen.</summary>
    private static Panel Picture(SaveFile file, float height)
    {
        var picture = new Panel { CustomMinimumSize = new Vector2(height * SaveFiles.PictureShape, height), SizeFlagsVertical = SizeFlags.ShrinkCenter, ClipContents = true, MouseFilter = MouseFilterEnum.Ignore };
        picture.AddThemeStyleboxOverride("panel", new StyleBoxFlat { BgColor = Style.Paper });
        picture.Draw += () =>
        {
            if (SaveFiles.Picture(file.Path) is { } farm) picture.DrawTextureRect(farm, new Rect2(Vector2.Zero, picture.Size), false, new Color(1, 1, 1, file.Problem is null ? 1 : Style.Dim));
            picture.DrawRect(new Rect2(Vector2.Zero, picture.Size), new Color(Style.Ink, 0.6f), false, 1.4f);
        };
        return picture;
    }
}

/// <summary>Inställningarna. Samma sida i huvudmenyn och i menyn under spelet.</summary>
public partial class SettingsPage : Sheet
{
    public SettingsPage(Action close) : base("Inställningar", 520, close)
    {
        // Raderna, en för varje inställning. Allt som bara finns på en platta eller en dator väljs här.
        var sound = MenuParts.Line("Ljud", new Volume(Settings.Sound, Settings.SetSound));
        var music = MenuParts.Line("Musik", new Volume(Settings.Music, Settings.SetMusic));
        var voices = MenuParts.Line("Röster", new Volume(Settings.Voices, Settings.SetVoices)
            { TooltipText = Tablet.Words("Folket hummar och grymtar när man klickar på dem eller ger en order. Rösterna följer också ljudets volym.") });
        var chatter = MenuParts.Line("Rådgivarens prat", new Choice<bool>(Settings.Chatter, Settings.SetChatter, (true, "På"), (false, "Av")));
        var versions = MenuParts.Line("Nya versioner", new Choice<bool>(Settings.NewVersions, Settings.SetNewVersions, (true, "Säg till"), (false, "Av"))
            { TooltipText = "När spelet startar frågar det GitHub vilken version som är den senaste. Inget om dig skickas med." });
        var meter = !Tablet.IsOn ? null : MenuParts.Line("Mätare", new Choice<bool>(Settings.Meter, Settings.SetMeter, (true, "På"), (false, "Av"))
            { TooltipText = "En rad längst ner som säger hur många bilder i sekunden plattan hinner med och hur mycket minne spelet tar." });
        var screen = Tablet.IsOn ? MenuParts.Line("Kartans bilder", new Choice<bool>(Settings.LightPictures, Settings.SetLightPictures, (true, "Lätta"), (false, "Fulla"))
                { TooltipText = "Lätta tar mindre minne. Folket, djuren och marken blir lite mjukare när man zoomar in. Gäller från nästa gång spelet startas." }) :
            MenuParts.Line("Skärm", new Choice<bool>(Settings.Fullscreen, Settings.SetFullscreen, (false, "Fönster"), (true, "Helskärm")));
        var scale = MenuParts.Line("Storlek", new Choice<int>(Settings.Scale, Settings.SetScale,
            (Settings.Scales[0], "Liten"), (Settings.Scales[1], "Vanlig"), (Settings.Scales[2], "Stor")));
        var text = MenuParts.Line("Textens storlek", new Choice<bool>(Settings.LargeText, Settings.SetLargeText, (false, "Vanlig"), (true, "Större"))
            { TooltipText = Tablet.Words("Det berättaren och rådgivaren säger, och förklaringarna när man pekar.") });
        var light = MenuParts.Line("Dygnets ljus", new Choice<bool>(Settings.DayAndNight, Settings.SetDayAndNight, (true, "På"), (false, "Alltid dag"))
            { TooltipText = "Morgon, kväll och ljus sommarnatt, och en skur ibland. Alltid dag är samma klara ljus hela tiden." });
        var trees = MenuParts.Line("Träden i vinden", new Choice<bool>(Settings.LivelyTrees, Settings.SetLivelyTrees, (true, "Löv för löv"), (false, "Enkelt"))
            { TooltipText = "Löven vänder sig och grenarna gungar när det blåser. Enkelt är lättare för en långsam dator eller surfplatta: då gungar trädet i ett stycke." });
        var points = MenuParts.Line("Kartans upplösning", new Choice<int>(Settings.WorldPoints, Settings.SetWorldPoints,
            (Settings.WorldShares[0], "Full"), (Settings.WorldShares[1], "3/4"), (Settings.WorldShares[2], "2/3"), (Settings.WorldShares[3], "Halv"))
            { TooltipText = "Hackar spelet? Kartan ritas i färre punkter och blir lite mjukare, och spelet går fortare. Texten och knapparna är lika skarpa." });
        var speed = MenuParts.Line("Kartans fart", new Choice<int>(Settings.MapSpeed, Settings.SetMapSpeed,
            (Settings.MapSpeeds[0], "Långsam"), (Settings.MapSpeeds[1], "Vanlig"), (Settings.MapSpeeds[2], "Snabb")));
        var edge = MenuParts.Line("Musen mot kanten", new Choice<bool>(Settings.EdgeScroll, Settings.SetEdgeScroll, (true, "Rullar"), (false, "Av")));
        // Licenserna kräver att de här nämns i spelet.
        var credits = Style.Wrapped(Style.Small(GameAudio.Credits + "\n" + Style.FontCredits), 460);

        if (Phone.IsOn)
        {
            FillsPlace = true;
            Rows.AddThemeConstantOverride("separation", 10);
            var thanks = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
            PhoneSheet.Divide(this, null,
                ("Ljud", PhoneSheet.Under(6, sound, music, voices)),
                ("Bild", PhoneSheet.Under(6, scale, text, screen, light, trees, points)),
                ("Spelet", PhoneSheet.Under(6, chatter, versions, meter!, speed, edge)),
                ("Prova", new WeightTrialRows()),
                ("Tack till", thanks.Rolling(credits.Fill())));
            PhoneSheet.Enlarge(this);
            return;
        }
        // Många rader: de står tätare än på de andra bladen, så att allt får plats även när gränssnittet är stort.
        Rows.AddThemeConstantOverride("separation", 6);
        if (Tablet.IsOn)
        {
            // Proven ligger på ett eget blad i samma ram: de byter plats med inställningarna.
            var (usual, trials) = (Rows, new VBoxContainer { Visible = false });
            void Turn(bool to)
            {
                foreach (var row in usual.GetChildren().Skip(1).Cast<Control>()) row.Visible = row == trials == to;
            }
            trials.AddThemeConstantOverride("separation", 10);
            trials.With(new WeightTrialRows(), MenuParts.Button("Tillbaka till inställningarna", 34).OnPress(() => Turn(false)));
            Rows.With(trials, MenuParts.Button("Prova vad som tynger", 34).OnPress(() => Turn(true)));
        }
        Rows.With(sound, music, voices, Style.Divider(), chatter, versions);
        if (meter is not null) Rows.AddChild(meter);
        // Filmen finns bara på en dator.
        if (JournalFilm.Exists)
            Rows.With(MenuParts.Line("Filmen vid start", new Choice<FilmAtStart>(Settings.Film, Settings.SetFilm,
                (FilmAtStart.Once, "En gång"), (FilmAtStart.Always, "Varje gång"), (FilmAtStart.Never, "Aldrig"))
                { TooltipText = "Journalfilmen spelas av sig själv första gången spelet startas. Sedan finns den i huvudmenyn." }));
        // På plattan står det som går att ställa ner bredvid vartannat, med när man ska göra det.
        if (Tablet.IsOn) Rows.With(Style.Divider(), scale, text, light, points, screen, trees, Style.Small("Hackar spelet? Sänk kartans upplösning först. Välj sedan Lätta och Enkelt."));
        else Rows.With(Style.Divider(), screen, scale, text, light, trees, points);
        Rows.With(Style.Divider(), speed, edge, Style.Divider(), credits);
    }
}
