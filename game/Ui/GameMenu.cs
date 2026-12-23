using Godot;
using Hallonkriget.Game.Net;
using Hallonkriget.Net;

namespace Hallonkriget.Game.Ui;

/// <summary>
/// Menyn under spelet: fortsätt, spara, ladda, inställningar, huvudmenyn och avsluta. Spelet står still
/// medan den är öppen. Den som lämnar matchen behöver inte spara först: den ligger kvar under Fortsätt.
/// Mot andra går matchen vidare bakom menyn, och det finns inget att spara eller ladda.
/// </summary>
public partial class GameMenu : Control
{
    private readonly Hud _hud;
    private readonly SheetPlace _place = new();
    private int _speed;
    private bool _onPage;

    /// <summary>Det som syntes när menyn öppnades.</summary>
    public Image? Behind { get; private set; }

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
        (_place.OffsetLeft, _place.AnchorRight, _place.AnchorBottom) = (Hud.PanelWidth, 1, 1);
        AddChild(_place);
        AddChild(new KeyFocus());
    }

    private void ShowButtons()
    {
        _onPage = false;
        _place.Clear();
        var rows = new VBoxContainer { CustomMinimumSize = new Vector2(230, 0) };
        rows.AddThemeConstantOverride("separation", 6);
        _place.AddChild(new PanelContainer().With(rows));
        rows.AddChild(MenuParts.Button("Fortsätt").OnPress(Close));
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
        _place.Clear();
        _place.AddChild(page);
    }

    public void Open()
    {
        if (Visible) return;
        Behind = _hud.Match.IsNetwork ? null : Gard.Open?.Screen();
        _speed = _hud.Match.Speed;
        _hud.Match.Speed = 0;
        ShowButtons();
        Visible = true;
        _hud.RefreshSoon();
    }

    public void Close()
    {
        if (!Visible) return;
        (Visible, Behind) = (false, null);
        _hud.Match.Speed = _speed;
        _hud.RefreshSoon();
    }

    /// <summary>Escape: från en sida tillbaka till knapparna, annars tillbaka till spelet.</summary>
    public void Back()
    {
        if (_onPage) ShowButtons();
        else Close();
    }

    public override void _GuiInput(InputEvent e)
    {
        if (e is InputEventMouseButton { Pressed: true }) Close();
        AcceptEvent();
    }
}
