using Hallonkriget.Sim;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Replay;

namespace Hallonkriget.Net;

/// <summary>
/// En spelare som ansluter till värden. Bryts förbindelsen under matchen försöker den igen i 30
/// sekunder, får stegen den saknar och räknar ikapp.
/// </summary>
public sealed class ClientSession : NetSession
{
    private const int RetryMs = 2_000;

    private readonly string _name;
    private bool _connected, _connecting;
    private ulong _token;
    private long _lostSince = -1, _nextTry;
    private int _choice;

    /// <summary>Meddelanden om matchen som hann före beskedet att den har börjat.</summary>
    private readonly List<NetMessage> _early = new();

    public override bool IsHost => false;
    public override bool Connected => _connected;

    public ClientSession(ITransport transport, GameData data, string name) : base(transport, data)
    {
        _name = name;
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
        Send(peer, new Hello(NetCodec.ProtocolVersion, Replay.RulesVersion, Data.Fingerprint, _name, _token, Game?.NextStep ?? 0));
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
        if (Now - _lostSince >= PatienceMs)
        {
            End(GoodbyeReason.LostContact);
            return;
        }
        if (!_connected && !_connecting && Now >= _nextTry) Connect();
    }

    protected override void OnBadMessage(int peer) => End(GoodbyeReason.BadMessage);

    protected override void OnMessage(int peer, NetMessage message)
    {
        switch (message)
        {
            case Goodbye m:
                End(m.Reason);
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
            BeginMatch(game, m.Names);
            var early = _early.ToArray();
            _early.Clear();
            foreach (var message in early) OnMessage(ITransport.HostPeer, message);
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
