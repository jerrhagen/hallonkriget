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
/// Det låstegslogiken behöver av nätet: hela meddelanden som kommer fram så länge anslutningen står.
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

    /// <summary>Kopplar ner när det som redan skickats har kommit fram.</summary>
    void Disconnect(int peer);

    /// <summary>Nästa händelse, eller false när inget mer har kommit.</summary>
    bool TryReceive(out TransportEvent e);
}
