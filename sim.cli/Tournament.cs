using System.Diagnostics;
using System.Globalization;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Advice;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.People;

/// <summary>
/// Datorspelare mot datorspelare på en karta för två, balanstestet i implementationsplanen:
/// vinstandel per läger och svårighetsgrad, matchlängd, arméerna när de anfaller och vad i
/// produktionsträdet som används.
///
///   dotnet run --project sim.cli -c Release -- dator [matcher] [svårighet] [svårighet 2] [--karta=grannarna] [--fil=/tmp/prov.json] [--minuter=120] [--snabb] [--bara-bodarna] [--sikt=ser] [--visa] [--fro=0]
///   dotnet run --project sim.cli -c Release -- dator 1000 normal
///   dotnet run --project sim.cli -c Release -- dator 400 svar normal      (svår mot normal, lägren byts varannan match)
///   dotnet run --project sim.cli -c Release -- dator 200 normal --sikt=6,10,12   (Bara det man ser, med folk, hus och spejare som ser så långt: när kommer varslet?)
/// </summary>
public static class Tournament
{
    /// <summary>Det som mäts för en av spelarna i en match.</summary>
    public sealed class Side
    {
        public Faction Faction;
        public Difficulty Difficulty;
        public int Army, Lost, Buildings, Taken, People, Meals, GaveUpAt15, GaveUpAt40, GaveUp, Gravel;
        /// <summary>Tick som bärarna har stått och väntat på en full stigruta.</summary>
        public long Waited;
        /// <summary>Sekunder som bärarna har gått, och så många av dem på stig, grusväg eller landsväg.</summary>
        public long Walked, OnWay;
        /// <summary>Minuten för det första egna anfallet, eller -1, och soldaterna då.</summary>
        public int AttackMinute = -1, AttackTick, AttackArmy, AttackKinds;
        /// <summary>Ticket då utkiken varslade om det första anfallet mot gården, och då det första slaget eller huset där kom, eller -1.</summary>
        public int WarnedTick = -1, HitTick = -1;
        /// <summary>Sekunder som gården höll hallonsnåret, sekunden då den först gjorde det (eller -1), och då sylten räckte (eller -1).</summary>
        public int Held, HeldFrom = -1, JamFrom = -1;
        /// <summary>Hus, folk och soldater var tionde minut.</summary>
        public readonly List<(int Buildings, int People, int Army, int Idle)> Curve = new();
        public readonly HeroNotes Hero = new();
        public int[] Equipped = Array.Empty<int>(), Produced = Array.Empty<int>(), Built = Array.Empty<int>(), Eaten = Array.Empty<int>();
    }

    /// <summary>Winner är spelarens nummer, eller -1.</summary>
    public sealed record Result(int Winner, int Minutes, Side[] Sides, WarNotes War, bool AtThicket = false, int Swings = 0, int FirstStrike = -1, int Ticks = 0);

    public static void Run(string[] args, string dataDir)
    {
        var positional = args.Where(a => !a.StartsWith("--")).ToArray();
        int matches = positional.Length > 0 ? int.Parse(positional[0]) : 1000;
        var first = positional.Length > 1 ? ParseDifficulty(positional[1]) : Difficulty.Normal;
        var second = positional.Length > 2 ? ParseDifficulty(positional[2]) : first;
        string mapId = Option(args, "karta") ?? "grannarna";
        int maxMinutes = int.Parse(Option(args, "minuter") ?? "120");
        int seedFrom = int.Parse(Option(args, "fro") ?? "0");
        bool show = args.Contains("--visa");
        var start = args.Contains("--snabb") ? MatchStart.Quick : MatchStart.Normal;
        var victory = args.Contains("--bara-bodarna") ? VictoryRule.StoresOnly : VictoryRule.ThicketOrStores;
        int dumpAt = int.Parse(Option(args, "dumpa") ?? "-1");

        var sight = Sight(args);
        var places = Places(args);
        var data = DataWith(args, dataDir);
        var map = MapDef.Parse(File.ReadAllText(Option(args, "fil") ?? Path.Combine(dataDir, "maps", mapId + ".json")));
        Console.WriteLine($"{matches} matcher dator mot dator på {map.Id}, {Name(first)} mot {Name(second)}{(start == MatchStart.Quick ? ", snabbstart" : "")}{(victory == VictoryRule.StoresOnly ? ", bara bodarna" : "")}{SightName(sight, data)}{PlacesName(places)}{HousesName(args, data)}, högst {maxMinutes} minuter");

        var sw = Stopwatch.StartNew();
        var results = new Result[matches];
        int done = 0;
        Parallel.For(0, matches, new ParallelOptions { MaxDegreeOfParallelism = Environment.ProcessorCount }, i =>
        {
            results[i] = Play(data, map, seedFrom + i, first, second, maxMinutes, show && matches == 1, dumpAt, int.Parse(Option(args, "var") ?? "5"), start, victory, sight, places);
            int n = Interlocked.Increment(ref done);
            if (!show && n % 100 == 0) Console.Error.WriteLine($"  {n} klara");
        });
        sw.Stop();
        Report(data, results, first, second, maxMinutes, map.IsBattlefield);
        Console.WriteLine($"{matches} matcher på {sw.Elapsed.TotalSeconds:F0} s");
    }

    private static void Report(GameData data, Result[] results, Difficulty first, Difficulty second, int maxMinutes, bool battlefield)
    {
        int n = results.Length;
        int Wins(Func<Side, bool> which) => results.Count(r => r.Winner >= 0 && which(r.Sides[r.Winner]));
        var decided = results.Where(r => r.Winner >= 0).ToList();
        Console.WriteLine();
        Console.WriteLine($"Torpet vann {Percent(Wins(s => s.Faction == Faction.Torpet), n)}, Storgården {Percent(Wins(s => s.Faction == Faction.Storgarden), n)}, " +
            $"oavgjort efter {maxMinutes} minuter {Percent(n - decided.Count, n)}.");
        Console.WriteLine($"Startplats 1 vann {Percent(results.Count(r => r.Winner == 0), n)}, startplats 2 {Percent(results.Count(r => r.Winner == 1), n)}.");
        if (first != second)
            Console.WriteLine($"{Name(first)} vann {Percent(Wins(s => s.Difficulty == first), n)}, {Name(second)} {Percent(Wins(s => s.Difficulty == second), n)}. " +
                $"Som Torpet {Name(first)}: {Percent(Wins(s => s.Difficulty == first && s.Faction == Faction.Torpet), results.Count(r => r.Sides.Any(s => s.Difficulty == first && s.Faction == Faction.Torpet)))}, " +
                $"som Storgården: {Percent(Wins(s => s.Difficulty == first && s.Faction == Faction.Storgarden), results.Count(r => r.Sides.Any(s => s.Difficulty == first && s.Faction == Faction.Storgarden)))}.");
        if (battlefield)
        {
            // Resten handlar om gårdar.
            Console.WriteLine(Battle.Lengths(results.Select(r => (r.FirstStrike, r.Ticks))));
            return;
        }
        if (decided.Count > 0)
        {
            var lengths = decided.Select(r => r.Minutes).OrderBy(m => m).ToList();
            Console.WriteLine($"Matchlängd när någon vann: snitt {lengths.Average():F0} minuter ({lengths[0]}–{lengths[^1]}), " +
                $"en fjärdedel under {lengths[lengths.Count / 4]}, en fjärdedel över {lengths[lengths.Count * 3 / 4]}.");
        }
        WarNotes.Report(results.Select(r => r.War).ToList());
        Thicket(results);
        // Vem gick till anfall först, och hjälpte det?
        var opening = results.Select(r => r.Sides.Where(x => x.AttackMinute >= 0).OrderBy(x => x.AttackTick).FirstOrDefault()).OfType<Side>().ToList();
        if (opening.Count > 0)
            Console.WriteLine($"Matchens första anfall: i {Percent(opening.Count, n)} av matcherna, minut {opening.Average(x => x.AttackMinute):F0} i snitt (tidigast {opening.Min(x => x.AttackMinute)}), " +
                $"med {opening.Average(x => x.AttackArmy):F1} soldater (minst {opening.Min(x => x.AttackArmy)}) av {opening.Average(x => x.AttackKinds):F1} sorter. Över 20 soldater: {Percent(opening.Count(x => x.AttackArmy > 20), opening.Count)}.");
        var opened = decided.Where(r => r.Sides.Any(x => x.AttackMinute >= 0) && r.Sides[0].AttackTick != r.Sides[1].AttackTick).ToList();
        int Opener(Result r) => r.Sides[1].AttackMinute < 0 || (r.Sides[0].AttackMinute >= 0 && r.Sides[0].AttackTick < r.Sides[1].AttackTick) ? 0 : 1;
        Console.WriteLine($"Den som anföll först vann {Percent(opened.Count(r => r.Winner == Opener(r)), opened.Count)}.");
        // Den som blir anfallen först har inte varit ute och slagits. Den andra får ofta ett motanfall av dem som redan står utanför.
        var hits = results.Select(r => r.Sides.Where(s => s.HitTick >= 0).OrderBy(s => s.HitTick).ToList()).ToList();
        foreach (var (what, hit) in new[] { ("matchens första anfall", hits.Where(h => h.Count > 0).Select(h => h[0]).ToList()), ("första anfallet mot den andra gården", hits.Where(h => h.Count > 1).Select(h => h[1]).ToList()) })
        {
            var notice = hit.Where(s => s.WarnedTick >= 0).Select(s => (s.HitTick - s.WarnedTick) / GameState.TicksPerSecond).OrderBy(n => n).ToList();
            if (notice.Count > 0)
                Console.WriteLine($"Varslet om {what} kom {notice.Average():F0} sekunder före det första slaget på gården (en tiondel under {notice[notice.Count / 10]}, hälften över {notice[notice.Count / 2]}). Inget varsel: {Percent(hit.Count - notice.Count, hit.Count)}.");
        }
        if (decided.Count > 0) Console.WriteLine($"Avgjorda inom 30–40 minuter: {Percent(decided.Count(r => r.Minutes is >= 30 and <= 40), n)}, inom 25–45: {Percent(decided.Count(r => r.Minutes is >= 25 and <= 45), n)}.");
        Console.WriteLine($"Avgjorda inom 45–75 minuter: {Percent(decided.Count(r => r.Minutes is >= 45 and <= 75), n)} av alla matcher.");

        var slow = results.Select((r, i) => (r, i)).Where(x => x.r.Winner < 0 || x.r.Minutes > 75 || x.r.Minutes < 45).OrderByDescending(x => x.r.Minutes).Take(12).ToList();
        if (slow.Count > 0) Console.WriteLine("Utanför 45–75 minuter, till exempel (--fro): " + string.Join(", ", slow.Select(x => $"{x.i} ({x.r.Minutes} min)")) + ".");

        foreach (var group in results.SelectMany(r => r.Sides).GroupBy(s => (s.Faction, s.Difficulty)).OrderBy(g => g.Key))
        {
            var sides = group.ToList();
            var attackers = sides.Where(s => s.AttackMinute >= 0).ToList();
            Console.WriteLine();
            Console.WriteLine($"{group.Key.Faction}, {Name(group.Key.Difficulty)}: {sides.Average(s => s.Buildings):F0} hus och {sides.Average(s => s.People):F0} personer i slutet, " +
                $"{sides.Average(s => s.Meals):F0} måltider. Gav upp före minut 15: {sides.Average(s => s.GaveUpAt15):F1}, före minut 40: {sides.Average(s => s.GaveUpAt40):F1}, i allt {sides.Average(s => s.GaveUp):F0}.");
            for (int k = 0; k < maxMinutes / 10; k++)
            {
                var now = sides.Where(s => s.Curve.Count > k).Select(s => s.Curve[k]).ToList();
                if (now.Count < sides.Count / 4 || now.Count == 0) break;
                Console.WriteLine($"  minut {10 * (k + 1),3}: {now.Average(c => c.Buildings),4:F0} hus {now.Average(c => c.People),4:F0} folk {now.Average(c => c.Army),5:F1} soldater {now.Average(c => c.Idle),4:F1} lediga bärare");
            }
            Console.WriteLine($"  Bärarna går på stig eller väg {100.0 * sides.Sum(s => s.OnWay) / Math.Max(1, sides.Sum(s => s.Walked)):F1} % av tiden de går.");
            Console.WriteLine($"  Grusväg: {sides.Average(s => s.Gravel):F0} rutor. Väntat på fulla stigar: {sides.Average(s => s.Waited / 600.0):F0} minuter tillsammans.");
            if (attackers.Count > 0)
                Console.WriteLine($"  Eget första anfall eller motanfall: i {Percent(attackers.Count, sides.Count)} av matcherna, minut {attackers.Average(s => s.AttackMinute):F0} i snitt (tidigast {attackers.Min(s => s.AttackMinute)}), " +
                    $"med {attackers.Average(s => s.AttackArmy):F1} soldater (minst {attackers.Min(s => s.AttackArmy)}) av {attackers.Average(s => s.AttackKinds):F1} sorter.");
            HeroNotes.Report(data, group.Key.Faction == Faction.Torpet ? "Algot" : "Holger", sides.Select(s => s.Hero).ToList());
            Console.WriteLine($"  Sorters enheter per match: snitt {sides.Average(s => s.Equipped.Count(e => e > 0)):F1}, minst tre i {Percent(sides.Count(s => Kinds(data, s) >= 3), sides.Count)} (utan kaffedrängen).");
            foreach (var u in data.Units.Where(u => u.Fixed is null && !u.Hero && sides.Any(s => s.Equipped[u.Index] > 0)))
                Console.WriteLine($"    {u.Name}: {sides.Average(s => s.Equipped[u.Index]):F1} per match, i {Percent(sides.Count(s => s.Equipped[u.Index] > 0), sides.Count)} av matcherna");
            Console.WriteLine("  Mat: " + string.Join(", ", data.Foods.Select(f => $"{data.Goods[f.Good].Name.ToLowerInvariant()} {sides.Average(s => s.Eaten[f.Good]):F0}")));
            Console.WriteLine("  Varor: " + string.Join(", ", data.Goods.Select(g => $"{g.Id} {sides.Average(s => s.Produced[g.Index]).ToString("0.#", CultureInfo.InvariantCulture)}")));
            Console.WriteLine("  Hus: " + string.Join(", ", data.Buildings.Where(b => b.AllowedFor(group.Key.Faction) && b.Buildable)
                .Select(b => $"{b.Id} {sides.Average(s => s.Built[b.Index]).ToString("0.#", CultureInfo.InvariantCulture)}")));
        }

        var all = results.SelectMany(r => r.Sides).ToList();
        var idleBuildings = data.Buildings.Where(b => all.All(s => s.Built[b.Index] == 0)).Select(b => b.Id).ToList();
        var idleGoods = data.Goods.Where(g => all.All(s => s.Produced[g.Index] == 0)).Select(g => g.Id).ToList();
        Console.WriteLine();
        Console.WriteLine($"Används aldrig: byggnader {(idleBuildings.Count == 0 ? "inga" : string.Join(", ", idleBuildings))}; varor {(idleGoods.Count == 0 ? "inga" : string.Join(", ", idleGoods))}.");
    }

    /// <summary>Hur ofta och när matcherna avgjordes vid hallonsnåret, och hur mycket det byter ägare.</summary>
    private static void Thicket(Result[] results)
    {
        var there = results.Where(r => r.AtThicket).ToList();
        int n = results.Length;
        Console.WriteLine($"Avgjorda vid snåret: {Percent(there.Count, n)}, med förråden {Percent(results.Count(r => r.Winner >= 0 && !r.AtThicket), n)}. Vid snåret vann Torpet {Percent(there.Count(r => r.Sides[r.Winner].Faction == Faction.Torpet), there.Count)}, " +
            $"och med förråden {Percent(results.Count(r => r.Winner >= 0 && !r.AtThicket && r.Sides[r.Winner].Faction == Faction.Torpet), results.Count(r => r.Winner >= 0 && !r.AtThicket))}.");
        foreach (var (what, those) in new[] { ("vid snåret", there), ("med förråden", results.Where(r => r.Winner >= 0 && !r.AtThicket).ToList()) })
            if (those.Count > 0) Console.WriteLine($"  Längden {what}: {those.Average(r => r.Minutes):F0} minuter i snitt ({those.Min(r => r.Minutes)}–{those.Max(r => r.Minutes)}).");
        var held = results.Where(r => r.Sides.Any(s => s.HeldFrom >= 0)).ToList();
        if (held.Count == 0) return;
        Console.WriteLine($"  Första vakten vid snåret minut {held.Average(r => r.Sides.Where(s => s.HeldFrom >= 0).Min(s => s.HeldFrom) / 60.0):F0}. Snåret bytte ägare {results.Average(r => r.Swings):F1} gånger per match, och hölls av någon {results.Average(r => r.Sides.Sum(s => s.Held) / 60.0):F0} minuter.");
        foreach (var f in new[] { Faction.Torpet, Faction.Storgarden })
        {
            var sides = results.SelectMany(r => r.Sides).Where(s => s.Faction == f).ToList();
            if (sides.Count == 0) continue;
            var jam = sides.Where(s => s.JamFrom >= 0).ToList();
            Console.WriteLine($"  {f} höll det {sides.Average(s => s.Held / 60.0):F1} minuter, och hade sylten i {Percent(jam.Count, sides.Count)} av matcherna, minut {(jam.Count > 0 ? jam.Average(s => s.JamFrom / 60.0) : 0):F0}.");
        }
    }

    private static int Kinds(GameData data, Side s) => data.Units.Count(u => !u.Server && s.Equipped[u.Index] > 0);

    /// <summary>En match. Lägren byter sida varannan match, så att kartan inte avgör, och svårigheterna byter läger varannan omgång om två.</summary>
    public static Result Play(GameData data, MapDef map, int index, Difficulty first, Difficulty second, int maxMinutes, bool show = false, int dumpAt = -1, int showEvery = 5, MatchStart start = MatchStart.Normal, VictoryRule victory = VictoryRule.ThicketOrStores, SightRule sight = SightRule.All, PlaceRule places = PlaceRule.None)
    {
        bool swap = index % 2 == 1, swapLevels = index / 2 % 2 == 1;
        var west = swap ? Faction.Storgarden : Faction.Torpet;
        var east = swap ? Faction.Torpet : Faction.Storgarden;
        var setup = MatchSetup.OnMap((ulong)(1958_07_14 + index), map, data,
            new PlayerSetup(west, true, null, swapLevels ? second : first), new PlayerSetup(east, true, null, swapLevels ? first : second)) with { Start = start, Victory = victory, Sight = sight, Places = places };
        var state = GameState.NewMatch(setup);
        var sides = state.Players.Select(p => new Side { Faction = p.Faction, Difficulty = p.Difficulty }).ToArray();
        var heroes = sides.Select(s => s.Hero).ToArray();
        var war = new WarNotes(state.Players.Count);
        var none = Array.Empty<Command>();
        var lookouts = state.Players.Select(p => new Lookout(p.Id)).ToArray();
        int minute = 0, swings = 0, strike = -1;
        byte lastHolder = GameMap.NoOwner;
        while (state.Winner < 0 && minute < maxMinutes)
        {
            for (int t = 0; t < 60 * GameState.TicksPerSecond && state.Winner < 0; t++)
            {
                state.Tick(none);
                HeroNotes.Listen(state, heroes);
                war.Listen(state);
                if (strike < 0 && state.IsBattlefield && state.People.Any(p => p.CombatTicks > 0)) strike = state.TickCount;
                foreach (var q in state.People) if (q.WaitTicks > 0) sides[q.Owner].Waited++;
                if (t % GameState.TicksPerSecond != 0) continue;
                foreach (var q in state.People)
                {
                    if (q.Role != PersonRole.Carrier || !q.IsMoving) continue;
                    sides[q.Owner].Walked++;
                    if (state.Map.IsWay(q.Tile)) sides[q.Owner].OnWay++;
                }
                if (state.ThicketHolder is var holder && holder != GameMap.NoOwner)
                {
                    sides[holder].Held++;
                    if (sides[holder].HeldFrom < 0) sides[holder].HeldFrom = state.TickCount / GameState.TicksPerSecond;
                    if (lastHolder != GameMap.NoOwner && lastHolder != holder) swings++;
                    lastHolder = holder;
                }
                if (data.Thicket is { } rules)
                    foreach (var p in state.Players)
                        if (sides[p.Id].JamFrom < 0 && state.JarsMade(p.Id) >= rules.Jars) sides[p.Id].JamFrom = state.TickCount / GameState.TicksPerSecond;
                foreach (var p in state.Players)
                {
                    if (sides[p.Id].HitTick >= 0) continue;
                    if (lookouts[p.Id].Update(state, Lookout.Approaching(state, p.Id)) is not null && sides[p.Id].WarnedTick < 0) sides[p.Id].WarnedTick = state.TickCount;
                    if (IsHit(state, p.Id)) sides[p.Id].HitTick = state.TickCount;
                }
                foreach (var p in state.Players)
                    if (sides[p.Id].AttackMinute < 0 && state.Computer(p.Id)!.Attacking) NoteAttack(state, p, sides[p.Id]);
            }
            minute++;
            foreach (var p in state.Players)
            {
                if (minute == 15) sides[p.Id].GaveUpAt15 = p.GaveUp;
                if (minute == 40) sides[p.Id].GaveUpAt40 = p.GaveUp;
            }
            if (minute % 10 == 0)
                foreach (var p in state.Players)
                    sides[p.Id].Curve.Add((state.Buildings.Count(b => b.Owner == p.Id && b.Stage == BuildingStage.Done && !b.Def.IsWall),
                        state.People.Count(q => q.Owner == p.Id), state.ArmySize(p.Id),
                        state.People.Count(q => q.Owner == p.Id && q.Role == PersonRole.Carrier && q.Job == PersonJob.Idle)));
            if (show && minute % showEvery == 0) Show(state, minute);
            if (show && minute == dumpAt) Dump(state);
        }
        foreach (var p in state.Players)
        {
            var s = sides[p.Id];
            s.Army = state.ArmySize(p.Id);
            s.Lost = p.SoldiersLost;
            s.Taken = p.BuildingsTaken;
            s.GaveUp = p.GaveUp;
            s.Meals = p.Eaten.Sum();
            s.Gravel = state.Map.AllTiles().Count(t => state.Map.PathAt(t) == PathState.Gravel && state.Map.OwnerAt(t) == p.Id);
            s.People = state.People.Count(q => q.Owner == p.Id);
            s.Equipped = p.Equipped;
            s.Produced = p.Produced;
            s.Eaten = p.Eaten;
            s.Built = new int[data.Buildings.Count];
            foreach (var b in state.Buildings)
                if (b.Owner == p.Id && b.Stage != BuildingStage.Construction)
                {
                    s.Built[b.Def.Index]++;
                    if (!b.Def.IsWall) s.Buildings++;
                }
        }
        if (show) ShowEnd(state, minute);
        war.End();
        return new Result(state.Winner, minute, sides, war, state.WonAtThicket, swings, strike, state.TickCount);
    }

    /// <summary>
    /// Är grannens armé ute på anfall, och slåss någon på gården eller håller på att ta ett hus där? Kriget om hallonen räknas inte: vakterna
    /// och kaffedrängarna på väg till och från snåret slåss gärna utanför bärplockarstugan, och det är inget anfall mot gården. Inte heller
    /// räknas en utkik vid landsvägen: den ska ju se dem först, och en vedkastare där kastar på dem när de går förbi.
    /// </summary>
    internal static bool IsHit(GameState state, byte player, int lookout = -1)
    {
        if (!state.Players.Any(o => o.Id != player && state.Computer(o.Id) is { Attacking: true })) return false;
        bool AtTheBerries(TilePoint t) => state.HasThicketVictory && state.IsNearThicket(t);
        var houses = state.Buildings.Where(b => b.Owner == player && b.Id != lookout && !b.Def.IsWall && b.Stage != BuildingStage.Ruined && !AtTheBerries(b.Entrance)).ToList();
        return houses.Any(b => b.CaptureTicks > 0 || b.SiegeTicks > 0) || state.People.Any(p => p.Owner == player && p.CombatTicks > 0 && !AtTheBerries(p.Tile) &&
            houses.Any(b => Math.Max(Math.Abs(b.Entrance.X - p.Tile.X), Math.Abs(b.Entrance.Y - p.Tile.Y)) <= 12));
    }

    private static void NoteAttack(GameState state, Player p, Side side)
    {
        side.AttackTick = state.TickCount;
        side.AttackMinute = state.TickCount / (60 * GameState.TicksPerSecond);
        side.AttackArmy = state.ArmySize(p.Id);
        side.AttackKinds = state.People.Where(q => q.Owner == p.Id && q.Unit >= 0 && !state.Data.Units[q.Unit].Hero && !state.Data.Units[q.Unit].Server)
            .Select(q => q.Unit).Distinct().Count();
    }

    private static string Army(GameState state, int player) => string.Join(" ", state.Data.Units
        .Select(u => (u, n: state.People.Count(q => q.Owner == player && q.Unit == u.Index)))
        .Where(x => x.n > 0 && !x.u.Hero).Select(x => $"{x.u.Id[..4]}:{x.n}"));

    private static void Show(GameState state, int minute)
    {
        foreach (var p in state.Players)
        {
            var people = state.People.Where(q => q.Owner == p.Id).ToList();
            int table = state.Buildings.Where(b => b.Owner == p.Id && b.Def.Table > 0).Sum(b => b.InputTotal);
            var ai = state.Computer(p.Id);
            Console.WriteLine($"{minute,3} {p.Faction,-10} hus {state.Buildings.Count(b => b.Owner == p.Id && b.Stage == BuildingStage.Done),2}/{state.Buildings.Count(b => b.Owner == p.Id),-2}" +
                $" steg {ai?.NextStep,2} folk {people.Count,3} sov {state.Beds(p.Id),3} arb {people.Count(q => q.Role == PersonRole.Worker),2}" +
                $" bär {people.Count(q => q.Role == PersonRole.Carrier),2} ({people.Count(q => q.Role == PersonRole.Carrier && q.Job == PersonJob.Idle)} lediga) rek {people.Count(q => q.Role == PersonRole.Recruit),2}" +
                $" armé {state.ArmySize(p.Id),3} [{Army(state, p.Id)}] bord {table,3} gav {p.GaveUp,3} förl {p.SoldiersLost,3} tog {p.BuildingsTaken,2}" +
                $" kaffe {state.Stored(p.Id, state.Data.GoodIndex("kaffe")),2} ved {state.Stored(p.Id, state.Data.GoodIndex("ved")),2} brä {state.Stored(p.Id, state.Data.GoodIndex("brador")),2} sten {state.Stored(p.Id, state.Data.GoodIndex("sten")),2} järn {state.Stored(p.Id, state.Data.GoodIndex("jarn")),2}{(ai?.Attacking == true ? " ANFALL" : "")}");
        }
    }

    private static void ShowEnd(GameState state, int minute)
    {
        foreach (var p in state.Players)
            Console.WriteLine($"  {p.Faction} gjorde " + string.Join(" ", state.Data.Goods.Where(g => p.Produced[g.Index] > 0).Select(g => $"{g.Id}:{p.Produced[g.Index]}")));
        Console.WriteLine($"Vinnare: {(state.Winner >= 0 ? state.Players[state.Winner].Faction.ToString() : "ingen")} efter {minute} minuter");
    }

    private static void Dump(GameState state)
    {
        foreach (var b in state.Buildings)
        {
            var inputs = string.Join(" ", state.Data.Goods.Where(g => b.InputCount(g.Index) > 0).Select(g => $"{g.Id}:{b.InputCount(g.Index)}"));
            var outputs = string.Join(" ", state.Data.Goods.Where(g => b.OutputCount(g.Index) > 0).Select(g => $"{g.Id}:{b.OutputCount(g.Index)}"));
            Console.WriteLine($"  p{b.Owner} {b.Def.Id,-18} {b.Stage,-12} ({b.Origin.X},{b.Origin.Y}) arb {b.WorkerId,4} recept {b.SelectedRecipe}/{b.CurrentRecipe} kö {string.Join(",", b.TrainingQueue.Select(q => q.Id))} in[{inputs}] ut[{outputs}]");
        }
    }

    internal static string Name(Difficulty d) => d switch { Difficulty.Easy => "lätt", Difficulty.Hard => "svår", _ => "normal" };

    internal static Difficulty ParseDifficulty(string s) => s switch
    {
        "latt" or "easy" => Difficulty.Easy,
        "svar" or "hard" => Difficulty.Hard,
        "normal" => Difficulty.Normal,
        _ => throw new ArgumentException($"Okänd svårighet {s}: latt, normal eller svar"),
    };

    /// <summary>--sikt=ser ger valet Bara det man ser. Datorn spelar likadant, men varslen kommer när någon ser armén.</summary>
    internal static SightRule Sight(string[] args) => Option(args, "sikt") is null or "allt" ? SightRule.All : SightRule.Seen;

    /// <summary>--med-platser: gårdarna slåss om platserna på kartan (sim/Places).</summary>
    internal static PlaceRule Places(string[] args) => args.Contains("--med-platser") ? PlaceRule.Places : PlaceRule.None;

    internal static string PlacesName(PlaceRule places) => places == PlaceRule.None ? "" : ", med platserna";

    /// <summary>Speldatan, med andra tal i sikt.json för den som provar --sikt=folk,hus,spejare, och andra tider för att ta hus med --hus=60/120/20 (Taking.cs).</summary>
    internal static GameData DataWith(string[] args, string dataDir)
    {
        string? tried = Option(args, "sikt")?.Split(',') is { Length: >= 3 } n ? $$"""{ "people": {{n[0]}}, "houses": {{n[1]}}, "per_house": { {{string.Join(", ", n.Skip(3).Select(h => $"\"{h.Replace(":", "\": ")}"))}} }, "scouts": {{n[2]}}, "linger_seconds": 4 }""" : null;
        string? houses = Option(args, "hus");
        return GameData.FromFiles(name => tried is not null && name == "sikt.json" ? tried
            : houses is not null && name == "units.json" ? Taking.UnitsWith(File.ReadAllText(Path.Combine(dataDir, name)), houses) : File.ReadAllText(Path.Combine(dataDir, name)));
    }

    internal static string HousesName(string[] args, GameData data) => Option(args, "hus") is null ? ""
        : $", hus tas på {data.Combat.CaptureTicks / GameState.TicksPerSecond} sekunder och förråd på {data.Combat.StoreCaptureTicks / GameState.TicksPerSecond}";

    internal static string SightName(SightRule sight, GameData data) =>
        sight == SightRule.All ? "" : $", bara det man ser (folk {data.Sight!.People}, hus {data.Sight.Houses}, spejare {data.Sight.Scouts} rutor)";

    internal static string? Option(string[] args, string name) =>
        args.FirstOrDefault(a => a.StartsWith($"--{name}="))?[(name.Length + 3)..];

    internal static string Percent(int n, int of) => of == 0 ? "-" : (100.0 * n / of).ToString("0.#", CultureInfo.InvariantCulture) + " %";
}
