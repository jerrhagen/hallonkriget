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
    TakenOver = 6,
    HostLeft = 7,
    Removed = 8,
    BadMessage = 9,
    LostContact = 10,
    MatchStopped = 11,
    OtherVersion = 12,
}

public enum SlotKind : byte
{
    Human,
    Computer,
}

/// <summary>En plats i lobbyn. Platsens nummer blir spelarens nummer i matchen.</summary>
public sealed record LobbySlot(string Name, SlotKind Kind, Faction Faction, Difficulty Difficulty, bool Ready);

public abstract record NetMessage;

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

/// <summary>Hela lobbyn. Revision ökar, så att en gammal lobby som kommer sent inte skriver över en ny.</summary>
public sealed record LobbyUpdate(int Revision, int You, string MapId, int MaxPlayers, IReadOnlyList<LobbySlot> Slots, MatchStart Start = MatchStart.Normal,
    VictoryRule Victory = VictoryRule.ThicketOrStores) : NetMessage;

public sealed record Choose(int Revision, Faction Faction, bool Ready) : NetMessage;

/// <summary>
/// Matchen börjar, eller fortsätter för den som återansluter. Setup är en tom reprisfil: frö, karta,
/// spelare, regelversion och speldatans kontrollsumma. OwnFrom är första steget där värden saknar
/// mottagarens egna kommandon. Host är värdens spelarnummer och Step första steget den inte har kört: är det en ny värd
/// skickar mottagaren alla listor den har från det steget.
/// </summary>
public sealed record StartMatch(byte You, ulong Token, int OwnFrom, IReadOnlyList<string> Names, byte[] Setup, byte Host = 0, int Step = 0) : NetMessage;

/// <summary>
/// Spelarnas adresser, i nummerordning, som värden ser dem. Försvinner värden ansluter de andra till den första av dem.
/// Tom för datorn, för värden själv och för den som inte går att nå.
/// </summary>
public sealed record Heirs(IReadOnlyList<string> Addresses) : NetMessage;

/// <summary>En spelares alla kommandon för ett steg, oftast inga.</summary>
public sealed record StepBatch(byte Player, int Step, Command[] Commands) : NetMessage;

/// <summary>Steg som den som återansluter saknar. Batches[steg][spelare], null där värden inte har något.</summary>
public sealed record History(int FirstStep, int Players, IReadOnlyList<Command[]?[]> Steps) : NetMessage;

public sealed record Checksum(byte Player, int Tick, ulong Hash) : NetMessage;

/// <summary>Någon har sett att spelen gått isär. Alla stannar.</summary>
public sealed record DesyncFound(int Tick) : NetMessage;

/// <summary>Spelaren slutar med flit. Datorn tar över gården genast.</summary>
public sealed record Leave : NetMessage;

/// <summary>
/// Meddelandena som byte. Första byten är slaget. Heltal är zigzag-varint, kontrollsummor åtta byte och
/// kommandon skrivs med CommandCodec, som i reprisfilerna. Hello börjar alltid med "HKNET", protokollversionen
/// och spelets version, och HostVersion och Goodbye ändras aldrig, så att två versioner av spelet kan säga nej till varandra.
/// </summary>
public static class NetCodec
{
    /// <summary>Höjs när meddelandena eller låstegsreglerna ändras.</summary>
    public const int ProtocolVersion = 5;

    /// <summary>Från och med det här protokollet står spelets version i Hello, och klienten förstår HostVersion.</summary>
    public const int FirstWithVersion = 4;

    public const int MaxNameLength = 20;
    private const int MaxCommandsPerBatch = 20_000;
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
                }
                s.WriteByte((byte)m.Start);
                s.WriteByte((byte)m.Victory);
                break;
            case Choose m:
                s.WriteByte((byte)Kind.Choose);
                WriteInt(s, m.Revision);
                s.WriteByte((byte)m.Faction);
                WriteBool(s, m.Ready);
                break;
            case StartMatch m:
                s.WriteByte((byte)Kind.Start);
                s.WriteByte(m.You);
                WriteULong(s, m.Token);
                WriteInt(s, m.OwnFrom);
                WriteInt(s, m.Names.Count);
                foreach (var name in m.Names) WriteString(s, name);
                WriteInt(s, m.Setup.Length);
                s.Write(m.Setup);
                s.WriteByte(m.Host);
                WriteInt(s, m.Step);
                break;
            case Heirs m:
                s.WriteByte((byte)Kind.Heirs);
                WriteInt(s, m.Addresses.Count);
                foreach (var address in m.Addresses) WriteString(s, address);
                break;
            case StepBatch m:
                s.WriteByte((byte)Kind.Batch);
                s.WriteByte(m.Player);
                WriteInt(s, m.Step);
                WriteCommands(s, m.Commands);
                break;
            case History m:
                s.WriteByte((byte)Kind.History);
                WriteInt(s, m.FirstStep);
                WriteInt(s, m.Players);
                WriteInt(s, m.Steps.Count);
                foreach (var step in m.Steps)
                    for (int p = 0; p < m.Players; p++)
                    {
                        // -1 betyder att värden inte har något från spelaren för steget.
                        if (step[p] is { } commands) WriteCommands(s, commands);
                        else WriteInt(s, -1);
                    }
                break;
            case Checksum m:
                s.WriteByte((byte)Kind.Checksum);
                s.WriteByte(m.Player);
                WriteInt(s, m.Tick);
                WriteULong(s, m.Hash);
                break;
            case DesyncFound m:
                s.WriteByte((byte)Kind.Desync);
                WriteInt(s, m.Tick);
                break;
            case Leave:
                s.WriteByte((byte)Kind.Leave);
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
            // Ett Hello från en annan version kan ha mer på slutet. Det räcker att veta att versionen är en annan.
            bool other = message is Hello h && h.Protocol != ProtocolVersion;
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
                int revision = ReadInt(s), you = ReadInt(s);
                string map = ReadString(s);
                int max = ReadInt(s);
                var slots = new LobbySlot[ReadCount(s, 8)];
                for (int i = 0; i < slots.Length; i++)
                    slots[i] = new LobbySlot(ReadString(s), ReadEnum<SlotKind>(s), ReadEnum<Faction>(s), ReadEnum<Difficulty>(s), ReadBool(s));
                if (you < 0 || you >= slots.Length) throw new InvalidDataException("Mottagaren finns inte i lobbyn");
                return new LobbyUpdate(revision, you, map, max, slots, ReadEnum<MatchStart>(s), ReadEnum<VictoryRule>(s));
            }
            case Kind.Choose:
                return new Choose(ReadInt(s), ReadEnum<Faction>(s), ReadBool(s));
            case Kind.Start:
            {
                byte you = ReadByte(s);
                ulong token = ReadULong(s);
                int ownFrom = ReadCount(s, int.MaxValue);
                var names = new string[ReadCount(s, 8)];
                for (int i = 0; i < names.Length; i++) names[i] = ReadString(s);
                var setup = new byte[ReadCount(s, s.Length - s.Position)];
                s.ReadExactly(setup);
                byte host = ReadByte(s);
                if (you >= names.Length || host >= names.Length) throw new InvalidDataException("Spelaren finns inte i matchen");
                return new StartMatch(you, token, ownFrom, names, setup, host, ReadCount(s, int.MaxValue / Lockstep.TicksPerStep));
            }
            case Kind.Heirs:
            {
                var addresses = new string[ReadCount(s, 8)];
                for (int i = 0; i < addresses.Length; i++) addresses[i] = ReadString(s);
                return new Heirs(addresses);
            }
            case Kind.Batch:
            {
                byte player = ReadByte(s);
                int step = ReadCount(s, Lockstep.LastStep);
                return new StepBatch(player, step, ReadCommands(s, ReadInt(s), player, step));
            }
            case Kind.History:
            {
                int first = ReadCount(s, Lockstep.LastStep), players = ReadCount(s, 8);
                var steps = new List<Command[]?[]>();
                // Historien får inte gå förbi det sista steget en match kan nå.
                int count = ReadCount(s, Math.Min(s.Length, (long)Lockstep.LastStep + 1 - first));
                for (int i = 0; i < count; i++)
                {
                    var step = new Command[]?[players];
                    for (int p = 0; p < players; p++)
                    {
                        int n = ReadInt(s);
                        if (n >= 0) step[p] = ReadCommands(s, n, (byte)p, first + i);
                    }
                    steps.Add(step);
                }
                return new History(first, players, steps);
            }
            case Kind.Checksum:
                return new Checksum(ReadByte(s), ReadInt(s), ReadULong(s));
            case Kind.Desync:
                return new DesyncFound(ReadInt(s));
            case Kind.Leave:
                return new Leave();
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

    /// <summary>Kommandona ska vara spelarens egna och gälla stegets första tick.</summary>
    private static Command[] ReadCommands(MemoryStream s, int count, byte player, int step)
    {
        if (count == 0) return Array.Empty<Command>();
        if (count is < 0 or > MaxCommandsPerBatch || count > s.Length - s.Position) throw new InvalidDataException("Orimligt många kommandon");
        var commands = new Command[count];
        for (int i = 0; i < count; i++)
        {
            commands[i] = CommandCodec.Read(s);
            if (commands[i].Player != player || commands[i].Tick != step * Lockstep.TicksPerStep)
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

    private static string ReadString(Stream s)
    {
        var bytes = new byte[ReadCount(s, 200)];
        s.ReadExactly(bytes);
        return Encoding.UTF8.GetString(bytes);
    }
}
