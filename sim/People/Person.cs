using System.Collections.Generic;
using Hallonkriget.Sim.Determinism;
using Hallonkriget.Sim.Map;

namespace Hallonkriget.Sim.People;

public enum PersonRole : byte
{
    /// <summary>Bär varor mellan byggnaderna, en sort åt gången: pysslingen en, drängen två.</summary>
    Carrier,

    /// <summary>Hantlangare: bygger hus, trampar upp stigar och gör i nödfall brädor och sten för hand. Bär inte.</summary>
    Laborer,

    /// <summary>Arbetar i en byggnad. Yrket står i Profession och ska stämma med byggnadens "worker".</summary>
    Worker,

    /// <summary>Går till logen och väntar där på utrustning.</summary>
    Recruit,

    /// <summary>Soldat, eller djur i strid. Enheten står i Unit.</summary>
    Soldier,
}

public enum PersonJob : byte
{
    Idle,
    ToPickup,
    ToDropoff,
    ToSite,
    Building,
    ToPathTile,
    Treading,
    ToWorkplace,
    AtWork,

    /// <summary>På väg till kafferepet för att äta.</summary>
    ToEat,

    /// <summary>Har gett upp och går hem till stugan.</summary>
    ToHome,

    /// <summary>Ligger hemma i stugan och vilar.</summary>
    Resting,

    /// <summary>Rekryten väntar inne i logen.</summary>
    InBarracks,

    /// <summary>Soldaten är i fält med sin grupp.</summary>
    Soldiering,

    /// <summary>Hantlangaren går till en skadad gärdsgård eller vedtrave, eller till ett förråd för att arbeta för hand där.</summary>
    ToRepair,

    /// <summary>
    /// Hantlangaren lagar, 10 hållfasthet per 10 sekunder. Vid ett förråd sågar eller hugger hen för hand det som
    /// en byggplats väntar på (sim/Economy/GameState.HandWork.cs).
    /// </summary>
    Repairing,

    /// <summary>Hantlangaren går och gillrar en råttfälla på TargetTile.</summary>
    ToTrap,

    /// <summary>Samlaren eller bonden går ut till sin ruta (TargetTile).</summary>
    ToField,

    /// <summary>Arbetar på rutan: fäller, röjer, slår, fiskar, plockar, sår eller skördar.</summary>
    Gathering,

    /// <summary>Går hem till sitt hus med det hen har hämtat.</summary>
    FromField,

    /// <summary>Hantlangaren går till en stigruta där stenen ligger, och lägger grus (TargetTile).</summary>
    ToGravel,
    LayingGravel,

    /// <summary>Bäraren har blivit skrämd och springer.</summary>
    Scared,

    /// <summary>Bäraren går och hämtar något som ligger på marken (Target är DroppedGood.Id).</summary>
    ToDropped,

    /// <summary>Sitter vid kafferepet och äter. Timer är det som är kvar av portionen.</summary>
    Eating,
}

/// <summary>Varför någon står still mitt i det hen gör (sim/Humor). Sedan går hen vidare som om inget hade hänt.</summary>
public enum PauseKind : byte
{
    None,

    /// <summary>Drängen röker en pipa, och står i vägen.</summary>
    Pipe,

    /// <summary>Suggan äter potatis, eller Rosa hö.</summary>
    Treat,

    /// <summary>Hönan sover på stående fot.</summary>
    Nap,

    /// <summary>Det sitter en katt på bordet.</summary>
    CatOnTable,

    /// <summary>Det är fullt vid kafferepet, och hen väntar på en plats.</summary>
    FullTable,

    /// <summary>Står på led för Algots skolklocka, och slår inte. Ett slag väcker ingen ur det.</summary>
    LinedUp,
}

/// <summary>Gick soldaten till kafferepet för att spelaren sa det, eller har den blivit tillbakakallad?</summary>
public enum MealTrip : byte
{
    None,

    /// <summary>Skickad till kafferepet med Mata. Gäller tills hen sätter sig, och bara så länge hen är på väg (PersonJob.ToEat).</summary>
    Sent,

    /// <summary>Spelaren ångrade Mata. Hen går först till sin plats i gruppen, också när kafferepet ligger närmare och hen är trött.</summary>
    CalledBack,
}

/// <summary>
/// En person på kartan. Rör sig ruta för ruta längs en väg från Pathfinder. Tile är rutan personen
/// står på eller är på väg in i; From är rutan den kom från, så att vyn kan rita den mittemellan.
/// </summary>
public sealed class Person
{
    public int Id { get; }
    public byte Owner { get; }
    public PersonRole Role { get; internal set; }
    public string Profession { get; }

    /// <summary>Kostnadsenheter × 10 per tick. 48 är 1,2 rutor per sekund på upptrampad stig.</summary>
    public int Speed { get; internal set; }

    /// <summary>Soldatens enhet (nummer i units.json), eller -1.</summary>
    public int Unit { get; internal set; } = -1;

    /// <summary>Gruppen soldaten hör till, eller -1.</summary>
    public int Group { get; internal set; } = -1;

    /// <summary>Skott kvar för avståndsvapen.</summary>
    public int Shots { get; internal set; }

    /// <summary>Hur länge gubben har laddat om vid stugans dörr.</summary>
    public int ReloadTicks { get; internal set; }

    /// <summary>Tick kvar till nästa slag eller skott.</summary>
    public int StrikeTimer { get; internal set; }

    /// <summary>Tick kvar av striden: så länge tappar soldaten humör dubbelt så fort. Noll utanför strid.</summary>
    public int CombatTicks { get; internal set; }

    /// <summary>Sammanstötningar soldaten har överlevt. Efter tre får hen medaljen.</summary>
    public int Clashes { get; internal set; }

    /// <summary>Korken på snöret: +1 i anfall.</summary>
    public bool Medal { get; internal set; }

    /// <summary>Bränsle kvar i tick (traktorn).</summary>
    public int Fuel { get; internal set; }

    /// <summary>Fienden soldaten slåss mot just nu: personens id, eller -1.</summary>
    public int Foe { get; internal set; } = -1;

    /// <summary>
    /// Åt vilket håll soldaten är vänd, som Group.Directions: mot den hen slåss med, dit hen går, eller dit gruppen är vänd.
    /// Den som blir slagen från sidan eller bakifrån tappar dubbelt.
    /// </summary>
    public int Facing { get; internal set; } = 4;

    /// <summary>Ticket då soldaten senast tog ett steg. Den som har stått still kan ta emot en stormning.</summary>
    public int LastStepAt { get; internal set; }

    /// <summary>Tick kvar av språnget när gruppen stormar, eller noll.</summary>
    public int StormTicks { get; internal set; }

    /// <summary>Tick tills soldaten har hämtat andan efter en stormning: så länge går hen långsammare och har sämre försvar.</summary>
    public int WindedTicks { get; internal set; }

    /// <summary>
    /// Fram till det ticket går soldaten sin väg ur en strid, i stället för att stanna för den som står intill (GameState.Leave.cs). Ligger
    /// det bakåt i tiden är det då soldaten blev upphunnen eller var framme. Noll: har aldrig dragit sig ur en strid.
    /// </summary>
    public int LeavesUntil { get; internal set; }

    /// <summary>Språnget är på Holgers visselpipa. Då blir ingen andfådd efteråt.</summary>
    public bool OnSignal { get; internal set; }

    /// <summary>Tick kvar av dragspelet: så länge går personen fortare.</summary>
    public int HurryTicks { get; internal set; }

    /// <summary>Hur många som slåss med eller är på väg mot soldaten. Räknas ut i varje tick, så det står inte i kontrollsumman.</summary>
    internal int Pursuers { get; set; }

    /// <summary>Kafferasten pågår och soldaten har inte fått sin kopp än.</summary>
    public bool CoffeeDue { get; internal set; }

    /// <summary>Spelaren har sagt att gruppen ska matas, och soldaten har inte ätit än.</summary>
    public bool MealDue { get; internal set; }

    /// <summary>Skickad till kafferepet av spelaren, eller tillbakakallad därifrån.</summary>
    public MealTrip MealTrip { get; internal set; }

    /// <summary>Det hen har ätit under måltiden: en bit per rad i food.json. En portion av varje sort.</summary>
    internal int Plate { get; set; }

    /// <summary>Kaffedrängens bricka: koppar kaffe, portioner mat och vilken mat.</summary>
    public int TrayCoffee { get; internal set; }

    /// <summary>Kopparna med surrogat på brickan. De räcks när kaffet är slut.</summary>
    public int TraySurrogate { get; internal set; }

    /// <summary>Alla koppar på brickan.</summary>
    public int TrayCups => TrayCoffee + TraySurrogate;
    public int TrayFood { get; internal set; }
    public int TrayFoodGood { get; internal set; } = -1;

    /// <summary>Fiendebyggnaden soldaten slår på (gärdsgård, vedtrave, hundkoja), eller -1.</summary>
    public int FoeBuilding { get; internal set; } = -1;

    /// <summary>
    /// Huset som stänger enda vägen till BreachTo och som soldaten bryter sig igenom, eller -1 (GameState.Breach.cs).
    /// </summary>
    public int Breach { get; internal set; } = -1;
    internal TilePoint BreachTo { get; set; }

    public TilePoint Tile { get; internal set; }
    public TilePoint From { get; internal set; }

    /// <summary>Hur långt in på steget från From till Tile, av StepTotal. Kan gå över StepTotal när steget är klart.</summary>
    public int StepProgress { get; internal set; }
    public int StepTotal { get; internal set; }

    public PersonJob Job { get; internal set; }

    /// <summary>Jobbets mål: leveransens, byggets eller arbetsplatsens id. -1 när inget.</summary>
    public int Target { get; internal set; } = -1;

    /// <summary>Stigrutan en hantlangare trampar.</summary>
    public TilePoint TargetTile { get; internal set; }

    public int Timer { get; internal set; }

    /// <summary>Hur länge samlaren gick ut till sin ruta. Arbetet där kortas med gångtiden fram och tillbaka.</summary>
    public int TripTicks { get; internal set; }

    /// <summary>Varan personen bär, eller -1.</summary>
    public int Carrying { get; internal set; } = -1;

    /// <summary>Hur många av varan personen bär. Drängen tar två åt gången. Noll när hen inte bär något.</summary>
    public int CarryingCount { get; internal set; }

    /// <summary>Så många av samma vara bäraren orkar på en tur.</summary>
    public int Load { get; internal set; } = 1;

    /// <summary>Hur länge personen väntat på en full stigruta.</summary>
    public int WaitTicks { get; internal set; }

    /// <summary>Inne i en byggnad: syns inte och tar ingen plats på stigen.</summary>
    public bool Inside { get; internal set; }

    /// <summary>Humöret, 0–100. Ersätter både hunger och hälsa.</summary>
    public int Mood { get; internal set; }

    /// <summary>Tick kvar tills humöret sjunker en enhet.</summary>
    public int MoodTimer { get; internal set; }

    /// <summary>Tick kvar av bonusarna från maten: fart (pannkakor), arbete (svagdricka) och anfall (sylt).</summary>
    public int SpeedBonusTicks { get; internal set; }
    public int WorkBonusTicks { get; internal set; }
    public int AttackBonusTicks { get; internal set; }

    /// <summary>Varför personen står still just nu, och hur länge till.</summary>
    public PauseKind Pause { get; internal set; }
    public int PauseTicks { get; internal set; }

    /// <summary>Drängen: tick kvar till nästa pipa. Under noll är han sen med den.</summary>
    public int PipeTimer { get; internal set; }

    /// <summary>Till det här ticket blir personen inte skrämd eller biten igen.</summary>
    public int CalmUntil { get; internal set; }

    /// <summary>Till det här ticket är suggan mätt på potatis, eller hönan utsövd.</summary>
    public int SatedUntil { get; internal set; }

    /// <summary>Till vilket tick varje lag ser personen (Eyes.Side), eller null när ingen har gjort det. Se sim/Sight.</summary>
    internal int[]? SeenUntil { get; set; }

    internal readonly List<TilePoint> Path = new();
    internal int PathIndex;

    internal Person(int id, byte owner, PersonRole role, string profession, TilePoint tile, int speed, int mood, int moodTimer)
    {
        Mood = mood;
        MoodTimer = moodTimer;
        Id = id;
        Owner = owner;
        Role = role;
        Profession = profession;
        Tile = tile;
        From = tile;
        Speed = speed;
    }

    /// <summary>Rutor kvar på vägen.</summary>
    public int StepsLeft => IntMath.Max(0, Path.Count - 1 - PathIndex);

    /// <summary>
    /// Rutan före From och rutan efter Tile på vägen, för den som ritar en mjuk linje genom rutorna. Där vägen börjar
    /// eller slutar är svaret From och Tile själva.
    /// </summary>
    public (TilePoint Before, TilePoint After) Around => (
        PathIndex >= 2 && PathIndex - 1 < Path.Count && Path[PathIndex - 1] == From ? Path[PathIndex - 2] : From,
        PathIndex + 1 < Path.Count && Path[PathIndex] == Tile ? Path[PathIndex + 1] : Tile);

    public bool IsMoving => PathIndex < Path.Count - 1 || StepProgress < StepTotal;

    internal void AddToHash(ref StateHasher h)
    {
        h.Add(Id);
        h.Add(Owner);
        h.Add((byte)Role);
        h.Add(Profession.Length);
        foreach (char c in Profession) h.Add((int)c);
        h.Add(Speed);
        h.Add(Tile.X);
        h.Add(Tile.Y);
        h.Add(From.X);
        h.Add(From.Y);
        h.Add(StepProgress);
        h.Add(StepTotal);
        h.Add((byte)Job);
        h.Add(Target);
        h.Add(TargetTile.X);
        h.Add(TargetTile.Y);
        h.Add(Timer);
        h.Add(TripTicks);
        h.Add(Carrying);
        h.Add(CarryingCount);
        h.Add(Load);
        h.Add(WaitTicks);
        h.Add(Inside);
        h.Add(Mood);
        h.Add(MoodTimer);
        h.Add(SpeedBonusTicks);
        h.Add(WorkBonusTicks);
        h.Add(AttackBonusTicks);
        h.Add(Unit);
        h.Add(Group);
        h.Add(Shots);
        h.Add(ReloadTicks);
        h.Add(StrikeTimer);
        h.Add(CombatTicks);
        h.Add(Clashes);
        h.Add(Medal);
        h.Add(Fuel);
        h.Add(Foe);
        h.Add(FoeBuilding);
        h.Add(Facing);
        h.Add(LastStepAt);
        h.Add(StormTicks);
        h.Add(WindedTicks);
        h.Add(LeavesUntil);
        h.Add(OnSignal);
        h.Add(HurryTicks);
        h.Add(Breach);
        h.Add(BreachTo.X);
        h.Add(BreachTo.Y);
        h.Add(CoffeeDue);
        h.Add(MealDue);
        // Bara när det finns något att säga: en match där ingen har matat en grupp har samma summa som förut.
        if (MealTrip != MealTrip.None) h.Add((byte)MealTrip);
        h.Add(Plate);
        h.Add(TrayCoffee);
        h.Add(TraySurrogate);
        h.Add(TrayFood);
        h.Add(TrayFoodGood);
        h.Add((byte)Pause);
        h.Add(PauseTicks);
        h.Add(PipeTimer);
        h.Add(CalmUntil);
        h.Add(SatedUntil);
        h.Add(PathIndex);
        h.Add(Path.Count);
        foreach (var p in Path)
        {
            h.Add(p.X);
            h.Add(p.Y);
        }
    }
}
