using System.Collections.Generic;
using System.Linq;
using Godot;
using Hallonkriget.Game.Net;
using Hallonkriget.Game.View;

namespace Hallonkriget.Game.Ui;

/// <summary>
/// Pratet under en match mot andra, nere till vänster på kartan. En rad syns en stund och bleknar sedan. Enter öppnar fältet
/// och visar det som har sagts, Enter igen skickar och Escape stänger. Med lag väljer man bredvid fältet, eller med Tab, om alla
/// ska se det eller bara laget. En rad om en plats på kartan går att klicka på.
///
/// Med fingrarna visar Skriv först färdiga rader att trycka på: skärmtangentbordet täcker halva kartan, och kommer fram när man
/// trycker i fältet.
/// </summary>
public partial class ChatBox : VBoxContainer
{
    private const float Wide = 380;
    private const int FadeMs = 1500, Few = 5, Many = 10;

    /// <summary>Det man oftast hinner säga i en match: till laget, och till alla.</summary>
    private static readonly string[] ToMates = { "Hjälp!", "Jag anfaller nu", "Vänta på mig", "Håll snåret", "Jag behöver mat", "Jag behöver brädor", "Bra!", "Strax tillbaka" };

    /// <summary>Till den man delar gård med: vem som gör vad.</summary>
    private static readonly string[] ToFarm = { "Jag sköter armén", "Jag sköter bygget", "Kan du ta armén?", "Jag anfaller nu", "Hjälp!", "Vänta på mig", "Bra!", "Strax tillbaka" };
    private static readonly string[] ToAll = { "Hej!", "Vänta lite", "Nu kör vi", "Bra spelat", "Strax tillbaka", "Tack för matchen" };

    private readonly Hud _hud;
    private readonly VBoxContainer _lines = new() { MouseFilter = MouseFilterEnum.Ignore };
    private readonly HBoxContainer _buttons = new(), _entry = new();

    /// <summary>De färdiga raderna. Finns bara på plattan.</summary>
    private readonly HFlowContainer? _ready = Tablet.IsOn ? new() { Visible = false } : null;
    private readonly List<(Talk.Line Line, Control Strip)> _strips = new();
    private LineEdit _field = null!;
    private Button _whom = null!, _point = null!;
    private Talk _talk = null!;

    // Den som är i ett lag talar för det mesta med det.
    private bool _team = true;

    public ChatBox(Hud hud)
    {
        _hud = hud;
        MouseFilter = MouseFilterEnum.Ignore;
    }

    private bool IsOpen => _entry.Visible;

    internal void Place() => (OffsetLeft, OffsetRight, OffsetTop, OffsetBottom) = (Hud.MapLeft + 8, Hud.MapLeft + 8 + Wide, -8, -8);

    public override void _Ready()
    {
        (AnchorTop, AnchorBottom) = (1, 1);
        Place();
        GrowVertical = GrowDirection.Begin;
        AddThemeConstantOverride("separation", 6);
        _lines.AddThemeConstantOverride("separation", 2);

        _field = ChatLog.Field("", Say).Fill();
        _field.GuiInput += e =>
        {
            if (e is not InputEventKey { Pressed: true, Keycode: Key.Escape or Key.Tab } key) return;
            if (key.Keycode == Key.Escape) Close();
            else if (HasMates) Choose(!_team);
            _field.AcceptEvent();
        };
        _whom = MenuParts.Button("", 34);
        _whom.CustomMinimumSize = new Vector2(84, 34);
        _whom.OnPress(() => Choose(!_team));
        _entry.With(_whom, _field);
        if (Tablet.IsOn)
        {
            // Escape finns inte, och fältet ska gå att träffa.
            _whom.CustomMinimumSize = _field.CustomMinimumSize = new Vector2(84, Phone.Tall(44));
            _entry.AddChild(new IconButton(Icons.Symbol("stang"), Phone.Tall(44)) { IconSize = 24 }.OnPress(() => Close()));
        }
        _entry.Visible = false;

        var write = MenuParts.Button("Skriv", 30);
        _point = MenuParts.Button("Peka", 30);
        foreach (var b in new[] { write, _point }) b.CustomMinimumSize = Tablet.IsOn ? new Vector2(84, Phone.Tall(44)) : new Vector2(76, 30);
        write.OnPress(Open);
        _point.OnPress(() => _hud.Tools.Toggle(MapTools.Tool.Point));
        _hud.Card.Explain(write, c => c.Title("Skriv till de andra (Enter)"));
        _hud.Card.Explain(_point, c => c.Title("Peka på kartan (E)").Line($"{(HasTeam ? "Laget" : HasMates ? "De på din gård" : "Alla")} ser platsen och ditt namn. Hos en fiende betyder det anfall här, {(HasMates && !HasTeam ? "" : "på din egen mark hjälp, ")}och annars titta här."));
        _buttons.With(write, _point);
        this.With(_lines, _entry, _buttons);
        if (_ready is not null)
        {
            AddChild(_ready);
            MoveChild(_ready, _entry.GetIndex());
        }

        _talk = NetGame.Talk;
        foreach (var line in _talk.Lines) Add(line);
        _talk.Added += Add;
    }

    public override void _ExitTree() => _talk.Added -= Add;

    private bool HasTeam => _hud.State.Players.Any(p => _hud.State.AreTeammates(p.Id, _hud.Me));

    /// <summary>Finns det några på vår sida: ett lag, eller någon på samma gård?</summary>
    private bool HasMates => HasTeam || _hud.Match is NetMatch { Mates.Count: > 0 };

    private void Choose(bool team)
    {
        _team = team;
        _whom.Text = !team ? "Alla" : HasTeam ? "Laget" : "Gården";
        _field.PlaceholderText = !team ? "Skriv till alla" : HasTeam ? "Skriv till laget" : "Skriv till gården";
        if (_ready is not null) _ready.Visible = Tablet.Fingers;
        if (_ready is null || !Tablet.Fingers)
        {
            _field.GrabFocus();
            return;
        }
        _ready.Clear();
        foreach (string line in !team ? ToAll : HasTeam ? ToMates : ToFarm)
        {
            var key = MenuParts.Button(line, Phone.Tall(44));
            key.CustomMinimumSize = new Vector2(GetThemeDefaultFont().GetStringSize(line, HorizontalAlignment.Left, -1, Style.TextSize).X + 24, Phone.Tall(44));
            _ready.AddChild(key.OnPress(() => Say(line)));
        }
    }

    private void Say(string text)
    {
        if (text.Trim() != "") (_hud.Match as NetMatch)?.Session.Say(text, _team && HasMates);
        Close();
    }

    public void Open()
    {
        if (_hud.Match is not NetMatch) return;
        // Lådan och pratet får inte plats bredvid varandra på en telefon.
        _hud.SetDrawer(false);
        if (Phone.IsOn) PhoneSheet.Enlarge(_entry); // storleken kan ha ändrats sedan matchen började
        (_entry.Visible, _buttons.Visible, _whom.Visible) = (true, false, HasMates);
        Choose(HasMates && _team);
    }

    public bool Close()
    {
        bool open = IsOpen;
        _field.ReleaseFocus();
        _field.Clear();
        (_entry.Visible, _buttons.Visible) = (false, true);
        if (_ready is not null) _ready.Visible = false;
        return open;
    }

    private void Add(Talk.Line line)
    {
        var text = new RichTextLabel { BbcodeEnabled = true, FitContent = true, ScrollActive = false, MouseFilter = MouseFilterEnum.Ignore };
        ChatLog.Dress(text);
        text.AppendText(ChatLog.Marked(line));
        // En kort rad täcker inte mer av kartan än den behöver.
        float wide = GetThemeDefaultFont().GetStringSize(text.GetParsedText(), HorizontalAlignment.Left, -1, ChatLog.LineSize).X + 6;
        text.CustomMinimumSize = new Vector2(Mathf.Min(wide, Wide - 20), 0);
        var strip = new PanelContainer { SizeFlagsHorizontal = SizeFlags.ShrinkBegin, MouseFilter = line.Place is null ? MouseFilterEnum.Ignore : MouseFilterEnum.Stop };
        strip.AddThemeStyleboxOverride("panel", new StyleBoxFlat
        {
            BgColor = new Color(Style.PaperLight, 0.86f), ContentMarginLeft = 10, ContentMarginRight = 10, ContentMarginTop = 3, ContentMarginBottom = 4,
            CornerRadiusTopLeft = 5, CornerRadiusTopRight = 4, CornerRadiusBottomLeft = 4, CornerRadiusBottomRight = 6,
        });
        if (line.Place is { } place)
        {
            strip.MouseDefaultCursorShape = CursorShape.PointingHand;
            strip.GuiInput += e => { if (e is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true }) _hud.LookAt(WorldView.TileCenter(place)); };
        }
        _lines.AddChild(strip.With(text));
        _strips.Add((line, strip));
        while (_strips.Count > Many)
        {
            _strips[0].Strip.QueueFree();
            _strips.RemoveAt(0);
        }
        Fade();
    }

    /// <summary>En lång rad tar längre tid att läsa.</summary>
    private static int ShownMs(Talk.Line line) => 7000 + 70 * line.Text.Length;

    private void Fade()
    {
        ulong now = Time.GetTicksMsec();
        for (int i = 0; i < _strips.Count; i++)
        {
            var (line, strip) = _strips[i];
            float left = ((long)line.At + ShownMs(line) - (long)now) / (float)FadeMs;
            bool shown = IsOpen || left > 0 && i >= _strips.Count - Few;
            strip.Visible = shown;
            strip.Modulate = new Color(1, 1, 1, IsOpen ? 1 : Mathf.Clamp(left, 0, 1));
        }
    }

    public override void _Process(double delta)
    {
        Visible = _hud.Match is NetMatch;
        if (!Visible) return;
        // Medan matchen avgörs syns bara kartan och det någon säger.
        // Bredvid lådan på en telefon ryms inte både knapparna och berättarens rad.
        _buttons.Visible = !IsOpen && !_hud.IsDeciding && !(Phone.IsOn && _hud.DrawerOpen);
        // En telefon är så låg att bara fältet och ett par rader syns ovanför tangentbordet. Då är det de andras rader man vill se.
        if (Phone.IsOn && _ready is not null) _ready.Visible = IsOpen && Tablet.Fingers && !ScreenKeyboard.IsUp;
        MenuParts.SetChosen(_point, _hud.Tools.Current == MapTools.Tool.Point);
        Fade();
    }
}
