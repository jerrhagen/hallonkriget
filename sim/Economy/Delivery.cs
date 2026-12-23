using Hallonkriget.Sim.Determinism;

namespace Hallonkriget.Sim.Economy;

/// <summary>
/// En leverans: en eller flera av samma vara från en byggnad till en annan, med en bärare. Skapas när leveranssystemet
/// parar ihop en begäran med ett erbjudande, och försvinner när varan är framme.
/// </summary>
public sealed class Delivery
{
    public int Id { get; }
    public int Good { get; }

    /// <summary>Hur många av varan: högst så många som bäraren orkar.</summary>
    public int Count { get; internal set; }

    /// <summary>Huset varan hämtades i, eller -1 när den låg på marken.</summary>
    public int From { get; }

    /// <summary>Byggnaden varan ska till, eller -1 när det är sten till en grusväg (Tile).</summary>
    public int To { get; internal set; }

    /// <summary>Stigrutan som ska grusas, när varan inte ska till en byggnad.</summary>
    public Map.TilePoint? Tile { get; internal set; }
    public int Carrier { get; }

    /// <summary>Varan är hämtad och på väg till To.</summary>
    public bool PickedUp { get; internal set; }

    internal Delivery(int id, int good, int count, int from, int to, int carrier)
    {
        Id = id;
        Good = good;
        Count = count;
        From = from;
        To = to;
        Carrier = carrier;
    }

    internal void AddToHash(ref StateHasher h)
    {
        h.Add(Id);
        h.Add(Good);
        h.Add(Count);
        h.Add(From);
        h.Add(To);
        h.Add(Carrier);
        h.Add(PickedUp);
        h.Add(Tile is { } t ? t.X : -1);
        h.Add(Tile is { } u ? u.Y : -1);
    }
}
