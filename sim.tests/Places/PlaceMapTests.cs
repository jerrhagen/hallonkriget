using Hallonkriget.Sim.Map;

namespace Hallonkriget.Sim.Tests.Places;

/// <summary>Platserna i kartornas filer går att använda: slaget finns, marken är fri och varje gård kommer dit.</summary>
public class PlaceMapTests
{
    public static IEnumerable<object[]> WithPlaces() => Directory.GetFiles(Path.Combine(ArchitectureTests.RepoRoot(), "data", "maps"), "*.json")
        .Select(f => Path.GetFileNameWithoutExtension(f)!).Order(StringComparer.Ordinal).Where(id => TestData.Map(id).Places.Length > 0).Select(id => new object[] { id });

    [Theory, MemberData(nameof(WithPlaces))]
    public void EveryPlaceIsOnOpenGroundThatEveryoneCanReach(string id)
    {
        var def = TestData.Map(id);
        var players = def.Starts.Select((_, i) => new PlayerSetup((Faction)(i % 2), true)).ToArray();
        var s = GameState.NewMatch(MatchSetup.OnMap(1, def, TestData.Game, players) with { Places = PlaceRule.Places });
        Assert.Equal(def.Places.Length, s.Places.Count);
        int room = TestData.Game.Places!.Room;
        foreach (var place in s.Places)
            for (int y = -room; y <= room; y++)
            for (int x = -room; x <= room; x++)
            {
                var t = new TilePoint(place.Tile.X + x, place.Tile.Y + y);
                Assert.True(s.Map.Inside(t) && s.Map.TerrainAt(t) == Terrain.Clearing && s.Map.IsWalkable(t, MoveClass.Foot), $"{place.Def.Id} {place.Tile}: {t} är inte fri glänta");
            }
        foreach (var home in s.Buildings.Where(b => b.Def.IsStorage).GroupBy(b => b.Owner).Select(g => g.First()))
        {
            var reached = Reach(s.Map, home.Entrance);
            Assert.All(s.Places, p => Assert.True(reached.Contains(p.Tile), $"Gård {home.Owner} kommer inte till {p.Def.Id} {p.Tile}"));
        }
    }

    private static HashSet<TilePoint> Reach(GameMap map, TilePoint from)
    {
        var seen = new HashSet<TilePoint> { from };
        var next = new Queue<TilePoint>(seen);
        while (next.TryDequeue(out var t))
            foreach (var (x, y) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
            {
                var n = new TilePoint(t.X + x, t.Y + y);
                if (map.Inside(n) && map.IsWalkable(n, MoveClass.Foot) && seen.Add(n)) next.Enqueue(n);
            }
        return seen;
    }
}
