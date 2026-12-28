using System.Collections.Concurrent;
using System.Diagnostics;
using System.Globalization;
using System.Numerics;
using System.Text.RegularExpressions;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Events;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.People;
using Hallonkriget.Sim.Places;
using Hallonkriget.Sim.Replay;

/// <summary>
/// Hur lång tid det ska ta att ta ett hus (F55, docs/forslag/att-ta-hus.md), mätt dator mot dator. En regel skrivs som sekunderna för ett
/// vanligt hus, ett förråd och ägaren som tar tillbaka sitt: 60/120/20. Utelämnas de sista tas förrådet lika fort som huset, och ägaren
/// behåller sin tid i data/units.json.
///
///   dotnet run --project sim.cli -c Release -- tahus [karta|tva|alla] [matcher] [svårighet] [svårighet 2] [--regler=20/20,60/120] [--med-platser] [--sikt=ser] [--fro=0] [--csv=fil]
///   dotnet run --project sim.cli -c Release -- tahus rapport a.csv b.csv         samma tabell ur filer från flera körningar
///   dotnet run --project sim.cli -c Release -- nyborjare 200 normal --hus=20/20  den låtsade nybörjaren med andra tider (--utan-arme: den som aldrig rustar)
///   dotnet run --project sim.cli -c Release -- uppdrag --hus=20/20               kampanjens uppdrag (också dator och startplatser)
///
/// Varje match spelas en gång fram till det första försöket att ta ett hus. Därifrån spelas den en gång per regel ur samma ögonblicksbild,
/// så att reglerna jämförs på precis samma matcher. "tva" är de fyra kartorna för två. Den första regeln är den de andra jämförs med.
/// Förslagets siffror mättes med en äldre version av verktyget, som också kunde slå sönder hus (commit a1eb13b).
/// </summary>
public static class Taking
{
    private const int Second = GameState.TicksPerSecond, Minute = 60 * Second;

    /// <summary>units.json med regelns tider.</summary>
    internal static string UnitsWith(string units, string rule)
    {
        var m = Regex.Match(rule, @"^(\d+)(?:/(\d+))?(?:/(\d+))?$");
        if (!m.Success) throw new ArgumentException($"Tiderna {rule} går inte att läsa. Skriv som 60/120 eller 60/120/20");
        string Set(string json, string name, string seconds) => Regex.Replace(json, $"\"{name}\": \\d+", $"\"{name}\": {seconds}");
        units = Set(Set(units, "capture_seconds", m.Groups[1].Value), "capture_store_seconds", m.Groups[m.Groups[2].Success ? 2 : 1].Value);
        return m.Groups[3].Success ? Set(units, "retake_seconds", m.Groups[3].Value) : units;
    }

    /// <summary>
    /// En match med en regel. Tider i tick, -1 när det aldrig hände. Weaker är den som hade minst armé av de två när någon först ställde sig
    /// vid en dörr, och Wounded den som ägde huset: det ögonblicket är detsamma med alla regler, och därför går det att jämföra dem.
    /// </summary>
    private sealed record Row(string Rule, string Map, string Levels, int Seed, int Farms, int Winner, Faction Faction, bool Strong, int Ticks, bool AtThicket,
        int FirstTaken, int FirstVictim, string FirstKind, int FirstArmy, int FirstFoes, int Started, int Taken, int Retaken, int TakenBarracks, int RetakenBarracks,
        int TakenStores, int Weaker, int Wounded);

    public static int Run(string[] args, string dataDir)
    {
        var words = args.Where(a => !a.StartsWith("--")).ToArray();
        if (words.FirstOrDefault() == "rapport")
        {
            Report(words[1..].SelectMany(File.ReadLines).Select(FromCsv).ToList());
            return 0;
        }
        string Read(string name) => File.ReadAllText(Path.Combine(dataDir, name));
        var data = Tournament.DataWith(args, dataDir);
        MapDef Map(string id) => MapDef.Parse(Read(Path.Combine("maps", id + ".json")));
        string which = words.Length > 0 ? words[0] : "tva";
        int matches = words.Length > 1 ? int.Parse(words[1]) : 200;
        var first = words.Length > 2 ? Tournament.ParseDifficulty(words[2]) : Difficulty.Normal;
        var second = words.Length > 3 ? Tournament.ParseDifficulty(words[3]) : first;
        int seed = int.Parse(Tournament.Option(args, "fro") ?? "0");
        var rules = (Tournament.Option(args, "regler") ?? "20/20,60/60,60/90,60/120").Split(',').Select(x => (Text: x, Data: GameData.FromFiles(name => name == "units.json" ? UnitsWith(Read(name), x) : Read(name)))).ToArray();
        var sight = Tournament.Sight(args);
        var places = Tournament.Places(args);
        var two = new[] { "grannarna", "slatten", "skogstjarnen", "myrbacken" };
        var maps = which switch { "alla" => two.Append("hallonbacken"), "tva" => two, _ => which.Split(',') };
        var all = new List<Row>();
        foreach (var id in maps)
        {
            var sw = Stopwatch.StartNew();
            var map = Map(id);
            var rows = new ConcurrentBag<Row>();
            Parallel.ForEach(Partitioner.Create(Enumerable.Range(seed, matches), EnumerablePartitionerOptions.NoBuffering), new ParallelOptions { MaxDegreeOfParallelism = Environment.ProcessorCount }, i =>
            {
                foreach (var row in Play(data, map, i, first, second, sight, places, rules)) rows.Add(row);
            });
            all.AddRange(rows.OrderBy(r => r.Seed).ThenBy(r => Array.FindIndex(rules, x => x.Text == r.Rule)));
            Console.Error.WriteLine($"{id}: {matches} matcher med {rules.Length} regler på {sw.Elapsed.TotalSeconds:F0} s");
            if (Tournament.Option(args, "csv") is { } file) File.WriteAllLines(file, all.Select(ToCsv));
        }
        Report(all);
        return 0;
    }

    /// <summary>Alla sätt att välja hälften av gårdarna, så att läger och svårighet hamnar lika ofta på varje plats.</summary>
    private static int[] Halves(int farms) => Enumerable.Range(0, 1 << farms).Where(m => BitOperations.PopCount((uint)m) == farms / 2).ToArray();

    private static GameState New(GameData data, MapDef map, int seed, Difficulty first, Difficulty second, SightRule sight, PlaceRule places, out bool[] strong)
    {
        int farms = map.Starts.Length;
        var halves = Halves(farms);
        int camps = halves[seed % halves.Length], levels = halves[seed / halves.Length % halves.Length];
        strong = Enumerable.Range(0, farms).Select(i => (levels >> i & 1) == 0).ToArray();
        var picked = strong;
        return GameState.NewMatch(MatchSetup.OnMap((ulong)(1958_07_14 + seed), map, data,
            Enumerable.Range(0, farms).Select(i => new PlayerSetup((camps >> i & 1) == 0 ? Faction.Torpet : Faction.Storgarden, true, null, picked[i] ? first : second)).ToArray()) with { Sight = sight, Places = places });
    }

    private const int MostMinutes = 150;

    private static IEnumerable<Row> Play(GameData data, MapDef map, int seed, Difficulty first, Difficulty second, SightRule sight, PlaceRule places, (string Text, GameData Data)[] rules)
    {
        var s = New(data, map, seed, first, second, sight, places, out var strong);
        string levels = first == second ? Tournament.Name(first) : $"{Tournament.Name(first)}-{Tournament.Name(second)}";
        byte[]? picture = null;
        int weaker = -1, wounded = -1;
        while (s.Winner < 0 && s.TickCount < MostMinutes * Minute)
        {
            // Bilden tas före sekunden då det första försöket börjar, och den vet man först efteråt.
            byte[]? before = s.TickCount % (30 * Second) == 0 && s.People.Any(p => p.Role == PersonRole.Soldier) ? Snapshot.Write(s, data) : null;
            if (before is not null) picture = before;
            s.Tick(Array.Empty<Command>());
            if (s.Events.FirstOrDefault(e => e.Kind == GameEventKind.CaptureStarted) is not { Kind: GameEventKind.CaptureStarted } attempt) continue;
            wounded = s.Buildings[attempt.Building].Owner;
            int ours = s.ArmySize((byte)wounded), theirs = s.ArmySize(attempt.Player);
            if (ours != theirs) weaker = ours < theirs ? wounded : attempt.Player;
            break;
        }
        foreach (var rule in rules)
        {
            // Avgjord vid snåret utan att någon försökte ta ett hus: likadan med alla regler.
            var again = s.Winner >= 0 || s.TickCount >= MostMinutes * Minute || picture is null ? s : Snapshot.Read<GameState>(picture, rule.Data);
            yield return Finish(again, rule.Text, map.Id, levels, seed, strong) with { Weaker = weaker, Wounded = wounded };
        }
    }

    private static Row Finish(GameState s, string rule, string map, string levels, int seed, bool[] strong)
    {
        int firstTaken = -1, victim = -1, army = 0, foes = 0, started = 0, taken = 0, back = 0, barracks = 0, barracksBack = 0, stores = 0;
        string kind = "-";
        while (s.Winner < 0 && s.TickCount < MostMinutes * Minute)
        {
            s.Tick(Array.Empty<Command>());
            void First(Building b, int by)
            {
                if (firstTaken >= 0) return;
                (firstTaken, victim, kind) = (s.TickCount, b.Owner, b.Def.Barracks ? "loge" : b.Def.IsStorage ? "förråd" : "hus");
                (army, foes) = (s.ArmySize(b.Owner), s.ArmySize((byte)by));
            }
            foreach (var e in s.Events)
            {
                if (e.Kind == GameEventKind.CaptureStarted) started++;
                if (e.Kind is not (GameEventKind.Taken or GameEventKind.Retaken)) continue;
                var b = s.Buildings[e.Building];
                if (e.Kind == GameEventKind.Retaken)
                {
                    back++;
                    if (b.Def.Barracks) barracksBack++;
                    continue;
                }
                taken++;
                if (b.Def.Barracks) barracks++;
                if (b.Def.IsStorage) stores++;
                First(b, e.Player);
            }
        }
        return new Row(rule, map, levels, seed, s.Players.Count, s.Winner, s.Winner < 0 ? Faction.Torpet : s.Players[s.Winner].Faction, s.Winner >= 0 && strong[s.Winner], s.TickCount, s.WonAtThicket,
            firstTaken, victim, kind, army, foes, started, taken, back, barracks, barracksBack, stores, -1, -1);
    }

    // ---- Tabellen ----

    private static string ToCsv(Row r) => string.Join(';', typeof(Row).GetProperties().Where(p => p.Name != "EqualityContract").Select(p => Convert.ToString(p.GetValue(r), CultureInfo.InvariantCulture)));

    private static Row FromCsv(string line)
    {
        var words = line.Split(';');
        var made = typeof(Row).GetConstructors().First(c => c.GetParameters().Length == words.Length);
        return (Row)made.Invoke(made.GetParameters().Select((p, i) => p.ParameterType.IsEnum ? Enum.Parse(p.ParameterType, words[i]) : Convert.ChangeType(words[i], p.ParameterType, CultureInfo.InvariantCulture)).ToArray());
    }

    private static string One(double n) => n.ToString("0.0", CultureInfo.InvariantCulture);

    /// <summary>Andelen i procent.</summary>
    private static string Share(int n, int of) => of == 0 ? "-" : One(100.0 * n / of);

    private static void Report(List<Row> all)
    {
        var maps = all.Select(r => r.Map).Distinct().ToList();
        foreach (var level in all.GroupBy(r => r.Levels))
        {
            foreach (var id in maps) Table($"{id}, {level.Key}", level.Where(r => r.Map == id).ToList());
            if (maps.Count(m => level.Any(r => r.Map == m && r.Farms == 2)) > 1) Table($"Alla kartor för två tillsammans, {level.Key}", level.Where(r => r.Farms == 2).ToList());
        }
    }

    /// <summary>
    /// Till slut: minuter från det första tagna huset till matchens slut. Vänder: så ofta den som blev av med det huset vann. Svagare och
    /// anfall.: så ofta den som hade minst armé, och den som ägde huset, vann räknat från det första försöket. Tillb. och logen: andelen
    /// tagna hus, och tagna logar, som ägaren tog tillbaka. Försök, tagna och förråd är antal per match.
    /// </summary>
    private static void Table(string title, List<Row> rows)
    {
        if (rows.Count == 0) return;
        var rules = rows.GroupBy(r => r.Rule).ToList();
        int n = rules[0].Count(), farms = rows[0].Farms;
        Console.WriteLine();
        Console.WriteLine($"{title}: {n} matcher per regel, ±{One(98 / Math.Sqrt(n))} procentenheter på en andel och för två regler mot varandra högst ±{One(138.6 / Math.Sqrt(n))}");
        Console.WriteLine($"{"regel",-10} {"snåret",6} {"längd",6} {">90",4} {"oavgj",5} {"Torpet",6} {(farms == 2 ? "väster" : "platserna"),-6} {(rows[0].Levels.Contains('-') ? "stark" : ""),5} {"första",6} {"till slut",9} {"vänder",6} {"svagare",7} {"anfall.",7} {"försök",6} {"tagna",6} {"tillb.",6} {"logen",6} {"förråd",6}");
        var today = rules[0].ToDictionary(r => (r.Map, r.Seed));
        foreach (var g in rules)
        {
            var list = g.ToList();
            var decided = list.Where(r => r.Winner >= 0).ToList();
            var hit = list.Where(r => r.FirstTaken >= 0).ToList();
            var ended = hit.Where(r => r.Winner >= 0).ToList();
            string Seats() => farms == 2 ? Share(decided.Count(r => r.Winner == 0), n) : string.Join("/", Enumerable.Range(0, farms).Select(i => (100 * decided.Count(r => r.Winner == i) / n).ToString()));
            int taken = list.Sum(r => r.Taken), barracks = list.Sum(r => r.TakenBarracks);
            string changed = g.Key == rules[0].Key ? "" : $"  annan vinnare än med {rules[0].Key}: {Share(list.Count(r => today[(r.Map, r.Seed)].Winner != r.Winner), n)}";
            Console.WriteLine($"{g.Key,-10} {Share(list.Count(r => r.AtThicket), n),6} {One(decided.Average(r => (double)r.Ticks) / Minute),6} {Share(list.Count(r => r.Ticks > 90 * Minute), n),4} {Share(n - decided.Count, n),5} {Share(decided.Count(r => r.Faction == Faction.Torpet), n),6} {Seats(),-6} " +
                $"{(rows[0].Levels.Contains('-') ? Share(decided.Count(r => r.Strong), n) : ""),5} {(hit.Count == 0 ? "-" : One(hit.Average(r => (double)r.FirstTaken) / Minute)),6} {(ended.Count == 0 ? "-" : One(ended.Average(r => (double)(r.Ticks - r.FirstTaken)) / Minute)),9} " +
                $"{Share(ended.Count(r => r.Winner == r.FirstVictim), ended.Count),6} {Share(decided.Count(r => r.Weaker >= 0 && r.Winner == r.Weaker), decided.Count(r => r.Weaker >= 0)),7} {Share(decided.Count(r => r.Wounded >= 0 && r.Winner == r.Wounded), decided.Count(r => r.Wounded >= 0)),7} {One(list.Average(r => r.Started)),6} {One((double)taken / n),6} {Share(list.Sum(r => r.Retaken), taken),6} {Share(list.Sum(r => r.RetakenBarracks), barracks),6} " +
                $"{One(list.Average(r => r.TakenStores)),6}{changed}");
        }
    }
}
