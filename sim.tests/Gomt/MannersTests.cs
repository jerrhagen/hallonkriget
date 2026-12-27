using Hallonkriget.Game.View;

namespace Hallonkriget.Sim.Tests.Gomt;

/// <summary>Det gömda tränger sig inte på (game/View/Gomt/Manners.cs): radion talar bara till den som har satt sig att lyssna.</summary>
public class MannersTests
{
    private const float Frame = 0.1f;
    private const int Late = Manners.QuietTicks + 1;

    /// <summary>Så många rader på så många sekunder, för den som lyssnar hela tiden en och samma dag.</summary>
    private static int Lines(RadioHours radio, float seconds, int tick = Late, int day = 3, bool listens = true)
    {
        int lines = 0;
        for (float t = 0; t < seconds; t += Frame)
            if (radio.Update(Frame, tick, day, listens)) lines++;
        return lines;
    }

    [Fact]
    public void ANewPlayerHearsNothingTheFirstTwentyMinutes()
    {
        Assert.Equal(20 * 60 * GameState.TicksPerSecond, Manners.QuietTicks);
        Assert.Equal(0, Lines(new RadioHours(), 600, tick: Manners.QuietTicks - 1));
        Assert.Equal(1, Lines(new RadioHours(), RadioHours.Listens + 1));
    }

    /// <summary>Den som tittar in vid stugan och går vidare får ingenting, hur många gånger det än händer.</summary>
    [Fact]
    public void AGlanceAtTheHouseIsNotListening()
    {
        var radio = new RadioHours();
        for (int i = 0; i < 50; i++)
        {
            Assert.Equal(0, Lines(radio, RadioHours.Listens - 1));
            Assert.Equal(0, Lines(radio, 1, listens: false));
        }
        Assert.True(RadioHours.Listens >= 10);
    }

    [Fact]
    public void TwoLinesADayAreEnough()
    {
        var radio = new RadioHours();
        Assert.Equal(RadioHours.MostADay, Lines(radio, 600, day: 3));
        Assert.False(radio.Speaks);
        // Att gå därifrån och komma tillbaka ger inte fler. Det gör nästa dag.
        Assert.Equal(0, Lines(radio, 60, day: 3, listens: false));
        Assert.Equal(0, Lines(radio, 600, day: 3));
        Assert.Equal(RadioHours.MostADay, Lines(radio, 600, day: 4));
        Assert.InRange(RadioHours.MostADay, 1, 2);
    }

    /// <summary>Kommer ett råd eller en lapp fram medan den talar är raden borta i samma bildruta.</summary>
    [Fact]
    public void TheRadioGivesWayAtOnce()
    {
        var radio = new RadioHours();
        while (!radio.Update(Frame, Late, 3, true)) { }
        Assert.True(radio.Speaks);
        Assert.False(radio.Update(Frame, Late, 3, false));
        Assert.False(radio.Speaks);
    }

    /// <summary>En rad som ingen hann läsa räknas inte: den sägs om samma dag. Den som hann läsas är sagd.</summary>
    [Theory]
    [InlineData(1, 1)]
    [InlineData(RadioHours.Reads - 1, 2)]
    public void AnInterruptedLineIsSaidAgain(float shown, int next)
    {
        var radio = new RadioHours();
        int before = radio.Line;
        while (!radio.Update(Frame, Late, 3, true)) { }
        Assert.Equal(before + 1, radio.Line);
        for (float t = 0; t < shown; t += Frame) radio.Update(Frame, Late, 3, true);
        radio.Update(Frame, Late, 3, false);
        while (!radio.Update(Frame, Late, 3, true)) { }
        Assert.Equal(before + next, radio.Line);
    }

    [Fact]
    public void ALineStaysLongEnoughToBeRead()
    {
        var radio = new RadioHours();
        while (!radio.Update(Frame, Late, 3, true)) { }
        float shown = 0;
        for (; radio.Speaks; radio.Update(Frame, Late, 3, true)) shown += Frame;
        Assert.InRange(shown, 6, 9);
    }

    [Fact]
    public void ATapReachesTheHiddenWhenTheGameHasNoUseForIt()
    {
        // Tom mark, och grannens katt: där väljer trycket inget.
        Assert.True(Manners.Reaches(false, null, null));
        Assert.True(Manners.Reaches(false, 4, null));
        // Det första trycket på brunnen öppnar dess sida, det andra gör inget i spelet.
        Assert.False(Manners.Reaches(true, null, 4));
        Assert.True(Manners.Reaches(true, 4, 4));
        // Från ett hus till ett annat, och till Sixten, som väljs utan någon sida.
        Assert.False(Manners.Reaches(true, 4, 5));
        Assert.False(Manners.Reaches(true, 4, null));
        Assert.False(Manners.Reaches(true, null, null));
    }
}
