using System.Collections.Concurrent;
using System.Diagnostics;
using System.Globalization;
using System.Numerics;
using System.Reflection;
using System.Text.RegularExpressions;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Events;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.Military;
using Hallonkriget.Sim.People;
using Hallonkriget.Sim.Replay;

/// <summary>
/// En regel för hur ett hus tas, skriven som i 60f120d3t20: 60 sekunder för vanliga hus, 120 för förråden (utan f: lika), tiden delas av dem
/// vid dörren (d, och d3 räknar högst tre), och ägaren tar tillbaka det på 20 hur många som än hjälps åt (utan t: lika lång tid som det tog att ta det, delad på samma
/// sätt). r: vanliga hus, logen inräknad, slås sönder i stället för att tas, och datorn bygger upp dem igen (r50 för halva materialet). R är
/// samma sak, och anfallarens mindre grupper tar sig dessutom an husen de går förbi. v10: den som tar ett hus får högst tio av varorna i det.
/// </summary>
public sealed record TakingRule(string Text, int Seconds, int StoreSeconds, int Hands, int Back, int Rebuild, bool Raids, int Loot)
{
    public bool Smashes => Rebuild > 0;

    public static TakingRule Parse(string text)
    {
        var m = Regex.Match(text, @"^(\d+)(?:f(\d+))?(?:(d)(\d+)?)?(?:t(\d+))?(?:([rR])(\d+)?)?(?:v(\d+))?$");
        if (!m.Success) throw new ArgumentException($"Regeln {text} går inte att läsa. Skriv som 60f120d3t20, 60r eller 40v10");
        int Of(int group, int otherwise) => m.Groups[group].Success ? int.Parse(m.Groups[group].Value) : otherwise;
        int seconds = Of(1, 20);
        return new TakingRule(text, seconds, Of(2, seconds), m.Groups[3].Success ? Of(4, 99) : 1, Of(5, 0), m.Groups[6].Success ? Of(7, 100) : 0, m.Groups[6].Value == "R", Of(8, 0));
    }

    public int For(Building b) => b.Def.IsStorage ? StoreSeconds : Seconds;
}

/// <summary>
/// Lägger en annan regel utanpå matchen, utan att något i simuleringen ändras: efter varje sekund skrivs husets tid vid dörren om, så att
/// simuleringens egna 20 sekunder är slut precis när regelns är det. Att någon försvarar, kyrktiden, djuren och vem som får räknas som
/// ägare är som i spelet.
/// </summary>
public sealed class TakingPace
{
    private const int Second = GameState.TicksPerSecond;

    public readonly TakingRule Rule;
    private readonly GameState _s;
    /// <summary>Sekunder vid dörren (gånger så många som räknas), per hus, och vem de hör till.</summary>
    private readonly List<int> _progress = new();
    private readonly List<byte> _by = new();
    private readonly List<int> _before = new();
    private readonly List<bool> _taken = new();
    private readonly List<int[]?> _stock = new();
    private readonly List<(byte Owner, BuildingDef Def, TilePoint Origin, int Recipe, int Tick)> _toRebuild = new();
    private readonly List<(int Building, int Recipe)> _recipes = new();

    /// <summary>Hus som tagits, slagits sönder och byggts upp igen, och varorna som gick förlorade eller bytte ägare.</summary>
    public int Smashed, SmashedBarracks, Rebuilt, GoodsLost, GoodsWon;
    /// <summary>De som stod vid dörren när husen föll.</summary>
    public readonly List<int> HandsAtEnd = new();

    public TakingPace(TakingRule rule, GameState s) => (Rule, _s) = (rule, s);

    /// <summary>Spelar ett tick med regeln.</summary>
    public void Tick(IReadOnlyList<Command> commands)
    {
        if (_s.TickCount % Second != 0)
        {
            _s.Tick(commands);
            return;
        }
        if (Rule.Smashes && _s.TickCount % (5 * Second) == 0) commands = commands.Concat(Rebuild()).ToArray();
        if (Rule.Raids) commands = commands.Concat(Raid()).ToArray();
        Before();
        _s.Tick(commands);
        After();
    }

    private void Before()
    {
        for (int i = 0; i < _s.Buildings.Count; i++)
        {
            var b = _s.Buildings[i];
            if (_progress.Count == i)
            {
                _progress.Add(0);
                _by.Add(GameMap.NoOwner);
                _before.Add(0);
                _taken.Add(false);
                _stock.Add(null);
            }
            (_before[i], _by[i], _taken[i]) = (b.CaptureTicks, b.CaptureBy, b.IsTaken);
            _stock[i] = b.CaptureTicks > 0 && !b.IsTaken ? Enumerable.Range(0, _s.Data.Goods.Count).Select(g => b.OutputCount(g)).ToArray() : null;
        }
    }

    private void After()
    {
        for (int i = 0; i < _before.Count; i++)
        {
            var b = _s.Buildings[i];
            if (b.IsTaken != _taken[i])
            {
                _progress[i] = 0;
                if (b.IsTaken) Loot(b, _stock[i]);
                continue;
            }
            if (b.CaptureTicks == 0)
            {
                _progress[i] = 0;
                continue;
            }
            if (_before[i] == 0 || (!b.IsTaken && _by[i] != b.CaptureBy)) _progress[i] = 0;
            // Under kyrktiden står klockan.
            else if (b.CaptureTicks == _before[i]) continue;
            bool fixedBack = b.IsTaken && Rule.Back > 0;
            int hands = fixedBack ? 1 : Math.Clamp(AtTheDoor(b), 1, Rule.Hands), need = fixedBack ? Rule.Back : Rule.For(b);
            _progress[i] += hands;
            if (Rule.Smashes && !b.IsTaken && !b.Def.IsStorage && b.Def.Buildable)
            {
                if (_progress[i] >= need) Smash(b);
                else b.CaptureTicks = Math.Clamp(_progress[i] * _s.Data.Combat.CaptureTicks / need, 1, _s.Data.Combat.CaptureTicks - 2 * Second);
                continue;
            }
            bool last = _progress[i] + hands >= need;
            if (last && !b.IsTaken) HandsAtEnd.Add(AtTheDoor(b));
            b.CaptureTicks = last ? _s.Data.Combat.CaptureTicks - Second : Math.Clamp(_progress[i] * _s.Data.Combat.CaptureTicks / need, 1, _s.Data.Combat.CaptureTicks - 2 * Second);
        }
    }

    private static int Apart(TilePoint a, TilePoint b) => Math.Max(Math.Abs(a.X - b.X), Math.Abs(a.Y - b.Y));

    /// <summary>De som tar huset, eller ägarens som tar tillbaka det.</summary>
    private int AtTheDoor(Building b) => _s.People.Count(q => q.Role == PersonRole.Soldier && q.Job == PersonJob.Soldiering && _s.Data.Units[q.Unit].TakesHouses
        && _s.AreEnemies(q.Owner, b.Owner) != b.IsTaken && Apart(q.Tile, b.Entrance) <= (b.IsTaken ? GameState.CaptureRadius : 1));

    private void Loot(Building b, int[]? stock)
    {
        if (stock is null) return;
        int total = stock.Sum(), won = Math.Min(Rule.Loot, total);
        var home = _s.Buildings.FirstOrDefault(h => h.Owner == b.TakenBy && h.Def.IsStorage && h.Stage == BuildingStage.Done && !h.IsTaken);
        if (home is null) won = 0;
        for (int k = 0; k < won; k++)
        {
            int most = Array.IndexOf(stock, stock.Max());
            stock[most]--;
            home!.AddByHand(most);
        }
        GoodsWon += won;
        GoodsLost += total - won;
    }

    // ---- Att slå sönder och bygga upp ----

    private static readonly MethodInfo Leave = Private("SendAway"), Gone = Private("Vanish");
    private static MethodInfo Private(string name) => typeof(GameState).GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic) ?? throw new MissingMethodException(name);

    private void Smash(Building b)
    {
        Smashed++;
        if (b.Def.Barracks) SmashedBarracks++;
        GoodsLost += Enumerable.Range(0, _s.Data.Goods.Count).Sum(g => b.OutputCount(g) + b.InputCount(g));
        _s.Players[b.CaptureBy].BuildingsTaken++;
        Leave.Invoke(_s, new object[] { b });
        Gone.Invoke(_s, new object[] { b });
        b.CaptureTicks = 0;
        b.CaptureBy = GameMap.NoOwner;
        _progress[b.Id] = 0;
        _toRebuild.Add((b.Owner, b.Def, b.Origin, b.SelectedRecipe, _s.TickCount));
    }

    /// <summary>Datorn bygger inte upp något av sig själv. Här gör den det på samma plats, logen först, när ingen fiende är nära och högst tre byggen pågår.</summary>
    private List<Command> Rebuild()
    {
        foreach (var (building, recipe) in _recipes.ToArray())
        {
            if (building >= _s.Buildings.Count) continue;
            var b = _s.Buildings[building];
            if (recipe >= 0) b.SelectRecipe(recipe);
        }
        _recipes.Clear();
        var orders = new List<Command>();
        foreach (var owner in _s.Players.Where(p => !p.Defeated))
        {
            int sites = _s.Buildings.Count(b => b.Owner == owner.Id && b.Stage == BuildingStage.Construction && !b.Def.IsWall);
            foreach (var lost in _toRebuild.Where(l => l.Owner == owner.Id && _s.TickCount - l.Tick >= 30 * Second).OrderBy(l => l.Def.Barracks ? 0 : 1).ThenBy(l => l.Tick).ToArray())
            {
                if (sites >= 3) break;
                if (_s.People.Any(q => q.Role == PersonRole.Soldier && _s.AreEnemies(q.Owner, owner.Id) && q.Job == PersonJob.Soldiering && Apart(q.Tile, lost.Origin) <= 10)) continue;
                if (!_s.CanPlace(owner.Id, lost.Def, lost.Origin)) continue;
                var b = _s.PlaceForTest(owner.Id, lost.Def, lost.Origin);
                foreach (var a in lost.Def.Cost)
                    for (int k = 0; k < a.Count * (100 - Rule.Rebuild) / 100; k++) b.DeliverMaterial(a.Good);
                _recipes.Add((b.Id, lost.Recipe));
                _toRebuild.Remove(lost);
                Rebuilt++;
                sites++;
            }
        }
        return orders;
    }

    /// <summary>Alla grupper utom den största tar det närmaste vanliga huset inom tio rutor, i stället för att gå med till förrådet.</summary>
    private List<Command> Raid()
    {
        var orders = new List<Command>();
        foreach (var player in _s.Players)
        {
            var groups = _s.Groups.Where(g => g.Owner == player.Id && !g.IsEmpty && g.Order == GroupOrder.AttackBuilding && _s.Data.Units[g.Unit].TakesHouses).OrderByDescending(g => g.Members.Count).Skip(1).ToList();
            foreach (var g in groups)
            {
                if (!_s.Buildings[g.Target].Def.IsStorage || g.InBattle) continue;
                var at = _s.GroupMiddle(g);
                var house = _s.Buildings.Where(b => _s.AreEnemies(b.Owner, player.Id) && b.Stage == BuildingStage.Done && !b.IsTaken && b.Def.Buildable && !b.Def.IsWall && !b.Def.IsStorage && b.Def.FixedUnit < 0
                    && Apart(b.Entrance, at) <= 10 && !_s.Groups.Any(o => o.Owner == player.Id && !o.IsEmpty && o.Order == GroupOrder.AttackBuilding && o.Target == b.Id)
                    && !orders.Any(c => c.B == b.Id)).MinBy(b => Apart(b.Entrance, at));
                if (house is not null) orders.Add(new Command(_s.TickCount, player.Id, CommandType.AttackBuilding, g.Id, house.Id));
            }
        }
        return orders;
    }
}

/// <summary>
/// Siffrorna till förslaget om att ta hus (docs/forslag/att-ta-hus.md). Ingenting här finns i spelet: reglerna läggs utanpå matchen
/// (TakingPace), och simuleringen är orörd.
///
///   dotnet run --project sim.cli -c Release -- tahus [karta|tva|alla] [matcher] [svårighet] [svårighet 2] [--regler=20,60d3] [--fro=0] [--csv=fil]
///   dotnet run --project sim.cli -c Release -- tahus rapport a.csv b.csv         samma tabell ur filer från flera körningar
///   dotnet run --project sim.cli -c Release -- tahus prova                       stämmer regeln 20 med spelet, tick för tick?
///   dotnet run --project sim.cli -c Release -- nyborjare 200 normal --regel=60d3 den låtsade nybörjaren med en annan regel (--utan-arme: den som aldrig rustar)
///   dotnet run --project sim.cli -c Release -- uppdrag --regel=60d3              kampanjens uppdrag
///
/// Varje match spelas en gång fram till det första försöket att ta ett hus. Därifrån spelas den en gång per regel ur samma ögonblicksbild,
/// så att reglerna jämförs på precis samma matcher. "tva" är de fyra kartorna för två. Reglernas skrivsätt står vid TakingRule.
/// </summary>
public static class Taking
{
    private const int Second = GameState.TicksPerSecond, Minute = 60 * Second;

    public const string Grid = "20,40,60,90,20f40,40f80,60f120,90f180,20d,40d,60d,90d,20f40d,40f80d,60f120d,90f180d";

    /// <summary>
    /// En match med en regel. Tider i tick, -1 när det aldrig hände. Weaker är den som hade minst armé av de två när någon först ställde sig
    /// vid en dörr, och Wounded den som ägde huset: det ögonblicket är detsamma med alla regler, och därför går det att jämföra dem.
    /// </summary>
    private sealed record Row(string Rule, string Map, string Levels, int Seed, int Farms, int Winner, Faction Faction, bool Strong, int Ticks, bool AtThicket,
        int FirstTaken, int FirstVictim, string FirstKind, int FirstArmy, int FirstFoes, int Started, int Taken, int Retaken, int TakenBarracks, int RetakenBarracks,
        int TakenStores, int Smashed, int Rebuilt, int GoodsLost, int GoodsWon, double Hands, int Weaker, int Wounded);

    public static int Run(string[] args, string dataDir)
    {
        var words = args.Where(a => !a.StartsWith("--")).ToArray();
        if (words.FirstOrDefault() == "rapport")
        {
            Report(words[1..].SelectMany(File.ReadLines).Select(FromCsv).ToList());
            return 0;
        }
        string Read(string name) => File.ReadAllText(Path.Combine(dataDir, name));
        var data = GameData.FromFiles(Read);
        MapDef Map(string id) => MapDef.Parse(Read(Path.Combine("maps", id + ".json")));
        if (words.FirstOrDefault() == "prova") return Check(data, Map("grannarna"));
        string which = words.Length > 0 ? words[0] : "tva";
        int matches = words.Length > 1 ? int.Parse(words[1]) : 200;
        var first = words.Length > 2 ? Tournament.ParseDifficulty(words[2]) : Difficulty.Normal;
        var second = words.Length > 3 ? Tournament.ParseDifficulty(words[3]) : first;
        int seed = int.Parse(Tournament.Option(args, "fro") ?? "0");
        var rules = (Tournament.Option(args, "regler") ?? Grid).Split(',').Select(TakingRule.Parse).ToArray();
        var two = new[] { "grannarna", "slatten", "skogstjarnen", "myrbacken" };
        var maps = which switch { "alla" => two.Append("hallonbacken"), "tva" => two, _ => which.Split(',') };
        var all = new List<Row>();
        foreach (var id in maps)
        {
            var sw = Stopwatch.StartNew();
            var map = Map(id);
            var rows = new ConcurrentBag<Row>();
            Parallel.ForEach(Partitioner.Create(Enumerable.Range(seed, matches), EnumerablePartitionerOptions.NoBuffering), i =>
            {
                foreach (var row in Play(data, map, i, first, second, rules)) rows.Add(row);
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

    private static GameState New(GameData data, MapDef map, int seed, Difficulty first, Difficulty second, out bool[] strong)
    {
        int farms = map.Starts.Length;
        var halves = Halves(farms);
        int camps = halves[seed % halves.Length], levels = halves[seed / halves.Length % halves.Length];
        strong = Enumerable.Range(0, farms).Select(i => (levels >> i & 1) == 0).ToArray();
        var picked = strong;
        return GameState.NewMatch(MatchSetup.OnMap((ulong)(1958_07_14 + seed), map, data,
            Enumerable.Range(0, farms).Select(i => new PlayerSetup((camps >> i & 1) == 0 ? Faction.Torpet : Faction.Storgarden, true, null, picked[i] ? first : second)).ToArray()));
    }

    private const int MostMinutes = 150;

    private static IEnumerable<Row> Play(GameData data, MapDef map, int seed, Difficulty first, Difficulty second, TakingRule[] rules)
    {
        var s = New(data, map, seed, first, second, out var strong);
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
            var again = s.Winner >= 0 || s.TickCount >= MostMinutes * Minute || picture is null ? s : Snapshot.Read<GameState>(picture, data);
            yield return Finish(again, rule, map.Id, levels, seed, strong) with { Weaker = weaker, Wounded = wounded };
        }
    }

    private static Row Finish(GameState s, TakingRule rule, string map, string levels, int seed, bool[] strong)
    {
        var pace = new TakingPace(rule, s);
        int firstTaken = -1, victim = -1, army = 0, foes = 0, started = 0, taken = 0, back = 0, barracks = 0, barracksBack = 0, stores = 0;
        string kind = "-";
        while (s.Winner < 0 && s.TickCount < MostMinutes * Minute)
        {
            int smashed = pace.Smashed;
            pace.Tick(Array.Empty<Command>());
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
            if (pace.Smashed > smashed && firstTaken < 0 && s.Buildings.Where(b => b.Demolished).MaxBy(b => b.Id) is { } gone) First(gone, s.Players.First(p => s.AreEnemies(p.Id, gone.Owner)).Id);
        }
        return new Row(rule.Text, map, levels, seed, s.Players.Count, s.Winner, s.Winner < 0 ? Faction.Torpet : s.Players[s.Winner].Faction, s.Winner >= 0 && strong[s.Winner], s.TickCount, s.WonAtThicket,
            firstTaken, victim, kind, army, foes, started, taken, back, barracks, barracksBack, stores, pace.Smashed, pace.Rebuilt, pace.GoodsLost, pace.GoodsWon, pace.HandsAtEnd.Count == 0 ? 0 : pace.HandsAtEnd.Average(), -1, -1);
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
    /// tagna hus, och tagna logar, som ägaren tog tillbaka. Resten är antal per match.
    /// </summary>
    private static void Table(string title, List<Row> rows)
    {
        if (rows.Count == 0) return;
        var rules = rows.GroupBy(r => r.Rule).ToList();
        int n = rules[0].Count(), farms = rows[0].Farms;
        Console.WriteLine();
        Console.WriteLine($"{title}: {n} matcher per regel, ±{One(98 / Math.Sqrt(n))} procentenheter på en andel och för två regler mot varandra högst ±{One(138.6 / Math.Sqrt(n))}");
        Console.WriteLine($"{"regel",-10} {"snåret",6} {"längd",6} {">90",4} {"oavgj",5} {"Torpet",6} {(farms == 2 ? "väster" : "platserna"),-6} {(rows[0].Levels.Contains('-') ? "stark" : ""),5} {"första",6} {"till slut",9} {"vänder",6} {"svagare",7} {"anfall.",7} {"försök",6} {"tagna",6} {"tillb.",6} {"logen",6} {"sönder",6} {"byggda",6} {"varor",6} {"vid dörren",10}");
        var today = rules.FirstOrDefault(g => g.Key == "20")?.ToDictionary(r => (r.Map, r.Seed));
        foreach (var g in rules)
        {
            var list = g.ToList();
            var decided = list.Where(r => r.Winner >= 0).ToList();
            var hit = list.Where(r => r.FirstTaken >= 0).ToList();
            var ended = hit.Where(r => r.Winner >= 0).ToList();
            string Seats() => farms == 2 ? Share(decided.Count(r => r.Winner == 0), n) : string.Join("/", Enumerable.Range(0, farms).Select(i => (100 * decided.Count(r => r.Winner == i) / n).ToString()));
            int taken = list.Sum(r => r.Taken), barracks = list.Sum(r => r.TakenBarracks);
            string changed = today is null || g.Key == "20" ? "" : $"  annan vinnare än i dag: {Share(list.Count(r => today[(r.Map, r.Seed)].Winner != r.Winner), n)}";
            Console.WriteLine($"{g.Key,-10} {Share(list.Count(r => r.AtThicket), n),6} {One(decided.Average(r => (double)r.Ticks) / Minute),6} {Share(list.Count(r => r.Ticks > 90 * Minute), n),4} {Share(n - decided.Count, n),5} {Share(decided.Count(r => r.Faction == Faction.Torpet), n),6} {Seats(),-6} " +
                $"{(rows[0].Levels.Contains('-') ? Share(decided.Count(r => r.Strong), n) : ""),5} {(hit.Count == 0 ? "-" : One(hit.Average(r => (double)r.FirstTaken) / Minute)),6} {(ended.Count == 0 ? "-" : One(ended.Average(r => (double)(r.Ticks - r.FirstTaken)) / Minute)),9} " +
                $"{Share(ended.Count(r => r.Winner == r.FirstVictim), ended.Count),6} {Share(decided.Count(r => r.Weaker >= 0 && r.Winner == r.Weaker), decided.Count(r => r.Weaker >= 0)),7} {Share(decided.Count(r => r.Wounded >= 0 && r.Winner == r.Wounded), decided.Count(r => r.Wounded >= 0)),7} {One(list.Average(r => r.Started)),6} {One((double)taken / n),6} {Share(list.Sum(r => r.Retaken), taken),6} {Share(list.Sum(r => r.RetakenBarracks), barracks),6} " +
                $"{One(list.Average(r => r.Smashed)),6} {One(list.Average(r => r.Rebuilt)),6} {One(list.Average(r => r.GoodsLost + r.GoodsWon)),6} {One(list.Where(r => r.Hands > 0).Select(r => r.Hands).DefaultIfEmpty(0).Average()),10}{changed}");
        }
    }

    /// <summary>Med regeln 20 ska varje match sluta i samma tick och med samma kontrollsumma som utan TakingPace, också ur ögonblicksbilden.</summary>
    private static int Check(GameData data, MapDef map)
    {
        int wrong = 0;
        Parallel.For(0, 12, i =>
        {
            var plain = New(data, map, i, Difficulty.Normal, Difficulty.Normal, out _);
            while (plain.Winner < 0 && plain.TickCount < MostMinutes * Minute) plain.Tick(Array.Empty<Command>());
            var rule = TakingRule.Parse("20");
            var whole = New(data, map, i, Difficulty.Normal, Difficulty.Normal, out _);
            var pace = new TakingPace(rule, whole);
            while (whole.Winner < 0 && whole.TickCount < MostMinutes * Minute) pace.Tick(Array.Empty<Command>());
            var row = Play(data, map, i, Difficulty.Normal, Difficulty.Normal, new[] { rule }).Single();
            bool same = plain.Hash() == whole.Hash() && row.Ticks == plain.TickCount && row.Winner == plain.Winner;
            Console.WriteLine($"frö {i}: tick {plain.TickCount}, {plain.Hash():x16} {whole.Hash():x16}, ur bilden tick {row.Ticks}: {(same ? "lika" : "OLIKA")}");
            if (!same) Interlocked.Increment(ref wrong);
        });
        Console.WriteLine(wrong == 0 ? "Alla lika." : $"{wrong} olika.");
        return wrong == 0 ? 0 : 1;
    }
}
