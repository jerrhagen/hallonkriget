using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Hallonkriget.Game.View;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Replay;

namespace Hallonkriget.Game.Ui;

/// <summary>
/// Huvudmenyn: panelen till vänster, som i spelet, med skylten och knapparna, och en bild av gården bakom
/// (MenuPicture). Sidorna i MenuPages.cs öppnas bredvid panelen, en i taget.
/// </summary>
public partial class MainMenu : Node
{
    private readonly GameData _data;
    private readonly string _first;
    private readonly Dictionary<string, Button> _buttons = new();
    private readonly SheetPlace _place = new();
    private readonly PanelContainer _panel = new() { OffsetRight = Hud.PanelWidth, AnchorBottom = 1 };
    private readonly Label _note = Style.Text("", Style.SmallSize, Style.Red);
    private readonly VBoxContainer _news = new();
    private string _open = "";

    /// <summary>Sidan boken slås upp på, för --bok, eller null för den som var framme sist.</summary>
    public BookTopic? BookTopicWanted { get; init; }

    public event Action<MatchChoice>? StartRequested;
    public event Action<string>? LoadRequested, WatchRequested;
    public event Action? CampaignRequested, FilmRequested;

    /// <summary>En match mot andra har börjat och ligger i NetGame.</summary>
    public event Action? NetMatchStarted;

    /// <summary>first är sidan som ska vara öppen från början: nytt, ladda, flera, repriser, boken eller installningar.</summary>
    public MainMenu(GameData data, string first)
    {
        (_data, _first) = (data, first);
    }

    public override void _Ready()
    {
        // Sidorna mäter hur mycket plats kameran lämnar redan när de läggs fram.
        Phone.Measure(GetViewport());
        AddChild(new MenuPicture { Name = "Bild" });
        var layer = new CanvasLayer { Name = "Lager", Layer = 5 };
        AddChild(layer);
        var root = new Control { Theme = Style.Build(), MouseFilter = Control.MouseFilterEnum.Ignore };
        root.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        layer.AddChild(root);
        root.AddChild(new KeyFocus());

        _place.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        _place.OffsetLeft = Hud.PanelWidth;
        _place.MouseFilter = Control.MouseFilterEnum.Ignore;
        root.AddChild(_place);

        root.AddChild(_panel);
        var rows = new VBoxContainer();
        rows.AddThemeConstantOverride("separation", 8);
        _panel.AddChild(Phone.IsOn ? new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled }.Rolling(rows.Fill()) : rows);
        var sign = new TextureRect
        {
            Texture = Pictures.Get(Icons.Symbol("skylt")), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, CustomMinimumSize = new Vector2(Hud.InnerWidth, Phone.IsOn ? 52 : 78),
        };
        var air = new Control { CustomMinimumSize = new Vector2(0, 14), Visible = !Phone.IsOn };
        rows.With(sign, air);

        Add(rows, "kampanj", "Kampanj", () => CampaignRequested?.Invoke());
        Add(rows, "nytt", "Nytt spel", () => Toggle("nytt"));
        bool interrupted = AutoSaves.WasInterrupted(GameFiles.SaveDir);
        var latest = SaveFiles.Latest(_data, interrupted);
        // Den som aldrig har spelat har inget att fortsätta.
        if (latest is not null)
        {
            Add(rows, "fortsatt", "Fortsätt", () => LoadRequested?.Invoke(latest.Path));
            // Uppdragens namn är för långa för en rad.
            var what = Style.Wrapped(Style.Small($"{latest.Title}, {latest.Progress.ToLowerInvariant()}"), Hud.InnerWidth);
            what.HorizontalAlignment = HorizontalAlignment.Center;
            rows.With(what);
            if (interrupted)
            {
                string when = latest.Saved.ToString(latest.Saved.Date == DateTime.Today ? "HH:mm" : "yyyy-MM-dd HH:mm");
                var why = Style.Wrapped(Style.Text($"Spelet stängdes oväntat. Det sparades senast {when}.", Style.SmallSize, Style.Red), Hud.InnerWidth);
                why.HorizontalAlignment = HorizontalAlignment.Center;
                rows.With(why);
            }
        }
        Add(rows, "ladda", "Ladda", () => Toggle("ladda"));
        Add(rows, "flera", "Flera spelare", () => Toggle("flera"));
        Add(rows, "repriser", "Repriser", () => Toggle("repriser"));
        Add(rows, "boken", "Gårdsboken", () => Toggle("boken"));
        if (JournalFilm.Exists) Add(rows, "filmen", "Journalfilmen", () => FilmRequested?.Invoke());
        Add(rows, "installningar", "Inställningar", () => Toggle("installningar"));
        rows.AddChild(new Control { SizeFlagsVertical = Control.SizeFlags.ExpandFill, MouseFilter = Control.MouseFilterEnum.Ignore });
        rows.AddChild(_note);
        rows.AddChild(_news);
        if (Phone.IsOn) Say("");
        Add(rows, "avsluta", "Avsluta", () => GetTree().Quit());
        var version = Style.Small($"Version {GameVersion.Current}");
        version.HorizontalAlignment = HorizontalAlignment.Center;
        rows.AddChild(version);
        if (Phone.IsOn) Pair(rows, ("kampanj", "nytt"), ("ladda", "repriser"), ("flera", "boken"), ("installningar", "avsluta"));
        SetProcess(Phone.IsOn);
        ShowNews();
        NewVersion.Changed += ShowNews;
        Settings.Changed += ShowNews;

        if (_buttons.ContainsKey(_first) && _first is not ("fortsatt" or "avsluta" or "filmen")) Toggle(_first);
        GetTree().Root.SizeChanged += ForgetIcons;

        // Telefonens mått. På datorn och plattan står raderna så glest som fönstret räcker till.
        void Fit()
        {
            bool low = root.Size.Y < 390;
            int gap = low ? 3 : 5;
            rows.AddThemeConstantOverride("separation", gap);
            foreach (var button in _buttons.Values) button.CustomMinimumSize = button.CustomMinimumSize with { Y = Phone.Finger };
            // Raden om en ny version behöver platsen där den egna står, och knapparna går inte att göra lägre. Skylten tar det som blir över.
            version.Visible = !_news.Visible;
            float frame = _panel.GetCombinedMinimumSize().Y - _panel.GetChild<Control>(0).GetCombinedMinimumSize().Y;
            float left = root.Size.Y - frame - rows.GetChildren().OfType<Control>().Where(c => c.Visible && c != sign).Sum(c => c.GetCombinedMinimumSize().Y + gap);
            sign.Visible = left >= 26;
            sign.CustomMinimumSize = sign.CustomMinimumSize with { Y = Mathf.Clamp(left, 26, low ? 40 : 52) };
        }
        if (Phone.IsOn)
        {
            root.Resized += Fit;
            rows.MinimumSizeChanged += Fit;
            Fit();
        }
        else MenuFit.Keep(root, _panel, rows, sign, air, _buttons.Values);
    }

    private const float ButtonHeight = 44;

    /// <summary>En telefon är för låg för alla knapparna under varandra, så de står två och två. Bara Fortsätt har en egen rad.</summary>
    private void Pair(VBoxContainer rows, params (string Left, string Right)[] pairs)
    {
        foreach (var (left, right) in pairs)
        {
            var row = new HBoxContainer();
            row.AddThemeConstantOverride("separation", 4);
            rows.AddChild(row);
            rows.MoveChild(row, _buttons[left].GetIndex());
            foreach (var b in new[] { _buttons[left], _buttons[right] })
            {
                b.Reparent(row);
                b.CustomMinimumSize = new Vector2(1, 0);
                b.AddThemeFontSizeOverride("font_size", Style.TextSize);
                b.Fill();
            }
        }
    }

    /// <summary>Bara på en telefon: menyn och sidorna håller sig undan för kameran, som byter sida när man vänder på den.</summary>
    public override void _Process(double delta)
    {
        Phone.Measure(GetViewport());
        (_panel.OffsetLeft, _panel.OffsetRight) = (Phone.Left, Phone.Left + Hud.PanelWidth);
        (_place.OffsetLeft, _place.OffsetRight) = (Phone.Left + (_panel.Visible ? Hud.PanelWidth : 0), -Phone.Right);
    }

    public override void _ExitTree()
    {
        GetTree().Root.SizeChanged -= ForgetIcons;
        NewVersion.Changed -= ShowNews;
        Settings.Changed -= ShowNews;
    }

    /// <summary>
    /// En egen metod, för en ny meny kommer innan den förra har gått: de avlöser varandra i samma bildruta. Kopplade båda in
    /// Icons.Forget fick den nya nej, och den gamla tog kopplingen med sig (sim.tests/Release/SignalTests.cs).
    /// </summary>
    private void ForgetIcons() => Icons.Forget();

    /// <summary>Raden om att det finns en nyare version. Knappen öppnar sidan i webbläsaren.</summary>
    private void ShowNews()
    {
        _news.Clear();
        if (Phone.IsOn) _news.Visible = NewVersion.Found is not null && Settings.NewVersions;
        if (NewVersion.Found is not { } version || !Settings.NewVersions) return;
        var fetch = MenuParts.Button("Hämta", 34);
        fetch.CustomMinimumSize = new Vector2(84, 34);
        if (Phone.IsOn) PhoneSheet.Enlarge(fetch);
        _news.AddChild(new HBoxContainer().With(Style.Text($"Version {version} finns").Fill(), fetch.OnPress(NewVersion.OpenPage)));
    }

    private Button Add(VBoxContainer rows, string id, string text, Action press)
    {
        var b = MenuParts.Button(text, ButtonHeight);
        b.ThemeTypeVariation = Style.MenuButton;
        b.OnPress(press);
        rows.AddChild(b);
        return _buttons[id] = b;
    }

    /// <summary>Öppnar en sida, eller stänger den om den redan är öppen.</summary>
    private void Toggle(string page)
    {
        Say("");
        _place.Clear();
        _open = _open == page ? "" : page;
        FillWindow(PageFillsWindow);
        Control? sheet = _open switch
        {
            "nytt" => new NewGamePage(_data, choice => StartRequested?.Invoke(choice), Close),
            "ladda" => new LoadPage(_data, path => LoadRequested?.Invoke(path), Close),
            "flera" => Lobby(),
            "repriser" => new LoadPage(_data, path => WatchRequested?.Invoke(path), Close, replays: true),
            "boken" => new BookPage(_data, null, BookTopicWanted, Close),
            "installningar" => new SettingsPage(Close),
            _ => null,
        };
        if (sheet is not null) _place.AddChild(sheet);
        foreach (var (id, button) in _buttons) MenuParts.SetChosen(button, id == _open);
    }

    private LobbyPage Lobby()
    {
        var page = _lobby = new LobbyPage(_data, () => NetMatchStarted?.Invoke(), Close);
        page.Filled += FillWindow;
        return page;
    }

    private LobbyPage? _lobby;

    /// <summary>På en telefon får sidorna inte plats bredvid menyn. De stängs med krysset eller bakåtknappen, som i en match.</summary>
    private bool PageFillsWindow => Phone.IsOn && _open != "";

    /// <summary>Lobbyn tar hela fönstret. Annars står menyn till vänster.</summary>
    private void FillWindow(bool full)
    {
        _panel.Visible = !full;
        _place.OffsetLeft = full ? 0 : Hud.PanelWidth;
    }

    private void Close()
    {
        if (_open != "") Toggle(_open);
    }

    public void LoadFailed(string? why) => Say(why ?? "Det gick inte att ladda.");

    /// <summary>Raden ovanför Avsluta. På en telefon tar den ingen plats när den är tom, så att menyn slipper rulla.</summary>
    private void Say(string what)
    {
        _note.Text = what;
        if (Phone.IsOn) _note.Visible = what.Length > 0;
    }

    public override void _UnhandledInput(InputEvent e)
    {
        // I lobbyn sitter fler och väntar, och därifrån går man med knappen.
        if (e is InputEventKey { Pressed: true, Keycode: Key.Escape } && (_panel.Visible || PageFillsWindow) && !(_open == "flera" && _lobby is { InLobby: true })) Close();
    }
}
