using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Hallonkriget.Game.Net;
using Hallonkriget.Net;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Replay;

namespace Hallonkriget.Game.Ui;

/// <summary>
/// Flera spelare. Först namnet och valet mellan att bli värd och att ansluta med en inbjudan (ett blad bredvid menyn), sedan
/// lobbyn över hela fönstret: bordet till vänster (LobbyTable), och till höger inbjudan (InviteBox) och pratet (ChatLog).
/// Sidan äger sessionen (net/) tills matchen börjar; stängs den lämnar man lobbyn. Efter en match kommer man tillbaka hit med
/// samma grupp.
/// </summary>
public partial class LobbyPage : CenterContainer
{
    /// <summary>Så bred är lobbyn. Den får plats också när gränssnittet är som störst.</summary>
    private const float Wide = 1000, Narrow = 600;

    private readonly GameData _data;
    private readonly Action _started, _close;
    private readonly IReadOnlyList<MapInfo> _maps = MapInfo.ForMatch();
    private readonly int _port = NetSession.DefaultPort;
    private NetSession? _session;
    private (string What, string Advice) _error;
    private IReadOnlyList<Place> _places = Array.Empty<Place>();
    private bool _reached, _handedOver, _changed = true, _helping, _fetch;

    // Lobbyns delar som finns kvar medan bordet byggs om.
    private VBoxContainer _left = null!, _bottom = null!;
    private bool _laidOut;
    private LobbyTable? _table;
    private double _refresh;

    /// <summary>Lobbyn tar hela fönstret, så att ingen lämnar den av misstag genom att klicka i menyn.</summary>
    public event Action<bool>? Filled;

    public LobbyPage(GameData data, Action started, Action close)
    {
        (_data, _started, _close) = (data, started, close);
        MouseFilter = MouseFilterEnum.Ignore;

        var args = Arguments.Parse();
        if (args.TryGetValue("port", out var port)) _port = int.Parse(port);
        if (NetGame.TakeLobby() is { } again) Use(again);
        else if (NetGame.TakeRetry()) Rejoin();
        // --lobby=vard eller --lobby=adress, för prov med flera fönster på samma dator. Bara första gången.
        else if (args.TryGetValue("lobby", out var role) && !_staged)
        {
            _staged = true;
            string name = args.GetValueOrDefault("namn", "Spelare");
            if (role == "vard") Host(name);
            else if (role != "") Join(name, role);
        }
    }

    private static bool _staged;

    /// <summary>Sidan stängs eller byts: den som inte har börjat spela lämnar lobbyn.</summary>
    public override void _ExitTree()
    {
        Listen(null);
        if (!_handedOver) _session?.Dispose();
        _session = null;
    }

    public override void _Process(double delta)
    {
        if (_session is { } session) NetGame.Update(session);
        if (_changed)
        {
            _changed = false;
            Build();
        }
        if ((_refresh -= delta) > 0) return;
        _refresh = 0.5;
        _table?.RefreshLinks();
    }

    private void Host(string name)
    {
        if (_maps.Count == 0) return;
        try
        {
            Use(NetGame.Host(_data, name, _maps[0].Map, Faction.Torpet, _port, router: true));
        }
        catch (InvalidOperationException)
        {
            Fail(($"Port {_port} är upptagen.", "Är spelet redan igång på den här datorn? Stäng det andra och försök igen."));
        }
    }

    private void Join(string name, string text)
    {
        var (places, problem) = Invite.Read(text);
        if (problem != InviteProblem.None)
        {
            Fail(problem switch
            {
                InviteProblem.Newer => ("Inbjudan kommer från en nyare version av spelet.", "Hämta den senaste versionen och klistra in inbjudan igen."),
                InviteProblem.Nothing => ("Det finns ingen inbjudan i texten.", "Den börjar på HALLON- och kommer från värdens lobby. En adress som 192.168.1.10 går också bra."),
                _ => ("Inbjudan är inte hel.", "Något tecken har fallit bort. Be värden kopiera den igen, och klistra in hela raden."),
            });
            return;
        }
        Join(name, places);
    }

    private void Join(string name, IReadOnlyList<Place> places)
    {
        _places = places;
        Use(NetGame.Join(_data, name.Trim(), places));
    }

    /// <summary>Tillbaka till matchen som vi tappade, med samma nummer som förut.</summary>
    private void Rejoin()
    {
        _places = NetGame.LastPlaces;
        Use(NetGame.Rejoin(_data));
    }

    private void Use(NetSession session)
    {
        _error = default;
        _helping = false;
        _session = session;
        _reached = session is HostSession || session.Phase == SessionPhase.Lobby;
        // I en lobby som vi kommer tillbaka till efter en match vet alla redan vilka som är med.
        _seen = _reached ? session.Lobby : null;
        _placed = false;
        session.LobbyChanged += () =>
        {
            Greet(session.Lobby);
            _reached = _changed = true;
        };
        session.Ended += reason =>
        {
            if (_session != session) return;
            Fail(!_reached && reason == GoodbyeReason.LostContact ? NetGame.NobodyThere(_places, session.NameUnknown()) : NetGame.Explain(session));
            _fetch = NetGame.ShouldFetch(session);
        };
        session.MatchStarted += () =>
        {
            if (_session != session) return;
            // Matchen skapas genast, så att inget tick går förbi. Gården byts in när bildrutan är klar.
            _handedOver = true;
            NetGame.SetNext(new NetMatch(session));
            Callable.From(_started).CallDeferred();
        };
        _changed = true;
    }

    /// <summary>
    /// När alla gårdar är tagna får den som kommer dela med värden. Det har ingen av dem valt, så det sägs till alla när det händer.
    /// </summary>
    private void Greet(LobbyUpdate lobby)
    {
        for (int i = 0; i < lobby.Slots.Count; i++)
        {
            var slot = lobby.Slots[i];
            bool isNew = _seen is { } seen ? seen.Slots.All(s => s.Name != slot.Name) : i == lobby.You;
            if (!isNew || slot.Shares < 0) continue;
            string who = i == lobby.You ? "du" : slot.Name, with = slot.Shares == lobby.You ? "dig" : lobby.Slots[slot.Shares].Name;
            NetGame.Talk.Tell($"Alla gårdar är tagna, så {who} delar gård med {with}.");
            _placed |= i == lobby.You;
        }
        // Blir en gård ledig står det inte kvar, och den som har flyttat sig har valt själv.
        _placed &= LobbyUpdate.Farms(lobby.Slots).Count >= lobby.MaxPlayers;
        _placed &= _seen is not { } before || before.Slots[before.You].Shares < 0 || SharesWith(before) == SharesWith(lobby);
        _seen = lobby;
    }

    private static string SharesWith(LobbyUpdate lobby) => lobby.Slots[lobby.You].Shares is >= 0 and var with ? lobby.Slots[with].Name : "";

    private LobbyUpdate? _seen;
    private bool _placed;

    private void Fail((string, string) why)
    {
        Drop();
        (_error, _fetch) = (why, false);
    }

    private void Leave()
    {
        Drop();
        _error = default;
    }

    private void Drop()
    {
        // Kan komma mitt i sessionens egen uppdatering, så den stängs efteråt.
        if (_session is { } session) Callable.From(session.Dispose).CallDeferred();
        _session = null;
        _changed = true;
    }

    // ---- Innehållet ----

    private void Build()
    {
        bool lobby = _session is { Phase: not SessionPhase.Connecting };
        if (lobby && _laidOut)
        {
            // Pratet och fältet att skriva i ska ligga kvar när någon ändrar något.
            if (Phone.IsOn)
            {
                PhoneChanged();
                return;
            }
            BuildLeft();
            BuildBottom();
            return;
        }
        this.Clear();
        (_laidOut, _table) = (lobby, null);
        Filled?.Invoke(lobby || Phone.IsOn);
        AddChild(lobby ? Phone.IsOn ? PhoneLobby() : LobbySheet() : _session is null ? Entrance() : Connecting());
    }

    private Sheet Entrance()
    {
        var name = Field(Settings.PlayerName, NetCodec.MaxNameLength, "");
        var invite = Field(Settings.HostAddress, 300, "Raden från värden, eller en adress").Fill();
        var host = Big("Bli värd");
        var join = Big("Anslut");
        var paste = MenuParts.Button("Klistra in");
        paste.CustomMinimumSize = new Vector2(100, Phone.Tall(34));
        var hostLine = Style.Small("");
        // På telefonen står inbjudan och knappen på samma rad, och då finns det ingen plats för den här.
        var joinLine = Phone.IsOn ? null : Style.Small("");
        void Check()
        {
            bool nameless = name.Text.Trim() == "";
            hostLine.Text = nameless ? "Skriv ditt namn först." : "Du bestämmer kartan och bjuder in de andra.";
            if (joinLine is not null) joinLine.Text = nameless ? "Skriv ditt namn först." : invite.Text.Trim() == "" ? "Inbjudan får du av den som är värd." : "";
            host.Disabled = nameless || _maps.Count == 0;
            join.Disabled = nameless || invite.Text.Trim() == "";
        }
        name.TextChanged += text => { Settings.SetPlayerName(text); Check(); };
        invite.TextChanged += text => { Settings.SetHostAddress(text); Check(); };
        invite.TextSubmitted += _ => { if (!join.Disabled) Join(name.Text, invite.Text); };
        paste.OnPress(() =>
        {
            invite.Text = DisplayServer.ClipboardGet().Trim();
            Settings.SetHostAddress(invite.Text);
            Check();
            // Den som trycker här på en platta vill vara med, och slipper leta upp en knapp till.
            if (Tablet.IsOn && !join.Disabled && Invite.Read(invite.Text).Problem == InviteProblem.None) Join(name.Text, invite.Text);
        });
        host.OnPress(() => Host(name.Text));
        join.OnPress(() => Join(name.Text, invite.Text));
        Check();
        if (name.Text == "") name.CallDeferred(Control.MethodName.GrabFocus);
        if (Phone.IsOn) return PhoneEntrance(name, hostLine, host, invite, paste, join);

        var sheet = new Sheet("Flera spelare", Narrow, _close, $"Version {GameVersion.Current}");
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 8);
        sheet.Rows.AddChild(MenuParts.Line("Ditt namn", name, 100));
        if (Tablet.IsOn) sheet.Rows.With(Style.Divider(), Matches(name));
        sheet.Rows.With(Style.Divider(), Beside(hostLine, host), Style.Divider(),
            MenuParts.Line("Inbjudan", row.With(invite, paste).Fill(), 100), Beside(joinLine!, join));
        if (_error.What is { Length: > 0 })
        {
            var why = new VBoxContainer();
            sheet.Rows.With(Style.Divider(), why.With(Style.Wrapped(Style.Text(_error.What, color: Style.Red), Narrow - 60)));
            if (_error.Advice != "") why.AddChild(Style.Wrapped(Style.Text(_error.Advice, Style.SmallSize), Narrow - 60));
            if (_fetch) sheet.Rows.AddChild(Big("Hämta").OnPress(NewVersion.OpenPage));
            else if (NetGame.CanRejoin) sheet.Rows.AddChild(Big("Anslut igen").OnPress(Rejoin));
        }
        return sheet;
    }

    private HomeMatches Matches(LineEdit name) => new(_port, place => Join(name.Text, new[] { place })) { HasName = () => name.Text.Trim() != "" };

    private Sheet Connecting()
    {
        var sheet = new Sheet("Flera spelare", Narrow, _close);
        sheet.Rows.With(Style.Text("Ansluter till värden …"), Style.Small(string.Join(", ", _places.Select(p => p.ToString()))), Big("Avbryt").OnPress(Leave));
        return sheet;
    }

    private Sheet LobbySheet()
    {
        var sheet = new Sheet(_session!.IsHost ? "Din lobby" : $"Hos {_session.Lobby.Slots[0].Name}", Wide, null);
        var columns = new HBoxContainer();
        columns.AddThemeConstantOverride("separation", 24);
        _left = new VBoxContainer { CustomMinimumSize = new Vector2(620, 0) };
        var right = new VBoxContainer { CustomMinimumSize = new Vector2(300, 0) }.Fill();
        right.AddThemeConstantOverride("separation", 10);
        if (_session is HostSession) right.With(new InviteBox(_port, () => { _helping = !_helping; _changed = true; }), Style.Divider());
        var session = _session;
        right.With(new ChatLog { SizeFlagsVertical = SizeFlags.ExpandFill }, ChatLog.Field("Skriv till de andra", text => session.Say(text)));
        _bottom = new VBoxContainer();
        sheet.Rows.With(columns.With(_left, right), Style.Divider(), _bottom);
        BuildLeft();
        BuildBottom();
        return sheet;
    }

    private void BuildLeft()
    {
        _left.Clear();
        _table = null;
        if (_helping) _left.AddChild(new InviteHelp(_port, () =>
        {
            _helping = false;
            _changed = true;
            // Adressen som skrevs in ska synas i rutan bredvid.
            if (NetGame.Router is { } router) router.Changed = true;
        }));
        else
        {
            _left.AddChild(_table = new LobbyTable(_session!));
            _table.RefreshLinks();
        }
    }

    private void BuildBottom()
    {
        _bottom.Clear();
        var session = _session!;
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 8);
        string waits = session is HostSession { RefusedVersion: { } other } ? VersionTexts.ForHost(other, GameVersion.Current) : LobbyTable.StatusOf(session, _placed);
        var line = Style.Small(waits).Fill();
        if (Phone.IsOn) Style.Wrapped(line, 0);
        row.With(line, Big("Lämna").OnPress(Leave));
        if (session is HostSession host)
        {
            var go = Big("Starta");
            go.Disabled = !host.CanStart;
            row.AddChild(go.OnPress(() => host.Start(MatchChoice.RandomSeed())));
        }
        else if (session is ClientSession guest)
        {
            var me = session.Lobby.Slots[session.Lobby.You];
            var ready = Big("Klar");
            MenuParts.SetChosen(ready, me.Ready);
            row.AddChild(ready.OnPress(() => guest.Choose(me.Faction, !me.Ready)));
        }
        _bottom.AddChild(row);
    }

    private static HBoxContainer Beside(Label line, Button button)
    {
        line.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        return new HBoxContainer().With(line.Fill(), button);
    }

    private static LineEdit Field(string text, int length, string hint) =>
        new() { Text = text, MaxLength = length, CustomMinimumSize = new Vector2(240, Phone.Tall(34)), PlaceholderText = hint };

    private static Button Big(string text)
    {
        var b = MenuParts.Button(text);
        b.CustomMinimumSize = new Vector2(Phone.IsOn ? 140 : 170, Phone.Tall(40));
        b.SizeFlagsHorizontal = SizeFlags.ShrinkEnd;
        return b;
    }
}
