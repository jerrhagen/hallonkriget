using System.Security.Cryptography;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.Replay;

namespace Hallonkriget.Net;

/// <summary>
/// Värden: tar emot spelare i lobbyn, startar matchen och skickar vidare allas kommandon. Värden kör
/// samma simulering som alla andra och bestämmer inget över spelet, bara över anslutningarna: vem som
/// är med, vem som får komma tillbaka, och när datorn ska ta över en försvunnen spelares gård.
///
/// Därför kan vem som helst bli värd mitt i matchen. Den nya värden samlar först in de andra: var och en skickar
/// de listor den har fått, så att alla har kört och kommer att köra samma steg. Sedan tar datorn över gårdarna för den
/// gamla värden och för dem som inte kom.
/// </summary>
public sealed class HostSession : NetSession
{
    /// <summary>En klient får inte skicka listor för steg längre fram än så.</summary>
    private const int MaxStepsAhead = 64;

    private MapDef _map;
    private MatchStart _start;
    private VictoryRule _victory;
    private int _revision;
    private readonly List<Seat> _seats = new();
    private byte[] _setup = Array.Empty<byte>();

    /// <summary>En plats vid bordet. Platsens nummer är spelarens nummer.</summary>
    private sealed class Seat
    {
        public required LobbySlot Slot { get; set; }

        /// <summary>Anslutningen, eller -1 för värden, datorn och den som tappat kontakten.</summary>
        public int Peer { get; set; } = -1;

        /// <summary>Numret spelaren visar när hen återansluter.</summary>
        public ulong Token { get; set; }
        public long LastHeard { get; set; }
        public int LastChoice { get; set; }

        /// <summary>Har spelaren kommit till den nya värden och skickat sina listor?</summary>
        public bool Gathered { get; set; }
        public bool IsComputer => Slot.Kind == SlotKind.Computer;
    }

    private int SeatOf(int peer) => _seats.FindIndex(s => s.Peer == peer);

    public override bool IsHost => true;
    public MapDef Map => _map;

    /// <summary>
    /// Versionen hos den som senast fick nej för att den har en annan version av spelet, så att värden också får veta det.
    /// Tomt om den inte går att läsa, och null när ingen har fått nej sedan någon kom in.
    /// </summary>
    public string? RefusedVersion { get; private set; }

    /// <summary>Kan matchen börja? Minst två spelare, alla får plats på kartan och alla människor är klara.</summary>
    public bool CanStart => Phase == SessionPhase.Lobby && _seats.Count >= 2 && _seats.Count <= _map.Starts.Length
        && _seats.All(s => s.Slot.Ready || s.IsComputer);

    public HostSession(ITransport transport, GameData data, string name, MapDef map, Faction faction = Faction.Torpet)
        : base(transport, data)
    {
        _map = map;
        _seats.Add(new Seat { Slot = new LobbySlot(CleanName(name), SlotKind.Human, faction, Difficulty.Normal, Ready: true) });
        Phase = SessionPhase.Lobby;
        PublishLobby();
    }

    /// <summary>
    /// Tar över som värd i en match som pågår. gone: spelarna som inte väntas hit, den gamla värden och de som
    /// inte heller svarade.
    /// </summary>
    internal HostSession(ITransport transport, GameData data, Lockstep game, IReadOnlyList<string> names, IReadOnlyCollection<int> gone)
        : base(transport, data)
    {
        _map = game.Replay.Map;
        _setup = Replay.For(game.Replay.Setup(data)).ToBytes();
        for (int p = 0; p < game.PlayerCount; p++)
        {
            var setup = game.Replay.Players[p];
            _seats.Add(new Seat
            {
                Slot = new LobbySlot(names[p], setup.IsComputer ? SlotKind.Computer : SlotKind.Human, setup.Faction, setup.Difficulty, Ready: true),
                Token = NewToken(),
            });
        }
        HostPlayer = game.LocalPlayer;
        _gatheringFor = Enumerable.Range(0, game.PlayerCount).Where(p => p != HostPlayer && game.IsHuman(p) && !gone.Contains(p)).ToList();
        _gathering = true;
        game.ForgetEarlyChecksums();
        AdoptMatch(game, names);
    }

    private static ulong NewToken() => BitConverter.ToUInt64(RandomNumberGenerator.GetBytes(8)) | 1;

    // ---- Lobbyn ----

    /// <summary>Byter karta. Går inte om fler redan är med än kartan rymmer.</summary>
    public bool SetMap(MapDef map)
    {
        if (Phase != SessionPhase.Lobby || map.Starts.Length < _seats.Count) return false;
        _map = map;
        PublishLobby();
        return true;
    }

    /// <summary>Vanlig start eller snabbstart, för alla i matchen.</summary>
    public void SetStart(MatchStart start)
    {
        if (Phase != SessionPhase.Lobby || start == _start) return;
        _start = start;
        PublishLobby();
    }

    /// <summary>Räknas hallonsnåret, eller bara förråden? För alla i matchen.</summary>
    public void SetVictory(VictoryRule victory)
    {
        if (Phase != SessionPhase.Lobby || victory == _victory) return;
        _victory = victory;
        PublishLobby();
    }

    public void SetFaction(Faction faction)
    {
        if (Phase != SessionPhase.Lobby) return;
        _seats[0].Slot = _seats[0].Slot with { Faction = faction };
        PublishLobby();
    }

    public bool AddComputer(Faction faction, Difficulty difficulty = Difficulty.Normal)
    {
        if (Phase != SessionPhase.Lobby || _seats.Count >= _map.Starts.Length) return false;
        _seats.Add(new Seat { Slot = new LobbySlot("Datorn", SlotKind.Computer, faction, difficulty, Ready: true) });
        PublishLobby();
        return true;
    }

    /// <summary>Ändrar en datorspelare i lobbyn.</summary>
    public void SetComputer(int slot, Faction faction, Difficulty difficulty)
    {
        if (Phase != SessionPhase.Lobby || slot < 0 || slot >= _seats.Count || !_seats[slot].IsComputer) return;
        _seats[slot].Slot = _seats[slot].Slot with { Faction = faction, Difficulty = difficulty };
        PublishLobby();
    }

    /// <summary>Tar bort en datorspelare, eller skickar ut en spelare ur lobbyn.</summary>
    public void Remove(int slot)
    {
        if (Phase != SessionPhase.Lobby || slot <= 0 || slot >= _seats.Count) return;
        if (_seats[slot].Peer >= 0) Refuse(_seats[slot].Peer, GoodbyeReason.Removed);
        else RemoveSeat(slot);
    }

    /// <summary>Startar matchen för alla. Fröet får gärna vara slumpat; det skickas med.</summary>
    public bool Start(ulong seed)
    {
        if (!CanStart) return false;
        var players = _seats.Select(s => new PlayerSetup(s.Slot.Faction, s.IsComputer, null, s.Slot.Difficulty)).ToArray();
        var replay = Replay.For(MatchSetup.OnMap(seed, _map, Data, players) with { Start = _start, Victory = _victory });
        _setup = replay.ToBytes();
        foreach (var seat in _seats) seat.Token = NewToken();
        BeginMatch(new Lockstep(Data, replay, 0), _seats.Select(s => s.Slot.Name).ToArray());
        for (int p = 1; p < _seats.Count; p++)
            if (_seats[p].Peer >= 0) SendStart(p);
        SendHeirs();
        return true;
    }

    private void PublishLobby()
    {
        _revision++;
        var slots = _seats.Select(s => s.Slot).ToArray();
        for (int i = 0; i < _seats.Count; i++)
        {
            var update = new LobbyUpdate(_revision, i, _map.Id, _map.Starts.Length, slots, _start, _victory);
            if (i == 0) Lobby = update;
            else if (_seats[i].Peer >= 0) Send(_seats[i].Peer, update);
        }
        RaiseLobbyChanged();
    }

    private void RemoveSeat(int slot)
    {
        _seats.RemoveAt(slot);
        PublishLobby();
    }

    private static string CleanName(string name)
    {
        var clean = new string(name.Where(c => !char.IsControl(c)).ToArray()).Trim();
        if (clean.Length > NetCodec.MaxNameLength) clean = clean[..NetCodec.MaxNameLength].Trim();
        return clean.Length == 0 ? "Spelare" : clean;
    }

    /// <summary>Två spelare får inte heta lika: den andra blir "Kalle 2".</summary>
    private string UniqueName(string name)
    {
        string wanted = CleanName(name), unique = wanted;
        for (int n = 2; _seats.Any(s => s.Slot.Name == unique); n++) unique = $"{wanted} {n}";
        return unique;
    }

    // ---- Anslutningarna ----

    protected override void OnConnected(int peer)
    {
        // Den nya säger vem den är med Hello.
    }

    protected override void OnDisconnected(int peer)
    {
        int seat = SeatOf(peer);
        if (seat < 0) return;
        _seats[seat].Peer = -1;
        if (Phase == SessionPhase.Lobby) RemoveSeat(seat);
    }

    protected override void OnBadMessage(int peer) => Refuse(peer, GoodbyeReason.BadMessage);

    private void Refuse(int peer, GoodbyeReason reason)
    {
        Send(peer, new Goodbye(reason));
        Transport.Disconnect(peer);
        OnDisconnected(peer);
    }

    protected override void OnMessage(int peer, NetMessage message)
    {
        if (message is Hello hello)
        {
            OnHello(peer, hello);
            return;
        }
        int player = SeatOf(peer);
        if (player < 0) return;
        var seat = _seats[player];
        seat.LastHeard = Now;

        switch (message)
        {
            case Choose m when Phase == SessionPhase.Lobby && m.Revision > seat.LastChoice:
                seat.LastChoice = m.Revision;
                seat.Slot = seat.Slot with { Faction = m.Faction, Ready = m.Ready };
                PublishLobby();
                break;
            case Choose:
                break;
            case StepBatch m when Game is { } game:
                if (m.Player != player || m.Step > game.NextStep + MaxStepsAhead) throw new InvalidDataException("Fel spelare eller steg");
                if (game.AddBatch(player, m.Step, m.Commands)) SendToOthers(m, except: peer);
                break;
            case Checksum m when Game is { } game:
                if (m.Player != player) throw new InvalidDataException("Fel spelare");
                if (!game.IsHuman(player)) break;
                game.AddChecksum(m);
                SendToOthers(m, except: peer);
                break;
            case DesyncFound m:
                StopAt(m.Tick);
                break;
            case History m:
                Gather(player, m);
                break;
            case Hallonkriget.Net.Leave:
                Transport.Disconnect(peer);
                OnDisconnected(peer);
                if (Phase == SessionPhase.Playing) TakeOver(player);
                break;
            default:
                throw new InvalidDataException($"Värden väntar sig inte {message.GetType().Name}");
        }
    }

    private void OnHello(int peer, Hello hello)
    {
        if (SeatOf(peer) >= 0) return;
        if (hello.Protocol != NetCodec.ProtocolVersion || hello.Version != GameVersion.Current)
        {
            RefusedVersion = hello.Version;
            if (hello.Protocol >= NetCodec.FirstWithVersion) Send(peer, new HostVersion(GameVersion.Current));
            Refuse(peer, hello.Protocol != NetCodec.ProtocolVersion ? GoodbyeReason.OtherProtocol : GoodbyeReason.OtherVersion);
            if (Phase == SessionPhase.Lobby) RaiseLobbyChanged();
        }
        else if (hello.Rules != Replay.RulesVersion) Refuse(peer, GoodbyeReason.OtherRules);
        else if (hello.DataFingerprint != Data.Fingerprint) Refuse(peer, GoodbyeReason.OtherData);
        else if (Phase == SessionPhase.Lobby)
        {
            if (_seats.Count >= _map.Starts.Length)
            {
                Refuse(peer, GoodbyeReason.LobbyFull);
                return;
            }
            // Den nya får lägret som färst har valt.
            var faction = _seats.Count(s => s.Slot.Faction == Faction.Torpet) * 2 > _seats.Count ? Faction.Storgarden : Faction.Torpet;
            _seats.Add(new Seat { Slot = new LobbySlot(UniqueName(hello.Name), SlotKind.Human, faction, Difficulty.Normal, Ready: false), Peer = peer });
            RefusedVersion = null;
            PublishLobby();
        }
        else if (Phase == SessionPhase.Desynced) Refuse(peer, GoodbyeReason.MatchStopped);
        else Rejoin(peer, hello);
    }

    /// <summary>
    /// Någon kommer tillbaka. Den som tappade nätet visar sitt nummer. Den som startade om spelet har inget
    /// nummer, men känns igen på namnet om platsen står tom eller alla väntar på den.
    /// </summary>
    private void Rejoin(int peer, Hello hello)
    {
        var game = Game!;
        int player = hello.Token == 0 ? -1 : _seats.FindIndex(s => s.Token == hello.Token);
        if (player < 0)
        {
            string name = CleanName(hello.Name);
            var waiting = WaitingFor;
            player = _seats.FindIndex(s => s != _seats[HostPlayer] && !s.IsComputer && s.Slot.Name == name && (s.Peer < 0 || waiting.Contains(_seats.IndexOf(s))));
        }
        if (player < 0 || player == HostPlayer || _seats[player].IsComputer)
        {
            Refuse(peer, GoodbyeReason.MatchRunning);
            return;
        }
        if (!game.IsHuman(player))
        {
            Refuse(peer, GoodbyeReason.TakenOver);
            return;
        }

        // Den gamla anslutningen kan stå kvar en stund innan nätet märker att den är död.
        var seat = _seats[player];
        if (seat.Peer >= 0) Transport.Disconnect(seat.Peer);
        seat.Peer = peer;
        seat.LastHeard = Now;
        SendStart(player);
        foreach (var part in game.HistoryFrom(hello.NextStep)) Send(peer, part);
        SendHeirs();
    }

    private void SendStart(int player) =>
        Send(_seats[player].Peer, new StartMatch((byte)player, _seats[player].Token, Game!.FirstMissing(player), Names, _setup, (byte)HostPlayer, Game.NextStep));

    /// <summary>
    /// Berättar för var och en var de andra finns, om vi försvinner. En adress som bara gäller på den här datorn
    /// är till ingen nytta för den som sitter vid en annan.
    /// </summary>
    private void SendHeirs()
    {
        var addresses = _seats.Select(s => s.Peer >= 0 ? Transport.AddressOf(s.Peer) : "").ToArray();
        static bool IsLocal(string address) => address.StartsWith("127.") || address == "::1";
        for (int i = 0; i < _seats.Count; i++)
        {
            if (_seats[i].Peer < 0) continue;
            bool local = IsLocal(addresses[i]);
            Send(_seats[i].Peer, new Heirs(addresses.Select(a => IsLocal(a) && !local ? "" : a).ToArray()));
        }
    }

    protected override void SendToOthers(NetMessage message) => SendToOthers(message, except: -1);

    private void SendToOthers(NetMessage message, int except)
    {
        byte[]? bytes = null;
        foreach (var seat in _seats)
            if (seat.Peer >= 0 && seat.Peer != except) Transport.Send(seat.Peer, bytes ??= NetCodec.Encode(message));
    }

    // ---- Den nya värden ----

    private bool _gathering;
    private long _gatheringSince = -1;
    private readonly List<int> _gatheringFor = new();

    /// <summary>Spelarna som en ny värd fortfarande väntar på, eller ingen.</summary>
    public IReadOnlyList<int> GatheringFor => _gathering ? _gatheringFor.Where(p => !_seats[p].Gathered).ToList() : Array.Empty<int>();

    /// <summary>
    /// En spelare har kommit och skickar allt den har hört från alla. Den gamla värden kan ha hunnit skicka en lista till
    /// henne och inte till oss, och har hon kört det steget måste alla andra göra det också.
    /// </summary>
    private void Gather(int player, History history)
    {
        if (!_gathering || _seats[player].Gathered) return;
        var game = Game!;
        if (history.Players != game.PlayerCount || history.FirstStep + history.Steps.Count > game.NextStep + MaxStepsAhead) throw new InvalidDataException("Historien är från en annan match");
        for (int i = 0; i < history.Steps.Count; i++)
            for (int p = 0; p < game.PlayerCount; p++)
                if (history.Steps[i][p] is { } commands && game.AddBatch(p, history.FirstStep + i, commands))
                    SendToOthers(new StepBatch((byte)p, history.FirstStep + i, commands), except: _seats[player].Peer);
        _seats[player].Gathered = true;
    }

    /// <summary>
    /// Alla har kommit, eller så har vi väntat länge nog. Först nu vet vi vilka steg som kan ha körts av någon, så först nu
    /// får datorn ta över. Den som inte har kommit får inte komma senare: hen kan ha kört något vi inte känner till.
    /// </summary>
    private void FinishGathering()
    {
        if (_gatheringSince < 0) _gatheringSince = Now;
        if (GatheringFor.Count > 0 && Now - _gatheringSince < PatienceMs) return;
        _gathering = false;
        for (int p = 0; p < _seats.Count; p++)
        {
            if (p == HostPlayer || _seats[p].IsComputer || (_seats[p].Gathered && Game!.IsHuman(p))) continue;
            if (_seats[p].Peer >= 0) Refuse(_seats[p].Peer, GoodbyeReason.TakenOver);
            TakeOver(p);
        }
    }

    // ---- Den som försvinner ----

    /// <summary>
    /// Väntar matchen på någon som inte har hörts av på 30 sekunder tar datorn över. Den som har
    /// återanslutit och räknar ikapp hörs av hela tiden, med sina kontrollsummor.
    /// </summary>
    protected override void OnUpdate()
    {
        if (Phase != SessionPhase.Playing) return;
        if (_gathering) FinishGathering();
        if (_gathering || StalledSince < 0) return;
        foreach (int player in Game!.Missing())
        {
            if (player == Game.LocalPlayer || Now - Math.Max(StalledSince, _seats[player].LastHeard) < PatienceMs) continue;
            if (_seats[player].Peer >= 0) Refuse(_seats[player].Peer, GoodbyeReason.TakenOver);
            TakeOver(player);
        }
    }

    /// <summary>
    /// Datorn tar över gården. Det är ett kommando i den försvunna spelarens namn, i det första steget ingen
    /// har fått hens lista för. Ingen kan ha kört det steget, så alla kör kommandot på samma tick.
    /// </summary>
    private void TakeOver(int player)
    {
        if (!Game!.IsHuman(player)) return;
        int step = Game.FirstMissing(player);
        var commands = new[]
        {
            new Command(step * Lockstep.TicksPerStep, (byte)player, CommandType.ComputerTakeover, (int)Difficulty.Normal),
        };
        Game.AddBatch(player, step, commands);
        SendToOthers(new StepBatch((byte)player, step, commands));
    }

    public override void Leave()
    {
        if (Phase == SessionPhase.Ended) return;
        SendToOthers(new Goodbye(GoodbyeReason.HostLeft));
        foreach (var seat in _seats)
            if (seat.Peer >= 0) Transport.Disconnect(seat.Peer);
        End(GoodbyeReason.HostLeft);
    }
}
