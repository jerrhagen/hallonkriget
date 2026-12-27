using Hallonkriget.Sim.Determinism;
using Hallonkriget.Sim.Map;

namespace Hallonkriget.Sim.Military;

/// <summary>Vedslungan som Algot har byggt. Den står på sin ruta utan att vara i vägen, och kastar tills tiden är ute eller någon välter den.</summary>
public sealed class Sling
{
    public byte Owner { get; }
    public TilePoint Tile { get; }
    public int BuiltAt { get; }

    /// <summary>Ticket då den faller ihop av sig själv.</summary>
    public int Until { get; }

    /// <summary>Ticket för det senaste kastet, eller -1.</summary>
    public int LastThrowAt { get; internal set; } = -1;

    internal Sling(byte owner, TilePoint tile, int builtAt, int until)
    {
        Owner = owner;
        Tile = tile;
        BuiltAt = builtAt;
        Until = until;
    }

    internal void AddToHash(ref StateHasher h)
    {
        h.Add(Owner);
        h.Add(Tile.X);
        h.Add(Tile.Y);
        h.Add(BuiltAt);
        h.Add(Until);
        h.Add(LastThrowAt);
    }
}

/// <summary>Det gubben hade i fickan när han gick hem sur. Thing är platsen i HeroRules.Pocket.</summary>
public sealed class LostThing
{
    public int Thing { get; }
    public TilePoint Tile { get; internal set; }

    internal LostThing(int thing, TilePoint tile)
    {
        Thing = thing;
        Tile = tile;
    }

    internal void AddToHash(ref StateHasher h)
    {
        h.Add(Thing);
        h.Add(Tile.X);
        h.Add(Tile.Y);
    }
}
