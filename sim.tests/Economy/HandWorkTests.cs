using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Sim.Tests.Economy;

/// <summary>
/// Startförrådet går att bygga bort (docs/speltest.md). Då gör hantlangarna det som en byggplats väntar på för
/// hand, långsamt, så att ingen sitter fast.
/// </summary>
public class HandWorkTests
{
    private static Farm Home() => new(start: new TilePoint(5, 5));

    private static void Empty(Farm farm, params string[] goods)
    {
        foreach (var good in goods)
            while (farm.Home.TakeOutput(farm.G(good))) { }
    }

    private static int Hands(Farm farm) => farm.State.People.Count(p => p.Job is PersonJob.ToRepair or PersonJob.Repairing);

    /// <summary>Hela vägen: logen först, som i speltestet, sedan husen som ger brädor och sten.</summary>
    [Fact]
    public void WhoeverStartsWithTheBarnCanStillGetGoing()
    {
        var farm = Farm.OnMap("grannarna");
        void Build(string id)
        {
            var def = farm.Data.Building(id);
            var spot = farm.State.FindSpot(0, def) ?? throw new InvalidOperationException($"ingen plats för {id}");
            farm.Command(CommandType.PlaceBuilding, def.Index, spot.X, spot.Y);
        }
        foreach (var id in new[] { "logen", "sagboden", "skogshuggarkojan", "stenrojarboden" }) Build(id);
        farm.RunUntil(() => farm.State.Buildings.All(b => b.Stage == BuildingStage.Done), 15 * 600, "logen, sågboden, kojan och stenröjarboden");
        int brador = farm.G("brador"), sten = farm.G("sten");
        farm.RunUntil(() => farm.State.Stored(0, brador) >= 6 && farm.State.Stored(0, sten) >= 3, 10 * 600, "gården går av sig själv");
    }

    [Fact]
    public void ASiteWithoutMaterialGetsItByHand()
    {
        var farm = Home();
        Empty(farm, "brador", "sten");
        var hut = farm.Place("skogshuggarkojan", 14, 6);
        int ticks = farm.RunUntil(() => hut.Stage == BuildingStage.Done, 6000, "kojan byggd av det som gjordes för hand");
        // Tre brädor och en sten på en minut var, av två man.
        Assert.InRange(ticks, 2 * farm.Data.Outdoor.HandTicks, 6000);
        farm.Run(3000);
        Assert.Equal(0, farm.Home.OutputCount(farm.G("brador")) + farm.Home.OutputCount(farm.G("sten")));
        Assert.Equal(3, farm.State.Players[0].Produced[farm.G("brador")]);
        Assert.Equal(1, farm.State.Players[0].Produced[farm.G("sten")]);
    }

    [Fact]
    public void WithoutASiteNobodySawsByHand()
    {
        var farm = Home();
        Empty(farm, "brador", "sten");
        farm.Run(2000);
        Assert.Equal(0, farm.State.Players[0].Produced[farm.G("brador")]);
        Assert.Equal(-1, farm.State.MissingMaterial(0));
    }

    /// <summary>Den som spärrar sina brädor i förrådet har brädor: då görs inga för hand.</summary>
    [Fact]
    public void HeldGoodsAreStillThere()
    {
        var farm = Home();
        farm.Command(CommandType.HoldGood, farm.Home.Id, farm.G("brador"), 1);
        farm.Place("skogshuggarkojan", 14, 6);
        farm.Run(2000);
        Assert.Equal(16, farm.Home.OutputCount(farm.G("brador")));
        Assert.Equal(0, Hands(farm));
    }

    /// <summary>En gård med sågbod och koja i gång väntar på sågen. Handarbetet är till för den som sitter fast.</summary>
    [Fact]
    public void WhereTheSawRunsNobodySawsByHand()
    {
        var farm = Home();
        for (int y = 2; y < 6; y++) farm.State.Map.SetTerrain(new TilePoint(20, y), Terrain.Forest);
        var hut = farm.PlaceDone("skogshuggarkojan", 18, 6);
        var saw = farm.PlaceDone("sagboden", 14, 5);
        farm.RunUntil(() => hut.WorkerId >= 0 && saw.WorkerId >= 0, 10, "folk i husen");
        Empty(farm, "brador");
        farm.Place("logen", 22, 8);
        for (int i = 0; i < 600; i++)
        {
            farm.Run(1);
            Assert.Equal(0, Hands(farm));
        }
        // Står kojan utan skog blir det inget timmer, och då får hantlangarna såga.
        for (int y = 0; y < farm.State.MapHeight; y++)
        for (int x = 0; x < farm.State.MapWidth; x++)
            if (farm.State.Map.TerrainAt(new TilePoint(x, y)) == Terrain.Forest) farm.State.Map.SetTerrain(new TilePoint(x, y), Terrain.Clearing);
        farm.RunUntil(() => Hands(farm) > 0, 3000, "någon sågar för hand");
    }

    [Fact]
    public void AFullStoreDoesNotStopTheHands()
    {
        var farm = Home();
        Empty(farm, "brador", "sten");
        while (farm.Home.PutInput(farm.G("vatten"))) { }
        var hut = farm.Place("skogshuggarkojan", 14, 6);
        farm.RunUntil(() => hut.Stage == BuildingStage.Done, 6000, "kojan byggd fast stugan är full");
    }
}
