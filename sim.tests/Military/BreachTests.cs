using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Sim.Tests.Military;

/// <summary>
/// En rad hus tvärs över kartan stänger ute alla. Den som slår sönder gärdsgårdar tar sig igenom ett av dem, men bara när det
/// inte finns någon annan väg.
/// </summary>
public class BreachTests
{
    /// <summary>Kvarnar från kant till kant vid x = 20. Luckan är den översta raden, som är öppen med open.</summary>
    private static (Farm, List<Building>) Row(bool open)
    {
        var farm = new Farm(width: 40, height: 12);
        var def = farm.Data.Building("boden");
        var row = new List<Building>();
        int y = open ? def.Height : 0;
        for (; y + def.Height < 12; y += def.Height)
        {
            var b = farm.State.PlaceForTest(0, def, new TilePoint(20, y));
            b.CompleteAtOnce(Array.Empty<Hallonkriget.Sim.Data.GoodAmount>());
            row.Add(b);
        }
        // Resten av höjden är en sjö, så att den sista dörren får plats på kartan.
        for (int x = 0; x < 40; x++)
            for (int below = y; below < 12; below++)
                if (x != row[^1].Entrance.X || below > y) farm.State.Map.SetTerrain(new TilePoint(x, below), Terrain.Water);
        return (farm, row);
    }

    private static Person Send(Farm farm, string unit, int x = 30)
    {
        var p = farm.State.SpawnSoldier(1, farm.Data.Unit(unit), new TilePoint(x, 6));
        if (farm.Data.Unit(unit).Fuel is { } fuel) p.Fuel = 5 * fuel.Ticks;
        farm.Run(2);
        farm.Command(CommandType.MoveGroup, p.Group, 10, 6, player: 1);
        return p;
    }

    [Theory, InlineData("traktorn"), InlineData("flaskkavalleriet"), InlineData("vedkatapulten")]
    public void WhoBreaksWallsBreaksThroughOneHouse(string unit)
    {
        var (farm, row) = Row(open: false);
        var p = Send(farm, unit);
        farm.RunUntil(() => p.Tile.X < 19, 4000, $"{unit} är igenom");
        Assert.Single(row, b => b.Stage == BuildingStage.Ruined);
    }

    [Fact]
    public void ARakeStaysOutside()
    {
        var (farm, row) = Row(open: false);
        var p = Send(farm, "rafsbrigaden");
        farm.Run(2000);
        Assert.True(p.Tile.X > 20);
        Assert.All(row, b => Assert.Equal(BuildingStage.Done, b.Stage));
    }

    /// <summary>Finns det en väg runt går den som slår sönder murar den, och inget hus tar skada.</summary>
    [Fact]
    public void NoHouseIsBrokenWhenThereIsAWayRound()
    {
        var (farm, row) = Row(open: true);
        var p = Send(farm, "flaskkavalleriet", 24);
        farm.RunUntil(() => p.Tile.X < 19, 2000, "runt hörnet");
        Assert.All(row, b => Assert.Equal((BuildingStage.Done, 0), (b.Stage, b.Damage)));
    }

    /// <summary>De som inte slår sönder något själva kommer in efter den som gör det.</summary>
    [Fact]
    public void TheOthersFollowThroughTheGap()
    {
        var (farm, _) = Row(open: false);
        var rake = Send(farm, "rafsbrigaden");
        Send(farm, "traktorn", 28);
        farm.RunUntil(() => rake.Tile.X < 19 || farm.State.Groups[rake.Group].Order == Sim.Military.GroupOrder.Idle, 4000, "");
        farm.RunUntil(() => new Pathfinder(farm.State.Map).CanReach(rake.Tile, new TilePoint(10, 6), MoveClass.Foot), 3000, "vägen är öppen");
        farm.Command(CommandType.MoveGroup, rake.Group, 10, 6, player: 1);
        farm.RunUntil(() => rake.Tile.X < 19, 1000, "räfsan är igenom");
    }
}
