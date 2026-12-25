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

    /// <summary>
    /// Den som delar en grupp intill en sjö får den nya halvans samlingsplats i vattnet (SplitGroup frågar bara om rutan
    /// ligger på kartan). Den vars plats i ledet ligger längre ut än två rutor från land får samlingsplatsen i stället
    /// (SlotFor), och vägsökningen tog emot vilket mål som helst som låg intill en öppen ruta, för att husens rutor ska gå
    /// att gå till. Så soldaten gick ut i sjön och blev stående där. Inspektionen hittade en gås på vattnet efter en timme
    /// på Myrbacken.
    /// </summary>
    [Fact]
    public void NobodyWalksIntoTheLake()
    {
        var farm = new Farm(60, 40, new TilePoint(4, 4));
        var s = farm.State;
        for (int x = 36; x <= 44; x++)
        for (int y = 14; y <= 26; y++)
            s.Map.SetTerrain(new TilePoint(x, y), Terrain.Water);

        // Vänd mot norr, fem i bredd: den nya halvan hamnar sex rutor österut, med samlingsplatsen på sjöns första ruta.
        var unit = farm.Data.Unit("rafsbrigaden");
        var group = s.NewGroupForTest(0, unit, new TilePoint(30, 20), facing: 0, columns: 5);
        for (int i = 0; i < 10; i++) s.SpawnSoldierIn(group, unit);
        Assert.DoesNotContain(s.People, p => s.Map.TerrainAt(p.Tile) == Terrain.Water);
        farm.Command(CommandType.SplitGroup, group.Id);
        var half = s.Groups[group.Id + 1];
        Assert.True(half.Id != group.Id && half.Members.Count == 5, "Gruppen delades inte");
        Assert.Equal(Terrain.Water, s.Map.TerrainAt(half.Anchor));

        for (int t = 0; t < 900; t++)
        {
            farm.Run(1);
            foreach (var p in s.People)
                Assert.True(p.Inside || s.Map.TerrainAt(p.Tile) != Terrain.Water, $"{p.Id} står i sjön vid {p.Tile} efter {t} tick");
        }
        // Och ingen står kvar med en order som inte går att följa.
        Assert.NotEqual(Sim.Military.GroupOrder.Move, half.Order);
        Assert.NotEqual(Sim.Military.GroupOrder.Move, group.Order);
    }

    /// <summary>Vägen får sluta på ett hus eller en mur, men inte i vatten, och inte i myr för den som kör.</summary>
    [Fact]
    public void AWayNeverEndsWhereNobodyCanStand()
    {
        var map = new GameMap(12, 12);
        map.SetTerrain(new TilePoint(6, 5), Terrain.Water);
        map.SetTerrain(new TilePoint(6, 7), Terrain.Bog);
        map.SetOccupant(new TilePoint(8, 5), 1);
        var paths = new Pathfinder(map);
        var way = new List<TilePoint>();
        var from = new TilePoint(2, 5);
        Assert.False(paths.CanReach(from, new TilePoint(6, 5), MoveClass.Foot));
        Assert.False(paths.FindPath(from, new TilePoint(6, 5), MoveClass.Foot, way));
        Assert.True(paths.FindPath(from, new TilePoint(6, 7), MoveClass.Foot, way));
        Assert.False(paths.FindPath(from, new TilePoint(6, 7), MoveClass.Vehicle, way));
        // Ett hus är ett mål som förut.
        Assert.True(paths.FindPath(from, new TilePoint(8, 5), MoveClass.Foot, way));
        Assert.Equal(new TilePoint(8, 5), way[^1]);
    }

    /// <summary>
    /// En gärdsgård ställs ut i gluggen mellan två hus, rakt på rutan där en bärare står. De fyra raka grannrutorna är stängda,
    /// och snett gick ingen mellan stängda hörn, så han stod i muren för alltid, med det han bar. Vakthunden hittade honom
    /// efter 42 minuter på Grannarna, där datorn stängde gluggen mellan boden och logen. Den som står på en stängd ruta
    /// får nu ta sig ut snett.
    /// </summary>
    [Fact]
    public void SomeoneAWallIsBuiltOnGetsOut()
    {
        var farm = new Farm(60, 40, new TilePoint(4, 4));
        var s = farm.State;
        foreach (var p in s.People) if (p.Role == PersonRole.Carrier) p.Role = PersonRole.Recruit;
        var table = s.PlaceForTest(0, farm.Data.Building("kafferepet"), new TilePoint(30, 8));
        table.CompleteAtOnce(Array.Empty<GoodAmount>());
        Assert.True(farm.Home.OutputCount(farm.G("knackebrod")) > 0);

        // Bäraren står i en glugg, och gluggen muras igen: på hans ruta, norr, söder, öster och väster om den.
        var at = new TilePoint(20, 20);
        var carrier = s.SpawnPerson(0, PersonRole.Carrier, at);
        var wall = farm.Data.Building("gardsgard");
        foreach (var (dx, dy) in new[] { (0, 0), (0, -1), (0, 1), (1, 0), (-1, 0) })
            s.PlaceForTest(0, wall, new TilePoint(at.X + dx, at.Y + dy)).CompleteAtOnce(Array.Empty<GoodAmount>());
        Assert.False(s.Map.IsWalkable(at, MoveClass.Foot));

        farm.Run(900);
        Assert.NotEqual(at, carrier.Tile);
        Assert.True(table.InputCount(farm.G("knackebrod")) > 0, "Bäraren kom aldrig ut ur muren, så bordet fick inget bröd");
    }

    /// <summary>Från en stängd ruta går det att ta sig ut snett till öppen mark. Är allt runt om stängt går det inte.</summary>
    [Fact]
    public void TheWayOutOfAClosedTileMayBeDiagonal()
    {
        var map = new GameMap(12, 12);
        var at = new TilePoint(5, 5);
        int house = 1;
        foreach (var (dx, dy) in new[] { (0, 0), (0, -1), (0, 1), (1, 0), (-1, 0) })
            map.SetOccupant(new TilePoint(at.X + dx, at.Y + dy), house++);
        var paths = new Pathfinder(map);
        var way = new List<TilePoint>();
        var far = new TilePoint(10, 10);
        Assert.True(paths.CanReach(at, far, MoveClass.Foot));
        Assert.True(paths.FindPath(at, far, MoveClass.Foot, way));
        Assert.Equal(1, Math.Abs(way[1].X - at.X) * Math.Abs(way[1].Y - at.Y));
        // Den som står på öppen mark går inte snett mellan två stängda hörn, som förut.
        Assert.False(paths.FindPath(new TilePoint(4, 4), new TilePoint(5, 5), MoveClass.Foot, way) && way.Count == 2);

        foreach (var (dx, dy) in new[] { (1, 1), (-1, 1), (1, -1), (-1, -1) })
            map.SetOccupant(new TilePoint(at.X + dx, at.Y + dy), house++);
        Assert.False(paths.CanReach(at, far, MoveClass.Foot));
        Assert.False(paths.FindPath(at, far, MoveClass.Foot, way));
    }

    /// <summary>En rad vatten tvärs över kartan med en enda öppen ruta.</summary>
    private static void DigCanal(GameState s, int x, int gap)
    {
        for (int y = 0; y < s.MapHeight; y++)
            if (y != gap) s.Map.SetTerrain(new TilePoint(x, y), Terrain.Water);
    }

    /// <summary>En soldat i en egen grupp vars plats är rutan där hen står.</summary>
    private static Person SoldierAt(Farm farm, byte owner, string unit, int x, int y)
    {
        var def = farm.Data.Unit(unit);
        var group = farm.State.NewGroupForTest(owner, def, new TilePoint(x, y), facing: 0, columns: 1);
        farm.State.SpawnSoldierIn(group, def);
        var p = Assert.Single(farm.State.People, p => p.Group == group.Id);
        Assert.Equal(new TilePoint(x, y), p.Tile);
        p.MoodTimer = 100_000;
        return p;
    }

    /// <summary>
    /// Kaffedrängen slår aldrig tillbaka, men mindes den som hade slagit henne så länge fienden levde, också på andra sidan
    /// kartan. Då räknades hon som i strid för alltid: ingen fick gå in på hennes ruta, och hon själv inte på någon annans.
    /// Vakthunden hittade fem av datorns grupper som stod fast så kring en bod på Hallonbacken.
    /// </summary>
    [Fact]
    public void TheCoffeeHandForgetsTheOneWhoHitHer()
    {
        var farm = new Farm(60, 24, new TilePoint(3, 3));
        var s = farm.State;
        DigCanal(s, 30, 12);
        var hand = SoldierAt(farm, 0, "kaffedrangen", 30, 12);
        var foe = SoldierAt(farm, 1, "rafsbrigaden", 32, 12);
        hand.Mood = 1000;
        // Finns det inget att fylla brickan med står hon kvar på sin plats.
        for (int good = 0; good < farm.Data.Goods.Count; good++)
            while (farm.Home.TakeOutput(good)) { }
        farm.RunUntil(() => hand.CombatTicks > 0, 200, "räfsan har slagit till");
        // Striden är över: räfsan är på andra sidan kartan, och har det bra.
        s.Groups[foe.Group].Anchor = foe.Tile = foe.From = new TilePoint(48, 4);
        farm.Run(100);
        Assert.Equal((0, PersonRole.Soldier), (hand.CombatTicks, foe.Role));
        Assert.Equal(new TilePoint(30, 12), hand.Tile);

        // Hon står kvar i gluggen, och en av de egna går om henne.
        var man = SoldierAt(farm, 0, "rafsbrigaden", 24, 12);
        farm.Command(CommandType.MoveGroup, man.Group, 36, 8);
        farm.RunUntil(() => man.Tile.X > 30, 600, "mannen har gått förbi kaffedrängen");
    }

    /// <summary>
    /// Höns utan skott går till logen när den är inom räckhåll, fågelvägen. Gick vägen dit först bort från logen var den utom
    /// räckhåll efter ett steg, och då vände de till sin plats, där den var inom räckhåll igen. Så gick de fram och tillbaka
    /// för alltid, och gruppen kom aldrig fram.
    /// </summary>
    [Fact]
    public void AHenOnHerWayToTheEggsDoesNotTurnBack()
    {
        var farm = new Farm(70, 40, new TilePoint(3, 3));
        var s = farm.State;
        var barn = s.PlaceForTest(0, farm.Data.Building("logen"), new TilePoint(14, 16));
        barn.CompleteAtOnce(new[] { new GoodAmount(farm.G("agg"), 0) });
        farm.Put(barn, "agg", 2);
        // Hönan står längst in i en vik, precis inom räckhåll. Vägen ut går österut, längre bort.
        var at = new TilePoint(barn.Entrance.X + 25, barn.Entrance.Y);
        for (int x = at.X - 1; x <= at.X + 3; x++)
            foreach (int dy in new[] { -1, 1 }) s.Map.SetTerrain(new TilePoint(x, at.Y + dy), Terrain.Water);
        s.Map.SetTerrain(new TilePoint(at.X - 1, at.Y), Terrain.Water);

        var hen = SoldierAt(farm, 0, "honschocktruppen", at.X, at.Y);
        hen.Shots = 0;
        farm.RunUntil(() => hen.Shots > 0, 1500, "hönan har hämtat ägg");
    }
}
