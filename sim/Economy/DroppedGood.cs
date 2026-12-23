using Hallonkriget.Sim.Determinism;
using Hallonkriget.Sim.Map;

namespace Hallonkriget.Sim.Economy;

/// <summary>Något som någon har tappat. Det ligger kvar på rutan tills någon plockar upp det, vem som helst.</summary>
public sealed class DroppedGood
{
    public int Id { get; }
    public int Good { get; }
    public int Count { get; internal set; }
    public TilePoint Tile { get; }

    internal DroppedGood(int id, int good, int count, TilePoint tile)
    {
        Id = id;
        Good = good;
        Count = count;
        Tile = tile;
    }

    internal void AddToHash(ref StateHasher h)
    {
        h.Add(Id);
        h.Add(Good);
        h.Add(Count);
        h.Add(Tile.X);
        h.Add(Tile.Y);
    }
}
