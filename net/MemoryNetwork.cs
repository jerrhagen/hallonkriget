using Hallonkriget.Sim.Determinism;

namespace Hallonkriget.Net;

/// <summary>
/// Ett nät i minnet, för tester: en värd och hur många klienter som helst i samma process. Klockan
/// ställs av testet. Varje meddelande fördröjs slumpmässigt mellan MinDelayMs och MaxDelayMs, och med
/// Reorder kan ett senare meddelande hinna före ett tidigare. LossPercent av paketen kommer bort: ett pålitligt skickas då om
/// efter en stund och håller upp dem som kommer efter, som i ENet, och ett snabbt är borta. Samma frö ger samma nät varje gång.
///
/// Varje klient sitter vid en egen dator med en egen adress, och kan själv bli värd där (HeirsFor).
/// </summary>
public sealed class MemoryNetwork
{
    private readonly Rng _rng;
    private readonly Host _host;
    private readonly List<Machine> _machines = new();
    private long _order;

    public long Now { get; set; }
    public int MinDelayMs { get; set; } = 10;
    public int MaxDelayMs { get; set; } = 40;
    public bool Reorder { get; set; }

    /// <summary>Hur många procent av paketen som kommer bort på vägen.</summary>
    public int LossPercent { get; set; }

    /// <summary>Hur många paket som har kommit bort.</summary>
    public int Lost { get; private set; }

    /// <summary>Hur många meddelanden som kom fram i en annan ordning än de skickades.</summary>
    public int Reordered { get; private set; }

    public ITransport HostTransport => _host;

    /// <summary>De andra sitter bakom var sin router: ingen når den som blir värd senare.</summary>
    public bool OnlyTheFirstHostCanBeReached { get; set; }

    public MemoryNetwork(ulong seed)
    {
        _rng = new Rng(seed);
        _host = new Host(this, NewMachine());
        _host.Machine.Host = _host;
    }

    private bool IsLost()
    {
        if (LossPercent == 0 || !_rng.Chance(LossPercent)) return false;
        Lost++;
        return true;
    }

    private Machine NewMachine()
    {
        _machines.Add(new Machine($"dator {_machines.Count}"));
        return _machines[^1];
    }

    /// <summary>En ny klient vid en egen dator, eller vid samma dator som en annan: den som startar om spelet.</summary>
    public ITransport CreateClient(ITransport? sameMachineAs = null)
    {
        var machine = sameMachineAs is Client c ? c.Machine : NewMachine();
        machine.Clients.Add(new Client(this, machine, _host.Machine));
        return machine.Clients[^1];
    }

    /// <summary>Vägen till en ny värd för den som sitter vid klientens dator.</summary>
    public IHeirs HeirsFor(ITransport client) => new MemoryHeirs(this, ((Client)client).Machine);

    /// <summary>Datorn dör. Allt på väg till och från den försvinner, och de andra märker att förbindelsen är bruten.</summary>
    public void Kill(ITransport transport)
    {
        var machine = transport is Host h ? h.Machine : ((Client)transport).Machine;
        machine.Blocked = true;
        machine.Host?.CutAll();
        machine.CutLinks(0);
    }

    /// <summary>
    /// Klipper en klients förbindelse. Det som är på väg försvinner. Klienten märker det genast, värden
    /// först efter en stund. Medan Blocked är satt går det inte att återansluta.
    /// </summary>
    public void Cut(ITransport client, int hostNoticesAfterMs = 0, bool blocked = false)
    {
        var machine = ((Client)client).Machine;
        machine.Blocked = blocked;
        machine.CutLinks(hostNoticesAfterMs);
    }

    public void Unblock(ITransport client) => ((Client)client).Machine.Blocked = false;

    /// <summary>En dator på nätet. Den kan ha flera klienter: den som letar efter en ny värd provar flera på en gång.</summary>
    private sealed class Machine(string address)
    {
        public string Address => address;
        public bool Blocked { get; set; }
        public Host? Host { get; set; }
        public List<Client> Clients { get; } = new();

        public void CutLinks(int hostNoticesAfterMs)
        {
            foreach (var client in Clients)
                if (client.Link is { Open: true } link) link.Cut(hostNoticesAfterMs);
        }
    }

    private sealed class MemoryHeirs(MemoryNetwork net, Machine machine) : IHeirs
    {
        public ITransport OpenHost(int player) => machine.Host = new Host(net, machine);

        public ITransport ClientTo(string address, int player)
        {
            machine.Clients.Add(new Client(net, machine, net._machines.Single(m => m.Address == address)));
            return machine.Clients[^1];
        }
    }

    /// <summary>Brevlådan i en ände: det som är på väg, med tiden det kommer fram.</summary>
    private sealed class Inbox
    {
        private readonly List<(long At, long Order, Link? Link, TransportEvent Event, bool Fast)> _mail = new();
        private readonly Dictionary<Link, long> _lastOrder = new();

        public void Post(long at, long order, Link? link, TransportEvent e, bool fast = false) => _mail.Add((at, order, link, e, fast));

        public void DropFrom(Link link) => _mail.RemoveAll(m => m.Link == link);

        /// <summary>När det senaste pålitliga från den här länken kommer fram.</summary>
        public long LatestFrom(Link link, long now) => _mail.Where(m => m.Link == link && !m.Fast).Select(m => m.At).DefaultIfEmpty(now).Max();

        public bool TryTake(MemoryNetwork net, out TransportEvent e)
        {
            int best = -1;
            for (int i = 0; i < _mail.Count; i++)
                if (_mail[i].At <= net.Now && (best < 0 || (_mail[i].At, _mail[i].Order).CompareTo((_mail[best].At, _mail[best].Order)) < 0)) best = i;
            e = default;
            if (best < 0) return false;
            var (_, order, link, _, fast) = _mail[best];
            e = _mail[best].Event;
            _mail.RemoveAt(best);
            if (link is null || fast) return true;
            long last = _lastOrder.GetValueOrDefault(link);
            if (order < last) net.Reordered++;
            else _lastOrder[link] = order;
            return true;
        }
    }

    /// <summary>En anslutning mellan en klient och värden.</summary>
    private sealed class Link(MemoryNetwork net, Client client, Host host, int peer)
    {
        public Client Client => client;
        public bool Open { get; private set; } = true;

        public void Send(bool toHost, TransportEventKind kind, byte[]? data = null)
        {
            var box = toHost ? host.Inbox : client.Inbox;
            long at = net.Now + net._rng.Range(net.MinDelayMs, net.MaxDelayMs);
            // Avsändaren väntar på kvittensen i ungefär en rundresa och lite till innan den skickar igen, och dubbelt så länge nästa gång.
            for (int wait = 2 * net.MaxDelayMs + 50; net.IsLost(); wait *= 2) at += wait;
            if (!net.Reorder || kind != TransportEventKind.Message) at = Math.Max(at, box.LatestFrom(this, net.Now));
            box.Post(at, ++net._order, this, new TransportEvent(kind, toHost ? peer : ITransport.HostPeer, data ?? Array.Empty<byte>()));
        }

        public void SendFast(bool toHost, byte[] data)
        {
            if (net.IsLost()) return;
            (toHost ? host.Inbox : client.Inbox).Post(net.Now + net._rng.Range(net.MinDelayMs, net.MaxDelayMs), ++net._order, this,
                new TransportEvent(TransportEventKind.Message, toHost ? peer : ITransport.HostPeer, data), fast: true);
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
            host.Inbox.DropFrom(this);
            client.Inbox.DropFrom(this);
            client.Inbox.Post(net.Now, ++net._order, this, new TransportEvent(TransportEventKind.Disconnected, ITransport.HostPeer, Array.Empty<byte>()));
            host.Inbox.Post(net.Now + hostNoticesAfterMs, ++net._order, this, new TransportEvent(TransportEventKind.Disconnected, peer, Array.Empty<byte>()));
        }
    }

    private sealed class Host(MemoryNetwork net, Machine machine) : ITransport
    {
        private readonly List<Link> _links = new();
        public Machine Machine => machine;
        public Inbox Inbox { get; } = new();

        public Link Accept(Client client)
        {
            var link = new Link(net, client, this, _links.Count + 1);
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

        public void SendFast(int peer, byte[] data)
        {
            if (_links[peer - 1].Open) _links[peer - 1].SendFast(toHost: false, data);
        }

        public void Disconnect(int peer) => _links[peer - 1].Close(byHost: true);

        public string AddressOf(int peer) => _links[peer - 1].Client.Machine.Address;

        public bool TryReceive(out TransportEvent e) => Inbox.TryTake(net, out e);

        public void CutAll()
        {
            foreach (var link in _links)
                if (link.Open) link.Cut(0);
        }

        public void Dispose()
        {
            if (machine.Host == this) machine.Host = null;
            foreach (var link in _links) link.Close(byHost: true);
        }
    }

    private sealed class Client(MemoryNetwork net, Machine machine, Machine target) : ITransport
    {
        public Inbox Inbox { get; } = new();
        public Link? Link { get; private set; }
        public Machine Machine => machine;

        public void Connect()
        {
            if (machine.Blocked || target.Blocked || target.Host is not { } host || (net.OnlyTheFirstHostCanBeReached && host != net._host))
            {
                Inbox.Post(net.Now + net.MaxDelayMs, ++net._order, null, new TransportEvent(TransportEventKind.Disconnected, ITransport.HostPeer, Array.Empty<byte>()));
                return;
            }
            Link = host.Accept(this);
            Link.Send(toHost: true, TransportEventKind.Connected);
            Link.Send(toHost: false, TransportEventKind.Connected);
        }

        public void Send(int peer, byte[] data)
        {
            if (Link is { Open: true }) Link.Send(toHost: true, TransportEventKind.Message, data);
        }

        public void SendFast(int peer, byte[] data)
        {
            if (Link is { Open: true }) Link.SendFast(toHost: true, data);
        }

        public void Disconnect(int peer) => Link?.Close(byHost: false);

        public string AddressOf(int peer) => target.Address;

        public bool TryReceive(out TransportEvent e) => Inbox.TryTake(net, out e);

        public void Dispose() => Disconnect(ITransport.HostPeer);
    }
}
