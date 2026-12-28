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

    /// <summary>
    /// Hönsen som står vid en dörr räknas i jämna tider av den tid det tar att skrämma ut någon. Med noll sekunder blev det en division
    /// med noll i första ticket som en höna stod vid någons dörr. Ett hus som tas på ingen tid alls är lika fel.
    /// </summary>
    [Theory]
    [InlineData("capture_seconds")]
    [InlineData("capture_store_seconds")]
    [InlineData("retake_seconds")]
    [InlineData("chase_out_seconds")]
    public void AHouseThatIsTakenInNoTimeIsRefused(string rule)
    {
        string line = System.Text.RegularExpressions.Regex.Match(TestData.Read("units.json"), $"\"{rule}\": \\d+,").Value;
        Assert.NotEmpty(line);
        Assert.Throws<GameDataException>(() => With("units.json", line, $"\"{rule}\": 0,"));
    }

    /// <summary>
    /// Ett byte i lanthandeln eller en betalning i Lillstugan som kostar noll eller mindre ger varor ur intet: priset dras från
    /// inlagret, och ett negativt pris lägger dit varor.
    /// </summary>
    [Fact]
    public void APriceOfNothingIsRefused()
    {
        const string offer = "{ \"buy\": \"verktyg\", \"pay\": [ { \"ved\": 2 } ] }";
        Assert.NotNull(With("trade.json", offer, offer));
        Assert.Throws<GameDataException>(() => With("trade.json", offer, offer.Replace("\"ved\": 2", "\"ved\": 0")));
        Assert.Throws<GameDataException>(() => With("trade.json", offer, offer.Replace("\"ved\": 2", "\"ved\": -1")));
        Assert.Throws<GameDataException>(() => With("trade.json", "\"seconds\": ", "\"seconds\": -"));

        var school = System.Text.Json.Nodes.JsonNode.Parse(TestData.Read("buildings.json"))!;
        var pay = school["buildings"]!.AsArray().First(b => b!["school"] is not null)!["school"]!["pay"]![0]!.AsObject();
        string good = pay.First().Key;
        pay[good] = 0;
        string changed = school.ToJsonString();
        Assert.Throws<GameDataException>(() => GameData.FromFiles(name => name == "buildings.json" ? changed : TestData.Read(name)));
    }

    /// <summary>
    /// Farten räknas om från hundradels rutor per sekund till steg per tick, i heltal. En bärare med farten 1 eller 2 fick
    /// farten noll och kom aldrig ur fläcken, och en soldat utan fart likaså.
    /// </summary>
    [Fact]
    public void SomeoneWhoWouldNeverMoveIsRefused()
    {
        var professions = System.Text.Json.Nodes.JsonNode.Parse(TestData.Read("professions.json"))!;
        var carrier = professions["professions"]!.AsArray().First(p => p!["torpet"] is not null)!;
        carrier["torpet"]!["speed"] = 2;
        string slow = professions.ToJsonString();
        Assert.Throws<GameDataException>(() => GameData.FromFiles(name => name == "professions.json" ? slow : TestData.Read(name)));

        const string unit = "\"id\": \"rafsbrigaden\", \"name\": \"Räfsbrigaden\", \"faction\": \"both\", \"attack\": 4, \"defence\": 1, \"mood\": 60, \"speed\": 10,";
        Assert.True(With("units.json", unit, unit).Unit("rafsbrigaden").Speed > 0);
        Assert.Throws<GameDataException>(() => With("units.json", unit, unit.Replace("\"speed\": 10", "\"speed\": 0")));
        // Det som sitter i ett hus går ingenstans.
        Assert.Contains(TestData.Game.Units, u => u.Fixed is not null && u.Speed == 0);
    }

    /// <summary>En vara som ger noll skott tömde logen på ammunition utan att någon fick något att skjuta med.</summary>
    [Fact]
    public void AmmunitionWithoutShotsIsRefused()
    {
        const string ammo = "\"ammo\": { \"good\": \"kart\", \"shots\": 1 }";
        Assert.Equal(1, With("units.json", ammo, ammo).Unit("slangbellepojkarna").Ammo!.ShotsPerGood);
        Assert.Throws<GameDataException>(() => With("units.json", ammo, ammo.Replace("\"shots\": 1", "\"shots\": 0")));
    }
}
