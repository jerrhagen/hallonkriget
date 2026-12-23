using Hallonkriget.Sim;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Data;

namespace Hallonkriget.Net;

public enum SessionPhase : byte
{
    /// <summary>Klienten har inte fått svar från värden än.</summary>
    Connecting,
    Lobby,
    Playing,

    /// <summary>Spelen har gått isär. Matchen står still för gott.</summary>
    Desynced,

    /// <summary>Slut: värden sa nej, försvann eller stängde, eller så lämnade vi. Orsaken står i EndReason.</summary>
    Ended,
}

/// <summary>
/// En spelares del i ett nätverksspel, från lobbyn till matchens slut. HostSession och ClientSession är de
/// två sorterna. Update anropas varje bildruta med en klocka i millisekunder och gör allt arbete; inget
/// händer i andra trådar.
///
/// Matchen går alltid i normal fart: 10 tick i sekunden. Saknas någons kommandon står den still. Den som
/// ligger efter de andra, för att den återansluter, räknar ikapp så fort den hinner.
/// </summary>
public abstract class NetSession : IDisposable
{
    public const int DefaultPort = 7958;
    public const int TickMs = 1000 / GameState.TicksPerSecond;

    /// <summary>Så länge väntar matchen på en spelare innan datorn tar över gården.</summary>
    public const int PatienceMs = 30_000;

    /// <summary>Fler steg än så här efter de andra och vi räknar ikapp. I vanlig takt är det högst 4.</summary>
    private const int CatchUpSteps = 4;

    /// <summary>
    /// Efter en väntan börjar vi om en halv tick senare, så att nästa lista hinner fram i god tid. Annars
    /// skulle den som har den snabbaste klockan hacka till vid varje steg.
    /// </summary>
    private const int CushionMs = TickMs / 2;
    private const int CushionEveryMs = 5_000;

    protected ITransport Transport { get; private set; }
    protected readonly GameData Data;
    private bool _started;
    private long _accumulator, _lastCushion = -CushionEveryMs;
    private bool _desyncTold;

    /// <summary>Klockan vid senaste Update.</summary>
    protected long Now { get; private set; }

    /// <summary>Sedan när nästa tick har väntat på kommandon, eller -1.</summary>
    protected long StalledSince { get; private set; } = -1;

    public SessionPhase Phase { get; protected set; }
    public GoodbyeReason EndReason { get; private set; }

    /// <summary>Matchen, från det att den har börjat.</summary>
    public Lockstep? Game { get; private set; }

    /// <summary>Spelarnas namn i matchen.</summary>
    public IReadOnlyList<string> Names { get; private set; } = Array.Empty<string>();

    /// <summary>Lobbyn som den ser ut nu.</summary>
    public LobbyUpdate Lobby { get; protected set; } = new(0, 0, "", 0, Array.Empty<LobbySlot>());

    public abstract bool IsHost { get; }

    /// <summary>Spelaren som är värd. Det är den första tills hen lämnar matchen.</summary>
    public int HostPlayer { get; protected set; }

    /// <summary>Står förbindelsen med värden? För värden själv alltid sant.</summary>
    public virtual bool Connected => true;

    /// <summary>Hur långt mot nästa tick vi har kommit, i tusendelar.</summary>
    public int TickProgress => (int)Math.Clamp(_accumulator * 1000 / TickMs, 0, 1000);

    /// <summary>Hur länge matchen har väntat på kommandon, i millisekunder.</summary>
    public long StalledMs => StalledSince < 0 ? 0 : Now - StalledSince;

    /// <summary>Spelarna vi väntar på just nu.</summary>
    public IReadOnlyList<int> WaitingFor => StalledSince >= 0 && Game is not null ? Game.Missing() : Array.Empty<int>();

    /// <summary>Räknar vi ikapp de andra?</summary>
    public bool CatchingUp => Phase == SessionPhase.Playing && Game!.StepsBehind(CatchUpSteps + 1) > CatchUpSteps && Game.CanTick;

    /// <summary>Första tick där spelen skiljer sig, eller -1.</summary>
    public int DesyncTick { get; private set; } = -1;

    public event Action? LobbyChanged;
    public event Action? MatchStarted;
    public event Action? Ticked;

    /// <summary>Spelen har gått isär vid det här ticket. Kommer en gång. Spara reprisen.</summary>
    public event Action<int>? Desynced;

    /// <summary>Datorn har tagit över spelarens gård.</summary>
    public event Action<int>? TakenOver;

    public event Action<GoodbyeReason>? Ended;

    /// <summary>
    /// Värden är borta och vi är värd nu. Den här sessionen är slut, och matchen går vidare i den nya: byt till den.
    /// Lyssnar ingen på händelsen tar matchen slut i stället.
    /// </summary>
    public event Action<HostSession>? BecameHost;

    protected NetSession(ITransport transport, GameData data)
    {
        Transport = transport;
        Data = data;
    }

    /// <summary>
    /// Tar emot allt som har kommit och kör de tick som är dags, högst maxTicks. Medan CatchingUp är sant
    /// kan den anropas flera gånger i samma bildruta.
    /// </summary>
    public void Update(long nowMs, int maxTicks = 20)
    {
        long passed = _started ? Math.Clamp(nowMs - Now, 0, 1000) : 0;
        Now = nowMs;
        _started = true;

        while (Phase != SessionPhase.Ended && Transport.TryReceive(out var e))
        {
            switch (e.Kind)
            {
                case TransportEventKind.Connected:
                    OnConnected(e.Peer);
                    break;
                case TransportEventKind.Disconnected:
                    OnDisconnected(e.Peer);
                    break;
                case TransportEventKind.Message:
                    try
                    {
                        OnMessage(e.Peer, NetCodec.Decode(e.Data));
                    }
                    catch (InvalidDataException)
                    {
                        OnBadMessage(e.Peer);
                    }
                    break;
            }
        }
        if (Phase == SessionPhase.Ended) return;
        CheckDesync();
        OnUpdate();
        if (Phase == SessionPhase.Playing) Advance(passed, maxTicks);
    }

    private void Advance(long passed, int maxTicks)
    {
        var game = Game!;
        int ticks = 0;
        if (CatchingUp)
        {
            while (ticks++ < maxTicks && CatchingUp) Tick();
            _accumulator = 0;
            StalledSince = -1;
            return;
        }

        _accumulator += passed;
        while (_accumulator >= TickMs && ticks++ < maxTicks && Phase == SessionPhase.Playing)
        {
            if (!game.CanTick)
            {
                if (StalledSince < 0) StalledSince = Now;
                _accumulator = TickMs;
                return;
            }
            if (StalledSince >= 0)
            {
                StalledSince = -1;
                if (Now - _lastCushion >= CushionEveryMs)
                {
                    _lastCushion = Now;
                    _accumulator = TickMs - CushionMs;
                    return;
                }
            }
            Tick();
            _accumulator -= TickMs;
        }
    }

    private void Tick()
    {
        Game!.TryTick();
        CheckDesync();
    }

    /// <summary>Ett kommando från spelaren här. Det körs två steg senare, hos alla samtidigt.</summary>
    public void Submit(CommandType type, int a = 0, int b = 0, int c = 0)
    {
        if (Phase == SessionPhase.Playing) Game!.Submit(type, a, b, c);
    }

    /// <summary>Lämnar spelet med flit.</summary>
    public abstract void Leave();

    protected abstract void OnConnected(int peer);
    protected abstract void OnDisconnected(int peer);
    protected abstract void OnMessage(int peer, NetMessage message);
    protected abstract void OnBadMessage(int peer);

    /// <summary>Varje Update, efter meddelandena och före tickarna.</summary>
    protected abstract void OnUpdate();

    /// <summary>Skickar till alla andra: värden till alla klienter, en klient till värden som skickar vidare.</summary>
    protected abstract void SendToOthers(NetMessage message);

    protected void Send(int peer, NetMessage message) => Transport.Send(peer, NetCodec.Encode(message));

    protected void BeginMatch(Lockstep game, IReadOnlyList<string> names)
    {
        AdoptMatch(game, names);
        MatchStarted?.Invoke();
    }

    /// <summary>Kopplar sessionen till matchen, som kan ha pågått en stund i en annan session.</summary>
    protected void AdoptMatch(Lockstep game, IReadOnlyList<string> names)
    {
        Game = game;
        Names = names;
        game.BatchReady += SendToOthers;
        game.ChecksumReady += SendToOthers;
        game.Ticked += OnTicked;
        game.TakenOver += OnTakenOver;
        Phase = SessionPhase.Playing;
    }

    private void OnTicked() => Ticked?.Invoke();
    private void OnTakenOver(int player) => TakenOver?.Invoke(player);

    protected bool CanBecomeHost => BecameHost is not null;

    /// <summary>Lämnar över matchen till en ny session med oss som värd. Den här är slut, utan besked till någon.</summary>
    protected void HandOver(HostSession host)
    {
        Game!.BatchReady -= SendToOthers;
        Game.ChecksumReady -= SendToOthers;
        Game.Ticked -= OnTicked;
        Game.TakenOver -= OnTakenOver;
        Phase = SessionPhase.Ended;
        StalledSince = -1;
        Transport.Dispose();
        BecameHost!.Invoke(host);
    }

    /// <summary>Byter nät, för den som ska ansluta till en ny värd.</summary>
    protected void UseTransport(ITransport transport)
    {
        Transport.Dispose();
        Transport = transport;
    }

    protected void RaiseLobbyChanged() => LobbyChanged?.Invoke();

    /// <summary>Har vi själva sett en avvikelse stannar vi och säger det till de andra.</summary>
    private void CheckDesync()
    {
        if (Game is { DesyncTick: >= 0 } game) StopAt(game.DesyncTick);
    }

    /// <summary>Spelen skiljer sig vid ticket. Kommer besked om ett tidigare tick gäller det.</summary>
    protected void StopAt(int tick)
    {
        if (Phase is not (SessionPhase.Playing or SessionPhase.Desynced)) return;
        if (DesyncTick >= 0 && DesyncTick <= tick) return;
        DesyncTick = tick;
        Phase = SessionPhase.Desynced;
        StalledSince = -1;
        SendToOthers(new DesyncFound(tick));
        if (_desyncTold) return;
        _desyncTold = true;
        Desynced?.Invoke(tick);
    }

    protected void End(GoodbyeReason reason)
    {
        if (Phase == SessionPhase.Ended) return;
        Phase = SessionPhase.Ended;
        EndReason = reason;
        StalledSince = -1;
        Ended?.Invoke(reason);
    }

    public void Dispose()
    {
        Leave();
        Transport.Dispose();
        GC.SuppressFinalize(this);
    }
}
