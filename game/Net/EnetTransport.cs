using System;
using System.Collections.Generic;
using Godot;
using Hallonkriget.Net;

namespace Hallonkriget.Game.Net;

/// <summary>
/// Transporten över nätet, med ENet: pålitliga paket över UDP. Värden öppnar en port, klienterna
/// ansluter till den. Allt sker i anropen härifrån, så sessionen måste uppdateras varje bildruta.
/// </summary>
public sealed class EnetTransport : ITransport
{
    private const int MaxClients = 16;

    // Så länge får den andra sidan vara tyst innan förbindelsen räknas som bruten, i millisekunder.
    private const int TimeoutLimit = 32, TimeoutMin = 5_000, TimeoutMax = 10_000;
    private const int ConnectTimeoutMin = 3_000, ConnectTimeoutMax = 5_000;

    private readonly string? _address;
    private readonly int _port;
    private readonly Dictionary<ulong, int> _numbers = new();
    private readonly Dictionary<int, ENetPacketPeer> _peers = new();
    private readonly Queue<TransportEvent> _queued = new();
    private ENetConnection? _connection;
    private int _nextNumber = 1;

    private bool IsHost => _address is null;

    private EnetTransport(string? address, int port)
    {
        _address = address;
        _port = port;
    }

    /// <summary>Öppnar porten. Kastar InvalidOperationException om det inte går, till exempel om den är upptagen.</summary>
    public static EnetTransport Host(int port = NetSession.DefaultPort)
    {
        var t = new EnetTransport(null, port) { _connection = new ENetConnection() };
        var error = t._connection.CreateHostBound("*", port, MaxClients, 1);
        if (error != Error.Ok) throw new InvalidOperationException($"Porten {port} går inte att öppna ({error})");
        return t;
    }

    /// <summary>En klient. Anslutningen görs när sessionen anropar Connect.</summary>
    public static EnetTransport Client(string address, int port = NetSession.DefaultPort) => new(address, port);

    public void Connect()
    {
        if (IsHost) return;
        Forget();
        _connection = new ENetConnection();
        ENetPacketPeer? peer = null;
        if (_connection.CreateHost(1, 1) == Error.Ok) peer = _connection.ConnectToHost(_address, _port, 1);
        if (peer is null)
        {
            // Adressen gick inte att slå upp.
            _queued.Enqueue(new TransportEvent(TransportEventKind.Disconnected, ITransport.HostPeer, Array.Empty<byte>()));
            return;
        }
        peer.SetTimeout(TimeoutLimit, ConnectTimeoutMin, ConnectTimeoutMax);
        Remember(peer, ITransport.HostPeer);
    }

    public void Send(int peer, byte[] data)
    {
        if (_connection is null || !_peers.TryGetValue(peer, out var p)) return;
        p.Send(0, data, (int)ENetPacketPeer.FlagReliable);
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
        while (_connection is not null)
        {
            var result = _connection.Service(0);
            var type = (ENetConnection.EventType)result[0].AsInt64();
            if (type is ENetConnection.EventType.None or ENetConnection.EventType.Error) return false;
            var peer = (ENetPacketPeer)result[1].AsGodotObject();
            switch (type)
            {
                case ENetConnection.EventType.Connect:
                    peer.SetTimeout(TimeoutLimit, TimeoutMin, TimeoutMax);
                    if (IsHost) Remember(peer, _nextNumber++);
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
                    e = new TransportEvent(TransportEventKind.Message, NumberOf(peer), peer.GetPacket());
                    return true;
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
    }
}

/// <summary>
/// Portarna för den som blir värd mitt i matchen: den vanliga plus spelarens nummer, så att två spel på samma dator
/// inte vill ha samma.
/// </summary>
public sealed class EnetHeirs(int port) : IHeirs
{
    public ITransport OpenHost(int player) => EnetTransport.Host(port + player);

    public ITransport ClientTo(string address, int player) => EnetTransport.Client(address, port + player);
}
