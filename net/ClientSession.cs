using Hallonkriget.Sim;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Replay;

namespace Hallonkriget.Net;

/// <summary>
/// En spelare som ansluter till värden. Bryts förbindelsen under matchen försöker den igen i 30
/// sekunder, får stegen den saknar och räknar ikapp.
///
/// Säger värden att den går, eller är den borta i 30 sekunder, blir någon av de andra värd. Alla räknar ut samma ordning: spelarna efter nummer. Var och
/// en provar att ansluta till den första, sedan den andra, och blir själv värd när turen kommer till den. Matchen står
/// stilla under tiden och går sedan vidare från samma steg.
/// </summary>
public sealed class ClientSession : NetSession
{
    private const int RetryMs = 2_000;

    /// <summary>Så länge provar vi att nå den som ska bli värd innan vi går vidare till nästa.</summary>
    public const int TryHeirMs = 12_000;

    private readonly IHeirs? _heirs;
    private IReadOnlyList<string> _addresses = Array.Empty<string>();

    /// <summary>De som kan bli värd efter den som är borta, i ordning, och de som vi har gett upp.</summary>
    private Queue<int>? _line;
    private readonly List<int> _gone = new();
    private long _tryingSince;

    /// <summary>Spelaren som ska bli värd och som vi försöker nå, eller -1.</summary>
    public int Heir { get; private set; } = -1;

    private readonly string _name;
    private bool _connected, _connecting;
    private ulong _token;
    private long _lostSince = -1, _nextTry;
    private int _choice;

    /// <summary>Meddelanden om matchen som hann före beskedet att den har börjat.</summary>
    private readonly List<NetMessage> _early = new();

    public override bool IsHost => false;
    public override bool Connected => _connected;

    public ClientSession(ITransport transport, GameData data, string name, IHeirs? heirs = null) : base(transport, data)
    {
        _name = name;
        _heirs = heirs;
        Phase = SessionPhase.Connecting;
        Connect();
    }

    /// <summary>Väljer läger och säger om vi är klara att börja.</summary>
    public void Choose(Faction faction, bool ready)
    {
        if (Phase == SessionPhase.Lobby) Send(ITransport.HostPeer, new Choose(++_choice, faction, ready));
    }

    private void Connect()
    {
        _connecting = true;
        Transport.Connect();
    }

    protected override void OnConnected(int peer)
    {
        _connected = true;
        _connecting = false;
        Send(peer, new Hello(NetCodec.ProtocolVersion, Replay.RulesVersion, Data.Fingerprint, Game is null ? _name : Names[Game.LocalPlayer], _token, Game?.NextStep ?? 0));
    }

    protected override void OnDisconnected(int peer)
    {
        _connected = false;
        _connecting = false;
        if (Phase is SessionPhase.Connecting or SessionPhase.Lobby)
        {
            End(GoodbyeReason.LostContact);
            return;
        }
        if (_lostSince < 0) _lostSince = Now;
        _nextTry = Now + RetryMs;
    }

    protected override void OnUpdate()
    {
        if (Phase != SessionPhase.Playing || _lostSince < 0) return;
        if (_line is not null)
        {
            if (Now - _tryingSince >= TryHeirMs) NextHeir();
        }
        else if (Now - _lostSince >= PatienceMs)
        {
            // Så länge väntar värden på oss också, så den som bara har ett dåligt nät hinner tillbaka först.
            if (CanInherit) FindNewHost();
            else End(GoodbyeReason.LostContact);
        }
        if (Phase != SessionPhase.Playing) return;
        if (!_connected && !_connecting && Now >= _nextTry) Connect();
    }

    // ---- En ny värd ----

    /// <summary>När någon har vunnit finns inget kvar att spela, och då är matchen slut som vanligt.</summary>
    private bool CanInherit => _heirs is not null && CanBecomeHost && Game is { State.Winner: < 0 };

    private void FindNewHost()
    {
        if (_lostSince < 0) _lostSince = Now;
        _gone.Clear();
        _gone.Add(HostPlayer);
        _line = new Queue<int>(Enumerable.Range(0, Game!.PlayerCount).Where(p => p != HostPlayer && Game.IsHuman(p)));
        NextHeir();
    }

    /// <summary>Provar nästa i ordningen. Vi står själva i den, så den tar aldrig slut.</summary>
    private void NextHeir()
    {
        if (Heir >= 0) _gone.Add(Heir);
        while (true)
        {
            Heir = _line!.Dequeue();
            if (Heir == Game!.LocalPlayer)
            {
                BecomeHost();
                return;
            }
            if (Heir < _addresses.Count && _addresses[Heir].Length > 0) break;
            _gone.Add(Heir);
        }
        _tryingSince = Now;
        UseTransport(_heirs!.ClientTo(_addresses[Heir], Heir));
        _connected = false;
        Connect();
    }

    private void BecomeHost()
    {
        ITransport transport;
        try
        {
            transport = _heirs!.OpenHost(Game!.LocalPlayer);
        }
        catch (InvalidOperationException)
        {
            // Porten går inte att öppna. Då når ingen hit, men matchen går att spela klart mot datorn.
            transport = new NoTransport();
            _gone.AddRange(_line!);
        }
        HandOver(new HostSession(transport, Data, Game!, Names, _gone));
    }

    protected override void OnBadMessage(int peer) => End(GoodbyeReason.BadMessage);

    protected override void OnMessage(int peer, NetMessage message)
    {
        switch (message)
        {
            case Goodbye { Reason: GoodbyeReason.HostLeft } when Phase == SessionPhase.Playing && CanInherit:
                FindNewHost();
                break;
            case Goodbye m:
                End(m.Reason);
                break;
            case Heirs m:
                _addresses = m.Addresses;
                break;
            case LobbyUpdate m:
                if (Phase is not (SessionPhase.Connecting or SessionPhase.Lobby) || m.Revision <= Lobby.Revision) break;
                Phase = SessionPhase.Lobby;
                Lobby = m;
                RaiseLobbyChanged();
                break;
            case StartMatch m:
                OnStart(m);
                break;
            case StepBatch or History or Checksum or DesyncFound when Game is null:
                _early.Add(message);
                break;
            case StepBatch m:
                Game!.AddBatch(m.Player, m.Step, m.Commands);
                break;
            case History m:
                Game!.AddHistory(m);
                break;
            case Checksum m:
                if (m.Player < Game!.PlayerCount && Game.IsHuman(m.Player)) Game.AddChecksum(m);
                break;
            case DesyncFound m:
                StopAt(m.Tick);
                break;
            default:
                throw new InvalidDataException($"En klient väntar sig inte {message.GetType().Name}");
        }
    }

    private void OnStart(StartMatch m)
    {
        _token = m.Token;
        _lostSince = -1;
        if (Game is null)
        {
            Lockstep game;
            try
            {
                game = new Lockstep(Data, Replay.FromBytes(m.Setup), m.You);
            }
            catch (Exception e) when (e is ArgumentException or EndOfStreamException or OverflowException)
            {
                throw new InvalidDataException("Matchens uppsättning går inte att läsa", e);
            }
            HostPlayer = m.Host;
            BeginMatch(game, m.Names);
            var early = _early.ToArray();
            _early.Clear();
            foreach (var message in early) OnMessage(ITransport.HostPeer, message);
            return;
        }
        if (m.You != Game.LocalPlayer) throw new InvalidDataException("Det är en annan match");
        if (m.Host != HostPlayer)
        {
            // En ny värd behöver allt vi har hört, från alla: den gamla kan ha hunnit skicka till oss men inte dit.
            HostPlayer = m.Host;
            (_line, Heir) = (null, -1);
            Send(ITransport.HostPeer, Game.HistoryFrom(m.Step, int.MaxValue).FirstOrDefault() ?? new History(m.Step, Game.PlayerCount, Array.Empty<Command[]?[]>()));
            return;
        }
        // Vi har varit borta: värden kan sakna listor vi redan har gjort.
        foreach (var batch in Game.OwnBatchesFrom(m.OwnFrom)) Send(ITransport.HostPeer, batch);
    }

    protected override void SendToOthers(NetMessage message)
    {
        if (_connected) Send(ITransport.HostPeer, message);
    }

    public override void Leave()
    {
        if (Phase == SessionPhase.Ended) return;
        if (_connected)
        {
            Send(ITransport.HostPeer, new Hallonkriget.Net.Leave());
            Transport.Disconnect(ITransport.HostPeer);
        }
        End(GoodbyeReason.None);
    }
}
