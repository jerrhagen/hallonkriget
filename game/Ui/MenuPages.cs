using System;
using System.Collections.Generic;
using Godot;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Data;

namespace Hallonkriget.Game.Ui;

/// <summary>Nytt spel: karta, läger, svårighetsgrad och frö.</summary>
public partial class NewGamePage : Sheet
{
    private const float Half = 288;

    private readonly Dictionary<string, Button> _maps = new();
    private readonly Dictionary<Faction, Button> _factions = new();
    private readonly Label _about = Style.Small("");
    private readonly LineEdit _seed = new() { MaxLength = 18, CustomMinimumSize = new Vector2(110, 34) };
    private string _map = "";
    private Faction _faction = Faction.Torpet;
    private Difficulty _difficulty = Difficulty.Normal;

    public NewGamePage(GameData data, Action<MatchChoice> start, Action close) : base("Nytt spel", 640, close)
    {
        var maps = MapInfo.ForTwo();
        var top = new HBoxContainer();
        top.AddThemeConstantOverride("separation", 20);

        // Kartorna rullar i sidled när de är fler än en.
        var strip = new HBoxContainer();
        strip.AddThemeConstantOverride("separation", 6);
        foreach (var info in maps)
        {
            var b = MenuParts.Button("", 182);
            b.CustomMinimumSize = new Vector2(Half, 182);
            var name = Style.Heading(info.Name);
            name.HorizontalAlignment = HorizontalAlignment.Center;
            b.Containing(new VBoxContainer().With(new MapThumb(info.Map, new Vector2(Half - 20, 136)), name));
            b.OnPress(() => { _map = info.Map.Id; Mark(); });
            _maps[info.Map.Id] = b;
            strip.AddChild(b);
        }
        var scroll = new ScrollContainer { CustomMinimumSize = new Vector2(Half, maps.Count > 1 ? 196 : 182), VerticalScrollMode = ScrollContainer.ScrollMode.Disabled };
        top.AddChild(scroll.With(strip));
        if (maps.Count > 0) _map = maps[0].Map.Id;

        var right = new VBoxContainer().Fill();
        right.AddThemeConstantOverride("separation", 8);
        right.With(
            Style.Heading("Svårighet"),
            new Choice<Difficulty>(_difficulty, d => { _difficulty = d; Mark(); }, (Difficulty.Easy, "Lätt"), (Difficulty.Normal, "Normal"), (Difficulty.Hard, "Svår")),
            Style.Wrapped(_about, Half),
            new Control { CustomMinimumSize = new Vector2(0, 2) },
            Style.Heading("Frö"),
            SeedRow(),
            Style.Small("Samma frö ger samma match."));
        top.AddChild(right);
        Rows.AddChild(top);

        var factions = new HBoxContainer();
        factions.AddThemeConstantOverride("separation", 8);
        factions.With(FactionButton(data, Faction.Torpet), FactionButton(data, Faction.Storgarden));
        Rows.AddChild(factions);

        var go = MenuParts.Button("Starta", 44);
        go.AddThemeFontSizeOverride("font_size", 16);
        go.CustomMinimumSize = new Vector2(180, 44);
        go.SizeFlagsHorizontal = SizeFlags.ShrinkEnd;
        go.Disabled = maps.Count == 0;
        go.OnPress(() => start(new MatchChoice(_map, _faction, _difficulty, Seed())));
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
        const float height = 214;
        var b = MenuParts.Button("", height);
        b.CustomMinimumSize = new Vector2(298, height);
        string home = faction == Faction.Torpet ? "stugan" : "mangardsbyggnaden";
        var picture = new Control { CustomMinimumSize = new Vector2(276, 122), MouseFilter = MouseFilterEnum.Ignore };
        picture.Draw += () => Icons.Draw(picture, Icons.House(data.Building(home), faction)!, new Rect2(18, 0, 122, 122));
        var hero = new DollIcon(faction == Faction.Torpet ? "t_gubben" : "s_gubben", 104, whole: true) { Position = new Vector2(156, 18) };
        picture.AddChild(hero);
        var words = Style.Wrapped(Style.Small(Catalog.Describe(faction)), 276);
        b.Containing(new VBoxContainer().With(picture, Style.Heading(Catalog.Name(faction)), words));
        b.OnPress(() => { _faction = faction; Mark(); });
        _factions[faction] = b;
        return b;
    }

    private void Mark()
    {
        foreach (var (id, b) in _maps) MenuParts.SetChosen(b, id == _map);
        foreach (var (faction, b) in _factions) MenuParts.SetChosen(b, faction == _faction);
        _about.Text = _difficulty switch
        {
            Difficulty.Easy => "Grannen bygger långsamt och anfaller inte först.",
            Difficulty.Hard => "Grannen bygger fort, samlar en större styrka och har en reserv hemma.",
            _ => "Grannen anfaller när han har folk nog.",
        };
    }
}

/// <summary>Ladda: alla sparfiler, nyast först.</summary>
public partial class LoadPage : Sheet
{
    private readonly GameData _data;
    private readonly Action<string> _load;
    private readonly VBoxContainer _list = new VBoxContainer().Fill();
    private string? _removing;

    public LoadPage(GameData data, Action<string> load, Action close) : base("Ladda", 560, close)
    {
        (_data, _load) = (data, load);
        _list.AddThemeConstantOverride("separation", 3);
        var scroll = new ScrollContainer { CustomMinimumSize = new Vector2(0, 380), HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        scroll.GetVScrollBar().CustomMinimumSize = new Vector2(14, 0);
        Rows.AddChild(scroll.With(_list.BesideScrollbar()));
        Fill();
    }

    private void Fill()
    {
        _list.Clear();
        var files = SaveFiles.All(_data);
        if (files.Count == 0) _list.AddChild(Style.Small("Inget är sparat än."));
        foreach (var f in files) _list.AddChild(Row(f));
    }

    private Control Row(SaveFile file)
    {
        var row = new HBoxContainer().Fill();
        var b = MenuParts.Button("", 48).Fill();
        b.Disabled = !file.Playable;
        var when = Style.Text(file.Saved.ToString("yyyy-MM-dd HH:mm"), 13, Style.Faded);
        var words = new VBoxContainer().Fill();
        words.AddThemeConstantOverride("separation", -2);
        words.With(Style.Text(file.Title), Style.Small(file.Playable ? file.Progress : "Sparad i en äldre version av spelet. Går inte att öppna."));
        b.Containing(new HBoxContainer().With(words, when), 6);
        b.OnPress(() => _load(file.Path));

        var remove = _removing == file.Path ? MenuParts.Button("Ta bort", 48) : new IconButton(Icons.Symbol("stang"), 32) { IconSize = 18 };
        if (_removing == file.Path) remove.CustomMinimumSize = new Vector2(78, 48);
        remove.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        remove.OnPress(() =>
        {
            // Första klicket frågar. Filen hamnar i papperskorgen.
            if (_removing == file.Path) OS.MoveToTrash(file.Path);
            _removing = _removing == file.Path ? null : file.Path;
            Fill();
        });
        return row.With(b, remove);
    }
}

/// <summary>Inställningarna. Samma sida i huvudmenyn och i menyn under spelet.</summary>
public partial class SettingsPage : Sheet
{
    public SettingsPage(Action close) : base("Inställningar", 520, close)
    {
        Rows.With(
            MenuParts.Line("Ljud", new Volume(Settings.Sound, Settings.SetSound)),
            MenuParts.Line("Musik", new Volume(Settings.Music, Settings.SetMusic)),
            Style.Divider(),
            MenuParts.Line("Rådgivarens prat", new Choice<bool>(Settings.Chatter, Settings.SetChatter, (true, "På"), (false, "Av"))),
            Style.Divider(),
            MenuParts.Line("Skärm", new Choice<bool>(Settings.Fullscreen, Settings.SetFullscreen, (false, "Fönster"), (true, "Helskärm"))),
            MenuParts.Line("Storlek", new Choice<int>(Settings.Scale, Settings.SetScale,
                (Settings.Scales[0], "Liten"), (Settings.Scales[1], "Vanlig"), (Settings.Scales[2], "Stor"))));
    }
}

/// <summary>
/// Flera spelare. Fälten finns och namnet och adressen sparas, men knapparna är avstängda tills lobbyn kan
/// starta en match över nätet (game/Net/).
/// </summary>
public partial class LobbyPage : Sheet
{
    public LobbyPage(Action close) : base("Flera spelare", 520, close)
    {
        var name = new LineEdit { Text = Settings.PlayerName, MaxLength = 24, CustomMinimumSize = new Vector2(280, 34) };
        name.TextChanged += Settings.SetPlayerName;
        var address = new LineEdit { Text = Settings.HostAddress, MaxLength = 64, CustomMinimumSize = new Vector2(280, 34), PlaceholderText = "192.168.1.10" };
        address.TextChanged += Settings.SetHostAddress;
        var maps = MapInfo.ForTwo();
        var options = new (string, string)[maps.Count];
        for (int i = 0; i < maps.Count; i++) options[i] = (maps[i].Map.Id, maps[i].Name);

        Rows.With(
            MenuParts.Line("Namn", name),
            MenuParts.Line("Läger", new Choice<Faction>(Faction.Torpet, null, (Faction.Torpet, "Torpet"), (Faction.Storgarden, "Storgården"))),
            Style.Divider(),
            MenuParts.Line("Karta", new Choice<string>(maps.Count > 0 ? maps[0].Map.Id : "", null, options)),
            Closed("Öppna gården för andra"),
            Style.Divider(),
            MenuParts.Line("Värdens adress", address),
            Closed("Anslut"),
            Style.Small("Det går inte att spela över nätet än."));
    }

    private static Button Closed(string text)
    {
        var b = MenuParts.Button(text, 38);
        b.CustomMinimumSize = new Vector2(220, 38);
        b.SizeFlagsHorizontal = SizeFlags.ShrinkEnd;
        b.Disabled = true;
        return b;
    }
}
