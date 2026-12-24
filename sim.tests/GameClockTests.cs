using System.Globalization;
using System.Text.RegularExpressions;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Map;

namespace Hallonkriget.Sim.Tests;

/// <summary>Klockan: en match börjar en måndagsmorgon, och ett uppdrag på den dag som står i dess text.</summary>
public class GameClockTests
{
    private const int Minute = 60 * GameState.TicksPerSecond;

    private static GameState Match() => GameState.NewMatch(MatchSetup.OnMap(1, TestData.Map("grannarna"), TestData.Game, (Faction.Torpet, false), (Faction.Storgarden, false)));

    [Theory, InlineData(0, 0), InlineData(0, 6), InlineData(3, 16), InlineData(6, 13), InlineData(6, 23)]
    public void AtIsTheFirstTickOfTheHour(int weekday, int hour)
    {
        int clock = GameClock.At(weekday, hour);
        Assert.Equal((weekday, hour, 0), (GameClock.Weekday(clock), GameClock.Hour(clock), GameClock.MinuteOfDay(clock) - 60 * hour));
        if (clock > 0) Assert.Equal((hour + 23) % 24, GameClock.Hour(clock - 1));
    }

    /// <summary>
    /// Mejeribilen kommer medan man ser sig om på gården, inte innan man har hunnit titta. Den första söndagen, då varken den
    /// eller handlaren kommer, dröjer tills gården är byggd, och är slut inom en kvart.
    /// </summary>
    [Fact]
    public void AMatchBeginsAtSixOnMondayMorning()
    {
        var s = Match();
        Assert.Equal((0, 6 * 60), (GameClock.Weekday(s.Clock), GameClock.MinuteOfDay(s.Clock)));
        int coffee = -1, sunday = -1, monday = -1;
        for (int t = 0; t < GameClock.WeekTicks; t++)
        {
            if (coffee < 0 && GameClock.IsDairyTime(s.ClockAt(t))) coffee = t;
            if (sunday < 0 && GameClock.IsSunday(s.ClockAt(t))) sunday = t;
            if (sunday >= 0 && monday < 0 && !GameClock.IsSunday(s.ClockAt(t))) monday = t;
        }
        Assert.InRange(coffee, 20 * GameState.TicksPerSecond, 2 * Minute);
        Assert.InRange(sunday, 45 * Minute, 50 * Minute);
        Assert.InRange(monday - sunday, 8 * Minute, 9 * Minute);

        int kaffe = s.Data.GoodIndex("kaffe");
        while (s.TickCount < coffee) s.Tick(Array.Empty<Command>());
        Assert.Equal(0, s.Players[1].Produced[kaffe]);
        for (int i = 0; i < 20; i++) s.Tick(Array.Empty<Command>());
        Assert.Equal(3, s.Players[1].Produced[kaffe]);
    }

    /// <summary>Den 14 juli 1958 var en måndag. Datumet i texten, veckodagen i texten och klockan i spelet ska säga detsamma.</summary>
    [Fact]
    public void EveryMissionBeginsOnItsOwnDay()
    {
        var swedish = new[] { "Måndagen", "Tisdagen", "Onsdagen", "Torsdagen", "Fredagen", "Lördagen", "Söndagen" };
        var months = new[] { "juni", "juli", "augusti", "september" };
        var last = DateTime.MinValue;
        Assert.Equal(10, TestData.Game.Campaign.Missions.Count);
        foreach (var m in TestData.Game.Campaign.Missions)
        {
            var date = Regex.Match(m.Date, @"den (\d+) (\w+) 1958$");
            Assert.True(date.Success, $"{m.Id}: {m.Date}");
            var day = new DateTime(1958, 6 + Array.IndexOf(months, date.Groups[2].Value), int.Parse(date.Groups[1].Value, CultureInfo.InvariantCulture));
            int weekday = ((int)day.DayOfWeek + 6) % 7;
            Assert.True(m.Date.StartsWith(swedish[weekday]) || m.Date.StartsWith("Midsommarafton"), $"{m.Id}: {day:yyyy-MM-dd} var inte {m.Date}");
            var s = GameState.NewMatch(MatchSetup.ForMission(m, TestData.Game));
            Assert.Equal(weekday, GameClock.Weekday(s.Clock));
            Assert.InRange(GameClock.Hour(s.Clock), 5, 18);
            Assert.True(day > last, $"{m.Id} utspelar sig före uppdraget innan");
            last = day;
        }
    }

    /// <summary>Prosten kommer efter högmässan på söndagen, och kaffet måste köpas innan handlaren stänger.</summary>
    [Fact]
    public void ThePriestComesOnSundayAfterChurch()
    {
        var m = TestData.Game.Campaign.Find("prasten")!;
        var s = GameState.NewMatch(MatchSetup.ForMission(m, TestData.Game));
        int end = s.ClockAt(m.TimeLimit);
        Assert.True(GameClock.IsSunday(end));
        Assert.InRange(GameClock.Hour(end), 12, 15);
        int open = 0;
        while (!GameClock.IsSunday(s.ClockAt(open))) open++;
        Assert.InRange(open, 20 * Minute, m.TimeLimit);
    }
}
