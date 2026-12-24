using System.Net;
using System.Net.Sockets;
using System.Text;

namespace Hallonkriget.Net;

/// <summary>Någonstans där en värd kan finnas: ett ip-nummer eller ett namn, och porten.</summary>
public readonly record struct Place(string Address, int Port)
{
    public override string ToString() => Port == NetSession.DefaultPort ? Address : Address.Contains(':') ? $"[{Address}]:{Port}" : $"{Address}:{Port}";
}

public enum InviteProblem : byte
{
    None,

    /// <summary>Det finns varken en kod eller en adress i texten.</summary>
    Nothing,

    /// <summary>En kod som inte är hel, eller där något tecken är fel.</summary>
    Broken,

    /// <summary>En kod från ett nyare spel.</summary>
    Newer,
}

/// <summary>
/// En inbjudan att klistra in i en chatt: "HALLON-0F4X2-…". Koden innehåller värdens adresser (den utifrån, den i hemmet och
/// den på ett privat nät som Tailscale) och porten, och ingenting annat. Den som ansluter provar alla på en gång, så samma
/// kod fungerar för den som sitter i rummet bredvid och för den som sitter i en annan stad.
///
/// Bokstäverna är Crockfords 32: inga I, L, O eller U, så koden går att läsa upp i telefon. Sist ligger en kontrollsumma.
/// </summary>
public static class Invite
{
    public const string Start = "HALLON-";
    public const int MaxAddresses = 4;
    private const int Version = 1, GroupLength = 5;
    private const string Letters = "0123456789ABCDEFGHJKMNPQRSTVWXYZ";

    /// <summary>Koden för adresserna, som ska vara ip-nummer av den vanliga sorten. De som inte är det hoppas över. Tom om ingen är kvar.</summary>
    public static string Write(IEnumerable<string> addresses, int port)
    {
        var bytes = new List<byte> { 0, (byte)(port >> 8), (byte)port };
        int count = 0;
        foreach (string address in addresses.Distinct())
        {
            if (count == MaxAddresses || !IPAddress.TryParse(address, out var ip) || ip.AddressFamily != AddressFamily.InterNetwork) continue;
            bytes.AddRange(ip.GetAddressBytes());
            count++;
        }
        if (count == 0) return "";
        bytes[0] = (byte)(Version << 4 | count);
        bytes.Add(Check(bytes));

        var code = new StringBuilder(Start);
        int written = 0, bits = 0, held = 0;
        void Put(int letter)
        {
            if (written > 0 && written % GroupLength == 0) code.Append('-');
            code.Append(Letters[letter]);
            written++;
        }
        foreach (byte b in bytes)
        {
            held = held << 8 | b;
            for (bits += 8; bits >= 5; bits -= 5) Put(held >> (bits - 5) & 31);
            held &= (1 << bits) - 1;
        }
        if (bits > 0) Put(held << (5 - bits) & 31);
        return code.ToString();
    }

    /// <summary>
    /// Var värden kan finnas, enligt det någon har klistrat in: en hel chattrad med en kod i, eller bara en adress, med eller
    /// utan ":port".
    /// </summary>
    public static (IReadOnlyList<Place> Places, InviteProblem Problem) Read(string text)
    {
        text = text.Trim();
        int at = text.IndexOf(Start, StringComparison.OrdinalIgnoreCase);
        if (at >= 0) return ReadCode(text[(at + Start.Length)..]);
        // Någon kan ha skrivit "adressen är 81.2.3.4:7958". Det sista ordet som ser ut som en adress gäller.
        var word = text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).LastOrDefault(w => w.IndexOfAny(new[] { '.', ':' }) > 0 && w.Any(char.IsLetterOrDigit)) ?? "";
        if (word == "" && text.Length > 0 && !text.Any(char.IsWhiteSpace)) word = text;
        word = word.Trim('"', '\'', '(', ')', ',', ';', '<', '>', '.', '!');
        return word == "" ? (Array.Empty<Place>(), InviteProblem.Nothing) : (new[] { ReadAddress(word) }, InviteProblem.None);
    }

    /// <summary>En adress som någon har skrivit, med eller utan port.</summary>
    public static Place ReadAddress(string address)
    {
        address = address.Trim();
        // [2001:db8::1]:7958
        if (address.StartsWith('[') && address.IndexOf(']') is > 0 and var end)
            return new Place(address[1..end], PortIn(address[(end + 1)..].TrimStart(':')) ?? NetSession.DefaultPort);
        int colon = address.IndexOf(':');
        // Fler än ett kolon är ett ip-nummer av den nya sorten, utan port.
        if (colon >= 0 && colon == address.LastIndexOf(':') && PortIn(address[(colon + 1)..]) is { } port) return new Place(address[..colon], port);
        return new Place(address, NetSession.DefaultPort);
    }

    private static int? PortIn(string text) => int.TryParse(text, out int port) && port is > 0 and < 65536 ? port : null;

    private static (IReadOnlyList<Place>, InviteProblem) ReadCode(string text)
    {
        var bytes = new List<byte>();
        int bits = 0, held = 0;
        foreach (char c in text)
        {
            if (c == '-') continue;
            int value = char.ToUpperInvariant(c) switch { 'O' => 0, 'I' or 'L' => 1, var letter => Letters.IndexOf(letter) };
            if (value < 0) break;
            held = held << 5 | value;
            bits += 5;
            if (bits < 8) continue;
            bits -= 8;
            bytes.Add((byte)(held >> bits));
            held &= (1 << bits) - 1;
        }
        var none = Array.Empty<Place>();
        if (bytes.Count == 0) return (none, InviteProblem.Broken);
        int version = bytes[0] >> 4, count = bytes[0] & 15, length = 3 + 4 * count;
        if (version > Version) return (none, InviteProblem.Newer);
        // Står det ett ord direkt efter koden kan några av dess bokstäver ha kommit med. De ligger efter kontrollsumman.
        if (version == 0 || count is 0 or > MaxAddresses || bytes.Count <= length || Check(bytes.GetRange(0, length)) != bytes[length]) return (none, InviteProblem.Broken);
        int port = bytes[1] << 8 | bytes[2];
        if (port == 0) return (none, InviteProblem.Broken);
        return (Enumerable.Range(0, count).Select(i => new Place(string.Join('.', bytes.GetRange(3 + 4 * i, 4)), port)).ToArray(), InviteProblem.None);
    }

    /// <summary>CRC-8: hittar alla enstaka fel och nästan alla andra.</summary>
    private static byte Check(IReadOnlyList<byte> bytes)
    {
        int crc = 0xFF;
        foreach (byte b in bytes)
        {
            crc ^= b;
            for (int i = 0; i < 8; i++) crc = (crc & 0x80) != 0 ? (crc << 1 ^ 0x07) & 0xFF : crc << 1;
        }
        return (byte)crc;
    }
}

/// <summary>Vad en adress säger om vägen dit.</summary>
public enum AddressKind : byte
{
    /// <summary>En adress på internet, eller ett namn.</summary>
    Public,

    /// <summary>Gäller bara i det egna hemmet: 192.168, 10 och 172.16–31.</summary>
    Home,

    /// <summary>100.64–127: Tailscale på en egen dator. Som routerns yttre adress betyder det att bredbandsleverantören delar den mellan flera kunder.</summary>
    Shared,

    /// <summary>Den här datorn.</summary>
    Self,
}

public static class Addresses
{
    public static AddressKind KindOf(string address)
    {
        if (address == "localhost") return AddressKind.Self;
        if (!IPAddress.TryParse(address, out var ip)) return AddressKind.Public;
        if (IPAddress.IsLoopback(ip)) return AddressKind.Self;
        if (ip.IsIPv4MappedToIPv6) ip = ip.MapToIPv4();
        if (ip.AddressFamily == AddressFamily.InterNetworkV6) return ip.IsIPv6LinkLocal || ip.IsIPv6UniqueLocal ? AddressKind.Home : AddressKind.Public;
        var b = ip.GetAddressBytes();
        if (b[0] == 100 && b[1] is >= 64 and < 128) return AddressKind.Shared;
        return b[0] == 10 || (b[0] == 192 && b[1] == 168) || (b[0] == 172 && b[1] is >= 16 and < 32) || (b[0] == 169 && b[1] == 254) ? AddressKind.Home : AddressKind.Public;
    }

    /// <summary>Sitter adresserna på samma hemnät? De tre första talen brukar vara lika då.</summary>
    public static bool SameNetwork(string a, string b) => a.LastIndexOf('.') is > 0 and var dot && b.StartsWith(a[..(dot + 1)], StringComparison.Ordinal);
}
