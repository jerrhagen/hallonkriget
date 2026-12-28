using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.Military;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Sim.Tests.Military;

/// <summary>Gärdsgård, vedtrave, hundkoja, råttfällor, att ta en byggnad och segern, designdokumentet (Strid).</summary>
public class DefenceTests
{
    private static Person Soldier(Farm farm, byte owner, string unit, int x, int y) =>
        farm.State.SpawnSoldier(owner, farm.Data.Unit(unit), new TilePoint(x, y));

    /// <summary>En vägg av gärdsgård tvärs över kartan vid x.</summary>
    private static List<Building> Wall(Farm farm, int x, int height)
    {
        var list = new List<Building>();
        for (int y = 0; y < height; y++) list.Add(farm.PlaceDone("gardsgard", x, y));
        return list;
    }

    [Fact]
    public void AStoneWallStopsRakesButNotTheTractor()
    {
        var farm = new Farm(width: 40, height: 12);
        var wall = Wall(farm, 20, 12);
        var rake = Soldier(farm, 1, "rafsbrigaden", 30, 6);
        farm.Run(2);
        farm.Command(CommandType.MoveGroup, rake.Group, 10, 6, player: 1);
        farm.Run(600);
        Assert.True(rake.Tile.X > 20, "räfsan ska inte komma förbi gärdsgården");
        Assert.All(wall, w => Assert.Equal(BuildingStage.Done, w.Stage));

        var tractor = Soldier(farm, 1, "traktorn", 30, 4);
        farm.Run(2);
        farm.Command(CommandType.MoveGroup, tractor.Group, 10, 4, player: 1);
        farm.RunUntil(() => wall.Any(w => w.Stage == BuildingStage.Ruined), 2000, "traktorn har rammat sönder gärdsgården");
        farm.RunUntil(() => tractor.Tile.X < 20, 1000, "traktorn kommer igenom");
    }

    /// <summary>En fiende som syns bakom en stängd mur får inte låsa den som kan slå sönder muren.</summary>
    [Theory]
    [InlineData("traktorn")]
    [InlineData("flaskkavalleriet")]
    public void AWallBreakerThatSeesAnEnemyBehindTheWallBreaksThrough(string unit)
    {
        var farm = new Farm(width: 40, height: 12);
        var wall = Wall(farm, 20, 12);
        var target = Soldier(farm, 0, "hogaffelgardet", 16, 6);
        var breaker = Soldier(farm, 1, unit, 22, 6);
        farm.Run(2);
        farm.Command(CommandType.HaltGroup, target.Group);
        farm.Command(CommandType.AttackGroup, breaker.Group, target.Group, player: 1);
        farm.RunUntil(() => wall.Any(w => w.Stage == BuildingStage.Ruined), 2000, $"{unit} slår sönder muren");
        farm.RunUntil(() => target.CombatTicks > 0, 1000, $"{unit} når fienden");
    }

    [Fact]
    public void LaborersMendTheWall()
    {
        var farm = new Farm(start: new TilePoint(5, 5));
        var wall = farm.PlaceDone("gardsgard", 12, 12);
        wall.Damage = 30;
        farm.RunUntil(() => wall.Damage == 0, 1000, "gärdsgården är lagad");
    }

    [Fact]
    public void TheWoodpileThrowsLogsWhileThereIsWood()
    {
        var farm = new Farm(start: new TilePoint(5, 5));
        var pile = farm.PlaceDone("vedtraven", 14, 12);
        farm.State.SpawnPerson(0, PersonRole.Worker, pile.Entrance, "vedkastare");
        farm.RunUntil(() => pile.HasWorker, 100, "vedkastaren på plats");
        farm.Put(pile, "ved", 2);
        var rake = Soldier(farm, 1, "rafsbrigaden", 18, 12);
        rake.MoodTimer = 10_000;
        farm.Run(60);
        // Två vedträn à 5 - 1, sedan är veden slut.
        Assert.Equal(60 - 8, rake.Mood);
        Assert.Equal(0, pile.InputCount(farm.G("ved")));
    }

    [Fact]
    public void TheChainedDogBitesAndTorpetHasOnlyOne()
    {
        var farm = new Farm(start: new TilePoint(5, 5));
        var house = farm.PlaceDone("hundkojan", 14, 12);
        Assert.False(farm.State.CanPlace(0, farm.Data.Building("hundkojan"), new TilePoint(18, 12)));
        var hen = Soldier(farm, 1, "honschocktruppen", 16, 12);
        farm.RunUntil(() => farm.State.People.All(p => p.Id != hen.Id), 200, "hönan har gett upp för hunden");
    }

    [Fact]
    public void StorgardenMayKeepThreeDogs()
    {
        var farm = new Farm(start: new TilePoint(5, 5));
        var def = farm.Data.Building("hundkojan");
        for (int i = 0; i < 3; i++)
        {
            Assert.True(farm.State.CanPlace(1, def, new TilePoint(20 + 3 * i, 20)), $"koja {i + 1}");
            farm.Command(CommandType.PlaceBuilding, def.Index, 20 + 3 * i, 20, player: 1);
        }
        Assert.False(farm.State.CanPlace(1, def, new TilePoint(30, 20)));
        // Torpets egen räknas för sig.
        Assert.True(farm.State.CanPlace(0, def, new TilePoint(14, 12)));
    }

    [Fact]
    public void ARatTrapCatchesTheFirstEnemy()
    {
        var farm = new Farm(start: new TilePoint(5, 5));
        farm.Command(CommandType.PlaceTrap, 24, 20);
        farm.RunUntil(() => farm.State.Traps.Single().Armed, 2000, "fällan är gillrad");
        var rake = Soldier(farm, 1, "rafsbrigaden", 30, 20);
        rake.MoodTimer = 10_000;
        farm.Run(2);
        farm.Command(CommandType.MoveGroup, rake.Group, 30, 20, player: 1);
        farm.RunUntil(() => farm.State.Groups[rake.Group].Order == Hallonkriget.Sim.Military.GroupOrder.Idle, 200, "räfsan står rakt framför fällan");
        farm.Command(CommandType.MoveGroup, rake.Group, 20, 20, player: 1);
        farm.RunUntil(() => farm.State.Traps.Count == 0, 600, "fällan slår igen");
        Assert.Equal(60 - 15, rake.Mood);
    }

    [Fact]
    public void AGroupTakesABuildingItStandsAtForTwentySeconds()
    {
        var farm = new Farm(start: new TilePoint(5, 5));
        var mill = farm.PlaceDone("kvarnen", 14, 5);
        farm.Put(mill, "sad", 3);
        farm.RunUntil(() => mill.HasWorker || farm.State.TickCount > 50, 100, "");
        var men = Enumerable.Range(0, 3).Select(i => Soldier(farm, 1, "hogaffelgardet", 30 + i, 20)).ToList();
        farm.Run(2);
        farm.Command(CommandType.AttackBuilding, men[0].Group, mill.Id, player: 1);
        farm.RunUntil(() => mill.IsTaken, 1500, "kvarnen är tagen");
        Assert.Equal(1, mill.TakenBy);
        Assert.Equal(0, mill.InputCount(farm.G("sad")));
        Assert.Equal(1, farm.State.Players[1].BuildingsTaken);

        // När fienden har gått och en egen soldat kommer blir den ägarens igen.
        farm.Command(CommandType.MoveGroup, men[0].Group, 35, 25, player: 1);
        farm.Run(300);
        Assert.True(mill.IsTaken);
        var own = Soldier(farm, 0, "rafsbrigaden", 13, 10);
        farm.Run(1);
        farm.Command(CommandType.MoveGroup, own.Group, 13, 9, player: 0);
        farm.RunUntil(() => !mill.IsTaken, 1500, "kvarnen är fri");
    }

    /// <summary>
    /// En ensam soldat framför en dörr med stig på alla sidor. Soldater ställer sig inte på stigar, och två rutor bort tar ingen ett hus:
    /// där stod en högaffel i fem minuter framför en bod (långkörningen, Hallonbacken).
    /// </summary>
    [Theory]
    [InlineData(1)]
    [InlineData(5)]
    public void AHouseWithPathsAllAroundTheDoorIsTakenToo(int count)
    {
        var farm = new Farm(start: new TilePoint(5, 5));
        var mill = farm.PlaceDone("kvarnen", 14, 5);
        foreach (var (dx, dy) in new[] { (-1, 0), (1, 0), (-1, 1), (0, 1), (1, 1), (-1, -1), (1, -1) })
            if (farm.State.Map.IsWalkable(new TilePoint(mill.Entrance.X + dx, mill.Entrance.Y + dy), MoveClass.Foot))
                farm.State.Map.SetPath(new TilePoint(mill.Entrance.X + dx, mill.Entrance.Y + dy), PathState.Gravel);
        var men = Enumerable.Range(0, count).Select(i => Soldier(farm, 1, "hogaffelgardet", 30 + i, 20)).ToList();
        farm.Run(2);
        farm.Command(CommandType.AttackBuilding, men[0].Group, mill.Id, player: 1);
        farm.RunUntil(() => mill.IsTaken, 1500, "kvarnen är tagen");
    }

    [Fact]
    public void TakingTheHouseWithNoSoldiersLeftWinsTheMatch()
    {
        var farm = new Farm(start: new TilePoint(5, 5));
        // Gubben är spelare 0:s enda soldat. Han får ge upp först.
        var hero = farm.State.People.Single(p => p.Role == PersonRole.Soldier);
        var men = Enumerable.Range(0, 3).Select(i => Soldier(farm, 1, "hogaffelgardet", 20 + i, 20)).ToList();
        farm.Run(2);
        farm.Command(CommandType.AttackBuilding, men[0].Group, farm.Home.Id, player: 1);
        farm.RunUntil(() => farm.State.Winner == 1, 6000, "Storgården har vunnit");
        Assert.True(farm.State.Players[0].Defeated);
        Assert.True(farm.Home.IsTaken);
    }

    /// <summary>En fälla på en ö, närmare än den andra, får inte hindra hantlangaren från att gillra den som går att nå.</summary>
    [Fact]
    public void ATrapNobodyCanReachDoesNotStopTheOthers()
    {
        var farm = new Farm(width: 40, height: 30);
        for (int y = 8; y <= 12; y++)
        for (int x = 13; x <= 17; x++)
            if (x != 15 || y != 10) farm.State.Map.SetTerrain(new TilePoint(x, y), Terrain.Water);
        farm.State.SpawnPerson(0, PersonRole.Laborer, new TilePoint(10, 10));
        farm.Command(CommandType.PlaceTrap, 15, 10);
        farm.Command(CommandType.PlaceTrap, 30, 20);
        farm.RunUntil(() => farm.State.Traps.Any(t => t.Armed), 900, "fällan som går att nå är gillrad");
    }
}
