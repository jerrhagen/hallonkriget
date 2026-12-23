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

    /// <summary>Player har gett Target (en grupp) order att storma. At är där gruppen är.</summary>
    Storm,

    /// <summary>Person kom fram i språng och slog Target, på At. Kommer strax före slaget (Strike).</summary>
    Shock,

    /// <summary>Person sprang in i en gärdsgård eller rakt på Targets högaffel, på rutan At.</summary>
    Crash,
}

/// <summary>
/// En händelse i det senaste ticket. Player är den som gjorde det, om inget annat står vid slaget.
/// </summary>
public readonly record struct GameEvent(GameEventKind Kind, byte Player, int Person = -1, int Target = -1, int Building = -1,
    TilePoint At = default, int Good = -1, int Unit = -1);
