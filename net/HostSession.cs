using System.Security.Cryptography;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.Replay;

namespace Hallonkriget.Net;

/// <summary>
/// Värden: tar emot spelare i lobbyn, startar matchen och skickar vidare allas kommandon. Värden kör
/// samma simulering som alla andra och bestämmer inget över spelet, bara över anslutningarna och takten: vem som
/// är med, vem som får komma tillbaka, när datorn ska ta över en försvunnen spelares gård, hur långt försprånget är
/// (HostSession.Pace.cs), och pausen.
///
/// Därför kan vem som helst bli värd mitt i matchen. Den nya värden samlar först in de andra: var och en skickar
/// de listor den har fått, så att alla har kört och kommer att köra samma steg. Sedan tar datorn över gårdarna för den
/// gamla värden och för dem som inte kom.
///
/// Den som har blivit av med sin gård får komma tillbaka. Hen räknar om matchen från början medan de andra spelar vidare, och
/// när hen är ikapp får hen gården igen, på samma tick hos alla (HumanReturns).
/// </summary>
public sealed partial class HostSession : NetSession
{
    /// <summary>Så många färger finns att välja på.</summary>
    public const int ColorCount = 6;

    /// <summary>Så många lag kan det finnas.</summary>
    public const int TeamCount = 2;

    private MapDef _map;
    private MatchStart _start;
    private VictoryRule _victory;
    private SightRule _sight;
    private PlaceRule _places = PlaceRule.Places;
    private int _revision;
    private readonly List<Seat> _seats = new();
    private byte[] _setup = Array.Empty<byte>();

    /// <summary>Platsernas gårdar i matchen.</summary>
    private byte[] _farms = Array.Empty<byte>();

    /// <summary>En plats vid bordet. Platsens nummer är spelarens nummer i allt som skickas.</summary>
    private sealed class Seat
    {
        /// <summary>Det alla ser. För den som delar gård följer läger, lag och färg den som har gården (FollowFarms).</summary>
        public required LobbySlot Slot { get; set; }

        /// <summary>Den vars gård spelaren sitter på, eller null för den som har en egen.</summary>
        public Seat? With { get; set; }

        /// <summary>Den som har gården där spelaren sitter: samma spelare, eller den som delar med sig.</summary>
        public Seat Farm => With ?? this;

        /// <summary>Anslutningen, eller -1 för värden, datorn och den som tappat kontakten.</summary>
        public int Peer { get; set; } = -1;

        /// <summary>Adressen spelaren senast kom från, eller tom.</summary>
        public string Address { get; set; } = "";

        /// <summary>Numret spelaren visar när hen återansluter.</summary>
        public ulong Token { get; set; }
        public long LastHeard { get; set; }
        public int LastChoice { get; set; }

        /// <summary>Har spelaren kommit till den nya värden och skickat sina listor?</summary>
        public bool Gathered { get; set; }

        /// <summary>Lämnade spelaren medan den nya värden väntade in de andra? Datorn får platsen när alla har kommit.</summary>
        public bool Left { get; set; }

        /// <summary>Det spelaren senast sa om sig själv: rundresan, hur långt hen har räknat, och försprånget hen behöver.</summary>
        public int Rtt { get; set; }
        public int Position { get; set; }
        public int Need { get; set; }

        /// <summary>
        /// För den som är på väg tillbaka: har hen räknat fram samma match som vi, hur många gånger har det inte stämt, och har
        /// vi lagt kommandot som ger gården åter?
        /// </summary>
        public bool Verified { get; set; }
        public int Mismatches { get; set; }
        public bool ReturnGiven { get; set; }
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

    /// <summary>Kan matchen börja? Minst två gårdar som inte är i samma lag, alla får plats på kartan och alla människor är klara.</summary>
    public bool CanStart => Phase == SessionPhase.Lobby && FarmCount >= 2 && FarmCount <= _map.Starts.Length
        && _seats.All(s => s.Slot.Ready || s.IsComputer) && HasEnemies;

    /// <summary>Så många gårdar är tagna. Kartan bestämmer hur många som får plats.</summary>
    public int FarmCount => _seats.Count(s => s.With is null);

    /// <summary>Finns det minst två sidor?</summary>
    public bool HasEnemies => _seats.Any(s => s.Farm.Slot.Team == 0 || s.Farm.Slot.Team != _seats[0].Farm.Slot.Team);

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
    /// inte heller svarade. search: letandet efter den gamla värden, om den bara tystnade.
    /// </summary>
    internal HostSession(ITransport transport, GameData data, Lockstep game, IReadOnlyList<string> names, IReadOnlyCollection<int> gone, byte round, Status status, Search? search, long now)
        : base(transport, data, now)
    {
        _map = game.Replay.Map;
        _start = game.Replay.Start;
        _victory = game.Replay.Victory;
        _sight = game.Replay.Sight;
        _places = game.Replay.Places;
        _setup = EmptySetup(game.Replay).ToBytes();
        _farms = game.Farms.ToArray();
        for (int p = 0; p < game.SeatCount; p++)
        {
            int farm = game.FarmOf(p);
            var setup = game.Replay.Players[farm];
            byte color = farm < game.Replay.Colors.Count ? game.Replay.Colors[farm] : (byte)farm;
            _seats.Add(new Seat
            {
                Slot = new LobbySlot(names[p], setup.IsComputer ? SlotKind.Computer : SlotKind.Human, setup.Faction, setup.Difficulty, Ready: true, setup.Team, color),
                Token = NewToken(),
                With = farm == p ? null : _seats[farm],
            });
        }
        HostSeat = game.LocalSeat;
        Round = round;
        _gatheringFor = Enumerable.Range(0, game.SeatCount).Where(p => p != HostSeat && game.IsHuman(p) && !gone.Contains(p)).ToList();
        _gathering = true;
        _search = search?.ForAll(game.LocalSeat);
        game.ForgetEarlyChecksums();
        AdoptMatch(game, names);
        SetStatus(status with { ResumeInMs = -1, PatienceMs = -1 });
    }

    private static Replay EmptySetup(Replay r) =>
        new(r.Seed, r.Map, r.Players, r.DataFingerprint) { Start = r.Start, Victory = r.Victory, Sight = r.Sight, Places = r.Places, Names = r.Names, Colors = r.Colors, MissionId = r.MissionId };

    private static ulong NewToken() => BitConverter.ToUInt64(RandomNumberGenerator.GetBytes(8)) | 1;

    // ---- Lobbyn ----

    /// <summary>En karta med så många gårdar, när en till ansluter och den valda är full. Utan den får den som kommer dela med värden.</summary>
    public Func<int, MapDef?>? RoomFor { get; set; }

    /// <summary>Kartan som värden hade valt innan den byttes för att ge plats åt en gård till, eller null.</summary>
    private MapDef? _chosenMap;

    /// <summary>Byter till en större karta om alla gårdar är tagna och det finns en.</summary>
    private void MakeRoom()
    {
        if (FarmCount < _map.Starts.Length || RoomFor?.Invoke(FarmCount + 1) is not { } bigger || bigger.Starts.Length <= FarmCount) return;
        _chosenMap ??= _map;
        _map = bigger;
    }

    /// <summary>Byter karta. Går inte om fler gårdar redan är tagna än kartan rymmer.</summary>
    public bool SetMap(MapDef map)
    {
        if (Phase != SessionPhase.Lobby || map.Starts.Length < FarmCount) return false;
        (_map, _chosenMap) = (map, null);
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

    /// <summary>Syns allt, eller bara det man ser? För alla i matchen.</summary>
    public void SetSight(SightRule sight)
    {
        if (Phase != SessionPhase.Lobby || sight == _sight) return;
        _sight = sight;
        PublishLobby();
    }

    /// <summary>Slåss gårdarna om platserna på kartan? För alla i matchen.</summary>
    public void SetPlaces(PlaceRule places)
    {
        if (Phase != SessionPhase.Lobby || places == _places) return;
        _places = places;
        PublishLobby();
    }

    public void SetFaction(Faction faction) => SetOwn(faction, _seats[0].Slot.Team, _seats[0].Slot.Color);

    /// <summary>Värdens eget läger, lag och färg. Delar värden någon annans gård är det den som väljer.</summary>
    public void SetOwn(Faction faction, byte team, byte color)
    {
        if (Phase != SessionPhase.Lobby || _seats[0].With is not null) return;
        ChangeSlot(0, _seats[0].Slot with { Faction = faction }, team, color);
    }

    public bool AddComputer(Faction faction, Difficulty difficulty = Difficulty.Normal, byte team = 0)
    {
        if (Phase != SessionPhase.Lobby || FarmCount >= _map.Starts.Length || _seats.Count >= Lockstep.MaxSeats) return false;
        _seats.Add(new Seat { Slot = new LobbySlot("Datorn", SlotKind.Computer, faction, difficulty, Ready: true, team, FreeColor()) });
        PublishLobby();
        return true;
    }

    /// <summary>Ändrar en datorspelare i lobbyn.</summary>
    public void SetComputer(int slot, Faction faction, Difficulty difficulty)
    {
        if (slot >= 0 && slot < _seats.Count) SetComputer(slot, faction, difficulty, _seats[slot].Slot.Team, _seats[slot].Slot.Color);
    }

    public void SetComputer(int slot, Faction faction, Difficulty difficulty, byte team, byte color)
    {
        if (Phase != SessionPhase.Lobby || slot < 0 || slot >= _seats.Count || !_seats[slot].IsComputer) return;
        ChangeSlot(slot, _seats[slot].Slot with { Faction = faction, Difficulty = difficulty }, team, color);
    }

    /// <summary>En färg som någon annan har går inte att ta: då behåller man sin.</summary>
    private void ChangeSlot(int slot, LobbySlot to, byte team, byte color)
    {
        if (color >= ColorCount || _seats.Any(s => s.Farm != _seats[slot] && s.Slot.Color == color)) color = _seats[slot].Slot.Color;
        _seats[slot].Slot = to with { Team = Math.Min(team, (byte)TeamCount), Color = color };
        PublishLobby();
    }

    private byte FreeColor() => (byte)Enumerable.Range(0, ColorCount).First(c => _seats.All(s => s.Slot.Color != c));

    /// <summary>Lägret som färst har valt.</summary>
    private Faction SmallerSide()
    {
        var farms = _seats.Where(s => s.With is null).ToList();
        return farms.Count(s => s.Slot.Faction == Faction.Torpet) * 2 > farms.Count ? Faction.Storgarden : Faction.Torpet;
    }

    // ---- Vem som sitter på vilken gård ----

    public override void Sit(string name)
    {
        if (Phase == SessionPhase.Lobby) Sit(0, name);
    }

    /// <summary>
    /// Sätter spelaren på gården där den som heter så sitter. Med ett tomt namn får spelaren en egen, om någon karta har en
    /// ledig. En dators gård går inte att dela. Byttes kartan för att ge plats åt gården som nu blev över är det värdens val igen.
    /// Den som byter gård får säga att den är klar en gång till, när den har sett hur det blev.
    /// </summary>
    private void Sit(int slot, string name)
    {
        var seat = _seats[slot];
        if (name.Length == 0)
        {
            if (seat.With is null) return;
            MakeRoom();
            if (FarmCount >= _map.Starts.Length) return;
            var (faction, color) = (SmallerSide(), FreeColor());
            seat.With = null;
            seat.Slot = seat.Slot with { Faction = faction, Team = 0, Color = color };
        }
        else
        {
            if (_seats.Find(s => !s.IsComputer && s.Slot.Name == name)?.Farm is not { } farm || farm == seat.Farm) return;
            PassOnFarm(seat);
            seat.With = farm;
            // Är de som är kvar i samma lag måste någon byta, och lagen syns bara på en karta för fler än två.
            if (_chosenMap is { } chosen && chosen.Starts.Length >= FarmCount && HasEnemies) (_map, _chosenMap) = (chosen, null);
        }
        if (slot != 0) seat.Slot = seat.Slot with { Ready = false };
        PublishLobby();
    }

    /// <summary>Går den som har gården blir den nästas av dem som delar den, och ser ut som förut.</summary>
    private void PassOnFarm(Seat seat)
    {
        if (_seats.Find(s => s.With == seat) is not { } next) return;
        next.With = null;
        foreach (var s in _seats)
            if (s.With == seat) s.With = next;
    }

    /// <summary>Den som delar gård har samma läger, lag och färg som den som har gården.</summary>
    private void FollowFarms()
    {
        foreach (var seat in _seats)
        {
            var farm = seat.Farm.Slot;
            seat.Slot = seat.Slot with { Faction = farm.Faction, Team = farm.Team, Color = farm.Color, Shares = seat.With is null ? -1 : _seats.IndexOf(seat.With) };
        }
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
        SeatTeamsTogether();
        // Gårdarna är de första platserna i ordning. Resten delar någon av dem.
        var farms = _seats.Take(FarmCount).Select(s => s.Farm).ToList();
        _farms = _seats.Select(s => (byte)farms.IndexOf(s.Farm)).ToArray();
        var players = farms.Select(s => new PlayerSetup(s.Slot.Faction, s.IsComputer, null, s.Slot.Difficulty, s.Slot.Team)).ToArray();
        var setup = MatchSetup.OnMap(seed, _map, Data, players) with { Start = _start, Victory = _victory, Sight = _sight, Places = _places };
        var names = _seats.Select(s => s.Slot.Name).ToArray();
        var replay = new Replay(seed, _map, setup.Players, Data.FingerprintFor(null, _sight, _places, _map.IsBattlefield))
        {
            Start = _start, Victory = _victory, Sight = _sight, Places = _places, Colors = farms.Select(s => s.Slot.Color).ToArray(),
            // En gård heter som alla som sitter på den.
            Names = farms.Select(f => string.Join(Replay.NameBreak, _seats.Where(s => s.Farm == f).Select(s => s.Slot.Name))).ToArray(),
        };
        _setup = replay.ToBytes();
        foreach (var seat in _seats) (seat.Token, seat.Position, seat.Need, seat.Gathered) = (NewToken(), 0, 0, false);
        SetStatus(Status with { LeadMs = FirstLead(), PausedBy = -1, ResumeInMs = -1, PatienceMs = -1 });
        BeginMatch(new Lockstep(Data, replay, 0, _farms), names);
        for (int p = 1; p < _seats.Count; p++)
            if (_seats[p].Peer >= 0) SendStart(p, fresh: false);
        PublishStatus();
        SendHeirs();
        return true;
    }

    /// <summary>
    /// Startplatserna följer gårdarnas nummer, och på kartorna är grannar i nummer grannar på marken. Lagkamrater får därför
    /// nummer efter varandra. Värden är alltid först, och de som delar gård med någon sist.
    /// </summary>
    private void SeatTeamsTogether()
    {
        var order = LobbyUpdate.Seating(_seats.Select(s => s.Slot).ToList()).Select(i => _seats[i]).ToList();
        _seats.Clear();
        _seats.AddRange(order);
        FollowFarms();
    }

    /// <summary>
    /// Öppnar lobbyn igen efter en match, med dem som är kvar. Var och en stannar i den gamla matchen tills hen själv går till
    /// lobbyn.
    /// </summary>
    public bool BackToLobby()
    {
        if (Phase is not (SessionPhase.Playing or SessionPhase.Desynced)) return false;
        var host = _seats[HostSeat];
        var left = _seats.Where(s => s != host && (s.IsComputer || s.Peer >= 0)).ToList();
        foreach (var gone in _seats.Where(s => s != host && !left.Contains(s)).ToList()) PassOnFarm(gone);
        _seats.Clear();
        _seats.Add(host);
        _seats.AddRange(left);
        foreach (var seat in _seats) seat.Slot = seat.Slot with { Ready = seat == host || seat.IsComputer };
        HostSeat = 0;
        _gathering = false;
        _held.Clear();
        StopSearch();
        EnterLobbyAgain((byte)(Round + 1));
        PublishLobby();
        return true;
    }

    private void PublishLobby()
    {
        _revision++;
        FollowFarms();
        var slots = _seats.Select(s => s.Slot).ToArray();
        for (int i = 0; i < _seats.Count; i++)
        {
            var update = new LobbyUpdate(_revision, i, _map.Id, _map.Starts.Length, slots, _start, _victory, _seats[i].LastChoice, _sight, _places) { Round = Round };
            if (i == 0) Lobby = update;
            else if (_seats[i].Peer >= 0) Send(_seats[i].Peer, update);
        }
        _statusDue = true;
        RaiseLobbyChanged();
    }

    private void RemoveSeat(int slot)
    {
        PassOnFarm(_seats[slot]);
        _seats.RemoveAt(slot);
        PublishLobby();
    }

    private static string CleanName(string name) => Clean(name, NetCodec.MaxNameLength) is { Length: > 0 } clean ? clean : "Spelare";

    /// <summary>Två spelare får inte heta lika: den andra blir "Kalle 2".</summary>
    private string UniqueName(string name)
    {
        string wanted = CleanName(name), unique = wanted;
        for (int n = 2; _seats.Any(s => s.Slot.Name == unique); n++) unique = Numbered(wanted, $" {n}");
        return unique;
    }

    /// <summary>
    /// Ett långt namn kortas så att siffran får plats. Den som kommer till en ny värd säger hela sitt namn, och klipptes siffran bort där
    /// skulle den heta som den första.
    /// </summary>
    private static string Numbered(string wanted, string number) => Clean(wanted, NetCodec.MaxNameLength - number.Length) + number;

    /// <summary>Är unique det namn som UniqueName gav någon som ville heta wanted?</summary>
    private static bool IsNumbered(string unique, string wanted)
    {
        int space = unique.LastIndexOf(' ');
        return space > 0 && space < unique.Length - 1 && unique.AsSpan(space + 1).IndexOfAnyExceptInRange('0', '9') < 0 && unique == Numbered(wanted, unique[space..]);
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
        _statusDue = true;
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
        // Det som är kvar på vägen från förra matchen.
        if (BelongsToMatch(message) && message.Round != Round) return;

        switch (message)
        {
            case Choose m when Phase == SessionPhase.Lobby && m.Revision > seat.LastChoice:
                seat.LastChoice = m.Revision;
                // Den som delar någon annans gård väljer inget åt den, men säger att den är klar.
                if (seat.With is null) ChangeSlot(player, seat.Slot with { Faction = m.Faction, Ready = m.Ready }, m.Team, m.Color);
                else ChangeSlot(player, seat.Slot with { Ready = m.Ready }, seat.Slot.Team, seat.Slot.Color);
                break;
            case Sit m when Phase == SessionPhase.Lobby:
                Sit(player, m.Name);
                break;
            case Choose or Hallonkriget.Net.Sit:
                break;
            case Ping m:
                (seat.Rtt, seat.Position, seat.Need) = (Math.Clamp(m.Rtt, 0, 10_000), m.Position, m.Need);
                SendFast(peer, new Pong(m.Time, Position) { Round = Round });
                break;
            case StepBatch m:
                if (m.Player != player) throw new InvalidDataException("Fel spelare");
                Accept(player, m.Step, m.Commands);
                break;
            case Recent m:
                foreach (var lists in m.Players)
                {
                    if (lists.Player != player) throw new InvalidDataException("Fel spelare");
                    for (int i = 0; i < lists.Lists.Length; i++)
                        if (lists.Lists[i] is { } commands) Accept(player, lists.First + i, commands);
                }
                break;
            case Checksum m:
                if (m.Player != player) throw new InvalidDataException("Fel spelare");
                OnChecksum(player, m);
                break;
            case DesyncFound m:
                // Den som är på väg tillbaka kan ha räknat vidare en bit på egen hand. Det rör ingen annan.
                if (Game?.IsHuman(player) == true) StopAt(m.Tick);
                break;
            case History m:
                Gather(player, m);
                break;
            case Ask m:
                Carry(player, m.Wish);
                break;
            case Say m:
                OnSay(player, m);
                break;
            case Mark m:
                OnMark(player, m);
                break;
            case Hallonkriget.Net.Picked m:
                OnPicked(player, m);
                break;
            case Hallonkriget.Net.Leave:
                Transport.Disconnect(peer);
                OnDisconnected(peer);
                if (Phase != SessionPhase.Playing) break;
                if (_gathering) LeaveWhileGathering(player);
                else TakeOver(player);
                break;
            default:
                throw new InvalidDataException($"Värden väntar sig inte {message.GetType().Name}");
        }
    }

    /// <summary>En lista från en gäst: den ska vidare till de andra, både den pålitliga och den snabba vägen.</summary>
    private void Accept(int player, int step, Command[] commands)
    {
        if (Game is not { } game || Phase != SessionPhase.Playing) return;
        if (step > game.NextStep + Lockstep.MaxStepsAhead) throw new InvalidDataException("Listan är för långt fram");
        if (!game.Needed(player, step) || game.HasBatch(player, step)) return;
        // Bara värden ger tillbaka en gård, och bara i sin egen lista. Och bara värden lämnar över en till datorn, i det första steget som
        // saknas (TakeOver). Gjorde en gäst det längre fram blev det ett hål före, som ingen fyllde, och matchen stod för alltid. En lista
        // som vi redan har får innehålla det: då kom den härifrån.
        if (commands.Any(c => c.Type is CommandType.HumanReturns or CommandType.ComputerTakeover)) throw new InvalidDataException("Det bestämmer värden");
        if (_gathering)
        {
            _held.TryAdd((player, step), commands);
            return;
        }
        if (!game.AddBatch(player, step, commands)) return;
        RecentIsDue();
        SendToOthers(new StepBatch((byte)player, step, commands) { Round = Round }, except: _seats[player].Peer);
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
        else if (hello.DataFingerprint != DataSum(Data)) Refuse(peer, GoodbyeReason.OtherData);
        else if (Phase == SessionPhase.Lobby)
        {
            if (_seats.Count >= Lockstep.MaxSeats)
            {
                Refuse(peer, GoodbyeReason.LobbyFull);
                return;
            }
            // Är kartan för liten byter vi till en där alla får en egen gård, om det finns någon. Annars får den nya dela med värden.
            MakeRoom();
            _seats.Add(new Seat
            {
                Slot = new LobbySlot(UniqueName(hello.Name), SlotKind.Human, SmallerSide(), Difficulty.Normal, Ready: false, 0, FreeColor()), Peer = peer, LastHeard = Now, Address = Transport.AddressOf(peer),
                With = FarmCount >= _map.Starts.Length ? _seats[0].Farm : null,
            });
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
        int player = hello.Token == 0 ? -1 : _seats.FindIndex(s => s.Token == hello.Token);
        if (player < 0)
        {
            string name = CleanName(hello.Name), address = Transport.AddressOf(peer);
            bool IsAway(Seat s) => !s.IsComputer && s != _seats[HostSeat] && (s.Peer < 0 || Now - s.LastHeard > QuietMs);
            // Den som är mitt i matchen säger hela sitt namn, "Kalle 2", och ska aldrig till någon annans gård. Den som har startat om spelet
            // säger bara Kalle. Är båda borta får den sin egen gård om den kommer från samma adress som förut, annars går den första Kalle före.
            var own = _seats.Where(s => IsAway(s) && (s.Slot.Name == name || (hello.NextStep == 0 && IsNumbered(s.Slot.Name, name))))
                .OrderByDescending(s => address.Length > 0 && s.Address == address).ThenByDescending(s => s.Slot.Name == name).FirstOrDefault();
            player = own is null ? -1 : _seats.IndexOf(own);
        }
        if (player < 0 || player == HostSeat || _seats[player].IsComputer)
        {
            Refuse(peer, GoodbyeReason.MatchRunning);
            return;
        }

        // Den gamla anslutningen kan stå kvar en stund innan nätet märker att den är död.
        var seat = _seats[player];
        if (seat.Peer >= 0) Transport.Disconnect(seat.Peer);
        (seat.Peer, seat.Address) = (peer, Transport.AddressOf(peer));
        seat.LastHeard = Now;
        _statusDue = true;
        seat.Left = false;
        if (!Game!.IsHuman(player))
        {
            StartOver(player);
            return;
        }
        seat.Position = hello.NextStep * TickMs;
        SendStart(player, fresh: false);
        foreach (var part in Game.HistoryFrom(hello.NextStep)) Send(peer, part with { Round = Round });
        // Den som har startat om spelet har inte kvar det den redan har sagt, och det kan någon annan ha räknat med. Egna listor läser den
        // bara ur en historia.
        foreach (var ((who, step), commands) in _held)
        {
            if (who != player) continue;
            var lists = new Command[]?[_seats.Count];
            lists[player] = commands;
            Send(peer, new History(step, _seats.Count, new[] { lists }) { Round = Round });
        }
        SendHeirs();
    }

    /// <summary>
    /// Datorn sköter spelarens gård. Det spelaren själv har räknat fram kan vara fel: hen kan ha kört steg med egna listor som
    /// aldrig kom fram. Därför börjar hen om från början och räknar ikapp medan vi andra spelar.
    /// </summary>
    private void StartOver(int player)
    {
        var seat = _seats[player];
        (seat.Position, seat.Need, seat.Verified, seat.Mismatches, seat.ReturnGiven) = (0, 0, false, 0, false);
        SendStart(player, fresh: true);
        foreach (var part in Game!.HistoryFrom(0)) Send(seat.Peer, part with { Round = Round });
        SendHeirs();
    }

    /// <summary>Det första steget där vi inte har hört spelarens egen lista, inte heller en som väntar.</summary>
    private int FirstUnheard(int player)
    {
        int step = Game!.FirstMissing(player);
        while (Game.IsHuman(player) && (!Game.Needed(player, step) || Game.HasBatch(player, step) || _held.ContainsKey((player, step)))) step++;
        return step;
    }

    private void SendStart(int player, bool fresh) =>
        Send(_seats[player].Peer, new StartMatch((byte)player, _seats[player].Token, FirstUnheard(player), Names, _setup, (byte)HostSeat, Game!.NextStep, fresh, _farms) { Round = Round });

    /// <summary>
    /// Adressen hit utifrån, om någon vet den. De som sitter i samma hem som vi har samma, och behöver den av de andra om vi
    /// försvinner och en av dem blir värd.
    /// </summary>
    public string PublicAddress { get; set; } = "";

    /// <summary>
    /// Berättar för var och en var de andra finns, om vi försvinner. En adress som bara gäller på den här datorn
    /// är till ingen nytta för den som sitter vid en annan, och en i hemnätet är det inte för den som sitter utanför.
    /// </summary>
    private void SendHeirs()
    {
        var addresses = _seats.Select(s => s.Peer >= 0 ? Transport.AddressOf(s.Peer) : "").ToArray();
        for (int i = 0; i < _seats.Count; i++)
        {
            if (_seats[i].Peer < 0) continue;
            var reader = Addresses.KindOf(addresses[i]);
            Send(_seats[i].Peer, new Heirs(addresses.Select(a => Addresses.KindOf(a) switch
            {
                AddressKind.Self when reader != AddressKind.Self => "",
                AddressKind.Home when reader == AddressKind.Public => PublicAddress,
                _ => a,
            }).ToArray()));
        }
    }

    protected override void SendToOthers(NetMessage message) => SendToOthers(message, except: -1);

    private void SendToOthers(NetMessage message, int except)
    {
        byte[]? bytes = null;
        foreach (var seat in _seats)
            if (seat.Peer >= 0 && seat.Peer != except) Transport.Send(seat.Peer, bytes ??= NetCodec.Encode(message));
    }

    protected override void SendRecent()
    {
        for (int i = 0; i < _seats.Count; i++)
        {
            if (_seats[i].Peer < 0) continue;
            int to = i;
            if (EncodeRecent(Enumerable.Range(0, _seats.Count).Where(p => p != to)) is { } bytes) Transport.SendFast(_seats[i].Peer, bytes);
        }
    }

    // ---- Den nya värden ----

    private bool _gathering;
    private long _gatheringSince = -1;
    private readonly List<int> _gatheringFor = new();

    /// <summary>
    /// Det som var och en säger om sin egen plats medan de andra är på väg hit. Har någon annan också hört det gäller det på en gång. Annars
    /// väntar det: den gamla värden kan ha lämnat platsen till datorn precis innan den försvann, och den som vet det kan ha räknat med det.
    /// </summary>
    private readonly SortedDictionary<(int Player, int Step), Command[]> _held = new();

    /// <summary>Letandet efter de andra, tills någon har kommit hit eller spelaren har bestämt sig för att gå vidare.</summary>
    private Search? _search;

    /// <summary>
    /// Ingen har kommit hit, och den gamla värden bara tystnade. Då är det troligen vi som har tappat nätet. Matchen står still
    /// och vi letar efter de andra, tills någon hörs av eller spelaren ber datorn ta över (Wish.LetComputer).
    /// </summary>
    public bool Alone => _gathering && _search is not null;

    private void StopSearch()
    {
        _search?.Dispose();
        _search = null;
    }

    /// <summary>Svarar den gamla värden, eller någon som har blivit värd efter den, går vi dit som gäst.</summary>
    private void LookForTheOthers()
    {
        if (!CanMove || _search!.Look(Now) is not { } transport) return;
        var (game, search) = (Game!, _search);
        _search = null;
        search.Dispose();
        var (names, status) = (Names, Status);
        DropMatch();
        HandOver(new ClientSession(transport, Data, game, names, search, Round, status, Now));
    }

    /// <summary>Spelarna som en ny värd fortfarande väntar på, eller ingen.</summary>
    public IReadOnlyList<int> GatheringFor => _gathering ? _gatheringFor.Where(p => !_seats[p].Gathered).ToList() : Array.Empty<int>();

    /// <summary>
    /// De som är borta, efter det läge som gästerna också har fått: också den som hann hit och försvann igen, men inte den som har kommit
    /// och strax har berättat vad den har hört.
    /// </summary>
    public override IReadOnlyList<int> Awaited => GatheringFor is not { Count: > 0 } coming ? WaitingFor : _gatheringFor.Where(IsGone).ToList() is { Count: > 0 } gone ? gone : coming;

    protected override bool IsGathering => _gathering;

    /// <summary>
    /// En spelare har kommit och skickar allt den har hört från alla. Den gamla värden kan ha hunnit skicka en lista till
    /// henne och inte till oss, och har hon kört det steget måste alla andra göra det också.
    /// </summary>
    private void Gather(int player, History history)
    {
        if (!_gathering || _seats[player].Gathered) return;
        var game = Game!;
        if (history.Players != game.SeatCount || history.FirstStep + history.Steps.Count > game.NextStep + 2 * Lockstep.MaxStepsAhead) throw new InvalidDataException("Historien är från en annan match");
        // Vet den redan att den gamla värden lämnade över dess egen gård? Då fanns alla dess listor före det hos den värden, och gäller.
        bool isOver = history.Steps.Any(s => s[player]?.Any(c => c.Type == CommandType.ComputerTakeover) == true);
        for (int i = 0; i < history.Steps.Count; i++)
        {
            int step = history.FirstStep + i;
            for (int p = 0; p < game.SeatCount; p++)
            {
                if (history.Steps[i][p] is not { } commands || step < game.NextStep || game.HasBatch(p, step)) continue;
                // Den gamla värden kan ha hunnit lämna en gård till datorn utan att vi fick veta det. Det gjorde den i det första steget som
                // saknades (TakeOver), och stegen före har gästen också. Längre fram blir det ett hål som ingen fyller, som i Accept.
                bool takeover = commands.Any(c => c.Type == CommandType.ComputerTakeover);
                if (takeover && !(game.IsHuman(p) && game.FirstMissing(p) == step)) throw new InvalidDataException("Så lämnar ingen värd över en gård");
                if (p == player && !isOver)
                {
                    _held.TryAdd((p, step), commands);
                    continue;
                }
                if (!game.AddBatch(p, step, commands)) continue;
                SendToOthers(new StepBatch((byte)p, step, commands) { Round = Round }, except: _seats[player].Peer);
                // Har den redan kommit hit väntar den nu på att få börja om, som i TakeOver.
                if (takeover && p != player && _seats[p].Peer >= 0) StartOver(p);
            }
        }
        _seats[player].Gathered = true;
        StopSearch();
        // Har vi suttit ensamma länge ska de andra ändå hinna hit.
        _gatheringSince = Math.Max(_gatheringSince, Now - PatienceMs + 10_000);
    }

    /// <summary>
    /// Alla har kommit, eller så har vi väntat länge nog. Först nu vet vi vilka steg som kan ha körts av någon, så först nu
    /// får datorn ta över. Den som kommer senare får börja om från början: hen kan ha kört något vi inte känner till.
    /// </summary>
    private void FinishGathering()
    {
        if (_gatheringSince < 0) _gatheringSince = Now;
        if (Alone)
        {
            LookForTheOthers();
            return;
        }
        if (GatheringFor.Count > 0 && Now - _gatheringSince < PatienceMs + _extraPatience) return;
        _gathering = false;
        Release();
        for (int p = 0; p < _seats.Count; p++)
            if (p != HostSeat && !_seats[p].IsComputer && !_seats[p].Gathered) TakeOver(p);
    }

    /// <summary>
    /// Någon lämnar medan vi väntar på de andra. Datorn får platsen först när alla har kommit: någon av dem kan ha räknat med listor härifrån
    /// som vi inte har lagt in än. Vi väntar inte på den som har gått, och ingen säger att vi gör det.
    /// </summary>
    private void LeaveWhileGathering(int player)
    {
        (_seats[player].Gathered, _seats[player].Left) = (false, true);
        _gatheringFor.Remove(player);
        _statusDue = true;
    }

    /// <summary>Nu har alla berättat vad de har hört. Den som inte har blivit av med sin gård får sina listor vidare till de andra.</summary>
    private void Release()
    {
        foreach (var ((player, step), commands) in _held)
            if (Game!.Needed(player, step) && Game.AddBatch(player, step, commands))
                SendToOthers(new StepBatch((byte)player, step, commands) { Round = Round }, except: _seats[player].Peer);
        _held.Clear();
        RecentIsDue();
    }

    // ---- Den som försvinner ----

    /// <summary>
    /// Datorn tar över efter spelaren, om ingen annan är kvar på gården. Det är ett kommando i den försvunnas namn, i det första steget ingen
    /// har fått hens lista för. Ingen kan ha kört det steget, så alla kör kommandot på samma tick.
    /// </summary>
    private void TakeOver(int player)
    {
        if (!Game!.IsHuman(player)) return;
        int step = Game.FirstMissing(player);
        var commands = new[]
        {
            new Command(step, (byte)player, CommandType.ComputerTakeover, (int)Difficulty.Normal),
        };
        Game.AddBatch(player, step, commands);
        SendToOthers(new StepBatch((byte)player, step, commands) { Round = Round });
        _statusDue = true;
        // Står förbindelsen kvar är det spelet som har hängt sig. Vaknar det får hen börja om direkt.
        if (_seats[player].Peer >= 0) StartOver(player);
    }

    public override void Leave()
    {
        if (Phase == SessionPhase.Ended) return;
        StopSearch();
        SendToOthers(new Goodbye(GoodbyeReason.HostLeft));
        foreach (var seat in _seats)
            if (seat.Peer >= 0) Transport.Disconnect(seat.Peer);
        End(GoodbyeReason.HostLeft);
    }
}
