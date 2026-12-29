using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Threading.Tasks;
using Godot;
using Hallonkriget.Net;

namespace Hallonkriget.Game.Net;

/// <summary>
/// Transporten över nätet, med ENet över UDP: en kanal med pålitliga paket i ordning och en där paketen skickas en gång och
/// kommer fram fort eller inte alls. Värden öppnar en port, klienterna ansluter till den. En klient kan ha flera adresser till
/// samma värd (i hemmet, utifrån) och tar den som svarar först. Allt sker i anropen härifrån, så sessionen måste uppdateras
/// varje bildruta.
/// </summary>
public sealed class EnetTransport : ITransport
{
    private const int MaxClients = 16;
    private const int Reliable = 0, Fast = 1, Channels = 2;

    // Så länge får den andra sidan vara tyst innan förbindelsen räknas som bruten, i millisekunder.
    private const int TimeoutLimit = 32, TimeoutMin = 5_000, TimeoutMax = 10_000;
    private const int ConnectTimeoutMin = 3_000, ConnectTimeoutMax = 5_000;

    private readonly IReadOnlyList<Place> _places;
    private readonly bool _isHost;
    private readonly Dictionary<ulong, int> _numbers = new();
    private readonly Dictionary<int, ENetPacketPeer> _peers = new();
    private readonly Queue<TransportEvent> _queued = new();

    /// <summary>Ett försök för varje plats, tills en av dem svarar. Godot klarar bara en utgående förbindelse åt gången i var och en.</summary>
    private readonly List<ENetConnection> _calling = new();
    private Task<List<Place>>? _lookup;
    private ENetConnection? _connection;
    private int _nextNumber = 1;

    /// <summary>Det som stängs när den här gör det: porten i routern, för en värd.</summary>
    public IDisposable? Along { get; set; }

    /// <summary>Namnen i adresserna gick inte att slå upp, senast vi försökte.</summary>
    public bool Unknown { get; private set; }

    private EnetTransport(IReadOnlyList<Place> places, bool isHost) => (_places, _isHost) = (places, isHost);

    /// <summary>Öppnar porten. Kastar InvalidOperationException om det inte går, till exempel om den är upptagen.</summary>
    public static EnetTransport Host(int port = NetSession.DefaultPort)
    {
        var t = new EnetTransport(Array.Empty<Place>(), true) { _connection = new ENetConnection() };
        var error = t._connection.CreateHostBound("*", port, MaxClients, Channels);
        if (error != Error.Ok) throw new InvalidOperationException($"Porten {port} går inte att öppna ({error})");
        return t;
    }

    /// <summary>En klient. Anslutningen görs när sessionen anropar Connect.</summary>
    public static EnetTransport Client(IReadOnlyList<Place> places) => new(places, false);

    public void Connect()
    {
        if (_isHost) return;
        Forget();
        // Ett namn kan ta sekunder att slå upp. Det görs vid sidan av, så att fönstret inte fryser.
        _lookup = _places.All(p => IPAddress.TryParse(p.Address, out _)) ? Task.FromResult(_places.ToList()) : Background.Run(LookUp);
    }

    private List<Place> LookUp()
    {
        var found = new List<Place>();
        foreach (var place in _places)
        {
            if (IPAddress.TryParse(place.Address, out _))
            {
                found.Add(place);
                continue;
            }
            try
            {
                var all = Dns.GetHostAddresses(place.Address);
                if ((all.FirstOrDefault(a => a.AddressFamily == AddressFamily.InterNetwork) ?? all.FirstOrDefault()) is { } address) found.Add(place with { Address = address.ToString() });
            }
            catch (Exception e) when (e is SocketException or ArgumentException)
            {
                // Finns inte. De andra platserna provas ändå.
            }
        }
        return found;
    }

    private void Call(List<Place> places)
    {
        Unknown = places.Count == 0;
        foreach (var place in places)
        {
            var call = new ENetConnection();
            if (call.CreateHost(1, Channels) != Error.Ok) continue;
            if (call.ConnectToHost(place.Address, place.Port, Channels) is { } peer)
            {
                peer.SetTimeout(TimeoutLimit, ConnectTimeoutMin, ConnectTimeoutMax);
                _calling.Add(call);
            }
            else call.Destroy();
        }
        if (_calling.Count == 0) _queued.Enqueue(new TransportEvent(TransportEventKind.Disconnected, ITransport.HostPeer, Array.Empty<byte>()));
    }

    /// <summary>Den plats som svarar först gäller, och de andra läggs på.</summary>
    private bool TryAnswer(out TransportEvent e)
    {
        e = default;
        for (int i = 0; i < _calling.Count; i++)
        {
            var result = _calling[i].Service(0);
            switch ((ENetConnection.EventType)result[0].AsInt64())
            {
                case ENetConnection.EventType.Connect:
                    var peer = (ENetPacketPeer)result[1].AsGodotObject();
                    _connection = _calling[i];
                    _calling.RemoveAt(i);
                    HangUp();
                    Tune(peer);
                    Remember(peer, ITransport.HostPeer);
                    e = new TransportEvent(TransportEventKind.Connected, ITransport.HostPeer, Array.Empty<byte>());
                    return true;
                case ENetConnection.EventType.Disconnect:
                    _calling[i].Destroy();
                    _calling.RemoveAt(i--);
                    if (_calling.Count > 0) break;
                    e = new TransportEvent(TransportEventKind.Disconnected, ITransport.HostPeer, Array.Empty<byte>());
                    return true;
            }
        }
        return false;
    }

    private void HangUp()
    {
        foreach (var call in _calling) call.Destroy();
        _calling.Clear();
    }

    private static void Tune(ENetPacketPeer peer)
    {
        peer.SetTimeout(TimeoutLimit, TimeoutMin, TimeoutMax);
        // ENet låter annars bli att skicka en del av de okvitterade paketen när nätet är ojämnt, just när de behövs.
        peer.ThrottleConfigure(5_000, 2, 0);
    }

    public void Send(int peer, byte[] data) => Send(peer, data, Reliable, (int)ENetPacketPeer.FlagReliable);

    public void SendFast(int peer, byte[] data) => Send(peer, data, Fast, (int)ENetPacketPeer.FlagUnsequenced);

    private void Send(int peer, byte[] data, int channel, int flag)
    {
        if (_connection is null || !_peers.TryGetValue(peer, out var p)) return;
        p.Send(channel, data, flag);
        // Annars ligger paketet kvar till nästa bildruta.
        _connection.Flush();
    }

    public void Disconnect(int peer)
    {
        if (_peers.TryGetValue(peer, out var p)) p.PeerDisconnectLater();
    }

    public string AddressOf(int peer) => _peers.TryGetValue(peer, out var p) ? p.GetRemoteAddress() : "";

    public bool TryReceive(out TransportEvent e)
    {
        if (_queued.TryDequeue(out e)) return true;
        if (_lookup is { IsCompleted: true } done)
        {
            _lookup = null;
            Call(done.IsCompletedSuccessfully ? done.Result : new List<Place>());
            if (_queued.TryDequeue(out e)) return true;
        }
        if (_calling.Count > 0) return TryAnswer(out e);
        while (_connection is not null)
        {
            var result = _connection.Service(0);
            var type = (ENetConnection.EventType)result[0].AsInt64();
            if (type is ENetConnection.EventType.None or ENetConnection.EventType.Error) return false;
            var peer = (ENetPacketPeer)result[1].AsGodotObject();
            switch (type)
            {
                case ENetConnection.EventType.Connect:
                    Tune(peer);
                    Remember(peer, _nextNumber++);
                    e = new TransportEvent(TransportEventKind.Connected, NumberOf(peer), Array.Empty<byte>());
                    return true;
                case ENetConnection.EventType.Disconnect:
                {
                    int number = NumberOf(peer);
                    _numbers.Remove(peer.GetInstanceId());
                    if (number < 0 || !_peers.Remove(number)) continue;
                    e = new TransportEvent(TransportEventKind.Disconnected, number, Array.Empty<byte>());
                    return true;
                }
                case ENetConnection.EventType.Receive:
                    var data = peer.GetPacket();
                    if (NumberOf(peer) is >= 0 and var from)
                    {
                        e = new TransportEvent(TransportEventKind.Message, from, data);
                        return true;
                    }
                    continue;
            }
        }
        return false;
    }

    private void Remember(ENetPacketPeer peer, int number)
    {
        _numbers[peer.GetInstanceId()] = number;
        _peers[number] = peer;
    }

    private int NumberOf(ENetPacketPeer peer) => _numbers.GetValueOrDefault(peer.GetInstanceId(), -1);

    private void Forget()
    {
        _lookup = null;
        HangUp();
        _numbers.Clear();
        _peers.Clear();
        _connection?.Destroy();
        _connection = null;
    }

    /// <summary>Låter det som redan skickats komma fram, högst en kvarts sekund, och stänger.</summary>
    public void Dispose()
    {
        ulong until = Time.GetTicksMsec() + 250;
        while (_connection is not null && _peers.Count > 0 && Time.GetTicksMsec() < until)
            if (!TryReceive(out _)) OS.DelayMsec(5);
        Forget();
        Along?.Dispose();
        Along = null;
    }
}

/// <summary>
/// Portarna för den som blir värd mitt i matchen: den vanliga plus spelarens nummer, så att två spel på samma dator
/// inte vill ha samma. Routern ber vi om lov då, inte innan.
/// </summary>
public sealed class EnetHeirs(int port) : IHeirs
{
    public ITransport OpenHost(int player)
    {
        var transport = EnetTransport.Host(port + player);
        transport.Along = RouterPort.Open(port + player);
        return transport;
    }

    public ITransport ClientTo(string address, int player) => EnetTransport.Client(new[] { new Place(address, port + player) });
}
