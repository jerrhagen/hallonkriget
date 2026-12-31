using System.Linq;
using Godot;
using Hallonkriget.Game.Net;
using Hallonkriget.Net;

namespace Hallonkriget.Game.Ui;

/// <summary>
/// Menyn under spelet: fortsätt, Gårdsboken, spara, ladda, inställningar, huvudmenyn och avsluta. Spelet står still
/// medan den är öppen. Den som lämnar matchen behöver inte spara först: den ligger kvar under Fortsätt.
/// Mot andra går matchen vidare bakom menyn, om ingen pausar den, och det finns inget att spara eller ladda.
/// </summary>
public partial class GameMenu : Control
{
    private readonly Hud _hud;
    private readonly SheetPlace _place = new();
    private int _speed;
    private bool _onPage;

    /// <summary>Det som syntes när menyn öppnades.</summary>
    public Image? Behind { get; private set; }

    /// <summary>Boken är öppnad rakt från spelet: att stänga den är att gå tillbaka dit.</summary>
    private bool _straight;

    /// <summary>Ligger Gårdsboken eller Hela gården uppe? Bladet tar hela kartans plats, så topplisten och rådgivaren går undan så länge.</summary>
    public bool Reading { get; private set; }

    public GameMenu(Hud hud)
    {
        _hud = hud;
        Visible = false;
        // Täcker hela skärmen, så att ett klick bredvid stänger menyn i stället för att träffa kartan.
        SetAnchorsPreset(LayoutPreset.FullRect);
    }

    public override void _Ready()
    {
        _place.MouseFilter = MouseFilterEnum.Ignore;
        (_place.OffsetLeft, _place.AnchorRight, _place.AnchorBottom) = (Phone.IsOn ? 0 : Hud.PanelWidth, 1, 1);
        AddChild(_place);
        AddChild(new KeyFocus());
    }

    private void ShowButtons()
    {
        _onPage = Reading = false;
        _place.Clear();
        var rows = new VBoxContainer { CustomMinimumSize = new Vector2(230, 0) };
        rows.AddThemeConstantOverride("separation", 6);
        _place.AddChild(new PanelContainer().With(rows));
        AddButtons(rows);
        if (Phone.IsOn) TwoColumns(rows);
    }

    /// <summary>En telefon är för låg för hela raden av knappar. De delas i två spalter, läst neråt.</summary>
    private static void TwoColumns(VBoxContainer rows)
    {
        var buttons = rows.GetChildren().OfType<Button>().ToList();
        var columns = new HBoxContainer();
        columns.AddThemeConstantOverride("separation", 10);
        int half = (buttons.Count + 1) / 2;
        foreach (var part in new[] { buttons.Take(half), buttons.Skip(half) })
        {
            var column = new VBoxContainer { CustomMinimumSize = new Vector2(210, 0) };
            column.AddThemeConstantOverride("separation", 10);
            foreach (var b in part)
            {
                b.Reparent(column);
                b.CustomMinimumSize = new Vector2(0, 52);
            }
            columns.AddChild(column);
        }
        foreach (var line in rows.GetChildren()) line.QueueFree();
        rows.AddChild(columns);
    }

    private void AddButtons(VBoxContainer rows)
    {
        rows.With(MenuParts.Button("Fortsätt").OnPress(Close), MenuParts.Button("Gårdsboken").OnPress(() => ShowBook(null)));
        // På en dator och en platta har loggen sin knapp i raden överst.
        if (Phone.IsOn && !_hud.IsReplay) rows.AddChild(MenuParts.Button("Vad som har hänt").OnPress(() => { Close(); _hud.ToggleNews(); }));
        if (_hud.IsReplay)
        {
            rows.With(
                MenuParts.Button("Inställningar").OnPress(() => ShowPage(new SettingsPage(ShowButtons))),
                Style.Divider(),
                MenuParts.Button("Till repriserna").OnPress(() => _hud.ReplaysRequested?.Invoke()),
                MenuParts.Button("Till huvudmenyn").OnPress(() => _hud.LeaveRequested?.Invoke()),
                MenuParts.Button("Avsluta").OnPress(() => _hud.QuitRequested?.Invoke()));
            return;
        }
        if (_hud.Match.IsNetwork)
        {
            // Den som lämnar en match mot andra kommer inte tillbaka, så knappen frågar en gång.
            var leave = MenuParts.Button("Lämna matchen");
            bool asked = false;
            leave.OnPress(() =>
            {
                if (asked || _hud.State.Winner >= 0 || _hud.Match is NetMatch { Session.Phase: SessionPhase.Ended }) _hud.LeaveRequested?.Invoke();
                else leave.Text = "Datorn tar över. Lämna?";
                asked = true;
            });
            if (_hud.Match is NetMatch { Session.Phase: SessionPhase.Playing } net && _hud.State.Winner < 0)
                rows.AddChild(MenuParts.Button(net.Paused ? "Sätt igång spelet" : "Pausa för alla").OnPress(() => { Close(); _hud.TogglePause(); }));
            rows.With(
                MenuParts.Button("Inställningar").OnPress(() => ShowPage(new SettingsPage(ShowButtons))),
                Style.Divider(),
                leave);
            return;
        }
        rows.With(
            MenuParts.Button("Spara").OnPress(() => { _hud.SaveRequested?.Invoke(SaveFiles.Fresh); Close(); }),
            MenuParts.Button("Ladda").OnPress(() => ShowPage(new LoadPage(_hud.Data, path => { Close(); _hud.LoadRequested?.Invoke(path); }, ShowButtons))),
            MenuParts.Button("Inställningar").OnPress(() => ShowPage(new SettingsPage(ShowButtons))),
            Style.Divider());
        if (_hud.Mission is not null) rows.With(
            MenuParts.Button("Börja om uppdraget").OnPress(() => _hud.AgainRequested?.Invoke()),
            MenuParts.Button("Till kartbordet").OnPress(() => _hud.TableRequested?.Invoke()));
        rows.With(
            MenuParts.Button("Till huvudmenyn").OnPress(() => _hud.LeaveRequested?.Invoke()),
            MenuParts.Button("Avsluta").OnPress(() => _hud.QuitRequested?.Invoke()));
    }

    private void ShowPage(Sheet page)
    {
        _onPage = true;
        Reading = page is BookPage or FarmPage;
        _place.Clear();
        _place.AddChild(page);
    }

    public void Open()
    {
        if (Visible) return;
        Stop();
        ShowButtons();
    }

    /// <summary>Slår upp Gårdsboken rakt från spelet.</summary>
    public void OpenBook(BookTopic? topic)
    {
        if (Visible) return;
        Stop();
        _straight = true;
        ShowBook(topic);
    }

    /// <summary>Lägger fram översikten över hela gården, från förrådsfliken.</summary>
    public void OpenFarm()
    {
        if (Visible) return;
        Stop();
        _straight = true;
        ShowPage(new FarmPage(_hud, Close));
    }

    private void ShowBook(BookTopic? topic) => ShowPage(new BookPage(_hud.Data, _hud.Faction, topic, Back, _hud.IsField, _hud.State.HasGang));

    private void Stop()
    {
        Behind = _hud.Match.IsNetwork ? null : Gard.Open?.Screen();
        _speed = _hud.Match.Speed;
        _hud.Match.Speed = 0;
        _straight = false;
        Visible = true;
        _hud.Card.PutAway();
        if (Phone.IsOn) (_place.OffsetLeft, _place.OffsetRight) = (Phone.Left, -Phone.Right);
        _hud.RefreshSoon();
    }

    public void Close()
    {
        if (!Visible) return;
        Visible = Reading = false;
        Behind = null;
        _place.Clear();
        _hud.Match.Speed = _speed;
        _hud.RefreshSoon();
    }

    /// <summary>Escape: från en sida tillbaka till knapparna, annars tillbaka till spelet.</summary>
    public void Back()
    {
        if (_onPage && !_straight) ShowButtons();
        else Close();
    }

    public override void _GuiInput(InputEvent e)
    {
        // Hjulet rullar en sida, och det som blir över när den är slut ska inte stänga den.
        if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left or MouseButton.Right }) Close();
        AcceptEvent();
    }
}
