namespace Hallonkriget.Sim;

/// <summary>
/// Spelets klocka: en vecka per speltimme (designdokumentet, Kaffeekonomin och lanthandeln).
/// Matchen börjar en måndag klockan noll. En speldag är 1/7 timme, cirka 8 minuter och 34 sekunder.
/// </summary>
public static class GameClock
{
    public const int WeekTicks = 60 * 60 * GameState.TicksPerSecond;

    /// <summary>0 är måndag, 6 är söndag.</summary>
    public static int Weekday(int tick) => (int)((long)(tick % WeekTicks) * 7 / WeekTicks);

    /// <summary>Speldagen sedan matchens start: 0 är första måndagen, 7 nästa.</summary>
    public static int Day(int tick) => (int)((long)tick * 7 / WeekTicks);

    /// <summary>Timmen på dygnet, 0–23.</summary>
    public static int Hour(int tick) => (int)((long)(tick % WeekTicks) * 7 * 24 / WeekTicks) % 24;

    /// <summary>Mejeribilen kommer: det första ticket klockan sex, varje dag utom söndag.</summary>
    public static bool IsDairyTime(int tick) => tick > 0 && Hour(tick) == DairyHour && Hour(tick - 1) != DairyHour && !IsSunday(tick);

    public const int DairyHour = 6;

    /// <summary>Söndag: lanthandeln är stängd.</summary>
    public static bool IsSunday(int tick) => Weekday(tick) == 6;
}
