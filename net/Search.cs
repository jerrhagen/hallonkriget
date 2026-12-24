namespace Hallonkriget.Net;

/// <summary>
/// Letar efter de andra när värden bara tystnade, vid sidan av allt annat. Oftast är det inte den som har försvunnit utan vi, och
/// då spelar de andra vidare hos den, eller hos någon som blev värd medan vi var borta.
/// </summary>
internal sealed class Search : IDisposable
{
    private const int RetryMs = 2_000;

    /// <summary>
    /// Sitter två ensamma som värdar går den med högre nummer till den andra, annars skulle de byta plats. Den med lägre nummer
    /// försöker först när den andra har haft gott om tid.
    /// </summary>
    private const int YieldMs = 20_000;

    private sealed class Place(string address, int player, bool later)
    {
        public string Address => address;
        public int Player => player;
        public bool Later => later;
        public ITransport? Transport { get; set; }
        public bool Connecting { get; set; }
        public long NextTry { get; set; }
    }

    private readonly IHeirs _heirs;
    private readonly List<Place> _places = new();
    private long _since = -1;

    /// <summary>Värden som tystnade, och numret som visar för den vem vi är.</summary>
    public int Host { get; }
    public ulong Token { get; }
    public IReadOnlyDictionary<int, string> Addresses { get; }

    /// <param name="others">Letar vi också efter andra än den gamla värden?</param>
    public Search(IHeirs heirs, IReadOnlyDictionary<int, string> addresses, int host, int us, ulong token, bool others)
    {
        (_heirs, Host, Token, Addresses) = (heirs, host, token, addresses);
        foreach (var (player, address) in addresses.OrderBy(a => a.Key))
            if (player == host || (others && player != us)) _places.Add(new Place(address, player, later: player != host && player > us));
    }

    /// <summary>Samma sökande, men efter alla.</summary>
    public Search ForAll(int us)
    {
        Dispose();
        return new Search(_heirs, Addresses, Host, us, Token, others: true);
    }

    public IHeirs Heirs => _heirs;

    /// <summary>Ett nät där någon har svarat, eller null. Den som får det äger det.</summary>
    public ITransport? Look(long now)
    {
        if (_since < 0) _since = now;
        foreach (var place in _places)
        {
            if (place.Later && now - _since < YieldMs) continue;
            place.Transport ??= _heirs.ClientTo(place.Address, place.Player);
            while (place.Transport.TryReceive(out var e))
            {
                if (e.Kind == TransportEventKind.Connected)
                {
                    var found = place.Transport;
                    place.Transport = null;
                    return found;
                }
                if (e.Kind != TransportEventKind.Disconnected) continue;
                place.Connecting = false;
                place.NextTry = now + RetryMs;
            }
            if (place.Connecting || now < place.NextTry) continue;
            place.Connecting = true;
            place.Transport.Connect();
        }
        return null;
    }

    public void Dispose()
    {
        foreach (var place in _places)
        {
            place.Transport?.Dispose();
            place.Transport = null;
        }
    }
}
