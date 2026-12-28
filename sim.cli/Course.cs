using System.Globalization;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Events;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.Military;
using Hallonkriget.Sim.People;

/// <summary>
/// Hur en match med flera gårdar går: vem som anfaller vem och när, med hur många, vem som blir utslagen av vem,
/// var soldaterna förloras, hur arméerna växer och hur det går när två är kvar. Skrivs av
/// <c>startplatser … --forlopp</c>, och en rad per gård och match med <c>--csv=fil</c>.
/// </summary>
public static class Course
{
    /// <summary>Så nära en fiendes hus räknas en grupp som framme.</summary>
    private const int There = 20;

    public sealed class Farm
    {
        public Faction Faction;
        /// <summary>Ticket då gården gick till sitt första anfall, eller -1, och soldaterna då.</summary>
        public int AttackAt = -1, AttackArmy;
        /// <summary>Den första fienden som gården kom fram till, och ticket, eller -1.</summary>
        public int FirstTarget = -1, FirstThere = -1;
        /// <summary>Ticket då en annans armé först kom fram hit, eller -1, vems den var, och soldaterna hemma och borta då.</summary>
        public int RaidedAt = -1, RaidedBy = -1, HomeThen, AwayThen;
        /// <summary>Ticket då gården var utslagen, eller -1, vem som tog det sista förrådet, och hur många andra som var där de sista tio minuterna.</summary>
        public int OutAt = -1, OutBy = -1, AttackersAtEnd;
        /// <summary>Soldater som gav upp hemma, hos en fiende och där emellan, och av hunger.</summary>
        public int LostHome, LostAway, LostField;
        public int Lost => LostHome + LostAway + LostField;
        public int Equipped, Taken, Retaken;
        /// <summary>Armén var tionde minut så länge gården är med, och hur mycket av den som står hemma.</summary>
        public readonly List<(int Army, int Home, int People, int Houses)> Curve = new();
        /// <summary>Soldater, förluster och rustade varje minut, till csv-filen.</summary>
        public readonly List<string> Minutes = new();
        /// <summary>När två var kvar: ticket och armén.</summary>
        public int FinalAt = -1, FinalArmy;
        /// <summary>Sedan två var kvar: förluster hemma och hos fienden, figurer ur logen, och första gången gården kom fram till den andra.</summary>
        public int FinalLostHome, FinalLostAway, FinalEquippedBefore, FinalThere = -1;
        /// <summary>Armén då den kom fram i finalen: antalet, humöret i procent av fullt, och fiendens soldater hemma och deras humör.</summary>
        public int ThereArmy, ThereMood, ThereFoes, ThereFoeMood;
        public string ThereKinds = "", ThereFoeKinds = "";
        /// <summary>Figurerna ur logen av varje slag, i allt och innan två var kvar.</summary>
        public int[] Kinds = Array.Empty<int>(), KindsBefore = Array.Empty<int>();
        /// <summary>Sekunder framme hos en fiende.</summary>
        public int SecondsAway;
    }

    public sealed record Match(int Seed, int Winner, int Ticks, Farm[] Farms, bool AtThicket = false);

    public static Match Play(GameData data, MapDef map, int seed, Faction[] factions, Difficulty level, int maxMinutes, MatchStart start = MatchStart.Normal, int showSeconds = 0, VictoryRule victory = VictoryRule.ThicketOrStores, PlaceRule places = PlaceRule.None)
    {
        var s = GameState.NewMatch(MatchSetup.OnMap((ulong)(1958_07_14 + seed), map, data, factions.Select(f => new PlayerSetup(f, true, null, level)).ToArray()) with { Start = start, Victory = victory, Places = places });
        int n = factions.Length;
        var farms = factions.Select(f => new Farm { Faction = f }).ToArray();
        var lastThere = new int[n, n];
        for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) lastThere[i, j] = int.MinValue / 2;
        var none = Array.Empty<Command>();
        const int minute = 60 * GameState.TicksPerSecond;
        while (s.Winner < 0 && s.TickCount < maxMinutes * minute)
        {
            s.Tick(none);
            foreach (var e in s.Events)
            {
                if (e.Kind == GameEventKind.GaveUp && e.Unit >= 0 && !data.Units[e.Unit].Hero && !data.Units[e.Unit].Server)
                {
                    if (farms[e.Player].FinalAt >= 0)
                    {
                        if (NearHouses(s, e.At, b => b.Owner == e.Player)) farms[e.Player].FinalLostHome++;
                        else farms[e.Player].FinalLostAway++;
                    }
                    if (NearHouses(s, e.At, b => b.Owner == e.Player)) farms[e.Player].LostHome++;
                    else if (NearHouses(s, e.At, b => b.Owner != e.Player)) farms[e.Player].LostAway++;
                    else farms[e.Player].LostField++;
                }
                if (e.Kind == GameEventKind.Taken)
                {
                    farms[e.Player].Taken++;
                    if (s.Buildings[e.Building].Def.IsStorage) farms[s.Buildings[e.Building].Owner].OutBy = e.Player;
                }
                if (e.Kind == GameEventKind.Retaken) farms[e.Player].Retaken++;
            }
            if (s.TickCount % GameState.TicksPerSecond != 0) continue;
            foreach (var p in s.Players)
            {
                var f = farms[p.Id];
                if (p.Defeated && f.OutAt < 0)
                {
                    f.OutAt = s.TickCount;
                    for (int q = 0; q < n; q++) if (lastThere[q, p.Id] >= s.TickCount - 10 * minute) f.AttackersAtEnd++;
                }
                if (f.AttackAt < 0 && s.Computer(p.Id)!.Attacking) (f.AttackAt, f.AttackArmy) = (s.TickCount, s.ArmySize(p.Id));
            }
            if (s.Players.Count(p => !p.Defeated) == 2 && farms.All(f => f.FinalAt < 0))
                foreach (var p in s.Players)
                    if (!p.Defeated) (farms[p.Id].FinalAt, farms[p.Id].FinalArmy, farms[p.Id].FinalEquippedBefore) = (s.TickCount, s.ArmySize(p.Id), Equipped(data, p));
            foreach (var p in s.Players)
                if (farms[p.Id].FinalAt == s.TickCount) farms[p.Id].KindsBefore = (int[])p.Equipped.Clone();
            if (s.TickCount % (5 * GameState.TicksPerSecond) == 0)
                foreach (var g in s.Groups)
                {
                    if (g.IsEmpty || data.Units[g.Unit].Hero || data.Units[g.Unit].Server || g.Members.Count < 3) continue;
                    var at = s.GroupCenter(g);
                    foreach (var other in s.Players)
                    {
                        if (other.Id == g.Owner || other.Defeated || !NearHouses(s, at, b => b.Owner == other.Id, There)) continue;
                        if (lastThere[g.Owner, other.Id] != s.TickCount) farms[g.Owner].SecondsAway += 5;
                        lastThere[g.Owner, other.Id] = s.TickCount;
                        if (farms[g.Owner].FinalAt >= 0 && farms[g.Owner].FinalThere < 0)
                        {
                            var f = farms[g.Owner];
                            f.FinalThere = s.TickCount;
                            (f.ThereArmy, f.ThereMood, f.ThereKinds) = Force(s, g.Owner, other.Id, 30);
                            (f.ThereFoes, f.ThereFoeMood, f.ThereFoeKinds) = Force(s, other.Id, other.Id, 30);
                        }
                        if (farms[g.Owner].FirstTarget < 0) (farms[g.Owner].FirstTarget, farms[g.Owner].FirstThere) = (other.Id, s.TickCount);
                        if (farms[other.Id].RaidedAt >= 0) continue;
                        farms[other.Id].RaidedAt = s.TickCount;
                        farms[other.Id].RaidedBy = g.Owner;
                        (farms[other.Id].HomeThen, farms[other.Id].AwayThen) = Army(s, other.Id);
                    }
                }
            if (showSeconds > 0 && s.TickCount % (showSeconds * GameState.TicksPerSecond) == 0 && s.TickCount >= 40 * minute) Show(s);
            if (s.TickCount % minute == 0)
                foreach (var p in s.Players) farms[p.Id].Minutes.Add($"{s.ArmySize(p.Id)}/{p.SoldiersLost}/{Equipped(data, p)}/{(s.Computer(p.Id)!.Attacking ? 1 : 0)}/{p.BuildingsTaken}/{(s.Buildings.Any(b => b.Owner == p.Id && b.Def.Barracks && b.IsTaken) ? 1 : 0)}");
            if (s.TickCount % (10 * minute) == 0)
                foreach (var p in s.Players)
                    if (!p.Defeated)
                    {
                        var (home, away) = Army(s, p.Id);
                        farms[p.Id].Curve.Add((home + away, home, s.People.Count(q => q.Owner == p.Id), s.Buildings.Count(b => b.Owner == p.Id && b.Stage == BuildingStage.Done && !b.Def.IsWall)));
                    }
        }
        foreach (var p in s.Players) (farms[p.Id].Equipped, farms[p.Id].Kinds) = (Equipped(data, p), p.Equipped);
        return new Match(seed, s.Winner, s.TickCount, farms, s.WonAtThicket);
    }

    private static int Equipped(GameData data, Player p) => data.Units.Where(u => !u.Server).Sum(u => p.Equipped[u.Index]);

    /// <summary>Spelarens soldater inom radien från en gårds hus: antal, humör i procent av fullt, och slagen.</summary>
    private static (int Count, int Mood, string Kinds) Force(GameState s, int player, int farm, int radius)
    {
        var men = s.People.Where(q => q.Owner == player && q.Role == PersonRole.Soldier && q.Unit >= 0 && !s.Data.Units[q.Unit].Hero && !s.Data.Units[q.Unit].Server && q.Job != PersonJob.ToHome
            && NearHouses(s, q.Tile, b => b.Owner == farm, radius)).ToList();
        return (men.Count, men.Count == 0 ? 0 : (int)men.Average(q => 100.0 * q.Mood / s.MaxMood(q)),
            string.Join(" ", men.GroupBy(q => q.Unit).OrderBy(g => g.Key).Select(g => $"{s.Data.Units[g.Key].Id[..4]}:{g.Count()}")));
    }

    private static bool NearHouses(GameState s, TilePoint at, Func<Building, bool> which, int radius = 15) =>
        s.Buildings.Any(b => !b.Def.IsWall && b.Stage == BuildingStage.Done && which(b) && Chebyshev(b.Entrance, at) <= radius);

    private static int Chebyshev(TilePoint a, TilePoint b) => Math.Max(Math.Abs(a.X - b.X), Math.Abs(a.Y - b.Y));

    /// <summary>Soldaterna hemma (inom 15 rutor från ett eget hus) och borta.</summary>
    private static (int Home, int Away) Army(GameState s, int player)
    {
        int home = 0, away = 0;
        foreach (var q in s.People)
        {
            if (q.Owner != player || q.Role != PersonRole.Soldier || q.Unit < 0 || s.Data.Units[q.Unit].Hero || s.Data.Units[q.Unit].Server) continue;
            if (NearHouses(s, q.Tile, b => b.Owner == player)) home++;
            else away++;
        }
        return (home, away);
    }

    /// <summary>En rad per gård: arméns grupper med ruta, order och humör.</summary>
    private static void Show(GameState s)
    {
        foreach (var p in s.Players)
        {
            if (p.Defeated) continue;
            var ai = s.Computer(p.Id)!;
            var groups = s.Groups.Where(g => g.Owner == p.Id && !g.IsEmpty).Select(g =>
            {
                var men = s.People.Where(q => q.Group == g.Id).ToList();
                string order = g.Order switch
                {
                    GroupOrder.AttackBuilding => $"tar {s.Buildings[g.Target].Def.Id[..4]}@{s.Buildings[g.Target].Owner + 1}",
                    GroupOrder.AttackGroup => $"mot {s.Groups[g.Target].Owner + 1}",
                    GroupOrder.Move => $"går ({g.Anchor.X},{g.Anchor.Y})",
                    _ => "still",
                };
                return $"{s.Data.Units[g.Unit].Id[..4]}:{g.Members.Count} ({s.GroupCenter(g).X},{s.GroupCenter(g).Y}) {men.Sum(q => 100 * q.Mood / s.MaxMood(q)) / Math.Max(1, men.Count)}% {order}";
            });
            Console.WriteLine($"{s.TickCount / 600,3}:{s.TickCount / 10 % 60:00} {p.Id + 1} {p.Faction,-10} armé {s.ArmySize(p.Id),3} rustade {Equipped(s.Data, p),3} förlorade {p.SoldiersLost,3} rekryter {s.People.Count(q => q.Owner == p.Id && q.Role == PersonRole.Recruit),2} kaffe {s.Stored(p.Id, s.Data.GoodIndex("kaffe")),2}" +
                $"{(ai.Attacking ? " ANFALL" : "")}  {string.Join("; ", groups)}");
        }
    }

    // ---- Rapporten ----

    private static readonly Faction[] Both = { Faction.Torpet, Faction.Storgarden };

    public static void Report(GameData data, MapDef map, IReadOnlyList<Match> matches, int maxMinutes)
    {
        const double minute = 60 * GameState.TicksPerSecond;
        int n = map.Starts.Length;
        string Pct(int a, int of) => Tournament.Percent(a, of);
        string Avg<T>(IEnumerable<T> list, Func<T, double> f) => list.Any() ? list.Average(f).ToString("0.#", CultureInfo.InvariantCulture) : "-";
        var all = matches.SelectMany(m => m.Farms.Select((f, i) => (Match: m, Farm: f, Place: i, Won: m.Winner == i))).ToList();

        Console.WriteLine("  Uppställningar (lägren i startplatsernas ordning): " + string.Join(", ", matches.GroupBy(m => string.Concat(m.Farms.Select(f => f.Faction == Faction.Torpet ? 'T' : 'S'))).OrderBy(g => g.Key)
            .Select(g => $"{g.Key} Torpet {Pct(g.Count(m => m.Winner >= 0 && m.Farms[m.Winner].Faction == Faction.Torpet), g.Count())}")));

        // Den som anfaller först, som tvåa och så vidare.
        var ranked = matches.SelectMany(m => m.Farms.Select((f, i) => (f, i)).OrderBy(x => x.f.AttackAt < 0 ? int.MaxValue : x.f.AttackAt).ThenBy(x => x.i).Select((x, r) => (Rank: r, x.f, Won: m.Winner == x.i))).ToList();
        for (int r = 0; r < n; r++)
        {
            var those = ranked.Where(x => x.Rank == r).ToList();
            var went = those.Where(x => x.f.AttackAt >= 0).ToList();
            Console.WriteLine($"  Går till anfall som nummer {r + 1}: vinner {Pct(those.Count(x => x.Won), those.Count)}, minut {Avg(went, x => x.f.AttackAt / minute)}, {Avg(went, x => x.f.AttackArmy)} soldater, Torpet i {Pct(those.Count(x => x.f.Faction == Faction.Torpet), those.Count)}.");
        }
        if (n > 2)
        {
            var outs = matches.SelectMany(m => m.Farms.Where(f => f.OutAt >= 0).OrderBy(f => f.OutAt).Select((f, r) => (Rank: r, f, m))).ToList();
            for (int r = 0; r < n - 1; r++)
            {
                var those = outs.Where(x => x.Rank == r).ToList();
                Console.WriteLine($"  Utslagen som nummer {r + 1}: i {Pct(those.Count, matches.Count)} av matcherna, minut {Avg(those, x => x.f.OutAt / minute)}, Torpet i {Pct(those.Count(x => x.f.Faction == Faction.Torpet), those.Count)}, " +
                    $"av den som till slut vann {Pct(those.Count(x => x.f.OutBy == x.m.Winner), those.Count)}, med mer än en anfallare de sista tio minuterna {Pct(those.Count(x => x.f.AttackersAtEnd > 1), those.Count)}.");
            }
            var finals = matches.Where(m => m.Farms.Any(f => f.FinalAt >= 0)).ToList();
            Console.WriteLine($"  Två kvar: i {Pct(finals.Count, matches.Count)} av matcherna, minut {Avg(finals, m => m.Farms.Max(f => f.FinalAt) / minute)}, och sedan {Avg(finals.Where(m => m.Winner >= 0), m => (m.Ticks - m.Farms.Max(f => f.FinalAt)) / minute)} minuter till slutet.");
            foreach (var kind in new[] { "TT", "ST", "SS" })
            {
                var those = finals.Where(m => string.Concat(m.Farms.Where(f => f.FinalAt >= 0).Select(f => f.Faction == Faction.Torpet ? 'T' : 'S').OrderBy(c => c)) == kind).ToList();
                if (those.Count == 0) continue;
                string more = kind != "ST" ? "" : string.Join("", Both.Select(x => $" {x} vinner {Pct(those.Count(m => m.Winner >= 0 && m.Farms[m.Winner].Faction == x), those.Count)} och har {Avg(those, m => m.Farms.First(f => f.FinalAt >= 0 && f.Faction == x).FinalArmy)} soldater då."));
                Console.WriteLine($"    {kind}: {Pct(those.Count, finals.Count)}.{more} Den med störst armé då vinner {Pct(those.Count(m => m.Winner >= 0 && m.Farms[m.Winner].FinalArmy == m.Farms.Max(f => f.FinalArmy)), those.Count)}.");
            }
        }
        foreach (var faction in Both)
        {
            var those = all.Where(x => x.Farm.Faction == faction).ToList();
            if (those.Count == 0) continue;
            var f = those.Select(x => x.Farm).ToList();
            var went = f.Where(x => x.AttackAt >= 0).ToList();
            var raided = f.Where(x => x.RaidedAt >= 0).ToList();
            Console.WriteLine($"  {faction}: vinner {Pct(those.Count(x => x.Won), those.Count)} per gård. Går till anfall i {Pct(went.Count, f.Count)}, minut {Avg(went, x => x.AttackAt / minute)} med {Avg(went, x => x.AttackArmy)} soldater. " +
                $"Får första besöket minut {Avg(raided, x => x.RaidedAt / minute)}, med {Avg(raided, x => x.HomeThen)} soldater hemma och {Avg(raided, x => x.AwayThen)} borta.");
            var last = those.Where(x => x.Farm.FinalAt >= 0).ToList();
            var arrived = last.Where(x => x.Farm.FinalThere >= 0).ToList();
            var first = arrived.Where(x => x.Match.Farms.All(o => o.FinalThere < 0 || o.FinalThere >= x.Farm.FinalThere)).ToList();
            if (last.Count > 0 && n > 2)
                Console.WriteLine($"    När två är kvar: rustar {Avg(last, x => x.Farm.Equipped - x.Farm.FinalEquippedBefore)} till, förlorar {Avg(last, x => x.Farm.FinalLostHome)} hemma och {Avg(last, x => x.Farm.FinalLostAway)} borta. " +
                    $"Kommer fram först i {Pct(first.Count, last.Count)}, {Avg(first, x => (x.Farm.FinalThere - x.Farm.FinalAt) / minute)} minuter senare med {Avg(first, x => x.Farm.ThereArmy)} soldater (humör {Avg(first, x => x.Farm.ThereMood)} %) mot {Avg(first, x => x.Farm.ThereFoes)} hemma (humör {Avg(first, x => x.Farm.ThereFoeMood)} %), och vinner då {Pct(first.Count(x => x.Won), first.Count)}.");
            if (last.Count > 0 && n > 2)
                Console.WriteLine("      Rustar då, per tio minuter: " + string.Join(", ", data.Units.Where(u => last.Any(x => x.Farm.Kinds[u.Index] > 0))
                    .Select(u => $"{u.Id} {(last.Sum(x => x.Farm.Kinds[u.Index] - x.Farm.KindsBefore[u.Index]) / last.Sum(x => (x.Match.Ticks - x.Farm.FinalAt) / minute) * 10).ToString("0.#", CultureInfo.InvariantCulture)}")) + ".");
            Console.WriteLine($"    Rustar {Avg(f, x => x.Equipped)} och förlorar {Avg(f, x => x.LostHome)} hemma, {Avg(f, x => x.LostAway)} hos en fiende och {Avg(f, x => x.LostField)} där emellan. Tar {Avg(f, x => x.Taken)} hus och återtar {Avg(f, x => x.Retaken)}. Framme hos en fiende i {Avg(f, x => x.SecondsAway / 60.0)} minuter.");
            for (int k = 3; k < maxMinutes / 10; k++)
            {
                var now = f.Where(x => x.Curve.Count > k).Select(x => x.Curve[k]).ToList();
                if (now.Count < Math.Max(5, f.Count / 20)) break;
                Console.WriteLine($"    minut {10 * (k + 1),3}: {Pct(now.Count, f.Count),7} är med, {Avg(now, c => c.Army),5} soldater varav {Avg(now, c => c.Home),5} hemma, {Avg(now, c => c.People),5} folk, {Avg(now, c => c.Houses),5} hus");
            }
        }
    }

    public static void WriteCsv(string file, IReadOnlyList<Match> matches)
    {
        var lines = new List<string> { "seed,winner,ticks,place,faction,attackAt,attackArmy,firstTarget,firstThere,raidedAt,raidedBy,homeThen,awayThen,outAt,outBy,attackersAtEnd,lostHome,lostAway,lostField,equipped,taken,retaken,finalAt,finalArmy,away,curve,finalLostHome,finalLostAway,finalEquipped,finalThere,thereArmy,thereMood,thereFoes,thereFoeMood,kinds,foeKinds,minutes" };
        foreach (var m in matches)
            for (int i = 0; i < m.Farms.Length; i++)
            {
                var f = m.Farms[i];
                lines.Add(string.Join(",", m.Seed, m.Winner, m.Ticks, i, f.Faction == Faction.Torpet ? "T" : "S", f.AttackAt, f.AttackArmy, f.FirstTarget, f.FirstThere, f.RaidedAt, f.RaidedBy, f.HomeThen, f.AwayThen,
                    f.OutAt, f.OutBy, f.AttackersAtEnd, f.LostHome, f.LostAway, f.LostField, f.Equipped, f.Taken, f.Retaken, f.FinalAt, f.FinalArmy, f.SecondsAway, string.Join(" ", f.Curve.Select(c => c.Army)),
                    f.FinalLostHome, f.FinalLostAway, f.FinalAt < 0 ? 0 : f.Equipped - f.FinalEquippedBefore, f.FinalThere, f.ThereArmy, f.ThereMood, f.ThereFoes, f.ThereFoeMood, f.ThereKinds, f.ThereFoeKinds, string.Join(" ", f.Minutes)));
            }
        File.WriteAllLines(file, lines);
    }
}
