using Hallonkriget.Sim.Determinism;

namespace Hallonkriget.Sim;

public enum Faction : byte
{
    Torpet = 0,
    Storgarden = 1,
}

/// <summary>En spelare: läger och om det är en människa eller datorn.</summary>
public sealed class Player
{
    public byte Id { get; }
    public Faction Faction { get; }

    /// <summary>Laget, från 1. 0 är ingen: då är alla andra fiender. Se GameState.AreEnemies.</summary>
    public byte Team { get; }

    /// <summary>Datorn styr gården, från början eller sedan den tog över efter en människa.</summary>
    public bool IsComputer { get; internal set; }

    /// <summary>Var det en människas gård när matchen började? Bara då kan en människa få tillbaka den av datorn (HumanReturns).</summary>
    public bool StartedAsHuman { get; }
    public Difficulty Difficulty { get; internal set; }

    /// <summary>Hur många av varje vara spelarens byggnader har tillverkat under matchen.</summary>
    public int[] Produced { get; }

    /// <summary>Hur många av varje mat spelarens folk har ätit på kafferepet. Till Sixtens dagbok.</summary>
    public int[] Eaten { get; }

    /// <summary>Hur många gånger någon av spelarens personer har gett upp av hunger.</summary>
    public int GaveUp { get; internal set; }

    /// <summary>Soldater och djur som har gett upp i fält.</summary>
    public int SoldiersLost { get; internal set; }

    /// <summary>
    /// Så många av vakten från start (start.json, snabbstart.json) som ingen har skickat hem än. Datorn räknar dem inte som en
    /// upprustning, varken sina egna eller grannens.
    /// </summary>
    public int Watch { get; internal set; }

    /// <summary>Av dem: djuren (höns och gäss).</summary>
    public int AnimalsLost { get; internal set; }

    /// <summary>Fiendebyggnader spelaren har tagit.</summary>
    public int BuildingsTaken { get; internal set; }

    /// <summary>
    /// Så länge spelaren har hållit hallonsnåret, i tick (GameState.Thicket.cs). Räknas ner medan någon annan håller det.
    /// </summary>
    public int ThicketTicks { get; internal set; }

    /// <summary>Burkar sylt som katten har burit hem från grannar, minus dem som grannarnas katter har tagit härifrån.</summary>
    public int JarsStolen { get; internal set; }

    /// <summary>Saken som gubben har i fickan, platsen i HeroRules.Pocket, eller -1.</summary>
    public int Pocket { get; internal set; } = -1;

    /// <summary>
    /// När gubbens egenskaper går att använda igen: ticket, ett per egenskap i HeroRules.Abilities. HeroTrick.Empty betyder att den
    /// ska fyllas på hemma först.
    /// </summary>
    public int[] AbilityReadyAt { get; }

    /// <summary>Alla förråd är tagna och inga soldater finns kvar.</summary>
    public bool Defeated { get; internal set; }
    public int DefeatedAt { get; internal set; }

    /// <summary>Hur många figurer av varje enhet logen har gjort.</summary>
    public int[] Equipped { get; }

    public Player(byte id, Faction faction, bool isComputer, int goodCount, int unitCount = 0, Difficulty difficulty = Difficulty.Normal, byte team = 0, int abilityCount = 0)
    {
        Team = team;
        StartedAsHuman = !isComputer;
        Difficulty = difficulty;
        Equipped = new int[unitCount];
        AbilityReadyAt = new int[abilityCount];
        Id = id;
        Faction = faction;
        IsComputer = isComputer;
        Produced = new int[goodCount];
        Eaten = new int[goodCount];
    }

    internal void AddToHash(ref StateHasher h)
    {
        h.Add(Id);
        h.Add((byte)Faction);
        h.Add(IsComputer);
        h.Add((byte)Difficulty);
        h.AddSparse(Produced);
        h.AddSparse(Eaten);
        h.Add(GaveUp);
        h.Add(SoldiersLost);
        h.Add(AnimalsLost);
        h.Add(BuildingsTaken);
        h.Add(Defeated);
        h.Add(DefeatedAt);
        h.Add(ThicketTicks);
        h.Add(JarsStolen);
        h.AddSparse(Equipped);
        h.Add(Pocket);
        h.AddSparse(AbilityReadyAt);
        if (Team != 0) h.Add(Team);
        if (Watch != 0) h.Add(Watch);
    }
}
