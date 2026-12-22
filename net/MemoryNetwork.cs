using Hallonkriget.Sim.Determinism;

namespace Hallonkriget.Net;

/// <summary>
/// Ett nät i minnet, för tester: en värd och hur många klienter som helst i samma process. Klockan
/// ställs av testet. Varje meddelande fördröjs slumpmässigt mellan MinDelayMs och MaxDelayMs, och med
/// Reorder kan ett senare meddelande hinna före ett tidigare. Samma frö ger samma nät varje gång.
/// </summary>
public sealed class MemoryNetwork
{
    private readonly Rng _rng;
    private readonly Host _host;
    private long _order;

    public long Now { get; set; }
    public int MinDelayMs { get; set; } = 10;
    public int MaxDelayMs { get; set; } = 40;
    public bool Reorder { get; set; }

    /// <summary>Hur många meddelanden som kom fram i en annan ordning än de skickades.</summary>
    public int Reordered { get; private set; }

    public ITransport HostTransport => _host;

    public MemoryNetwork(ulong seed)
    {
        _rng = new Rng(seed);
        _host = new Host(this);
    }

    public ITransport CreateClient() => new Client(this);

    /// <summary>
    /// Klipper en klients förbindelse. Det som är på väg försvinner. Klienten märker det genast, värden
    /// först efter en stund. Medan Blocked är satt går det inte att återansluta.
    /// </summary>
    public void Cut(ITransport client, int hostNoticesAfterMs = 0, bool blocked = false)
    {
        var c = (Client)client;
        c.Blocked = blocked;
        if (c.Link is { Open: true } link) link.Cut(hostNoticesAfterMs);
    }

    public void Unblock(ITransport client) => ((Client)client).Blocked = false;

    /// <summary>Brevlådan i en ände: det som är på väg, med tiden det kommer fram.</summary>
    private sealed class Inbox
    {
        private readonly List<(long At, long Order, Link? Link, TransportEvent Event)> _mail = new();
        private readonly Dictionary<Link, long> _lastOrder = new();

        public void Post(long at, long order, Link? link, TransportEvent e) => _mail.Add((at, order, link, e));

        public void DropFrom(Link link) => _mail.RemoveAll(m => m.Link == link);

        /// <summary>När det senaste från den här länken kommer fram.</summary>
        public long LatestFrom(Link link, long now) => _mail.Where(m => m.Link == link).Select(m => m.At).DefaultIfEmpty(now).Max();

        public bool TryTake(MemoryNetwork net, out TransportEvent e)
        {
            int best = -1;
            for (int i = 0; i < _mail.Count; i++)
                if (_mail[i].At <= net.Now && (best < 0 || (_mail[i].At, _mail[i].Order).CompareTo((_mail[best].At, _mail[best].Order)) < 0)) best = i;
            e = default;
            if (best < 0) return false;
            var (_, order, link, _) = _mail[best];
            e = _mail[best].Event;
            _mail.RemoveAt(best);
            if (link is null) return true;
            long last = _lastOrder.GetValueOrDefault(link);
            if (order < last) net.Reordered++;
            else _lastOrder[link] = order;
            return true;
        }
    }

    /// <summary>En anslutning mellan en klient och värden.</summary>
    private sealed class Link(MemoryNetwork net, Client client, int peer)
    {
        public int Peer => peer;
        public bool Open { get; private set; } = true;

        public void Send(bool toHost, TransportEventKind kind, byte[]? data = null)
        {
            var box = toHost ? net._host.Inbox : client.Inbox;
            long at = net.Now + net._rng.Range(net.MinDelayMs, net.MaxDelayMs);
            if (!net.Reorder || kind != TransportEventKind.Message) at = Math.Max(at, box.LatestFrom(this, net.Now));
            box.Post(at, ++net._order, this, new TransportEvent(kind, toHost ? peer : ITransport.HostPeer, data ?? Array.Empty<byte>()));
        }

        /// <summary>Den ena sidan kopplar ner. Det som redan skickats kommer fram före beskedet.</summary>
        public void Close(bool byHost)
        {
            if (!Open) return;
            Open = false;
            Send(toHost: !byHost, TransportEventKind.Disconnected);
        }

        public void Cut(int hostNoticesAfterMs)
        {
            Open = false;
            net._host.Inbox.DropFrom(this);
            client.Inbox.DropFrom(this);
            client.Inbox.Post(net.Now, ++net._order, this, new TransportEvent(TransportEventKind.Disconnected, ITransport.HostPeer, Array.Empty<byte>()));
            net._host.Inbox.Post(net.Now + hostNoticesAfterMs, ++net._order, this, new TransportEvent(TransportEventKind.Disconnected, peer, Array.Empty<byte>()));
        }
    }

    private sealed class Host(MemoryNetwork net) : ITransport
    {
        private readonly List<Link> _links = new();
        public Inbox Inbox { get; } = new();

        public Link Accept(Client client)
        {
            var link = new Link(net, client, _links.Count + 1);
            _links.Add(link);
            return link;
        }

        public void Connect()
        {
        }

        public void Send(int peer, byte[] data)
        {
            if (_links[peer - 1].Open) _links[peer - 1].Send(toHost: false, TransportEventKind.Message, data);
        }

        public void Disconnect(int peer) => _links[peer - 1].Close(byHost: true);

        public bool TryReceive(out TransportEvent e) => Inbox.TryTake(net, out e);

        public void Dispose()
        {
            foreach (var link in _links) link.Close(byHost: true);
        }
    }

    private sealed class Client(MemoryNetwork net) : ITransport
    {
        public Inbox Inbox { get; } = new();
        public Link? Link { get; private set; }
        public bool Blocked { get; set; }

        public void Connect()
        {
            if (Blocked)
            {
                Inbox.Post(net.Now + net.MaxDelayMs, ++net._order, null, new TransportEvent(TransportEventKind.Disconnected, ITransport.HostPeer, Array.Empty<byte>()));
                return;
            }
            Link = net._host.Accept(this);
            Link.Send(toHost: true, TransportEventKind.Connected);
            Link.Send(toHost: false, TransportEventKind.Connected);
        }

        public void Send(int peer, byte[] data)
        {
            if (Link is { Open: true }) Link.Send(toHost: true, TransportEventKind.Message, data);
        }

        public void Disconnect(int peer) => Link?.Close(byHost: false);

        public bool TryReceive(out TransportEvent e) => Inbox.TryTake(net, out e);

        public void Dispose() => Disconnect(ITransport.HostPeer);
    }
}
