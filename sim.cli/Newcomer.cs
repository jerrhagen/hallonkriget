using System.Diagnostics;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Advice;
using Hallonkriget.Sim.Ai;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Events;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.Military;
using Hallonkriget.Sim.People;

/// <summary>
/// En låtsad nybörjare (sim/Ai/AdvicePlayer.cs) mot datorn: den som gör vad rådgivaren säger, i den ordning han säger det. Svarar på
/// om det räcker för att vinna ibland, och om det kommer folk till hallonsnåret innan grannens klocka har gått länge.
///
///   dotnet run --project sim.cli -c Release -- nyborjare [matcher] [svårighet] [--karta=grannarna] [--snabb] [--sikt=ser] [--utkik=rutor] [--fro=0] [--visa] [--telefon] [--med-platser]
///
/// Med --sikt=ser säger råden att en vedtrave ska stå vid landsvägen, halvvägs till grannen, och där byggs den. --utkik ställer den så många rutor hemifrån (0: ingen).
/// Med --telefon kommer råden i telefonens takt: först när det förra har varit borta i tio sekunder.
/// --hus=20,20 provar andra tider för att ta ett hus (Taking.cs), och --utan-arme låter nybörjaren bygga vidare utan att någonsin rusta en soldat.
/// --rusning=5 skickar vakten från start rakt på grannens stuga minut fem, och --med-gubben tar med gubben också: går det att vinna så?
/// Med --med-platser står det också vad datorns gubbe gör (HeroNotes).
/// </summary>
public static class Newcomer
{
    /// <summary>Tider i sekunder, -1 när det aldrig hände.</summary>
    private sealed class Notes
    {
        public Faction Faction;
        public WarNotes War = new(2);
        public byte Me;
        public int Winner = -1, Minutes, Rake = -1, MenAt31, FoesThere = -1, FoesHeld = -1, OursHeld = -1, ClockThen, FoesFirstJar = -1, OursJar = -1, OursTen = -1, Warned = -1, Hit = -1, Lookout = -1, Worker = -1;
        public bool LookoutLost, Manned;
        /// <summary>Då grannen ställde sig vid första dörren, tog det första huset och det första förrådet, och matchens slut.</summary>
        public int FirstTry = -1, FirstLost = -1, FirstStore = -1, End;
        /// <summary>När varslet hade kommit i samma match om vedtraven vid landsvägen inte hade stått där.</summary>
        public int Without = -1;
        public bool AtThicket;
        /// <summary>Soldaterna var femte minut från minut 25, våra och grannens.</summary>
        public readonly List<(int Ours, int Foes, int Houses)> Curve = new();
        /// <summary>Datorns gubbe, och nybörjarens egen, som bara gör det råden säger.</summary>
        public HeroNotes Foe = new(), Own = new();
    }

    public static int Run(string[] args, string dataDir)
    {
        var words = args.Where(a => !a.StartsWith("--")).ToArray();
        int matches = words.Length > 0 ? int.Parse(words[0]) : 100;
        var level = words.Length > 1 ? Tournament.ParseDifficulty(words[1]) : Difficulty.Normal;
        string mapId = Tournament.Option(args, "karta") ?? "grannarna";
        int seedFrom = int.Parse(Tournament.Option(args, "fro") ?? "0");
        var start = args.Contains("--snabb") ? MatchStart.Quick : MatchStart.Normal;
        bool show = args.Contains("--visa");
        int? utkik = Tournament.Option(args, "utkik") is { } wanted ? int.Parse(wanted) : null;
        int breath = args.Contains("--telefon") ? Advisor.PhoneBreath : 0;

        bool unarmed = args.Contains("--utan-arme");
        int rush = int.Parse(Tournament.Option(args, "rusning") ?? "-1");
        bool withHero = args.Contains("--med-gubben");

        var data = Tournament.DataWith(args, dataDir);
        var sight = Tournament.Sight(args);
        var places = Tournament.Places(args);
        string advice = File.ReadAllText(Path.Combine(dataDir, "radgivare.json"));
        var map = MapDef.Parse(File.ReadAllText(Path.Combine(dataDir, "maps", mapId + ".json")));
        Console.WriteLine($"{matches} matcher på {map.Id}: den som följer råden mot en {Tournament.Name(level)} dator{(start == MatchStart.Quick ? ", snabbstart" : "")}{(breath > 0 ? ", råden i telefonens takt" : "")}{Tournament.SightName(sight, data)}{Tournament.PlacesName(places)}{Tournament.HousesName(args, data)}{(unarmed ? ", utan en enda soldat" : "")}{(rush >= 0 ? $", vakten rusar minut {rush}{(withHero ? " med gubben" : "")}" : "")}");
        var sw = Stopwatch.StartNew();
        var all = new Notes[matches];
        Parallel.For(0, matches, new ParallelOptions { MaxDegreeOfParallelism = Environment.ProcessorCount }, i => all[i] = Play(data, advice, map, seedFrom + i, level, start, breath, show && matches == 1, sight, places, utkik, unarmed, rush, withHero));

        foreach (var group in all.GroupBy(_ => "Båda lägren").Concat(all.GroupBy(n => n.Faction.ToString()).OrderByDescending(g => g.Key)))
        {
            var those = group.ToList();
            string When(Func<Notes, int> what) => those.Where(n => what(n) >= 0).Select(what).Order().ToList() is { Count: > 0 } times ? $"{times[times.Count / 2] / 60}:{times[times.Count / 2] % 60:00}" : "aldrig";
            string Share(Func<Notes, bool> which) => Tournament.Percent(those.Count(which), those.Count);
            Console.WriteLine();
            Console.WriteLine($"{group.Key}: vann {Share(n => n.Winner == 0)}, varav vid snåret {Share(n => n.Winner == 0 && n.AtThicket)}. Förlorade vid snåret {Share(n => n.Winner == 1 && n.AtThicket)}, " +
                $"med förråden {Share(n => n.Winner == 1 && !n.AtThicket)}. Snitt {those.Average(n => n.Minutes):F0} minuter.");
            Console.WriteLine($"  Hälften har första räfsan {When(n => n.Rake)}, och i snitt {those.Average(n => n.MenAt31):F1} man minut 31. Eget folk håller snåret från {When(n => n.OursHeld)} (i {Share(n => n.OursHeld >= 0)}), första burken {When(n => n.OursJar)}, den tionde {When(n => n.OursTen)}.");
            Console.WriteLine($"  Grannen står i snåret från {When(n => n.FoesThere)}, håller det från {When(n => n.FoesHeld)} och har sin första burk {When(n => n.FoesFirstJar)}. Hans klocka när vi först håller snåret: {When(n => n.OursHeld >= 0 ? n.ClockThen : -1)}.");
            var curve = Enumerable.Range(0, 8).Select(k => (Minute: 25 + 5 * k, Now: those.Where(n => n.Curve.Count > k).Select(n => n.Curve[k]).ToList())).Where(x => x.Now.Count >= those.Count / 4 && x.Now.Count > 0);
            Console.WriteLine("  Soldater, vi mot grannen (och våra hus): " + string.Join(", ", curve.Select(x => $"{x.Minute}: {x.Now.Average(c => c.Ours):F0} mot {x.Now.Average(c => c.Foes):F0} ({x.Now.Average(c => c.Houses):F0})")) + ".");
            WarNotes.Report(those.Select(n => n.War).ToList(), i => those[i].Me);
            Console.WriteLine($"  Varslet om första anfallet mot gården: {Notice(those, n => n.Warned)}.");
            string Between(Func<Notes, int> from, Func<Notes, int> to) => those.Where(n => from(n) >= 0 && to(n) >= from(n)).Select(n => to(n) - from(n)).Order().ToList() is { Count: > 0 } gaps ? $"{gaps[gaps.Count / 2] / 60}:{gaps[gaps.Count / 2] % 60:00}" : "-";
            int Stores(Notes n) => n.Winner == 1 && !n.AtThicket ? n.Warned : -1;
            Console.WriteLine($"  Matcher där vi blev av med ett förråd: {Share(n => n.FirstStore >= 0)}. Från första foten vid en dörr till det första förlorade huset {Between(n => n.FirstTry, n => n.FirstLost)}. I dem vi förlorade med förråden, från varslet till slutet {Between(Stores, n => n.End)}.");
            HeroNotes.Report(data, "datorns", those.Select(n => n.Foe).ToList());
            HeroNotes.Report(data, "nybörjarens", those.Select(n => n.Own).ToList());
            if (those.Any(n => n.Lookout >= 0))
                Console.WriteLine($"  Vedtraven vid landsvägen, {(utkik is { } tiles ? $"{tiles} rutor hemifrån" : "halvvägs till grannen")}, är klar {When(n => n.Lookout)} (i {Share(n => n.Lookout >= 0)}) och har en vedkastare {When(n => n.Worker)} (i {Share(n => n.Worker >= 0)}). Klar före första anfallet: {Tournament.Percent(those.Count(n => n.Hit >= 0 && n.Lookout >= 0), those.Count(n => n.Hit >= 0))}, och bemannad när varslet kom i {Tournament.Percent(those.Count(n => n.Hit >= 0 && n.Manned), those.Count(n => n.Hit >= 0))}. Tagen före det: {Share(n => n.LookoutLost)}. Utan den hade varslet i samma matcher kommit {Notice(those, n => n.Without)}.");
        }
        Console.WriteLine();
        Console.WriteLine($"{matches} matcher på {sw.Elapsed.TotalSeconds:F0} s");
        return 0;
    }

    private static Notes Play(GameData data, string advice, MapDef map, int index, Difficulty level, MatchStart start, int breath, bool show, SightRule sight, PlaceRule places, int? utkik, bool unarmed, int rush, bool withHero)
    {
        var ours = index % 2 == 0 ? Faction.Torpet : Faction.Storgarden;
        // Nybörjaren är alltid spelare noll, och kartans platser byts varannan omgång om två.
        bool east = index / 2 % 2 == 1;
        var player = new PlayerSetup(ours, false);
        var foe = new PlayerSetup(ours == Faction.Torpet ? Faction.Storgarden : Faction.Torpet, true, null, level);
        byte me = (byte)(east ? 1 : 0), other = (byte)(1 - me);
        var setup = MatchSetup.OnMap((ulong)(1958_07_14 + index), map, data, east ? foe : player, east ? player : foe) with { Start = start, Sight = sight, Places = places };
        var s = GameState.NewMatch(setup);
        var newcomer = new AdvicePlayer(data, advice, ours, me, start, sight: sight, places: places, gang: GameState.GangFor(places, map.Starts.Length)) { Breath = breath, LookoutTiles = utkik };
        var notes = new Notes { Faction = ours, Me = me };
        var heroes = new HeroNotes[2];
        (heroes[me], heroes[other]) = (notes.Own, notes.Foe);
        int heard = 0;
        var lookout = new Lookout(me);
        for (int minute = 0; minute < 120 && s.Winner < 0; minute++)
        {
            for (int t = 0; t < 60 * GameState.TicksPerSecond && s.Winner < 0; t++)
            {
                var commands = newcomer.Next(s);
                if (show)
                {
                    for (; heard < newcomer.Heard.Count; heard++) Console.WriteLine($"{Time(newcomer.Heard[heard].Tick)} \"{newcomer.Heard[heard].Text}\"");
                    foreach (var c in commands.Where(c => c.Type != Hallonkriget.Sim.Commands.CommandType.PlanPath)) Console.WriteLine($"{Time(c.Tick)}    {c.Type} {Name(data, s, c)}");
                }
                if (unarmed) commands.RemoveAll(c => c.Type is Hallonkriget.Sim.Commands.CommandType.OrderUnits or Hallonkriget.Sim.Commands.CommandType.Equip);
                if (rush >= 0 && s.TickCount >= rush * 600 && s.TickCount < (rush + 10) * 600) Rush(s, me, commands, withHero);
                s.Tick(commands);
                HeroNotes.Listen(s, heroes);
                notes.War.Listen(s);
                if (t % GameState.TicksPerSecond != 0) continue;
                int second = s.TickCount / GameState.TicksPerSecond;
                foreach (var e in s.Events)
                {
                    if (e.Building < 0 || s.Buildings[e.Building].Owner != me) continue;
                    if (e.Kind == GameEventKind.CaptureStarted && notes.FirstTry < 0) notes.FirstTry = second;
                    if (e.Kind != GameEventKind.Taken) continue;
                    if (notes.FirstLost < 0) notes.FirstLost = second;
                    if (notes.FirstStore < 0 && s.Buildings[e.Building].Def.IsStorage) notes.FirstStore = second;
                }
                if (notes.Hit < 0)
                {
                    if (lookout.Update(s, Lookout.Approaching(s, me)) is not null && notes.Warned < 0) notes.Warned = second;
                    int post = s.Buildings.FirstOrDefault(b => b.Owner == me && s.IsLookout(b.Def))?.Id ?? -1;
                    if (post >= 0)
                    {
                        if (notes.Lookout < 0 && s.Buildings[post].Stage == Hallonkriget.Sim.Buildings.BuildingStage.Done) notes.Lookout = second;
                        if (notes.Worker < 0 && s.Buildings[post].HasWorker) notes.Worker = second;
                        notes.LookoutLost |= s.Buildings[post].IsTaken || s.Buildings[post].Stage == Hallonkriget.Sim.Buildings.BuildingStage.Ruined;
                    }
                    if (notes.Without < 0 && s.Groups.Any(g => s.IsApproaching(g, me) && IsSeen(s, me, g, post))) notes.Without = second;
                    // Hur det var när grannen kom i närheten: vedkastaren kan vara hemma och äta.
                    if (notes.Warned < 0) notes.Manned = post >= 0 && s.Buildings[post].HasWorker;
                    if (Tournament.IsHit(s, me, post)) notes.Hit = second;
                }
                if (notes.Rake < 0 && s.Players[me].Equipped[data.Unit("rafsbrigaden").Index] > 0) notes.Rake = second;
                if (notes.FoesThere < 0 && s.People.Any(p => p.Owner == other && p.Role == PersonRole.Soldier && p.Unit >= 0 && data.Units[p.Unit].TakesHouses && s.IsAtThicket(p.Tile))) notes.FoesThere = second;
                if (notes.FoesHeld < 0 && s.ThicketHolder == other) notes.FoesHeld = second;
                if (notes.OursHeld < 0 && s.ThicketHolder == me) (notes.OursHeld, notes.ClockThen) = (second, s.Players[other].ThicketTicks / GameState.TicksPerSecond);
                if (notes.FoesFirstJar < 0 && s.JarsMade(other) > 0) notes.FoesFirstJar = second;
                if (notes.OursJar < 0 && s.JarsMade(me) > 0) notes.OursJar = second;
                if (notes.OursTen < 0 && s.JarsMade(me) >= data.Thicket!.Jars) notes.OursTen = second;
                if (second == 31 * 60) notes.MenAt31 = s.ArmySize(me);
            }
            if (show && (minute + 1) % 2 == 0)
                Console.WriteLine($"{minute + 1,3} | hus {s.Buildings.Count(b => b.Owner == me && b.Stage == Hallonkriget.Sim.Buildings.BuildingStage.Done)} folk {s.People.Count(p => p.Owner == me)} armé {s.ArmySize(me)} mot {s.ArmySize(other)}, burkar {s.JarsMade(me)} mot {s.JarsMade(other)}, " +
                    $"klockor {s.Players[me].ThicketTicks / 600.0:F1} mot {s.Players[other].ThicketTicks / 600.0:F1}, brädor {s.Stored(me, data.GoodIndex("brador"))} kaffe {s.Stored(me, data.GoodIndex("kaffe"))} verktyg {s.Stored(me, data.GoodIndex("verktyg"))}, sängar {s.Beds(me)}, sten {s.Stored(me, data.GoodIndex("sten"))}, " +
                    $"rekryter {s.People.Count(p => p.Owner == me && p.Role == PersonRole.Recruit)}, i logen {string.Join(" ", s.Buildings.Where(b => b.Owner == me && b.Def.Barracks).Select(b => $"{b.InputCount(data.GoodIndex("rafsa"))} räfsor kö {string.Join("+", b.Orders.Select(o => $"{o.Count} {data.Units[o.Unit].Id}"))}"))}, " +
                    $"skolan {string.Join(",", s.Buildings.Where(b => b.Owner == me && b.Def.School is not null).SelectMany(b => b.TrainingQueue).Select(q => q.Id))}. {newcomer.Doing}");
            notes.Minutes = minute + 1;
            if (minute >= 24 && (minute + 1) % 5 == 0) notes.Curve.Add((s.ArmySize(me), s.ArmySize(other), s.Buildings.Count(b => b.Owner == me && b.Stage == Hallonkriget.Sim.Buildings.BuildingStage.Done)));
        }
        notes.War.End();
        notes.Winner = s.Winner < 0 ? -1 : s.Winner == me ? 0 : 1;
        notes.AtThicket = s.WonAtThicket;
        notes.End = s.TickCount / GameState.TicksPerSecond;
        return notes;
    }

    /// <summary>Den som inte följer råden utan går rakt på grannens stuga med det som står vid dörren. En ny order var femte sekund räcker.</summary>
    private static void Rush(GameState s, byte me, List<Hallonkriget.Sim.Commands.Command> commands, bool withHero)
    {
        commands.RemoveAll(c => c.Type == Hallonkriget.Sim.Commands.CommandType.MoveGroup);
        if (s.TickCount % 50 != 0) return;
        var home = s.Buildings.First(b => b.Owner != me);
        if (home.IsTaken) return;
        foreach (var g in s.Groups)
        {
            if (g.Owner != me || g.IsEmpty || (g.Order == GroupOrder.AttackBuilding && g.Target == home.Id)) continue;
            if (!withHero && s.HeroOf(me)?.Group == g.Id) continue;
            commands.Add(new Hallonkriget.Sim.Commands.Command(s.TickCount, me, Hallonkriget.Sim.Commands.CommandType.AttackBuilding, g.Id, home.Id));
        }
    }

    /// <summary>
    /// Hur långt före det första slaget varslet kom. Andelarna säger mer än mitten: Torpet får ofta över en minut och Storgården ofta tolv
    /// sekunder, och då hoppar mitten efter vilka matcher som råkar vara med.
    /// </summary>
    private static string Notice(List<Notes> those, Func<Notes, int> warned)
    {
        var hit = those.Where(n => n.Hit >= 0).ToList();
        var seconds = hit.Where(n => warned(n) >= 0).Select(n => n.Hit - warned(n)).Order().ToList();
        if (seconds.Count == 0) return "inget anfall";
        string AtLeast(int least) => Tournament.Percent(seconds.Count(n => n >= least), hit.Count);
        return $"{seconds[seconds.Count / 2]} sekunder före det första slaget i hälften av de {hit.Count} matcher där grannen kom (en fjärdedel under {seconds[seconds.Count / 4]}), minst 15 sekunder i {AtLeast(15)}, 20 i {AtLeast(20)} och 30 i {AtLeast(30)}";
    }

    /// <summary>Syns gruppen för folket, Sixten eller Major och husen, utom det ena? Som sim/Sight, men så att en utkik kan tas bort i tanken.</summary>
    private static bool IsSeen(GameState s, byte me, Group g, int except)
    {
        if (s.Sight == SightRule.All) return true;
        var rules = s.Data.Sight!;
        foreach (var p in s.People)
        {
            if (p.Group != g.Id || p.Owner != g.Owner) continue;
            var at = p.Tile;
            bool Near(TilePoint from, int width, int height, int tiles)
            {
                int x = Math.Max(0, Math.Max(from.X - at.X, at.X - (from.X + width - 1))), y = Math.Max(0, Math.Max(from.Y - at.Y, at.Y - (from.Y + height - 1)));
                return x * x + y * y <= tiles * tiles + tiles;
            }
            if (s.People.Any(o => o.Owner == me && !o.Inside && Near(o.Tile, 1, 1, rules.People))) return true;
            if (s.Buildings.Any(b => b.Owner == me && b.Id != except && b.Stage == Hallonkriget.Sim.Buildings.BuildingStage.Done && !b.IsTaken && !b.Def.IsWall && Near(b.Origin, b.Def.Width, b.Def.Height, s.SightOf(b)))) return true;
            if (s.ScoutOf(me) is { } scout && Near(scout.Tile, 1, 1, rules.Scouts)) return true;
        }
        return false;
    }

    private static string Time(int tick) => $"{tick / 600,3}:{tick / 10 % 60:00}";

    private static string Name(GameData data, GameState s, Hallonkriget.Sim.Commands.Command c) => c.Type switch
    {
        Hallonkriget.Sim.Commands.CommandType.PlaceBuilding => data.Buildings[c.A].Id,
        Hallonkriget.Sim.Commands.CommandType.Train => data.Professions[c.B].Id,
        Hallonkriget.Sim.Commands.CommandType.SelectRecipe => c.B < 0 ? "turas om" : data.Goods[s.Buildings[c.A].Def.Recipes[c.B].Out[0].Good].Id,
        Hallonkriget.Sim.Commands.CommandType.OrderUnits => $"{c.C} {data.Units[c.B].Id}",
        _ => $"{c.A} {c.B} {c.C}",
    };
}
