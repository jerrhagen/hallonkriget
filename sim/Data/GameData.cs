using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Hallonkriget.Sim.Determinism;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Sim.Data;

/// <summary>En vara. Numret är platsen i goods.json och används överallt i simuleringen.</summary>
public sealed record GoodDef(int Index, string Id, string Name);

/// <summary>Ett antal av en vara, med varans nummer.</summary>
public readonly record struct GoodAmount(int Good, int Count);

/// <summary>
/// Ett recept: det som går in, det som kommer ut och hur många tick det tar. Lanthandelns byten är
/// också recept, och en del av dem finns bara för ett läger.
/// </summary>
public sealed record Recipe(GoodAmount[] In, GoodAmount[] Out, int Ticks, FactionRule Faction = FactionRule.Both, GatherDef? Gather = null)
{
    public bool AllowedFor(Faction faction) => Faction switch
    {
        FactionRule.Torpet => faction == Sim.Faction.Torpet,
        FactionRule.Storgarden => faction == Sim.Faction.Storgarden,
        _ => true,
    };
}

/// <summary>
/// Det en samlare tar från kartan: terrängen, hur långt bort från dörren och, för det som tar slut,
/// hur mycket en ruta ger innan den blir glänta (PerTile, noll för det som aldrig tar slut).
/// PlantEvery: en ny gran per så många fällda.
/// </summary>
public sealed record GatherDef(Terrain Terrain, int Radius, int PerTile = 0, int PlantEvery = 0);

/// <summary>Vad mat på kafferepet kan ge utöver humöret.</summary>
public enum FoodBonus : byte
{
    None,
    Speed,   // "fart": går fortare
    Work,    // "arbete": arbetar fortare
    Attack,  // "anfall": soldater slår hårdare (fas 3)
}

/// <summary>
/// Mat på kafferepet: hur mycket humör den ger. With: maten äts bara till någon av de varorna (sylt på pannkakor och på
/// knäckebröd). Tomt för det som går att äta som det är.
/// </summary>
public sealed record FoodDef(int Good, int Mood, int[] With, FoodBonus Bonus, int BonusPercent, int BonusTicks)
{
    public bool IsMeal => With.Length == 0;
}

/// <summary>
/// Reglerna för arbete ute på kartan, från "outdoor" i buildings.json, i tick. TreeGrowTicks och
/// CropGrowTicks är perioden för ett växtsteg; MinWorkTicks är det kortaste arbetet på en ruta, när
/// gångtiden har ätit upp resten av receptets tid; RetryTicks är hur länge en samlare utan något att
/// hämta väntar innan hen letar igen.
/// </summary>
public sealed record OutdoorRules(int TreeGrowTicks, int CropGrowTicks, int MinWorkTicks, int RetryTicks, int HandTicks)
{
    public static readonly OutdoorRules Default = new(1500, 300, 30, 20, 600);
}

/// <summary>Humörets regler från food.json, i tick. StartSpread: så mycket lägre börjar varje person i startfolket än den före. PortionTicks: så länge sitter man med en portion.</summary>
public sealed record MoodRules(int Max, int TicksPerPoint, int EatAt, int RestTicks, int StartSpread = 0, int PortionTicks = 1)
{
    public static readonly MoodRules Default = new(100, 6 * GameState.TicksPerSecond, 30, 180 * GameState.TicksPerSecond);
}

/// <summary>Hur ett lägers bärare går och bär: farten i samma enhet som Person.Speed, och hur många av samma vara per tur.</summary>
public readonly record struct CarrierDef(int Speed, int Load)
{
    public static readonly CarrierDef Default = new(GameState.WalkSpeed, 1);
}

/// <summary>Ett yrke. Tool är verktyget Lillstugan förbrukar, eller -1. Bäraren har en egen fart och last per läger.</summary>
public sealed record ProfessionDef(int Index, string Id, string Name, PersonRole Role, int Tool)
{
    /// <summary>Yrket när de är flera: "Kokerskor", "Bönder". Det mesta slutar på -are och heter likadant.</summary>
    public string Many { get; init; } = Name;

    public CarrierDef Torpet { get; init; } = CarrierDef.Default;
    public CarrierDef Storgarden { get; init; } = CarrierDef.Default;

    /// <summary>Så mycket dyrare än den är att gå på räknas en ruta utan väg, när bäraren letar väg. Noll: hen genar.</summary>
    public int OffPath { get; init; }

    public CarrierDef For(Faction faction) => faction == Faction.Torpet ? Torpet : Storgarden;
}

/// <summary>
/// Lanthandelns regler utöver priserna (data/trade.json). Enough: per vara, så många får ligga på gården innan handlaren slutar
/// köpa, noll utan gräns. PerSoldier: så många till för varje man i armén. Leave: per vara, så mycket av betalningen lämnar han åt de andra husen. Turns: det han turas om att köpa.
/// </summary>
public sealed record TradeRules(int[] Enough, int[] PerSoldier, int[] Leave, int[] Turns)
{
    public static readonly TradeRules Default = new(System.Array.Empty<int>(), System.Array.Empty<int>(), System.Array.Empty<int>(), System.Array.Empty<int>());

    public int EnoughOf(int good) => good < Enough.Length ? Enough[good] : 0;

    public int PerSoldierOf(int good) => good < PerSoldier.Length ? PerSoldier[good] : 0;

    public int LeaveOf(int good) => good < Leave.Length ? Leave[good] : 0;

    internal void AddToHash(ref StateHasher h)
    {
        foreach (var table in new[] { Enough, PerSoldier, Leave, Turns })
        {
            h.Add(table.Length);
            foreach (int n in table) h.Add(n);
        }
    }
}

/// <summary>
/// Grusvägen: stenen per ruta, tiden det tar att lägga den, hur många som ryms på en ruta och hur många bärare som får bära
/// sten till vägar på en gång.
/// </summary>
public sealed record GravelRules(GoodAmount Stone, int LayTicks, int PeoplePerTile, int Carriers);

/// <summary>Ett yrke och hur många.</summary>
public readonly record struct ProfessionAmount(int Profession, int Count);

/// <summary>Lillstugan: tid per utbildning, hur lång kön får vara och vad som betalar (ett av alternativen).</summary>
public sealed record SchoolDef(int Ticks, int QueueLimit, GoodAmount[][] Pay);

/// <summary>Avståndsvapnens ammunition: varan och hur många skott en vara ger.</summary>
public sealed record AmmoDef(int Good, int ShotsPerGood);

/// <summary>Skräms: sänker fiendens humör inom radien varje sekund. TimidOnly: bara höns och pysslingar.</summary>
public sealed record ScareDef(int Radius, int PerSecond, bool TimidOnly);

/// <summary>Bränsle: en vara räcker så här många tick (traktorns bensin).</summary>
public sealed record FuelDef(int Good, int Ticks);

/// <summary>Stridens regler från units.json, i tick där det är tid.</summary>
public sealed record CombatRules(int StrikeTicks, int Sight, int GroupMax, int MaxShots, int SoldierHungerPercent,
    int CombatHungerPercent, int MedalAfter, int CaptureTicks, int BarracksStock,
    int BreakEveryTicks = 6000, int BreakTicks = 600, int NoCoffeeMood = 20, int Tray = 4, int SoldierEatAt = 60,
    int TrayCoffee = 10, int ServeRadius = 2, int SurrogateMood = 5, int HouseStrength = 150, int HoldRadius = 8, int ChaseRadius = 8)
{
    /// <summary>
    /// Per vara: ligger så många färdiga på gården gör husen inga fler, noll när det inte finns någon gräns. Raden GearPerRecruit
    /// säger om det får vara en till för varje rekryt som väntar.
    /// </summary>
    public int[] GearEnough { get; init; } = System.Array.Empty<int>();

    /// <summary>
    /// Så länge ska någon ha stått vid dörren för att ta ett förråd. Ett vanligt hus tar CaptureTicks, och hur många som står där
    /// spelar ingen roll.
    /// </summary>
    public int StoreCaptureTicks { get; init; }

    /// <summary>Så länge tar det för ägaren att ta tillbaka sitt hus, också ett förråd.</summary>
    public int RetakeTicks { get; init; }

    /// <summary>Så länge står djuren vid en dörr innan den som arbetar där går hem.</summary>
    public int ChaseOutTicks { get; init; }

    /// <summary>Per vara: det en ensam rekryt bär, till skillnad från maskinerna och djurens saker.</summary>
    public bool[] GearPerRecruit { get; init; } = System.Array.Empty<bool>();

    /// <summary>Per vara: enheten som är ensam om den och som gården bara får ha ett visst antal av (kon till Rosa), annars -1.</summary>
    public int[] GearOnlyFor { get; init; } = System.Array.Empty<int>();

    /// <summary>Stormningens regler. Utan dem stormar ingen.</summary>
    public StormRules Storm { get; init; } = new(0, 100, 0, 100, 0, 0, 0, 0);

    /// <summary>Reträttens regler. Utan dem kommer ingen loss ur en strid.</summary>
    public RetreatRules Retreat { get; init; } = new(0, 0, 0, 0, 0);

    public static readonly CombatRules Default = new(20, 6, 20, 10, 150, 200, 3, 200, 20);
}

/// <summary>
/// Att storma: så länge springer de och så fort (i procent av gången), så länge är de andfådda efteråt, så fort går de då och så mycket
/// sämre är försvaret. Reach är hur nära fienden måste vara, i rutor, RestTicks vilan innan gruppen kan storma igen och CrashMood
/// det man tappar av att springa in i en gärdsgård.
/// </summary>
public sealed record StormRules(int Ticks, int SpeedPercent, int WindedTicks, int WindedSpeedPercent, int WindedDefence, int Reach, int RestTicks, int CrashMood);

/// <summary>
/// Reträtten: så länge tar det att vända sig om, så länge varar den allt som allt, så många rutor bort ställer de upp sig, så nära ska
/// fienden vara, och så länge måste gruppen vila innan den kan göra om det. Farten och andfåddheten är stormningens.
/// </summary>
public sealed record RetreatRules(int TurnTicks, int Ticks, int Distance, int Reach, int RestTicks);

/// <summary>
/// En stridsenhet från units.json. Attack och Defence är humör per slag, Mood enhetens max.
/// Speed är personens fart i samma enhet som Person.Speed. Range noll är närstrid.
/// </summary>
public sealed class UnitDef
{
    public int Index { get; init; }
    public string Id { get; init; } = "";
    public string Name { get; init; } = "";

    /// <summary>Namnet, figuren och beskrivningen på var gård. Räfsbrigaden heter Krattkompaniet på Torpet, men reglerna är samma.</summary>
    public UnitLook Torpet { get; init; } = new("", "");
    public UnitLook Storgarden { get; init; } = new("", "");
    public UnitLook LookOf(Faction faction) => faction == Sim.Faction.Torpet ? Torpet : Storgarden;
    public string NameIn(Faction faction) => LookOf(faction).Name;

    public FactionRule Faction { get; init; }
    public int Attack { get; init; }
    public int Defence { get; init; }
    public int Mood { get; init; }
    public int Speed { get; init; }
    public int Range { get; init; }

    /// <summary>Fiender närmare än så går inte att skjuta på: den som når fram till katapulten är säker.</summary>
    public int MinRange { get; init; }

    /// <summary>Skottet träffar alla fiender inom så många rutor från nedslaget. Noll: bara en.</summary>
    public int Splash { get; init; }

    /// <summary>Anfallet på nära håll för den som skjuter men har slut på skott. Noll: slåss inte utan skott.</summary>
    public int Melee { get; init; }

    /// <summary>Hur nära en närstridsenhet når, i rutor. Hundkojans kedja når 2.</summary>
    public int Reach { get; init; } = 1;
    public int Recruits { get; init; }

    /// <summary>Så många figurer ger en beställning i logen. Utrustningen gäller per figur.</summary>
    public int Squad { get; init; } = 1;
    public int GroupMax { get; init; }

    /// <summary>Högst så många åt gången på en gård: det finns bara en Rosa. Noll: ingen gräns.</summary>
    public int MostPerFarm { get; init; }
    public GoodAmount[] Gear { get; init; } = Array.Empty<GoodAmount>();
    public AmmoDef? Ammo { get; init; }
    public int MaxShots { get; init; }
    public ScareDef? Scare { get; init; }
    public FuelDef? Fuel { get; init; }

    /// <summary>Så mycket mer anfall har det första slaget efter en stormning. Noll: enheten stormar inte.</summary>
    public int Storm { get; init; }

    /// <summary>Den som träffas av stormningen knuffas ett steg bakåt (kavalleriet).</summary>
    public bool Pushes { get; init; }

    /// <summary>Tar emot den som stormar med vapnet framför sig, när den står still och är vänd dit (högafflarna).</summary>
    public bool Braces { get; init; }

    /// <summary>Ett djur, eller någon som rider eller kör ett. Smällare skrämmer det.</summary>
    public bool Animal { get; init; }

    /// <summary>Höns: tappar dubbelt av skräms.</summary>
    public bool Timid { get; init; }
    public bool BreaksWalls { get; init; }

    /// <summary>Går som fordon: inte i myr.</summary>
    public bool Vehicle { get; init; }

    /// <summary>Kaffedrängen: bär kaffe och mat till soldaterna.</summary>
    public bool Server { get; init; }

    /// <summary>Gubben: finns från start, en per sida.</summary>
    public bool Hero { get; init; }

    /// <summary>
    /// Gubbens kompisgäng: finns från start när två gårdar möts med platser (GameState.HasGang) och går inte att beställa. Den som ger upp vilar
    /// hemma och går sedan tillbaka till de andra.
    /// </summary>
    public bool Gang { get; init; }

    /// <summary>
    /// Hör till stugan: gubben och hans gäng. De är aldrig hungriga, får tillbaka humöret hemma, tar inga av grannens hus och räknas
    /// varken i armén eller i hallonsnåret.
    /// </summary>
    public bool Household => Hero || Gang;

    /// <summary>Gubben: så många tick tar det att ladda om hemma vid stugan, utan att det kostar någon vara. Noll för andra.</summary>
    public int ReloadAtHomeTicks { get; init; }
    public bool ReloadsAtHome => ReloadAtHomeTicks > 0;

    /// <summary>Träffar en gång av så många, och den som träffas ger upp direkt. Noll: vanlig träff.</summary>
    public int HitOneIn { get; init; }

    /// <summary>Så mycket humör kostar en sådan träff den andra gubben, i stället för allt.</summary>
    public int HeroHit { get; init; }

    /// <summary>Byggnaden enheten sitter i (vedtraven, hundkojan), annars null.</summary>
    public string? Fixed { get; init; }

    /// <summary>Det hunden i kojan äter, eller -1.</summary>
    public int Eats { get; init; } = -1;

    public bool IsRanged => Range > 0;

    /// <summary>
    /// Kan enheten ta ett hus? Det krävs en människa vid dörren: gäss och höns jagar ut folket och står i vägen, men
    /// ett förråd tar de inte. Gubben tar bara tillbaka gårdens egna, och gänget räknas inte vid husen (GameState.Defence.cs).
    /// </summary>
    public bool TakesHouses => Recruits > 0 || Household;

    public bool AllowedFor(Faction faction) => Faction switch
    {
        FactionRule.Torpet => faction == Sim.Faction.Torpet,
        FactionRule.Storgarden => faction == Sim.Faction.Storgarden,
        _ => true,
    };
}

/// <summary>Vilket läger som kan bygga en byggnad.</summary>
public enum FactionRule : byte
{
    Both,
    Torpet,
    Storgarden,
}

/// <summary>
/// En byggnadstyp från buildings.json. Storlek i rutor, kostnad i varor, byggtid och cykeltider i tick.
/// Storage större än noll betyder ett förråd (stugan, boden) som tar emot och lämnar ut allt.
/// </summary>
public sealed class BuildingDef
{
    public int Index { get; init; }
    public string Id { get; init; } = "";
    public string Name { get; init; } = "";
    public int Width { get; init; }
    public int Height { get; init; }
    public FactionRule Faction { get; init; }
    public string? Worker { get; init; }
    public bool Buildable { get; init; }
    public GoodAmount[] Cost { get; init; } = Array.Empty<GoodAmount>();
    public int BuildTicks { get; init; }
    public int Storage { get; init; }
    public GoodAmount[] StartStock { get; init; } = Array.Empty<GoodAmount>();
    /// <summary>Det byggnaden samlar från kartan, för alla recept som inte har ett eget.</summary>
    public GatherDef? Gather { get; init; }
    public Terrain? GathersFrom => Gather?.Terrain;

    /// <summary>Arbetaren går ut på kartan och arbetar där: samlare, och bonden på sin åker.</summary>
    public bool WorksOutside => _worksOutside ??= Gather is not null || FieldWidth > 0 || Array.Exists(Recipes, r => r.Gather is not null);
    [Replay.NotSaved] private bool? _worksOutside;
    public int GatherRadius => Gather?.Radius ?? 0;

    /// <summary>Receptet som är valt från början, eller -1: turas om.</summary>
    public int DefaultRecipe { get; init; } = -1;

    /// <summary>Odlingsrutor till höger om byggnaden (åkern), i rutor. Noll när inga.</summary>
    public int FieldWidth { get; init; }
    public int FieldHeight { get; init; }

    /// <summary>
    /// Mjölkpallen: receptet görs klockan åtta varje morgon utom på söndagen, på en gång så många gånger som varorna
    /// räcker till, men högst så här många. Noll för andra hus.
    /// </summary>
    public int MorningTrades { get; init; }
    public Recipe[] Recipes { get; init; } = Array.Empty<Recipe>();

    /// <summary>Sovplatser när byggnaden är färdig. Summan är befolkningstaket.</summary>
    public int Beds { get; init; }

    /// <summary>De som finns från start, för startbyggnaden.</summary>
    public ProfessionAmount[] StartPeople { get; init; } = Array.Empty<ProfessionAmount>();

    /// <summary>Kafferepet: hur många portioner bordet rymmer. Noll för andra byggnader.</summary>
    public int Table { get; init; }

    /// <summary>Kafferepet: hur många som sitter och äter samtidigt. Noll: hur många som helst.</summary>
    public int Seats { get; init; }

    /// <summary>Får sina varor före andra hus, designdokumentet (Bärare och logistik).</summary>
    public bool HighPriority { get; init; }

    /// <summary>Huset får sina varor sist så länge spelaren inte har valt vad det ska göra (last_until_chosen).</summary>
    public bool LastUntilChosen { get; init; }

    /// <summary>Högst så många portioner av samma mat på bordet, så att den billigaste inte tränger ut den bästa.</summary>
    public int PerFood { get; init; }

    /// <summary>Varor byggnaden tar emot utöver recepten: maten på kafferepet, kaffet och verktygen i Lillstugan.</summary>
    public int[] Accepts { get; init; } = Array.Empty<int>();

    /// <summary>Logen tar bara emot det ägarens läger kan utrusta med. Annars samma som Accepts.</summary>
    internal int[] AcceptsTorpet { get; init; } = Array.Empty<int>();
    internal int[] AcceptsStorgarden { get; init; } = Array.Empty<int>();

    public int[] AcceptsFor(Faction faction) => faction == Sim.Faction.Torpet ? AcceptsTorpet : AcceptsStorgarden;

    /// <summary>Högst så många per spelare i lägret (hundkojan), noll när det inte finns någon gräns.</summary>
    public int MaxTorpet { get; init; }
    public int MaxStorgarden { get; init; }

    public int MaxFor(Faction faction) => faction == Sim.Faction.Torpet ? MaxTorpet : MaxStorgarden;

    /// <summary>Varor som är spärrade från början (kaffet på kafferepet). Spelaren kan ändra det.</summary>
    public int[] Blocked { get; init; } = Array.Empty<int>();

    /// <summary>Varför de är det, till spelaren: rutan om varan säger det tills någon har rört låset.</summary>
    public string BlockedWhy { get; init; } = "";

    /// <summary>Terräng som ska ligga intill byggnaden, som landsvägen vid lanthandeln.</summary>
    public Terrain? NextTo { get; init; }

    /// <summary>Lanthandeln: recepten är byten, och inget görs förrän spelaren valt ett.</summary>
    public bool IsTrade { get; init; }

    public bool ClosedSundays { get; init; }

    public SchoolDef? School { get; init; }

    /// <summary>Logen: tar emot utrustningen och gör soldater av rekryter.</summary>
    public bool Barracks { get; init; }

    /// <summary>Hur många av varje vara inlagret rymmer. Fem, utom i logen och där ett recept tar fler (traktorns järn).</summary>
    public int StockLimit { get; init; } = Sim.Buildings.Building.StockLimit;

    /// <summary>Enheten som sitter i byggnaden (vedtraven, hundkojan), eller -1.</summary>
    public int FixedUnit { get; internal set; } = -1;

    /// <summary>Gärdsgård och staket: en ruta med hållfasthet, som hindrar alla utom de som slår sönder den.</summary>
    public int Wall { get; init; }
    public bool IsWall => Wall > 0;

    public bool IsStorage => Storage > 0;

    public bool AllowedFor(Faction faction) => Faction switch
    {
        FactionRule.Torpet => faction == Sim.Faction.Torpet,
        FactionRule.Storgarden => faction == Sim.Faction.Storgarden,
        _ => true,
    };
}

/// <summary>
/// Speldata från data/*.json, läst vid matchstart. Alla datorer i en match ska ha samma data;
/// Fingerprint är en kontrollsumma över innehållet och ingår i GameState.Hash().
/// </summary>
public sealed class GameData
{
    public IReadOnlyList<GoodDef> Goods { get; }
    public IReadOnlyList<BuildingDef> Buildings { get; }

    /// <summary>Maten i den ordning den äts, det bästa först.</summary>
    public IReadOnlyList<FoodDef> Foods { get; }
    public MoodRules Mood { get; }
    public OutdoorRules Outdoor { get; private init; } = OutdoorRules.Default;

    /// <summary>Gården i en snabbstartad match för lägret, eller null när datan inte har någon.</summary>
    public QuickStartDef? QuickStartFor(Faction faction) => faction == Faction.Torpet ? _quickTorpet : _quickStorgarden;
    private readonly QuickStartDef? _quickTorpet, _quickStorgarden;

    /// <summary>
    /// Det som skiljer lägrens gårdar åt i en vanlig match redan när den börjar (data/start.json), eller null när datan inte
    /// har något.
    /// </summary>
    public QuickStartDef? StartFor(Faction faction) => faction == Faction.Torpet ? _startTorpet : _startStorgarden;
    private readonly QuickStartDef? _startTorpet, _startStorgarden;

    /// <summary>Vad som krävs för att vinna vid hallonsnåret, eller null när datan inte har något om det.</summary>
    public ThicketRules? Thicket { get; }

    /// <summary>
    /// Hur långt man ser i en match där valet är Bara det man ser (sim/Sight). Står inte i Fingerprint, så att en match där allt
    /// syns har samma kontrollsummor som före valet fanns. Se FingerprintFor.
    /// </summary>
    public SightRules? Sight { get; }

    /// <summary>
    /// Reglerna för platserna i en match där valet Platser är på (sim/Places). Står inte i Fingerprint, av samma skäl som Sight.
    /// </summary>
    public PlaceRules? Places { get; }

    /// <summary>Det som är annorlunda på ett slagfält (sim/Battlefield). Står inte i Fingerprint, av samma skäl som Sight.</summary>
    public BattlefieldRules Battlefield { get; }

    /// <summary>Det Algot och Holger kan göra. Gäller i alla matcher.</summary>
    public HeroRules Heroes { get; }

    /// <summary>När handlaren slutar köpa och vad han lämnar kvar.</summary>
    public TradeRules Trade { get; }

    /// <summary>Grusvägens regler, eller null när datan inte har någon.</summary>
    public GravelRules? Gravel { get; }
    public IReadOnlyList<ProfessionDef> Professions { get; }

    /// <summary>Hur gärna bärarna håller sig på stigen, se ProfessionDef.OffPath.</summary>
    public int CarrierOffPath { get; }
    public IReadOnlyList<UnitDef> Units { get; }
    public CombatRules Combat { get; }

    /// <summary>Datorspelarens plan från data/ai/dator.json, eller null utan datorspelare.</summary>
    public Ai.ComputerPlan? Computer { get; }
    /// <summary>De komiska detaljernas regler från data/humor.json, eller null när datan inte har några.</summary>
    public HumorRules? Humor { get; }
    public ulong Fingerprint { get; }

    public static readonly GameData Empty = new(Array.Empty<GoodDef>(), Array.Empty<BuildingDef>(),
        Array.Empty<FoodDef>(), MoodRules.Default, Array.Empty<ProfessionDef>(), Array.Empty<UnitDef>(), CombatRules.Default);

    private GameData(GoodDef[] goods, BuildingDef[] buildings, FoodDef[] foods, MoodRules mood, ProfessionDef[] professions,
        UnitDef[] units, CombatRules combat, Ai.ComputerPlan? computer = null, OutdoorRules? outdoor = null, GravelRules? gravel = null, (QuickStartDef Torpet, QuickStartDef Storgarden)? quick = null, (QuickStartDef Torpet, QuickStartDef Storgarden)? start = null, ThicketRules? thicket = null, HumorRules? humor = null, TradeRules? trade = null, SightRules? sight = null, HeroRules? heroes = null, PlaceRules? places = null, BattlefieldRules? battlefield = null)
    {
        Humor = humor;
        (_quickTorpet, _quickStorgarden) = (quick?.Torpet, quick?.Storgarden);
        (_startTorpet, _startStorgarden) = (start?.Torpet, start?.Storgarden);
        Thicket = thicket;
        Sight = sight;
        Heroes = heroes ?? HeroRules.None;
        Places = places;
        Battlefield = battlefield ?? BattlefieldRules.None;
        Trade = trade ?? TradeRules.Default;
        Gravel = gravel;
        Outdoor = outdoor ?? OutdoorRules.Default;
        Computer = computer;
        Goods = goods;
        Buildings = buildings;
        Foods = foods;
        Mood = mood;
        Professions = professions;
        foreach (var p in professions) if (p.Role == PersonRole.Carrier) CarrierOffPath = p.OffPath;
        Units = units;
        Combat = combat;
        _onlyGear = OnlyGear();
        Fingerprint = ComputeFingerprint();
    }

    /// <summary>Utrustning och ammunition som inte går till något annat än logen: inget yrke, bygge, bord eller recept tar den.</summary>
    public bool IsOnlyGear(int good) => _onlyGear[good];
    private readonly bool[] _onlyGear;

    private bool[] OnlyGear()
    {
        var only = new bool[Goods.Count];
        foreach (var u in Units)
        {
            foreach (var a in u.Gear) only[a.Good] = true;
            if (u.Ammo is { } ammo) only[ammo.Good] = true;
        }
        foreach (var p in Professions) if (p.Tool >= 0) only[p.Tool] = false;
        foreach (var d in Buildings)
        {
            foreach (var c in d.Cost) only[c.Good] = false;
            foreach (var r in d.Recipes) foreach (var a in r.In) only[a.Good] = false;
            if (!d.Barracks) foreach (int g in d.Accepts) only[g] = false;
        }
        return only;
    }

    /// <summary>Läser alla datafiler med readFile("goods.json") och så vidare.</summary>
    /// <param name="everything">
    /// Tar med det som är avstängt ("off": true i filerna): enheter, varor, recept och byten som är ritade och beskrivna men
    /// inte med i spelet än. För tester och provscener; en sådan match har en annan kontrollsumma än de vanliga.
    /// </param>
    public static GameData FromFiles(Func<string, string> readFile, bool everything = false)
    {
        var data = Parse(
            readFile("goods.json"), readFile("buildings.json"),
            readFile("food.json"), readFile("professions.json"), readFile("trade.json"), readFile("units.json"),
            readFile("ai/dator.json"), readFile("snabbstart.json"), readFile("start.json"), readFile("snaret.json"), readFile("humor.json"), readFile("sikt.json"), readFile("gubbarna.json"), readFile("platser.json"), readFile("slagfalt.json"), everything);
        data.Campaign = Sim.Campaign.MissionReader.Read(data, readFile);
        return data;
    }

    /// <summary>Kampanjens uppdrag. Tom när datan inte är läst med FromFiles.</summary>
    public Sim.Campaign.CampaignDef Campaign { get; private set; } = Sim.Campaign.CampaignDef.Empty;

    /// <summary>
    /// Kontrollsumman för en match: speldatan, och uppdraget, siktens tal, platsernas eller slagfältets om de gäller. De ingår inte i
    /// Fingerprint, så att en ändring i ett uppdrag bara gör det uppdragets sparfiler och repriser ogiltiga, en ändring i sikt.json
    /// bara dem där man bara ser det man ser, en i platser.json bara dem med platser och en i slagfalt.json bara dem på ett slagfält
    /// (MapDef.IsBattlefield). I ett uppdrag syns alltid allt, och där finns varken platser eller slagfält.
    /// </summary>
    public ulong FingerprintFor(Sim.Campaign.Mission? mission, SightRule sight = SightRule.All, PlaceRule places = PlaceRule.None, bool battlefield = false)
    {
        var seen = sight == SightRule.All ? null : Sight;
        var held = places == PlaceRule.None ? null : Places;
        if (mission is null && seen is null && held is null && !battlefield) return Fingerprint;
        var h = new StateHasher();
        h.Add(Fingerprint);
        if (mission is not null) h.Add(mission.Fingerprint);
        else
        {
            seen?.AddToHash(ref h);
            if (held is not null) AddPlacesToHash(ref h, true);
            if (battlefield) Battlefield.AddToHash(ref h);
        }
        return h.Value;
    }

    public UnitDef Unit(string id)
    {
        foreach (var u in Units) if (u.Id == id) return u;
        throw new KeyNotFoundException($"Okänd enhet: {id}");
    }

    public int ProfessionIndex(string id)
    {
        foreach (var p in Professions) if (p.Id == id) return p.Index;
        throw new KeyNotFoundException($"Okänt yrke: {id}");
    }

    /// <summary>Hur mycket humör varan ger på kafferepet, eller null om den inte är mat.</summary>
    public FoodDef? Food(int good)
    {
        foreach (var f in Foods) if (f.Good == good) return f;
        return null;
    }

    public int GoodIndex(string id)
    {
        foreach (var g in Goods) if (g.Id == id) return g.Index;
        throw new KeyNotFoundException($"Okänd vara: {id}");
    }

    public BuildingDef Building(string id)
    {
        foreach (var b in Buildings) if (b.Id == id) return b;
        throw new KeyNotFoundException($"Okänd byggnad: {id}");
    }

    /// <summary>
    /// Läser goods.json, buildings.json och de andra filerna. De som saknas (i tester) blir tomma:
    /// ingen mat, inga yrken att kontrollera mot och inga byten. Kastar GameDataException med en
    /// förklaring om något är fel.
    /// </summary>
    public static GameData Parse(string goodsJson, string buildingsJson,
        string? foodJson = null, string? professionsJson = null, string? tradeJson = null, string? unitsJson = null,
        string? computerJson = null, string? quickStartJson = null, string? startJson = null, string? thicketJson = null, string? humorJson = null,
        string? sightJson = null, string? heroesJson = null, string? placesJson = null, string? battlefieldJson = null, bool everything = false)
    {
        // Det som är avstängt finns inte: ingen regel, ingen datorspelare och ingen kontrollsumma ser det.
        bool IsOff(JsonElement e) => !everything && e.TryGetProperty("off", out var off) && off.GetBoolean();

        var goods = new List<GoodDef>();
        using (var doc = JsonDocument.Parse(goodsJson))
        {
            foreach (var g in doc.RootElement.GetProperty("goods").EnumerateArray())
            {
                if (IsOff(g)) continue;
                string id = RequireString(g, "id", "vara");
                if (goods.Exists(x => x.Id == id)) throw new GameDataException($"Varan {id} finns två gånger");
                goods.Add(new GoodDef(goods.Count, id, RequireString(g, "name", id)));
            }
        }

        int Good(string id, string where)
        {
            foreach (var g in goods) if (g.Id == id) return g.Index;
            throw new GameDataException($"{where}: okänd vara {id}");
        }

        GoodAmount[] Amounts(JsonElement parent, string property, string where)
        {
            if (!parent.TryGetProperty(property, out var obj)) return Array.Empty<GoodAmount>();
            var list = new List<GoodAmount>();
            foreach (var p in obj.EnumerateObject())
            {
                int count = p.Value.GetInt32();
                if (count <= 0) throw new GameDataException($"{where}: {p.Name} måste vara minst 1");
                list.Add(new GoodAmount(Good(p.Name, where), count));
            }
            return list.ToArray();
        }

        var foods = new List<FoodDef>();
        var mood = MoodRules.Default;
        if (foodJson is not null)
        {
            using var doc = JsonDocument.Parse(foodJson);
            var m = doc.RootElement.GetProperty("mood");
            mood = new MoodRules(
                m.GetProperty("max").GetInt32(),
                m.GetProperty("seconds_per_point").GetInt32() * GameState.TicksPerSecond,
                m.GetProperty("eat_at").GetInt32(),
                m.GetProperty("rest_seconds").GetInt32() * GameState.TicksPerSecond,
                m.TryGetProperty("start_spread", out var ss) ? ss.GetInt32() : 0,
                m.GetProperty("portion_seconds").GetInt32() * GameState.TicksPerSecond);
            if (mood.Max <= 0 || mood.PortionTicks <= 0 || mood.TicksPerPoint <= 0 || mood.EatAt <= 0 || mood.EatAt >= mood.Max)
                throw new GameDataException("food.json: humörets regler går inte ihop");
            foreach (var f in doc.RootElement.GetProperty("food").EnumerateArray())
            {
                string id = RequireString(f, "good", "mat");
                int good = Good(id, "food.json");
                if (foods.Exists(x => x.Good == good)) throw new GameDataException($"food.json: {id} finns två gånger");
                int value = f.GetProperty("mood").GetInt32();
                if (value <= 0) throw new GameDataException($"food.json: {id} måste ge humör");
                // Arbetsbonusen räknas som ett extra tick var 100/procent:e tick, så över hundra går det inte att dela.
                if (f.TryGetProperty("percent", out var percent) && percent.GetInt32() is < 0 or > 100) throw new GameDataException($"food.json: {id} har en bonus utanför 0–100 procent");
                foods.Add(new FoodDef(good, value,
                    f.TryGetProperty("with", out var w) ? w.EnumerateArray().Select(x => Good(x.GetString()!, "food.json")).ToArray() : Array.Empty<int>(),
                    f.TryGetProperty("bonus", out var bo) ? ParseBonus(bo.GetString()!) : FoodBonus.None,
                    f.TryGetProperty("percent", out var pc) ? pc.GetInt32() : 0,
                    f.TryGetProperty("seconds", out var sc) ? sc.GetInt32() * GameState.TicksPerSecond : 0));
            }
        }

        var professions = new List<ProfessionDef>();
        if (professionsJson is not null)
        {
            using var doc = JsonDocument.Parse(professionsJson);
            foreach (var p in doc.RootElement.GetProperty("professions").EnumerateArray())
            {
                string id = RequireString(p, "id", "yrke");
                if (professions.Exists(x => x.Id == id)) throw new GameDataException($"Yrket {id} finns två gånger");
                var role = RequireString(p, "role", id) switch
                {
                    "carrier" => PersonRole.Carrier,
                    "laborer" => PersonRole.Laborer,
                    "worker" => PersonRole.Worker,
                    "recruit" => PersonRole.Recruit,
                    var r => throw new GameDataException($"{id}: okänd roll {r}"),
                };
                int tool = p.TryGetProperty("tool", out var t) ? Good(t.GetString()!, id) : -1;
                CarrierDef Carrier(string faction)
                {
                    if (!p.TryGetProperty(faction, out var c)) return CarrierDef.Default;
                    int speed = c.GetProperty("speed").GetInt32(), load = c.GetProperty("load").GetInt32();
                    if (speed < 1 || load < 1) throw new GameDataException($"{id}: fart och last ska vara minst 1");
                    // Hundradels rutor per sekund på upptrampad stig.
                    var carrier = new CarrierDef(speed * TerrainRules.PathStepCost * Pathfinder.Straight / (GameState.TicksPerSecond * 10), load);
                    // Farten räknas i heltal. Blir den noll kommer bäraren aldrig ur fläcken.
                    if (carrier.Speed < 1) throw new GameDataException($"{id}: farten {speed} är för låg för att räknas");
                    return carrier;
                }
                professions.Add(new ProfessionDef(professions.Count, id, RequireString(p, "name", id), role, tool)
                {
                    Many = p.TryGetProperty("many", out var many) ? many.GetString()! : RequireString(p, "name", id),
                    Torpet = Carrier("torpet"),
                    Storgarden = Carrier("storgarden"),
                    OffPath = p.TryGetProperty("off_path", out var off) ? off.GetInt32() : 0,
                });
            }
        }

        int Profession(string id, string where)
        {
            foreach (var p in professions) if (p.Id == id) return p.Index;
            throw new GameDataException($"{where}: okänt yrke {id}");
        }

        // Priset dras från inlagret. Noll vore gratis, och ett negativt pris lade dit varor.
        static int Price(JsonProperty p, string where) =>
            p.Value.GetInt32() is > 0 and var count ? count : throw new GameDataException($"{where}: {p.Name} måste kosta minst 1");

        var trade = new List<Recipe>();
        TradeRules? tradeRules = null;
        if (tradeJson is not null)
        {
            using var doc = JsonDocument.Parse(tradeJson);
            int ticks = doc.RootElement.GetProperty("seconds").GetInt32() * GameState.TicksPerSecond;
            if (ticks < 1) throw new GameDataException("trade.json: ett byte måste ta tid");
            int[] PerGood(string name)
            {
                var table = new int[goods.Count];
                if (doc.RootElement.TryGetProperty(name, out var rows))
                    foreach (var row in rows.EnumerateObject()) table[Good(row.Name, "trade.json")] = Price(row, "trade.json");
                return table;
            }
            var turns = new List<int>();
            if (doc.RootElement.TryGetProperty("turns", out var inTurn))
                foreach (var g in inTurn.EnumerateArray()) turns.Add(Good(g.GetString()!, "trade.json"));
            tradeRules = new TradeRules(PerGood("enough"), PerGood("per_soldier"), PerGood("leave"), turns.ToArray());
            // Annars vet ingen vilken av dem som är knappast.
            foreach (int g in turns) if (tradeRules.Enough[g] == 0) throw new GameDataException($"trade.json: {goods[g].Id} i turns måste ha en gräns i enough");
            foreach (var o in doc.RootElement.GetProperty("offers").EnumerateArray())
            {
                if (IsOff(o)) continue;
                int buy = Good(RequireString(o, "buy", "lanthandeln"), "trade.json");
                var faction = o.TryGetProperty("faction", out var fa) ? ParseFaction(fa.GetString()!, "trade.json") : FactionRule.Both;
                foreach (var pay in o.GetProperty("pay").EnumerateArray())
                {
                    var price = new List<GoodAmount>();
                    foreach (var p in pay.EnumerateObject()) price.Add(new GoodAmount(Good(p.Name, "trade.json"), Price(p, "trade.json")));
                    trade.Add(new Recipe(price.ToArray(), new[] { new GoodAmount(buy, 1) }, ticks, faction));
                }
            }
        }

        var (units, combat) = unitsJson is null ? (new List<UnitDef>(), CombatRules.Default) : ParseUnits(unitsJson, goods.Count, Good, Amounts, IsOff);
        // Logen tar emot utrustning, ammunition och bränsle till de enheter ägarens läger kan göra.
        List<int> Gear(Func<UnitDef, bool> which)
        {
            var list = new List<int>();
            foreach (var u in units)
            {
                if (u.Household || u.Fixed is not null || !which(u)) continue;
                foreach (var a in u.Gear) if (!list.Contains(a.Good)) list.Add(a.Good);
                if (u.Ammo is { } am && !list.Contains(am.Good)) list.Add(am.Good);
                if (u.Fuel is { } fu && !list.Contains(fu.Good)) list.Add(fu.Good);
            }
            return list;
        }
        var gear = Gear(_ => true);
        var gearTorpet = Gear(u => u.AllowedFor(Sim.Faction.Torpet));
        var gearStorgarden = Gear(u => u.AllowedFor(Sim.Faction.Storgarden));

        var buildings = new List<BuildingDef>();
        var outdoor = OutdoorRules.Default;
        GravelRules? gravel = null;
        using (var doc = JsonDocument.Parse(buildingsJson))
        {
            if (doc.RootElement.TryGetProperty("outdoor", out var od))
            {
                int Seconds(string name) => od.GetProperty(name).GetInt32() * GameState.TicksPerSecond;
                outdoor = new OutdoorRules(Seconds("tree_grow_seconds"), Seconds("crop_grow_seconds"),
                    Seconds("min_work_seconds"), Seconds("retry_seconds"), Seconds("hand_seconds"));
                if (outdoor.TreeGrowTicks < 1 || outdoor.CropGrowTicks < 1 || outdoor.MinWorkTicks < 1 || outdoor.RetryTicks < 1 || outdoor.HandTicks < 1
                    || outdoor.TreeGrowTicks % 7919 == 0 || outdoor.CropGrowTicks % 7919 == 0)
                    throw new GameDataException("buildings.json: outdoor ska ha tider över noll");
            }
            if (doc.RootElement.TryGetProperty("gravel", out var gr))
            {
                var cost = Amounts(gr, "cost", "gravel");
                if (cost.Length != 1) throw new GameDataException("buildings.json: gravel kostar en sorts vara");
                gravel = new GravelRules(cost[0], gr.GetProperty("lay_seconds").GetInt32() * GameState.TicksPerSecond,
                    gr.GetProperty("people_per_tile").GetInt32(), gr.GetProperty("carriers").GetInt32());
                if (gravel.LayTicks < 1 || gravel.PeoplePerTile < 1 || gravel.Carriers < 1) throw new GameDataException("buildings.json: gravel går inte ihop");
            }
            foreach (var b in doc.RootElement.GetProperty("buildings").EnumerateArray())
            {
                string id = RequireString(b, "id", "byggnad");
                if (buildings.Exists(x => x.Id == id)) throw new GameDataException($"Byggnaden {id} finns två gånger");

                var size = b.GetProperty("size");
                int w = size[0].GetInt32(), h = size[1].GetInt32();
                if (w is < 1 or > 3 || h is < 1 or > 3) throw new GameDataException($"{id}: storleken ska vara 1–3 rutor");

                var faction = ParseFaction(RequireString(b, "faction", id), id);

                bool buildable = !b.TryGetProperty("buildable", out var bb) || bb.GetBoolean();
                var cost = Amounts(b, "cost", id);
                if (buildable && cost.Length == 0) throw new GameDataException($"{id}: byggbar men saknar kostnad");

                // Designdokumentet: en liten byggnad tar ungefär en minut när materialet finns.
                int buildSeconds = b.TryGetProperty("build_seconds", out var bs) ? bs.GetInt32() : 30 + 30 * (w > h ? w : h);
                // Ett bygge är klart när arbetet har nått byggtiden. Med noll görs inget arbete, och huset blir aldrig färdigt.
                if (buildSeconds < 1) throw new GameDataException($"{id}: build_seconds måste vara minst 1");

                var gather = b.TryGetProperty("gathers", out var gt) ? ParseGather(gt, id) : null;

                var recipes = new List<Recipe>();
                if (b.TryGetProperty("recipes", out var rs))
                {
                    foreach (var r in rs.EnumerateArray())
                    {
                        if (IsOff(r)) continue;
                        int seconds = r.GetProperty("seconds").GetInt32();
                        if (seconds <= 0) throw new GameDataException($"{id}: receptets tid måste vara positiv");
                        var output = Amounts(r, "out", id);
                        if (output.Length == 0) throw new GameDataException($"{id}: ett recept måste ge något");
                        var recipeGather = r.TryGetProperty("gathers", out var rg) ? ParseGather(rg, id) : null;
                        var side = r.TryGetProperty("faction", out var rf) ? ParseFaction(rf.GetString()!, id) : FactionRule.Both;
                        recipes.Add(new Recipe(Amounts(r, "in", id), output, seconds * GameState.TicksPerSecond, side, recipeGather));
                    }
                }

                bool isTrade = b.TryGetProperty("trade", out var tr) && tr.GetBoolean();
                if (isTrade) recipes.AddRange(trade);

                string? worker = b.TryGetProperty("worker", out var wk) ? wk.GetString() : null;
                if (worker is not null && professions.Count > 0) Profession(worker, id);

                var startPeople = new List<ProfessionAmount>();
                if (b.TryGetProperty("start_people", out var sp))
                    foreach (var p in sp.EnumerateObject())
                        startPeople.Add(new ProfessionAmount(Profession(p.Name, id), p.Value.GetInt32()));

                int table = b.TryGetProperty("table", out var tb) ? tb.GetInt32() : 0;
                int perFood = b.TryGetProperty("per_food", out var pf) ? pf.GetInt32() : table;
                if (perFood < 0 || perFood > table) throw new GameDataException($"{id}: per_food ska vara mellan 1 och table");
                var accepts = new List<int>();
                if (table > 0) foreach (var f in foods) accepts.Add(f.Good);
                bool barracks = b.TryGetProperty("barracks", out var ba) && ba.GetBoolean();
                if (barracks) accepts.AddRange(gear);
                foreach (var u in units)
                {
                    if (u.Fixed != id) continue;
                    if (u.Ammo is { } fa) accepts.Add(fa.Good);
                    if (u.Eats >= 0) accepts.Add(u.Eats);
                }

                SchoolDef? school = null;
                if (b.TryGetProperty("school", out var sc))
                {
                    var pay = new List<GoodAmount[]>();
                    foreach (var p in sc.GetProperty("pay").EnumerateArray())
                    {
                        var price = new List<GoodAmount>();
                        foreach (var a in p.EnumerateObject()) price.Add(new GoodAmount(Good(a.Name, id), Price(a, id)));
                        pay.Add(price.ToArray());
                        foreach (var a in price) if (!accepts.Contains(a.Good)) accepts.Add(a.Good);
                    }
                    foreach (var p in professions)
                        if (p.Tool >= 0 && !accepts.Contains(p.Tool)) accepts.Add(p.Tool);
                    school = new SchoolDef(sc.GetProperty("seconds").GetInt32() * GameState.TicksPerSecond,
                        sc.GetProperty("queue").GetInt32(), pay.ToArray());
                }

                int defaultRecipe = b.TryGetProperty("default_recipe", out var dr) ? dr.GetInt32() : -1;
                if (defaultRecipe < -1 || defaultRecipe >= recipes.Count) throw new GameDataException($"{id}: default_recipe finns inte");
                int fieldW = 0, fieldH = 0;
                if (b.TryGetProperty("field", out var fd))
                {
                    fieldW = fd[0].GetInt32();
                    fieldH = fd[1].GetInt32();
                    if (fieldW is < 1 or > 3 || fieldH < 1 || fieldH > h) throw new GameDataException($"{id}: odlingsrutorna ska vara 1–3 breda och högst lika höga som byggnaden");
                }

                int maxTorpet = 0, maxStorgarden = 0;
                if (b.TryGetProperty("max_per_player", out var mp))
                {
                    maxTorpet = mp.GetProperty("torpet").GetInt32();
                    maxStorgarden = mp.GetProperty("storgarden").GetInt32();
                    if (maxTorpet < 1 || maxStorgarden < 1) throw new GameDataException($"{id}: max_per_player måste vara minst 1");
                }

                int mornings = b.TryGetProperty("morning_trades", out var mt) ? mt.GetInt32() : 0;
                if (mornings < 0) throw new GameDataException($"{id}: morning_trades kan inte vara mindre än noll");

                // Inlagret ska rymma en hel omgång av varje recept.
                int stock = barracks ? combat.BarracksStock : Sim.Buildings.Building.StockLimit;
                foreach (var r in recipes)
                    foreach (var a in r.In) stock = IntMath.Max(stock, a.Count * IntMath.Max(1, mornings));

                var blocked = new List<int>();
                if (b.TryGetProperty("blocked", out var bl))
                    foreach (var g in bl.EnumerateArray()) blocked.Add(Good(g.GetString()!, id));

                buildings.Add(new BuildingDef
                {
                    Index = buildings.Count,
                    Id = id,
                    Name = RequireString(b, "name", id),
                    Width = w,
                    Height = h,
                    Faction = faction,
                    Worker = worker,
                    Buildable = buildable,
                    Cost = cost,
                    BuildTicks = buildSeconds * GameState.TicksPerSecond,
                    Storage = b.TryGetProperty("storage", out var st) ? st.GetInt32() : 0,
                    StartStock = Amounts(b, "start_stock", id),
                    Gather = gather,
                    DefaultRecipe = defaultRecipe,
                    FieldWidth = fieldW,
                    FieldHeight = fieldH,
                    MorningTrades = mornings,
                    Recipes = recipes.ToArray(),
                    Beds = b.TryGetProperty("beds", out var bd) ? bd.GetInt32() : 1,
                    StartPeople = startPeople.ToArray(),
                    Table = table,
                    Seats = b.TryGetProperty("seats", out var se) ? se.GetInt32() : 0,
                    PerFood = perFood,
                    HighPriority = b.TryGetProperty("high_priority", out var hp) && hp.GetBoolean(),
                    LastUntilChosen = b.TryGetProperty("last_until_chosen", out var luc) && luc.GetBoolean(),
                    Accepts = accepts.ToArray(),
                    AcceptsTorpet = (barracks ? gearTorpet : accepts).ToArray(),
                    AcceptsStorgarden = (barracks ? gearStorgarden : accepts).ToArray(),
                    MaxTorpet = maxTorpet,
                    MaxStorgarden = maxStorgarden,
                    Blocked = blocked.ToArray(),
                    BlockedWhy = b.TryGetProperty("blocked_why", out var why) ? why.GetString()! : "",
                    NextTo = b.TryGetProperty("next_to", out var nt) ? ParseTerrain(nt.GetString()!, id) : null,
                    IsTrade = isTrade,
                    ClosedSundays = b.TryGetProperty("closed_sundays", out var cs) && cs.GetBoolean(),
                    School = school,
                    Barracks = barracks,
                    Wall = b.TryGetProperty("wall", out var wl) ? wl.GetInt32() : 0,
                    StockLimit = stock,
                });
            }
        }
        foreach (var u in units)
        {
            if (u.Fixed is null) continue;
            var home = buildings.Find(x => x.Id == u.Fixed) ?? throw new GameDataException($"{u.Id}: okänd byggnad {u.Fixed}");
            home.FixedUnit = u.Index;
        }
        var computer = computerJson is null ? null : Ai.ComputerPlan.Parse(computerJson, goods, buildings, units);
        (QuickStartDef, QuickStartDef)? Farms(string? json, string file)
        {
            if (json is null) return null;
            using var doc = JsonDocument.Parse(json);
            QuickStartDef Farm(string name, Faction side) => QuickStartDef.Parse(doc.RootElement.GetProperty(name), $"{file}, {name}", side, buildings, professions, Good, Amounts);
            return (Farm("torpet", Sim.Faction.Torpet), Farm("storgarden", Sim.Faction.Storgarden));
        }
        var heroes = heroesJson is null ? HeroRules.None : HeroRules.Parse(heroesJson, Amounts, everything);
        return new GameData(goods.ToArray(), buildings.ToArray(), foods.ToArray(), mood, professions.ToArray(),
            units.ToArray(), combat, computer, outdoor, gravel,
            Farms(quickStartJson, "snabbstart.json"), Farms(startJson, "start.json"), thicketJson is null ? null : ThicketRules.Parse(thicketJson),
            humorJson is null ? null : HumorRules.Parse(humorJson, Good, units), tradeRules, sightJson is null ? null : SightRules.Parse(sightJson, buildings),
            heroes, placesJson is null ? null : PlaceRules.Parse(placesJson, Amounts, heroes), battlefieldJson is null ? null : BattlefieldRules.Parse(battlefieldJson));
    }

    private static (List<UnitDef>, CombatRules) ParseUnits(string json, int goodCount, Func<string, string, int> good,
        Func<JsonElement, string, string, GoodAmount[]> amounts, Func<JsonElement, bool> isOff)
    {
        using var doc = JsonDocument.Parse(json);
        var r = doc.RootElement.GetProperty("rules");
        int Rule(string name) => r.GetProperty(name).GetInt32();
        var combat = new CombatRules(
            Rule("strike_seconds") * GameState.TicksPerSecond, Rule("sight"), Rule("group_max"), Rule("max_shots"),
            Rule("soldier_hunger_percent"), Rule("combat_hunger_percent"), Rule("medal_after"),
            Rule("capture_seconds") * GameState.TicksPerSecond, Rule("logen_stock"),
            Rule("coffee_break_minutes") * 60 * GameState.TicksPerSecond, Rule("coffee_break_seconds") * GameState.TicksPerSecond,
            Rule("no_coffee_mood"), Rule("tray"), Rule("soldier_eat_percent"), Rule("tray_coffee"), Rule("serve_radius"), Rule("surrogate_mood"), Rule("house_strength"), Rule("hold_radius"), Rule("chase_radius"))
        {
            StoreCaptureTicks = Rule("capture_store_seconds") * GameState.TicksPerSecond,
            RetakeTicks = Rule("retake_seconds") * GameState.TicksPerSecond,
            ChaseOutTicks = Rule("chase_out_seconds") * GameState.TicksPerSecond,
        };
        if (r.TryGetProperty("storm", out var st))
        {
            int Of(string name) => st.GetProperty(name).GetInt32();
            combat = combat with
            {
                Storm = new StormRules(Of("seconds") * GameState.TicksPerSecond, Of("speed_percent"), Of("winded_seconds") * GameState.TicksPerSecond, Of("winded_speed_percent"),
                    Of("winded_defence"), Of("reach"), Of("rest_seconds") * GameState.TicksPerSecond, Of("crash_mood")),
            };
            if (combat.Storm.Ticks <= 0 || combat.Storm.SpeedPercent < 100 || combat.Storm.WindedSpeedPercent is < 1 or > 100 || combat.Storm.RestTicks < combat.Storm.Ticks)
                throw new GameDataException("units.json: stormningens siffror går inte ihop");
        }
        if (r.TryGetProperty("retreat", out var rt))
        {
            int Of(string name) => rt.GetProperty(name).GetInt32();
            int turn = Of("turn_tenths") * GameState.TicksPerSecond / 10;
            combat = combat with { Retreat = new RetreatRules(turn, turn + Of("seconds") * GameState.TicksPerSecond, Of("distance"), Of("reach"), Of("rest_seconds") * GameState.TicksPerSecond) };
            if (turn < 0 || combat.Retreat.Ticks <= turn || combat.Retreat.Distance < 2 || combat.Retreat.Reach < 1 || combat.Retreat.RestTicks < combat.Retreat.Ticks || combat.Storm.Ticks <= 0)
                throw new GameDataException("units.json: reträttens siffror går inte ihop");
        }
        // ChaseOutTicks: hönsen vid en dörr räknas i jämna sådana tider, så noll vore en division med noll.
        if (combat.StrikeTicks <= 0 || combat.Sight <= 0 || combat.GroupMax <= 0 || combat.SoldierHungerPercent <= 0 || combat.CombatHungerPercent <= 0
            || combat.TrayCoffee < combat.Tray || combat.ServeRadius < 1 || combat.HouseStrength < 1 || combat.CaptureTicks < 1
            || combat.StoreCaptureTicks < 1 || combat.RetakeTicks < 1 || combat.ChaseOutTicks < 1)
            throw new GameDataException("units.json: reglerna går inte ihop");

        var units = new List<UnitDef>();
        UnitLook.Check(doc.RootElement);
        foreach (var u in doc.RootElement.GetProperty("units").EnumerateArray())
        {
            if (isOff(u)) continue;
            string id = RequireString(u, "id", "enhet"), name = RequireString(u, "name", id);
            if (units.Exists(x => x.Id == id)) throw new GameDataException($"Enheten {id} finns två gånger");
            int Int(string name, int fallback = 0) => u.TryGetProperty(name, out var v) ? v.GetInt32() : fallback;
            bool Flag(string name) => u.TryGetProperty(name, out var v) && v.GetBoolean();

            AmmoDef? ammo = null;
            if (u.TryGetProperty("ammo", out var am))
                ammo = new AmmoDef(good(RequireString(am, "good", id), id), am.GetProperty("shots").GetInt32());
            ScareDef? scare = null;
            if (u.TryGetProperty("scare", out var sc))
                scare = new ScareDef(sc.GetProperty("radius").GetInt32(), sc.GetProperty("per_second").GetInt32(),
                    sc.TryGetProperty("timid_only", out var to) && to.GetBoolean());
            FuelDef? fuel = null;
            if (u.TryGetProperty("fuel", out var fu))
                fuel = new FuelDef(good(RequireString(fu, "good", id), id), fu.GetProperty("seconds").GetInt32() * GameState.TicksPerSecond);

            var unit = new UnitDef
            {
                Index = units.Count,
                Id = id,
                Name = name,
                Torpet = UnitLook.Read(doc.RootElement, "torpet", id, name),
                Storgarden = UnitLook.Read(doc.RootElement, "storgarden", id, name),
                Faction = ParseFaction(RequireString(u, "faction", id), id),
                Attack = Int("attack"),
                Defence = Int("defence"),
                Mood = Int("mood"),
                // Tiondels rutor per sekund på gräs, som Person.Speed: gräs kostar 8 per steg, så 80 per ruta och sekund.
                Speed = Int("speed") * TerrainRules.StepCost(Terrain.Clearing, MoveClass.Foot) * Pathfinder.Straight / GameState.TicksPerSecond,
                Range = Int("range"),
                Melee = Int("melee"),
                Splash = Int("splash"),
                MinRange = Int("min_range"),
                Reach = Int("reach", 1),
                Recruits = Int("recruits"),
                Squad = Int("squad", 1),
                GroupMax = Int("group_max", combat.GroupMax),
                MostPerFarm = Int("most_per_farm"),
                Gear = amounts(u, "gear", id),
                Ammo = ammo,
                MaxShots = ammo is null && Int("reload_at_home_seconds") == 0 ? 0 : Int("max_shots", combat.MaxShots),
                Scare = scare,
                Fuel = fuel,
                Storm = Int("storm"),
                Pushes = Flag("pushes"),
                Braces = Flag("braces"),
                Timid = Flag("timid"),
                BreaksWalls = Flag("breaks_walls"),
                Vehicle = Flag("vehicle"),
                Server = Flag("server"),
                Hero = Flag("hero"),
                Gang = Flag("gang"),
                ReloadAtHomeTicks = Int("reload_at_home_seconds") * GameState.TicksPerSecond,
                HitOneIn = Int("hit_one_in"),
                HeroHit = Int("hero_hit"),
                Animal = Flag("animal"),
                Fixed = u.TryGetProperty("fixed", out var fx) ? fx.GetString() : null,
                Eats = u.TryGetProperty("eats", out var ea) ? good(ea.GetString()!, id) : -1,
            };
            if (unit.Mood <= 0 || unit.Squad <= 0 || unit.GroupMax <= 0 || unit.Recruits < 0 || unit.Attack < 0 || unit.Defence < 0)
                throw new GameDataException($"{id}: siffrorna går inte ihop");
            if (unit.Fixed is null && !unit.Household && unit.Gear.Length == 0 && unit.Recruits == 0)
                throw new GameDataException($"{id}: kostar ingenting i logen");
            // Den som inte sitter i ett hus ska kunna gå, och den som skjuter ska få skott av sin ammunition.
            if (unit.Fixed is null && unit.Speed < 1) throw new GameDataException($"{id}: saknar fart");
            if (unit.Ammo is { ShotsPerGood: < 1 }) throw new GameDataException($"{id}: ammunitionen måste ge minst ett skott");
            if (units.Exists(x => x.Gang)) throw new GameDataException($"{units[^1].Id} (gang) ska stå sist bland enheterna");
            units.Add(unit);
        }

        var enough = new int[goodCount];
        var perRecruit = new bool[goodCount];
        if (r.TryGetProperty("gear_enough", out var limits))
            foreach (var g in limits.EnumerateObject())
            {
                int index = good(g.Name, "gear_enough");
                enough[index] = g.Value.GetInt32();
                if (enough[index] < 1) throw new GameDataException($"gear_enough: {g.Name} måste vara minst 1");
                var user = units.Find(u => Array.Exists(u.Gear, a => a.Good == index)) ?? throw new GameDataException($"gear_enough: ingen enhet använder {g.Name}");
                perRecruit[index] = user is { Recruits: 1, GroupMax: > 1 };
            }
        var onlyFor = new int[goodCount];
        for (int g = 0; g < goodCount; g++)
        {
            var users = units.FindAll(u => Array.Exists(u.Gear, a => a.Good == g));
            onlyFor[g] = users.Count == 1 && users[0].MostPerFarm > 0 ? users[0].Index : -1;
        }
        return (units, combat with { GearEnough = enough, GearPerRecruit = perRecruit, GearOnlyFor = onlyFor });
    }

    private static string RequireString(JsonElement e, string property, string where)
    {
        if (!e.TryGetProperty(property, out var v) || v.ValueKind != JsonValueKind.String || v.GetString() is not { Length: > 0 } s)
            throw new GameDataException($"{where}: saknar {property}");
        return s;
    }

    private static GatherDef ParseGather(JsonElement g, string where)
    {
        var terrain = ParseTerrain(RequireString(g, "terrain", where), where);
        int radius = g.GetProperty("radius").GetInt32();
        int perTile = g.TryGetProperty("per_tile", out var pt) ? pt.GetInt32() : 0;
        int plantEvery = g.TryGetProperty("plant_every", out var pe) ? pe.GetInt32() : 0;
        if (radius < 0 || perTile is < 0 or > 255 || plantEvery < 0 || (plantEvery > 0 && perTile == 0))
            throw new GameDataException($"{where}: gathers går inte ihop");
        return new GatherDef(terrain, radius, perTile, plantEvery);
    }

    private static FoodBonus ParseBonus(string name) => name switch
    {
        "fart" => FoodBonus.Speed,
        "arbete" => FoodBonus.Work,
        "anfall" => FoodBonus.Attack,
        _ => throw new GameDataException($"food.json: okänd bonus {name}"),
    };

    /// <summary>Hur många procent bonusen ger, från den mat som ger den.</summary>
    public int BonusPercent(FoodBonus bonus)
    {
        foreach (var f in Foods) if (f.Bonus == bonus) return f.BonusPercent;
        return 0;
    }

    private static FactionRule ParseFaction(string name, string where) => name switch
    {
        "both" => FactionRule.Both,
        "torpet" => FactionRule.Torpet,
        "storgarden" => FactionRule.Storgarden,
        _ => throw new GameDataException($"{where}: okänt läger {name}"),
    };

    internal static Terrain ParseTerrain(string name, string where) => name switch
    {
        "clearing" => Terrain.Clearing,
        "stony" => Terrain.Stony,
        "forest" => Terrain.Forest,
        "meadow" => Terrain.Meadow,
        "bog" => Terrain.Bog,
        "water" => Terrain.Water,
        "scrap_heap" => Terrain.ScrapHeap,
        "raspberry_thicket" => Terrain.RaspberryThicket,
        "plum_tree" => Terrain.PlumTree,
        "road" => Terrain.Road,
        "cliff" => Terrain.Cliff,
        _ => throw new GameDataException($"{where}: okänd terräng {name}"),
    };

    /// <summary>Så många enheter finns i alla matcher: alla utom gänget, som står sist i units.json.</summary>
    internal int EquippedUnits => Units.Count > 0 && Units[^1].Gang ? Units.Count - 1 : Units.Count;

    /// <summary>Reglerna för platserna i en match där valet Platser är på, och gängets tal när det är med (GameState.HasGang).</summary>
    internal void AddPlacesToHash(ref StateHasher h, bool gang)
    {
        Places!.AddToHash(ref h, gang);
        foreach (var u in Units) if (gang && u.Gang) AddUnit(ref h, u);
    }

    private static void AddUnit(ref StateHasher h, UnitDef u)
    {
        AddString(ref h, u.Id);
        h.Add((byte)u.Faction);
        h.Add(u.Attack);
        h.Add(u.Defence);
        h.Add(u.Mood);
        h.Add(u.Speed);
        h.Add(u.Range);
        h.Add(u.Melee);
        h.Add(u.Splash);
        h.Add(u.MinRange);
        h.Add(u.Reach);
        h.Add(u.Recruits);
        h.Add(u.Squad);
        h.Add(u.GroupMax);
        h.Add(u.MostPerFarm);
        AddAmounts(ref h, u.Gear);
        h.Add(u.Ammo?.Good ?? -1);
        h.Add(u.Ammo?.ShotsPerGood ?? 0);
        h.Add(u.MaxShots);
        h.Add(u.Scare?.Radius ?? 0);
        h.Add(u.Scare?.PerSecond ?? 0);
        h.Add(u.Scare?.TimidOnly ?? false);
        h.Add(u.Fuel?.Good ?? -1);
        h.Add(u.Fuel?.Ticks ?? 0);
        h.Add(u.Storm);
        h.Add(u.Pushes);
        h.Add(u.Braces);
        h.Add(u.Timid);
        h.Add(u.BreaksWalls);
        h.Add(u.Vehicle);
        h.Add(u.Server);
        h.Add(u.Hero);
        h.Add(u.ReloadAtHomeTicks);
        h.Add(u.HitOneIn);
        h.Add(u.HeroHit);
        h.Add(u.Animal);
        AddString(ref h, u.Fixed ?? "");
        h.Add(u.Eats);
    }

    private ulong ComputeFingerprint()
    {
        var h = new StateHasher();
        h.Add(Goods.Count);
        foreach (var g in Goods) AddString(ref h, g.Id);
        h.Add(Buildings.Count);
        foreach (var b in Buildings)
        {
            AddString(ref h, b.Id);
            h.Add(b.Width);
            h.Add(b.Height);
            h.Add((byte)b.Faction);
            h.Add(b.Buildable);
            AddAmounts(ref h, b.Cost);
            h.Add(b.BuildTicks);
            h.Add(b.Storage);
            AddAmounts(ref h, b.StartStock);
            AddGather(ref h, b.Gather);
            h.Add(b.DefaultRecipe);
            h.Add(b.FieldWidth);
            h.Add(b.FieldHeight);
            h.Add(b.MorningTrades);
            h.Add(b.Recipes.Length);
            foreach (var r in b.Recipes)
            {
                AddAmounts(ref h, r.In);
                AddAmounts(ref h, r.Out);
                h.Add(r.Ticks);
                h.Add((byte)r.Faction);
                AddGather(ref h, r.Gather);
            }
            h.Add(b.Beds);
            h.Add(b.StartPeople.Length);
            foreach (var p in b.StartPeople)
            {
                h.Add(p.Profession);
                h.Add(p.Count);
            }
            h.Add(b.Table);
            h.Add(b.Seats);
            h.Add(b.PerFood);
            h.Add(b.HighPriority);
            h.Add(b.LastUntilChosen);
            h.Add(b.Accepts.Length);
            foreach (int g in b.Accepts) h.Add(g);
            h.Add(b.Blocked.Length);
            foreach (int g in b.Blocked) h.Add(g);
            h.Add(b.NextTo.HasValue ? (int)b.NextTo.Value : -1);
            h.Add(b.IsTrade);
            h.Add(b.ClosedSundays);
            h.Add(b.School is not null);
            if (b.School is { } s)
            {
                h.Add(s.Ticks);
                h.Add(s.QueueLimit);
                h.Add(s.Pay.Length);
                foreach (var p in s.Pay) AddAmounts(ref h, p);
            }
            AddString(ref h, b.Worker ?? "");
            h.Add(b.Barracks);
            h.Add(b.StockLimit);
            h.Add(b.MaxTorpet);
            h.Add(b.MaxStorgarden);
            h.Add(b.FixedUnit);
            h.Add(b.Wall);
        }
        h.Add(Combat.StrikeTicks);
        h.Add(Combat.Sight);
        h.Add(Combat.GroupMax);
        h.Add(Combat.MaxShots);
        h.Add(Combat.SoldierHungerPercent);
        h.Add(Combat.CombatHungerPercent);
        h.Add(Combat.MedalAfter);
        h.Add(Combat.CaptureTicks);
        h.Add(Combat.StoreCaptureTicks);
        h.Add(Combat.RetakeTicks);
        h.Add(Combat.ChaseOutTicks);
        h.Add(Combat.BarracksStock);
        h.Add(Combat.BreakEveryTicks);
        h.Add(Combat.BreakTicks);
        h.Add(Combat.NoCoffeeMood);
        h.Add(Combat.Tray);
        h.Add(Combat.SoldierEatAt);
        h.Add(Combat.HoldRadius);
        h.Add(Combat.ChaseRadius);
        h.Add(Combat.TrayCoffee);
        h.Add(Combat.ServeRadius);
        h.Add(Combat.SurrogateMood);
        h.Add(Combat.HouseStrength);
        foreach (int n in new[] { Combat.Storm.Ticks, Combat.Storm.SpeedPercent, Combat.Storm.WindedTicks, Combat.Storm.WindedSpeedPercent, Combat.Storm.WindedDefence,
            Combat.Storm.Reach, Combat.Storm.RestTicks, Combat.Storm.CrashMood,
            Combat.Retreat.TurnTicks, Combat.Retreat.Ticks, Combat.Retreat.Distance, Combat.Retreat.Reach, Combat.Retreat.RestTicks }) h.Add(n);
        foreach (int n in Combat.GearEnough) h.Add(n);
        Trade.AddToHash(ref h);
        h.Add(Computer is not null);
        Computer?.AddToHash(ref h);
        // Gänget finns bara i en match med platser, och ingår i summan bara där (AddPlacesToHash).
        h.Add(EquippedUnits);
        foreach (var u in Units) if (!u.Gang) AddUnit(ref h, u);
        h.Add(Outdoor.TreeGrowTicks);
        h.Add(Outdoor.CropGrowTicks);
        h.Add(Outdoor.MinWorkTicks);
        h.Add(Outdoor.RetryTicks);
        h.Add(Outdoor.HandTicks);
        h.Add(Gravel?.Stone.Good ?? -1);
        h.Add(Gravel?.Stone.Count ?? 0);
        h.Add(Gravel?.LayTicks ?? 0);
        h.Add(Gravel?.PeoplePerTile ?? 0);
        h.Add(Gravel?.Carriers ?? 0);
        h.Add(_quickTorpet is not null);
        _quickTorpet?.AddToHash(ref h);
        _quickStorgarden?.AddToHash(ref h);
        h.Add(_startTorpet is not null);
        _startTorpet?.AddToHash(ref h);
        _startStorgarden?.AddToHash(ref h);
        h.Add(Thicket is not null);
        Thicket?.AddToHash(ref h);
        Humor?.AddToHash(ref h);
        Heroes.AddToHash(ref h);
        h.Add(Mood.Max);
        h.Add(Mood.TicksPerPoint);
        h.Add(Mood.EatAt);
        h.Add(Mood.RestTicks);
        h.Add(Mood.StartSpread);
        h.Add(Mood.PortionTicks);
        h.Add(Foods.Count);
        foreach (var f in Foods)
        {
            h.Add(f.Good);
            h.Add(f.Mood);
            h.Add(f.With.Length);
            foreach (int w in f.With) h.Add(w);
            h.Add((byte)f.Bonus);
            h.Add(f.BonusPercent);
            h.Add(f.BonusTicks);
        }
        h.Add(Professions.Count);
        foreach (var p in Professions)
        {
            AddString(ref h, p.Id);
            h.Add((byte)p.Role);
            h.Add(p.Tool);
            h.Add(p.OffPath);
            h.Add(p.Torpet.Speed);
            h.Add(p.Torpet.Load);
            h.Add(p.Storgarden.Speed);
            h.Add(p.Storgarden.Load);
        }
        return h.Value;
    }

    private static void AddGather(ref StateHasher h, GatherDef? g)
    {
        h.Add(g is not null);
        if (g is null) return;
        h.Add((int)g.Terrain);
        h.Add(g.Radius);
        h.Add(g.PerTile);
        h.Add(g.PlantEvery);
    }

    private static void AddString(ref StateHasher h, string s)
    {
        h.Add(s.Length);
        foreach (char c in s) h.Add((int)c);
    }

    private static void AddAmounts(ref StateHasher h, GoodAmount[] amounts)
    {
        h.Add(amounts.Length);
        foreach (var a in amounts)
        {
            h.Add(a.Good);
            h.Add(a.Count);
        }
    }
}

/// <summary>Fel i datafilerna.</summary>
public sealed class GameDataException : Exception
{
    public GameDataException(string message) : base(message) { }
}
