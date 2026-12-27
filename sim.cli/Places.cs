using System.Diagnostics;
using System.Globalization;
using System.Reflection;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Events;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.Military;
using Hallonkriget.Sim.People;

/// <summary>
/// Siffrorna till förslaget om platserna och gubbarna (docs/forslag/platserna-och-gubbarna.md). Reglerna som provas läggs utanpå matchen av
/// mätningen, och datorernas gubbar går till platserna, vilket datorn i spelet inte kan än. Lägena är de i kartans fil, eller de i den här
/// filen för en karta som inte har fått några.
///
///   dotnet run --project sim.cli -c Release -- platserna vagar                          hur långt gubben har till platserna på de fem kartorna
///   dotnet run --project sim.cli -c Release -- platserna klockan                        när bussen, dansen och burarna kommer, i matchens minuter
///   dotnet run --project sim.cli -c Release -- platserna gubben [matcher]               gubben mot räfsor och mot den andra gubben, som reglerna är nu (--kapp=4 --rackvidd=8: med käppen, och uppe i jakttornet)
///   dotnet run --project sim.cli -c Release -- platserna egenskaper [strider]            vad skolklockan, termosen och visselpipan är värda i en strid, i rätt och i fel ögonblick
///   dotnet run --project sim.cli -c Release -- platserna tornet [strider]                vad gubben är värd uppe i jakttornet, med räfsor vid foten
///   dotnet run --project sim.cli -c Release -- platserna leta [28,36 66,10]              letar lägen för platserna på en karta, eller säger vägen till några rutor
///   dotnet run --project sim.cli -c Release -- platserna forsta [matcher] [svårighet]   när de första soldaterna finns, och vad gubben gör i dag
///   dotnet run --project sim.cli -c Release -- platserna fordel kaffe:3 [matcher]       en gård får det varje dag från minut 9: hur mycket oftare vinner den?
///   dotnet run --project sim.cli -c Release -- platserna prov [matcher]                 båda gubbarna går till platserna och slåss om dem
///
/// Gåvan i fordel är en eller flera av vara:antal, humor:antal (åt alla på gården), bord:antal (portioner bröd på kafferepet) och barare:antal
/// (en gång, vid minut 9), till exempel kaffe:3,humor:5. Med prov: --tal=30 är humöret ett salthagelskott kostar den andra gubben (0: han
/// går hem direkt, som nu), --utan spelar samma matcher utan platser, och --bara=buss,damm bara med de slagen.
/// </summary>
public static class Places
{
    /// <summary>En plats. X och Y är där gubben ska stå.</summary>
    private sealed record Place(string Name, string Kind, int X, int Y);

    private const string Bus = "Hållplatsen", Dance = "Dansbanan", Tower = "Jakttornet", Pond = "Kvarndammen";

    /// <summary>
    /// Platserna som beslutet säger (docs/beslut.md): två som betalar och två jakttorn, en i var fjärdedel av kartan, så att vardera gården
    /// har en av varje nära sig och en av varje snett emot. Rutorna är ett förslag som gäller tills kartans fil har egna (FromMap).
    /// </summary>
    private static readonly Dictionary<string, Place[]> On = new()
    {
        ["grannarna"] = new Place[] { new(Dance, "dans", 36, 4), new(Bus, "buss", 62, 42), new(Tower + " i väster", "torn", 24, 36), new(Tower + " i öster", "torn", 71, 14) },
        ["slatten"] = new Place[] { new(Dance, "dans", 36, 6), new(Pond, "damm", 60, 54), new(Tower + " i väster", "torn", 28, 44), new(Tower + " i öster", "torn", 66, 28) },
        ["skogstjarnen"] = new Place[] { new(Dance, "dans", 22, 10), new(Bus, "buss", 56, 64), new(Tower + " i väster", "torn", 12, 56), new(Tower + " i öster", "torn", 58, 14) },
        ["myrbacken"] = new Place[] { new(Pond, "damm", 36, 10), new(Bus, "buss", 62, 56), new(Tower + " i väster", "torn", 20, 48), new(Tower + " i öster", "torn", 68, 32) },
        ["hallonbacken"] = new Place[] { new(Dance + " i norr", "dans", 55, 12), new(Bus + " i öster", "buss", 113, 54), new(Pond + " i söder", "damm", 74, 110), new(Bus + " i väster", "buss", 9, 74),
            new(Tower + " i nordväst", "torn", 24, 14), new(Tower + " i nordost", "torn", 106, 48), new(Tower + " i sydost", "torn", 104, 114), new(Tower + " i sydväst", "torn", 20, 82) },
    };

    /// <summary>Timmen på dygnet då platsen ger något. Jakttornet ger inget på en viss timme.</summary>
    private static int HourOf(string kind) => kind switch { "buss" => 9, "dans" => 19, "damm" => 5, _ => -1 };

    private const int Second = GameState.TicksPerSecond, Minute = 60 * Second;

    /// <summary>Från den minuten räknas gåvorna: den första bussen är tisdagens.</summary>
    private const int FirstMinute = 9;

    public static int Run(string[] args, string dataDir)
    {
        var words = args.Where(a => !a.StartsWith("--")).ToArray();
        string what = words.Length > 0 ? words[0] : "";
        string Read(string name) => File.ReadAllText(Path.Combine(dataDir, name));
        // --kapp=4 --forsvar=3 --humor=150 --rackvidd=8: gubben med en käpp när skotten är slut, bättre försvar, mer humör eller uppe i ett torn. Bara här, aldrig i data/.
        string? stick = Tournament.Option(args, "kapp"), defence = Tournament.Option(args, "forsvar"), mood = Tournament.Option(args, "humor"), range = Tournament.Option(args, "rackvidd");
        string Units(string text) => string.Join('\n', text.Split('\n').Select(line =>
        {
            if (!line.Contains("\"id\": \"gubben\"")) return line;
            if (stick is not null) line = line.Replace("\"range\": 5", "\"melee\": " + stick + ", \"range\": 5");
            if (defence is not null) line = line.Replace("\"defence\": 2", "\"defence\": " + defence);
            if (range is not null) line = line.Replace("\"range\": 5", "\"range\": " + range);
            return mood is null ? line : line.Replace("\"mood\": 120", "\"mood\": " + mood);
        }));
        var data = GameData.FromFiles(name => name == "units.json" ? Units(Read(name)) : Read(name));
        // Samma spel, men med så här lång räckvidd för gubben och käppen i handen.
        GameData Reaching(int tiles) => GameData.FromFiles(name => name != "units.json" ? Read(name) : string.Join('\n', Read(name).Split('\n').Select(line =>
            line.Contains("\"id\": \"gubben\"") ? line.Replace("\"range\": 5", $"\"melee\": 4, \"range\": {tiles}") : line)));
        MapDef Map(string id) => MapDef.Parse(Read(Path.Combine("maps", id + ".json")));
        string mapId = Tournament.Option(args, "karta") ?? "grannarna";
        foreach (var id in On.Keys.ToArray())
            if (Map(id).Places is { Length: > 0 } real) On[id] = FromMap(real, data);
        if (Tournament.Option(args, "bara") is { } only) foreach (var id in On.Keys.ToArray()) On[id] = On[id].Where(p => only.Split(',').Contains(p.Kind)).ToArray();
        if (Tournament.Option(args, "platser") is { } tried) Tried = Parsed(tried);
        int seed = int.Parse(Tournament.Option(args, "fro") ?? "530000");
        int Number(int at, int otherwise) => words.Length > at ? int.Parse(words[at]) : otherwise;
        switch (what)
        {
            case "vagar":
                foreach (var id in On.Keys) Ways(data, Map(id));
                return 0;
            case "leta":
                if (words.Length > 1) Times(data, Map(mapId), words[1..]);
                else Search(data, Map(mapId));
                return 0;
            case "klockan":
                Hours();
                return 0;
            case "gubben":
                Fights(data, Map("slatten"), Number(1, 400));
                return 0;
            case "tornet":
                InTower(Reaching, Map("slatten"), Number(1, 200));
                return 0;
            case "egenskaper":
                Abilities(data, Map("slatten"), Number(1, 200));
                return 0;
            case "forsta":
                First(data, Map(mapId), Number(1, 100), words.Length > 2 ? Tournament.ParseDifficulty(words[2]) : Difficulty.Normal, seed);
                return 0;
            case "fordel":
                Advantage(data, Map(mapId), words.Length > 1 ? words[1] : "kaffe:3", Number(2, 400), seed);
                return 0;
            case "prov":
                Trial(data, Map(mapId), Number(1, 200), seed, int.Parse(Tournament.Option(args, "tal") ?? "30"), !args.Contains("--utan"));
                return 0;
            default:
                Console.Error.WriteLine("platserna vagar | leta | klockan | gubben | egenskaper | tornet | forsta | fordel | prov");
                return 1;
        }
    }

    private static string One(double n) => n.ToString("0.#", CultureInfo.InvariantCulture);
    private static readonly Command[] None = Array.Empty<Command>();
    private static int Apart(TilePoint a, TilePoint b) => Math.Max(Math.Abs(a.X - b.X), Math.Abs(a.Y - b.Y));

    /// <summary>Platser att prova i stället för beslutets, som i --platser="dans:30,8;buss:65,42;torn:24,36".</summary>
    private static Place[]? Tried;

    private static Place[] Parsed(string text) => text.Split(';').Select(part =>
    {
        var words = part.Split(':', ',');
        return new Place(words[0], words[0], int.Parse(words[1]), int.Parse(words[2]));
    }).ToArray();

    /// <summary>Platserna i kartans fil.</summary>
    private static Place[] FromMap(MapPlace[] places, GameData data) => places.Select(p =>
    {
        string kind = p.Kind switch { "dansbanan" => "dans", "hallplatsen" => "buss", "kvarndammen" => "damm", "jakttornet" => "torn", _ => throw new ArgumentException($"Okänt slags plats: {p.Kind}") };
        string name = data.Places!.Find(p.Kind)!.Name;
        return new Place(places.Count(o => o.Kind == p.Kind) > 1 ? $"{name} vid {p.At.X},{p.At.Y}" : name, kind, p.At.X, p.At.Y);
    }).ToArray();

    // ---- Vägarna ----

    /// <summary>Den närmaste rutan där det går att stå, för en plats kan ha hamnat i vattnet.</summary>
    private static TilePoint Spot(GameState s, Place p) =>
        s.Map.AllTiles().Where(t => s.Map.IsWalkable(t, MoveClass.Foot) && s.Map.TerrainAt(t) is not (Terrain.Forest or Terrain.Bog)).MinBy(t => (t.X - p.X) * (t.X - p.X) + (t.Y - p.Y) * (t.Y - p.Y));

    private static void Ways(GameData data, MapDef map)
    {
        var s = GameState.NewMatch(MatchSetup.OnMap(1, map, data, map.Starts.Select(_ => new PlayerSetup(Faction.Torpet, true)).ToArray()));
        var paths = new Pathfinder(s.Map);
        var way = new List<TilePoint>();
        int hero = data.Unit("gubben").Speed, rake = data.Unit("rafsbrigaden").Speed;
        Console.WriteLine($"{map.Id}: sekunder för gubben (och för en räfsa) från varje gårds dörr");
        var times = map.Starts.Select(_ => new List<int>()).ToArray();
        foreach (var place in Tried ?? On[map.Id])
        {
            var to = Spot(s, place);
            var each = new List<string>();
            for (int a = 0; a < map.Starts.Length; a++)
            {
                if (!paths.FindPath(s.Buildings[a].Entrance, to, MoveClass.Foot, way)) throw new InvalidOperationException($"{map.Id}: ingen väg till {place.Name}");
                times[a].Add(paths.LastCost * 10 / hero / Second);
                each.Add($"{times[a][^1],3} ({paths.LastCost * 10 / rake / Second})");
            }
            Console.WriteLine($"  {place.Name,-24} {$"({to.X},{to.Y})",-9} {string.Join("  ", each)}");
        }
        // Den här raden avgör om platserna är rättvist utlagda: lika långt för alla, både till de två närmaste och till alla.
        Console.WriteLine($"  Till de två närmaste {string.Join(", ", times.Select(t => t.Order().Take(2).Sum()))}, till alla {string.Join(", ", times.Select(t => t.Sum()))}");
    }

    /// <summary>
    /// Letar efter lägen. Omstridda: lika lång marsch från båda gårdarna, minst nio rutor från snåret. Par: en ruta i var halva, speglade i
    /// kartans mittpunkt, med lika lång väg hemifrån och lika lång väg till grannens, minst tio rutor från snåret och tolv från stugan.
    /// </summary>
    private static void Search(GameData data, MapDef map)
    {
        var s = GameState.NewMatch(MatchSetup.OnMap(1, map, data, map.Starts.Select(_ => new PlayerSetup(Faction.Torpet, true)).ToArray()));
        var paths = new Pathfinder(s.Map);
        var way = new List<TilePoint>();
        int hero = data.Unit("gubben").Speed;
        int Time(int farm, TilePoint b) => paths.FindPath(s.Buildings[farm].Entrance, b, MoveClass.Foot, way) ? paths.LastCost * 10 / hero / Second : 9999;
        int FromThicket(TilePoint t) => s.Thicket is { } a ? Math.Max(Math.Max(a.X0 - t.X, t.X - a.X1), Math.Max(a.Y0 - t.Y, t.Y - a.Y1)) : 99;
        bool Fits(TilePoint t) => t.X > 1 && t.Y > 1 && t.X < s.Map.Width - 2 && t.Y < s.Map.Height - 2 && s.Map.IsWalkable(t, MoveClass.Foot) && s.Map.TerrainAt(t) is Terrain.Clearing or Terrain.Meadow or Terrain.Road;
        Console.WriteLine($"{map.Id}, omstridda:");
        foreach (var t in s.Map.AllTiles().Where(t => t.X % 3 == 0 && t.Y % 3 == 0 && Fits(t) && FromThicket(t) >= 9))
        {
            int a = Time(0, t), b = Time(1, t);
            if (Math.Abs(a - b) <= 3 && Math.Max(a, b) <= 90) Console.WriteLine($"  ({t.X},{t.Y}): {a} och {b} sekunder, {FromThicket(t)} rutor från snåret");
        }
        Console.WriteLine($"{map.Id}, par:");
        // Ren spegling i mittpunkten ger sällan lika lång väg, för gårdarna ligger inte mitt på höjden. Därför får den ena flyttas några rutor.
        var times = s.Map.AllTiles().Where(t => t.X % 2 == 0 && t.Y % 2 == 0 && Fits(t) && FromThicket(t) >= 10).ToDictionary(t => t, t => (West: Time(0, t), East: Time(1, t)));
        foreach (var (t, mine) in times)
        {
            if (t.X >= s.Map.Width / 2 || t.X % 4 != 0 || t.Y % 4 != 0 || Math.Abs(2 * t.Y - s.Map.Height) < 16 || Apart(t, s.Buildings[0].Entrance) < 12 || mine.West is < 18 or > 42 || mine.East < mine.West + 15) continue;
            var middle = new TilePoint(s.Map.Width - 1 - t.X, s.Map.Height - 1 - t.Y);
            var best = times.Where(o => Apart(o.Key, middle) <= 9 && Apart(o.Key, s.Buildings[1].Entrance) >= 12).OrderBy(o => Math.Abs(o.Value.East - mine.West) + Math.Abs(o.Value.West - mine.East)).ThenBy(o => Apart(o.Key, middle)).FirstOrDefault();
            if (best.Key == default || Math.Abs(best.Value.East - mine.West) > 5 || Math.Abs(best.Value.West - mine.East) > 10) continue;
            Console.WriteLine($"  ({t.X},{t.Y}) och ({best.Key.X},{best.Key.Y}): hemifrån {mine.West} och {best.Value.East}, till grannens {best.Value.West} och {mine.East}, {FromThicket(t)} och {FromThicket(best.Key)} från snåret");
        }
    }

    /// <summary>Vägen från varje gård till rutorna, som i leta 28,36 66,10.</summary>
    private static void Times(GameData data, MapDef map, string[] tiles)
    {
        var s = GameState.NewMatch(MatchSetup.OnMap(1, map, data, map.Starts.Select(_ => new PlayerSetup(Faction.Torpet, true)).ToArray()));
        var paths = new Pathfinder(s.Map);
        var way = new List<TilePoint>();
        foreach (var text in tiles)
        {
            var at = text.Split(',').Select(int.Parse).ToArray();
            var to = Spot(s, new Place("", "", at[0], at[1]));
            Console.WriteLine($"  ({to.X},{to.Y}): " + string.Join(", ", s.Buildings.Where(b => b.Id < map.Starts.Length).Select(b => paths.FindPath(b.Entrance, to, MoveClass.Foot, way) ? $"{paths.LastCost * 10 / data.Unit("gubben").Speed / Second}" : "ingen väg")));
        }
    }

    // ---- Klockan ----

    private static void Hours()
    {
        int start = GameClock.At(0, GameClock.StartHour);
        foreach (var (kind, name) in new[] { ("damm", Pond), ("buss", Bus), ("dans", Dance) })
        {
            var times = Enumerable.Range(0, 9).Where(d => kind != "buss" || d % 7 != 6).Select(d => GameClock.At(0, HourOf(kind)) + (long)d * GameClock.WeekTicks / 7 - start).Where(t => t > 0).Select(t => $"{t / Minute}:{t / Second % 60:00}");
            Console.WriteLine($"{name}, klockan {HourOf(kind)}: minut {string.Join(", ", times)}");
        }
    }

    // ---- Gubben i strid, som reglerna är nu ----

    private static void Fights(GameData data, MapDef map, int matches)
    {
        Console.WriteLine($"Gubben (käpp {data.Unit("gubben").Melee}, försvar {data.Unit("gubben").Defence}, humör {data.Unit("gubben").Mood}) mot räfsor på öppen mark, {matches} strider per rad. Räfsorna anfaller från tio rutor bort.");
        Console.WriteLine($"{"räfsor",6} {"gubben håller stånd",20} {"skickar hem",12} {"sekunder",9}");
        for (int n = 1; n <= 6; n++)
        {
            int rakes = n;
            var all = new (bool Stands, int Sent, int Ticks)[matches];
            Parallel.For(0, matches, i => all[i] = HeroAgainst(data, map, i, rakes));
            int won = all.Count(f => f.Stands), sent = all.Sum(f => f.Sent), time = all.Sum(f => f.Ticks);
            Console.WriteLine($"{n,6} {Tournament.Percent(won, matches),20} {One((double)sent / matches),12} {One((double)time / matches / Second),9}");
        }
        Console.WriteLine();
        Console.WriteLine("Med egna räfsor bredvid sig: så ofta vinner sidan med gubben (halva striderna från vardera hållet).");
        foreach (var (with, against) in new[] { (5, 5), (5, 6), (5, 7), (5, 8), (10, 10), (10, 12), (10, 13) })
        {
            int won = 0;
            Parallel.For(0, matches, i => { if (WithRakes(data, map, i, with, against)) Interlocked.Increment(ref won); });
            Console.WriteLine($"  gubben och {with} räfsor mot {against}: {Tournament.Percent(won, matches)}");
        }
        Console.WriteLine();
        var lengths = new List<int>();
        int first = 0;
        for (int i = 0; i < matches; i++)
        {
            var (winner, ticks) = Duel(data, map, i);
            if (winner >= 0) lengths.Add(ticks);
            if (winner == 0) first++;
        }
        lengths.Sort();
        if (lengths.Count > 0)
            Console.WriteLine($"Gubbe mot gubbe: avgjort i {Tournament.Percent(lengths.Count, matches)}, efter {One(lengths[lengths.Count / 2] / 10.0)} sekunder i median (en tiondel efter {One(lengths[lengths.Count / 10] / 10.0)}, nio tiondelar inom {One(lengths[lengths.Count * 9 / 10] / 10.0)}). Den ena vann {Tournament.Percent(first, matches)}.");
        Console.WriteLine(Retreat(data, map));
        Console.WriteLine(Healing(data, map));
    }

    private enum Ability { None, Bell, Thermos, Storm, Whistle }

    /// <summary>Skolklockan: fienderna så här nära mitten står still och slår inte, så här länge.</summary>
    private const int BellRadius = 4, BellSeconds = 5;

    /// <summary>Termosen: så mycket humör får var och en.</summary>
    private const int ThermosMood = 20;

    /// <summary>
    /// Tio räfsor mot tio eller fler, och de tio får använda en egenskap en gång. Rätt ögonblick är klockan när de har slagits i tre sekunder,
    /// termosen när humöret i snitt är under hälften och visselpipan när fienden är sex rutor bort. Fel är så fort striden börjar.
    /// Gubben själv är inte med, så att bara egenskapen räknas.
    /// </summary>
    private static bool With(GameData data, MapDef map, int seed, Ability ability, bool rightTime, int against)
    {
        var s = Field(data, map, seed);
        bool swap = seed % 2 == 1;
        byte me = (byte)(swap ? 1 : 0), foe = (byte)(1 - me);
        var ours = Line(s, me, "rafsbrigaden", 10, swap ? East : West, swap ? 6 : 2);
        var them = Line(s, foe, "rafsbrigaden", against, swap ? West : East, swap ? 2 : 6);
        s.Tick(new[] { new Command(s.TickCount, foe, CommandType.AttackGroup, them.Id, ours.Id), new Command(s.TickCount, me, CommandType.AttackGroup, ours.Id, them.Id) });
        int fighting = 0, bell = 0;
        bool used = ability == Ability.None;
        Person[] Of(Group g) => g.Members.Select(m => s.People.First(p => p.Id == m)).ToArray();
        while (s.TickCount < 3 * Minute && Standing(s, ours) > 0 && Standing(s, them) > 0)
        {
            var mine = Of(ours);
            var theirs = Of(them);
            int gap = mine.Min(a => theirs.Min(b => Apart(a.Tile, b.Tile)));
            if (gap <= 1) fighting++;
            bool now = ability switch
            {
                Ability.Bell => !rightTime || fighting >= 3 * Second,
                Ability.Thermos => !rightTime || mine.Average(p => p.Mood) < 30,
                _ => gap <= 6,
            };
            var orders = None;
            if (!used && now)
            {
                used = true;
                if (ability == Ability.Bell) bell = BellSeconds * Second;
                if (ability == Ability.Thermos) foreach (var p in mine) p.Mood = Math.Min(s.MaxMood(p), p.Mood + ThermosMood);
                if (ability is Ability.Storm or Ability.Whistle) orders = new[] { new Command(s.TickCount, me, CommandType.StormGroup, ours.Id) };
            }
            if (bell > 0)
            {
                bell--;
                var middle = new TilePoint((int)mine.Average(p => p.Tile.X), (int)mine.Average(p => p.Tile.Y));
                foreach (var p in theirs) if (Apart(p.Tile, middle) <= BellRadius) p.StrikeTimer = Math.Max(p.StrikeTimer, 2);
            }
            // På visselpipans signal blir ingen andfådd efteråt.
            if (ability == Ability.Whistle) foreach (var p in mine) p.WindedTicks = 0;
            s.Tick(orders);
        }
        return Standing(s, them) == 0;
    }

    private static void Abilities(GameData data, MapDef map, int fights)
    {
        var foes = new[] { 10, 11, 12, 13, 14, 16 };
        Console.WriteLine($"Så ofta vinner tio räfsor som får använda en egenskap en gång, mot {string.Join(", ", foes)} räfsor ({fights} strider per tal, ±{One(196 * Math.Sqrt(.25 / fights))} som mest):");
        foreach (var (ability, right, name) in new[] { (Ability.None, true, "ingen"), (Ability.Bell, true, "skolklockan mitt i striden"), (Ability.Bell, false, "skolklockan för tidigt"),
            (Ability.Thermos, true, "termosen när humöret är under hälften"), (Ability.Thermos, false, "termosen för tidigt"), (Ability.Storm, true, "storma, som i dag"), (Ability.Whistle, true, "visselpipan: storma utan att bli andfådd") })
        {
            var row = foes.Select(n =>
            {
                int won = 0;
                Parallel.For(0, fights, i => { if (With(data, map, i, ability, right, n)) Interlocked.Increment(ref won); });
                return Tournament.Percent(won, fights);
            });
            Console.WriteLine($"  {name,-42} {string.Join("  ", row.Select(r => $"{r,7}"))}");
        }
    }

    /// <summary>
    /// Åtta räfsor står vid tornets fot och gubben uppe i det, två rutor bakom dem. Fienden anfaller. Så ofta håller de tornet.
    /// reload: så många tick mellan skotten han får tillbaka där uppe, eller noll.
    /// </summary>
    private static bool Holds(GameData data, MapDef map, int seed, int against, bool hero, int reload)
    {
        var s = Field(data, map, seed);
        bool swap = seed % 2 == 1;
        byte me = (byte)(swap ? 1 : 0), foe = (byte)(1 - me);
        var ours = Line(s, me, "rafsbrigaden", 8, swap ? East : West, swap ? 6 : 2);
        Group? up = hero ? Line(s, me, "gubben", 1, swap ? new TilePoint(East.X + 2, East.Y) : new TilePoint(West.X - 2, West.Y), swap ? 6 : 2) : null;
        var them = Line(s, foe, "rafsbrigaden", against, swap ? new TilePoint(West.X - 4, West.Y) : new TilePoint(East.X + 4, East.Y), swap ? 2 : 6);
        s.Tick(new[] { new Command(s.TickCount, foe, CommandType.AttackGroup, them.Id, ours.Id) });
        while (s.TickCount < 3 * Minute && Standing(s, them) > 0 && (Standing(s, ours) > 0 || up is not null && Standing(s, up) > 0))
        {
            if (reload > 0 && s.TickCount % reload == 0 && up is { Members.Count: > 0 } && s.People.First(p => p.Id == up.Members[0]) is { Shots: < 6 } man) man.Shots++;
            // Den som har tagit räfsorna går på gubben: annars står de kvar när gruppen de fick order om är borta.
            if (Standing(s, ours) == 0 && up is not null && s.TickCount % Second == 0) s.Tick(new[] { new Command(s.TickCount, foe, CommandType.AttackGroup, them.Id, up.Id) });
            else s.Tick(None);
        }
        return Standing(s, them) == 0;
    }

    private static void InTower(Func<int, GameData> reaching, MapDef map, int fights)
    {
        var foes = new[] { 8, 9, 10, 11, 12, 13, 14, 16 };
        Console.WriteLine($"Så ofta håller åtta räfsor platsen mot {string.Join(", ", foes)} som anfaller ({fights} strider per tal, ±{One(196 * Math.Sqrt(.25 / fights))} som mest):");
        foreach (var (name, range, hero, reload) in new[] { ("utan gubben", 5, false, 0), ("gubben bredvid, på marken", 5, true, 0), ("i tornet, 8 rutor, laddar inte om", 8, true, 0),
            ("i tornet, 5 rutor, ett skott var 5:e sekund", 5, true, 50), ("i tornet, 8 rutor, ett skott var 5:e sekund", 8, true, 50), ("i tornet, 8 rutor, ett skott var 3:e sekund", 8, true, 30) })
        {
            var data = reaching(range);
            var row = foes.Select(n =>
            {
                int won = 0;
                Parallel.For(0, fights, i => { if (Holds(data, map, i, n, hero, reload)) Interlocked.Increment(ref won); });
                return Tournament.Percent(won, fights);
            });
            Console.WriteLine($"  {name,-46} {string.Join("  ", row.Select(r => $"{r,7}"))}");
        }
    }

    private static GameState Field(GameData data, MapDef map, int seed)
    {
        var s = GameState.NewMatch(MatchSetup.OnMap((ulong)(1000 + seed), map, data, (Faction.Torpet, false), (Faction.Storgarden, false)));
        return s;
    }

    private static readonly TilePoint West = new(34, 31), East = new(44, 31);

    private static Group Line(GameState s, byte owner, string unit, int count, TilePoint at, int facing)
    {
        var u = s.Data.Unit(unit);
        var g = s.NewGroupForTest(owner, u, at, facing, Math.Min(5, count));
        for (int i = 0; i < count; i++) s.SpawnSoldierIn(g, u);
        return g;
    }

    private static int Standing(GameState s, Group g) => g.Members.Count;

    private static (bool Stands, int Sent, int Ticks) HeroAgainst(GameData data, MapDef map, int seed, int rakes)
    {
        var s = Field(data, map, seed);
        bool swap = seed % 2 == 1;
        byte me = (byte)(swap ? 1 : 0), foe = (byte)(1 - me);
        var hero = Line(s, me, "gubben", 1, swap ? East : West, swap ? 6 : 2);
        var them = Line(s, foe, "rafsbrigaden", rakes, swap ? West : East, swap ? 2 : 6);
        s.Tick(new[] { new Command(s.TickCount, foe, CommandType.AttackGroup, them.Id, hero.Id) });
        // Han står kvar tills någon är borta. Sedan han har skjutit slut går han hem och laddar, och då räknas det som att han fick ge sig.
        while (s.TickCount < 2 * Minute && Standing(s, hero) > 0 && Standing(s, them) > 0 && (data.Unit("gubben").Melee > 0 || s.People.First(p => p.Id == hero.Members[0]).Shots > 0)) s.Tick(None);
        return (Standing(s, them) == 0, rakes - Standing(s, them), s.TickCount);
    }

    private static bool WithRakes(GameData data, MapDef map, int seed, int with, int against)
    {
        var s = Field(data, map, seed);
        bool swap = seed % 2 == 1;
        byte me = (byte)(swap ? 1 : 0), foe = (byte)(1 - me);
        var ours = Line(s, me, "rafsbrigaden", with, swap ? East : West, swap ? 6 : 2);
        var behind = swap ? new TilePoint(East.X + 2, East.Y) : new TilePoint(West.X - 2, West.Y);
        var hero = Line(s, me, "gubben", 1, behind, swap ? 6 : 2);
        var them = Line(s, foe, "rafsbrigaden", against, swap ? West : East, swap ? 2 : 6);
        s.Tick(new[] { new Command(s.TickCount, foe, CommandType.AttackGroup, them.Id, ours.Id), new Command(s.TickCount, me, CommandType.AttackGroup, ours.Id, them.Id), new Command(s.TickCount, me, CommandType.AttackGroup, hero.Id, them.Id) });
        while (s.TickCount < 3 * Minute && Standing(s, ours) > 0 && Standing(s, them) > 0) s.Tick(None);
        return Standing(s, them) == 0;
    }

    private static (int Winner, int Ticks) Duel(GameData data, MapDef map, int seed)
    {
        var s = Field(data, map, seed);
        var a = Line(s, 0, "gubben", 1, new TilePoint(36, 31), 2);
        var b = Line(s, 1, "gubben", 1, new TilePoint(41, 31), 6);
        while (s.TickCount < Minute && Standing(s, a) > 0 && Standing(s, b) > 0) s.Tick(None);
        return (Standing(s, b) == 0 ? 0 : Standing(s, a) == 0 ? 1 : -1, s.TickCount);
    }

    /// <summary>Får gubben gå därifrån när en fiende står inom skotthåll och spelaren säger åt honom att gå hem?</summary>
    private static string Retreat(GameData data, MapDef map)
    {
        int stayed = 0, n = 0;
        for (int i = 0; i < 100; i++)
        {
            var s = Field(data, map, i);
            var hero = Line(s, 0, "gubben", 1, West, 2);
            var foes = Line(s, 1, "hogaffelgardet", 6, new TilePoint(West.X + 5, West.Y), 6);
            for (int t = 0; t < 10; t++) s.Tick(None);
            if (Standing(s, hero) == 0 || Standing(s, foes) == 0) continue;
            var at = s.People.First(p => p.Id == hero.Members[0]).Tile;
            s.Tick(new[] { new Command(s.TickCount, 0, CommandType.MoveGroup, hero.Id, 16, 31) });
            for (int t = 0; t < 4 * Second && Standing(s, hero) > 0; t++) s.Tick(None);
            n++;
            if (Standing(s, hero) == 0 || Apart(s.People.First(p => p.Id == hero.Members[0]).Tile, at) <= 1) stayed++;
        }
        return $"Sex högafflar fem rutor bort, och gubben får order att gå hem: fyra sekunder senare står han kvar i {Tournament.Percent(stayed, n)} av gångerna.";
    }

    /// <summary>Får gubben tillbaka sitt humör av att vara hemma?</summary>
    private static string Healing(GameData data, MapDef map)
    {
        var s = Field(data, map, 1);
        var hero = s.People.First(p => p.Owner == 0 && p.Unit == data.Unit("gubben").Index);
        hero.Mood = 40;
        for (int t = 0; t < 10 * Minute; t++) s.Tick(None);
        int still = hero.Mood;
        // Från grannens gård, så att vägen hem är med.
        hero.Tile = s.Buildings.First(b => b.Owner == 1).Entrance;
        GiveUp(s, hero);
        int from = s.TickCount;
        while (hero.Job is PersonJob.ToHome) s.Tick(None);
        int walked = s.TickCount - from;
        while (hero.Job is PersonJob.Resting) s.Tick(None);
        return $"Med 40 humör av 120, tio minuter hemma vid dörren: {still}. Går han hem sur från grannens gård är han borta i {(s.TickCount - from) / Second} sekunder, varav {walked / Second} på vägen, och har sedan {hero.Mood}.";
    }

    // ---- De första soldaterna, och vad gubben gör i dag ----

    private static void First(GameData data, MapDef map, int matches, Difficulty level, int seedFrom)
    {
        var sw = Stopwatch.StartNew();
        int hero = data.Unit("gubben").Index;
        var one = new int[matches * 2];
        var five = new int[matches * 2];
        var shots = new int[matches];
        var sour = new int[matches];
        var away = new int[matches];
        var clash = new int[matches];
        var minutes = new int[matches];
        Parallel.For(0, matches, i =>
        {
            var s = Match(data, map, seedFrom + i, level);
            for (int k = 0; k < 2; k++) one[2 * i + k] = five[2 * i + k] = int.MaxValue;
            clash[i] = int.MaxValue;
            while (s.Winner < 0 && s.TickCount < 120 * Minute)
            {
                s.Tick(None);
                foreach (var e in s.Events)
                {
                    if (e.Kind == GameEventKind.Shot && s.People.FirstOrDefault(p => p.Id == e.Person) is { } who && who.Unit == hero) shots[i]++;
                    if (e.Kind == GameEventKind.GaveUp && e.Unit == hero) sour[i]++;
                }
                if (s.TickCount % Second != 0) continue;
                foreach (var p in s.Players)
                {
                    int army = s.ArmySize(p.Id);
                    if (army >= 1) one[2 * i + p.Id] = Math.Min(one[2 * i + p.Id], s.TickCount);
                    if (army >= 5) five[2 * i + p.Id] = Math.Min(five[2 * i + p.Id], s.TickCount);
                }
                foreach (var p in s.People)
                {
                    if (p.Role != PersonRole.Soldier) continue;
                    if (p.Unit == hero && p.Job == PersonJob.Soldiering && Apart(p.Tile, s.Buildings.First(b => b.Owner == p.Owner).Entrance) > 15) away[i]++;
                    if (p.CombatTicks > 0) clash[i] = Math.Min(clash[i], s.TickCount);
                }
            }
            minutes[i] = s.TickCount / Minute;
        });
        string Spread(int[] ticks)
        {
            var l = ticks.Order().ToList();
            string At(int k) => l[k] == int.MaxValue ? "aldrig" : One(l[k] / (double)Minute);
            return $"minut {At(l.Count / 10)} (tiondelen som är först), {At(l.Count / 2)} (hälften), {At(l.Count * 9 / 10)} (nio av tio), tidigast {At(0)}";
        }
        Console.WriteLine($"{map.Id}, {Tournament.Name(level)}, {matches} matcher dator mot dator ({sw.Elapsed.TotalSeconds:F0} s)");
        Console.WriteLine($"  Första soldaten: {Spread(one)}");
        Console.WriteLine($"  Fem soldater:    {Spread(five)}");
        Console.WriteLine($"  Första slaget:   {Spread(clash)}");
        Console.WriteLine($"  Gubbarna i dag, båda tillsammans per match ({minutes.Average():F0} minuter): {One(shots.Average())} skott, {One(sour.Average())} gånger hem sur, {One(away.Average() / 60)} minuter mer än femton rutor hemifrån. Inget skott alls i {Tournament.Percent(shots.Count(n => n == 0), matches)} av matcherna.");
    }

    private static GameState Match(GameData data, MapDef map, int seed, Difficulty level)
    {
        bool swap = seed % 2 == 1;
        return GameState.NewMatch(MatchSetup.OnMap((ulong)(1958_07_14 + seed), map, data,
            new PlayerSetup(swap ? Faction.Storgarden : Faction.Torpet, true, null, level), new PlayerSetup(swap ? Faction.Torpet : Faction.Storgarden, true, null, level)));
    }

    // ---- Hur stor får en fördel vara? ----

    /// <summary>Det en gård får, tolkat ur kaffe:3,humor:5.</summary>
    private static List<(string What, int Count)> Gifts(string text) =>
        text.Split(',').Select(g => g.Split(':')).Select(g => (g[0], int.Parse(g[1]))).ToList();

    private static void Give(GameState s, byte to, IEnumerable<(string What, int Count)> gifts)
    {
        foreach (var (what, count) in gifts)
        {
            if (what == "humor")
            {
                foreach (var p in s.People)
                    if (p.Owner == to && p.Mood > 0 && p.Job is not (PersonJob.ToHome or PersonJob.Resting)) p.Mood = Math.Min(s.MaxMood(p), p.Mood + count);
                continue;
            }
            if (what == "barare") continue;
            int good = s.Data.GoodIndex(what == "bord" ? "knackebrod" : what);
            var into = what == "bord" ? s.Buildings.Where(b => b.Owner == to && b.Def.Table > 0 && b.Stage == BuildingStage.Done) : s.Buildings.Where(b => b.Owner == to && b.Def.IsStorage && b.Stage == BuildingStage.Done && !b.IsTaken);
            for (int i = 0; i < count; i++) _ = into.Any(b => b.PutInput(good));
        }
    }

    private static bool IsHour(GameState s, int hour) => GameClock.Hour(s.Clock) == hour && GameClock.Hour(s.Clock - 1) != hour;

    /// <summary>Samma frö spelas två gånger, med gåvan till var sin gård. Utan gåva vinner den som "får" den exakt hälften.</summary>
    private static void Advantage(GameData data, MapDef map, string text, int matches, int seedFrom)
    {
        var sw = Stopwatch.StartNew();
        var gifts = Gifts(text);
        matches = matches / 2 * 2;
        var won = new int[matches];
        var asTorpet = new bool[matches];
        var minutes = new int[matches];
        Parallel.For(0, matches, i =>
        {
            byte to = (byte)(i % 2);
            var s = Match(data, map, seedFrom + i / 2, Difficulty.Normal);
            asTorpet[i] = s.Players[to].Faction == Faction.Torpet;
            bool carriers = false;
            while (s.Winner < 0 && s.TickCount < 120 * Minute)
            {
                s.Tick(None);
                if (s.TickCount < FirstMinute * Minute) continue;
                if (IsHour(s, 9) && !GameClock.IsSunday(s.Clock)) Give(s, to, gifts);
                if (carriers) continue;
                carriers = true;
                var home = s.Buildings.First(b => b.Owner == to);
                foreach (var (what, count) in gifts)
                    for (int k = 0; what == "barare" && k < count; k++) s.SpawnPerson(to, PersonRole.Carrier, home.Entrance);
            }
            won[i] = s.Winner == to ? 2 : s.Winner < 0 ? 1 : 0;
            minutes[i] = s.TickCount / Minute;
        });
        // Paren är inte oberoende av varandra, så osäkerheten räknas på paren.
        var pairs = Enumerable.Range(0, matches / 2).Select(k => (won[2 * k] + won[2 * k + 1]) / 4.0).ToList();
        double mean = pairs.Average(), error = 1.96 * Math.Sqrt(pairs.Sum(p => (p - mean) * (p - mean)) / (pairs.Count - 1.0) / pairs.Count);
        double As(bool torpet) => 50.0 * Enumerable.Range(0, matches).Where(i => asTorpet[i] == torpet).Average(i => won[i]);
        Console.WriteLine($"{map.Id}, {text} varje morgon klockan nio från tisdagen: den som får det vinner {One(100 * mean)} % (±{One(100 * error)}), som Torpet {One(As(true))}, som Storgården {One(As(false))}. {minutes.Average():F0} minuter. {matches} matcher på {sw.Elapsed.TotalSeconds:F0} s.");
    }

    // ---- Det grova provet ----

    /// <summary>En plats i provet: vems vimpel som sitter där, och hur länge någon har stått där ensam.</summary>
    private sealed class Flag
    {
        public Place At = null!;
        public TilePoint Tile;
        public int Owner = -1, Taker = -1, Progress;
    }

    private sealed class Notes
    {
        public int Winner, Minutes, Meetings, MeetingsEarly, MeetingsAway, MeetingsThicket, Sour, SourEarly, Changes, ChangesEarly;
        public int[] Paid = new int[2], PaidEarly = new int[2], Held = new int[2];
        public bool AtThicket;
        public Faction West;
    }

    /// <summary>Så nära platsen står den som tar den, och så nära får ingen fiende stå.</summary>
    private const int Near = 2, Clear = 6;

    private const int TakeSeconds = 20, EarlyMinute = 25;

    /// <summary>
    /// Provet: från minut 7 går gubbarna till den plats som ger något härnäst, om grannens vimpel eller ingen sitter där. Den som får ner till en
    /// tredjedel av sitt humör går hem, och hemma får han tillbaka två enheter i sekunden. Gubben lyder också när en fiende står nära. Ett salthagelskott kostar
    /// den andra gubben <paramref name="salt"/> humör i stället för allt. Soldaterna rör inte platserna. Datorn spelar i övrigt som den gör, och vet inget om dem.
    /// </summary>
    private static Notes TrialMatch(GameData data, MapDef map, int seed, int salt, bool places)
    {
        var s = Match(data, map, seed, Difficulty.Normal);
        var notes = new Notes { West = s.Players[0].Faction };
        var flags = (Tried ?? On[map.Id]).Select(p => new Flag { At = p, Tile = Spot(s, p) }).ToArray();
        var dice = new Random(seed);
        int hero = data.Unit("gubben").Index;
        var goal = new TilePoint?[2];
        var hiding = new bool[2];
        int quiet = 0;
        while (s.Winner < 0 && s.TickCount < 120 * Minute)
        {
            if (places && s.TickCount >= 7 * Minute) Steer(s, flags, goal, hiding, hero, salt, dice, notes, ref quiet);
            s.Tick(None);
            bool early = s.TickCount < EarlyMinute * Minute;
            foreach (var e in s.Events)
                if (e.Kind == GameEventKind.GaveUp && e.Unit == hero)
                {
                    notes.Sour++;
                    if (early) notes.SourEarly++;
                }
            if (!places || s.TickCount < 7 * Minute) continue;
            if (s.TickCount % Second == 0) Take(s, flags, hero, notes, early);
            foreach (var f in flags)
            {
                if (f.Owner < 0 || HourOf(f.At.Kind) < 0 || !IsHour(s, HourOf(f.At.Kind)) || (f.At.Kind == "buss" && GameClock.IsSunday(s.Clock))) continue;
                Give(s, (byte)f.Owner, Gifts(f.At.Kind switch { "buss" => "kaffe:3", "dans" => "humor:3", _ => "abborre:4" }));
                notes.Paid[f.Owner]++;
                if (early) notes.PaidEarly[f.Owner]++;
            }
        }
        notes.Winner = s.Winner;
        notes.Minutes = s.TickCount / Minute;
        notes.AtThicket = s.WonAtThicket;
        return notes;
    }

    /// <summary>Vart gubbarna ska, och deras tvekamp. Körs före varje tick.</summary>
    private static void Steer(GameState s, Flag[] flags, TilePoint?[] goal, bool[] hiding, int hero, int salt, Random dice, Notes notes, ref int quiet)
    {
        var men = new Person?[2];
        foreach (var p in s.People) if (p.Unit == hero) men[p.Owner] = p;
        for (byte me = 0; me < 2; me++)
        {
            if (men[me] is not { Job: PersonJob.Soldiering } man || man.Group < 0) continue;
            var home = s.Buildings.First(b => b.Owner == me);
            bool atHome = Apart(man.Tile, home.Entrance) <= 4;
            if (atHome && man.CombatTicks == 0 && s.TickCount % 5 == 0) man.Mood = Math.Min(s.MaxMood(man), man.Mood + 1);
            if (atHome && man.CombatTicks == 0 && man.Shots < 6 && s.TickCount % (5 * Second) == 0) man.Shots++;
            if (man.Mood * 3 <= s.MaxMood(man) || man.Shots == 0) hiding[me] = true;
            else if (hiding[me] && man.Mood * 10 >= s.MaxMood(man) * 9 && man.Shots >= 5) hiding[me] = false;
            // Är grannens armé på gården stannar han hemma, som datorn gör med honom i dag.
            bool alarm = s.People.Any(p => p.Owner != me && p.Role == PersonRole.Soldier && p.Unit != hero && Apart(p.Tile, home.Entrance) <= 20);
            if (s.TickCount % Second == 0) goal[me] = hiding[me] || alarm ? null : Next(s, flags, me, man);
            var to = goal[me] ?? new TilePoint(home.Entrance.X, home.Entrance.Y + 2);
            var g = s.Groups[man.Group];
            bool foeNear = men[1 - me] is { Job: PersonJob.Soldiering } other && Apart(other.Tile, man.Tile) <= s.Data.Units[hero].Range;
            // Den som går hem lyder också med en fiende inom skotthåll, och den som slåss om en plats står kvar där.
            if (hiding[me])
            {
                man.Foe = -1;
                man.Timer = 4;
            }
            if (g.Anchor != to)
            {
                g.Anchor = to;
                g.Order = GroupOrder.Move;
            }
            else if (g.Order == GroupOrder.AttackGroup) g.Order = GroupOrder.Move;
            if (!foeNear || men[1 - me] is not { } enemy || man.Foe != enemy.Id || man.StrikeTimer > 1 || man.Shots == 0 || man.CombatTicks == 0) continue;
            if (salt == 0) continue;
            // Skottet mot den andra gubben räknas här, så att det kostar humör i stället för allt. Alla andra skjuter han på som vanligt.
            man.Shots--;
            man.StrikeTimer = s.Data.Combat.StrikeTicks + dice.Next(-2, 3);
            man.CombatTicks = enemy.CombatTicks = 2 * s.Data.Combat.StrikeTicks;
            if (dice.Next(3) != 0) continue;
            if (enemy.Mood > salt)
            {
                enemy.Mood -= salt;
                continue;
            }
            GiveUp(s, enemy);
            notes.Sour++;
            if (s.TickCount < EarlyMinute * Minute) notes.SourEarly++;
        }
        // Ett möte är att de står inom skotthåll av varandra, och ett nytt börjar först när de har varit isär i en halv minut.
        if (men[0] is { Job: PersonJob.Soldiering } a && men[1] is { Job: PersonJob.Soldiering } b && Apart(a.Tile, b.Tile) <= 6)
        {
            if (quiet <= 0)
            {
                notes.Meetings++;
                if (Math.Abs(a.Tile.X + b.Tile.X - s.Map.Width + 1) > 24) notes.MeetingsAway++;
                if (s.IsAtThicket(a.Tile) || s.IsAtThicket(b.Tile)) notes.MeetingsThicket++;
                if (s.TickCount < EarlyMinute * Minute) notes.MeetingsEarly++;
            }
            quiet = 30 * Second;
        }
        else if (quiet > 0) quiet--;
    }

    /// <summary>Spelets egen väg hem för den vars humör tar slut. Den är privat i simuleringen, och där ska den förbli.</summary>
    private static readonly Action<GameState, Person> GiveUp =
        typeof(GameState).GetMethod("GiveUp", BindingFlags.NonPublic | BindingFlags.Instance)!.CreateDelegate<Action<GameState, Person>>();

    /// <summary>Den plats som ger något härnäst och som inte redan är vår. Har han god tid tar han en som ligger på vägen.</summary>
    private static TilePoint? Next(GameState s, Flag[] flags, byte me, Person man)
    {
        Flag? best = null;
        double least = double.MaxValue;
        foreach (var f in flags)
        {
            if (f.Owner == me) continue;
            int hour = HourOf(f.At.Kind), now = GameClock.Hour(s.Clock);
            // Timmar tills den ger något, och en timme till för var sjätte ruta dit. Tornet är alltid bra att ha, men aldrig bråttom.
            double score = (hour < 0 ? 12 : (hour - now + 24) % 24) + Apart(man.Tile, f.Tile) / 6.0;
            if (score < least) (least, best) = (score, f);
        }
        if (best is not null) return best.Tile;
        // Alla är våra: stå vid den som ger något härnäst.
        return flags.Where(f => HourOf(f.At.Kind) >= 0).MinBy(f => (HourOf(f.At.Kind) - GameClock.Hour(s.Clock) + 24) % 24)?.Tile;
    }

    private static void Take(GameState s, Flag[] flags, int hero, Notes notes, bool early)
    {
        foreach (var f in flags)
        {
            if (f.Owner >= 0) notes.Held[f.Owner]++;
            int there = -1;
            bool several = false;
            foreach (var p in s.People)
            {
                if (p.Role != PersonRole.Soldier || p.Job != PersonJob.Soldiering) continue;
                int d = Apart(p.Tile, f.Tile);
                if (p.Unit == hero && d <= Near)
                {
                    several |= there >= 0 && there != p.Owner;
                    there = p.Owner;
                }
            }
            if (there >= 0 && s.People.Any(p => p.Owner != there && p.Role == PersonRole.Soldier && p.Job == PersonJob.Soldiering && Apart(p.Tile, f.Tile) <= Clear)) several = true;
            if (there < 0 || several || there == f.Owner)
            {
                if (there < 0) f.Progress = 0;
                continue;
            }
            f.Progress = f.Taker == there ? f.Progress + 1 : 1;
            f.Taker = there;
            if (f.Progress < TakeSeconds) continue;
            if (f.Owner >= 0)
            {
                notes.Changes++;
                if (early) notes.ChangesEarly++;
            }
            f.Owner = there;
            f.Progress = 0;
        }
    }

    private static void Trial(GameData data, MapDef map, int matches, int seedFrom, int salt, bool places)
    {
        var sw = Stopwatch.StartNew();
        var all = new Notes[matches];
        Parallel.For(0, matches, i => all[i] = TrialMatch(data, map, seedFrom + i, salt, places));
        string Share(int n, int of) => Tournament.Percent(n, of);
        Console.WriteLine($"{map.Id}, {(places ? $"med platser, ett salthagelskott kostar gubben {(salt == 0 ? "allt" : salt)}" : "utan platser")}: {matches} matcher dator mot dator på normal ({sw.Elapsed.TotalSeconds:F0} s)");
        Console.WriteLine($"  Gården i väster vinner {Share(all.Count(n => n.Winner == 0), matches)}, Torpet {Share(all.Count(n => n.Winner >= 0 && (n.Winner == 0 ? n.West == Faction.Torpet : n.West != Faction.Torpet)), matches)}, avgjort vid snåret {Share(all.Count(n => n.AtThicket), matches)}, {all.Average(n => n.Minutes):F0} minuter.");
        if (!places) return;
        Console.WriteLine($"  Gubbarna möts {One(all.Average(n => n.MeetingsEarly))} gånger före minut {EarlyMinute} och {One(all.Average(n => n.Meetings))} i allt. Hem sur {One(all.Average(n => n.SourEarly))} gånger före minut {EarlyMinute} och {One(all.Average(n => n.Sour))} i allt, båda tillsammans.");
        int meetings = all.Sum(n => n.Meetings);
        Console.WriteLine($"  Av mötena är {Share(all.Sum(n => n.MeetingsAway), meetings)} mer än tolv rutor från mittlinjen och {Share(all.Sum(n => n.MeetingsThicket), meetings)} i snåret.");
        Console.WriteLine($"  En vimpel byts mot grannens {One(all.Average(n => n.ChangesEarly))} gånger före minut {EarlyMinute} och {One(all.Average(n => n.Changes))} i allt.");
        Console.WriteLine($"  Betalningar per gård: {One(all.Average(n => n.PaidEarly.Sum() / 2.0))} före minut {EarlyMinute}, {One(all.Average(n => n.Paid.Sum() / 2.0))} i allt. Skillnaden mellan gårdarna i slutet: {One(all.Average(n => Math.Abs(n.Paid[0] - n.Paid[1])))} i snitt.");
        var lead = all.Where(n => n.PaidEarly[0] != n.PaidEarly[1] && n.Winner >= 0).ToList();
        Console.WriteLine($"  Den som hade fått mest vid minut {EarlyMinute} vann {Share(lead.Count(n => n.Winner == (n.PaidEarly[0] > n.PaidEarly[1] ? 0 : 1)), lead.Count)} av {lead.Count} matcher där någon ledde.");
        var held = all.Where(n => n.Held[0] != n.Held[1] && n.Winner >= 0).ToList();
        Console.WriteLine($"  Den som höll platserna längst under matchen vann {Share(held.Count(n => n.Winner == (n.Held[0] > n.Held[1] ? 0 : 1)), held.Count)}.");
    }
}
