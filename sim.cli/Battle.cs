using System.Collections.Concurrent;
using System.Numerics;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Map;

/// <summary>
/// Slagfälten: är arméerna lika starka? Dator mot dator, med lägren lika ofta på varje startplats: vem som vinner, hur länge arméerna står
/// uppställda, hur länge de slåss och vilka som är kvar.
///
///   dotnet run --project sim.cli -c Release -- slaget [karta] [matcher] [svårighet] [--fro=0]
///   dotnet run --project sim.cli -c Release -- slaget slagfaltet 400
///   … --fil=/tmp/prov.json     en kartfil som inte ligger i data/maps, för att prova en annan armé
///   … --visa                   ett enda slag, var tionde sekund
///   … --byt                    spelarna i omvänd ordning: är det platsen eller numret i listan som gör skillnad?
///   … --lag                    fyra gårdar två mot två, i samma lag snett över kartan som i menyn
/// </summary>
public static class Battle
{
    private sealed record Result(int Winner, Faction[] Camps, int FirstStrike, int Ticks, int[] Left);

    public static int Run(string[] args, string dataDir)
    {
        var positional = args.Where(a => !a.StartsWith("--")).ToArray();
        string id = positional.Length > 0 ? positional[0] : "slagfaltet";
        int matches = positional.Length > 1 ? int.Parse(positional[1]) : 200;
        var level = positional.Length > 2 ? Tournament.ParseDifficulty(positional[2]) : Difficulty.Normal;
        int seedFrom = int.Parse(Tournament.Option(args, "fro") ?? "0");
        bool teams = args.Contains("--lag"), swap = args.Contains("--byt");
        var data = GameData.FromFiles(name => File.ReadAllText(Path.Combine(dataDir, name)));
        var map = MapDef.Parse(File.ReadAllText(Tournament.Option(args, "fil") ?? Path.Combine(dataDir, "maps", id + ".json")));
        int armies = map.Starts.Length;
        bool show = args.Contains("--visa");
        // Alla sätt att dela platserna lika mellan lägren.
        var lineups = Enumerable.Range(0, 1 << armies).Where(m => BitOperations.PopCount((uint)m) == armies / 2).ToList();
        matches = show ? 1 : (matches + lineups.Count - 1) / lineups.Count * lineups.Count;
        var results = new Result[matches];
        Parallel.ForEach(Partitioner.Create(Enumerable.Range(0, matches), EnumerablePartitionerOptions.NoBuffering), i =>
        {
            var camps = Enumerable.Range(0, armies).Select(k => (lineups[i % lineups.Count] >> k & 1) == 0 ? Faction.Torpet : Faction.Storgarden).ToArray();
            var players = camps.Select((f, k) => new PlayerSetup(f, true, null, level, teams ? (byte)(1 + k % 2) : (byte)0)).ToArray();
            // Med --byt är spelare 1 den på den sista startplatsen: då syns om det är platsen eller numret som gör skillnad.
            var at = players.Select((p, k) => p with { Start = map.Starts[k] }).ToList();
            if (swap) at.Reverse();
            var s = GameState.NewMatch(new MatchSetup((ulong)(seedFrom + i) + 1958_07_14, map.Width, map.Height, at, data, map));
            int strike = -1;
            while (s.Winner < 0 && s.TickCount < 60 * 600)
            {
                s.Tick(Array.Empty<Command>());
                if (strike < 0 && s.People.Any(p => p.CombatTicks > 0)) strike = s.TickCount;
                if (show && strike >= 0 && s.TickCount % 100 == 0) Console.WriteLine($"  {s.TickCount / 10,4} s  " + string.Join("  ", s.Players.Select(p => Line(s, p.Id))));
            }
            var left = new int[data.Units.Count];
            foreach (var p in s.People)
                if (p.Unit >= 0 && p.Mood > 0) left[p.Unit]++;
            results[i] = new Result(s.Winner >= 0 && swap ? armies - 1 - s.Winner : s.Winner, camps, strike, s.TickCount, left);
        });

        if (show) return 0;
        Console.WriteLine($"{map.Id}: {matches} slag, {armies} arméer{(teams ? " i två lag" : "")}, {Tournament.Name(level)}");
        // Ett lag vinner tillsammans, och Winner är bara den av dem som har det högsta numret.
        if (teams) for (int k = 0; k < 2; k++) Console.WriteLine($"  Startplats {k + 1} och {k + 3}: {Tournament.Percent(results.Count(r => r.Winner >= 0 && r.Winner % 2 == k), matches)}");
        else for (int k = 0; k < armies; k++) Console.WriteLine($"  Startplats {k + 1} ({map.Starts[k].X},{map.Starts[k].Y}): {Tournament.Percent(results.Count(r => r.Winner == k), matches)}");
        foreach (var f in new[] { Faction.Torpet, Faction.Storgarden })
        {
            var won = results.Where(r => r.Winner >= 0 && r.Camps[r.Winner] == f).ToList();
            Console.WriteLine($"  {f} {Tournament.Percent(won.Count, matches)}" + (won.Count == 0 ? "" : ", kvar i snitt: " +
                string.Join(", ", data.Units.Where(u => won.Any(r => r.Left[u.Index] > 0)).Select(u => $"{u.Name} {won.Average(r => r.Left[u.Index]):F1}"))));
        }
        string Span(IEnumerable<int> ticks) => ticks.Order().ToList() is var t ? $"{t.Average() / 600:F1} minuter i snitt ({t[0] / 600.0:F1}–{t[^1] / 600.0:F1})" : "";
        Console.WriteLine($"  Första slaget efter {Span(results.Select(r => r.FirstStrike))}, striden varar {Span(results.Select(r => r.Ticks - r.FirstStrike))}. Oavgjort efter en timme: {results.Count(r => r.Winner < 0)}.");
        return 0;
    }

    /// <summary>Hur många armén har kvar, var de står i snitt, och hur många av dem som slåss.</summary>
    private static string Line(GameState s, int player)
    {
        var men = s.People.Where(p => p.Owner == player && p.Mood > 0).ToList();
        return men.Count == 0 ? $"{player + 1}: ute          " : $"{player + 1}: {men.Count,3} ({men.Average(p => p.Tile.X),3:F0},{men.Average(p => p.Tile.Y),3:F0}) {men.Count(p => p.CombatTicks > 0),2}";
    }
}
