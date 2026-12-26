using System;
using System.Collections.Generic;
using Godot;
using Hallonkriget.Game.Audio;
using Hallonkriget.Game.View;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Data;

namespace Hallonkriget.Game.Ui;

/// <summary>Nytt spel: karta, läger, svårighetsgrad, frö och på de större kartorna hur många grannar.</summary>
public partial class NewGamePage : Sheet
{
    private const float Left = 258;

    private readonly GameData _data;
    private readonly MapPicker _maps;
    private readonly VBoxContainer _several = new();
    private readonly Dictionary<Faction, Button> _factions = new();
    private readonly Label _about = Style.Small(""), _aboutStart = Style.Small(""), _aboutVictory = Style.Small("");
    private readonly LineEdit _seed = new() { MaxLength = 18, CustomMinimumSize = new Vector2(110, 34) };
    private int _neighbours = 3;
    private Faction _faction = Faction.Torpet;
    private Difficulty _difficulty = Difficulty.Normal;
    private MatchStart _start = MatchStart.Normal;
    private VictoryRule _victory = VictoryRule.ThicketOrStores;

    public NewGamePage(GameData data, Action<MatchChoice> start, Action close) : base("Nytt spel", 640, close)
    {
        _data = data;
        Rows.AddThemeConstantOverride("separation", 10);
        _maps = new MapPicker("", _ => Mark());
        Rows.AddChild(_maps);

        var settings = new HBoxContainer();
        settings.AddThemeConstantOverride("separation", 20);
        var left = new VBoxContainer { CustomMinimumSize = new Vector2(Left, 0) };
        left.AddThemeConstantOverride("separation", 6);
        left.With(
            Style.Heading("Svårighet"),
            new Choice<Difficulty>(_difficulty, d => { _difficulty = d; Mark(); }, 84, (Difficulty.Easy, "Lätt"), (Difficulty.Normal, "Normal"), (Difficulty.Hard, "Svår")),
            Style.Wrapped(_about, Left));
        // Fröet är för den som vill spela om samma match, så det visas först när man ber om det.
        var right = new VBoxContainer();
        right.AddThemeConstantOverride("separation", 6);
        var seed = new VBoxContainer { Visible = false };
        seed.AddThemeConstantOverride("separation", 6);
        seed.With(Style.Heading("Frö"), SeedRow(), Style.Small("Samma frö ger samma match."));
        var more = MenuParts.Button("Mer", 34);
        (more.CustomMinimumSize, more.SizeFlagsHorizontal, more.TooltipText) = (new Vector2(70, 34), SizeFlags.ShrinkBegin, "Fröet, för den som vill spela samma match igen.");
        // Knappen står i höjd med de andra valen.
        var closed = new VBoxContainer();
        closed.AddThemeConstantOverride("separation", 6);
        closed.With(Style.Heading(""), more.OnPress(() => (closed.Visible, seed.Visible) = (false, true)));
        right.With(closed, seed);
        _several.AddThemeConstantOverride("separation", 6);
        _several.With(Style.Heading("Grannar"), new Choice<int>(_neighbours, n => _neighbours = n, 38, (1, "1"), (2, "2"), (3, "3")));
        Rows.AddChild(settings.With(left, right, _several));

        // Sida vid sida: sidan är redan så hög som fönstret.
        var rules = new HBoxContainer();
        rules.AddThemeConstantOverride("separation", 8);
        rules.With(new ChoiceColumn<MatchStart>("Start", _start, s => { _start = s; Mark(); }, _aboutStart, (MatchStart.Normal, "Vanlig"), (MatchStart.Quick, "Snabbstart")),
            new ChoiceColumn<VictoryRule>("Så vinner man", _victory, v => { _victory = v; Mark(); }, _aboutVictory, (VictoryRule.ThicketOrStores, "Med hallonen"), (VictoryRule.StoresOnly, "Bara bodarna")));
        Rows.AddChild(rules);

        var factions = new HBoxContainer();
        factions.AddThemeConstantOverride("separation", 8);
        factions.With(FactionButton(data, Faction.Torpet), FactionButton(data, Faction.Storgarden));
        Rows.AddChild(factions);

        var go = MenuParts.Button("Starta", 44);
        go.ThemeTypeVariation = Style.MenuButton;
        go.CustomMinimumSize = new Vector2(180, 44);
        go.SizeFlagsHorizontal = SizeFlags.ShrinkEnd;
        go.Disabled = _maps.Chosen is null;
        go.OnPress(() => start(new MatchChoice(_maps.Chosen!.Map.Id, _faction, _difficulty, Seed(), _neighbours) { Start = _start, Victory = _victory }));
        Rows.AddChild(go);
        Mark();
    }

    private HBoxContainer SeedRow()
    {
        _seed.Text = MatchChoice.RandomSeed().ToString();
        _seed.TextChanged += text =>
        {
            // Bara siffror. Markören stannar där den var.
            string digits = string.Concat(text.Split(new[] { ' ' })).Trim();
            var kept = new System.Text.StringBuilder();
            foreach (char c in digits) if (c is >= '0' and <= '9') kept.Append(c);
            if (kept.ToString() == text) return;
            int at = _seed.CaretColumn;
            _seed.Text = kept.ToString();
            _seed.CaretColumn = Math.Max(0, at - 1);
        };
        var another = MenuParts.Button("Nytt", 34);
        another.CustomMinimumSize = new Vector2(70, 34);
        another.OnPress(() => _seed.Text = MatchChoice.RandomSeed().ToString());
        return new HBoxContainer().With(_seed, another);
    }

    /// <summary>Slumpgeneratorn vill inte ha noll.</summary>
    private ulong Seed() => ulong.TryParse(_seed.Text, out ulong seed) && seed > 0 ? seed : MatchChoice.RandomSeed();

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
        words.With(Style.Heading(Catalog.Name(faction)), Style.Wrapped(Style.Small(Catalog.Describe(faction)), room - house - 26 - 28));
        b.Containing(new HBoxContainer().With(picture, words), 8);
        b.OnPress(() => { _faction = faction; Mark(); });
        _factions[faction] = b;
        return b;
    }

    private void Mark()
    {
        // På en karta för två finns bara en granne.
        _several.Visible = _maps.Chosen?.Map.Starts.Length > 2;
        foreach (var (faction, b) in _factions) MenuParts.SetChosen(b, faction == _faction);
        _aboutStart.Text = Catalog.Describe(_start);
        _aboutVictory.Text = Catalog.Describe(_data, _victory);
        _about.Text = _difficulty switch
        {
            Difficulty.Easy => "Grannen bygger långsamt och anfaller inte först.",
            Difficulty.Hard => "Grannen bygger fort, samlar en större styrka och har en reserv hemma.",
            _ => "Grannen anfaller när han har folk nog.",
        };
    }
}

/// <summary>Ett val mellan två saker och raden om vad det betyder: hur matchen börjar, och hur man vinner den.</summary>
public partial class ChoiceColumn<[MustBeVariant] T> : VBoxContainer where T : notnull
{
    private const float Wide = 298;

    public ChoiceColumn(string heading, T chosen, Action<T> choose, Label about, params (T Value, string Text)[] options)
    {
        CustomMinimumSize = new Vector2(Wide, 0);
        AddThemeConstantOverride("separation", 6);
        about.VerticalAlignment = VerticalAlignment.Top;
        this.With(Style.Heading(heading), new Choice<T>(chosen, choose, 116, options), Style.Wrapped(about, Wide));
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
        var scroll = new ScrollContainer { CustomMinimumSize = new Vector2(0, 380), HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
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
        // Många rader: de står tätare än på de andra bladen, så att allt får plats även när gränssnittet är stort.
        Rows.AddThemeConstantOverride("separation", 6);
        Rows.With(
            MenuParts.Line("Ljud", new Volume(Settings.Sound, Settings.SetSound)),
            MenuParts.Line("Musik", new Volume(Settings.Music, Settings.SetMusic)),
            MenuParts.Line("Röster", new Volume(Settings.Voices, Settings.SetVoices)
                { TooltipText = Tablet.Words("Folket hummar och grymtar när man klickar på dem eller ger en order. Rösterna följer också ljudets volym.") }),
            Style.Divider(),
            MenuParts.Line("Rådgivarens prat", new Choice<bool>(Settings.Chatter, Settings.SetChatter, (true, "På"), (false, "Av"))),
            Tablet.IsOn ? MenuParts.Line("Mätare", new Choice<bool>(Settings.Meter, Settings.SetMeter, (true, "På"), (false, "Av"))
                { TooltipText = "En rad längst ner som säger hur många bilder i sekunden plattan hinner med och hur mycket minne spelet tar." }) :
            MenuParts.Line("Nya versioner", new Choice<bool>(Settings.NewVersions, Settings.SetNewVersions, (true, "Säg till"), (false, "Av"))
                { TooltipText = "När spelet startar frågar det GitHub vilken version som är den senaste. Inget om dig skickas med." }));
        if (JournalFilm.Exists)
            Rows.With(MenuParts.Line("Filmen vid start", new Choice<FilmAtStart>(Settings.Film, Settings.SetFilm,
                (FilmAtStart.Once, "En gång"), (FilmAtStart.Always, "Varje gång"), (FilmAtStart.Never, "Aldrig"))
                { TooltipText = "Journalfilmen spelas av sig själv första gången spelet startas. Sedan finns den i huvudmenyn." }));
        Rows.With(
            Style.Divider(),
            Tablet.IsOn ? MenuParts.Line("Kartans bilder", new Choice<bool>(Settings.LightPictures, Settings.SetLightPictures, (true, "Lätta"), (false, "Fulla"))
                { TooltipText = "Lätta bilder tar en fjärdedel av minnet, och det syns bara när man zoomar in nära. Gäller från nästa gång spelet startas." }) :
            MenuParts.Line("Skärm", new Choice<bool>(Settings.Fullscreen, Settings.SetFullscreen, (false, "Fönster"), (true, "Helskärm"))),
            MenuParts.Line("Storlek", new Choice<int>(Settings.Scale, Settings.SetScale,
                (Settings.Scales[0], "Liten"), (Settings.Scales[1], "Vanlig"), (Settings.Scales[2], "Stor"))),
            MenuParts.Line("Textens storlek", new Choice<bool>(Settings.LargeText, Settings.SetLargeText, (false, "Vanlig"), (true, "Större"))
                { TooltipText = Tablet.Words("Det berättaren och rådgivaren säger, och förklaringarna när man pekar.") }),
            MenuParts.Line("Dygnets ljus", new Choice<bool>(Settings.DayAndNight, Settings.SetDayAndNight, (true, "På"), (false, "Alltid dag"))
                { TooltipText = "Morgon, kväll och ljus sommarnatt, och en skur ibland. Alltid dag är samma klara ljus hela tiden." }),
            MenuParts.Line("Träden i vinden", new Choice<bool>(Settings.LivelyTrees, Settings.SetLivelyTrees, (true, "Löv för löv"), (false, "Enkelt"))
                { TooltipText = "Löven vänder sig och grenarna gungar när det blåser. Enkelt är lättare för en långsam dator eller surfplatta: då gungar trädet i ett stycke." }),
            Style.Divider(),
            MenuParts.Line("Kartans fart", new Choice<int>(Settings.MapSpeed, Settings.SetMapSpeed,
                (Settings.MapSpeeds[0], "Långsam"), (Settings.MapSpeeds[1], "Vanlig"), (Settings.MapSpeeds[2], "Snabb"))),
            MenuParts.Line("Musen mot kanten", new Choice<bool>(Settings.EdgeScroll, Settings.SetEdgeScroll, (true, "Rullar"), (false, "Av"))),
            Style.Divider(),
            // Licenserna kräver att de här nämns i spelet.
            Style.Wrapped(Style.Small(GameAudio.Credits + "\n" + Style.FontCredits), 460));
    }
}
