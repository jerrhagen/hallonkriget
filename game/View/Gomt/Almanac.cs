using System;

namespace Hallonkriget.Game.View;

/// <summary>
/// Dagen i dag, efter datorns klocka, och vilken av årets dagar det är. Bara det gömda (Secrets) frågar: matchen har sin egen
/// tid och vet inget om den. Kommandoraden kan låtsas att det är en annan dag (--datum=1224, --datum=midsommar).
///
/// Utan Godot, så att den provas av sim.tests (Gomt).
/// </summary>
public sealed record Almanac(int Year, int Month, int Day)
{
    public static Almanac Today => Of(DateTime.Today);

    /// <summary>En vanlig måndag, när ingenting firas. Det är den för den som filmar och provar, så att bilderna inte beror på när de togs.</summary>
    public static readonly Almanac Ordinary = new(1958, 3, 3);

    private static Almanac Of(DateTime d) => new(d.Year, d.Month, d.Day);

    /// <summary>"1224" är julafton i år. "midsommar" och "pask" flyttar sig och har därför namn. Null när det inte är en dag.</summary>
    public static Almanac? Parse(string text, int year)
    {
        if (text == "midsommar") return Of(MidsummerEve(year));
        if (text == "pask") return Of(EasterDay(year));
        if (text.Length != 4 || !int.TryParse(text, out int n) || n / 100 is < 1 or > 12 || n % 100 < 1 || n % 100 > DateTime.DaysInMonth(year, n / 100)) return null;
        return new Almanac(year, n / 100, n % 100);
    }

    private DateTime Date => new(Year, Month, Day);

    private int DaysFrom(DateTime other) => (Date - other).Days;

    /// <summary>Från torsdagen före till söndagen efter.</summary>
    public bool IsMidsummer => DaysFrom(MidsummerEve(Year)) is >= -1 and <= 2;

    /// <summary>Julafton till annandagen.</summary>
    public bool IsChristmas => Month == 12 && Day is >= 24 and <= 26;

    public bool IsLucia => Month == 12 && Day == 13;

    /// <summary>Från kräftpremiären till månadens slut.</summary>
    public bool IsCrayfishTime => Month == 8 && Day >= 7;

    /// <summary>Den fjortonde juli: Sixten fyller år, och kriget började den dagen 1958.</summary>
    public bool IsDayOfWar => Month == 7 && Day == 14;

    /// <summary>Skärtorsdagen till annandagen.</summary>
    public bool IsEaster => DaysFrom(EasterDay(Year)) is >= -3 and <= 1;

    public bool IsAprilFools => Month == 4 && Day == 1;

    /// <summary>Fredagen mellan den 19 och den 25 juni.</summary>
    public static DateTime MidsummerEve(int year)
    {
        var d = new DateTime(year, 6, 19);
        while (d.DayOfWeek != DayOfWeek.Friday) d = d.AddDays(1);
        return d;
    }

    /// <summary>Första söndagen efter första fullmånen efter vårdagjämningen, med den gregorianska kalenderns egen måne (Meeus).</summary>
    public static DateTime EasterDay(int year)
    {
        int a = year % 19, b = year / 100, c = year % 100, d = b / 4, e = b % 4, f = (b + 8) / 25, g = (b - f + 1) / 3;
        int h = (19 * a + b - d - g + 15) % 30, i = c / 4, k = c % 4, l = (32 + 2 * e + 2 * i - h - k) % 7, m = (a + 11 * h + 22 * l) / 451;
        return new DateTime(year, (h + l - 7 * m + 114) / 31, (h + l - 7 * m + 114) % 31 + 1);
    }
}
