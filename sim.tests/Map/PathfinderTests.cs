using System.Diagnostics;
using Hallonkriget.Sim.Map;

namespace Hallonkriget.Sim.Tests.Map;

[Collection("Tidsmatning")]
public class PathfinderTests
{
    private static List<TilePoint> Find(string ascii, MoveClass move = MoveClass.Foot)
    {
        var map = MapAscii.Parse(ascii, out var start, out var goal);
        var path = new List<TilePoint>();
        Assert.True(new Pathfinder(map).FindPath(start, goal, move, path), "ingen väg hittades");
        return path;
    }

    private static bool Exists(string ascii, MoveClass move = MoveClass.Foot)
    {
        var map = MapAscii.Parse(ascii, out var start, out var goal);
        return new Pathfinder(map).FindPath(start, goal, move, new List<TilePoint>());
    }

    /// <summary>Varje steg i vägen går till en granne, och vägen börjar och slutar rätt.</summary>
    private static void AssertConnected(List<TilePoint> path, TilePoint start, TilePoint goal)
    {
        Assert.Equal(start, path[0]);
        Assert.Equal(goal, path[^1]);
        for (int i = 1; i < path.Count; i++)
        {
            int dx = Math.Abs(path[i].X - path[i - 1].X), dy = Math.Abs(path[i].Y - path[i - 1].Y);
            Assert.True(dx <= 1 && dy <= 1 && dx + dy > 0, $"hopp mellan {path[i - 1]} och {path[i]}");
        }
    }

    [Fact]
    public void StartIsGoal()
    {
        var map = new GameMap(3, 3);
        var path = new List<TilePoint>();
        Assert.True(new Pathfinder(map).FindPath(new TilePoint(1, 1), new TilePoint(1, 1), MoveClass.Foot, path));
        Assert.Equal(new[] { new TilePoint(1, 1) }, path);
    }

    [Fact]
    public void WalksStraightAcrossOpenGround()
    {
        var path = Find("""
            S.....G
            """);
        Assert.Equal(7, path.Count);
        AssertConnected(path, new TilePoint(0, 0), new TilePoint(6, 0));
    }

    /// <summary>
    /// En stig som går ner och runt mellan två dörrar. Den som genar över gräset kommer fram fortare. Bäraren tar stigen
    /// ändå, som i Knights and Merchants, men inte hur lång den än är.
    /// </summary>
    [Fact]
    public void WhoeverKeepsToThePathTakesTheLongerWay()
    {
        var map = new GameMap(16, 16);
        var (a, b) = (new TilePoint(2, 2), new TilePoint(12, 2));
        for (int y = 2; y <= 10; y++) { map.SetPath(new TilePoint(2, y), PathState.Trodden); map.SetPath(new TilePoint(12, y), PathState.Gravel); }
        for (int x = 3; x < 12; x++) map.SetPath(new TilePoint(x, 10), PathState.Trodden);
        var finder = new Pathfinder(map);
        List<TilePoint> path = new(), other = new();
        Assert.True(finder.FindPath(a, b, MoveClass.Foot, path));
        Assert.Contains(path, t => !map.IsWay(t));
        Assert.True(finder.FindPath(a, b, MoveClass.Foot, path, offPath: 8));
        AssertConnected(path, a, b);
        Assert.All(path, t => Assert.True(map.IsWay(t), $"{t} ligger utanför stigen"));
        // Samma väg åt andra hållet, och tvärs över när stigen är bruten på mitten.
        Assert.True(finder.FindPath(b, a, MoveClass.Foot, other, offPath: 8));
        Assert.All(other, t => Assert.True(map.IsWay(t)));
        for (int x = 4; x < 11; x++) map.SetPath(new TilePoint(x, 10), PathState.None);
        Assert.True(finder.FindPath(a, b, MoveClass.Foot, path, offPath: 8));
        Assert.Contains(path, t => !map.IsWay(t));
    }

    /// <summary>Den som drar en ny stig går runt ängen, där ingen stig får läggas, och följer den som redan är planerad.</summary>
    [Fact]
    public void ANewPathGoesWhereItCanBeLaid()
    {
        var map = MapAscii.Parse("""
            ........
            ........
            S......G
            ........
            """, out var start, out var goal);
        for (int y = 1; y < 4; y++) for (int x = 3; x < 5; x++) map.SetTerrain(new TilePoint(x, y), Terrain.Meadow);
        var finder = new Pathfinder(map);
        var path = new List<TilePoint>();
        Assert.True(finder.FindPath(start, goal, MoveClass.Foot, path));
        Assert.Contains(path, t => !map.CanLayPath(t));
        Assert.True(finder.FindPath(start, goal, MoveClass.Foot, path, offPath: 24, laying: true));
        Assert.All(path, t => Assert.True(map.CanLayPath(t), $"{t} går inte att lägga stig på"));

        foreach (var t in new[] { new TilePoint(2, 1), new TilePoint(3, 0), new TilePoint(4, 0), new TilePoint(5, 1), new TilePoint(6, 1) }) map.SetPath(t, PathState.Planned);
        Assert.True(finder.FindPath(start, goal, MoveClass.Foot, path, offPath: 24, laying: true));
        Assert.Contains(new TilePoint(6, 1), path);
    }

    [Fact]
    public void WalksDiagonally()
    {
        var path = Find("""
            S...
            ....
            ....
            ...G
            """);
        Assert.Equal(4, path.Count);
    }

    [Fact]
    public void GoesAroundWater()
    {
        var path = Find("""
            ......
            S.~~.G
            ..~~..
            ......
            """);
        AssertConnected(path, new TilePoint(0, 1), new TilePoint(5, 1));
        Assert.DoesNotContain(path, p => p.X is 2 or 3 && p.Y is 1 or 2);
    }

    [Fact]
    public void NoPathThroughAWallOfWater()
    {
        Assert.False(Exists("""
            S.~..
            ..~.G
            ..~..
            """));
    }

    [Fact]
    public void DoesNotCutCornersBetweenObstacles()
    {
        // Diagonalen mellan två vattenrutor är stängd.
        Assert.False(Exists("""
            S~
            ~G
            """));
    }

    [Fact]
    public void PrefersALongerPathOverForest()
    {
        // Rakt genom skogen är 5 steg á 4× stigkostnaden. Omvägen på stig är billigare.
        var path = Find("""
            #######
            S#TTT#G
            .......
            """);
        Assert.DoesNotContain(path, p => p.Y == 1 && p.X is >= 2 and <= 4);
    }

    [Fact]
    public void PrefersTroddenPathOverGrass()
    {
        // Stigen gör en omväg på en rad men är dubbelt så snabb.
        var path = Find("""
            .#######.
            S.......G
            """);
        Assert.Contains(path, p => p.Y == 0 && p.X == 4);
    }

    [Fact]
    public void PlannedPathIsNotFasterThanGrass()
    {
        var path = Find("""
            .+++++++.
            S.......G
            """);
        Assert.DoesNotContain(path, p => p.Y == 0);
    }

    [Fact]
    public void VehiclesCannotCrossBog()
    {
        const string map = """
            mmm
            SmG
            mmm
            """;
        Assert.True(Exists(map, MoveClass.Foot));
        Assert.False(Exists(map, MoveClass.Vehicle));
    }

    [Fact]
    public void BuildingsBlockButCanBeTheGoal()
    {
        Assert.False(Exists("""
            ~~~~~
            S.B.G
            ~~~~~
            """));

        var map = MapAscii.Parse("""
            S..B
            """, out var start, out _);
        var path = new List<TilePoint>();
        Assert.True(new Pathfinder(map).FindPath(start, new TilePoint(3, 0), MoveClass.Foot, path));
        Assert.Equal(new TilePoint(3, 0), path[^1]);
    }

    [Fact]
    public void ReportsCostAlongTheWay()
    {
        var map = MapAscii.Parse("""
            S##G
            """, out var start, out var goal);
        var pf = new Pathfinder(map);
        Assert.True(pf.FindPath(start, goal, MoveClass.Foot, new List<TilePoint>()));
        // Kostnaden är för rutorna man går in på: två stigrutor och målrutan på gräs.
        int expected = 2 * Pathfinder.Straight * TerrainRules.PathStepCost +
                       Pathfinder.Straight * TerrainRules.StepCost(Terrain.Clearing, MoveClass.Foot);
        Assert.Equal(expected, pf.LastCost);
    }

    [Fact]
    public void OutsideTheMapIsNoPath()
    {
        var map = new GameMap(5, 5);
        var pf = new Pathfinder(map);
        Assert.False(pf.FindPath(new TilePoint(0, 0), new TilePoint(5, 0), MoveClass.Foot, new List<TilePoint>()));
        Assert.False(pf.FindPath(new TilePoint(-1, 0), new TilePoint(2, 2), MoveClass.Foot, new List<TilePoint>()));
    }

    [Fact]
    public void SameQueryGivesSamePathEveryTime()
    {
        // Många vägar är lika billiga på öppen mark. Valet mellan dem ska vara fast.
        var map = new GameMap(40, 40);
        var a = new List<TilePoint>();
        var b = new List<TilePoint>();
        var pf = new Pathfinder(map);
        pf.FindPath(new TilePoint(1, 3), new TilePoint(37, 30), MoveClass.Foot, a);
        pf.FindPath(new TilePoint(5, 5), new TilePoint(6, 30), MoveClass.Foot, new List<TilePoint>());
        new Pathfinder(map).FindPath(new TilePoint(1, 3), new TilePoint(37, 30), MoveClass.Foot, b);
        Assert.Equal(a, b);
    }

    [Fact]
    public void FindsTheCheapestPathOnARandomMap()
    {
        // Jämför A* mot en enkel Dijkstra på slumpade kartor.
        var rng = new Hallonkriget.Sim.Determinism.Rng(77);
        var terrains = new[] { Terrain.Clearing, Terrain.Clearing, Terrain.Forest, Terrain.Stony, Terrain.Water, Terrain.Road, Terrain.Bog };
        for (int round = 0; round < 30; round++)
        {
            var map = new GameMap(24, 18);
            foreach (var p in map.AllTiles())
            {
                map.SetTerrain(p, terrains[rng.Range(0, terrains.Length - 1)]);
                if (map.CanLayPath(p) && rng.Chance(20)) map.SetPath(p, PathState.Trodden);
            }
            var start = new TilePoint(rng.Range(0, 23), rng.Range(0, 17));
            var goal = new TilePoint(rng.Range(0, 23), rng.Range(0, 17));
            map.SetTerrain(start, Terrain.Clearing);
            map.SetTerrain(goal, Terrain.Clearing);

            var pf = new Pathfinder(map);
            bool found = pf.FindPath(start, goal, MoveClass.Foot, new List<TilePoint>());
            int best = Dijkstra(map, start, goal);
            Assert.Equal(best >= 0, found);
            if (found) Assert.Equal(best, pf.LastCost);
        }
    }

    /// <summary>
    /// Av flera lika billiga vägar ska samma väljas varje gång, på alla datorer och i alla versioner: annars går en sparad match
    /// åt ett annat håll. Facit är en A* som är skriven så enkelt det går: lägst uppskattad kostnad först, av lika den som kom först.
    /// </summary>
    [Fact]
    public void PicksTheSameOfManyEquallyCheapPathsAsTheSimplestSearch()
    {
        var rng = new Hallonkriget.Sim.Determinism.Rng(62);
        var terrains = new[] { Terrain.Clearing, Terrain.Clearing, Terrain.Clearing, Terrain.Clearing, Terrain.Forest, Terrain.Water, Terrain.Road, Terrain.Bog };
        int found = 0;
        for (int round = 0; round < 60; round++)
        {
            var map = new GameMap(40, 30);
            var pf = new Pathfinder(map);
            foreach (var p in map.AllTiles())
            {
                map.SetTerrain(p, terrains[rng.Range(0, terrains.Length - 1)]);
                if (map.CanLayPath(p) && rng.Chance(15)) map.SetPath(p, rng.Chance(50) ? PathState.Gravel : PathState.Trodden);
                if (map.TerrainAt(p) == Terrain.Clearing && rng.Chance(8)) map.SetOccupant(p, 1 + rng.Range(0, 2));
            }
            for (int i = 0; i < 6; i++)
            {
                var start = new TilePoint(rng.Range(0, 39), rng.Range(0, 29));
                var goal = new TilePoint(rng.Range(0, 39), rng.Range(0, 29));
                var move = i % 3 == 2 ? MoveClass.Vehicle : MoveClass.Foot;
                bool mirrored = i % 2 == 1;
                var path = new List<TilePoint>();
                bool exists = pf.FindPath(start, goal, move, path, mirrored);
                Assert.Equal(SimplestSearch(map, start, goal, move, mirrored), path);
                if (exists) found++;
            }
        }
        Assert.InRange(found, 100, 360);
    }

    /// <summary>Kön i Pathfinder bygger på att inget steg är billigare än så. Den som lägger till en snabbare väg ändrar talet här.</summary>
    [Fact]
    public void NothingIsCheaperThanTheLowestStepCost()
    {
        var map = new GameMap(2, 1);
        var tile = new TilePoint(0, 0);
        int lowest = int.MaxValue;
        foreach (var move in Enum.GetValues<MoveClass>())
            foreach (var terrain in Enum.GetValues<Terrain>())
            {
                map.SetTerrain(tile, terrain);
                lowest = Math.Min(lowest, map.StepCost(map.Index(tile), move));
                foreach (var state in Enum.GetValues<PathState>())
                {
                    if (!map.CanLayPath(tile)) continue;
                    map.SetPath(tile, state);
                    lowest = Math.Min(lowest, map.StepCost(map.Index(tile), move));
                }
            }
        Assert.Equal(TerrainRules.MinStepCost, lowest);
    }

    private static List<TilePoint> SimplestSearch(GameMap map, TilePoint start, TilePoint goal, MoveClass move, bool mirrored)
    {
        // Målet får vara ett hus, men inte vatten, och inte myr för den som kör.
        if (start != goal && !TerrainRules.IsPassable(map.TerrainAt(goal), move)) return new List<TilePoint>();
        var path = SimplestSearch(map, start, goal, move, mirrored, squeeze: false);
        // Bara den som inte kommer ut ur huset hen står i på vanligt sätt får tränga sig ut snett.
        return path.Count > 0 || map.OccupantAt(start) == 0 ? path : SimplestSearch(map, start, goal, move, mirrored, squeeze: true);
    }

    private static List<TilePoint> SimplestSearch(GameMap map, TilePoint start, TilePoint goal, MoveClass move, bool mirrored, bool squeeze)
    {
        var path = new List<TilePoint>();
        int home = map.OccupantAt(start), sequence = 0;
        var cost = new Dictionary<TilePoint, int> { [start] = 0 };
        var from = new Dictionary<TilePoint, TilePoint>();
        var closed = new HashSet<TilePoint>();
        var queue = new PriorityQueue<TilePoint, (int, int)>();
        queue.Enqueue(start, (Guess(start), sequence++));
        while (queue.TryDequeue(out var p, out _))
        {
            if (!closed.Add(p)) continue;
            if (p == goal)
            {
                for (path.Add(p); from.TryGetValue(p, out var before); p = before) path.Add(before);
                path.Reverse();
                return path;
            }
            foreach (var (dx, dy) in new[] { (1, 0), (0, 1), (-1, 0), (0, -1), (1, 1), (-1, 1), (-1, -1), (1, -1) })
            {
                int sx = mirrored ? -dx : dx;
                var q = new TilePoint(p.X + sx, p.Y + dy);
                if (!map.Inside(q) || closed.Contains(q) || !(q == goal || Open(q))) continue;
                bool out_ = squeeze && home != 0 && map.IsOccupiedBy(map.Index(p), home, move) && map.IsWalkable(q, move);
                if (dx != 0 && dy != 0 && !out_ && !(Open(new TilePoint(p.X + sx, p.Y)) && Open(new TilePoint(p.X, p.Y + dy)))) continue;
                int g = cost[p] + (dx != 0 && dy != 0 ? Pathfinder.Diagonal : Pathfinder.Straight) * map.StepCost(map.Index(q), move);
                if (cost.TryGetValue(q, out int known) && g >= known) continue;
                (cost[q], from[q]) = (g, p);
                queue.Enqueue(q, (g + Guess(q), sequence++));
            }
        }
        return path;

        bool Open(TilePoint p) => map.IsWalkable(p, move) || (home != 0 && map.IsOccupiedBy(map.Index(p), home, move));

        int Guess(TilePoint p)
        {
            int dx = Math.Abs(p.X - goal.X), dy = Math.Abs(p.Y - goal.Y), diagonal = Math.Min(dx, dy);
            return (Pathfinder.Straight * (Math.Max(dx, dy) - diagonal) + Pathfinder.Diagonal * diagonal) * TerrainRules.MinStepCost;
        }
    }

    [Fact]
    public void CanReachAnswersLikeALongSearch()
    {
        // Hus, sjöar och folk som står i husen, på slumpade kartor. Facit är en enkel genomgång av alla rutor.
        var rng = new Hallonkriget.Sim.Determinism.Rng(1958);
        int reached = 0;
        for (int round = 0; round < 300; round++)
        {
            var map = new GameMap(16, 12);
            var pf = new Pathfinder(map);
            foreach (var p in map.AllTiles())
                map.SetTerrain(p, rng.Range(0, 9) switch { < 4 => Terrain.Water, 4 => Terrain.Bog, _ => Terrain.Clearing });
            for (int house = 1; house <= 3; house++)
            {
                int x0 = rng.Range(0, 13), y0 = rng.Range(0, 9);
                for (int y = y0; y < y0 + 3; y++)
                for (int x = x0; x < x0 + 3; x++)
                {
                    map.SetTerrain(new TilePoint(x, y), Terrain.Clearing);
                    map.SetOccupant(new TilePoint(x, y), house);
                }
                foreach (var move in new[] { MoveClass.Foot, MoveClass.Vehicle })
                {
                    var start = new TilePoint(rng.Range(0, 15), rng.Range(0, 11));
                    var goal = new TilePoint(rng.Range(0, 15), rng.Range(0, 11));
                    bool expected = Walk(map, start, goal, move);
                    Assert.Equal(expected, pf.CanReach(start, goal, move));
                    Assert.Equal(expected, pf.FindPath(start, goal, move, new List<TilePoint>()));
                    if (expected) reached++;
                }
            }
        }
        Assert.InRange(reached, 100, 1700);

        static bool Walk(GameMap map, TilePoint start, TilePoint goal, MoveClass move)
        {
            // Målet får vara ett hus, men inte vatten, och inte myr för den som kör.
            if (start != goal && !TerrainRules.IsPassable(map.TerrainAt(goal), move)) return false;
            int home = map.OccupantAt(start);
            bool Open(TilePoint p) => map.Inside(p) && (map.IsWalkable(p, move) || (home != 0 && map.OccupantAt(p) == home));
            var seen = new HashSet<TilePoint> { start };
            var next = new Queue<TilePoint>(seen);
            while (next.TryDequeue(out var p))
            {
                if (p == goal) return true;
                for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    var q = new TilePoint(p.X + dx, p.Y + dy);
                    if (!map.Inside(q) || !(Open(q) || q == goal)) continue;
                    // Snett bara mellan öppna hörn, utom för den som tar sig ut ur huset hen står i till öppen mark.
                    bool squeeze = home != 0 && map.OccupantAt(p) == home && TerrainRules.IsPassable(map.TerrainAt(p), move) && map.IsWalkable(q, move);
                    if (dx != 0 && dy != 0 && !squeeze && !(Open(new TilePoint(p.X + dx, p.Y)) && Open(new TilePoint(p.X, p.Y + dy)))) continue;
                    if (seen.Add(q)) next.Enqueue(q);
                }
            }
            return false;
        }
    }

    [Fact]
    public void LongSearchOnAFullSizeMapIsFast()
    {
        // 128×128 är den största kartan. En sökväg tvärs över med en lång mur ska gå på några millisekunder.
        var map = new GameMap(128, 128);
        for (int y = 0; y < 120; y++) map.SetTerrain(new TilePoint(64, y), Terrain.Water);
        var pf = new Pathfinder(map);
        var path = new List<TilePoint>();
        pf.FindPath(new TilePoint(0, 0), new TilePoint(127, 0), MoveClass.Foot, path); // uppvärmning
        // Den snabbaste av fem omgångar räknas, så att testet mäter koden och inte hur upptagen datorn är.
        double best = double.MaxValue;
        for (int round = 0; round < 5; round++)
        {
            var sw = Stopwatch.StartNew();
            for (int i = 0; i < 20; i++)
                Assert.True(pf.FindPath(new TilePoint(0, 0), new TilePoint(127, 0), MoveClass.Foot, path));
            best = Math.Min(best, sw.Elapsed.TotalMilliseconds / 20);
        }
        Assert.True(best < 20, $"{best:F1} ms per sökning");
    }

    private static int Dijkstra(GameMap map, TilePoint start, TilePoint goal)
    {
        var dist = new int[map.TileCount];
        Array.Fill(dist, int.MaxValue);
        var queue = new PriorityQueue<TilePoint, int>();
        dist[map.Index(start)] = 0;
        queue.Enqueue(start, 0);
        while (queue.TryDequeue(out var p, out int d))
        {
            if (d > dist[map.Index(p)]) continue;
            if (p == goal) return d;
            for (int dy = -1; dy <= 1; dy++)
            for (int dx = -1; dx <= 1; dx++)
            {
                if (dx == 0 && dy == 0) continue;
                var n = new TilePoint(p.X + dx, p.Y + dy);
                if (!map.Inside(n) || !map.IsWalkable(n, MoveClass.Foot) && n != goal) continue;
                if (dx != 0 && dy != 0 &&
                    (!map.IsWalkable(new TilePoint(p.X + dx, p.Y), MoveClass.Foot) ||
                     !map.IsWalkable(new TilePoint(p.X, p.Y + dy), MoveClass.Foot))) continue;
                int step = (dx != 0 && dy != 0 ? Pathfinder.Diagonal : Pathfinder.Straight) * map.StepCost(n, MoveClass.Foot);
                int nd = d + step;
                if (nd < dist[map.Index(n)])
                {
                    dist[map.Index(n)] = nd;
                    queue.Enqueue(n, nd);
                }
            }
        }
        return -1;
    }
}
