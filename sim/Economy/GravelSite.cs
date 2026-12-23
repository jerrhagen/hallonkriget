using Hallonkriget.Sim.Determinism;
using Hallonkriget.Sim.Map;

namespace Hallonkriget.Sim.Economy;

/// <summary>En stigruta som ska grusas: ett litet bygge som väntar på sin sten och sedan på en hantlangare.</summary>
public sealed class GravelSite
{
    public byte Owner { get; }
    public TilePoint Tile { get; }

    /// <summary>Stenarna som ligger framme.</summary>
    public int Stone { get; internal set; }

    internal GravelSite(byte owner, TilePoint tile)
    {
        Owner = owner;
        Tile = tile;
    }

    internal void AddToHash(ref StateHasher h)
    {
        h.Add(Owner);
        h.Add(Tile.X);
        h.Add(Tile.Y);
        h.Add(Stone);
    }
}
