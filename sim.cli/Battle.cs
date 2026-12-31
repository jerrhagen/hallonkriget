using System.Collections.Concurrent;
using System.Numerics;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.Military;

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
///   … --varannan               varannan armé är Torpets och varannan Storgårdens, som i menyn, i stället för alla sätt att dela platserna
///   … --nyborjare=alla|en|star en låtsad nybörjare mot en dator: skickar hela armén på en gång efter en minut, en grupp i taget, eller står
///                              och väntar. Sedan får en grupp som inget gör den närmaste fienden, en grupp var femte sekund (--hand=20: var tjugonde)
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
        if (Tournament.Option(args, "nyborjare") is { } how) return Newcomers(data, map, matches, level, how, int.Parse(Tournament.Option(args, "hand") ?? "5"), seedFrom);
        int armies = map.Starts.Length;
        bool show = args.Contains("--visa");
        // Alla sätt att dela platserna lika mellan lägren.
        var lineups = Enumerable.Range(0, 1 << armies).Where(m => BitOperations.PopCount((uint)m) == armies / 2).ToList();
        if (args.Contains("--varannan")) lineups = lineups.Where(m => Enumerable.Range(1, armies - 1).All(k => (m >> k & 1) != (m >> k - 1 & 1))).ToList();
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
        Console.WriteLine($"  {Lengths(results.Select(r => (r.FirstStrike, r.Ticks)))} Oavgjort efter en timme: {results.Count(r => r.Winner < 0)}.");
        return 0;
    }

    /// <summary>Hur ofta vinner den som inte kan annat än att klicka på närmaste fiende?</summary>
    private static int Newcomers(GameData data, MapDef map, int matches, Difficulty level, string how, int hand, int seedFrom)
    {
        if (how is not ("alla" or "en" or "star")) throw new ArgumentException("--nyborjare=alla, en eller star");
        var results = new (bool Won, Faction Camp, int FirstStrike, int Ticks, int Left)[matches];
        Parallel.For(0, matches, i =>
        {
            // Läger och plats turas om.
            byte me = (byte)(i / 2 % 2);
            var players = Enumerable.Range(0, 2).Select(k => new PlayerSetup((Faction)((k + i) % 2), k != me, null, level)).ToArray();
            var s = GameState.NewMatch(MatchSetup.OnMap((ulong)(seedFrom + i) + 1958_07_14, map, data, players));
            int strike = -1;
            while (s.Winner < 0 && s.TickCount < 60 * 600)
            {
                s.Tick(Clicks(s, me, how, hand, strike >= 0));
                if (strike < 0 && s.People.Any(p => p.CombatTicks > 0)) strike = s.TickCount;
            }
            results[i] = (s.Winner == me, players[me].Faction, strike, s.TickCount, s.FightersLeft(me));
        });
        Console.WriteLine($"{map.Id}: en nybörjare ({how}, var {hand}:e sekund) mot en dator på {Tournament.Name(level)}, {matches} slag: vann {Tournament.Percent(results.Count(r => r.Won), matches)}");
        foreach (var camp in new[] { Faction.Torpet, Faction.Storgarden })
            Console.WriteLine($"  som {camp}: {Tournament.Percent(results.Count(r => r.Won && r.Camp == camp), results.Count(r => r.Camp == camp))}");
        Console.WriteLine($"  {Lengths(results.Select(r => (r.FirstStrike, r.Ticks)))} Kvar när det gick bra: {results.Where(r => r.Won).Select(r => r.Left).DefaultIfEmpty().Average():F0}.");
        return 0;
    }

    private static Command[] Clicks(GameState s, byte me, string how, int hand, bool fighting)
    {
        const int Start = 60 * GameState.TicksPerSecond;
        if (s.TickCount < Start || (s.TickCount - Start) % (hand * GameState.TicksPerSecond) != 0 || (how == "star" && !fighting)) return Array.Empty<Command>();
        var idle = s.Groups.Where(g => g.Owner == me && !g.IsEmpty && g.Order == GroupOrder.Idle && !g.Members.Any(m => s.People.Any(p => p.Id == m && p.CombatTicks > 0)));
        return idle.Take(how == "alla" && s.TickCount == Start ? int.MaxValue : 1).Select(g => (g, foe: Nearest(s, g))).Where(x => x.foe >= 0)
            .Select(x => new Command(s.TickCount, me, CommandType.AttackGroup, x.g.Id, x.foe)).ToArray();
    }

    private static int Nearest(GameState s, Group g)
    {
        int best = -1, nearest = int.MaxValue;
        var from = s.GroupCenter(g);
        foreach (var p in s.People)
        {
            if (p.Group < 0 || p.Mood <= 0 || !s.AreEnemies(p.Owner, g.Owner) || Math.Max(Math.Abs(p.Tile.X - from.X), Math.Abs(p.Tile.Y - from.Y)) is var d && d >= nearest) continue;
            (nearest, best) = (d, p.Group);
        }
        return best;
    }

    /// <summary>Hur länge arméerna står och går, hur länge de slåss, från första slaget till sista man, och hur länge allt tar.</summary>
    internal static string Lengths(IEnumerable<(int FirstStrike, int Ticks)> battles)
    {
        var all = battles.Where(b => b.FirstStrike >= 0).ToList();
        if (all.Count == 0) return "Ingen har slagits.";
        string Span(Func<(int FirstStrike, int Ticks), int> ticks) => all.Select(ticks).Order().ToList() is var t ? $"{t.Average() / 600:F1} minuter i snitt ({t[0] / 600.0:F1}–{t[^1] / 600.0:F1})" : "";
        return $"Första slaget efter {Span(b => b.FirstStrike)}, striden varar {Span(b => b.Ticks - b.FirstStrike)}, hela matchen {Span(b => b.Ticks)}.";
    }

    /// <summary>Hur många armén har kvar, var de står i snitt, och hur många av dem som slåss.</summary>
    private static string Line(GameState s, int player)
    {
        var men = s.People.Where(p => p.Owner == player && p.Mood > 0).ToList();
        return men.Count == 0 ? $"{player + 1}: ute          " : $"{player + 1}: {men.Count,3} ({men.Average(p => p.Tile.X),3:F0},{men.Average(p => p.Tile.Y),3:F0}) {men.Count(p => p.CombatTicks > 0),2}";
    }
}
