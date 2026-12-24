using Hallonkriget.Game.View;

namespace Hallonkriget.Sim.Tests.Gomt;

/// <summary>Årets dagar, som det gömda i vyn rättar sig efter (game/View/Gomt/Almanac.cs).</summary>
public class AlmanacTests
{
    [Theory]
    [InlineData(2024, 6, 21)]
    [InlineData(2026, 6, 19)]
    [InlineData(2027, 6, 25)]
    [InlineData(2028, 6, 23)]
    public void MidsummerEveIsTheFridayInTheRightWeek(int year, int month, int day)
    {
        Assert.Equal(new DateTime(year, month, day), Almanac.MidsummerEve(year));
        Assert.True(new Almanac(year, month, day).IsMidsummer);
        Assert.True(new Almanac(year, month, day + 1).IsMidsummer);
        Assert.False(new Almanac(year, month, day - 2).IsMidsummer);
    }

    [Theory]
    [InlineData(1958, 4, 6)]
    [InlineData(2025, 4, 20)]
    [InlineData(2026, 4, 5)]
    [InlineData(2027, 3, 28)]
    [InlineData(2038, 4, 25)]
    public void EasterMovesAsItShould(int year, int month, int day)
    {
        Assert.Equal(new DateTime(year, month, day), Almanac.EasterDay(year));
        Assert.True(new Almanac(year, month, day).IsEaster);
    }

    [Fact]
    public void TheFixedDaysAreFixed()
    {
        Assert.True(new Almanac(2026, 12, 24).IsChristmas);
        Assert.True(new Almanac(2026, 12, 26).IsChristmas);
        Assert.False(new Almanac(2026, 12, 23).IsChristmas);
        Assert.True(new Almanac(2026, 12, 13).IsLucia);
        Assert.True(new Almanac(2027, 7, 14).IsDayOfWar);
        Assert.True(new Almanac(2027, 8, 31).IsCrayfishTime);
        Assert.False(new Almanac(2027, 9, 1).IsCrayfishTime);
        Assert.True(new Almanac(2027, 4, 1).IsAprilFools);
    }

    /// <summary>--datum på kommandoraden.</summary>
    [Fact]
    public void AnotherDayCanBePretended()
    {
        Assert.Equal(new Almanac(2027, 12, 24), Almanac.Parse("1224", 2027));
        Assert.True(Almanac.Parse("midsommar", 2027)!.IsMidsummer);
        Assert.True(Almanac.Parse("pask", 2027)!.IsEaster);
        foreach (string wrong in new[] { "", "24", "1324", "0230", "jul", "12241" }) Assert.Null(Almanac.Parse(wrong, 2027));
    }

    /// <summary>Den som filmar och provar har den här dagen, och då ska ingenting stå på gården.</summary>
    [Fact]
    public void NothingIsCelebratedOnAnOrdinaryDay()
    {
        var day = Almanac.Ordinary;
        Assert.False(day.IsMidsummer || day.IsChristmas || day.IsLucia || day.IsCrayfishTime || day.IsDayOfWar || day.IsEaster || day.IsAprilFools);
    }
}
