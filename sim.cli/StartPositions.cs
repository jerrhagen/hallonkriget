using System.Diagnostics;
using System.Globalization;
using System.Numerics;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Map;

/// <summary>
/// Är kartan rättvis? Datorspelare mot datorspelare på alla startplatser, med lägren lika ofta på varje plats:
/// vinstandel per startplats och per läger. Fungerar för två till fyra gårdar.
///
///   dotnet run --project sim.cli -c Release -- startplatser [karta|alla] [matcher] [svårighet] [--minuter=120] [--fro=0]
///   dotnet run --project sim.cli -c Release -- startplatser slatten 400
/// </summary>
public static class StartPositions
{
    private sealed record Result(int Winner, int Minutes, Faction[] Factions);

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
        if (maps.Count == 0)
        {
            Console.Error.WriteLine($"Det finns ingen karta med minst två startplatser som heter {mapId}");
            return 1;
        }
        foreach (var map in maps) Measure(data, map, matches, level, maxMinutes, seedFrom, args.Contains("--snabb") ? MatchStart.Quick : MatchStart.Normal);
        return 0;
    }

    private static void Measure(GameData data, MapDef map, int matches, Difficulty level, int maxMinutes, int seedFrom, MatchStart start)
    {
        var line = Lineups(map.Starts.Length);
        // Bara hela varv, annars är lägren inte lika ofta på varje plats.
        matches = (matches + line.Count - 1) / line.Count * line.Count;
        var results = new Result[matches];
        var sw = Stopwatch.StartNew();
        Parallel.For(0, matches, i => results[i] = Play(data, map, seedFrom + i, line[i % line.Count], level, maxMinutes, start));

        int farms = map.Starts.Length;
        Console.WriteLine($"{map.Id}: {matches} matcher, {farms} gårdar, {Tournament.Name(level)}, högst {maxMinutes} minuter ({sw.Elapsed.TotalSeconds:F0} s)");
        for (int i = 0; i < farms; i++)
        {
            string As(Faction f)
            {
                var those = results.Where(r => r.Factions[i] == f).ToList();
                return Percent(those.Count(r => r.Winner == i), those.Count);
            }
            Console.WriteLine($"  Startplats {i + 1} ({map.Starts[i].X},{map.Starts[i].Y}): {Percent(results.Count(r => r.Winner == i), matches)}" +
                $"  (som Torpet {As(Faction.Torpet)}, som Storgården {As(Faction.Storgarden)})");
        }
        int Wins(Faction f) => results.Count(r => r.Winner >= 0 && r.Factions[r.Winner] == f);
        Console.WriteLine($"  Torpet {Percent(Wins(Faction.Torpet), matches)}, Storgården {Percent(Wins(Faction.Storgarden), matches)}, oavgjort {Percent(results.Count(r => r.Winner < 0), matches)}." +
            $" Slumpen ensam ger en startplats ±{(196 * Math.Sqrt((farms - 1.0) / (farms * farms) / matches)).ToString("0.#", CultureInfo.InvariantCulture)} procentenheter.");
        var lengths = results.Where(r => r.Winner >= 0).Select(r => r.Minutes).OrderBy(m => m).ToList();
        if (lengths.Count > 0) Console.WriteLine($"  Matchlängd: snitt {lengths.Average():F0} minuter ({lengths[0]}–{lengths[^1]}), inom 45–75 minuter {Percent(lengths.Count(m => m is >= 45 and <= 75), matches)}.");
    }

    /// <summary>Alla sätt att dela platserna lika mellan lägren: två för två gårdar, sex för fyra. Med tre får ett läger en extra.</summary>
    private static List<Faction[]> Lineups(int farms)
    {
        var all = Enumerable.Range(0, 1 << farms).Where(m => BitOperations.PopCount((uint)m) is var n && (n == farms / 2 || n == farms - farms / 2));
        return all.Select(m => Enumerable.Range(0, farms).Select(i => (m >> i & 1) == 0 ? Faction.Storgarden : Faction.Torpet).ToArray()).ToList();
    }

    private static Result Play(GameData data, MapDef map, int seed, Faction[] factions, Difficulty level, int maxMinutes, MatchStart start)
    {
        var state = GameState.NewMatch(MatchSetup.OnMap((ulong)(1958_07_14 + seed), map, data, factions.Select(f => new PlayerSetup(f, true, null, level)).ToArray()) with { Start = start });
        var none = Array.Empty<Command>();
        const int minute = 60 * GameState.TicksPerSecond;
        while (state.Winner < 0 && state.TickCount < maxMinutes * minute) state.Tick(none);
        return new Result(state.Winner, state.TickCount / minute, factions);
    }

    private static string Percent(int n, int of) => Tournament.Percent(n, of);
}
