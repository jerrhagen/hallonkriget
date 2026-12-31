using Hallonkriget.Game.Ui;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.Military;

namespace Hallonkriget.Sim.Tests.Military;

/// <summary>
/// Flera grupper på ett högerklick står bredvid varandra (Lineup). Var platsen ett träd eller vatten fick gruppen rutan man klickade på,
/// där det redan stod någon: med fem grupper blev det en hög vid vart sjätte klick (game/Ui/StandingRoom.cs).
/// </summary>
public class StandingRoomTests
{
    private static GameMap Map(string id)
    {
        var def = TestData.Map(id);
        var players = def.Starts.Select((_, i) => new PlayerSetup((Faction)(i % 2), true)).ToArray();
        return GameState.NewMatch(MatchSetup.OnMap(1, def, TestData.Game, players)).Map;
    }

    private static (int Width, int Depth, bool Back)[] Army(int count) => Enumerable.Repeat((5, 2, false), count).ToArray();

    private static TilePoint Wanted(TilePoint to, int toward, LineupPlace p)
    {
        var (fx, fy) = Group.Directions[toward];
        return new TilePoint(to.X - p.Along * fy - p.Behind * fx, to.Y + p.Along * fx - p.Behind * fy);
    }

    private static bool CanStand(GameMap map, TilePoint t) => map.Inside(t) && map.IsWalkable(t, MoveClass.Foot);

    /// <summary>Vart tredje steg åt varje håll över hela kartan, åt alla åtta hållen.</summary>
    private static IEnumerable<(TilePoint To, int Toward)> Clicks(GameMap map)
    {
        for (int y = 0; y < map.Height; y += 3)
        for (int x = 0; x < map.Width; x += 3)
        for (int d = 0; d < 8; d++)
            yield return (new TilePoint(x, y), d);
    }

    /// <summary>En ensam grupp får precis rutan man klickade på, också när den inte går att stå på.</summary>
    [Fact]
    public void AGroupOnItsOwnGoesWhereItIsTold()
    {
        var map = Map("grannarna");
        Assert.All(Clicks(map), c => Assert.Equal(c.To, Assert.Single(StandingRoom.For(map, c.To, c.Toward, Army(1)))));
    }

    /// <summary>Den vars plats är ledig får den, som förut.</summary>
    [Fact]
    public void WhoeverHasRoomStandsInLine()
    {
        var map = Map("myrbacken");
        var army = Army(4);
        var places = Lineup.Arrange(army);
        foreach (var (to, toward) in Clicks(map))
        {
            var tiles = StandingRoom.For(map, to, toward, army);
            for (int i = 0; i < army.Length; i++)
                if (Wanted(to, toward, places[i]) is var wanted && CanStand(map, wanted)) Assert.Equal(wanted, tiles[i]);
        }
    }

    /// <summary>De andra står för sig själva i närheten, på en ruta som går att stå på, och ingen går förbi den bredvid.</summary>
    [Theory]
    [InlineData("grannarna", 3)]
    [InlineData("grannarna", 5)]
    [InlineData("myrbacken", 5)]
    [InlineData("hallonbacken", 7)]
    public void NobodyStandsOnTopOfAnother(string id, int count)
    {
        var map = Map(id);
        var army = Army(count);
        var places = Lineup.Arrange(army);
        int clicks = 0, piles = 0, before = 0;
        foreach (var (to, toward) in Clicks(map))
        {
            if (!CanStand(map, to)) continue;
            clicks++;
            var tiles = StandingRoom.For(map, to, toward, army);
            if (tiles.Distinct().Count() < count) piles++;
            if (places.Select(p => Wanted(to, toward, p)).Select(t => CanStand(map, t) ? t : to).Distinct().Count() < count) before++;
            Assert.All(tiles, t => Assert.True(CanStand(map, t)));
            var (fx, fy) = Group.Directions[toward];
            int Along(TilePoint t) => -(t.X * fy) + t.Y * fx;
            for (int i = 0; i < count; i++)
            for (int j = i + 1; j < count; j++)
                if (places[i].Behind == places[j].Behind && tiles[i] != to && tiles[j] != to) Assert.True(Along(tiles[i]) < Along(tiles[j]));
        }
        Assert.True(before > clicks / 50, $"Provet säger inget: förut {before} högar av {clicks}.");
        // De som är kvar är hörn där det inte finns någon plats, och där går den dit man pekade som förut.
        Assert.True(piles * 10 <= before, $"{piles} högar av {clicks} klick, förut {before}.");
    }

    /// <summary>Klickar man där ingen kan stå får de som har plats stå där, och är det bara vatten går alla dit man pekade.</summary>
    [Fact]
    public void AClickWhereNobodyCanStandStillWorks()
    {
        var map = Map("skogstjarnen");
        foreach (var (to, toward) in Clicks(map))
            foreach (var tile in StandingRoom.For(map, to, toward, Army(3)))
                Assert.True(tile == to || CanStand(map, tile));
    }
}
