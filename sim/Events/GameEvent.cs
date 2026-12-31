using Hallonkriget.Sim.Map;

namespace Hallonkriget.Sim.Events;

/// <summary>Vad som hände. Vilka fält som gäller står vid varje slag; de andra är -1.</summary>
public enum GameEventKind : byte
{
    /// <summary>Person slog Target, eller Building (en gärdsgård, vedtrave eller hund). At är den slagnes ruta.</summary>
    Strike,

    /// <summary>
    /// Person sköt. At är rutan där skottet slog ner. Target är den som träffades, eller -1 när ingen stod där.
    /// Building är huset när skottet gällde ett sådant.
    /// </summary>
    Shot,

    /// <summary>Vedtraven kastade eller hunden bet: Building är huset, Target den som träffades, At hens ruta.</summary>
    HouseStrike,

    /// <summary>Target klev i en råttfälla på At. Player är den som lade ut fällan.</summary>
    Trap,

    /// <summary>Person gav upp, av hunger eller stryk, på rutan At. Unit är enheten hen var, eller -1.</summary>
    GaveUp,

    /// <summary>Kafferasten är slut och Person fick inget kaffe.</summary>
    NoCoffee,

    /// <summary>Player har ställt sig vid dörren till Building och börjar ta det.</summary>
    CaptureStarted,

    /// <summary>Player har tagit Building.</summary>
    Taken,

    /// <summary>Ägaren (Player) har tagit tillbaka Building.</summary>
    Retaken,

    /// <summary>Bygget Building är klart.</summary>
    Built,

    /// <summary>Building är rivet och borta från kartan.</summary>
    Demolished,

    /// <summary>Person åt vid kafferepet Building. Good är det bästa hen fick.</summary>
    Ate,

    /// <summary>Target fick Good av kaffedrängen Person, eller hämtade kaffet själv på kafferepet Building (Person är då -1).</summary>
    Served,

    /// <summary>Djur från Player har stått vid Building så länge att de som arbetade där har gått hem. Unit är djurens enhet.</summary>
    ChasedOut,

    /// <summary>Player har slagit sönder Building, som stängde enda vägen fram.</summary>
    BrokenDown,

    // ---- Sixten och Major: Player är den vars katt eller hund det är. ----

    /// <summary>Player skickade sin katt eller hund till At. Building är huset, eller -1.</summary>
    ScoutSent,

    /// <summary>Katten tog Good ur Building. Good är -1 när det inte fanns något att ta.</summary>
    Stole,

    /// <summary>Katten kom hem med Good.</summary>
    BroughtHome,

    /// <summary>Katten satte sig på bordet i kafferepet Building.</summary>
    CatOnTable,

    /// <summary>Hunden skällde på At.</summary>
    Barked,

    /// <summary>Hunden bet Target på At.</summary>
    Bit,

    /// <summary>Hunden hämtade hunden i kojan Building.</summary>
    DogJoined,

    /// <summary>
    /// Players katt eller hund blev bortjagad på At. Person är soldaten, Building hundkojan, och Target spelaren vars katt eller
    /// hund jagade; de andra är -1.
    /// </summary>
    ChasedOff,

    // ---- Humorn i reglerna ----

    /// <summary>Person blev skrämd på At och tappade Good, eller -1 när hen inte bar något.</summary>
    Frightened,

    /// <summary>Person plockade upp Good från marken på At.</summary>
    PickedUp,

    /// <summary>Drängen Person stannade på At och tände pipan.</summary>
    LitPipe,

    /// <summary>Djuret Person stannade och åt sin godsak Good på At, ur Building eller från marken (-1): suggan potatis, Rosa hö.</summary>
    AteTreat,

    /// <summary>Hönan Person somnade på stående fot.</summary>
    FellAsleep,

    /// <summary>Det är kyrktid och Players soldater har tagit av sig mössan.</summary>
    ChurchBegan,

    /// <summary>Kaffedrängen Person bjöd fienden Target på kaffe.</summary>
    GuestServed,

    // ---- Stormningen ----

    /// <summary>Player har gett Target (en grupp) order att storma. At är där gruppen är.</summary>
    Storm,

    /// <summary>Person kom fram i språng och slog Target, på At. Kommer strax före slaget (Strike).</summary>
    Shock,

    /// <summary>Person sprang in i en gärdsgård eller rakt på Targets högaffel, på rutan At.</summary>
    Crash,

    /// <summary>Player har gett Target (en grupp) order om reträtt. At är där gruppen är.</summary>
    Retreat,

    // ---- Lag ----

    /// <summary>Player skickade Count av Good till lagkamraten Target.</summary>
    ParcelSent,

    /// <summary>Count av Good från Target är framme hos Player, i förrådet Building.</summary>
    ParcelArrived,

    // ---- Platserna (sim/Places): Place är platsens nummer i GameState.Places, och At dess ruta. ----

    /// <summary>Gubben Person står vid Place och börjar ta den åt Player.</summary>
    PlaceTaking,

    /// <summary>Player har hissat sin vimpel på Place. Target är spelaren vars vimpel satt där förut, eller -1.</summary>
    PlaceTaken,

    /// <summary>Place betalade Player: Count av Good till förrådet Building, eller Count i humör till alla när Good är -1.</summary>
    PlacePaid,

    // ---- Algot och Holger: Person är gubben, och At rutan där han står. ----

    /// <summary>Gubben fick saken Trick (platsen i HeroRules.Pocket) i fickan, på Place.</summary>
    PocketFilled,

    /// <summary>Gubben använde saken i fickan, Trick i HeroRules.Pocket. Count är hur många den tog på.</summary>
    PocketUsed,

    /// <summary>Gubben använde egenskapen Trick i HeroRules.Abilities. Count är hur många den tog på.</summary>
    AbilityUsed,

    /// <summary>Egenskapen Trick är fylld igen, hemma vid stugan.</summary>
    AbilityFilled,

    /// <summary>Players vedslunga kastade. At är rutan där veden slog ner, och Target den som träffades, eller -1.</summary>
    SlingThrew,

    /// <summary>Players vedslunga på At är borta. Person är fienden som välte den, eller -1 när tiden var ute.</summary>
    SlingDown,

    /// <summary>Players gubbe Person gick hem sur och tappade Trick (platsen i HeroRules.Pocket) på At.</summary>
    PocketDropped,

    /// <summary>Player fick Trick, som låg på At. Person är gubben som tog upp det, eller -1 när det var Sixten eller Major.</summary>
    PocketFound,
}

/// <summary>
/// En händelse i det senaste ticket. Player är den som gjorde det, om inget annat står vid slaget.
/// </summary>
public readonly record struct GameEvent(GameEventKind Kind, byte Player, int Person = -1, int Target = -1, int Building = -1,
    TilePoint At = default, int Good = -1, int Unit = -1, int Count = 0, int Place = -1, int Trick = -1);
