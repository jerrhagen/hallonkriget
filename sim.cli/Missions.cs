using Hallonkriget.Sim;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Campaign;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.People;

/// <summary>
/// Kampanjens uppdrag utan grafik, för den som gör eller ändrar ett:
///
///   dotnet run --project sim.cli -c Release -- uppdrag                       alla uppdragen med sina spelplaner, och utan att göra något
///   dotnet run --project sim.cli -c Release -- uppdrag midsommar             ett uppdrag minut för minut
///   dotnet run --project sim.cli -c Release -- uppdrag midsommar --karta     kartan som text när det börjar (--minut=20: efter så lång tid)
///
/// --byggnader och --folk skriver ut dem när körningen är slut. --passiv gör ingenting i stället för att följa spelplanen, --fro=7 ger ett annat frö,
/// --plan=gassen_ny en annan spelplan ur data/ai/uppdrag, --regel=60f120d3 en annan regel för hur hus tas (Taking.cs).
/// </summary>
public static class Missions
{
    public static int Run(string[] args, string dataDir)
    {
        string Read(string name) => File.ReadAllText(Path.Combine(dataDir, name));
        var data = GameData.FromFiles(Read);
        string? Option(string name) => args.FirstOrDefault(a => a.StartsWith($"--{name}="))?[(name.Length + 3)..];
        bool passive = args.Contains("--passiv");
        var rule = Option("regel") is { } text ? TakingRule.Parse(text) : null;
        ulong? seed = Option("fro") is { } s ? ulong.Parse(s) : null;

        MissionPlanPlayer? Plan(Mission m) => passive || !File.Exists(Path.Combine(dataDir, "ai", "uppdrag", m.Id + ".json"))
            ? null : new MissionPlanPlayer(MissionPlan.Parse(Read($"ai/uppdrag/{m.Id}.json"), data));

        var other = Option("plan") is { } name ? MissionPlan.Parse(Read($"ai/uppdrag/{name}.json"), data) : null;
        var id = args.FirstOrDefault(a => !a.StartsWith("--"));
        if (id is null)
        {
            foreach (var m in data.Campaign.Missions)
            {
                foreach (ulong k in new[] { m.Seed, 7UL, 23UL })
                    Console.WriteLine($"{m.Number,2} {m.Id,-16} frö {k,5}: {Result(Play(m, data, Plan(m), k, rule))}   utan att göra något: {Result(Play(m, data, null, k, rule))}");
            }
            return 0;
        }

        var mission = data.Campaign.Find(id) ?? throw new ArgumentException($"Inget uppdrag heter {id}");
        var state = GameState.NewMatch(MatchSetup.ForMission(mission, data, seed));
        var plan = other is null || passive ? Plan(mission) : new MissionPlanPlayer(other);
        var pace = rule is null ? null : new TakingPace(rule, state);
        int until = Option("minut") is { } minute ? int.Parse(minute) : args.Contains("--karta") ? 0 : 90;
        for (int m = 1; m <= until && state.Mission!.Outcome == MissionOutcome.Ongoing; m++)
        {
            for (int t = 0; t < 60 * GameState.TicksPerSecond && state.Mission.Outcome == MissionOutcome.Ongoing; t++)
                Tick(state, pace, plan);
            Console.WriteLine($"{m,3} {Line(state)}");
        }
        foreach (var p in plan?.Problems ?? new List<string>()) Console.WriteLine($"Problem: {p}");
        if (plan is { Finished: false }) Console.WriteLine("Spelplanen hann inte bli klar.");
        Console.WriteLine(Result(state));
        if (args.Contains("--karta")) Draw(state);
        if (args.Contains("--byggnader")) List(state);
        if (args.Contains("--folk"))
            foreach (var p in state.People) Console.WriteLine($"{p.Owner} {p.Id,3} {p.Role,-8} {p.Profession,-14} {p.Job,-12} mål {p.Target,3} humör {p.Mood,3} på {p.Tile.X},{p.Tile.Y} {(p.Carrying >= 0 ? data.Goods[p.Carrying].Id : "")}");
        return 0;
    }

    private static GameState Play(Mission mission, GameData data, MissionPlanPlayer? plan, ulong seed, TakingRule? rule)
    {
        var state = GameState.NewMatch(MatchSetup.ForMission(mission, data, seed));
        var pace = rule is null ? null : new TakingPace(rule, state);
        while (state.Mission!.Outcome == MissionOutcome.Ongoing && state.TickCount < 120 * 600)
            Tick(state, pace, plan);
        return state;
    }

    private static void Tick(GameState state, TakingPace? pace, MissionPlanPlayer? plan)
    {
        var commands = plan?.Next(state) ?? new List<Command>();
        if (pace is null) state.Tick(commands);
        else pace.Tick(commands);
    }

    private static string Result(GameState s)
    {
        var m = s.Mission!;
        string how = m.Outcome switch { MissionOutcome.Won => "vunnet", MissionOutcome.Lost => "förlorat", _ => "inte avgjort" };
        return $"{how} efter {s.TickCount / 600.0:F1} min" + (m.Mission.TimeLimit > 0 ? $" av {m.Mission.TimeLimit / 600}" : "") +
            (m.Mission.Neighbour is not null ? $", {s.ArmySize(0)} soldater kvar, {s.Players[0].SoldiersLost} gav upp" : "");
    }

    private static string Line(GameState s)
    {
        var goals = string.Join("  ", s.Mission!.Mission.Goals.Select((g, i) => $"{g.Kind}:{s.Progress(i).Done}/{s.Progress(i).Need}"));
        var me = s.People.Where(p => p.Owner == 0).ToList();
        string Stock(string id) => $"{id}:{s.Stored(0, s.Data.GoodIndex(id))}";
        int foes = s.People.Count(p => p.Owner == 1 && p.Role == PersonRole.Soldier);
        return $"{goals} | folk {me.Count(p => p.Role != PersonRole.Soldier)} ledigabärare {me.Count(p => p.Role == PersonRole.Carrier && p.Job == PersonJob.Idle)} armé {s.ArmySize(0)} fiender {foes} gav upp {s.Players[0].GaveUp} | " +
            string.Join(" ", new[] { "brador", "sten", "ved", "kaffe", "verktyg", "knackebrod" }.Select(Stock)) +
            $" | hus {s.Buildings.Count(b => b.Owner == 0 && b.Stage == BuildingStage.Done)}/{s.Buildings.Count(b => b.Owner == 0)}";
    }

    private static void List(GameState s)
    {
        foreach (var b in s.Buildings)
        {
            string Goods(Func<int, int> count) => string.Join(" ", Enumerable.Range(0, s.Data.Goods.Count).Where(g => count(g) > 0).Select(g => $"{s.Data.Goods[g].Id}:{count(g)}"));
            Console.WriteLine($"{b.Owner} {b.Def.Id,-17} {b.Origin.X,3},{b.Origin.Y,-3} {b.Stage,-12} {(b.WorkerId >= 0 ? "arbetare" : "-"),-8} in {{{Goods(b.InputCount)}}} ut {{{Goods(b.OutputCount)}}}{(b.IsTaken ? " taget" : "")}");
        }
    }

    /// <summary>Kartan som text: terrängen, stigarna (+), husen med sin första bokstav och dörrarna (').</summary>
    internal static void Draw(GameState s)
    {
        Console.WriteLine("    " + string.Concat(Enumerable.Range(0, s.MapWidth).Select(x => x % 10 == 0 ? (char)('0' + x / 10 % 10) : ' ')));
        Console.WriteLine("    " + string.Concat(Enumerable.Range(0, s.MapWidth).Select(x => (char)('0' + x % 10))));
        for (int y = 0; y < s.MapHeight; y++)
        {
            var row = new System.Text.StringBuilder($"{y,3} ");
            for (int x = 0; x < s.MapWidth; x++)
            {
                var p = new TilePoint(x, y);
                int on = s.Map.OccupantAt(p);
                char c = s.Map.TerrainAt(p) switch
                {
                    Terrain.Clearing => '.', Terrain.Forest => 'f', Terrain.Stony => 'o', Terrain.Meadow => '"', Terrain.Bog => '~', Terrain.Water => 'w',
                    Terrain.ScrapHeap => '%', Terrain.RaspberryThicket => 'h', Terrain.PlumTree => 'p', Terrain.Road => '=', _ => ':',
                };
                if (s.Map.PathAt(p) != PathState.None) c = '+';
                if (s.Buildings.Any(b => b.Entrance == p)) c = '\'';
                if (on > 0) c = char.ToUpperInvariant(s.Buildings[on - 1].Def.Id[0]);
                if (s.People.Any(q => q.Tile == p && q.Role == PersonRole.Soldier)) c = s.People.First(q => q.Tile == p && q.Role == PersonRole.Soldier).Owner == 0 ? '1' : '2';
                row.Append(c);
            }
            Console.WriteLine(row);
        }
    }
}
