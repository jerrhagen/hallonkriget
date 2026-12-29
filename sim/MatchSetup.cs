using System.Collections.Generic;
using Hallonkriget.Sim.Campaign;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Map;

namespace Hallonkriget.Sim;

/// <summary>
/// Allt som behövs för att starta en match. Samma uppsättning ger samma match på alla datorer.
/// Utan data blir det en match utan byggnader, som i determinismtestets äldsta del. Med en karta
/// läggs dess terräng ut innan startbyggnaderna placeras; storleken ska då stämma med kartans. Med ett uppdrag
/// gäller dess början, mål och händelser (sim/Campaign).
/// </summary>
public sealed record MatchSetup(ulong Seed, int MapWidth, int MapHeight, IReadOnlyList<PlayerSetup> Players,
    GameData? Data = null, MapDef? Map = null, Mission? Mission = null)
{
    /// <summary>Hur alla i matchen börjar. Ett uppdrag har sin egen början.</summary>
    public MatchStart Start { get; init; }

    /// <summary>Hur matchen går att vinna. I ett uppdrag är det målen som avgör.</summary>
    public VictoryRule Victory { get; init; }

    /// <summary>Vad var och en ser. I ett uppdrag syns alltid allt, vad som än står här.</summary>
    public SightRule Sight { get; init; }

    /// <summary>Slåss gårdarna om platserna på kartan? I ett uppdrag finns inga, vad som än står här.</summary>
    public PlaceRule Places { get; init; }

    /// <summary>En match på kartan, med spelarna på kartans startplatser i tur och ordning.</summary>
    public static MatchSetup OnMap(ulong seed, MapDef map, GameData data, params (Faction Faction, bool IsComputer)[] players)
    {
        var list = new List<PlayerSetup>();
        for (int i = 0; i < players.Length; i++)
            list.Add(new PlayerSetup(players[i].Faction, players[i].IsComputer, i < map.Starts.Length ? map.Starts[i] : null));
        return new MatchSetup(seed, map.Width, map.Height, list, data, map);
    }

    /// <summary>En match där spelarnas uppsättning anges helt, med startplatserna från kartan.</summary>
    public static MatchSetup OnMap(ulong seed, MapDef map, GameData data, params PlayerSetup[] players)
    {
        var list = new List<PlayerSetup>();
        for (int i = 0; i < players.Length; i++)
            list.Add(players[i] with { Start = i < map.Starts.Length ? map.Starts[i] : null });
        return new MatchSetup(seed, map.Width, map.Height, list, data, map);
    }

    /// <summary>Ett uppdrag i kampanjen: spelaren på kartans första startplats och grannen på den andra, om han har en gård där.</summary>
    public static MatchSetup ForMission(Mission mission, GameData data, ulong? seed = null)
    {
        var list = new List<PlayerSetup> { new(mission.Player.Faction, false, mission.Map.Starts[0]) };
        if (mission.Neighbour is { } n)
            list.Add(new PlayerSetup(n.Faction, n.Kind == NeighbourKind.Computer, n.Kind == NeighbourKind.Raiders ? null : mission.Map.Starts[1], n.Difficulty));
        return new MatchSetup(seed ?? mission.Seed, mission.Map.Width, mission.Map.Height, list, data, mission.Map, mission);
    }
}

/// <summary>
/// En spelare. Start är övre vänstra rutan för stugan eller mangårdsbyggnaden, om den ska stå där från början.
/// Difficulty gäller datorspelaren. Team är laget, från 1, eller 0 för den som spelar själv.
/// </summary>
public sealed record PlayerSetup(Faction Faction, bool IsComputer, TilePoint? Start = null, Difficulty Difficulty = Difficulty.Normal, byte Team = 0);

/// <summary>
/// Quick: alla börjar med en gård som redan går runt och mer i förråden (data/snabbstart.json), så att matchen går fortare.
/// </summary>
public enum MatchStart : byte
{
    Normal,
    Quick,
}

/// <summary>
/// Hur en vanlig match går att vinna. ThicketOrStores: genom att ta grannens förråd, eller genom att koka sylt och hålla
/// hallonsnåret. StoresOnly: bara förråden, som i de första versionerna.
/// </summary>
public enum VictoryRule : byte
{
    ThicketOrStores,
    StoresOnly,
}

/// <summary>
/// Vad en spelare ser (sim/Sight). All: hela kartan och alla på den. Seen: folk bara medan någon av de egna ser dem, och hus och
/// stigar som de såg ut när någon av de egna såg dem sist. Kartan och husen från början syns alltid.
/// </summary>
public enum SightRule : byte
{
    All,
    Seen,
}

/// <summary>
/// Platserna på kartan (sim/Places). None: de finns inte. Places: Algot och Holger tar dem, och de ger gården något varje dag.
/// </summary>
public enum PlaceRule : byte
{
    None,
    Places,
}

/// <summary>Datorspelarens svårighetsgrad, designdokumentet (Datorspelaren).</summary>
public enum Difficulty : byte
{
    Easy,
    Normal,
    Hard,
}
