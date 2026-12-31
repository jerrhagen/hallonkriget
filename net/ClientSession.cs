using Hallonkriget.Sim;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Replay;

namespace Hallonkriget.Net;

/// <summary>
/// En spelare som ansluter till värden. Bryts förbindelsen under matchen försöker den igen i 30
/// sekunder, får stegen den saknar och räknar ikapp. Har datorn hunnit ta över gården börjar den om från början av matchen
/// och får gården när den är ikapp.
///
/// Säger värden att den går, eller är den borta i 30 sekunder, blir någon av de andra värd. Den som bara har tystnat fortsätter vi
/// att leta efter: svarar den igen var det vi som var borta. Alla räknar ut samma ordning: spelarna efter nummer. Var och
/// en provar att ansluta till den första, sedan den andra, och blir själv värd när turen kommer till den. Matchen står
/// stilla under tiden och går sedan vidare från samma steg.
/// </summary>
public sealed class ClientSession : NetSession
{
    private const int RetryMs = 2_000;

    /// <summary>Så länge väntar vi på besked från en värd som har tagit emot anslutningen. Sedan är det någon som inte lyssnar.</summary>
    private const int AnswerMs = 10_000;
    private const int PingEveryMs = 250, PingInLobbyMs = 500;

    /// <summary>Så många meddelanden om en match som inte har börjat här sparas.</summary>
    private const int MaxEarly = 20_000;

    /// <summary>
    /// Så länge provar vi att nå den som ska bli värd innan vi går vidare till nästa. Sade värden hej då vet alla om det
    /// på en gång. Har den bara tystnat kan nästa värd vänta på den i 30 sekunder till efter att vi har slutat.
    /// </summary>
    public const int TryHeirMs = 12_000, TrySilentHeirMs = PatienceMs + 5_000;

    private readonly IHeirs? _heirs;
    private readonly Dictionary<int, string> _addresses = new();
    private readonly ClockFollower _clock = new();

    /// <summary>De som kan bli värd efter den som är borta, i ordning, och de som vi har gett upp.</summary>
    private Queue<int>? _line;
    private readonly List<int> _gone = new();
    private long _tryingSince;
    private bool _silent;

    /// <summary>Värden som tystnade, medan vi letar efter en ny.</summary>
    private Search? _search;

    /// <summary>
    /// Till det här steget samlar en ny värd kanske in de andra: den kommer inte förbi det sista som den förra värden hann skicka
    /// förrän alla är där, och det är som mest ett försprång fram. -1 hos en värd som har varit det hela tiden.
    /// </summary>
    private int _gatheringTo = -1;

    protected override bool IsGathering => Game is { } game && game.NextStep <= _gatheringTo && _gone.Any(p => p < game.SeatCount && game.IsHuman(p));

    /// <summary>
    /// Den nya värden nämner bara dem den väntar på, inte den förra värden, vars listor ofta är de som saknas här. Vilka det är vet vi
    /// av vad den säger om allas förbindelser, och av vilka vi själva har letat efter förgäves.
    /// </summary>
    public override IReadOnlyList<int> Awaited
    {
        get
        {
            var waiting = WaitingFor;
            if (waiting.Count == 0 || !IsGathering) return waiting;
            var coming = Enumerable.Range(0, Game!.SeatCount).Where(p => p != HostSeat && Game.IsHuman(p) && IsGone(p) && !_gone.Contains(p)).ToList();
            if (coming.Count > 0) return coming;
            return waiting.Where(_gone.Contains).ToList() is { Count: > 0 } lost ? lost : waiting;
        }
    }

    /// <summary>
    /// Väntar på beskedet om hur matchen fortsätter: vi har precis anslutit igen, eller så har datorn tagit över. Listor som
    /// hinner före sparas till dess.
    /// </summary>
    private bool _awaitingStart;
    private long _askedAt;

    /// <summary>Datorn har vår gård, och vi räknar ikapp för att få den tillbaka.</summary>
    private bool _returning;

    /// <summary>Spelaren som ska bli värd och som vi försöker nå, eller -1.</summary>
    public int Heir { get; private set; } = -1;

    /// <summary>Värdens version av spelet, om den är en annan än vår och värden sade det. Annars tomt.</summary>
    public string HostVersion { get; private set; } = "";

    private readonly string _name;
    private bool _connected, _connecting;
    private ulong _token;
    private long _lostSince = -1, _nextTry, _nextPing;
    private int _choice;

    /// <summary>Det vi har valt och värden inte har svarat på än. Det visas som om värden redan hade sagt ja.</summary>
    private Choose? _unanswered;

    /// <summary>Meddelanden om matchen som hann före beskedet att den har börjat.</summary>
    private readonly List<NetMessage> _early = new();

    /// <summary>De senaste listorna från den här värden i den här förbindelsen.</summary>
    private readonly Queue<NetMessage> _heard = new();
    private const int MaxHeard = 1000;

    public override bool IsHost => false;
    public override bool Connected => _connected;

    /// <summary>Rundresan till värden i millisekunder, eller 0 innan den är mätt.</summary>
    public int RttMs { get; private set; }

    /// <summary>Numret som visar för värden vem vi är, för den som vill försöka igen senare.</summary>
    public ulong Token => _token;

    /// <summary>Transporten, för den som vill veta varför den inte kom fram.</summary>
    public ITransport LooksUp => Transport;

    public ClientSession(ITransport transport, GameData data, string name, IHeirs? heirs = null, ulong token = 0) : base(transport, data)
    {
        _name = name;
        _heirs = heirs;
        _token = token;
        Phase = SessionPhase.Connecting;
        Connect();
    }

    /// <summary>Tillbaka till en värd som vi trodde var borta, mitt i matchen. Nätet är redan anslutet.</summary>
    internal ClientSession(ITransport transport, GameData data, Lockstep game, IReadOnlyList<string> names, Search search, byte round, Status status, long now)
        : base(transport, data, now)
    {
        _name = names[game.LocalSeat];
        _heirs = search.Heirs;
        _token = search.Token;
        foreach (var (player, address) in search.Addresses) _addresses[player] = address;
        // Är det någon annan som svarade säger den det i sin StartMatch.
        HostSeat = search.Host;
        Round = round;
        AdoptMatch(game, names);
        SetStatus(status with { Revision = 0 });
        OnConnected(ITransport.HostPeer);
    }

    /// <summary>Väljer läger, lag och färg, och säger om vi är klara att börja.</summary>
    public void Choose(Faction faction, bool ready, byte team, byte color)
    {
        if (Phase != SessionPhase.Lobby) return;
        _unanswered = new Choose(++_choice, faction, ready, team, color);
        Send(ITransport.HostPeer, _unanswered);
        Lobby = WithOwnChoice(Lobby);
        RaiseLobbyChanged();
    }

    public void Choose(Faction faction, bool ready)
    {
        if (Phase == SessionPhase.Lobby) Choose(faction, ready, Lobby.Slots[Lobby.You].Team, Lobby.Slots[Lobby.You].Color);
    }

    public override void Sit(string name)
    {
        if (Phase == SessionPhase.Lobby) Send(ITransport.HostPeer, new Sit(name));
    }

    public override void Request(Wish wish)
    {
        if (_connected) Send(ITransport.HostPeer, new Ask(wish));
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
        _clock.Clear();
        _heard.Clear();
        _awaitingStart = Game is not null;
        _askedAt = Now;
        Send(peer, new Hello(NetCodec.ProtocolVersion, Replay.RulesVersion, DataSum(Data), Game is null ? _name : Names[Game.LocalSeat], _token, Game?.NextStep ?? 0));
    }

    protected override void OnDisconnected(int peer)
    {
        // Den nya värden försvann också, och de andra kanske har hunnit längre än vi med den.
        if (_connected && _line is not null) _silent = true;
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
        if (_connected && Now >= _nextPing && Phase is SessionPhase.Lobby or SessionPhase.Playing)
        {
            _nextPing = Now + (Phase == SessionPhase.Lobby ? PingInLobbyMs : PingEveryMs);
            SendFast(ITransport.HostPeer, new Ping((int)(Now & 0x3FFFFFFF), RttMs, OnHold ? 0 : Position, Need) { Round = Round });
        }
        if (_connected && (Phase == SessionPhase.Connecting || (Phase == SessionPhase.Playing && _awaitingStart && !OnHold)) && Now - _askedAt > AnswerMs)
        {
            Transport.Disconnect(ITransport.HostPeer);
            OnDisconnected(ITransport.HostPeer);
        }
        if (Phase != SessionPhase.Playing || _lostSince < 0) return;
        if (_search?.Look(Now) is { } found)
        {
            StopSearch();
            _lostSince = -1;
            (_line, Heir) = (null, -1);
            UseTransport(found);
            OnConnected(ITransport.HostPeer);
            return;
        }
        if (_line is not null)
        {
            if (Now - _tryingSince >= (_silent ? TrySilentHeirMs : TryHeirMs)) NextHeir();
        }
        else if (Now - _lostSince >= PatienceMs)
        {
            // Så länge väntar värden på oss också, så den som bara har ett dåligt nät hinner tillbaka först.
            if (CanInherit) FindNewHost(silent: true);
            else End(GoodbyeReason.LostContact);
        }
        if (Phase != SessionPhase.Playing) return;
        if (!_connected && !_connecting && Now >= _nextTry) Connect();
    }

    /// <summary>Bakom värden går vi lite fortare, före den lite långsammare.</summary>
    protected override double Rate => _connected ? _clock.Rate : 1;

    private void OnPong(Pong m)
    {
        int rtt = (int)(Now & 0x3FFFFFFF) - m.Time;
        if (rtt is < 0 or > 10_000) return;
        RttMs = RttMs == 0 ? Math.Max(1, rtt) : Math.Max(1, (RttMs * 3 + rtt) / 4);
        if (Phase == SessionPhase.Playing && !OnHold) _clock.Heard(m.Position, rtt, Position);
    }

    // ---- En ny värd ----

    /// <summary>
    /// När någon har vunnit finns inget kvar att spela, och då är matchen slut som vanligt. Den vars gård datorn sköter
    /// har inget att föra vidare.
    /// </summary>
    private bool CanInherit => _heirs is not null && CanMove && !OnHold && Game is { State.Winner: < 0 } game && game.IsHuman(game.LocalSeat);

    private void FindNewHost(bool silent)
    {
        _silent = silent;
        if (_lostSince < 0) _lostSince = Now;
        StopSearch();
        if (silent) _search = new Search(_heirs!, new Dictionary<int, string>(_addresses), HostSeat, Game!.LocalSeat, _token, others: false);
        _gone.Clear();
        _gone.Add(HostSeat);
        _line = new Queue<int>(Enumerable.Range(0, Game!.SeatCount).Where(p => p != HostSeat && Game.IsHuman(p)));
        NextHeir();
    }

    /// <summary>Provar nästa i ordningen. Vi står själva i den, så den tar aldrig slut.</summary>
    private void NextHeir()
    {
        if (Heir >= 0)
        {
            // Den första svarade inte. Nästa kan ha hunnit dit och väntar då på den innan hen själv blir värd.
            _gone.Add(Heir);
            _silent = true;
        }
        while (true)
        {
            if (!_line!.TryDequeue(out int next))
            {
                // Datorn tog över vår gård medan vi letade.
                End(GoodbyeReason.LostContact);
                return;
            }
            Heir = next;
            if (Heir == Game!.LocalSeat)
            {
                BecomeHost();
                return;
            }
            if (_addresses.ContainsKey(Heir)) break;
            _gone.Add(Heir);
        }
        _tryingSince = Now;
        UseTransport(_heirs!.ClientTo(_addresses[Heir], Heir));
        _connected = false;
        Connect();
    }

    private void StopSearch()
    {
        _search?.Dispose();
        _search = null;
    }

    private void BecomeHost()
    {
        ITransport transport;
        try
        {
            transport = _heirs!.OpenHost(Game!.LocalSeat);
        }
        catch (InvalidOperationException)
        {
            // Porten går inte att öppna. Då når ingen hit, men matchen går att spela klart mot datorn.
            transport = new NoTransport();
            _gone.AddRange(_line!);
        }
        var (game, search) = (Game!, _search);
        _search = null;
        DropMatch();
        HandOver(new HostSession(transport, Data, game, Names, _gone, Round, Status, search, Now));
    }

    protected override void OnBadMessage(int peer) => End(GoodbyeReason.BadMessage);

    protected override void OnMessage(int peer, NetMessage message)
    {
        // Vi har lagt på, och det här var redan på väg. Vi får det igen när vi ansluter på nytt.
        if (!_connected) return;
        if (BelongsToMatch(message) && message is not (Pong or Hallonkriget.Net.Status))
        {
            // Något om en match som inte har börjat här sparas till dess, och det som är kvar från förra matchen är inget värt.
            bool now = Game is not null && message.Round == Round;
            if (now && !_awaitingStart && TakesOurFarm(message)) (OnHold, _awaitingStart) = (true, true);
            if (!now || _awaitingStart)
            {
                if (message.Round >= Round && message is not (Recent or Mark or Hallonkriget.Net.Picked) && _early.Count < MaxEarly) _early.Add(message);
                return;
            }
        }
        switch (message)
        {
            case Goodbye { Reason: GoodbyeReason.HostLeft } when Phase == SessionPhase.Playing && CanInherit:
                FindNewHost(silent: false);
                break;
            case HostVersion m:
                HostVersion = m.Version;
                break;
            case Goodbye m:
                End(m.Reason);
                break;
            case Heirs m:
                // Den som inte är ansluten just nu står utan adress, men finns nog kvar på den gamla.
                for (int p = 0; p < m.Addresses.Count; p++)
                    if (m.Addresses[p].Length > 0) _addresses[p] = m.Addresses[p];
                break;
            case LobbyUpdate m:
                OnLobby(m);
                break;
            case StartMatch m:
                OnStart(m);
                break;
            case Pong m:
                if (m.Round == Round) OnPong(m);
                break;
            case Hallonkriget.Net.Status m:
                // Vi gör listor färdiga för hela försprånget på en gång. Ett orimligt långt blir miljontals, och spelet står medan minnet fylls.
                if (m.LeadMs is < 0 or > MaxLeadMs) throw new InvalidDataException("Orimligt försprång");
                // En ny värd börjar om på sin numrering, men då har vi fått en ny StartMatch emellan.
                if (m.Round == Round && m.Revision > Status.Revision) SetStatus(m);
                break;
            case StepBatch m:
                Hear(m);
                break;
            case Recent m:
                foreach (var lists in m.Players)
                    for (int i = 0; i < lists.Lists.Length; i++)
                        if (lists.Lists[i] is { } commands && lists.Player != Game!.LocalSeat) Game.AddBatch(lists.Player, lists.First + i, commands);
                break;
            case History m:
                Hear(m);
                break;
            case Checksum m:
                if (m.Player < Game!.SeatCount && Game.IsHuman(m.Player)) Game.AddChecksum(m);
                break;
            case DesyncFound m:
                StopAt(m.Tick);
                break;
            case Say m:
                RaiseSaid(m with { Name = Clean(m.Name, NetCodec.MaxNameLength), Text = Clean(m.Text, NetCodec.MaxTextLength) });
                break;
            case Mark m:
                if (m.Player < Game!.SeatCount) RaiseMarked(m);
                break;
            case Hallonkriget.Net.Picked m:
                if (Mates.Contains(m.Player)) RaisePicked(m);
                break;
            default:
                throw new InvalidDataException($"En klient väntar sig inte {message.GetType().Name}");
        }
    }

    private void Hear(NetMessage lists)
    {
        if (_heard.Count >= MaxHeard) _heard.Dequeue();
        _heard.Enqueue(lists);
        AddLists(lists);
    }

    private void AddLists(NetMessage message)
    {
        // Värden skickar aldrig våra egna listor, utom den där datorn tar över, och den behövs för den som räknar ikapp.
        if (message is StepBatch m && (m.Player != Game!.LocalSeat || _returning)) Game!.AddBatch(m.Player, m.Step, m.Commands);
        else if (message is History h) Game!.AddHistory(h);
    }

    private LobbyUpdate WithOwnChoice(LobbyUpdate lobby)
    {
        if (_unanswered is not { } mine || lobby.Choice >= mine.Revision) return lobby;
        var slots = lobby.Slots.ToArray();
        slots[lobby.You] = slots[lobby.You] with { Ready = mine.Ready };
        // Den som delar någon annans gård väljer inget åt den. De som delar vår får det vi väljer.
        if (slots[lobby.You].Shares >= 0) return lobby with { Slots = slots };
        for (int i = 0; i < slots.Length; i++)
            if (LobbyUpdate.FarmOf(slots, i) == lobby.You) slots[i] = slots[i] with { Faction = mine.Faction, Team = mine.Team, Color = mine.Color };
        return lobby with { Slots = slots };
    }

    private void OnLobby(LobbyUpdate m)
    {
        if (Phase == SessionPhase.Ended) return;
        bool again = Game is not null;
        // Samma match som vi spelar: en lobby som kom fram sent. Är det nästa match gäller den vad numret än är, för har värden
        // bytts har den nya börjat om på sin numrering.
        if (again ? m.Round == Round : m.Revision <= Lobby.Revision) return;
        // Den som har startat om spelet börjar om på sin numrering, men värden minns våra val från förut och hör bara på ett senare.
        _choice = Math.Max(_choice, m.Choice);
        Lobby = again ? m : WithOwnChoice(m);
        HostSeat = 0;
        if (again)
        {
            _unanswered = null;
            _lostSince = -1;
            (_line, Heir) = (null, -1);
            (_awaitingStart, _returning) = (false, false);
            StopSearch();
            EnterLobbyAgain(m.Round);
        }
        else
        {
            Phase = SessionPhase.Lobby;
            Round = m.Round;
        }
        RaiseLobbyChanged();
    }

    private void OnStart(StartMatch m)
    {
        bool newMatch = Game is null || m.Round != Round;
        if (Game is not null && m.Round != Round && m.Round < Round) return;
        _token = m.Token;
        _lostSince = -1;
        _awaitingStart = false;
        StopSearch();
        _addresses[m.Host] = Transport.AddressOf(ITransport.HostPeer);
        if (newMatch || m.Fresh)
        {
            Lockstep game;
            try
            {
                game = new Lockstep(Data, Replay.FromBytes(m.Setup), m.You, m.Farms);
                if (game.SeatCount != m.Names.Count) throw new ArgumentException("Alla platser har inte ett namn");
            }
            catch (Exception e) when (e is ArgumentException or EndOfStreamException or OverflowException)
            {
                throw new InvalidDataException("Matchens uppsättning går inte att läsa", e);
            }
            _returning = m.Fresh;
            // Gården kan ha tagits och lämnats tillbaka flera gånger förut. Bara återkomsten efter det här räknas.
            game.Returned += p => _returning &= p != game.LocalSeat || game.NextStep < m.Step;
            // Våra listor före det här steget har värden redan, och de kommer med historien.
            game.SealFrom(m.OwnFrom);
            Round = m.Round;
            if (newMatch) (_gatheringTo, HostSeat) = (-1, m.Host);
            else MoveTo(m);
            (_line, Heir) = (null, -1);
            _clock.Clear();
            SetStatus(Status with { Revision = 0 });
            if (newMatch)
            {
                DropMatch();
                BeginMatch(game, m.Names);
            }
            else
            {
                RestartMatch(game, m.Names);
                // Det som hann före det här beskedet hamnade i den gamla räkningen. Värden säger aldrig emot sig själv, så allt gäller.
                foreach (var lists in _heard) AddLists(lists);
            }
            ReadEarly();
            return;
        }
        if (m.You != Game!.LocalSeat) throw new InvalidDataException("Det är en annan match");
        if (m.Host != HostSeat)
        {
            // En ny värd behöver allt vi har hört, från alla: den gamla kan ha hunnit skicka till oss men inte dit.
            MoveTo(m);
            (_line, Heir) = (null, -1);
            // Den förra värdens nedräkningar gäller inte här.
            SetStatus(Status with { Revision = 0, ResumeInMs = -1, PatienceMs = -1 });
            Game.ForgetEarlyChecksums();
            Send(ITransport.HostPeer, (Game.HistoryFrom(m.Step, int.MaxValue).FirstOrDefault() ?? new History(m.Step, Game.SeatCount, Array.Empty<Command[]?[]>())) with { Round = Round });
            ReadEarly();
            return;
        }
        // Vi har varit borta: värden kan sakna listor vi redan har gjort.
        foreach (var batch in Game.OwnBatchesFrom(m.OwnFrom)) Send(ITransport.HostPeer, batch with { Round = Round });
        ReadEarly();
    }

    /// <summary>Är det en ny värd samlar den in de andra, från steget där den står.</summary>
    private void MoveTo(StartMatch m)
    {
        if (m.Host == HostSeat) return;
        if (!_gone.Contains(HostSeat)) _gone.Add(HostSeat);
        _gone.Remove(m.Host);
        _gatheringTo = m.Step + Lockstep.MaxStepsAhead;
        HostSeat = m.Host;
    }

    /// <summary>Det som kom innan vi visste hur matchen fortsätter.</summary>
    private void ReadEarly()
    {
        var early = _early.Where(e => e.Round == Round).ToArray();
        _early.Clear();
        foreach (var message in early) OnMessage(ITransport.HostPeer, message);
    }

    /// <summary>
    /// Säger meddelandet att datorn har tagit över vår gård i ett steg där vi har en egen lista, eller skulle ha haft en? Då kan vi
    /// redan ha räknat fel, och väntar på att få börja om.
    /// </summary>
    private bool TakesOurFarm(NetMessage message)
    {
        int us = Game!.LocalSeat;
        bool Conflicts(int step, Command[]? commands) => commands is not null && commands.Any(c => c.Type == CommandType.ComputerTakeover)
            && (Game.HasBatch(us, step) ? !Game.HasTakeover(us, step) : !_returning);
        return message switch
        {
            StepBatch m => m.Player == us && Conflicts(m.Step, m.Commands),
            History m when m.Players == Game.SeatCount => Enumerable.Range(0, m.Steps.Count).Any(i => Conflicts(m.FirstStep + i, m.Steps[i][us])),
            _ => false,
        };
    }

    protected override void SendToOthers(NetMessage message)
    {
        if (_connected) Send(ITransport.HostPeer, message);
    }

    protected override void SendTalk(NetMessage message) => SendToOthers(BelongsToMatch(message) ? message with { Round = Round } : message);

    protected override void SendRecent()
    {
        if (_connected && EncodeRecent(new[] { (int)Game!.LocalSeat }) is { } bytes) Transport.SendFast(ITransport.HostPeer, bytes);
    }

    public override void Leave()
    {
        StopSearch();
        if (Phase == SessionPhase.Ended) return;
        if (_connected)
        {
            Send(ITransport.HostPeer, new Hallonkriget.Net.Leave());
            Transport.Disconnect(ITransport.HostPeer);
        }
        End(GoodbyeReason.None);
    }
}
