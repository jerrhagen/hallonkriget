using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Godot;
using Hallonkriget.Game.View;
using Hallonkriget.Net;
using Hallonkriget.Sim;

namespace Hallonkriget.Game.Net;

/// <summary>
/// Provet av multiplayer utan fönster: en värd eller en gäst som klickar på måfå, över riktig ENet.
/// Startas av natprov.py, som jämför det som skrivs i loggen. Se README.md.
///
/// Efter "--": --roll=vard|gast, --namn, --logg=fil, --repris=fil, --port, --adress, --karta, --spelare=2 (så
/// många innan värden startar), --minuter=3 (speltid), --takt=1 (klockans fart), --avvik=tick planterar ett fel,
/// --frys=tick,sekunder låter processen stå helt still en stund, så att förbindelsen hinner brytas, --hack=2 låter den
/// stå still upp till en sekund efter två procent av tickarna, och --lamna=tick
/// lämnar matchen med flit. --sikt=ser låter värden välja Bara det man ser, och --platser platserna. --router=ja ber routern öppna porten och skriver svaret och
/// inbjudan i loggen, --utifran=adress är adressen som värden själv har letat upp, --datorer=1 lägger till
/// datorspelare i lobbyn, --dela=namn sätter sig på den spelarens gård, och --inbjudan=rad är det gästen klistrar in i stället för en adress.
/// </summary>
public partial class Natprov : Node
{
    private readonly Dictionary<string, string> _args = new();
    private StreamWriter _log = null!;
    private NetSession _session = null!;
    private NetMatch? _match;
    private int _lastTick, _rate, _players;
    private IReadOnlyList<Place> _places = Array.Empty<Place>();
    private ulong _quitAt = ulong.MaxValue;
    private string? _notice;

    private string Arg(string name, string otherwise) => _args.GetValueOrDefault(name, otherwise);
    private long Clock() => (long)Time.GetTicksMsec() * _rate;

    public override void _Ready()
    {
        Engine.MaxFps = 200;
        foreach (var arg in OS.GetCmdlineUserArgs())
        {
            var parts = arg.TrimStart('-').Split('=', 2);
            _args[parts[0]] = parts.Length > 1 ? parts[1] : "";
        }
        _log = new StreamWriter(Arg("logg", "natprov.log")) { AutoFlush = true };
        _rate = int.Parse(Arg("takt", "1"));
        _players = int.Parse(Arg("spelare", "2"));
        _lastTick = int.Parse(Arg("minuter", "3")) * 60 * GameState.TicksPerSecond;

        var data = GameFiles.LoadData();
        int port = int.Parse(Arg("port", NetSession.DefaultPort.ToString()));
        string name = Arg("namn", Arg("roll", "gast"));
        _places = _args.TryGetValue("inbjudan", out var invite) ? Invite.Read(invite).Places : new[] { Invite.ReadAddress($"{Arg("adress", "127.0.0.1")}:{port}") };
        Ui.InviteBox.TypedAddress = Arg("utifran", "");
        _session = Arg("roll", "gast") == "vard"
            ? NetGame.Host(data, name, GameFiles.LoadMap(Arg("karta", "grannarna")), port: port, router: _args.ContainsKey("router"))
            : NetGame.Join(data, name, _places);
        if (_session is HostSession host)
        {
            for (int i = int.Parse(Arg("datorer", "0")); i > 0; i--) host.AddComputer(Faction.Storgarden);
            if (Arg("sikt", "") == "ser") host.SetSight(SightRule.Seen);
            host.SetPlaces(_args.ContainsKey("platser") ? PlaceRule.Places : PlaceRule.None);
        }
        _session.LobbyChanged += OnLobby;
        _session.MatchStarted += OnStarted;
        Listen();
        _reached = _session.IsHost;
        Log($"REDO {name}");
    }

    private void Listen()
    {
        _session.Desynced += tick => Log($"AVVIKELSE {tick}");
        _session.TakenOver += p => Log($"OVERTAG {p} {_session.Game!.State.TickCount}");
        _session.Ended += reason =>
        {
            var (what, advice) = _session.Phase == SessionPhase.Connecting || !_reached && reason == GoodbyeReason.LostContact ? NetGame.NobodyThere(_places, _session.NameUnknown()) : NetGame.Explain(_session);
            Log($"SLUT {reason} {what} {advice}");
            QuitSoon(0);
        };
        _session.Picked += picked => _picks++;
        _session.MateOrdered += (_, _) => _mateOrders++;
        _session.Returned += p => Log($"TILLBAKA {p} {_session.Game!.State.TickCount}");
        _session.MovedTo += next =>
        {
            Log($"{(next.IsHost ? "VARD" : "GAST")} {next.HostSeat} {next.Game!.State.TickCount}");
            _session = next;
            Listen();
        };
        if (_onTick is not null) _session.Ticked += _onTick;
    }

    private Action? _onTick;

    private void Log(string line) => _log.WriteLine(line);

    private void QuitSoon(ulong ms) => _quitAt = Math.Min(_quitAt, Time.GetTicksMsec() + ms);

    private bool _reached;

    // Försprånget i varje tick, och hur ofta och länge matchen stod still här, i millisekunder.
    private readonly List<int> _leads = new();
    private long _stall, _longest, _waited;
    private int _stops;

    // Hur ofta vi fick veta vad den som delar vår gård valde och gjorde.
    private int _picks, _mateOrders;

    private void OnLobby()
    {
        _reached = true;
        Log($"LOBBY {string.Join(", ", _session.Lobby.Slots.Select(s => $"{s.Name}:{s.Faction}:{(s.Ready ? "klar" : "väntar")}"))}");
        if (_session is not ClientSession client) return;
        var (slots, you) = (client.Lobby.Slots, client.Lobby.You);
        // Den vi ska dela med kan komma efter oss. Var vi sitter står i loggen när matchen börjar.
        if (_args.TryGetValue("dela", out var mate))
        {
            if (!slots.Any(s => s.Name == mate)) return;
            if (slots[you].Shares < 0 || slots[slots[you].Shares].Name != mate)
            {
                client.Sit(mate);
                return;
            }
        }
        if (!slots[you].Ready) client.Choose(Faction.Storgarden, ready: true);
    }

    private void OnStarted()
    {
        var game = _session.Game!;
        Log($"START {game.LocalSeat} {game.LocalPlayer} {game.State.Sight} {game.State.PlaceRule}");
        _match = new NetMatch(_session, Clock);
        var player = new RandomPlayer(game.LocalPlayer, (ulong)(1958 + game.LocalSeat)) { Percent = 10 };
        int wrongAt = int.Parse(Arg("avvik", "-1"));
        var freeze = Arg("frys", "-1,0").Split(',').Select(int.Parse).ToArray();
        int leaveAt = int.Parse(Arg("lamna", "-1"));
        int jerky = int.Parse(Arg("hack", "0"));
        var jerks = new Hallonkriget.Sim.Determinism.Rng(7919);
        _onTick = () =>
        {
            // Efter en omstart är det en ny match i samma session.
            var state = _session.Game!.State;
            if (state.TickCount == leaveAt) QuitSoon(0);
            if (state.TickCount == wrongAt) state.Rng.NextULong();
            if (state.TickCount == freeze[0]) OS.DelayMsec(freeze[1] * 1000);
            if (jerks.Chance(jerky)) OS.DelayMsec(jerks.Range(50, 1000));
            if (state.TickCount % Lockstep.ChecksumInterval == 0 && state.TickCount <= _lastTick) Log($"SUMMA {state.TickCount} {state.Hash():x16}");
            _leads.Add(_session.Status.LeadMs);
            if (state.TickCount == _lastTick)
            {
                Log($"MATT {{\"försprång\": {(int)_leads.Average()}, \"längst\": {_leads.Max()}, \"stopp\": {_stops}, \"längsta_stoppet\": {_longest}, \"väntan\": {_waited}}}");
                SaveReplay();
                if (_match.Mates.Count > 0) Log($"DELAT {_picks} {_mateOrders}");
                Log($"KLART {state.TickCount} {state.Buildings.Count} hus, {_match.Replay.Commands.Count} kommandon");
                // Gästen går först, så att alla hinner fram till sista ticket.
                QuitSoon(_session.IsHost ? 4000u : 1500u);
            }
            if (state.TickCount < _lastTick) player.Play(state, _match.Submit);
            if (state.TickCount % 20 == 0) _session.Pick(PickKind.Building, new[] { (int)game.LocalPlayer });
        };
        _session.Ticked += _onTick;
    }

    private void SaveReplay()
    {
        if (_args.TryGetValue("repris", out var path)) File.WriteAllBytes(path, _match!.Pack()());
    }

    public override void _Process(double delta)
    {
        if (_match is not null) _match.Update(delta);
        else NetGame.Update(_session, Clock);

        if (_session.StalledMs is var stall && stall < _stall)
        {
            _stops++;
            _waited += _stall;
            _longest = Math.Max(_longest, _stall);
        }
        _stall = stall;

        if (_session is HostSession { CanStart: true } host && host.Lobby.Slots.Count >= _players) host.Start(1958_07_14UL);
        if (NetGame.Router is { Changed: true } router)
        {
            router.Changed = false;
            Log($"ROUTER {router.Answer} {router.Address}");
            Log($"INBJUDAN {Ui.InviteBox.Invitation(int.Parse(Arg("port", NetSession.DefaultPort.ToString())))}");
        }
        if (_match is { Next: { } again }) _match = again;
        if (_match?.Notice is var notice && notice != _notice)
        {
            _notice = notice;
            if (notice is not null) Log($"BESKED {notice}");
        }
        if (_session.Phase == SessionPhase.Desynced && _quitAt == ulong.MaxValue)
        {
            SaveReplay();
            QuitSoon(2000);
        }
        if (Time.GetTicksMsec() < _quitAt) return;
        SetProcess(false);
        _session.Dispose();
        _log.Close();
        GetTree().Quit();
    }
}
