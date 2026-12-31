using System.Reflection;
using System.Text.Json;
using Hallonkriget.Game.Ui;
using Hallonkriget.Sim.Advice;

namespace Hallonkriget.Sim.Tests.Advice;

/// <summary>Ordningen för det spelaren får veta (game/Ui/Attention.cs): vem som får avbryta vem, och hur länge småpratet väntar.</summary>
public class AttentionTests
{
    private const double Reads = 8;

    private static Attention Calm()
    {
        var order = new Attention();
        order.Update(1, alarm: false, trouble: false);
        return order;
    }

    [Fact]
    public void WhenNothingHappensAnyoneMaySpeak()
    {
        var order = Calm();
        foreach (var voice in Enum.GetValues<Voice>())
            foreach (var weight in Enum.GetValues<Weight>()) Assert.True(order.May(voice, weight), $"{voice} {weight}");
    }

    [Fact]
    public void AnAlarmStopsEverythingButAlarms()
    {
        var order = Calm();
        order.Update(1, alarm: true, trouble: true);
        foreach (var voice in Enum.GetValues<Voice>())
        {
            Assert.False(order.May(voice, Weight.SmallTalk));
            Assert.False(order.May(voice, Weight.News));
            Assert.True(order.May(voice, Weight.Alarm));
        }
    }

    [Fact]
    public void NewsComesAtOnceWhenTheAlarmIsOver()
    {
        var order = Calm();
        order.Update(1, alarm: true, trouble: true);
        order.Update(1, alarm: false, trouble: true);
        Assert.True(order.May(Voice.Narrator, Weight.News));
        Assert.True(order.May(Voice.Advisor, Weight.News));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void SmallTalkWaitsHalfAMinuteAfterAnAlarmOrAFight(bool alarm)
    {
        var order = Calm();
        order.Update(1, alarm, trouble: true);
        order.Update(Attention.Calm - 1, alarm: false, trouble: false);
        Assert.False(order.May(Voice.Narrator, Weight.SmallTalk));
        order.Update(1, alarm: false, trouble: false);
        Assert.True(order.May(Voice.Narrator, Weight.SmallTalk));
    }

    [Fact]
    public void ThereIsNoSmallTalkAsLongAsTheFightGoesOn()
    {
        var order = Calm();
        for (int i = 0; i < 600; i++)
        {
            order.Update(1, alarm: false, trouble: true);
            Assert.False(order.May(Voice.Advisor, Weight.SmallTalk));
            Assert.True(order.May(Voice.Advisor, Weight.News));
        }
    }

    [Fact]
    public void APauseIsNoCalm()
    {
        var order = Calm();
        order.Update(1, alarm: false, trouble: true);
        order.Update(600, alarm: false, trouble: false, running: false);
        Assert.False(order.May(Voice.Narrator, Weight.SmallTalk));
        order.Update(Attention.Calm, alarm: false, trouble: false);
        Assert.True(order.May(Voice.Narrator, Weight.SmallTalk));
    }

    [Fact]
    public void OneLineAtATimeIsReadToTheEnd()
    {
        var order = Calm();
        order.Speaks(Voice.Narrator, Weight.News, Reads);
        Assert.False(order.May(Voice.Advisor, Weight.News));
        Assert.True(order.May(Voice.Advisor, Weight.Alarm));
        order.Update(Reads - 1, alarm: false, trouble: false);
        Assert.False(order.May(Voice.Advisor, Weight.News));
        order.Update(1, alarm: false, trouble: false);
        Assert.True(order.May(Voice.Advisor, Weight.News));
    }

    [Fact]
    public void ALineThatIsClickedAwayMakesRoomForTheNext()
    {
        var order = Calm();
        order.Speaks(Voice.Advisor, Weight.News, Reads);
        order.Stops(Voice.Advisor);
        Assert.True(order.May(Voice.Narrator, Weight.News));
    }

    [Fact]
    public void SmallTalkIsRareWhoeverSaysIt()
    {
        var order = Calm();
        order.Speaks(Voice.Narrator, Weight.SmallTalk, Reads);
        order.Update(Attention.Between - 1, alarm: false, trouble: false);
        Assert.False(order.May(Voice.Advisor, Weight.SmallTalk));
        Assert.False(order.May(Voice.Narrator, Weight.SmallTalk));
        Assert.True(order.May(Voice.Advisor, Weight.News));
        order.Update(1, alarm: false, trouble: false);
        Assert.True(order.May(Voice.Advisor, Weight.SmallTalk));
    }

    [Fact]
    public void TheSameFightIsToldOnceAMinuteUnlessItIsMuchBigger()
    {
        var order = Calm();
        Assert.True(order.IsNew("slag", 3));
        order.Update(10, alarm: false, trouble: true);
        Assert.False(order.IsNew("slag", 3));
        Assert.False(order.IsNew("slag", 5));
        Assert.True(order.IsNew("slag", 20));
        Assert.True(order.IsNew("annat"));
        order.Update(Attention.Again, alarm: false, trouble: false);
        Assert.True(order.IsNew("slag", 1));
    }

    [Fact]
    public void WhatOneVoiceHasToldTheOtherKnows()
    {
        var order = Calm();
        Assert.Equal(double.PositiveInfinity, order.Since(Voice.Narrator, Attention.Thicket));
        order.Tells(Voice.Narrator, Attention.TopicOf("snaret_grannen"));
        order.Tells(Voice.Narrator, Attention.TopicOf("forlorat_hus"));
        order.Update(5, alarm: false, trouble: false);
        Assert.Equal(5, order.Since(Voice.Narrator, Attention.Thicket));
        Assert.Equal(double.PositiveInfinity, order.Since(Voice.Advisor, Attention.Thicket));
        Assert.True(Attention.Patience > 5);
    }

    [Theory]
    [InlineData("slag_slut", Attention.Battle)]
    [InlineData("snaret_borjar_grannen", Attention.Thicket)]
    [InlineData("hund_skramde", "tappat")]
    [InlineData("kyrktid", "kyrktid")]
    [InlineData("forlorat_hus", null)]
    public void EachLineSaysWhatItIsAbout(string key, string? topic) => Assert.Equal(topic, Attention.TopicOf(key));

    /// <summary>Det berättaren och rådgivaren båda talar om heter likadant i rådgivarens fil. Hunden och höet förklarar bara Sixten.</summary>
    [Fact]
    public void EveryFirstTimeIsInBothFiles()
    {
        using var narrator = JsonDocument.Parse(TestData.Read("berattaren.json"));
        using var advisor = JsonDocument.Parse(TestData.Read("radgivare.json"));
        foreach (var (line, first) in (Dictionary<string, string>)typeof(Attention).GetField("Firsts", BindingFlags.NonPublic | BindingFlags.Static)!.GetValue(null)!)
        {
            Assert.True(narrator.RootElement.TryGetProperty(line, out _), line);
            Assert.True(advisor.RootElement.GetProperty("sixten").GetProperty("forsta").TryGetProperty(first, out _), first);
        }
    }

    [Theory]
    [InlineData("Tio man är på väg hit. De är framme om en minut.", 30, "Tio man är på väg hit. De är framme om en halv minut.")]
    [InlineData("Tio man är på väg hit. De är framme om en halv minut.", 10, "Tio man är på väg hit. De är framme strax.")]
    [InlineData("Ställ någon vid dörren.", 10, "Ställ någon vid dörren.")]
    public void AWarningThatHasWaitedSaysTheTimeAsItIsNow(string text, int seconds, string now) => Assert.Equal(now, Advisor.Retimed(text, seconds));

    /// <summary>En rad som byter namn i filen får inte tyst bli ett besked.</summary>
    [Fact]
    public void EveryLineInTheListsIsInTheFile()
    {
        using var file = JsonDocument.Parse(TestData.Read("berattaren.json"));
        foreach (string list in new[] { "AlarmLines", "SmallLines" })
            foreach (string key in (HashSet<string>)typeof(Attention).GetField(list, BindingFlags.NonPublic | BindingFlags.Static)!.GetValue(null)!)
                Assert.True(file.RootElement.TryGetProperty(key, out _), $"{key} i {list} finns inte i berattaren.json");
    }

    [Theory]
    [InlineData("hus_hotat", Weight.Alarm)]
    [InlineData("anfall_pa_vag", Weight.Alarm)]
    [InlineData("forlorat_hus", Weight.News)]
    [InlineData("utan_kaffe", Weight.News)]
    [InlineData("katt_tom", Weight.SmallTalk)]
    [InlineData("hund_skramde", Weight.SmallTalk)]
    public void EachLineHasItsWeight(string key, Weight weight) => Assert.Equal(weight, Attention.Of(key));

    [Fact]
    public void WarningsAreNeverSmallTalk() => Assert.All(Enum.GetValues<WarningKind>(), k => Assert.NotEqual(Weight.SmallTalk, Attention.Of(k)));

    /// <summary>Larmens texter är korta nog att läsa i ett ögonkast, och varje slag har sin.</summary>
    [Fact]
    public void AnAlarmIsShort()
    {
        using var file = JsonDocument.Parse(TestData.Read("berattaren.json"));
        var alarms = file.RootElement.GetProperty("larm").EnumerateObject().ToList();
        Assert.All(alarms, a => Assert.InRange(a.Value.GetString()!.Length, 10, 70));
        var lines = NarratorLines.Parse(TestData.Read("berattaren.json"));
        Assert.All(alarms, a => Assert.NotEqual("", lines.Say("larm." + a.Name, 0)));
    }
}
