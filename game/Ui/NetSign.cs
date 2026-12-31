using System;
using Godot;
using Hallonkriget.Game.Net;
using Hallonkriget.Net;

namespace Hallonkriget.Game.Ui;

/// <summary>
/// Beskedet om förbindelsen i en match mot andra, och knapparna för det man kan göra åt den. Det står alltid på samma ställe,
/// överst på kartan, så att den täcker så lite som möjligt.
///
/// Väntar spelet på någon är det först bara en rad: det mesta går över på ett par sekunder. Drar det ut på tiden kommer
/// nedräkningen tills datorn tar över, och knapparna för att vänta längre eller låta den göra det genast.
/// </summary>
public partial class NetSign : PanelContainer
{
    private const float TextWidth = 400;

    /// <summary>Så länge räcker det med en rad.</summary>
    private const int CalmMs = 3000;

    private readonly Hud _hud;
    private readonly Label _text = Style.Heading(""), _detail = Style.Small("");
    private readonly HBoxContainer _buttons = new() { SizeFlagsHorizontal = SizeFlags.ShrinkCenter };
    private string _shown = "";

    public NetSign(Hud hud)
    {
        _hud = hud;
        Visible = false;
    }

    public override void _Ready()
    {
        AddThemeStyleboxOverride("panel", Style.Nine("pratbubbla"));
        foreach (var label in new[] { _text, _detail })
        {
            label.HorizontalAlignment = HorizontalAlignment.Center;
            label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        }
        _buttons.AddThemeConstantOverride("separation", 8);
        var rows = new VBoxContainer();
        rows.AddThemeConstantOverride("separation", 4);
        AddChild(rows.With(_text, _detail, _buttons));
        AnchorLeft = AnchorRight = 0.5f;
        GrowHorizontal = GrowDirection.Both;
    }

    public void Refresh()
    {
        if (_hud.Match is not NetMatch net || net.Situation is not { Kind: not Trouble.None } now || _hud.State.Winner >= 0 && now.Kind is not (Trouble.Apart or Trouble.LobbyOpen))
        {
            Visible = false;
            return;
        }
        bool calm = now.Kind == Trouble.Waiting && net.Session.StalledMs < CalmMs;
        Visible = true;
        _text.Text = now.Text;
        _detail.Text = calm ? "" : now.Detail;
        _detail.Visible = _detail.Text != "";
        // Knapparna byggs bara om när de ska vara andra, annars försvinner de under musen.
        string shape = $"{now.Kind}/{calm}/{net.Session.PatienceLeftMs >= 0}/{net.Session.ResumeInMs >= 0}/{net.CanOpenLobby}/{net.Session.FarmsGoOn}";
        if (shape != _shown)
        {
            _shown = shape;
            _buttons.Clear();
            if (!calm) AddButtons(net, now.Kind);
            _buttons.Visible = _buttons.GetChildCount() > 0;
        }
        Place(now.Detail == "" || calm);
    }

    /// <summary>En kort rad får vara så smal som den är.</summary>
    private void Place(bool one)
    {
        var font = _text.GetThemeFont("font");
        float wide = Mathf.Min(TextWidth, Mathf.Ceil(font.GetStringSize(_text.Text, HorizontalAlignment.Left, -1, 16).X) + 4);
        _text.CustomMinimumSize = new Vector2(one ? wide : TextWidth, 0);
        _detail.CustomMinimumSize = new Vector2(TextWidth, 0);
        Size = Vector2.Zero;
        // Mitt emellan panelen och spelarnas lapp, som inte får döljas: där står vem det gäller.
        OffsetLeft = OffsetRight = (Hud.MapLeft - _hud.CornerWidth) / 2;
        // Berättarens papper ligger ovanför och är olika högt. Det som står på det ska gå att läsa medan någon har pausat.
        OffsetTop = OffsetBottom = Mathf.Max(112, _hud.NarratorBottom + 6);
    }

    private void AddButtons(NetMatch net, Trouble kind)
    {
        void Button(string text, Action press)
        {
            var b = MenuParts.Button(text);
            b.CustomMinimumSize = new Vector2(168, Phone.Tall(34));
            _buttons.AddChild(b.OnPress(press));
        }
        void Ask(string text, Wish wish) => Button(text, () => net.Session.Request(wish));
        switch (kind)
        {
            case Trouble.Waiting when net.Session.PatienceLeftMs >= 0:
                Ask("Vänta längre", Wish.WaitLonger);
                Ask(net.Session.FarmsGoOn ? "Spela vidare" : "Låt datorn ta över", Wish.LetComputer);
                break;
            case Trouble.Paused:
                Button(net.Session.ResumeInMs >= 0 ? "Vänta" : "Fortsätt", net.TogglePause);
                break;
            case Trouble.Alone:
                Ask("Spela mot datorn", Wish.LetComputer);
                Button("Till menyn", () => _hud.LeaveRequested?.Invoke());
                break;
            case Trouble.LobbyOpen:
                Button("Till lobbyn", _hud.ToLobby);
                break;
            case Trouble.Apart:
                if (net.CanOpenLobby) Button("Till lobbyn", _hud.ToLobby);
                Button("Till menyn", () => _hud.LeaveRequested?.Invoke());
                break;
            case Trouble.Ended:
                if (NetGame.CanRejoin) Button("Anslut igen", () =>
                {
                    NetGame.SetRetry();
                    _hud.LobbyRequested?.Invoke();
                });
                Button("Till menyn", () => _hud.LeaveRequested?.Invoke());
                break;
        }
    }
}
