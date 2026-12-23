using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Sim.Tests.Stability;

/// <summary>Lägen där något blev stående för att det närmaste inte gick att nå, i små gårdar där det går att se vad som händer.</summary>
public class StuckScenarioTests
{
    /// <summary>
    /// Stenen till en grusväg bärs av bärare som når den. Fanns det ingen sådan ledig svarade MatchGravel att bärarna var slut,
    /// fast en stod ledig på andra sidan vattnet, och då fick inget hus med vanlig tur något den omgången. Så länge gruset
    /// väntade på sin sten fick kafferepet på ön ingen mat från boden bredvid.
    /// </summary>
    [Fact]
    public void GravelNobodyCanCarryDoesNotStopTheOtherDeliveries()
    {
        var farm = new Farm(60, 30, new TilePoint(4, 4));
        var s = farm.State;
        // Ingen bär på fastlandet: de som fanns från början väntar på en loge.
        foreach (var p in s.People) if (p.Role == PersonRole.Carrier) p.Role = PersonRole.Recruit;

        // En ö med en bod, ett kafferep och en bärare.
        for (int x = 29; x <= 45; x++)
        for (int y = 4; y <= 21; y++)
            if (x is 29 or 45 || y is 4 or 21) s.Map.SetTerrain(new TilePoint(x, y), Terrain.Water);
        var store = s.PlaceForTest(0, farm.Data.Building("boden"), new TilePoint(32, 8));
        store.CompleteAtOnce(new[] { new GoodAmount(farm.G("knackebrod"), 5) });
        var table = s.PlaceForTest(0, farm.Data.Building("kafferepet"), new TilePoint(38, 8));
        table.CompleteAtOnce(Array.Empty<GoodAmount>());
        s.SpawnPerson(0, PersonRole.Carrier, new TilePoint(35, 12));

        // En stig vid stugan som ska grusas, och sten i stugan.
        var road = new TilePoint(8, 9);
        s.Map.SetPath(road, PathState.Trodden);
        farm.Command(CommandType.PlanGravel, road.X, road.Y);
        Assert.Single(s.GravelSites);
        Assert.True(farm.Home.OutputCount(farm.G("sten")) > 0);

        farm.Run(300);
        Assert.True(table.InputCount(farm.G("knackebrod")) > 0, "Kafferepet på ön fick ingen mat från boden bredvid");
    }
}
