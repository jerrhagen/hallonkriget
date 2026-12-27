using System;
using System.Collections.Generic;
using Godot;
using Hallonkriget.Game.Net;
using Hallonkriget.Net;
using Hallonkriget.Sim.Replay;

namespace Hallonkriget.Game.Ui;

/// <summary>
/// Flera spelare på en telefon. Sidan tar hela skärmen, och lobbyn är delad i flikar i stället för att ligga på ett enda blad: då blir
/// allt så stort att det går att träffa. Raden längst ner, med vad man väntar på och knapparna Lämna och Starta eller Klar, syns
/// alltid. Det flikarna visar är samma bord, inbjudan och prat som på en dator.
/// </summary>
public partial class LobbyPage
{
    private enum Tab { Seats, Map, Rules, Invite, Talk }

    /// <summary>Bredare än så blir raderna svåra att följa med ögat.</summary>
    private const float Widest = 860;

    /// <summary>Bladets ram och luften innanför den, till vänster och höger tillsammans.</summary>
    private const float Frame = 36;

    private Tab _tab = Tab.Seats;
    private HBoxContainer? _tabs;
    private VBoxContainer _content = null!;
    private int _unread;
    private Talk? _heard;

    /// <summary>Är man i en lobby? Därifrån går man med Lämna, inte med bakåtknappen: de andra sitter och väntar.</summary>
    public bool InLobby => _laidOut;

    /// <summary>Det som får plats mellan kanterna.</summary>
    private Vector2 Room()
    {
        var view = GetViewportRect().Size;
        return new Vector2(Mathf.Min(Widest, view.X - Phone.Left - Phone.Right - 12), view.Y - 12);
    }

    // ---- Namnet, värd eller gäst ----

    private Sheet PhoneEntrance(LineEdit name, Label hostLine, Button host, LineEdit invite, Button paste, Button join)
    {
        float wide = Room().X;
        var sheet = new Sheet("Flera spelare", wide, _close, $"Version {GameVersion.Current}");
        var rows = new VBoxContainer();
        foreach (var box in new[] { sheet.Rows, rows }) box.AddThemeConstantOverride("separation", 8);
        // Felet överst: under resten hade det hamnat nedanför skärmen.
        if (_error.What is { Length: > 0 })
        {
            var why = new VBoxContainer().Fill();
            why.With(Style.Wrapped(Style.Text(_error.What, color: Style.Red), wide - Frame - 200));
            if (_error.Advice != "") why.AddChild(Style.Wrapped(Style.Text(_error.Advice, Style.SmallSize), wide - Frame - 200));
            var row = new HBoxContainer().With(why);
            if (_fetch) row.AddChild(Big("Hämta").OnPress(NewVersion.OpenPage));
            else if (NetGame.CanRejoin) row.AddChild(Big("Anslut igen").OnPress(Rejoin));
            rows.With(row, Style.Divider());
        }
        name.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        join.CustomMinimumSize = new Vector2(110, Phone.Finger);
        var asked = new HBoxContainer();
        asked.AddThemeConstantOverride("separation", 8);
        rows.With(MenuParts.Line("Ditt namn", name, 100), Style.Divider(), Matches(name), Style.Divider(), Beside(hostLine, host), Style.Divider(),
            MenuParts.Line("Inbjudan", asked.With(invite, paste, join).Fill(), 100));
        sheet.Rows.AddChild(new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, CustomMinimumSize = new Vector2(0, Room().Y - 92) }.Rolling(rows.Fill()));
        return sheet;
    }

    // ---- Lobbyn ----

    private PanelContainer PhoneLobby()
    {
        var sheet = new PanelContainer { CustomMinimumSize = Room() };
        var rows = new VBoxContainer();
        rows.AddThemeConstantOverride("separation", 8);
        _tabs = new HBoxContainer();
        _tabs.AddThemeConstantOverride("separation", 4);
        _content = new VBoxContainer { SizeFlagsVertical = SizeFlags.ExpandFill };
        _bottom = new VBoxContainer();
        Listen(NetGame.Talk);
        BuildPhone();
        BuildBottom();
        return sheet.With(rows.With(_tabs, _content, _bottom));
    }

    private void Open(Tab tab)
    {
        (_tab, _helping) = (tab, false);
        if (tab == Tab.Talk) _unread = 0;
        BuildPhone();
    }

    /// <summary>Någon har ändrat något i lobbyn. Pratet och inbjudan ligger kvar: där kan någon vara mitt i en rad.</summary>
    private void PhoneChanged()
    {
        if (_tab is Tab.Invite or Tab.Talk && !_helpChanged) BuildTabs();
        else BuildPhone();
        BuildBottom();
    }

    private void BuildPhone()
    {
        BuildTabs();
        _content.Clear();
        (_table, _helpChanged) = (null, false);
        var session = _session!;
        if (_tab == Tab.Talk)
        {
            var field = ChatLog.Field("Skriv till de andra", text => session.Say(text));
            field.CustomMinimumSize = new Vector2(0, Phone.Finger);
            _content.With(new ChatLog { SizeFlagsVertical = SizeFlags.ExpandFill }, field);
            return;
        }
        Control inside = _tab switch
        {
            Tab.Invite when _helping => new InviteHelp(_port, () =>
            {
                (_helping, _helpChanged, _changed) = (false, true, true);
                if (NetGame.Router is { } router) router.Changed = true;
            }),
            Tab.Invite => new InviteBox(_port, () => (_helping, _helpChanged, _changed) = (true, true, true)),
            Tab.Map => _table = new LobbyTable(session, session.IsHost ? LobbyPart.Map : LobbyPart.Map | LobbyPart.Rules),
            Tab.Rules => _table = new LobbyTable(session, LobbyPart.Rules),
            _ => _table = new LobbyTable(session, LobbyPart.Seats),
        };
        _table?.RefreshLinks();
        _content.AddChild(new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, SizeFlagsVertical = SizeFlags.ExpandFill }.Rolling(inside.Fill()));
    }

    private bool _helpChanged;

    private void BuildTabs()
    {
        if (_tabs is not { } row || _session is not { } session) return;
        row.Clear();
        // En gäst väljer varken karta eller regler. De står tillsammans, och bjuder in gör värden.
        var tabs = session.IsHost ? new[] { (Tab.Seats, "Spelare"), (Tab.Map, "Karta"), (Tab.Rules, "Regler"), (Tab.Invite, "Bjud in"), (Tab.Talk, "Prata") }
            : new[] { (Tab.Seats, "Spelare"), (Tab.Map, "Karta"), (Tab.Talk, "Prata") };
        foreach (var (tab, text) in tabs)
        {
            var b = MenuParts.Button(tab == Tab.Talk && _unread > 0 ? $"{text} ({_unread})" : text, Phone.Finger).Fill();
            MenuParts.SetChosen(b, tab == _tab);
            row.AddChild(b.OnPress(() => Open(tab)));
        }
    }

    /// <summary>Pratet syns bara i sin egen flik, så fliken räknar det som har skrivits sedan man var där.</summary>
    private void Listen(Talk? talk)
    {
        if (_heard is not null) _heard.Added -= Heard;
        _heard = talk;
        if (_heard is not null) _heard.Added += Heard;
    }

    private void Heard(Talk.Line line)
    {
        // Det som bara har hänt, som att någon kom in, syns redan bland spelarna.
        if (!_laidOut || _tabs is null || _tab == Tab.Talk || line.Name == "") return;
        _unread++;
        BuildTabs();
    }
}
