using Hallonkriget.Game.View;

namespace Hallonkriget.Sim.Tests.Gomt;

/// <summary>Texterna till det gömda (data/gomt.json): att de går att läsa in och får plats där de ska stå.</summary>
public class SecretTextsTests
{
    private static readonly SecretTexts Texts = SecretTexts.Parse(TestData.Read("gomt.json"));

    [Fact]
    public void EveryHintFitsBesideTheMouse()
    {
        Assert.True(Texts.Hints.Count >= 20);
        foreach (var (key, (name, text)) in Texts.Hints)
        {
            Assert.InRange(name.Length, 3, 24);
            Assert.True(text.Length is > 5 and <= 60, $"{key}: {text}");
            Assert.EndsWith(".", text);
        }
    }

    /// <summary>De blir tröttare: varje omgång är kortare än den förra, så att den som klickar vidare har mindre att hämta.</summary>
    [Fact]
    public void TheCatAndTheDogTireFasterEachTime()
    {
        foreach (var rounds in new[] { Texts.Cat, Texts.Dog })
        {
            Assert.True(rounds.Length >= 3);
            for (int i = 1; i < rounds.Length; i++) Assert.True(rounds[i].Length < rounds[i - 1].Length);
            Assert.All(rounds.SelectMany(r => r), line => Assert.InRange(line.Length, 3, 70));
        }
    }

    [Fact]
    public void NobodyOnTheRadioRepeatsThemselves()
    {
        Assert.True(Texts.Radio.Length >= 15);
        Assert.Equal(Texts.Radio.Length, Texts.Radio.Distinct().Count());
        Assert.All(Texts.Radio, line => Assert.InRange(line.Length, 10, 130));
        Assert.Equal(Texts.Adverts.Length, Texts.Adverts.Distinct().Count());
    }

    [Fact]
    public void LinesGoRoundAndRound()
    {
        Assert.Equal(Texts.Say("sixten_borta", 0), Texts.Say("sixten_borta", 3));
        Assert.NotEqual("", Texts.Say("loggen.alg"));
    }
}
