using System.Text;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Replay;

namespace Hallonkriget.Net;

/// <summary>Varför värden sa nej, eller varför en anslutning tog slut.</summary>
public enum GoodbyeReason : byte
{
    None = 0,
    OtherProtocol = 1,
    OtherRules = 2,
    OtherData = 3,
    LobbyFull = 4,
    MatchRunning = 5,

    /// <summary>Datorn tog över gården. Användes till och med protokoll 3; nu får man komma tillbaka.</summary>
    TakenOver = 6,
    HostLeft = 7,
    Removed = 8,
    BadMessage = 9,
    LostContact = 10,
    MatchStopped = 11,
    OtherVersion = 12,

    /// <summary>Den som kom tillbaka räknade fram en annan match än de andra.</summary>
    Diverged = 13,
}

public enum SlotKind : byte
{
    Human,
    Computer,
}

/// <summary>
/// En plats i lobbyn. Platsens nummer är spelarens nummer i lobbyn; när matchen börjar sitter lagkamrater bredvid varandra.
/// Team är laget från 1, eller 0 för ingen. Color är ett nummer i vyns färgkarta, och två gårdar har aldrig samma.
/// Shares är platsen vars gård den här delar, eller -1 för den som har en egen. Den som delar har samma läger, lag och färg.
/// </summary>
public sealed record LobbySlot(string Name, SlotKind Kind, Faction Faction, Difficulty Difficulty, bool Ready, byte Team = 0, byte Color = 0, int Shares = -1);

/// <summary>Hur det står till med en spelares förbindelse, sett från värden.</summary>
public enum LinkState : byte
{
    Here,

    /// <summary>Förbindelsen är bruten eller har tystnat.</summary>
    Gone,

    /// <summary>Tillbaka, och räknar ikapp. Progress säger hur långt, i tusendelar.</summary>
    CatchingUp,

    /// <summary>En datorspelare, eller en gård som datorn har tagit över.</summary>
    Computer,
}

public readonly record struct PlayerLink(LinkState State, int PingMs = 0, int Progress = 0);

/// <summary>Det man kan peka ut på kartan för sina lagkamrater.</summary>
public enum MarkKind : byte
{
    Look,
    Attack,
    Help,
}

/// <summary>Det en spelare kan ha valt på kartan, så att den som delar gård ser det.</summary>
public enum PickKind : byte
{
    Nothing,
    Groups,
    Building,
    Person,

    /// <summary>Sixten eller Major.</summary>
    Scout,
}

/// <summary>Det en gäst kan be värden om.</summary>
public enum Wish : byte
{
    Pause,
    Resume,

    /// <summary>Vänta en minut till på den som saknas.</summary>
    WaitLonger,

    /// <summary>Låt datorn ta över gårdarna vi väntar på nu.</summary>
    LetComputer,
}

public abstract record NetMessage
{
    /// <summary>
    /// Vilken av gruppens matcher meddelandet hör till. Samma grupp kan spela igen, och det som är kvar på nätet från förra
    /// matchen får inte hamna i den nya. Skickas bara med de meddelanden som hör till en match.
    /// </summary>
    public byte Round { get; init; }
}

/// <summary>
/// Klientens första meddelande. Token är 0 för den som är ny; den som återansluter visar den hen
/// fick vid starten. NextStep är första steget hen inte har kört.
/// </summary>
public sealed record Hello(int Protocol, int Rules, ulong DataFingerprint, string Name, ulong Token, int NextStep) : NetMessage
{
    /// <summary>Versionen av spelet, eller tomt från en version före 0.9.0.</summary>
    public string Version { get; init; } = GameVersion.Current;
}

/// <summary>Värdens version av spelet. Kommer före Goodbye till den som har en annan, så att spelaren får veta vem som ska uppdatera.</summary>
public sealed record HostVersion(string Version) : NetMessage;

public sealed record Goodbye(GoodbyeReason Reason) : NetMessage;

/// <summary>
/// Hela lobbyn. Revision ökar, så att en gammal lobby som kommer sent inte skriver över en ny. Choice är det senaste av
/// mottagarens egna val som är med.
/// </summary>
public sealed record LobbyUpdate(int Revision, int You, string MapId, int MaxPlayers, IReadOnlyList<LobbySlot> Slots, MatchStart Start = MatchStart.Normal,
    VictoryRule Victory = VictoryRule.ThicketOrStores, int Choice = 0, SightRule Sight = SightRule.All, PlaceRule Places = PlaceRule.None) : NetMessage
{
    /// <summary>Platsen som har gården där den här sitter.</summary>
    public static int FarmOf(IReadOnlyList<LobbySlot> slots, int slot) => slots[slot].Shares >= 0 ? slots[slot].Shares : slot;

    /// <summary>
    /// En plats för varje gård, den första som sitter på den, i den ordning de får kartans startplatser: som i lobbyn, men med
    /// lagkamrater bredvid varandra.
    /// </summary>
    public static List<int> Farms(IReadOnlyList<LobbySlot> slots)
    {
        var farms = Enumerable.Range(0, slots.Count).Where(i => !Enumerable.Range(0, i).Any(o => FarmOf(slots, o) == FarmOf(slots, i))).ToList();
        var order = new List<int>();
        foreach (int i in farms)
        {
            if (order.Contains(i)) continue;
            order.Add(i);
            if (slots[i].Team != 0) order.AddRange(farms.Where(o => o > i && slots[o].Team == slots[i].Team));
        }
        return order;
    }

    /// <summary>Alla platser som de sitter i matchen: en för varje gård, och sedan de andra som delar.</summary>
    public static List<int> Seating(IReadOnlyList<LobbySlot> slots)
    {
        var order = Farms(slots);
        order.AddRange(Enumerable.Range(0, slots.Count).Except(order).ToList());
        return order;
    }
}

public sealed record Choose(int Revision, Faction Faction, bool Ready, byte Team = 0, byte Color = 0) : NetMessage;

/// <summary>Gästen vill dela gård med den som heter så. Tomt: den vill ha en egen igen.</summary>
public sealed record Sit(string Name) : NetMessage;

/// <summary>
/// Matchen börjar, eller fortsätter för den som återansluter. Setup är en tom reprisfil: frö, karta,
/// spelare, regelversion och speldatans kontrollsumma. OwnFrom är första steget där värden saknar
/// mottagarens egna kommandon. Host är värdens plats och Step första steget den inte har kört: är det en ny värd
/// skickar mottagaren alla listor den har från det steget. Fresh: mottagarens plats har stått tom, så det som är framräknat
/// där kan vara fel, och den spelaren börjar om från början. Farms är platsernas gårdar, eller null när alla har var sin.
/// </summary>
public sealed record StartMatch(byte You, ulong Token, int OwnFrom, IReadOnlyList<string> Names, byte[] Setup, byte Host, int Step, bool Fresh = false,
    byte[]? Farms = null) : NetMessage;

/// <summary>
/// Vilka som kan ta över som värd, och var de finns: spelarnas adresser som värden ser dem, tomt för den som inte går att
/// nå. Skickas till alla när matchen börjar och när någon kommer tillbaka.
/// </summary>
public sealed record Heirs(IReadOnlyList<string> Addresses) : NetMessage;

/// <summary>
/// En spelares alla kommandon för ett steg, oftast inga. Här och i allt annat som skickas under matchen är Player platsen vid
/// bordet, alltså människan, och inte gården: flera kan dela en (Lockstep.FarmOf).
/// </summary>
public sealed record StepBatch(byte Player, int Step, Command[] Commands) : NetMessage;

/// <summary>En spelares senaste listor i följd, null där en saknas.</summary>
public sealed record RecentLists(byte Player, int First, Command[]?[] Lists);

/// <summary>
/// De senaste listorna en gång till, i ett paket utan kvittens. Går ett paket förlorat kommer listan med nästa i stället för
/// när det pålitliga paketet har skickats om.
/// </summary>
public sealed record Recent(IReadOnlyList<RecentLists> Players) : NetMessage;

/// <summary>Steg som den som återansluter saknar. Batches[steg][spelare], null där värden inte har något.</summary>
public sealed record History(int FirstStep, int Players, IReadOnlyList<Command[]?[]> Steps) : NetMessage;

public sealed record Checksum(byte Player, int Tick, ulong Hash) : NetMessage;

/// <summary>Någon har sett att spelen gått isär. Alla stannar.</summary>
public sealed record DesyncFound(int Tick) : NetMessage;

/// <summary>Spelaren slutar med flit. Datorn tar över gården genast.</summary>
public sealed record Leave : NetMessage;

/// <summary>
/// Gästens klocka, som värden svarar med Pong på. Rtt är det senaste gästen mätte, Position hur långt den har kommit i
/// matchen i millisekunder, och Need försprånget den skulle ha behövt för att aldrig få vänta.
/// </summary>
public sealed record Ping(int Time, int Rtt, int Position, int Need) : NetMessage;

/// <summary>Svaret: gästens klocka tillbaka, och hur långt värden har kommit.</summary>
public sealed record Pong(int Time, int Position) : NetMessage;

/// <summary>
/// Det värden bestämmer om matchens gång, och hur det står till med var och en. LeadMs är försprånget. PausedBy är den som
/// pausade, eller -1, PausedAt var värden stannade, och ResumeInMs nedräkningen när någon har tryckt på fortsätt. PatienceMs är
/// hur länge matchen väntar till på den som saknas.
/// </summary>
public sealed record Status(int Revision, int LeadMs, int PausedBy, int PausedAt, int ResumeInMs, int PatienceMs, IReadOnlyList<PlayerLink> Players) : NetMessage;

public sealed record Ask(Wish Wish) : NetMessage;

/// <summary>Något någon säger. Värden fyller i vem det är.</summary>
public sealed record Say(byte Player, bool Team, string Name, string Text) : NetMessage;

/// <summary>Någon pekar på kartan.</summary>
public sealed record Mark(byte Player, MarkKind Kind, int X, int Y) : NetMessage;

/// <summary>Det någon har valt just nu, för dem som delar gård med den: gruppernas, husets eller personens id.</summary>
public sealed record Picked(byte Player, PickKind Kind, IReadOnlyList<int> Ids) : NetMessage;

/// <summary>
/// Meddelandena som byte. Första byten är slaget. Heltal är zigzag-varint, kontrollsummor åtta byte och
/// kommandon skrivs med CommandCodec, som i reprisfilerna. Hello börjar alltid med "HKNET", protokollversionen
/// och spelets version, och HostVersion och Goodbye ändras aldrig, så att två versioner av spelet kan säga nej till varandra.
/// </summary>
public static class NetCodec
{
    /// <summary>Höjs när meddelandena eller låstegsreglerna ändras.</summary>
    public const int ProtocolVersion = 10;

    /// <summary>Från och med det här protokollet står spelets version i Hello, och klienten förstår HostVersion.</summary>
    public const int FirstWithVersion = 4;

    public const int MaxNameLength = 20, MaxTextLength = 160;

    /// <summary>Så många grupper får synas som valda hos den andra.</summary>
    public const int MaxPicked = 64;
    private const int MaxCommandsPerBatch = 20_000;
    /// <summary>Inget steg efter det sista en match kan nå tas emot: den som fick ett sådant fyllde listan över steg ända dit.</summary>
    private const int MaxStep = Lockstep.LastStep;
    private static readonly byte[] Magic = Encoding.ASCII.GetBytes("HKNET");

    private enum Kind : byte
    {
        Hello = 1,
        Goodbye = 2,
        Lobby = 3,
        Choose = 4,
        Start = 5,
        Batch = 6,
        History = 7,
        Checksum = 8,
        Desync = 9,
        Leave = 10,
        Heirs = 11,
        HostVersion = 12,
        Recent = 13,
        Ping = 14,
        Pong = 15,
        Status = 16,
        Ask = 17,
        Say = 18,
        Mark = 19,
        Sit = 20,
        Picked = 21,
    }

    public static byte[] Encode(NetMessage message)
    {
        using var s = new MemoryStream();
        switch (message)
        {
            case Hello m:
                s.WriteByte((byte)Kind.Hello);
                s.Write(Magic);
                WriteInt(s, m.Protocol);
                WriteString(s, m.Version);
                WriteInt(s, m.Rules);
                WriteULong(s, m.DataFingerprint);
                WriteString(s, m.Name);
                WriteULong(s, m.Token);
                WriteInt(s, m.NextStep);
                break;
            case HostVersion m:
                s.WriteByte((byte)Kind.HostVersion);
                WriteString(s, m.Version);
                break;
            case Goodbye m:
                s.WriteByte((byte)Kind.Goodbye);
                s.WriteByte((byte)m.Reason);
                break;
            case LobbyUpdate m:
                s.WriteByte((byte)Kind.Lobby);
                s.WriteByte(m.Round);
                WriteInt(s, m.Revision);
                WriteInt(s, m.You);
                WriteString(s, m.MapId);
                WriteInt(s, m.MaxPlayers);
                WriteInt(s, m.Slots.Count);
                foreach (var slot in m.Slots)
                {
                    WriteString(s, slot.Name);
                    s.WriteByte((byte)slot.Kind);
                    s.WriteByte((byte)slot.Faction);
                    s.WriteByte((byte)slot.Difficulty);
                    WriteBool(s, slot.Ready);
                    s.WriteByte(slot.Team);
                    s.WriteByte(slot.Color);
                    WriteInt(s, slot.Shares);
                }
                s.WriteByte((byte)m.Start);
                s.WriteByte((byte)m.Victory);
                WriteInt(s, m.Choice);
                s.WriteByte((byte)m.Sight);
                s.WriteByte((byte)m.Places);
                break;
            case Choose m:
                s.WriteByte((byte)Kind.Choose);
                WriteInt(s, m.Revision);
                s.WriteByte((byte)m.Faction);
                WriteBool(s, m.Ready);
                s.WriteByte(m.Team);
                s.WriteByte(m.Color);
                break;
            case Sit m:
                s.WriteByte((byte)Kind.Sit);
                WriteString(s, m.Name);
                break;
            case StartMatch m:
                s.WriteByte((byte)Kind.Start);
                s.WriteByte(m.Round);
                s.WriteByte(m.You);
                WriteULong(s, m.Token);
                WriteInt(s, m.OwnFrom);
                WriteInt(s, m.Names.Count);
                foreach (var name in m.Names) WriteString(s, name);
                WriteInt(s, m.Setup.Length);
                s.Write(m.Setup);
                s.WriteByte(m.Host);
                WriteInt(s, m.Step);
                WriteBool(s, m.Fresh);
                WriteInt(s, m.Farms?.Length ?? 0);
                s.Write(m.Farms ?? Array.Empty<byte>());
                break;
            case Heirs m:
                s.WriteByte((byte)Kind.Heirs);
                WriteInt(s, m.Addresses.Count);
                foreach (var address in m.Addresses) WriteString(s, address);
                break;
            case StepBatch m:
                s.WriteByte((byte)Kind.Batch);
                s.WriteByte(m.Round);
                s.WriteByte(m.Player);
                WriteInt(s, m.Step);
                WriteCommands(s, m.Commands);
                break;
            case History m:
                s.WriteByte((byte)Kind.History);
                s.WriteByte(m.Round);
                WriteInt(s, m.FirstStep);
                WriteInt(s, m.Players);
                WriteInt(s, m.Steps.Count);
                foreach (var step in m.Steps)
                    for (int p = 0; p < m.Players; p++) WriteList(s, step[p]);
                break;
            case Recent m:
                s.WriteByte((byte)Kind.Recent);
                s.WriteByte(m.Round);
                WriteInt(s, m.Players.Count);
                foreach (var p in m.Players)
                {
                    s.WriteByte(p.Player);
                    WriteInt(s, p.First);
                    WriteInt(s, p.Lists.Length);
                    foreach (var list in p.Lists) WriteList(s, list);
                }
                break;
            case Checksum m:
                s.WriteByte((byte)Kind.Checksum);
                s.WriteByte(m.Round);
                s.WriteByte(m.Player);
                WriteInt(s, m.Tick);
                WriteULong(s, m.Hash);
                break;
            case DesyncFound m:
                s.WriteByte((byte)Kind.Desync);
                s.WriteByte(m.Round);
                WriteInt(s, m.Tick);
                break;
            case Leave:
                s.WriteByte((byte)Kind.Leave);
                break;
            case Ping m:
                s.WriteByte((byte)Kind.Ping);
                s.WriteByte(m.Round);
                WriteInt(s, m.Time);
                WriteInt(s, m.Rtt);
                WriteInt(s, m.Position);
                WriteInt(s, m.Need);
                break;
            case Pong m:
                s.WriteByte((byte)Kind.Pong);
                s.WriteByte(m.Round);
                WriteInt(s, m.Time);
                WriteInt(s, m.Position);
                break;
            case Status m:
                s.WriteByte((byte)Kind.Status);
                s.WriteByte(m.Round);
                WriteInt(s, m.Revision);
                WriteInt(s, m.LeadMs);
                WriteInt(s, m.PausedBy);
                WriteInt(s, m.PausedAt);
                WriteInt(s, m.ResumeInMs);
                WriteInt(s, m.PatienceMs);
                WriteInt(s, m.Players.Count);
                foreach (var p in m.Players)
                {
                    s.WriteByte((byte)p.State);
                    WriteInt(s, p.PingMs);
                    WriteInt(s, p.Progress);
                }
                break;
            case Ask m:
                s.WriteByte((byte)Kind.Ask);
                s.WriteByte((byte)m.Wish);
                break;
            case Say m:
                s.WriteByte((byte)Kind.Say);
                s.WriteByte(m.Player);
                WriteBool(s, m.Team);
                WriteString(s, m.Name);
                WriteString(s, m.Text);
                break;
            case Mark m:
                s.WriteByte((byte)Kind.Mark);
                s.WriteByte(m.Round);
                s.WriteByte(m.Player);
                s.WriteByte((byte)m.Kind);
                WriteInt(s, m.X);
                WriteInt(s, m.Y);
                break;
            case Picked m:
                s.WriteByte((byte)Kind.Picked);
                s.WriteByte(m.Round);
                s.WriteByte(m.Player);
                s.WriteByte((byte)m.Kind);
                WriteInt(s, m.Ids.Count);
                foreach (int id in m.Ids) WriteInt(s, id);
                break;
            default:
                throw new ArgumentException($"Okänt meddelande {message.GetType().Name}");
        }
        return s.ToArray();
    }

    /// <summary>Läser ett meddelande. Kastar InvalidDataException om det är trasigt, aldrig något annat.</summary>
    public static NetMessage Decode(byte[] data)
    {
        try
        {
            using var s = new MemoryStream(data, writable: false);
            var message = Read(s);
            // Ett Hello eller Goodbye från en annan version kan ha mer på slutet. Början räcker för att säga vad som är fel.
            bool other = message is Goodbye || (message is Hello h && h.Protocol != ProtocolVersion);
            if (s.Position != s.Length && !other) throw new InvalidDataException("Skräp efter meddelandet");
            return message;
        }
        catch (Exception e) when (e is EndOfStreamException or ArgumentException or OverflowException)
        {
            throw new InvalidDataException("Trasigt meddelande", e);
        }
    }

    private static NetMessage Read(MemoryStream s)
    {
        var kind = (Kind)ReadByte(s);
        switch (kind)
        {
            case Kind.Hello:
            {
                foreach (byte b in Magic)
                    if (ReadByte(s) != b) throw new InvalidDataException("Inte ett Hallonkriget");
                int protocol = ReadInt(s);
                string version = protocol >= FirstWithVersion ? ReadVersion(s) : "";
                if (protocol != ProtocolVersion) return new Hello(protocol, 0, 0, "", 0, 0) { Version = version };
                return new Hello(protocol, ReadInt(s), ReadULong(s), ReadString(s), ReadULong(s), ReadCount(s, int.MaxValue)) { Version = version };
            }
            case Kind.HostVersion:
                return new HostVersion(ReadVersion(s));
            case Kind.Goodbye:
                return new Goodbye((GoodbyeReason)ReadByte(s));
            case Kind.Lobby:
            {
                byte round = ReadByte(s);
                int revision = ReadInt(s), you = ReadInt(s);
                string map = ReadString(s);
                int max = ReadInt(s);
                var slots = new LobbySlot[ReadCount(s, Lockstep.MaxSeats)];
                for (int i = 0; i < slots.Length; i++)
                    slots[i] = new LobbySlot(ReadString(s), ReadEnum<SlotKind>(s), ReadEnum<Faction>(s), ReadEnum<Difficulty>(s), ReadBool(s), ReadByte(s), ReadByte(s), ReadInt(s));
                if (you < 0 || you >= slots.Length) throw new InvalidDataException("Mottagaren finns inte i lobbyn");
                if (slots.Any(slot => slot.Shares < -1 || slot.Shares >= slots.Length || (slot.Shares >= 0 && slots[slot.Shares].Shares >= 0)))
                    throw new InvalidDataException("Någon delar en gård som inte finns");
                return new LobbyUpdate(revision, you, map, max, slots, ReadEnum<MatchStart>(s), ReadEnum<VictoryRule>(s), ReadInt(s), ReadEnum<SightRule>(s), ReadEnum<PlaceRule>(s)) { Round = round };
            }
            case Kind.Choose:
                return new Choose(ReadInt(s), ReadEnum<Faction>(s), ReadBool(s), ReadByte(s), ReadByte(s));
            case Kind.Sit:
                return new Sit(ReadString(s));
            case Kind.Start:
            {
                byte round = ReadByte(s), you = ReadByte(s);
                ulong token = ReadULong(s);
                int ownFrom = ReadCount(s, int.MaxValue);
                var names = new string[ReadCount(s, Lockstep.MaxSeats)];
                for (int i = 0; i < names.Length; i++) names[i] = ReadString(s);
                var setup = new byte[ReadCount(s, s.Length - s.Position)];
                s.ReadExactly(setup);
                byte host = ReadByte(s);
                if (you >= names.Length || host >= names.Length) throw new InvalidDataException("Spelaren finns inte i matchen");
                int step = ReadCount(s, MaxStep);
                bool fresh = ReadBool(s);
                var farms = new byte[ReadCount(s, Lockstep.MaxSeats)];
                s.ReadExactly(farms);
                if (farms.Length != 0 && farms.Length != names.Length) throw new InvalidDataException("Alla platser har inte en gård");
                return new StartMatch(you, token, ownFrom, names, setup, host, step, fresh, farms.Length == 0 ? null : farms) { Round = round };
            }
            case Kind.Heirs:
            {
                var addresses = new string[ReadCount(s, Lockstep.MaxSeats)];
                for (int i = 0; i < addresses.Length; i++) addresses[i] = ReadString(s);
                return new Heirs(addresses);
            }
            case Kind.Batch:
            {
                byte round = ReadByte(s), player = ReadByte(s);
                int step = ReadCount(s, MaxStep);
                return new StepBatch(player, step, ReadCommands(s, ReadInt(s), player, step)) { Round = round };
            }
            case Kind.History:
            {
                byte round = ReadByte(s);
                int first = ReadCount(s, MaxStep), players = ReadCount(s, Lockstep.MaxSeats);
                var steps = new List<Command[]?[]>();
                // Historien får inte gå förbi det sista steget en match kan nå.
                int count = ReadCount(s, Math.Min(s.Length, (long)Lockstep.LastStep + 1 - first));
                for (int i = 0; i < count; i++)
                {
                    var step = new Command[]?[players];
                    for (int p = 0; p < players; p++) step[p] = ReadList(s, (byte)p, first + i);
                    steps.Add(step);
                }
                return new History(first, players, steps) { Round = round };
            }
            case Kind.Recent:
            {
                byte round = ReadByte(s);
                var players = new RecentLists[ReadCount(s, Lockstep.MaxSeats)];
                for (int i = 0; i < players.Length; i++)
                {
                    byte player = ReadByte(s);
                    int first = ReadCount(s, MaxStep);
                    var lists = new Command[]?[ReadCount(s, 64)];
                    for (int k = 0; k < lists.Length; k++) lists[k] = ReadList(s, player, first + k);
                    players[i] = new RecentLists(player, first, lists);
                }
                return new Recent(players) { Round = round };
            }
            case Kind.Checksum:
            {
                byte round = ReadByte(s);
                return new Checksum(ReadByte(s), ReadInt(s), ReadULong(s)) { Round = round };
            }
            case Kind.Desync:
            {
                byte round = ReadByte(s);
                return new DesyncFound(ReadInt(s)) { Round = round };
            }
            case Kind.Leave:
                return new Leave();
            case Kind.Ping:
            {
                byte round = ReadByte(s);
                return new Ping(ReadInt(s), ReadInt(s), ReadInt(s), ReadInt(s)) { Round = round };
            }
            case Kind.Pong:
            {
                byte round = ReadByte(s);
                return new Pong(ReadInt(s), ReadInt(s)) { Round = round };
            }
            case Kind.Status:
            {
                byte round = ReadByte(s);
                int revision = ReadInt(s), lead = ReadInt(s), pausedBy = ReadInt(s), pausedAt = ReadInt(s), resume = ReadInt(s), patience = ReadInt(s);
                var players = new PlayerLink[ReadCount(s, Lockstep.MaxSeats)];
                for (int i = 0; i < players.Length; i++) players[i] = new PlayerLink(ReadEnum<LinkState>(s), ReadInt(s), ReadInt(s));
                return new Status(revision, lead, pausedBy, pausedAt, resume, patience, players) { Round = round };
            }
            case Kind.Ask:
                return new Ask(ReadEnum<Wish>(s));
            case Kind.Say:
                return new Say(ReadByte(s), ReadBool(s), ReadString(s), ReadString(s, 4 * MaxTextLength));
            case Kind.Mark:
            {
                byte round = ReadByte(s);
                return new Mark(ReadByte(s), ReadEnum<MarkKind>(s), ReadInt(s), ReadInt(s)) { Round = round };
            }
            case Kind.Picked:
            {
                byte round = ReadByte(s), player = ReadByte(s);
                var what = ReadEnum<PickKind>(s);
                var ids = new int[ReadCount(s, MaxPicked)];
                for (int i = 0; i < ids.Length; i++) ids[i] = ReadInt(s);
                return new Picked(player, what, ids) { Round = round };
            }
            default:
                throw new InvalidDataException($"Okänt meddelande {(byte)kind}");
        }
    }

    // ---- Delarna ----

    private static void WriteCommands(Stream s, Command[] commands)
    {
        WriteInt(s, commands.Length);
        foreach (var c in commands) CommandCodec.Write(s, c);
    }

    /// <summary>En lista, eller -1 när den saknas.</summary>
    private static void WriteList(Stream s, Command[]? commands)
    {
        if (commands is null) WriteInt(s, -1);
        else WriteCommands(s, commands);
    }

    private static Command[]? ReadList(MemoryStream s, byte player, int step) =>
        ReadInt(s) is >= 0 and var n ? ReadCommands(s, n, player, step) : null;

    /// <summary>Kommandona ska vara spelarens egna och gälla steget.</summary>
    private static Command[] ReadCommands(MemoryStream s, int count, byte player, int step)
    {
        if (count == 0) return Array.Empty<Command>();
        if (count is < 0 or > MaxCommandsPerBatch || count > s.Length - s.Position) throw new InvalidDataException("Orimligt många kommandon");
        var commands = new Command[count];
        for (int i = 0; i < count; i++)
        {
            commands[i] = CommandCodec.Read(s);
            if (commands[i].Player != player || commands[i].Tick != step)
                throw new InvalidDataException("Kommandot hör inte till steget");
        }
        return commands;
    }

    private static void WriteInt(Stream s, int value)
    {
        uint zigzag = (uint)((value << 1) ^ (value >> 31));
        while (zigzag >= 0x80)
        {
            s.WriteByte((byte)(zigzag | 0x80));
            zigzag >>= 7;
        }
        s.WriteByte((byte)zigzag);
    }

    private static int ReadInt(Stream s)
    {
        uint result = 0;
        for (int shift = 0; shift <= 28; shift += 7)
        {
            byte b = ReadByte(s);
            result |= (uint)(b & 0x7F) << shift;
            if ((b & 0x80) == 0) return (int)(result >> 1) ^ -(int)(result & 1);
        }
        throw new InvalidDataException("För lång varint");
    }

    private static int ReadCount(Stream s, long max)
    {
        int n = ReadInt(s);
        return n >= 0 && n <= max ? n : throw new InvalidDataException($"Orimligt antal {n}");
    }

    private static T ReadEnum<T>(Stream s) where T : struct, Enum
    {
        var value = (T)Enum.ToObject(typeof(T), ReadByte(s));
        return Enum.IsDefined(value) ? value : throw new InvalidDataException($"Okänt värde för {typeof(T).Name}");
    }

    private static void WriteBool(Stream s, bool value) => s.WriteByte(value ? (byte)1 : (byte)0);

    private static bool ReadBool(Stream s) => ReadByte(s) != 0;

    private static byte ReadByte(Stream s)
    {
        int b = s.ReadByte();
        return b >= 0 ? (byte)b : throw new EndOfStreamException();
    }

    private static void WriteULong(Stream s, ulong v)
    {
        for (int i = 0; i < 8; i++) s.WriteByte((byte)(v >> (8 * i)));
    }

    private static ulong ReadULong(Stream s)
    {
        ulong v = 0;
        for (int i = 0; i < 8; i++) v |= (ulong)ReadByte(s) << (8 * i);
        return v;
    }

    private static void WriteString(Stream s, string text)
    {
        var bytes = Encoding.UTF8.GetBytes(text);
        WriteInt(s, bytes.Length);
        s.Write(bytes);
    }

    /// <summary>Visas för spelaren, så bara det som är en version får komma igenom. Annars tomt.</summary>
    private static string ReadVersion(Stream s) => GameVersion.Clean(ReadString(s)) ?? "";

    private static string ReadString(Stream s, int most = 200)
    {
        var bytes = new byte[ReadCount(s, most)];
        s.ReadExactly(bytes);
        return Encoding.UTF8.GetString(bytes);
    }
}
