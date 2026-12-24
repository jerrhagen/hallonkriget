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
/// Flera spelare. Först namnet och valet mellan att bli värd och att ansluta till en, sedan lobbyn: platserna
/// vid bordet, kartan och vem som är klar. Värden bestämmer kartan och hur matchen börjar, ställer dit datorspelare och startar.
/// Sidan äger sessionen (net/) tills matchen börjar; stängs den lämnar man lobbyn.
/// </summary>
public partial class LobbyPage : Sheet
{
    private readonly GameData _data;
    private readonly Action _started;
    private readonly VBoxContainer _body = new();
    private readonly IReadOnlyList<MapInfo> _maps = MapInfo.ForMatch();
    private readonly int _port = NetSession.DefaultPort;
    private NetSession? _session;
    private string _error = "", _address = "";
    private bool _reached, _fetch;
    private bool _changed = true, _handedOver;

    public LobbyPage(GameData data, Action started, Action close) : base("Flera spelare", 620, close, $"Version {GameVersion.Current}")
    {
        (_data, _started) = (data, started);
        _body.AddThemeConstantOverride("separation", 12);
        Rows.AddChild(_body);

        // --lobby=vard eller --lobby=adress, för prov med flera fönster på samma dator.
        var args = Arguments.Parse();
        if (args.TryGetValue("port", out var port)) _port = int.Parse(port);
        if (!args.TryGetValue("lobby", out var role)) return;
        string name = args.GetValueOrDefault("namn", "Spelare");
        if (role == "vard") Host(name);
        else Join(name, role);
    }

    /// <summary>Sidan stängs eller byts: den som inte har börjat spela lämnar lobbyn.</summary>
    public override void _ExitTree()
    {
        if (!_handedOver) _session?.Dispose();
        _session = null;
    }

    public override void _Process(double delta)
    {
        if (_session is { } session && !_handedOver) NetGame.Update(session);
        if (!_changed) return;
        _changed = false;
        Build();
    }

    // ---- Sessionen ----

    private void Host(string name)
    {
        if (_maps.Count == 0) return;
        try
        {
            Use(NetGame.Host(_data, name, _maps[0].Map, Faction.Torpet, _port));
        }
        catch (InvalidOperationException)
        {
            Fail($"Port {_port} är upptagen. Är spelet redan igång på den här datorn?");
        }
    }

    private void Join(string name, string address)
    {
        _address = address.Trim();
        Use(NetGame.Join(_data, name.Trim(), _address));
    }

    private void Use(NetSession session)
    {
        _error = "";
        _session = session;
        _reached = session is HostSession;
        session.LobbyChanged += () => _reached = _changed = true;
        session.Ended += reason =>
        {
            string host = (session as ClientSession)?.HostVersion ?? "";
            Fail(!_reached && reason == GoodbyeReason.LostContact ? NobodyThere() : NetGame.Explain(reason, host));
            _fetch = GameVersion.IsNewer(host, GameVersion.Current);
        };
        session.MatchStarted += () =>
        {
            // Matchen skapas genast, så att inget tick går förbi. Gården byts in när bildrutan är klar.
            _handedOver = true;
            NetGame.SetNext(new NetMatch(session));
            Callable.From(_started).CallDeferred();
        };
        _changed = true;
    }

    /// <summary>Det vanligaste felet första gången, så det säger vad som ska kontrolleras.</summary>
    private string NobodyThere() =>
        $"Ingen svarade på {_address}. Kontrollera adressen, och att värden har lobbyn öppen. Är ni inte på samma nätverk måste värden öppna port {NetGame.PortOf(_address)} (UDP) i sin router.";

    private void Fail(string why)
    {
        _error = why;
        _fetch = false;
        Drop();
    }

    private void Leave()
    {
        _error = "";
        Drop();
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
        _body.Clear();
        if (_session is null) BuildEntrance();
        else if (_session.Phase == SessionPhase.Connecting) BuildConnecting();
        else BuildTable(_session);
    }

    private void BuildEntrance()
    {
        var host = Wide("Bli värd");
        var join = Wide("Anslut");
        var name = Field(Settings.PlayerName, NetCodec.MaxNameLength, "");
        var address = Field(Settings.HostAddress, 64, "till exempel 192.168.1.10");
        // Raden bredvid knappen: vad den andra ska göra, eller varför knappen inte går att trycka på.
        Label hostLine = Style.Small(""), joinLine = Style.Small("");
        void Check()
        {
            bool nameless = name.Text.Trim() == "";
            hostLine.Text = nameless ? "Skriv ditt namn först." : "Du får en adress att ge till de andra.";
            joinLine.Text = nameless ? "Skriv ditt namn först." : address.Text.Trim() == "" ? "Adressen får du av den som är värd." : "";
            host.Disabled = name.Text.Trim() == "" || _maps.Count == 0;
            join.Disabled = name.Text.Trim() == "" || address.Text.Trim() == "";
        }
        name.TextChanged += text => { Settings.SetPlayerName(text); Check(); };
        address.TextChanged += text => { Settings.SetHostAddress(text); Check(); };
        address.TextSubmitted += _ => { if (!join.Disabled) Join(name.Text, address.Text); };
        host.OnPress(() => Host(name.Text));
        join.OnPress(() => Join(name.Text, address.Text));
        Check();

        _body.With(MenuParts.Line("Ditt namn", name), Style.Divider(), Beside(hostLine, host), Style.Divider(), MenuParts.Line("Värdens adress", address), Beside(joinLine, join));
        if (_error != "") _body.AddChild(Style.Wrapped(Style.Text(_error, color: Style.Red), 560));
        if (_error != "" && _fetch) _body.AddChild(Wide("Hämta").OnPress(NewVersion.OpenPage));
        if (name.Text == "") name.CallDeferred(Control.MethodName.GrabFocus);
    }

    private static HBoxContainer Beside(Label line, Button button)
    {
        line.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        return new HBoxContainer().With(line.Fill(), button);
    }

    private static LineEdit Field(string text, int length, string hint) =>
        new() { Text = text, MaxLength = length, CustomMinimumSize = new Vector2(280, 34), PlaceholderText = hint };

    private static Button Wide(string text)
    {
        var b = MenuParts.Button(text);
        b.CustomMinimumSize = new Vector2(180, 40);
        b.SizeFlagsHorizontal = SizeFlags.ShrinkEnd;
        return b;
    }

    private void BuildConnecting() => _body.With(Style.Text($"Ansluter till {_address}."), Wide("Avbryt").OnPress(Leave));

    /// <summary>Lobbyn, likadan hos alla. Värden får ändra det som inte är hens eget också.</summary>
    private void BuildTable(NetSession session)
    {
        var lobby = session.Lobby;
        var host = session as HostSession;
        Action<MapInfo>? pick = host is null ? null : info => host.SetMap(info.Map);
        _body.With(new MapPicker(lobby.MapId, pick, lobby.You, Math.Max(2, lobby.Slots.Count)), Style.Divider());
        // På en rad: med fyra platser är sidan redan så hög som fönstret, och då får förklaringen stå tillbaka.
        Control start = host is not null ? new Choice<MatchStart>(lobby.Start, host.SetStart, 92, (MatchStart.Normal, "Vanlig"), (MatchStart.Quick, "Snabbstart"))
            : Style.Text(lobby.Start == MatchStart.Quick ? "Snabbstart" : "Vanlig");
        Control victory = host is not null ? new Choice<VictoryRule>(lobby.Victory, host.SetVictory, 108, (VictoryRule.ThicketOrStores, "Med hallonen"), (VictoryRule.StoresOnly, "Bara bodarna"))
            : Style.Text(lobby.Victory == VictoryRule.StoresOnly ? "Bara bodarna" : "Med hallonen");
        _body.AddChild(new HBoxContainer().With(MenuParts.Line("Start", start, 50).Fill(), MenuParts.Line("Vinna", victory, 54)));
        if (lobby.MaxPlayers <= 2)
        {
            var meaning = Style.Small((lobby.Start == MatchStart.Quick ? "Alla får en färdig gård. En dryg halvtimme. " : "Från en stuga och två hus. Ungefär en timme. ")
                + (lobby.Victory == VictoryRule.StoresOnly ? "Ta alla grannens förråd." : "Ta förråden, eller håll snåret och koka sylt."));
            _body.AddChild(meaning);
        }
        _body.AddChild(Style.Divider());
        if (host is not null && OwnAddresses() is { Length: > 0 } own)
            _body.With(MenuParts.Line("Din adress", new HBoxContainer().With(Style.Text(own).Fill(), Style.Small($"Över internet behöver port {_port} (UDP) vara öppen.")).Fill(), 90), Style.Divider());

        var table = new VBoxContainer();
        table.AddThemeConstantOverride("separation", 6);
        for (int i = 0; i < lobby.MaxPlayers; i++)
            table.AddChild(i < lobby.Slots.Count ? Seat(session, i) : FreeSeat(host, lobby));
        _body.With(table, Style.Divider());

        var bottom = new HBoxContainer();
        bottom.AddThemeConstantOverride("separation", 8);
        var line = Style.Wrapped(Style.Small(host?.RefusedVersion is { } other ? VersionTexts.ForHost(other, GameVersion.Current) : WaitsFor(lobby, host is not null)), 190).Fill();
        line.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        bottom.AddChild(line);
        bottom.AddChild(Wide("Lämna").OnPress(Leave));
        if (host is not null)
        {
            var go = Wide("Starta");
            go.Disabled = !host.CanStart;
            bottom.AddChild(go.OnPress(() => host.Start(MatchChoice.RandomSeed())));
        }
        else if (session is ClientSession guest)
        {
            var me = lobby.Slots[lobby.You];
            var ready = Wide("Klar");
            MenuParts.SetChosen(ready, me.Ready);
            bottom.AddChild(ready.OnPress(() => guest.Choose(me.Faction, !me.Ready)));
        }
        _body.AddChild(bottom);
    }

    /// <summary>Vad som återstår innan matchen kan börja, så att ingen undrar över en knapp som inte går att trycka på.</summary>
    private static string WaitsFor(LobbyUpdate lobby, bool host)
    {
        string first = lobby.Slots[0].Name;
        if (!host) return lobby.Slots[lobby.You].Ready ? $"Väntar på att {first} startar." : $"Välj läger och tryck på Klar. {first} startar.";
        if (lobby.Slots.Count < 2) return "Väntar på att någon ansluter. Datorn kan också spela.";
        var choosing = lobby.Slots.Where(s => s.Kind != SlotKind.Computer && !s.Ready).Select(s => s.Name).ToList();
        return choosing.Count > 0 ? $"Väntar på att {string.Join(" och ", choosing)} trycker på Klar." : "";
    }

    /// <summary>En plats: namnet, lägret, och till höger om spelaren är klar eller hur bra datorn är.</summary>
    private static Control Seat(NetSession session, int index)
    {
        var lobby = session.Lobby;
        var slot = lobby.Slots[index];
        var host = session as HostSession;
        bool computer = slot.Kind == SlotKind.Computer;
        var row = new HBoxContainer { CustomMinimumSize = new Vector2(0, 40) };
        row.AddThemeConstantOverride("separation", 10);
        // Med fler än två gårdar: samma färg som på kartan bredvid och på flaggorna.
        if (lobby.MaxPlayers > 2)
            row.AddChild(Middle(new ColorRect { Color = Minimap.ColorOf(index, lobby.You, lobby.MaxPlayers), CustomMinimumSize = new Vector2(8, 28) }));
        row.AddChild(new DollIcon(slot.Faction == Faction.Torpet ? "t_gubben" : "s_gubben", 38));
        var name = Style.Text(slot.Name).Fill();
        name.ClipText = true;
        row.AddChild(name);

        Action<Faction>? choose = index == lobby.You
            ? f => { if (host is not null) host.SetFaction(f); else ((ClientSession)session).Choose(f, slot.Ready); }
            : computer && host is not null ? f => host.SetComputer(index, f, slot.Difficulty) : null;
        if (choose is not null) row.AddChild(Middle(new Choice<Faction>(slot.Faction, choose, (Faction.Torpet, "Torpet"), (Faction.Storgarden, "Storgården"))));
        else row.AddChild(Cell(Catalog.Name(slot.Faction), 203, Style.Ink));

        if (computer && host is not null)
        {
            // Ett klick går till nästa: lätt, normal, svår.
            var level = MenuParts.Button(Level(slot.Difficulty), 34);
            level.CustomMinimumSize = new Vector2(90, 34);
            row.AddChild(Middle(level.OnPress(() => host.SetComputer(index, slot.Faction, (Difficulty)(((int)slot.Difficulty + 1) % 3)))));
        }
        else row.AddChild(computer ? Cell(Level(slot.Difficulty), 90, Style.Ink) : Cell(slot.Ready ? "Klar" : "Väljer", 90, slot.Ready ? Style.Green : Style.Faded));

        if (host is null || index == 0) return row.With(new Control { CustomMinimumSize = new Vector2(32, 0) });
        var remove = new IconButton(Icons.Symbol("stang"), 32) { IconSize = 18 };
        remove.OnPress(() => host.Remove(index));
        return row.With(Middle(remove));
    }

    private static Control FreeSeat(HostSession? host, LobbyUpdate lobby)
    {
        var row = new HBoxContainer { CustomMinimumSize = new Vector2(0, 40) };
        row.AddThemeConstantOverride("separation", 10);
        row.With(new Control { CustomMinimumSize = new Vector2(38, 0) }, Style.Text("Ledig plats", color: Style.Faded).Fill());
        if (host is null) return row;
        var add = MenuParts.Button("Låt datorn spela", 34);
        add.CustomMinimumSize = new Vector2(160, 34);
        // Lägret som färst har, och vid lika det som värden inte har.
        int torpet = lobby.Slots.Count(s => s.Faction == Faction.Torpet), storgarden = lobby.Slots.Count - torpet;
        var other = torpet != storgarden ? (torpet < storgarden ? Faction.Torpet : Faction.Storgarden)
            : lobby.Slots[0].Faction == Faction.Torpet ? Faction.Storgarden : Faction.Torpet;
        return row.With(Middle(add.OnPress(() => host.AddComputer(other))));
    }

    private static T Middle<T>(T control) where T : Control
    {
        control.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        return control;
    }

    private static Label Cell(string text, float width, Color color)
    {
        var label = Style.Text(text, color: color);
        label.CustomMinimumSize = new Vector2(width, 0);
        return label;
    }

    private static string Level(Difficulty d) => d switch { Difficulty.Easy => "Lätt", Difficulty.Hard => "Svår", _ => "Normal" };

    /// <summary>
    /// Datorns egna nummer på nätet, det som de andra ska skriva in: högst två, hemmanätets först. De som
    /// börjar på 172 hör oftast till virtuella maskiner och visas bara om det inte finns något annat.
    /// </summary>
    private static string OwnAddresses()
    {
        // Ingen riktig adress på en skärmbild.
        if (Regi.Active) return "192.168.1.10";
        var all = IP.GetLocalAddresses().Where(a => a.Count(c => c == '.') == 3 && !a.StartsWith("127.") && !a.StartsWith("169.254.")).Distinct().ToList();
        var likely = all.Where(a => !a.StartsWith("172.")).OrderBy(a => a.StartsWith("192.168.") ? 0 : 1).ToList();
        return string.Join(" eller ", (likely.Count > 0 ? likely : all).Take(2));
    }
}
