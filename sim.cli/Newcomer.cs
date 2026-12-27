using System.Diagnostics;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Advice;
using Hallonkriget.Sim.Ai;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Events;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.People;

/// <summary>
/// En låtsad nybörjare (sim/Ai/AdvicePlayer.cs) mot datorn: den som gör vad rådgivaren säger, i den ordning han säger det. Svarar på
/// om det räcker för att vinna ibland, och om det kommer folk till hallonsnåret innan grannens klocka har gått länge.
///
///   dotnet run --project sim.cli -c Release -- nyborjare [matcher] [svårighet] [--karta=grannarna] [--snabb] [--fro=0] [--visa] [--telefon]
///
/// Med --telefon kommer råden i telefonens takt: först när det förra har varit borta i tio sekunder. --regel=60f120d3 provar en annan regel
/// för hur hus tas (Taking.cs), och --utan-arme låter nybörjaren bygga vidare utan att någonsin rusta en soldat.
/// </summary>
public static class Newcomer
{
    /// <summary>Tider i sekunder, -1 när det aldrig hände.</summary>
    private sealed class Notes
    {
        public Faction Faction;
        public int Winner = -1, Minutes, Rake = -1, MenAt31, FoesThere = -1, FoesHeld = -1, OursHeld = -1, ClockThen, FoesFirstJar = -1, OursJar = -1, OursTen = -1;
        /// <summary>Då utkiken varslade första gången, grannen ställde sig vid första dörren, tog det första huset och det första förrådet, och matchens slut.</summary>
        public int Warned = -1, FirstTry = -1, FirstLost = -1, FirstStore = -1, End;
        public bool AtThicket;
        /// <summary>Soldaterna var femte minut från minut 25, våra och grannens.</summary>
        public readonly List<(int Ours, int Foes, int Houses)> Curve = new();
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
        int breath = args.Contains("--telefon") ? Advisor.PhoneBreath : 0;
        var rule = Tournament.Option(args, "regel") is { } text ? TakingRule.Parse(text) : null;
        bool unarmed = args.Contains("--utan-arme");

        var data = GameData.FromFiles(name => File.ReadAllText(Path.Combine(dataDir, name)));
        string advice = File.ReadAllText(Path.Combine(dataDir, "radgivare.json"));
        var map = MapDef.Parse(File.ReadAllText(Path.Combine(dataDir, "maps", mapId + ".json")));
        Console.WriteLine($"{matches} matcher på {map.Id}: den som följer råden mot en {Tournament.Name(level)} dator{(start == MatchStart.Quick ? ", snabbstart" : "")}{(breath > 0 ? ", råden i telefonens takt" : "")}{(rule is null ? "" : $", hus tas med regeln {rule.Text}")}{(unarmed ? ", utan en enda soldat" : "")}");
        var sw = Stopwatch.StartNew();
        var all = new Notes[matches];
        Parallel.For(0, matches, i => all[i] = Play(data, advice, map, seedFrom + i, level, start, breath, show && matches == 1, rule, unarmed));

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
            string Between(Func<Notes, int> from, Func<Notes, int> to) => those.Where(n => from(n) >= 0 && to(n) >= from(n)).Select(n => to(n) - from(n)).Order().ToList() is { Count: > 0 } gaps ? $"{gaps[gaps.Count / 2] / 60}:{gaps[gaps.Count / 2] % 60:00}" : "-";
            Console.WriteLine($"  Matcher där vi blev av med ett förråd: {Share(n => n.FirstStore >= 0)}. Utkiken varslar {When(n => n.Warned)}. Från varslet till det första förlorade huset {Between(n => n.Warned, n => n.FirstLost)}, från första foten vid en dörr till det {Between(n => n.FirstTry, n => n.FirstLost)}, " +
                $"och från det till slutet, i dem vi förlorade med förråden, {Between(n => n.Winner == 1 && !n.AtThicket ? n.FirstLost : -1, n => n.End)}. Från varslet till slutet i dem {Between(n => n.Winner == 1 && !n.AtThicket ? n.Warned : -1, n => n.End)}.");
            var curve = Enumerable.Range(0, 8).Select(k => (Minute: 25 + 5 * k, Now: those.Where(n => n.Curve.Count > k).Select(n => n.Curve[k]).ToList())).Where(x => x.Now.Count >= those.Count / 4 && x.Now.Count > 0);
            Console.WriteLine("  Soldater, vi mot grannen (och våra hus): " + string.Join(", ", curve.Select(x => $"{x.Minute}: {x.Now.Average(c => c.Ours):F0} mot {x.Now.Average(c => c.Foes):F0} ({x.Now.Average(c => c.Houses):F0})")) + ".");
        }
        Console.WriteLine();
        Console.WriteLine($"{matches} matcher på {sw.Elapsed.TotalSeconds:F0} s");
        return 0;
    }

    private static Notes Play(GameData data, string advice, MapDef map, int index, Difficulty level, MatchStart start, int breath, bool show, TakingRule? rule, bool unarmed)
    {
        var ours = index % 2 == 0 ? Faction.Torpet : Faction.Storgarden;
        // Nybörjaren är alltid spelare noll, och kartans platser byts varannan omgång om två.
        bool east = index / 2 % 2 == 1;
        var player = new PlayerSetup(ours, false);
        var foe = new PlayerSetup(ours == Faction.Torpet ? Faction.Storgarden : Faction.Torpet, true, null, level);
        byte me = (byte)(east ? 1 : 0), other = (byte)(1 - me);
        var setup = MatchSetup.OnMap((ulong)(1958_07_14 + index), map, data, east ? foe : player, east ? player : foe) with { Start = start };
        var s = GameState.NewMatch(setup);
        var newcomer = new AdvicePlayer(data, advice, ours, me, start) { Breath = breath };
        var notes = new Notes { Faction = ours };
        var pace = rule is null ? null : new TakingPace(rule, s);
        var lookout = new Lookout(me);
        int heard = 0;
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
                if (pace is null) s.Tick(commands);
                else pace.Tick(commands);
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
                if (notes.Warned < 0 && lookout.Update(s, Lookout.Approaching(s, me)) is { Army.ToThicket: false }) notes.Warned = second;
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
        notes.End = s.TickCount / GameState.TicksPerSecond;
        notes.Winner = s.Winner < 0 ? -1 : s.Winner == me ? 0 : 1;
        notes.AtThicket = s.WonAtThicket;
        return notes;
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
