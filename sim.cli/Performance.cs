using System.Collections.Concurrent;
using System.Diagnostics;
using System.Runtime;
using Hallonkriget.Game.Net;
using Hallonkriget.Game.Ui;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Advice;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Campaign;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.People;
using Replay = Hallonkriget.Sim.Replay.Replay;

/// <summary>
/// Vad spelet kostar, för den som ska göra det fortare. Mät före och efter varje ändring, på en dator där inget annat går:
///
///   dotnet run --project sim.cli -c Release -- prestanda                          allt nedan, med de vanliga värdena
///   dotnet run --project sim.cli -c Release -- prestanda tick hallonbacken 120    tid per tick och per del av ticket, dator mot dator
///   dotnet run --project sim.cli -c Release -- prestanda strid 60                 sextio soldater mot sextio
///   dotnet run --project sim.cli -c Release -- prestanda vag grannarna 80         vad ett tick kostar med så många planerade stigrutor, och utan
///   dotnet run --project sim.cli -c Release -- prestanda ladda hallonbacken       spara, ladda och repriskontrollen efter 30, 60 och 120 minuter
///   dotnet run --project sim.cli -c Release -- prestanda start                    speldatan och en ny match i ett nytt program
///   dotnet run --project sim.cli -c Release -- prestanda summor > fore.txt        kontrollsummor ur 25 matcher och uppdrag, för att se att inget har ändrats
///
/// --sikt=ser mäter ticken med valet Bara det man ser. --fro=7 väljer frö och --varv=3 hur många gånger matchen spelas. Varje tick räknas med sitt bästa varv: matchen är
/// densamma varje gång, så det som skiljer är vad datorn gjorde vid sidan av. Allt går på en tråd och med samma
/// skräpsamlare som i spelet.
/// </summary>
public static class Performance
{
    public static int Run(string[] args, string dataDir)
    {
        // sim.cli har serverns skräpsamlare, för att spela hundratals matcher på en gång. Spelet har den vanliga.
        if (GCSettings.IsServerGC && args.FirstOrDefault() != "summor") return Again(args);

        var data = GameData.FromFiles(name => File.ReadAllText(Path.Combine(dataDir, name)));
        MapDef Map(string id) => MapDef.Parse(File.ReadAllText(Path.Combine(dataDir, "maps", id + ".json")));
        var words = args.Where(a => !a.StartsWith("--")).ToArray();
        string what = words.Length > 0 ? words[0] : "allt";
        string Word(int i, string otherwise) => words.Length > i ? words[i] : otherwise;
        ulong seed = ulong.Parse(Tournament.Option(args, "fro") ?? "6");
        int laps = int.Parse(Tournament.Option(args, "varv") ?? "3");

        if (what is "allt" or "start") Start(args);
        if (what == "start-inne") StartInside(dataDir, Word(1, "hallonbacken"));
        if (what == "ladda-inne") LoadInside(data, Word(1, ""));
        if (what is "allt" or "strid") Battle(data, Map("slatten"), what == "allt" ? 60 : int.Parse(Word(1, "60")), laps);
        if (what is "allt" or "tick") Ticks(data, Map(what == "allt" ? "hallonbacken" : Word(1, "hallonbacken")), what == "allt" ? 120 : int.Parse(Word(2, "120")), seed, laps, Tournament.Sight(args), Tournament.Places(args));
        if (what == "vag") Road(data, Map(Word(1, "grannarna")), int.Parse(Word(2, "80")), seed, laps);
        if (what is "allt" or "ladda") SaveAndLoad(data, dataDir, Map(what == "allt" ? "hallonbacken" : Word(1, "hallonbacken")), seed, what == "allt" ? 120 : int.Parse(Word(2, "120")));
        if (what == "summor") Checksums(data, Map, name => File.ReadAllText(Path.Combine(dataDir, name)), int.Parse(Word(1, "3")), int.Parse(Word(2, "90")), Tournament.Places(args));
        return 0;
    }

    /// <summary>Samma sak i ett nytt program med spelets skräpsamlare.</summary>
    private static int Again(string[] args)
    {
        using var process = Process.Start(Itself(new[] { "prestanda" }.Concat(args)))!;
        process.WaitForExit();
        return process.ExitCode;
    }

    private static ProcessStartInfo Itself(IEnumerable<string> args)
    {
        // Under "dotnet run" är det här programmet sim.cli, och under "dotnet sim.cli.dll" är det dotnet.
        string self = Environment.ProcessPath!;
        var info = new ProcessStartInfo(self);
        if (Path.GetFileNameWithoutExtension(self) == "dotnet") info.ArgumentList.Add(typeof(Performance).Assembly.Location);
        foreach (var a in args) info.ArgumentList.Add(a);
        info.Environment["DOTNET_gcServer"] = "0";
        return info;
    }

    // ---- Ticken ----

    private static readonly string[] PartNames = { "kommandon", "folk", "spejare", "produktion", "leveranser", "humör", "strid", "platserna", "snåret", "dator", "uppdrag", "sikt" };

    /// <summary>Tar tid på delarna av ett tick. Sökvägarna ligger inne i de andra delarna och räknas för sig också.</summary>
    private sealed class Meter : ITickMeter
    {
        public readonly long[] Parts = new long[PartNames.Length];
        public long Paths, Searches, Visited;
        private long _last, _path;

        public void Begin()
        {
            Array.Clear(Parts);
            Paths = Searches = Visited = 0;
            _last = Stopwatch.GetTimestamp();
        }

        public void Done(TickPart part)
        {
            long now = Stopwatch.GetTimestamp();
            Parts[(int)part] += now - _last;
            _last = now;
        }

        public void PathBegins() => _path = Stopwatch.GetTimestamp();

        public void PathEnds(int visited)
        {
            Paths += Stopwatch.GetTimestamp() - _path;
            Searches++;
            Visited += visited;
        }
    }

    /// <summary>Vad varje tick i en körning kostade, i Stopwatch-steg. Den bästa av flera körningar per tick.</summary>
    private sealed class Costs
    {
        public readonly long[] Total;
        public readonly long[][] Parts;
        public readonly long[] Paths, Searches, Visited, Bytes;

        public Costs(int ticks)
        {
            Total = new long[ticks];
            Array.Fill(Total, long.MaxValue);
            Parts = Enumerable.Range(0, PartNames.Length).Select(_ => { var a = new long[ticks]; Array.Fill(a, long.MaxValue); return a; }).ToArray();
            Paths = new long[ticks];
            Array.Fill(Paths, long.MaxValue);
            (Searches, Visited, Bytes) = (new long[ticks], new long[ticks], new long[ticks]);
        }

        public void Tick(GameState state, Meter meter, IReadOnlyList<Command> commands, int i)
        {
            long bytes = GC.GetAllocatedBytesForCurrentThread(), before = Stopwatch.GetTimestamp();
            meter.Begin();
            state.Tick(commands);
            long took = Stopwatch.GetTimestamp() - before;
            Total[i] = Math.Min(Total[i], took);
            for (int p = 0; p < Parts.Length; p++) Parts[p][i] = Math.Min(Parts[p][i], meter.Parts[p]);
            Paths[i] = Math.Min(Paths[i], meter.Paths);
            (Searches[i], Visited[i], Bytes[i]) = (meter.Searches, meter.Visited, GC.GetAllocatedBytesForCurrentThread() - bytes);
        }

        /// <summary>De dyraste ticken, och vad som kostade i dem. Det är de som hackar.</summary>
        public void ShowWorst(int count)
        {
            int over = Total.Count(t => Micro(t) > 4000);
            Console.WriteLine($"Dyrare än 4 ms, en fjärdedel av en bildruta: {over} tick av {Total.Length}. De dyraste:");
            foreach (int i in Enumerable.Range(0, Total.Length).OrderByDescending(i => Total[i]).Take(count))
            {
                var parts = Enumerable.Range(0, Parts.Length).OrderByDescending(p => Parts[p][i]).Take(2).Select(p => $"{PartNames[p]} {Micro(Parts[p][i]):F0}");
                Console.WriteLine($"  tick {i,6} (minut {i / 600,3}): {Micro(Total[i]),6:F0}, varav {string.Join(", ", parts)}; {Searches[i]} sökvägar {Micro(Paths[i]):F0}, {Visited[i]} rutor");
            }
        }

        public static string Header => $"{"",-14}{"medel",8}{"99 %",8}{"värst",8}  {string.Join("", PartNames.Select(n => $"{n,11}"))}{"sökvägar",11}{"antal",8}{"rutor",8}{"byte",9}";

        /// <summary>En rad för ticken från och med from till to: medel, 99:e percentilen och det värsta, och medel per del.</summary>
        public string Line(string name, int from, int to)
        {
            var sorted = Total[from..to];
            Array.Sort(sorted);
            string Mean(long[] values) => $"{Micro(values.AsSpan(from, to - from).ToArray().Average()),11:F1}";
            double Count(long[] values) => values.AsSpan(from, to - from).ToArray().Average();
            return $"{name,-14}{Micro(sorted.Average()),8:F0}{Micro(sorted[(int)((sorted.Length - 1) * 0.99)]),8:F0}{Micro(sorted[^1]),8:F0}  {string.Join("", Parts.Select(Mean))}{Mean(Paths)}{Count(Searches),8:F2}{Count(Visited),8:F0}{Count(Bytes),9:F0}";
        }
    }

    private static double Micro(double ticks) => ticks * 1_000_000 / Stopwatch.Frequency;
    private static double Milli(long ticks) => ticks * 1000.0 / Stopwatch.Frequency;

    private static MatchSetup Computers(MapDef map, GameData data, ulong seed) =>
        MatchSetup.OnMap(seed, map, data, map.Starts.Select((_, i) => new PlayerSetup(i % 2 == 0 ? Faction.Torpet : Faction.Storgarden, true)).ToArray());

    private static string Size(GameState s) =>
        $"{s.People.Count} personer, {s.Buildings.Count} hus, {s.Groups.Count} grupper ({s.Groups.Count(g => !g.IsEmpty)} levande), {s.Deliveries.Count} leveranser";

    private static void Ticks(GameData data, MapDef map, int minutes, ulong seed, int laps, SightRule sight = SightRule.All, PlaceRule places = PlaceRule.None)
    {
        int ticks = minutes * 60 * GameState.TicksPerSecond;
        var costs = new Costs(ticks);
        var none = Array.Empty<Command>();
        var notes = new List<string>();
        long hashed = long.MaxValue;
        for (int lap = 0; lap < laps; lap++)
        {
            var state = GameState.NewMatch(Computers(map, data, seed) with { Sight = sight, Places = places });
            var meter = new Meter();
            state.Meter = meter;
            for (int i = 0; i < ticks; i++)
            {
                costs.Tick(state, meter, none, i);
                if (lap == 0 && (i + 1) % (ticks / 4) == 0)
                    notes.Add($"minut {(i + 1) / 600}: {Size(state)}{(state.Winner >= 0 ? $", vunnen av {state.Winner}" : "")}");
            }
            for (int k = 0; k < 50; k++)
            {
                long before = Stopwatch.GetTimestamp();
                state.Hash();
                hashed = Math.Min(hashed, Stopwatch.GetTimestamp() - before);
            }
            if (lap == laps - 1) notes.Add($"kontrollsumma {state.Hash():x16}");
        }
        Console.WriteLine();
        Console.WriteLine($"Ett tick på {map.Id}, {map.Starts.Length} gårdar, frö {seed}, bästa av {laps} varv. Mikrosekunder; delarna är medel. Ett tick får ta 100 000 (50 000 i dubbel hastighet), en bildruta är 16 700.");
        Console.WriteLine(Costs.Header);
        for (int q = 0; q < 4; q++) Console.WriteLine(costs.Line($"minut {minutes * q / 4}–{minutes * (q + 1) / 4}", ticks * q / 4, ticks * (q + 1) / 4));
        Console.WriteLine(costs.Line("hela", 0, ticks));
        costs.ShowWorst(12);
        Console.WriteLine($"Hash() när matchen är slut: {Micro(hashed):F0}");
        foreach (var n in notes) Console.WriteLine("  " + n);
    }

    /// <summary>
    /// Samma match två gånger, dator mot dator i en halvtimme. I den ena lägger den första gården sedan ut en lång väg, närmast sitt förråd
    /// först, och en minut till får gå i båda: skillnaden är vad hantlangarna kostar när de letar och går dit.
    /// </summary>
    private static void Road(GameData data, MapDef map, int tiles, ulong seed, int laps)
    {
        const int Start = 30 * 600, Ticks = 600;
        Costs without = new(Ticks), with = new(Ticks);
        string left = "";
        // Första varvet värmer upp koden
        for (int lap = 0; lap < laps + 1; lap++)
        foreach (var (costs, lays) in new[] { (without, false), (with, true) })
        {
            var state = GameState.NewMatch(Computers(map, data, seed));
            var meter = new Meter();
            for (int i = 0; i < Start; i++) state.Tick(Array.Empty<Command>());
            state.Meter = meter;
            var road = new List<Command>();
            if (lays)
            {
                var home = state.Buildings.First(b => b.Owner == 0 && b.Def.IsStorage).Entrance;
                var free = from y in Enumerable.Range(0, state.Map.Height)
                           from x in Enumerable.Range(0, state.Map.Width)
                           let p = new TilePoint(x, y)
                           where state.Map.CanLayPath(p) && state.Map.PathAt(p) == PathState.None && (state.Map.OwnerAt(p) == GameMap.NoOwner || state.Map.OwnerAt(p) == 0)
                           orderby Math.Abs(p.X - home.X) + Math.Abs(p.Y - home.Y), y, x
                           select p;
                road.AddRange(free.Take(tiles).Select(p => new Command(Start, 0, CommandType.PlanPath, p.X, p.Y)));
            }
            var into = lap == 0 ? new Costs(Ticks) : costs;
            for (int i = 0; i < Ticks; i++) into.Tick(state, meter, i == 0 ? road : Array.Empty<Command>(), i);
            if (lays) left = $"{road.Count} rutor lagda, {road.Count(c => state.Map.PathAt(new TilePoint(c.A, c.B)) == PathState.Planned)} är kvar att trampa efter en minut";
        }
        Console.WriteLine($"En minut på {map.Id} från minut 30, frö {seed}, bästa av {laps} varv, i mikrosekunder. {left}.");
        Console.WriteLine(Costs.Header);
        Console.WriteLine(without.Line("utan väg", 0, Ticks));
        Console.WriteLine(with.Line("med väg", 0, Ticks));
    }

    /// <summary>Lika många av fem enheter mot varandra, mitt på en stor karta, tills det har gått tre minuter.</summary>
    private static void Battle(GameData data, MapDef map, int each, int laps)
    {
        const int Ticks = 1800;
        var costs = new Costs(Ticks);
        string end = "";
        string[][] units = { new[] { "rafsbrigaden", "hogaffelgardet", "slangbellepojkarna", "honschocktruppen", "gasskvadronen" },
            new[] { "rafsbrigaden", "hogaffelgardet", "flaskkavalleriet", "slangbellepojkarna", "traktorn" } };
        // Första varvet värmer upp koden och räknas inte.
        for (int lap = 0; lap <= Math.Max(laps, 5); lap++)
        {
            var state = GameState.NewMatch(MatchSetup.OnMap(1958, map, data, (Faction.Torpet, false), (Faction.Storgarden, false)));
            for (int side = 0; side < 2; side++)
                for (int k = 0; k < each; k++)
                {
                    var wanted = new TilePoint(map.Width / 2 + (side == 0 ? -9 - k % 5 : 9 + k % 5), map.Height / 2 - each / 10 + k / 5);
                    var tile = state.Map.AllTiles().Where(t => state.Map.IsWalkable(t, MoveClass.Vehicle)).MinBy(t => Math.Abs(t.X - wanted.X) + Math.Abs(t.Y - wanted.Y));
                    state.SpawnSoldier((byte)side, data.Unit(units[side][k * 5 / each]), tile);
                }
            var none = Array.Empty<Command>();
            for (int i = 0; i < 5; i++) state.Tick(none);
            var commands = state.Groups.Where(g => !g.IsEmpty).Select(g => new Command(state.TickCount, g.Owner, CommandType.AttackGroup, g.Id,
                state.Groups.Where(o => o.Owner != g.Owner && !o.IsEmpty).MinBy(o => Math.Abs(o.Anchor.Y - g.Anchor.Y))!.Id)).ToList();
            var meter = new Meter();
            state.Meter = meter;
            var into = lap == 0 ? new Costs(Ticks) : costs;
            for (int i = 0; i < Ticks; i++) into.Tick(state, meter, i == 0 ? commands : none, i);
            end = $"förluster {state.Players[0].SoldiersLost} och {state.Players[1].SoldiersLost}, kontrollsumma {state.Hash():x16}";
        }
        Console.WriteLine();
        Console.WriteLine($"Strid, {each} mot {each} på {map.Id}, tre minuter. Mikrosekunder.");
        Console.WriteLine(Costs.Header);
        for (int m = 0; m < 3; m++) Console.WriteLine(costs.Line($"minut {m + 1}", m * 600, (m + 1) * 600));
        Console.WriteLine("  " + end);
    }

    // ---- Spara och ladda ----

    /// <summary>Rådgivaren som i spelet, se AdvisorCorner.AdvisorFor.</summary>
    private static Advisor AdvisorFor(GameState state, string dataDir)
    {
        string file = File.ReadAllText(Path.Combine(dataDir, "radgivare.json"));
        var faction = state.Players[0].Faction;
        return new Advisor(AdvisorLines.Parse(file, faction), 0) { Lessons = Lesson.ParseMatch(file, faction, state.Data, state.Start, places: state.PlaceRule), Firsts = new FirstTimes(file, faction, 0) };
    }

    /// <summary>
    /// Sparar och laddar som LocalMatch, med SaveFile. "skriva av" är den del av att spara som matchen måste stå still för. "ladda" är med uppvärmd kod och "första gången" i ett nystartat program,
    /// som när någon fortsätter gårdagens match. "spela upp" är det som händer med en sparfil från ett annat bygge.
    /// </summary>
    private static void SaveAndLoad(GameData data, string dataDir, MapDef map, ulong seed, int last)
    {
        var setup = Computers(map, data, seed);
        var state = GameState.NewMatch(setup);
        var replay = Replay.For(setup);
        var moment = new SaveFile.Moment(state, new MatchMemory(state, 0), AdvisorFor(state, dataDir));
        var none = Array.Empty<Command>();
        string path = Path.GetTempFileName();
        Console.WriteLine();
        Console.WriteLine($"Spara och ladda på {map.Id}, {map.Starts.Length} gårdar, frö {seed}. Millisekunder.");
        Console.WriteLine($"{"",-12}{"skriva av",10}{"spara",8}{"fil, kB",9}{"ladda",9}{"första gången",15}{"spela upp",11}{"varav kontrollsummor",22}{"matchen i minnet, MB",22}");
        foreach (int minute in new[] { 30, 60, 120 }.Where(m => m <= last))
        {
            while (state.TickCount < minute * 600)
            {
                replay.Record(state.TickCount, none);
                state.Tick(none);
                replay.AfterTick(state);
                moment.Memory.Update(state);
                if (!state.Players[0].Defeated) moment.Advisor.Update(state);
            }
            byte[] file = Array.Empty<byte>();
            long save = Best(5, () => file = SaveFile.Write(replay, moment));
            long take = Best(5, () => SaveFile.Take(replay, moment));

            long kept = GC.GetTotalMemory(true);
            var loaded = SaveFile.Read(file, data).Moment;
            kept = GC.GetTotalMemory(true) - kept;
            if (loaded?.State.Hash() != state.Hash()) Console.WriteLine("FEL: den laddade matchen är en annan");
            long load = Best(5, () => loaded = SaveFile.Read(file, data).Moment);

            File.WriteAllBytes(path, file);
            double first = Enumerable.Range(0, 5).Min(_ => double.Parse(Ask("ladda-inne", path)));

            long before = Stopwatch.GetTimestamp();
            var played = PlayFromStart(Replay.FromBytes(file), data, dataDir);
            long play = Stopwatch.GetTimestamp() - before;
            if (played.Hash() != state.Hash()) Console.WriteLine("FEL: den uppspelade matchen är en annan");
            // Kontrollsummorna: en för var hundrade tick, och de blir dyrare ju mer som finns på kartan. Här är alla som den sista.
            long check = Best(20, () => state.Hash()) * replay.Checksums.Count;
            Console.WriteLine($"minut {minute,-6}{Milli(take),10:F1}{Milli(save),8:F1}{file.Length / 1024.0,9:F0}{Milli(load),9:F0}{first,15:F0}{Milli(play),11:F0}{Milli(check),22:F0}{kept / 1e6,22:F1}");
        }
        File.Delete(path);
    }

    /// <summary>Reprisen från början, med rådgivaren och minnet bredvid, som LocalMatch.Load gör utan ögonblicksbild.</summary>
    private static GameState PlayFromStart(Replay replay, GameData data, string dataDir)
    {
        Advisor? advisor = null;
        MatchMemory? memory = null;
        return replay.Play(data, afterTick: s =>
        {
            advisor ??= AdvisorFor(s, dataDir);
            if (!s.Players[0].Defeated) advisor.Update(s);
            memory ??= new MatchMemory(s, 0);
            memory.Update(s);
        });
    }

    /// <summary>Speldatan finns redan när menyn visas. Tiden är från filen till en match som går att fortsätta.</summary>
    private static void LoadInside(GameData data, string file)
    {
        long before = Stopwatch.GetTimestamp();
        var (replay, moment) = SaveFile.Read(File.ReadAllBytes(file), data);
        long after = Stopwatch.GetTimestamp();
        Console.WriteLine(moment?.State.TickCount == replay.EndTick ? $"{Milli(after - before)}" : "NaN");
    }

    /// <summary>Svaret från ett nystartat program.</summary>
    private static string Ask(params string[] args)
    {
        var info = Itself(args.Prepend("prestanda"));
        info.RedirectStandardOutput = true;
        using var process = Process.Start(info)!;
        string answer = process.StandardOutput.ReadToEnd();
        process.WaitForExit();
        return answer.Trim();
    }

    private static long Best(int times, Action what)
    {
        long best = long.MaxValue;
        for (int i = 0; i < times; i++)
        {
            long before = Stopwatch.GetTimestamp();
            what();
            best = Math.Min(best, Stopwatch.GetTimestamp() - before);
        }
        return best;
    }

    // ---- Starten ----

    private static void Start(string[] args)
    {
        // Ett nytt program varje gång: det är första gången som tar tid.
        var lines = new List<double[]>();
        for (int i = 0; i < 5; i++)
        {
            lines.Add(Ask("start-inne").Split(' ').Select(double.Parse).ToArray());
        }
        double Least(int k) => lines.Min(l => l[k]);
        Console.WriteLine($"Starten, bästa av fem program, millisekunder: speldatan {Least(0):F0}, en ny match på hallonbacken {Least(1):F0}, de första tio ticken {Least(2):F0}");
    }

    private static void StartInside(string dataDir, string mapId)
    {
        long a = Stopwatch.GetTimestamp();
        var data = GameData.FromFiles(name => File.ReadAllText(Path.Combine(dataDir, name)));
        long b = Stopwatch.GetTimestamp();
        var map = MapDef.Parse(File.ReadAllText(Path.Combine(dataDir, "maps", mapId + ".json")));
        var state = GameState.NewMatch(Computers(map, data, 1));
        long c = Stopwatch.GetTimestamp();
        for (int i = 0; i < 10; i++) state.Tick(Array.Empty<Command>());
        long d = Stopwatch.GetTimestamp();
        Console.WriteLine($"{Milli(b - a)} {Milli(c - b)} {Milli(d - c)}");
    }

    // ---- Kontrollsummor ----

    /// <summary>
    /// Dator mot dator på alla kartor och svårigheter, varannan match med snabbstart, och kampanjens uppdrag med sina
    /// spelplaner. Samma utskrift före och efter en ändring betyder att reglerna är desamma: kör, ändra, kör igen och
    /// jämför med diff.
    /// </summary>
    private static void Checksums(GameData data, Func<string, MapDef> map, Func<string, string> read, int each, int minutes, PlaceRule places)
    {
        var jobs = new List<(string Name, int Minutes, Func<GameState> Start, Func<MissionPlanPlayer?> Plan)>();
        foreach (var m in data.Campaign.Missions)
            jobs.Add(($"uppdrag {m.Id}", 40, () => GameState.NewMatch(MatchSetup.ForMission(m, data)), () => new MissionPlanPlayer(MissionPlan.Parse(read($"ai/uppdrag/{m.Id}.json"), data))));
        foreach (var on in new[] { "grannarna", "slatten", "skogstjarnen", "myrbacken", "hallonbacken" }.Select(map))
            for (int k = 0; k < each; k++)
            {
                int i = k;
                var level = (Difficulty)((i + 1) % 3);
                var players = on.Starts.Select((_, n) => new PlayerSetup((n + i) % 2 == 0 ? Faction.Torpet : Faction.Storgarden, true, null, level)).ToArray();
                jobs.Add(($"{on.Id} {level} {5000 + i}", minutes, () => GameState.NewMatch(MatchSetup.OnMap((ulong)(5000 + i), on, data, players) with { Start = i % 2 == 0 ? MatchStart.Normal : MatchStart.Quick, Places = places }), () => null));
            }
        var lines = new string[jobs.Count];
        // De längsta först och en i taget till varje tråd, så att ingen blir ensam kvar med en sådan.
        Parallel.ForEach(Partitioner.Create(Enumerable.Range(0, jobs.Count).Reverse(), EnumerablePartitionerOptions.NoBuffering), j =>
        {
            var state = jobs[j].Start();
            var plan = jobs[j].Plan();
            var none = new List<Command>();
            var sums = new List<string>();
            for (int m = 10; m <= jobs[j].Minutes; m += 10)
            {
                // Många läges summor räknas ihop, så att två fel som tar ut varandra ändå syns.
                ulong all = 0;
                for (int t = 0; t < 6000; t++)
                {
                    state.Tick(plan?.Next(state) ?? none);
                    if (t % 50 == 0) all = all * 1099511628211UL ^ state.Hash();
                }
                sums.Add($"{all ^ state.Hash():x16}");
            }
            lines[j] = $"{jobs[j].Name}: {string.Join(" ", sums)}";
        });
        foreach (var line in lines) Console.WriteLine(line);
    }
}
