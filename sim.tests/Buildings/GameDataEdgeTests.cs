using Hallonkriget.Sim.Data;

namespace Hallonkriget.Sim.Tests.Buildings;

/// <summary>
/// Siffror i speldatan som kärnan delar med eller räknar ner från. Fel här märks först mitt i en match, som ett undantag
/// eller ett bygge som aldrig blir klart, så de vägras när datan läses.
/// </summary>
public class GameDataEdgeTests
{
    private static GameData With(string file, string old, string replacement)
    {
        Assert.Contains(old, TestData.Read(file));
        return GameData.FromFiles(name => name == file ? TestData.Read(name).Replace(old, replacement) : TestData.Read(name));
    }

    /// <summary>Arbetsbonusen är "ett tick extra var 100/procent:e tick". Över hundra procent blev det en division med noll i varje hus med en arbetare som druckit svagdricka.</summary>
    [Fact]
    public void AWorkBonusOverAHundredPercentIsRefused()
    {
        const string line = "\"bonus\": \"arbete\", \"percent\": 10";
        Assert.Equal(10, With("food.json", line, line).BonusPercent(FoodBonus.Work));
        Assert.Throws<GameDataException>(() => With("food.json", line, "\"bonus\": \"arbete\", \"percent\": 150"));
        Assert.Throws<GameDataException>(() => With("food.json", line, "\"bonus\": \"arbete\", \"percent\": -5"));
    }

    /// <summary>Ett hus som tar noll sekunder att bygga blev aldrig klart: bygget är färdigt när arbetet har nått byggtiden, och inget arbete görs när det redan är där.</summary>
    [Fact]
    public void AHouseThatTakesNoTimeToBuildIsRefused()
    {
        const string line = "\"id\": \"boden\",";
        Assert.Throws<GameDataException>(() => With("buildings.json", line, line + " \"build_seconds\": 0,"));
        Assert.True(With("buildings.json", line, line + " \"build_seconds\": 45,").Building("boden").BuildTicks == 450);
    }
}
