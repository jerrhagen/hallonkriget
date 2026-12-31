using System.Collections.Concurrent;
using System.Diagnostics;
using System.Globalization;
using System.Numerics;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Map;

/// <summary>
/// Är kartan rättvis? Datorspelare mot datorspelare på alla startplatser, med lägren lika ofta på varje plats:
/// vinstandel per startplats och per läger. Fungerar för två till fyra gårdar.
///
///   dotnet run --project sim.cli -c Release -- startplatser [karta|alla] [matcher] [svårighet] [--minuter=120] [--fro=0]
///   dotnet run --project sim.cli -c Release -- startplatser slatten 400
///   … --forlopp                     hur matcherna går: anfall, utslagningar, förluster och arméer (Course.cs)
///   … --marscher                    bara hur långt det är mellan platserna och till snåret, utan matcher
///   … --uppstallning=TTSS,TSTS      bara de uppställningarna, T för Torpet och S för Storgården i startplatsernas ordning
///   … --platser=1,3                 bara de startplatserna, som en karta för två
///   … 1 --uppstallning=TTSS --visa=5 en enda match, var femte minut från minut 40 (10s: var tionde sekund)
///   … --csv=fil                     en rad per gård och match
///   slagfaltet 400                  en karta med arméer: slaget till sista man (sim/Battlefield)
///   … --karta                       bara kartan som text, med det som står när matchen börjar (--snabb för en snabbstart)
///   … --bara-bodarna                utan snåret som ett andra sätt att vinna
///   … --med-platser                 med platserna som Algot och Holger slåss om (sim/Places)
/// </summary>
public static class StartPositions
{
    public static int Run(string[] args, string dataDir)
    {
        var positional = args.Where(a => !a.StartsWith("--")).ToArray();
        string mapId = positional.Length > 0 ? positional[0] : "alla";
        int matches = positional.Length > 1 ? int.Parse(positional[1]) : 200;
        var level = positional.Length > 2 ? Tournament.ParseDifficulty(positional[2]) : Difficulty.Normal;
        int maxMinutes = int.Parse(Tournament.Option(args, "minuter") ?? "120");
        int seedFrom = int.Parse(Tournament.Option(args, "fro") ?? "0");

        var data = GameData.FromFiles(name => File.ReadAllText(Path.Combine(dataDir, name)));
        var maps = Directory.GetFiles(Path.Combine(dataDir, "maps"), "*.json").OrderBy(f => f, StringComparer.Ordinal)
            .Where(f => mapId == "alla" || Path.GetFileNameWithoutExtension(f) == mapId)
            .Select(f => MapDef.Parse(File.ReadAllText(f))).Where(m => m.Starts.Length >= 2).ToList();
        // Bara några av platserna: då syns om avståndet gör det, eller de andra gårdarna. Gränserna följer platserna, så de tas bort.
        if (Tournament.Option(args, "platser") is { } places)
            maps = maps.Select(m => m with { Starts = places.Split(',').Select(p => m.Starts[int.Parse(p) - 1]).ToArray(), Territories = Array.Empty<TerrainArea>() }).ToList();
        if (maps.Count == 0)
        {
            Console.Error.WriteLine($"Det finns ingen karta med minst två startplatser som heter {mapId}");
            return 1;
        }
        if (args.Contains("--karta"))
        {
            foreach (var map in maps)
                Missions.Draw(GameState.NewMatch(MatchSetup.OnMap(1, map, data, map.Starts.Select((_, i) => new PlayerSetup((Faction)(i % 2), true)).ToArray())
                    with { Start = args.Contains("--snabb") ? MatchStart.Quick : MatchStart.Normal }));
            return 0;
        }
        if (args.Contains("--marscher"))
        {
            foreach (var map in maps) Console.WriteLine($"{map.Id}: " + Marches(data, map));
            return 0;
        }
        foreach (var map in maps) Measure(data, map, matches, level, maxMinutes, seedFrom, args);
        return 0;
    }

    private static void Measure(GameData data, MapDef map, int matches, Difficulty level, int maxMinutes, int seedFrom, string[] args)
    {
        var line = Tournament.Option(args, "uppstallning") is { } wanted ? wanted.Split(',').Select(w => Lineup(w, map)).ToList() : Lineups(map.Starts.Length);
        // Bara hela varv, annars är lägren inte lika ofta på varje plats.
        matches = (matches + line.Count - 1) / line.Count * line.Count;
        var results = new Course.Match[matches];
        var start = args.Contains("--snabb") ? MatchStart.Quick : MatchStart.Normal;
        int showEvery = matches == 1 && Tournament.Option(args, "visa") is { } every ? (every.EndsWith('s') ? int.Parse(every[..^1]) : 60 * int.Parse(every)) : 0;
        var sw = Stopwatch.StartNew();
        // En i taget till varje tråd: matcherna är olika långa.
        Parallel.ForEach(Partitioner.Create(Enumerable.Range(0, matches), EnumerablePartitionerOptions.NoBuffering), i =>
        {
            var own = Stopwatch.StartNew();
            results[i] = Course.Play(data, map, seedFrom + i, line[i % line.Count], level, maxMinutes, start, showEvery, args.Contains("--bara-bodarna") ? VictoryRule.StoresOnly : VictoryRule.ThicketOrStores, Tournament.Places(args));
            if (own.Elapsed.TotalSeconds > 60) Console.Error.WriteLine($"{map.Id}, frö {seedFrom + i}: {own.Elapsed.TotalSeconds:F0} s för {results[i].Ticks / (60 * GameState.TicksPerSecond)} minuter");
        });

        int farms = map.Starts.Length;
        Console.WriteLine($"{map.Id}: {matches} matcher, {farms} gårdar, {Tournament.Name(level)}, högst {maxMinutes} minuter ({sw.Elapsed.TotalSeconds:F0} s)");
        for (int i = 0; i < farms; i++)
        {
            string As(Faction f)
            {
                var those = results.Where(r => r.Farms[i].Faction == f).ToList();
                return Percent(those.Count(r => r.Winner == i), those.Count);
            }
            Console.WriteLine($"  Startplats {i + 1} ({map.Starts[i].X},{map.Starts[i].Y}): {Percent(results.Count(r => r.Winner == i), matches)}" +
                $"  (som Torpet {As(Faction.Torpet)}, som Storgården {As(Faction.Storgarden)})");
        }
        Console.WriteLine("  Marschen mellan platserna, för en räfsa från början: " + Marches(data, map));
        int Wins(Faction f) => results.Count(r => r.Winner >= 0 && r.Farms[r.Winner].Faction == f);
        Console.WriteLine($"  Torpet {Percent(Wins(Faction.Torpet), matches)}, Storgården {Percent(Wins(Faction.Storgarden), matches)}, oavgjort {Percent(results.Count(r => r.Winner < 0), matches)}." +
            $" Slumpen ensam ger en startplats ±{(196 * Math.Sqrt((farms - 1.0) / (farms * farms) / matches)).ToString("0.#", CultureInfo.InvariantCulture)} procentenheter.");
        var lengths = results.Where(r => r.Winner >= 0).Select(r => r.Ticks / (60 * GameState.TicksPerSecond)).OrderBy(m => m).ToList();
        if (lengths.Count > 0) Console.WriteLine($"  Matchlängd: snitt {lengths.Average():F0} minuter ({lengths[0]}–{lengths[^1]}), inom 45–75 minuter {Percent(lengths.Count(m => m is >= 45 and <= 75), matches)}.");
        Console.WriteLine($"  Avgjorda vid snåret: {Percent(results.Count(r => r.AtThicket), matches)}.");
        if (args.Contains("--forlopp")) Course.Report(data, map, results, maxMinutes);
        if (Tournament.Option(args, "csv") is { } file) Course.WriteCsv(file, results);
    }

    /// <summary>Hur lång tid det tar att gå från stuga till stuga i en räfsas takt, innan någon har byggt något.</summary>
    private static string Marches(GameData data, MapDef map)
    {
        var s = GameState.NewMatch(MatchSetup.OnMap(1, map, data, map.Starts.Select(_ => new PlayerSetup(Faction.Torpet, true)).ToArray()));
        var paths = new Pathfinder(s.Map);
        var way = new List<TilePoint>();
        var list = new List<string>();
        // Från gårdens dörr, eller på ett slagfält från kanten där armén kom in.
        var from = map.Starts.Select((at, i) => map.IsBattlefield ? at : s.Buildings[i].Entrance).ToArray();
        for (int a = 0; a < map.Starts.Length; a++)
        for (int b = a + 1; b < map.Starts.Length; b++)
            list.Add(paths.FindPath(from[a], from[b], MoveClass.Foot, way)
                ? $"{a + 1}–{b + 1} {paths.LastCost * 10 / data.Unit("rafsbrigaden").Speed / GameState.TicksPerSecond} s ({way.Count} rutor)" : $"{a + 1}–{b + 1} ingen väg");
        string all = string.Join(", ", list) + ".";
        if (s.Thicket is not { } t) return all;
        // Till mitten av snåret, dit vakten går, och till den närmaste hallonrutan, dit plockaren går.
        var middle = new TilePoint((t.X0 + t.X1) / 2, (t.Y0 + t.Y1) / 2);
        string Seconds(int cost) => $"{cost * 10 / data.Unit("rafsbrigaden").Speed / GameState.TicksPerSecond}";
        var there = new List<string>();
        for (int a = 0; a < map.Starts.Length; a++)
        {
            int nearest = int.MaxValue;
            for (int y = t.Y0; y <= t.Y1; y++)
            for (int x = t.X0; x <= t.X1; x++)
                if (s.Map.TerrainAt(new TilePoint(x, y)) == Terrain.RaspberryThicket && paths.FindPath(s.Buildings[a].Entrance, new TilePoint(x, y), MoveClass.Foot, way)) nearest = Math.Min(nearest, paths.LastCost);
            there.Add(paths.FindPath(s.Buildings[a].Entrance, middle, MoveClass.Foot, way) ? $"{a + 1} {Seconds(paths.LastCost)} s ({way.Count} rutor, närmaste hallonen {Seconds(nearest)} s)" : $"{a + 1} ingen väg");
        }
        return all + "\n  Till hallonsnåret: " + string.Join(", ", there) + ".";
    }

    private static Faction[] Lineup(string letters, MapDef map)
    {
        if (letters.Length != map.Starts.Length || letters.Any(c => c is not ('T' or 'S')))
            throw new ArgumentException($"{map.Id} har {map.Starts.Length} startplatser: skriv ett T eller S för var och en, inte {letters}");
        return letters.Select(c => c == 'T' ? Faction.Torpet : Faction.Storgarden).ToArray();
    }

    /// <summary>Alla sätt att dela platserna lika mellan lägren: två för två gårdar, sex för fyra. Med tre får ett läger en extra.</summary>
    private static List<Faction[]> Lineups(int farms)
    {
        var all = Enumerable.Range(0, 1 << farms).Where(m => BitOperations.PopCount((uint)m) is var n && (n == farms / 2 || n == farms - farms / 2));
        return all.Select(m => Enumerable.Range(0, farms).Select(i => (m >> i & 1) == 0 ? Faction.Storgarden : Faction.Torpet).ToArray()).ToList();
    }

    private static string Percent(int n, int of) => Tournament.Percent(n, of);
}
