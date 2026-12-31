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
/// En spelares del i ett nätverksspel, från lobbyn till matchens slut och tillbaka till lobbyn. HostSession och
/// ClientSession är de två sorterna. Update anropas varje bildruta med en klocka i millisekunder och gör allt arbete;
/// inget händer i andra trådar.
///
/// Matchen går i normal fart: 10 tick i sekunden. Var och en gör sina listor färdiga LeadMs i förväg, och så länge dröjer
/// det från ett klick till att det händer. Värden håller försprånget så kort som förbindelserna tål. Saknas någons lista
/// står matchen still. Den som ligger efter de andra räknar ikapp så fort den hinner.
/// </summary>
public abstract class NetSession : IDisposable
{
    public const int DefaultPort = 7958;
    public const int TickMs = 1000 / GameState.TicksPerSecond;

    /// <summary>Så länge väntar matchen på en spelare innan datorn tar över gården, och på den som är tillbaka och räknar ikapp.</summary>
    public const int PatienceMs = 30_000, CatchUpPatienceMs = 60_000;

    /// <summary>Det kortaste och längsta försprånget.</summary>
    public const int MinLeadMs = 30, MaxLeadMs = 1000;

    /// <summary>Så många steg mer än försprånget efter de andra, och vi räknar ikapp.</summary>
    private const int CatchUpSteps = 5;

    /// <summary>De senaste listorna skickas om så här ofta, och så många av dem.</summary>
    private const int RecentEveryMs = 50, RecentSteps = 6;

    protected ITransport Transport { get; private set; }
    protected readonly GameData Data;

    /// <summary>Speldatans kontrollsumma som två spel jämför innan de spelar ihop: allt som kan gälla i en match, också siktens, platsernas och slagfältets tal.</summary>
    protected static ulong DataSum(GameData data) => data.FingerprintFor(null, SightRule.Seen, PlaceRule.Places, battlefield: true);
    private readonly NeedMeter _need = new();
    private bool _started, _recentDue, _desyncTold;
    private double _accumulator;
    private long _lastRecent, _statusAt;

    /// <summary>Klockan vid senaste Update.</summary>
    protected long Now { get; private set; }

    /// <summary>Sedan när nästa tick har väntat på kommandon, eller -1.</summary>
    protected long StalledSince { get; private set; } = -1;

    /// <summary>Matchen står still här tills vi får veta mer: datorn har tagit över vår gård, och vi får börja om från början.</summary>
    protected bool OnHold { get; set; }

    /// <summary>Vilken av gruppens matcher det är, räknat från 1. I lobbyn är det den som ska börja.</summary>
    public byte Round { get; protected set; } = 1;

    public SessionPhase Phase { get; protected set; }
    public GoodbyeReason EndReason { get; private set; }

    /// <summary>Matchen, från det att den har börjat.</summary>
    public Lockstep? Game { get; private set; }

    /// <summary>
    /// Namnen på dem som sitter på platserna i matchen. En spelare är här, och i allt annat i sessionen, en människas plats vid
    /// bordet. Vilken gård platsen styr säger Game.FarmOf: flera kan dela en.
    /// </summary>
    public IReadOnlyList<string> Names { get; private set; } = Array.Empty<string>();

    /// <summary>Lobbyn som den ser ut nu.</summary>
    public LobbyUpdate Lobby { get; protected set; } = new(0, 0, "", 0, Array.Empty<LobbySlot>());

    /// <summary>Det senaste värden sa om matchens gång.</summary>
    public Status Status { get; private set; } = new(0, 200, -1, 0, -1, -1, Array.Empty<PlayerLink>());

    public abstract bool IsHost { get; }

    /// <summary>Platsen som är värd. Det är den första, tills den spelaren lämnar matchen.</summary>
    public int HostSeat { get; protected set; }

    /// <summary>Vår plats: i matchen, eller i lobbyn.</summary>
    public int You => Game?.LocalSeat ?? Lobby.You;

    /// <summary>De andra som delar gård med oss i matchen.</summary>
    public IReadOnlyList<int> Mates { get; private set; } = Array.Empty<int>();

    /// <summary>Står förbindelsen med värden? För värden själv alltid sant.</summary>
    public virtual bool Connected => true;

    /// <summary>Hur långt i matchen vi har kommit, i millisekunder.</summary>
    public int Position => Game is null ? 0 : Game.State.TickCount * TickMs + (int)_accumulator;

    /// <summary>Hur långt mot nästa tick vi har kommit, i tusendelar.</summary>
    public int TickProgress => (int)Math.Clamp(_accumulator * 1000 / TickMs, 0, 1000);

    /// <summary>Hur länge matchen har väntat på kommandon, i millisekunder.</summary>
    public long StalledMs => StalledSince < 0 ? 0 : Now - StalledSince;

    /// <summary>Spelarna vi väntar på just nu.</summary>
    public IReadOnlyList<int> WaitingFor => StalledSince >= 0 && Game is not null ? Game.Missing() : Array.Empty<int>();

    /// <summary>
    /// Spelarna vi väntar på, så som det ska sägas för spelaren. En ny värd väntar bara på dem som kan komma dit, och gästerna hos den
    /// ska säga samma sak som den.
    /// </summary>
    public virtual IReadOnlyList<int> Awaited => WaitingFor;

    /// <summary>Väntar en ny värd in de andra? Då saknas också listor från dem som redan har kommit.</summary>
    protected virtual bool IsGathering => false;

    /// <summary>
    /// Sitter någon kvar på gården hos var och en av dem vi väntar på? Då går matchen vidare när tiden är ute, och annars tar datorn över.
    /// Den som är borta sköter ingen gård, också när matchen inte väntar på den just nu: en död värds listor kan räcka längre än de andras.
    /// </summary>
    public bool FarmsGoOn
    {
        get
        {
            var awaited = Awaited;
            var away = IsGathering ? awaited : awaited.Union(WaitingFor).ToList();
            bool IsLeft(int p) => Game!.IsHuman(p) && !away.Contains(p) && (p >= Status.Players.Count || Status.Players[p].State is not (LinkState.Gone or LinkState.Computer));
            return awaited.Count > 0 && awaited.All(p => Game!.MatesOf(p).Any(IsLeft));
        }
    }

    /// <summary>Har värden sagt att spelaren har tappat kontakten?</summary>
    protected bool IsGone(int player) => player < Status.Players.Count && Status.Players[player].State == LinkState.Gone;

    /// <summary>Spelaren som pausade, eller -1.</summary>
    public int PausedBy => Phase == SessionPhase.Playing ? Status.PausedBy : -1;

    /// <summary>Någon har tryckt på fortsätt: så här långt är det kvar, annars -1.</summary>
    public int ResumeInMs => Status.ResumeInMs < 0 ? -1 : (int)Math.Max(0, Status.ResumeInMs - (Now - _statusAt));

    /// <summary>Så länge väntar matchen till på den som saknas innan datorn tar över, eller -1.</summary>
    public int PatienceLeftMs => Status.PatienceMs < 0 || StalledSince < 0 ? -1 : (int)Math.Max(0, Status.PatienceMs - (Now - _statusAt));

    /// <summary>Räknar vi ikapp de andra?</summary>
    public bool CatchingUp => Phase == SessionPhase.Playing && !OnHold && IsBehind;

    private bool IsBehind
    {
        get
        {
            int normal = Status.LeadMs / TickMs + CatchUpSteps;
            return Game!.StepsBehind(normal + 1) > normal;
        }
    }

    /// <summary>Styr vi vår gård? Inte medan datorn sköter den åt den som är på väg tillbaka.</summary>
    public bool InControl => Phase == SessionPhase.Playing && !OnHold && Game!.InControl;

    /// <summary>Första tick där spelen skiljer sig, eller -1.</summary>
    public int DesyncTick { get; private set; } = -1;

    public event Action? LobbyChanged;
    public event Action? MatchStarted;

    /// <summary>Vi har varit borta och fick börja om från början i samma match. Game är ny.</summary>
    public event Action? Restarted;

    /// <summary>Värden har öppnat lobbyn igen för en ny match med samma grupp.</summary>
    public event Action? BackInLobby;
    public event Action? Ticked;

    /// <summary>Värden sa något nytt om matchens gång: en paus, försprånget, någons förbindelse.</summary>
    public event Action? StatusChanged;

    /// <summary>Spelen har gått isär vid det här ticket. Kommer en gång. Spara reprisen.</summary>
    public event Action<int>? Desynced;

    /// <summary>Spelaren är borta. Är ingen annan kvar på gården sköter datorn den.</summary>
    public event Action<int>? TakenOver;

    /// <summary>Spelaren sköter sin gård igen.</summary>
    public event Action<int>? Returned;

    /// <summary>Någon sa något, också vi själva.</summary>
    public event Action<Say>? Said;

    /// <summary>Någon pekade på kartan, också vi själva.</summary>
    public event Action<Mark>? Marked;

    /// <summary>Någon som delar gård med oss har valt något annat, eller fortfarande detsamma.</summary>
    public event Action<Picked>? Picked;

    /// <summary>Någon som delar gård med oss gav en order, och den har just utförts.</summary>
    public event Action<int, Command>? MateOrdered;

    public event Action<GoodbyeReason>? Ended;

    /// <summary>
    /// Matchen går vidare i en annan session, och den här är slut: byt till den nya. Vi har blivit värd efter den som är
    /// borta, eller så har vi hittat tillbaka till den. Lyssnar ingen på händelsen tar matchen slut i stället.
    /// </summary>
    public event Action<NetSession>? MovedTo;

    /// <param name="now">Klockan, när sessionen tar över en match från en annan. Annars ser det ut som att allt hände för länge sedan.</param>
    protected NetSession(ITransport transport, GameData data, long now = -1)
    {
        Transport = transport;
        Data = data;
        if (now < 0) return;
        Now = now;
        _started = true;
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
        if (Phase != SessionPhase.Playing) return;
        if (!OnHold)
        {
            _need.Observe(Game!, Position, StalledMs, Status.LeadMs, judge: !IsBehind && PausedBy < 0);
            Advance(passed, maxTicks);
        }
        if (Phase == SessionPhase.Playing && (_recentDue || Now - _lastRecent >= RecentEveryMs))
        {
            (_recentDue, _lastRecent) = (false, Now);
            SendRecent();
        }
    }

    private void Advance(long passed, int maxTicks)
    {
        var game = Game!;
        int ticks = 0;
        if (IsBehind)
        {
            while (ticks++ < maxTicks && Phase == SessionPhase.Playing && IsBehind)
            {
                game.SealThrough(game.NextStep);
                Tick();
            }
            _accumulator = 0;
            StalledSince = -1;
            return;
        }
        // Vid en paus går var och en fram till där värden stannade, så att alla ser samma bild.
        if (Status.PausedBy >= 0 && Position >= Status.PausedAt)
        {
            StalledSince = -1;
            return;
        }

        _accumulator += passed * Rate;
        while (_accumulator >= TickMs && ticks++ < maxTicks && Phase == SessionPhase.Playing)
        {
            Seal();
            if (!game.CanTick)
            {
                if (StalledSince < 0) StalledSince = Now;
                _accumulator = TickMs;
                return;
            }
            StalledSince = -1;
            Tick();
            _accumulator -= TickMs;
        }
        if (Phase == SessionPhase.Playing) Seal();
    }

    /// <summary>Gör listorna färdiga för alla steg som ska köras inom försprånget.</summary>
    private void Seal() => Game!.SealThrough((Position + Status.LeadMs) / TickMs - 1);

    private void Tick()
    {
        Game!.TryTick();
        CheckDesync();
    }

    /// <summary>Spelets fart i förhållande till klockan. Värdens klocka är den som gäller.</summary>
    protected virtual double Rate => 1;

    /// <summary>Försprånget vi själva skulle ha behövt på sista tiden.</summary>
    protected int Need => _need.Need;

    /// <summary>Ett kommando från spelaren här. Det körs när försprånget har gått, hos alla samtidigt.</summary>
    public void Submit(CommandType type, int a = 0, int b = 0, int c = 0)
    {
        if (InControl) Game!.Submit(type, a, b, c);
    }

    // ---- Det man säger och pekar på, och pausen ----

    /// <summary>Säger något till alla, eller bara till laget.</summary>
    public void Say(string text, bool team = false)
    {
        text = Clean(text, NetCodec.MaxTextLength);
        if (text.Length == 0 || Phase is SessionPhase.Connecting or SessionPhase.Ended) return;
        var names = Game is null ? Lobby.Slots.Select(s => s.Name).ToList() : Names;
        var said = new Say((byte)You, team, names[You], text);
        SendTalk(said);
        Said?.Invoke(said);
    }

    /// <summary>Pekar på en ruta. Den som har lagkamrater, eller delar gård med någon, visar bara dem. Annars ser alla.</summary>
    public void Point(MarkKind kind, int x, int y)
    {
        if (Phase != SessionPhase.Playing) return;
        var mark = new Mark((byte)You, kind, x, y);
        SendTalk(mark);
        Marked?.Invoke(mark);
    }

    /// <summary>
    /// Visar vad vi har valt för dem som delar gård med oss. Sägs när det ändras, och igen då och då: den som har räknat ikapp har
    /// inte hört det förra.
    /// </summary>
    public void Pick(PickKind kind, IReadOnlyList<int> ids)
    {
        if (Phase == SessionPhase.Playing && Mates.Count > 0) SendTalk(new Picked((byte)You, kind, ids.Take(NetCodec.MaxPicked).ToArray()));
    }

    /// <summary>Sätter sig på gården hos den som heter så i lobbyn, eller på en egen när namnet är tomt. Värden avgör om det går.</summary>
    public abstract void Sit(string name);

    /// <summary>Ber om paus, att fortsätta, att vänta längre eller att datorn tar över. Värden utför det.</summary>
    public abstract void Request(Wish wish);

    protected abstract void SendTalk(NetMessage message);

    protected void RaiseSaid(Say said) => Said?.Invoke(said);
    protected void RaiseMarked(Mark mark) => Marked?.Invoke(mark);
    protected void RaisePicked(Picked picked) => Picked?.Invoke(picked);

    /// <summary>Text från någon annan: inga styrtecken, och inte hur lång som helst.</summary>
    protected static string Clean(string text, int most)
    {
        var clean = new string(text.Where(c => !char.IsControl(c)).ToArray()).Trim();
        if (clean.Length <= most) return clean;
        // Inte mitt i ett tecken som tar två platser.
        if (char.IsHighSurrogate(clean[most - 1])) most--;
        return clean[..most].Trim();
    }

    // ---- För de två sorterna ----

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

    /// <summary>Skickar de senaste listorna en gång till, utan kvittens.</summary>
    protected abstract void SendRecent();

    /// <summary>De senaste listorna från de spelare som avses, så många som får plats i ett paket.</summary>
    protected byte[]? EncodeRecent(IEnumerable<int> players)
    {
        // Ett paket som måste delas upp är inte snabbt längre. Stora listor går bara den pålitliga vägen.
        const int packet = 1100;
        var who = players.ToList();
        for (int steps = RecentSteps; steps > 0; steps /= 2)
        {
            var lists = who.Select(p => Game!.Recent(p, steps)).OfType<RecentLists>().ToList();
            if (lists.Count == 0) return null;
            var bytes = NetCodec.Encode(new Recent(lists) { Round = Round });
            if (bytes.Length <= packet) return bytes;
        }
        return null;
    }

    /// <summary>En ny lista ska ut i ett paket utan att vänta på nästa omgång.</summary>
    protected void RecentIsDue() => _recentDue = true;

    protected void Send(int peer, NetMessage message) => Transport.Send(peer, NetCodec.Encode(message));
    protected void SendFast(int peer, NetMessage message) => Transport.SendFast(peer, NetCodec.Encode(message));

    /// <summary>Hör meddelandet till en match, så att Round gäller?</summary>
    protected static bool BelongsToMatch(NetMessage message) =>
        message is StepBatch or Recent or History or Checksum or DesyncFound or Ping or Pong or Hallonkriget.Net.Status or Mark or Hallonkriget.Net.Picked;

    protected void SetStatus(Status status)
    {
        bool sameLead = status.LeadMs == Status.LeadMs;
        Status = status;
        _statusAt = Now;
        if (!sameLead && Game is not null) _need.LeadChanged((Position + status.LeadMs) / TickMs + 3);
        StatusChanged?.Invoke();
    }

    protected void BeginMatch(Lockstep game, IReadOnlyList<string> names)
    {
        AdoptMatch(game, names);
        MatchStarted?.Invoke();
    }

    /// <summary>Byter till samma match räknad från början.</summary>
    protected void RestartMatch(Lockstep game, IReadOnlyList<string> names)
    {
        DropMatch();
        AdoptMatch(game, names);
        Restarted?.Invoke();
    }

    /// <summary>Kopplar sessionen till matchen, som kan ha pågått en stund i en annan session.</summary>
    protected void AdoptMatch(Lockstep game, IReadOnlyList<string> names)
    {
        Game = game;
        Names = names;
        Mates = game.MatesOf(game.LocalSeat);
        game.BatchReady += OnBatchReady;
        game.ChecksumReady += SendToOthersInMatch;
        game.Ticked += OnTicked;
        game.TakenOver += OnTakenOver;
        game.Returned += OnReturned;
        game.MateOrdered += OnMateOrdered;
        _need.Clear();
        (OnHold, _desyncTold, DesyncTick) = (false, false, -1);
        Phase = SessionPhase.Playing;
    }

    /// <summary>Släpper matchen. Den som tittar på den kan fortsätta med det.</summary>
    protected void DropMatch()
    {
        if (Game is not { } game) return;
        game.BatchReady -= OnBatchReady;
        game.ChecksumReady -= SendToOthersInMatch;
        game.Ticked -= OnTicked;
        game.TakenOver -= OnTakenOver;
        game.Returned -= OnReturned;
        game.MateOrdered -= OnMateOrdered;
        Game = null;
        StalledSince = -1;
        _accumulator = 0;
    }

    /// <summary>Tillbaka i lobbyn med samma grupp.</summary>
    protected void EnterLobbyAgain(byte round)
    {
        DropMatch();
        Round = round;
        OnHold = false;
        Phase = SessionPhase.Lobby;
        SetStatus(Status with { PausedBy = -1, ResumeInMs = -1, PatienceMs = -1 });
        BackInLobby?.Invoke();
    }

    private void OnBatchReady(StepBatch batch)
    {
        RecentIsDue();
        SendToOthersInMatch(batch);
    }

    private void SendToOthersInMatch(NetMessage message) => SendToOthers(message with { Round = Round });

    private void OnTicked() => Ticked?.Invoke();
    private void OnTakenOver(int player) => TakenOver?.Invoke(player);
    private void OnReturned(int player) => Returned?.Invoke(player);
    private void OnMateOrdered(int player, Command order) => MateOrdered?.Invoke(player, order);

    protected bool CanMove => MovedTo is not null;

    /// <summary>Lämnar över matchen till en ny session. Den här är slut, utan besked till någon. Matchen ska släppas först.</summary>
    protected void HandOver(NetSession next)
    {
        Phase = SessionPhase.Ended;
        Transport.Dispose();
        MovedTo!.Invoke(next);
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
        if (!OnHold && Game is { DesyncTick: >= 0 } game) StopAt(game.DesyncTick);
    }

    /// <summary>Spelen skiljer sig vid ticket. Kommer besked om ett tidigare tick gäller det.</summary>
    protected void StopAt(int tick)
    {
        if (Phase is not (SessionPhase.Playing or SessionPhase.Desynced)) return;
        if (DesyncTick >= 0 && DesyncTick <= tick) return;
        DesyncTick = tick;
        Phase = SessionPhase.Desynced;
        StalledSince = -1;
        SendToOthersInMatch(new DesyncFound(tick));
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
