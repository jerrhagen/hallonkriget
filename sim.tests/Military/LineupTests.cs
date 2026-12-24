using Hallonkriget.Sim.Military;

namespace Hallonkriget.Sim.Tests.Military;

/// <summary>
/// Femte speltestet, uppdrag 10: rådgivaren sade "ställ alla på ett ställe", och nio grupper på ett högerklick blev en rad på
/// trettio rutor. Holgers tredje anfall gick igenom den mitt på.
/// </summary>
public class LineupTests
{
    /// <summary>Två eller tre grupper står bredvid varandra som förut, med rutan i mitten.</summary>
    [Fact]
    public void AFewGroupsStandSideBySide()
    {
        var places = Lineup.Arrange(new[] { (6, 2, false), (5, 1, false) });
        Assert.All(places, p => Assert.Equal(0, p.Behind));
        Assert.Equal(new[] { -4, 3 }, places.Select(p => p.Along));
        Assert.Equal(new LineupPlace(0, 0), Assert.Single(Lineup.Arrange(new[] { (10, 2, false) })));
    }

    [Fact]
    public void ThoseWhoShootStandBehind()
    {
        var places = Lineup.Arrange(new[] { (5, 2, false), (5, 1, true), (5, 3, false) });
        Assert.Equal(new[] { 0, 4, 0 }, places.Select(p => p.Behind));
        // Finns det bara skyttar står de främst.
        Assert.Equal(0, Assert.Single(Lineup.Arrange(new[] { (5, 2, true) })).Behind);
    }

    /// <summary>En hel armé står på ett ställe: inget led är bredare än Widest, ingen står på någon annan, och ordningen från vänster är kvar i varje led.</summary>
    [Theory]
    [InlineData(4)]
    [InlineData(9)]
    [InlineData(11)]
    public void AWholeArmyStandsInOnePlace(int count)
    {
        var groups = Enumerable.Range(0, count).Select(i => (Width: 3 + i % 4, Depth: 1 + i % 3, Back: i % 4 == 3)).ToArray();
        var places = Lineup.Arrange(groups);
        var taken = new HashSet<(int, int)>();
        for (int i = 0; i < count; i++)
            for (int x = 0; x < groups[i].Width; x++)
                for (int y = 0; y < groups[i].Depth; y++)
                    Assert.True(taken.Add((places[i].Along - (groups[i].Width - 1) / 2 + x, places[i].Behind + y)), $"grupp {i} står på någon annan");
        Assert.InRange(taken.Max(t => t.Item1) - taken.Min(t => t.Item1) + 1, 1, Lineup.Widest + 1);
        foreach (var rank in Enumerable.Range(0, count).GroupBy(i => places[i].Behind))
            Assert.Equal(rank.Select(i => places[i].Along).Order(), rank.Select(i => places[i].Along));
        int lastFront = Enumerable.Range(0, count).Where(i => !groups[i].Back).Max(i => places[i].Behind);
        Assert.All(Enumerable.Range(0, count).Where(i => groups[i].Back), i => Assert.True(places[i].Behind > lastFront));
    }

    /// <summary>En enda grupp som är bredare än ledet får stå så ändå.</summary>
    [Fact]
    public void AWideGroupIsNotSplit() => Assert.Equal(2, Lineup.Arrange(new[] { (18, 1, false), (18, 1, false) }).Select(p => p.Behind).Distinct().Count());
}
