using System;
using Hallonkriget.Sim.Determinism;
using Hallonkriget.Sim.Map;

namespace Hallonkriget.Sim.Battlefield;

/// <summary>
/// En grupp som står uppställd när matchen börjar på ett slagfält (MapDef.Troops). Start är startplatsen, från noll, och Faction lägret
/// som har den: den som väljer det andra lägret får det lägrets grupper på samma startplats. At är mitten av främsta raden, Facing hållet
/// som i Group.Facing och Columns hur många som står i bredd.
/// </summary>
public readonly record struct Troop(byte Start, Faction Faction, string Unit, int Count, TilePoint At, int Facing, int Columns);

/// <summary>
/// Det som gäller medan matchen är ett slagfält (GameState.Battle), eller null på en karta med gårdar.
/// </summary>
public sealed class BattleState
{
    /// <summary>Där varje armé kom in på planen, per spelare. Dit går den som har gett upp, och ut.</summary>
    public TilePoint[] Exits { get; }

    /// <summary>Står arméerna nära varandra från början (GameState.StartsClose)?</summary>
    internal bool StartsClose { get; }

    internal BattleState(int players, bool startsClose) => (Exits, StartsClose) = (new TilePoint[players], startsClose);

    internal void AddToHash(ref StateHasher h)
    {
        h.Add(Exits.Length);
        foreach (var e in Exits)
        {
            h.Add(e.X);
            h.Add(e.Y);
        }
    }
}

/// <summary>Det datorn kommer ihåg på ett slagfält.</summary>
public sealed class ComputerBattle
{
    /// <summary>Då bryter armén upp, om ingen fiende har kommit nära före det. När den har gått till anfall: då den gjorde det.</summary>
    public int AdvanceAt { get; internal set; }

    /// <summary>Svår stannar på vägen och ordnar leden. Så länge väntar den på att alla ska vara framme, eller noll.</summary>
    public int LineUpUntil { get; internal set; }

    /// <summary>Armén har gått till anfall, och slutar inte förrän ingen fiende är kvar.</summary>
    public bool Advancing { get; internal set; }

    internal void AddToHash(ref StateHasher h)
    {
        h.Add(AdvanceAt);
        h.Add(LineUpUntil);
        h.Add(Advancing);
    }
}
