using System;
using System.Collections.Generic;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Map;

namespace Hallonkriget.Sim.Campaign;

/// <summary>
/// Kampanjen från data/campaign: uppdragen i ordning, epilogens sidor, eftertexterna och kartbordets träpjäser inför
/// varje uppdrag, med en ställning till för när allt är över.
/// </summary>
public sealed record CampaignDef(IReadOnlyList<Mission> Missions, IReadOnlyList<Document> Epilogue, IReadOnlyList<Document> Credits, IReadOnlyList<TablePiece[]> Table)
{
    public static readonly CampaignDef Empty = new(Array.Empty<Mission>(), Array.Empty<Document>(), Array.Empty<Document>(), Array.Empty<TablePiece[]>());

    public Mission? Find(string id)
    {
        foreach (var m in Missions) if (m.Id == id) return m;
        return null;
    }
}

/// <summary>
/// En text mellan uppdragen. Kind är slaget: dagbok, brev, rapport eller almanacka efter ett uppdrag, bildens namn i
/// epilogen, och roll, text eller liten i eftertexterna.
/// </summary>
public sealed record Document(string Kind, string Title, string Text);

/// <summary>En träpjäs på kartbordet, i tusendelar av kartans bredd och höjd som nålarna.</summary>
public sealed record TablePiece(string Name, TilePoint At);

/// <summary>
/// Ett uppdrag från data/campaign. Spelaren är alltid spelare 0. Allt som påverkar matchen ingår i Fingerprint;
/// texterna gör det inte, så en rättad mening gör inga sparfiler ogiltiga. Fältens betydelse står i README.md.
/// </summary>
public sealed class Mission
{
    public string Id { get; init; } = "";
    public int Number { get; init; }
    public string Name { get; init; } = "";
    public string Date { get; init; } = "";

    /// <summary>Klockan när uppdraget börjar, på sin veckodag (GameClock).</summary>
    public int ClockStart { get; init; }

    /// <summary>Berättelsen på bildsidan före uppdraget, och dagen den handlar om (samma som Date om inget annat sägs).</summary>
    public string Before { get; init; } = "";
    public string BeforeDate { get; init; } = "";

    /// <summary>Uppgiften, som den står på bladet på kartbordet.</summary>
    public string Order { get; init; } = "";
    public Document After { get; init; } = new("", "", "");

    /// <summary>Var knappnålen sitter på kartbordets karta, i tusendelar av kartans bredd och höjd.</summary>
    public TilePoint Pin { get; init; }

    public ulong Seed { get; init; }
    public MapDef Map { get; init; } = null!;
    public MissionSide Player { get; init; } = new();
    public MissionSide? Neighbour { get; init; }

    /// <summary>Husen spelaren får bygga, per byggnadsnummer.</summary>
    public bool[] Unlocked { get; init; } = Array.Empty<bool>();

    /// <summary>Enheterna logen får göra, per enhetsnummer.</summary>
    public bool[] Units { get; init; } = Array.Empty<bool>();

    /// <summary>Får spelaren grusa sina stigar?</summary>
    public bool Gravel { get; init; }

    /// <summary>Husen och enheterna som är nya i uppdraget, för texten före.</summary>
    public int[] NewBuildings { get; init; } = Array.Empty<int>();
    public int[] NewUnits { get; init; } = Array.Empty<int>();

    /// <summary>Varor lanthandeln har slut på.</summary>
    public int[] SoldOut { get; init; } = Array.Empty<int>();

    /// <summary>Lanthandeln är stängd från början.</summary>
    public bool TradeClosed { get; init; }

    public GoalDef[] Goals { get; init; } = Array.Empty<GoalDef>();

    /// <summary>Då är uppdraget förlorat om målen inte är nådda, i tick. Noll: ingen gräns.</summary>
    public int TimeLimit { get; init; }

    public EventDef[] Events { get; init; } = Array.Empty<EventDef>();
    public ulong Fingerprint { get; init; }

    public bool Allows(BuildingDef def) => Unlocked[def.Index];
    public bool Allows(UnitDef unit) => Units[unit.Index];

    public bool Sells(Recipe trade) => Array.IndexOf(SoldOut, trade.Out[0].Good) < 0;
}

public enum NeighbourKind : byte
{
    /// <summary>Ingen gård på kartan. De som anfaller kommer in vid en ruta i kanten och går ut där igen.</summary>
    Raiders,

    /// <summary>En färdig gård som sköter sig själv men inte bygger eller anfaller.</summary>
    Farm,

    /// <summary>Datorspelaren, med de hus som står i filen från början.</summary>
    Computer,
}

/// <summary>Vad en sida börjar med. Startbyggnaden står på kartans startplats, och får det här förrådet.</summary>
public sealed class MissionSide
{
    public Faction Faction { get; init; }
    public NeighbourKind Kind { get; init; }
    public Difficulty Difficulty { get; init; } = Difficulty.Normal;
    public GoodAmount[] Stock { get; init; } = Array.Empty<GoodAmount>();
    public ProfessionAmount[] People { get; init; } = Array.Empty<ProfessionAmount>();
    public StartBuilding[] Buildings { get; init; } = Array.Empty<StartBuilding>();

    /// <summary>Upptrampade stigar, från punkt till punkt: snett så långt det går och sedan rakt.</summary>
    public TilePoint[][] Paths { get; init; } = Array.Empty<TilePoint[]>();
    public StartSoldiers[] Soldiers { get; init; } = Array.Empty<StartSoldiers>();

    /// <summary>Är gubben med i fält?</summary>
    public bool Hero { get; init; }

    /// <summary>Folket blir inte hungrigt. För en grannes gård som ingen sköter.</summary>
    public bool Fed { get; init; }
}

/// <summary>Ett hus som står från början, med sin arbetare. Stock är utlagret (eller förrådet), Input det som ligger inne.</summary>
public sealed record StartBuilding(int Building, TilePoint At, GoodAmount[] Stock, GoodAmount[] Input, int Recipe);

public sealed record StartSoldiers(int Unit, int Count, TilePoint At, int Facing);

public enum GoalKind : byte
{
    /// <summary>Gör så många av en vara (Index), räknat från start.</summary>
    Make,

    /// <summary>Ha så många av en vara i förråden på samma gång.</summary>
    Have,

    /// <summary>Ha så många färdiga hus av slaget.</summary>
    Build,

    /// <summary>Röj så många rutor av terrängen (Index) inom Area.</summary>
    Clear,

    /// <summary>Rusta så många av enheten i logen.</summary>
    Equip,

    /// <summary>Håll ut så länge, från start.</summary>
    Endure,

    /// <summary>
    /// Förlora inte husen av slaget. Är alla tagna är uppdraget förlorat. Djur tar inga hus, men har de stått vid dörren i
    /// Ticks utan att någon försvarat räknas huset som förlorat; noll är aldrig.
    /// </summary>
    Keep,

    /// <summary>Ta så många av grannens hus av slaget.</summary>
    Take,

    /// <summary>Så många vågor ska ha kommit och gått hem igen.</summary>
    Repel,

    /// <summary>Håll platsen (At, Radius) så länge sammanlagt: egna soldater där och inga fiender.</summary>
    Hold,
}

public sealed record GoalDef(GoalKind Kind, string Text, int Index = -1, int Count = 1, int Ticks = 0,
    TilePoint At = default, int Radius = 0, TerrainArea Area = default);

/// <summary>
/// Något som händer en gång, tidigast vid Tick och när alla villkor gäller. Say är berättarens rad.
/// </summary>
public sealed record EventDef(int Tick, MissionCondition[] When, string Say, WaveGroup[] Wave, int Trade)
{
    /// <summary>Trade: lanthandeln öppnar eller stänger, eller inget av det.</summary>
    public const int TradeSame = 0, TradeOpens = 1, TradeCloses = 2;
}

/// <summary>
/// En grupp i en våg: kommer in vid At. Med GoTo går den dit och ställer sig, annars tar den husen i Targets,
/// i den ordningen, och sedan det som är närmast.
/// </summary>
public sealed record WaveGroup(int Unit, int Count, TilePoint At, int[] Targets, TilePoint? GoTo);

public enum ConditionKind : byte
{
    Built, Placed, Staffed, Made, Have, Profession, Paths, Trades, Blocked, Equipped, Traps, Gone, Goal, Minute, Gravel, Crowded, Thicket,
}

/// <summary>
/// Ett villkor på spelarens gård: minst Count av det Index säger. Används av händelserna och av rådgivarens
/// lektioner. Vad vart och ett betyder står i GameState.Meets.
/// </summary>
public sealed record MissionCondition(ConditionKind Kind, int Index, int Count);
