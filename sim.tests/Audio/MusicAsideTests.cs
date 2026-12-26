using Hallonkriget.Game.Audio;

namespace Hallonkriget.Sim.Tests.Audio;

/// <summary>Musiken viker undan medan någon svarar (game/Audio/MusicAside.cs): fort nog för första stavelsen, och aldrig så att det hörs som ett hopp.</summary>
public class MusicAsideTests
{
    private static List<float> Run(MusicAside aside, double seconds, int fps)
    {
        var levels = new List<float>();
        for (int i = 0; i < (int)(seconds * fps); i++) levels.Add(aside.Step(1.0 / fps));
        return levels;
    }

    [Fact]
    public void NothingHappensUntilSomebodyAnswers() => Assert.All(Run(new MusicAside(), 5, 60), level => Assert.Equal(0, level));

    [Theory]
    [InlineData(24)]
    [InlineData(60)]
    [InlineData(144)]
    public void ItIsAsideWhileTheyAnswerAndThenComesBack(int fps)
    {
        var aside = new MusicAside();
        aside.Hold(1);
        var levels = Run(aside, 3, fps);
        Assert.Equal(MusicAside.Depth, levels[(int)(0.2 * fps)], 2);
        Assert.Equal(MusicAside.Depth, levels[(int)(0.95 * fps)], 2);
        Assert.InRange(levels[(int)(1.4 * fps)], 0.5f, MusicAside.Depth - 0.5f);
        Assert.Equal(0, levels[^1]);
    }

    /// <summary>Ner på några bildrutor, upp på många, och aldrig som ett hopp.</summary>
    [Fact]
    public void ItMovesSoftly()
    {
        var aside = new MusicAside();
        aside.Hold(0.6);
        var levels = Run(aside, 3, 60);
        Assert.All(levels.Prepend(0).Zip(levels), step => Assert.InRange(step.Second - step.First, -0.2f, 1.6f));
    }

    /// <summary>Den som klickar runt bland folket ska inte höra musiken pumpa.</summary>
    [Fact]
    public void ItStaysAsideWhenTheNextOneAnswersAtOnce()
    {
        var aside = new MusicAside();
        aside.Hold(0.8);
        var levels = Run(aside, 0.8, 60);
        aside.Hold(0.8);
        levels.AddRange(Run(aside, 0.8, 60));
        Assert.All(levels.Skip(15), level => Assert.Equal(MusicAside.Depth, level, 2));
    }

    /// <summary>Ett kort svar mitt i ett långt gör inte det långa kortare.</summary>
    [Fact]
    public void AShortAnswerDoesNotCutALongOneShort()
    {
        var aside = new MusicAside();
        aside.Hold(2);
        aside.Hold(0.3);
        Assert.Equal(MusicAside.Depth, Run(aside, 1.8, 60)[^1], 2);
    }
}
