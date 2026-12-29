using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Hallonkriget.Net;

namespace Hallonkriget.Game.Net;

/// <summary>
/// Letar efter värdar i samma hem, åt den som sitter med en platta och inte vill klistra in en inbjudan. Bara på plattan.
///
/// Den ropar i hemnätet (till alla på en gång) samma sak som ENet säger när det börjar ansluta, och en värd som har porten öppen
/// svarar som på vilken gäst som helst. Svaret säger var värden finns, och mer behövs inte: anslutningen görs sedan på det vanliga
/// sättet. Värden, som oftast är en dator, behöver alltså ingenting nytt, ingen port till och inte ens samma version. Vad värden
/// heter vet man först i lobbyn.
///
/// Ropet har samma nummer varje gång, så hos värden är det en enda gäst som aldrig kom in, och ENet glömmer den själv.
/// </summary>
public sealed class HomeSearch : IDisposable
{
    /// <summary>Så ofta ropar den, och så länge gäller ett svar, i millisekunder.</summary>
    private const ulong Every = 2_000, Keeps = 9_000;

    private readonly PacketPeerUdp _socket = new();
    private readonly int _port;
    private readonly byte[] _call;
    private readonly Dictionary<string, ulong> _heard = new();
    private ulong _next;

    public HomeSearch(int port)
    {
        _port = port;
        _call = EnetCall.Write((uint)Random.Shared.Next(1, int.MaxValue));
        IsOpen = _socket.Bind(0) == Error.Ok;
        _socket.SetBroadcastEnabled(true);
    }

    /// <summary>Gick det att öppna? Annars finns bara inbjudan.</summary>
    public bool IsOpen { get; }

    /// <summary>Värdarna som har svarat nyss, i ordning efter adress.</summary>
    public IReadOnlyList<Place> Found { get; private set; } = Array.Empty<Place>();

    /// <summary>Anropas varje bildruta medan sidan syns.</summary>
    public void Update()
    {
        if (!IsOpen) return;
        ulong now = Time.GetTicksMsec();
        while (_socket.GetAvailablePacketCount() > 0)
        {
            var data = _socket.GetPacket();
            if (_socket.GetPacketPort() == _port && EnetCall.IsAnswer(data, _call)) _heard[_socket.GetPacketIP()] = now;
        }
        foreach (string gone in _heard.Where(h => now - h.Value > Keeps).Select(h => h.Key).ToList()) _heard.Remove(gone);
        if (!Found.Select(p => p.Address).SequenceEqual(_heard.Keys.Order())) Found = _heard.Keys.Order().Select(a => new Place(a, _port)).ToArray();
        if (now < _next) return;
        _next = now + Every;
        // Det första når nätet som plattan använder just nu. Har den flera, som ett privat nät bredvid, når de andra hemnätet.
        foreach (string address in OwnAddresses.Find().Where(o => o.Network == OwnAddresses.Network.Home).Select(o => o.Address[..o.Address.LastIndexOf('.')] + ".255").Prepend("255.255.255.255").Distinct())
        {
            _socket.SetDestAddress(address, _port);
            _socket.PutPacket(_call);
        }
    }

    public void Dispose()
    {
        _socket.Close();
        _socket.Dispose();
    }
}
