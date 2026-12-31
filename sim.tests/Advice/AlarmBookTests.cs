using Hallonkriget.Game.Ui;
using Hallonkriget.Sim.Map;

namespace Hallonkriget.Sim.Tests.Advice;

/// <summary>Hur länge ett larm syns och när det kommer tillbaka (game/Ui/AlarmBook.cs).</summary>
public class AlarmBookTests
{
    private static readonly TilePoint There = new(10, 10);
    private static readonly Alarm House = new(AlarmKind.House, "hus3", There, "huset", Left: 60);
    private readonly AlarmBook _book = new();

    /// <summary>Så många sekunder går, en i taget. Svarar hur många gånger ett nytt larm kom.</summary>
    private int Run(int seconds, bool watches, params Alarm[] now)
    {
        int raised = 0;
        for (int i = 0; i < seconds; i++) raised += _book.Update(1, now, _ => watches) ? 1 : 0;
        return raised;
    }

    [Fact]
    public void AnAlarmStaysUntilItIsOver()
    {
        Assert.Equal(1, Run(200, false, House));
        Assert.Equal("huset", Assert.Single(_book.Rows).Alarm.Text);
        Run(1, false);
        Assert.Empty(_book.Rows);
        Assert.False(_book.Any);
    }

    [Fact]
    public void ItCanAlwaysBeRead()
    {
        Run(1, true, House);
        Run((int)AlarmBook.Least - 1, true);
        Assert.Single(_book.Rows);
        Run(1, true);
        Assert.Empty(_book.Rows);
    }

    [Fact]
    public void TheOneWhoHasBeenThereHasSeenIt()
    {
        Run(10, false, House);
        Assert.Single(_book.Rows);
        Run((int)AlarmBook.Visit, true, House);
        Assert.Empty(_book.Rows);
        // Men det pågår fortfarande, så småpratet väntar.
        Assert.True(_book.Any);
        Assert.Equal(0, Run(100, false, House));
        Assert.Empty(_book.Rows);
    }

    [Fact]
    public void AClickTakesItAway()
    {
        Run(1, false, House);
        _book.Visited(House);
        Assert.Empty(_book.Rows);
        Assert.Equal(0, Run(60, false, House));
    }

    [Fact]
    public void TheSameThingComingAndGoingIsOneAlarm()
    {
        int raised = 0;
        for (int i = 0; i < 6; i++) raised += Run(4, false, House) + Run(10, false);
        Assert.Equal(1, raised);
        Run((int)AlarmBook.Fresh + 1, false);
        Assert.Equal(1, Run(1, false, House));
    }

    [Fact]
    public void ItComesBackWhenItIsMuchWorse()
    {
        Run(1, false, House);
        _book.Visited(House);
        Assert.Equal(1, Run(1, false, House with { Stage = 1 }));
        Assert.Single(_book.Rows);
        _book.Visited(House);
        Assert.Equal(0, Run(5, false, House, House with { Key = "hus3", Stage = 1 }));
    }

    [Fact]
    public void OneRowPerKindTheMostImportantFirst()
    {
        Run(1, false, new Alarm(AlarmKind.Group, "grupp1", There, "gruppen"), House, House with { Key = "hus4", Left = 20, Text = "det andra" },
            new Alarm(AlarmKind.Store, "hus1", There, "boden", Left: 90));
        Assert.Equal(new[] { ("boden", 0), ("det andra", 1), ("gruppen", 0) }, _book.Rows.Select(r => (r.Alarm.Text, r.More)));
    }

    [Fact]
    public void ARowKeepsItsTextUntilItIsOver()
    {
        var other = House with { Key = "hus4", Left = 5, Text = "det andra" };
        Run(3, false, House);
        Run(20, false, House, other);
        Assert.Equal(("huset", 1), (_book.Rows[0].Alarm.Text, _book.Rows[0].More));
        Run(1, false, other);
        Assert.Equal(("det andra", 0), (_book.Rows[0].Alarm.Text, _book.Rows[0].More));
    }

    [Theory]
    [InlineData(AlarmKind.Group, 1)]
    [InlineData(AlarmKind.Birds, 1)]
    [InlineData(AlarmKind.House, 8)]
    public void GroupAfterGroupInTheSameFightIsSaidOnceButEveryHouseIsItsOwn(AlarmKind kind, int times)
    {
        int raised = 0;
        for (int i = 0; i < 8; i++) raised += Run(5, false, new Alarm(kind, $"nummer{i}", There, "texten"));
        Assert.Equal(times, raised);
        Run((int)AlarmBook.Apart, false);
        Assert.Equal(1, Run(1, false, new Alarm(kind, "nummer9", There, "texten")));
    }

    [Fact]
    public void WhatNoOneCanChangeIsOverWhenItHasBeenSeen()
    {
        var hero = new Alarm(AlarmKind.Hero, "gubben", There, "gubben", Stage: 1, Most: 12);
        Assert.Equal(1, Run(11, false, hero));
        Assert.True(_book.Any);
        Assert.Equal(0, Run(300, false, hero));
        Assert.Empty(_book.Rows);
        Assert.False(_book.Any);
    }

    [Fact]
    public void ANewMatchStartsQuiet()
    {
        Run(1, false, House);
        _book.Clear();
        Assert.Empty(_book.Rows);
        Assert.False(_book.Any);
    }
}
