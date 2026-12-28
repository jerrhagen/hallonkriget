using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Determinism;
using Hallonkriget.Sim.Map;

namespace Hallonkriget.Sim.Places;

/// <summary>En plats på kartan som gårdarna slåss om: var den ligger, vems vimpel som hänger där och vem som håller på att ta den.</summary>
public sealed class Place
{
    /// <summary>Platsen i GameState.Places.</summary>
    public int Id { get; }

    /// <summary>Slaget ur data/platser.json.</summary>
    public PlaceDef Def { get; }

    public TilePoint Tile { get; }

    /// <summary>Spelaren vars vimpel hänger där, eller GameMap.NoOwner. Alla ser den, också med valet Bara det man ser.</summary>
    public byte Flag { get; internal set; } = GameMap.NoOwner;

    /// <summary>Spelaren vars gubbe håller på att ta platsen, eller GameMap.NoOwner.</summary>
    public byte Taker { get; internal set; } = GameMap.NoOwner;

    /// <summary>Så länge gubben har stått där ostörd, i tick. Vimpeln går upp vid PlaceRules.TakeTicks.</summary>
    public int TakeTicks { get; internal set; }

    internal Place(int id, PlaceDef def, TilePoint tile)
    {
        Id = id;
        Def = def;
        Tile = tile;
    }

    internal void AddToHash(ref StateHasher h)
    {
        h.Add(Id);
        h.Add(Def.Index);
        h.Add(Tile.X);
        h.Add(Tile.Y);
        h.Add(Flag);
        h.Add(Taker);
        h.Add(TakeTicks);
    }
}
