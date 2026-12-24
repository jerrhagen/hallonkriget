using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Map;

namespace Hallonkriget.Sim.Tests.Ai;

/// <summary>
/// Datorn ska spela lika bra från båda sidor av en speglad karta: husen hamnar spegelvänt, och är två
/// grannar lika nära är det slumpen som väljer vem som anfalls, inte ordningen i listan.
/// </summary>
public class MirroredComputerTests
{
    internal const int Width = 80;

    internal static MapDef Mirrored() => MapDef.Parse($$"""
        { "id": "prov", "size": [{{Width}}, 60], "symmetry": "mirror", "starts": [[14, 24]], "territories": [[0, 0, 39, 59]],
          "terrain": [
            { "terrain": "meadow", "ellipse": [25, 34, 5, 4], "rough": 3 },
            { "terrain": "forest", "ellipse": [5, 20, 4, 6], "rough": 3 },
            { "terrain": "forest", "ellipse": [20, 12, 5, 4], "rough": 2, "seed": 4 },
            { "terrain": "stony", "ellipse": [28, 22, 4, 3], "rough": 2 },
            { "terrain": "water", "ellipse": [12, 13, 4, 3], "rough": 2 },
            { "terrain": "scrap_heap", "ellipse": [8, 48, 1, 1] },
            { "terrain": "raspberry_thicket", "ellipse": [38, 20, 3, 3], "rough": 1 },
            { "terrain": "road", "band": [[-3, 40], [12, 38], [26, 41], [42, 39]] } ] }
        """);

    private static GameState Match(MapDef map, ulong seed, params Faction[] factions) =>
        GameState.NewMatch(MatchSetup.OnMap(seed, map, TestData.Game, factions.Select(f => new PlayerSetup(f, true)).ToArray()));

    /// <summary>Första och sista kolumnen som huset och åkerns rutor täcker.</summary>
    private static (int West, int East) Columns(BuildingDef def, TilePoint origin) => (origin.X, origin.X + def.Width + def.FieldWidth - 1);

    /// <summary>Två gårdar utan egen smak, som en människas, så att platserna går att jämföra ruta för ruta.</summary>
    [Theory]
    [InlineData(Faction.Torpet)]
    [InlineData(Faction.Storgarden)]
    public void TheHousesStandMirrored(Faction faction)
    {
        var s = GameState.NewMatch(MatchSetup.OnMap(1, Mirrored(), TestData.Game, (faction, false), (faction, false)));
        var homes = s.Buildings.Where(b => !b.Def.Buildable).ToArray();
        int placed = 0;
        foreach (var step in s.Data.Computer!.Steps)
        {
            var def = s.Data.Buildings[step.Building];
            // Som datorn: bara stegen som gäller lägret. Med båda lägrens steg blir den lilla kartan full.
            if (def.IsWall || !def.AllowedFor(faction) || !step.IsFor(faction)) continue;
            var west = s.FindSpot(0, def, homes[0], step.Recipe);
            var east = s.FindSpot(1, def, homes[1], step.Recipe);
            Assert.Equal(west is null, east is null);
            if (west is not { } w || east is not { } e) continue;
            Assert.True(w.Y == e.Y && Columns(def, w) is var a && Columns(def, e) is var b && a.West == Width - 1 - b.East,
                $"{def.Id}, hus {placed}: {w} i väster och {e} i öster");
            s.PlaceForTest(0, def, w);
            s.PlaceForTest(1, def, e);
            placed++;
        }
        Assert.True(placed > 50, $"bara {placed} hus fick plats");
    }

    /// <summary>
    /// Datorns gård ser inte likadan ut i varje match, men den bygger lika nära stugan från båda sidor:
    /// annars avgör en enda flyttad ruta på kartan vem som vinner där.
    /// </summary>
    [Fact]
    public void TheComputerHasItsOwnTasteButPlaysTheSameFromBothSides()
    {
        var map = Mirrored();
        var barn = TestData.Game.Building("logen");
        var spots = new[] { new HashSet<TilePoint>(), new HashSet<TilePoint>() };
        var toHome = new int[2];
        const int matches = 200;
        for (ulong seed = 1; seed <= matches; seed++)
        {
            var s = Match(map, seed, Faction.Torpet, Faction.Torpet);
            var homes = s.Buildings.Where(b => !b.Def.Buildable).ToArray();
            for (byte p = 0; p < 2; p++)
            {
                var spot = s.FindSpot(p, barn, homes[p])!.Value;
                Assert.Equal(spot, s.FindSpot(p, barn, homes[p]));
                spots[p].Add(p == 0 ? spot : new TilePoint(Width - barn.Width - spot.X, spot.Y));
                // Hur långt mot grannen logen står, räknat från stugan.
                toHome[p] += p == 0 ? spot.X - homes[p].Origin.X : homes[p].Origin.X - spot.X;
            }
        }
        Assert.True(spots[0].Count > 3, $"logen står bara på {spots[0].Count} olika platser");
        // Husen från början står enligt varje dators smak, så en plats som väljs någon enstaka gång kan fattas på den ena sidan.
        int alone = spots[0].Except(spots[1]).Count() + spots[1].Except(spots[0]).Count();
        Assert.True(alone * 3 <= spots[0].Count, $"samma platser, spegelvänt: {string.Join(" ", spots[0])} mot {string.Join(" ", spots[1])}");
        Assert.True(Math.Abs(toHome[0] - toHome[1]) < matches, $"logen står {(toHome[0] - toHome[1]) / (double)matches} rutor närmare grannen i väster");
    }

    [Fact]
    public void ThePathHomeIsMirrored()
    {
        var map = new GameMap(41, 30);
        for (int y = 8; y < 14; y++)
        for (int x = 14; x <= 26; x++) map.SetTerrain(new TilePoint(x, y), Terrain.Forest);
        var paths = new Pathfinder(map);
        List<TilePoint> west = new(), east = new();
        foreach (var from in new[] { new TilePoint(3, 5), new TilePoint(12, 2), new TilePoint(9, 27), new TilePoint(1, 14) })
        {
            Assert.True(paths.FindPath(from, new TilePoint(20, 20), MoveClass.Foot, west));
            Assert.True(paths.FindPath(new TilePoint(40 - from.X, from.Y), new TilePoint(20, 20), MoveClass.Foot, east, mirrored: true));
            Assert.Equal(west, east.Select(p => new TilePoint(40 - p.X, p.Y)));
        }
    }

    /// <summary>Fyra gårdar lika långt från varandra i sidled och i höjdled: alla har två närmaste grannar.</summary>
    [Fact]
    public void ChanceDecidesBetweenTwoNeighboursThatAreEquallyNear()
    {
        var map = MapDef.Parse("""{ "id": "prov", "size": [60, 60], "symmetry": "mirror_both", "starts": [[12, 12]], "territories": [[0, 0, 29, 29]] }""");
        var chosen = new int[4, 4];
        for (ulong seed = 1; seed <= 100; seed++)
        {
            var s = Match(map, seed, Faction.Torpet, Faction.Storgarden, Faction.Torpet, Faction.Storgarden);
            var homes = s.Buildings.Where(b => !b.Def.Buildable).ToArray();
            for (byte p = 0; p < 4; p++)
            {
                int first = s.EnemyBuildingToTake(p, homes[p])!.Owner;
                chosen[p, first]++;
                // Datorn står fast vid sitt val.
                for (int i = 0; i < 20; i++) s.Tick(Array.Empty<Command>());
                Assert.Equal(first, s.EnemyBuildingToTake(p, homes[p])!.Owner);
            }
        }
        for (int p = 0; p < 4; p++)
        for (int q = 0; q < 4; q++)
        {
            bool diagonal = Math.Abs(p - q) == 2;
            if (p == q || diagonal) Assert.Equal(0, chosen[p, q]);
            else Assert.InRange(chosen[p, q], 30, 70);
        }
    }
}
