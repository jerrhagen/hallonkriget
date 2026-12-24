namespace Hallonkriget.Sim;

/// <summary>
/// Spelets klocka: en vecka per speltimme (designdokumentet, Kaffeekonomin och lanthandeln). En speldag är 1/7 timme,
/// cirka 8 minuter och 34 sekunder.
///
/// Alla räknar i tick sedan måndag klockan noll den första veckan (clock), inte sedan matchen började: en match börjar
/// klockan sex på måndagsmorgonen, och ett uppdrag på sin egen veckodag. GameState.Clock är klockan just nu.
/// </summary>
public static class GameClock
{
    public const int WeekTicks = 60 * 60 * GameState.TicksPerSecond;

    private const int WeekHours = 7 * 24;

    /// <summary>Timmen då en match börjar, och ett uppdrag som inte säger något annat.</summary>
    public const int StartHour = 6;

    /// <summary>Klockan på veckodagen (0 är måndag) och timmen, den första veckan: det första ticket i timmen.</summary>
    public static int At(int weekday, int hour) => ((weekday * 24 + hour) * WeekTicks + WeekHours - 1) / WeekHours;

    /// <summary>0 är måndag, 6 är söndag.</summary>
    public static int Weekday(int clock) => (int)((long)(clock % WeekTicks) * 7 / WeekTicks);

    /// <summary>Dagar sedan den första måndagen: 0 är den, 7 nästa.</summary>
    public static int Day(int clock) => (int)((long)clock * 7 / WeekTicks);

    /// <summary>Timmen på dygnet, 0–23.</summary>
    public static int Hour(int clock) => (int)((long)(clock % WeekTicks) * WeekHours / WeekTicks) % 24;

    /// <summary>Minuten på dygnet, 0–1439.</summary>
    public static int MinuteOfDay(int clock) => (int)((long)(clock % WeekTicks) * 7 % WeekTicks * 24 * 60 / WeekTicks);

    /// <summary>Mejeribilen kommer: det första ticket klockan åtta, varje dag utom söndag.</summary>
    public static bool IsDairyTime(int clock) => clock > 0 && Hour(clock) == DairyHour && Hour(clock - 1) != DairyHour && !IsSunday(clock);

    public const int DairyHour = 8;

    /// <summary>Söndag: lanthandeln är stängd.</summary>
    public static bool IsSunday(int clock) => Weekday(clock) == 6;
}
