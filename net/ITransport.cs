namespace Hallonkriget.Net;

public enum TransportEventKind : byte
{
    Connected,
    Disconnected,
    Message,
}

/// <summary>Något som hände på nätet. Peer är ett nummer per anslutning; samma dator får ett nytt när den återansluter.</summary>
public readonly record struct TransportEvent(TransportEventKind Kind, int Peer, byte[] Data);

/// <summary>
/// Det låstegslogiken behöver av nätet: hela meddelanden som kommer fram så länge anslutningen står, och en genväg för
/// det som är till ingen nytta om det kommer sent.
/// Ordningen spelar ingen roll, det klarar protokollet. En värd har en peer per klient, en klient
/// har bara peer 0, som är värden.
/// </summary>
public interface ITransport : IDisposable
{
    public const int HostPeer = 0;

    /// <summary>Klienten ansluter, eller återansluter, till värden. Svaret kommer som Connected eller Disconnected.</summary>
    void Connect();

    /// <summary>Skickar ett meddelande. Finns inte anslutningen händer ingenting.</summary>
    void Send(int peer, byte[] data);

    /// <summary>
    /// Skickar ett meddelande en gång, utan kvittens. Det kommer fram fort eller inte alls, och kan komma i fel ordning.
    /// </summary>
    void SendFast(int peer, byte[] data);

    /// <summary>Kopplar ner när det som redan skickats har kommit fram.</summary>
    void Disconnect(int peer);

    /// <summary>Adressen den andra sidan har på nätet, sedd härifrån, eller "" om den inte är känd.</summary>
    string AddressOf(int peer);

    /// <summary>Nästa händelse, eller false när inget mer har kommit.</summary>
    bool TryReceive(out TransportEvent e);
}

/// <summary>
/// Vägen till en ny värd när den första försvinner. Spelaren som tar över öppnar en egen port, och de andra
/// ansluter till adressen som den gamla värden såg. Porten räknas ut av spelarens nummer, så att två spel på samma
/// dator inte vill ha samma.
/// </summary>
public interface IHeirs
{
    /// <summary>Börjar ta emot anslutningar. Kastar InvalidOperationException om det inte går.</summary>
    ITransport OpenHost(int player);

    /// <summary>En klient till spelaren på adressen. Anslutningen görs med Connect.</summary>
    ITransport ClientTo(string address, int player);
}

/// <summary>Ett nät där ingen finns, för den som inte kan öppna sin port och spelar vidare ensam.</summary>
internal sealed class NoTransport : ITransport
{
    public void Connect() { }
    public void Send(int peer, byte[] data) { }
    public void SendFast(int peer, byte[] data) { }
    public void Disconnect(int peer) { }
    public string AddressOf(int peer) => "";

    public bool TryReceive(out TransportEvent e)
    {
        e = default;
        return false;
    }

    public void Dispose() { }
}
