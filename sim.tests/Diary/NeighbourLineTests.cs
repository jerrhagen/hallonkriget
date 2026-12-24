using Hallonkriget.Game.Ui;

namespace Hallonkriget.Sim.Tests.Diary;

/// <summary>Raderna på sidan om grannens hus (data/grannens_hus.json).</summary>
public class NeighbourLineTests
{
    [Theory]
    [InlineData("sixten")]
    [InlineData("major")]
    public void TheAdvisorHasSomethingToSayAboutEveryHouse(string voice)
    {
        var lines = NarratorLines.Parse(TestData.Read("grannens_hus.json"), voice);
        var said = TestData.Game.Buildings.Select(b => lines.Say(b.Id, 0)).ToList();
        Assert.All(TestData.Game.Buildings.Zip(said), x => Assert.True(x.Second.Length is > 10 and < 125 && x.Second.EndsWith('.'), $"{x.First.Id}: {x.Second}"));
        Assert.Equal(said.Count, said.Distinct().Count());
    }
}
