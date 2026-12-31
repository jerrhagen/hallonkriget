namespace Hallonkriget.Sim.Commands;

/// <summary>
/// Allt en spelare kan göra är ett kommando. Gränssnittet, nätverket och datorspelaren
/// skapar kommandon; bara GameState.Tick ändrar spelet.
/// </summary>
public enum CommandType : byte
{
    None = 0,

    // 1 och 2 var fas 0:s vandrare. Numren används inte igen, så att gamla repriser inte betyder något annat.

    /// <summary>Placera en byggplats. A: byggnadstyp (nummer i buildings.json), B och C: övre vänstra rutan.</summary>
    PlaceBuilding = 3,

    /// <summary>Välj recept. A: byggnadens id, B: receptets nummer, eller -1 för att turas om.</summary>
    SelectRecipe = 4,

    /// <summary>Planera en stig på en ruta. A och B: rutan. En hantlangare trampar upp den.</summary>
    PlanPath = 5,

    /// <summary>Ställ ett yrke i Lillstugans kö. A: Lillstugans id, B: yrkets nummer i professions.json.</summary>
    Train = 6,

    /// <summary>
    /// Ta bort en plats i Lillstugans kö. A: Lillstugans id, B: platsen räknad från 1, eller 0 för den sista.
    /// Den som redan utbildas går inte att ta bort.
    /// </summary>
    CancelTraining = 7,

    /// <summary>
    /// Spärra en vara i en byggnad, eller häv spärren: den bärs inte dit. A: byggnadens id, B: varan, C: 1 spärrad, 0 öppen.
    /// I ett förråd betyder det "ta inte emot".
    /// </summary>
    BlockGood = 8,

    /// <summary>Beställ en enhet i logen. A: logens id, B: enhetens nummer i units.json, C: hur många beställningar.</summary>
    Equip = 9,

    /// <summary>Flytta en grupp. A: gruppen, B och C: rutan där främsta raden ska stå.</summary>
    MoveGroup = 10,

    /// <summary>Anfall en fiendegrupp. A: gruppen, B: fiendegruppen.</summary>
    AttackGroup = 11,

    /// <summary>Gå till en fiendebyggnad och ta den. A: gruppen, B: byggnadens id.</summary>
    AttackBuilding = 12,

    /// <summary>Ändra formationen. A: gruppen, B: hur många i bredd.</summary>
    SetFormation = 13,

    /// <summary>Vänd gruppen. A: gruppen, B: riktningen 0–7, norr först och sedan medurs.</summary>
    TurnGroup = 14,

    /// <summary>Dela gruppen i två. A: gruppen.</summary>
    SplitGroup = 15,

    /// <summary>Slå ihop två grupper av samma slag. A: gruppen som blir kvar, B: den som går in i den.</summary>
    MergeGroups = 16,

    /// <summary>Stanna där gruppen står. A: gruppen.</summary>
    HaltGroup = 17,

    /// <summary>Lägg ut en råttfälla. A och B: rutan. En hantlangare gillrar den.</summary>
    PlaceTrap = 18,

    /// <summary>
    /// Lämna över den egna gården till datorspelaren, för gott. A: svårighetsgraden (Difficulty). I multiplayer
    /// lägger värden kommandot i den försvunna spelarens namn, så att alla kör det i samma steg.
    /// </summary>
    ComputerTakeover = 19,

    /// <summary>Riv ett hus, en byggplats, en gärdsgård eller ett staket. A: byggnadens id. Startbyggnaden går inte att riva.</summary>
    Demolish = 20,

    /// <summary>Ta bort en stigruta, planerad, upptrampad eller grusad. Väntar den på grus är det bara det som tas tillbaka. A och B: rutan.</summary>
    RemovePath = 21,

    /// <summary>Husets prioritet hos bärarna. A: byggnadens id, B: 0 låg, 1 vanlig, 2 hög (Priority).</summary>
    SetPriority = 22,

    /// <summary>"Lämna inte ut" i ett förråd, eller häv det. A: förrådets id, B: varan, C: 1 spärrad, 0 öppen.</summary>
    HoldGood = 23,

    /// <summary>Mata en grupp: kaffedrängen kommer med mat, eller så går de själva och äter. A: gruppen.</summary>
    FeedGroup = 24,

    /// <summary>Grusa en stigruta. A och B: rutan. Bärare bär dit stenen och en hantlangare lägger den.</summary>
    PlanGravel = 25,

    /// <summary>
    /// Ändra logens kö. A: logens id, B: enhetens nummer i units.json, C: så många beställningar till, eller färre med
    /// minus. De görs i tur och ordning när rekryterna och utrustningen finns.
    /// </summary>
    OrderUnits = 26,

    /// <summary>
    /// Skicka Sixten eller Major. A och B: rutan. C: byggnadens id, eller -1 för bara rutan. Hos grannen stjäl katten ur huset
    /// eller sätter sig på bordet, och hunden skrämmer dem som går förbi. En egen hundkoja: hunden följer med. Den egna stugan: hem.
    /// </summary>
    SendScout = 27,

    /// <summary>Storma: gruppen springer de sista rutorna mot den närmaste fienden, och det första slaget blir hårdare. A: gruppen.</summary>
    StormGroup = 28,

    /// <summary>Använd en av gubbens egenskaper där han står. A: platsen i HeroRules.Abilities.</summary>
    UseAbility = 29,

    /// <summary>Använd det gubben har i fickan.</summary>
    UsePocket = 30,

    /// <summary>
    /// Ångra matningen av en grupp: den som är på väg till kafferepet vänder tillbaka, och kaffedrängen går hem eller till
    /// någon annan. Den som redan äter äter klart. A: gruppen.
    /// </summary>
    CancelFeeding = 31,

    /// <summary>
    /// Reträtt: gruppen kommer loss ur en strid, springer rakt bort från fienden och ställer upp sig igen med ansiktet mot den. A: gruppen.
    /// </summary>
    RetreatGroup = 32,

    // 33–39 är lediga för reglerna. Från 40: det som bara finns när flera spelar.

    /// <summary>
    /// En människa som tappade kontakten får tillbaka gården av datorn. A: spelaren. Värden lägger det i sin egen lista när
    /// hen har räknat ikapp.
    /// </summary>
    HumanReturns = 40,

    /// <summary>Skicka varor ur förråden till en lagkamrat. A: spelaren, B: varan, C: hur många, högst GameState.ParcelMax.</summary>
    SendGoods = 41,
}

/// <summary>Ett kommando: vem, när, vad och upp till tre heltalsparametrar.</summary>
public readonly record struct Command(int Tick, byte Player, CommandType Type, int A = 0, int B = 0, int C = 0);
