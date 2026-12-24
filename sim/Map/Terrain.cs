namespace Hallonkriget.Sim.Map;

/// <summary>Terrängen på en ruta. Se tabellen under Kartan i designdokumentet.</summary>
public enum Terrain : byte
{
    Clearing,          // glänta (gräs): allt kan byggas här
    Stony,             // stenig mark: sten, blir glänta när den är röjd
    Forest,            // granskog: timmer
    Meadow,            // äng: hö
    Bog,               // myr: bara gående
    Water,             // sjö och bäck
    ScrapHeap,         // skrothög
    RaspberryThicket,  // hallonsnår
    PlumTree,          // plommonträd
    Road,              // landsväg
    Field,             // odlad åker: hör till en åker, går att gå över men inte att bygga på
    Cliff,             // brant: berg i dagen där marken lutar för mycket. Ingen går över och inget byggs
}

/// <summary>En gran på en skogsruta. Skogshuggaren fäller bara fullvuxna, och planterar plantor som växer.</summary>
public enum TreeStage : byte
{
    Stump,
    Seedling,
    Young,
    Grown,
}

/// <summary>En åkerruta: bonden sår, grödan växer av sig själv, bonden skördar och rutan blir stubb.</summary>
public enum CropStage : byte
{
    Plowed,
    Sown,
    Growing,
    Ripe,
    Stubble,
}

/// <summary>Hur något tar sig fram. Fläskkavalleri och traktor kan inte gå i myr.</summary>
public enum MoveClass : byte
{
    Foot,
    Vehicle,
}

/// <summary>
/// En stig planeras av spelaren och trampas upp av en hantlangare. Bara upptrampad stig går fort. En upptrampad stig kan
/// grusas (sim/Economy/GameState.Gravel.cs). Landsvägen är terräng och ingen stig.
/// </summary>
public enum PathState : byte
{
    None,
    Planned,
    Trodden,
    Gravel,
}

/// <summary>
/// Reglerna för terrängen: vad som går att bygga på, var man kan gå och hur fort.
/// Stegkostnaden är relativ: stig 4, grusväg och landsväg 3, gräs 8, skog 16, som designdokumentets
/// "2× så fort på stig som på gräs, 4× så fort som i skog".
/// </summary>
public static class TerrainRules
{
    public const int PathStepCost = 4;

    /// <summary>Grusväg: en fjärdedel kortare tid än på stig, som på landsvägen.</summary>
    public const int GravelStepCost = 3;

    /// <summary>Den lägsta stegkostnaden som finns. A* behöver den för att uppskatta avstånd.</summary>
    public const int MinStepCost = 3;

    /// <summary>
    /// Höjden står i steg per hörn i rutnätet (GameMap.HeightAt). En rutas lutning är skillnaden mellan dess högsta och
    /// lägsta hörn. Från och med så här mycket är rutan en brant när kartan läses (MapHeights).
    /// </summary>
    public const int CliffSlope = 20;

    /// <summary>Brantare än så här får ingen ruta under ett hus vara: då går det inte att bygga där.</summary>
    public const int MaxBuildSlope = 12;

    /// <summary>Skiljer det högst så här mycket mellan hörnen under ett hus är marken jämn nog, och ingen behöver jämna den.</summary>
    public const int EvenEnough = 2;

    public static bool IsBuildable(Terrain t) => t == Terrain.Clearing;

    public static bool IsPassable(Terrain t, MoveClass move) => t switch
    {
        Terrain.Water or Terrain.Cliff => false,
        Terrain.Bog => move == MoveClass.Foot,
        _ => true,
    };

    /// <summary>Kostnaden för att gå in på en ruta med den här terrängen, utan stig.</summary>
    public static int StepCost(Terrain t, MoveClass move) => t switch
    {
        Terrain.Road => 3,
        Terrain.Stony => 12,
        Terrain.Forest => 16,
        Terrain.Bog => 16,
        _ => 8,
    };
}
