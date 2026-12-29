namespace Hallonkriget.Sim;

/// <summary>Delarna av ett tick, i den ordning de körs.</summary>
public enum TickPart : byte
{
    Commands,
    People,
    Scouts,
    Production,
    Deliveries,
    Mood,
    Combat,
    Places,
    Thicket,
    Computers,
    Mission,
    Sight,
}

/// <summary>
/// Den som vill veta vad ett tick kostar (sim.cli, prestanda) hänger på en sådan här i GameState.Meter. Kärnan har
/// ingen klocka: den säger bara till när en del är klar, och mätaren tar tiden. Mätaren hör inte till tillståndet och kan
/// inte påverka det.
/// </summary>
public interface ITickMeter
{
    /// <summary>Delen är klar. Den började när den förra var klar.</summary>
    void Done(TickPart part);

    /// <summary>En sökväg räknas ut, mitt i någon av delarna.</summary>
    void PathBegins();

    /// <summary>Sökvägen är klar. visited är hur många rutor som undersöktes.</summary>
    void PathEnds(int visited);
}
