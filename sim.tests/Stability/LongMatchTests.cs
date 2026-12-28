using System.Collections.Concurrent;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Map;
using Xunit.Abstractions;

namespace Hallonkriget.Sim.Tests.Stability;

/// <summary>De här testerna tar all processorkraft, så de går för sig själva. Annars blir testerna som mäter tid röda.</summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public class HeavyTests
{
    public const string Name = "Tunga";
}

/// <summary>
/// Dator mot dator på alla kartor och svårighetsgrader med vakthunden på. Några få matcher i varje testkörning; med
/// HALLON_LANGKORNING=40 spelas 40 per karta och svårighetsgrad, och allt som hittas skrivs ut.
/// </summary>
[Collection(HeavyTests.Name)]
public class LongMatchTests(ITestOutputHelper output)
{
    private static readonly string[] Maps = { "grannarna", "slatten", "skogstjarnen", "myrbacken", "hallonbacken" };

    public static int Rounds => int.TryParse(Environment.GetEnvironmentVariable("HALLON_LANGKORNING"), out int n) ? n : 0;

    /// <summary>En match på kartan, med så många gårdar som får plats. Varannan med snabbstart.</summary>
    public static GameState Match(MapDef map, int index, Difficulty level)
    {
        var players = map.Starts.Select((_, i) => new PlayerSetup((i + index) % 2 == 0 ? Faction.Torpet : Faction.Storgarden, true, null, level)).ToArray();
        return GameState.NewMatch(MatchSetup.OnMap((ulong)(9000 + index), map, TestData.Game, players) with { Start = (index + (int)level) % 2 == 0 ? MatchStart.Normal : MatchStart.Quick, Sight = SightOf(index), Places = PlacesOf(index) });
    }

    /// <summary>I varannan match ser var och en bara det den ser. Datorerna spelar likadant ändå, för de ser allt.</summary>
    private static SightRule SightOf(int index) => index / 2 % 2 == 1 ? SightRule.Seen : SightRule.All;

    /// <summary>I två matcher av tre finns platserna, på de kartor som har några.</summary>
    private static PlaceRule PlacesOf(int index) => index % 3 == 0 ? PlaceRule.None : PlaceRule.Places;

    /// <summary>Matcher att leta strid i: svår dator och snabbstart på kartorna för två, de stridigaste först när listan skrevs.</summary>
    private static readonly (string Map, int Index)[] Quarrelsome =
    {
        ("grannarna", 13), ("myrbacken", 9), ("skogstjarnen", 5), ("slatten", 13), ("skogstjarnen", 3), ("myrbacken", 11), ("grannarna", 3), ("slatten", 5),
        ("grannarna", 11), ("myrbacken", 13),
    };

    private static readonly ConcurrentDictionary<(int Minutes, int Least), List<(string Map, int Index)>> Fighting = new();

    /// <summary>
    /// De två första matcherna i listan där det slåss i minst så många tick inom tiden, med de slumpade kommandon som
    /// ScratchTests och SaveMidBattleTests ger (frö 60 + index, fyra procent). Vilka matcher det är ändras med balansen och
    /// med kommandona, så de letas upp här i stället för att stå i proven.
    /// </summary>
    internal static List<(string Map, int Index)> MatchesWithFighting(int minutes, int least) => Fighting.GetOrAdd((minutes, least), _ =>
    {
        var found = new List<(string Map, int Index)>();
        foreach (var (mapId, index) in Quarrelsome)
        {
            var s = Match(TestData.Map(mapId), index, Difficulty.Hard);
            var random = new RandomCommands((ulong)(60 + index), percent: 4);
            int fights = 0;
            for (int t = 0; t < minutes * 600 && s.Winner < 0 && fights <= least; t++)
            {
                s.Tick(random.Next(s, _ => true));
                if (s.People.Any(p => p.Foe >= 0)) fights++;
            }
            if (fights > least) found.Add((mapId, index));
            if (found.Count == 2) return found;
        }
        throw new InvalidOperationException($"Bara {found.Count} av matcherna i listan har strid i {least} tick inom {minutes} minuter. Lägg till fler i LongMatchTests.Quarrelsome");
    });

    /// <summary>Två lag på kartan, datorn på alla gårdar: varannan gård i varje lag, eller de två första mot de två sista.</summary>
    public static GameState TeamMatch(MapDef map, int index, Difficulty level)
    {
        var players = map.Starts.Select((_, i) => new PlayerSetup((i + index) % 2 == 0 ? Faction.Torpet : Faction.Storgarden, true, null, level,
            Team: (byte)(1 + (index % 2 == 0 ? i % 2 : i / 2 % 2)))).ToArray();
        return GameState.NewMatch(MatchSetup.OnMap((ulong)(9500 + index), map, TestData.Game, players) with { Start = index % 2 == 0 ? MatchStart.Normal : MatchStart.Quick, Sight = SightOf(index), Places = PlacesOf(index) });
    }

    /// <summary>En gång i minuten skickar varje gård ett lass av något den har i förrådet till en lagkamrat.</summary>
    internal static void SendLoads(GameState s, List<Command> commands, Determinism.Rng rng)
    {
        if (s.TickCount % 600 != 0) return;
        for (byte p = 0; p < s.Players.Count; p++)
        {
            var mates = Enumerable.Range(0, s.Players.Count).Where(q => s.AreTeammates(p, q)).ToList();
            var store = s.Buildings.FirstOrDefault(b => b.Owner == p && b.Def.IsStorage && b.Stage == Hallonkriget.Sim.Buildings.BuildingStage.Done && !b.IsTaken);
            if (mates.Count == 0 || store is null) continue;
            var goods = Enumerable.Range(0, s.Data.Goods.Count).Where(g => store.OutputCount(g) > 0).ToList();
            if (goods.Count > 0) commands.Add(new Command(s.TickCount, p, CommandType.SendGoods, mates[rng.Next(mates.Count)], goods[rng.Next(goods.Count)], rng.Range(1, 12)));
        }
    }

    [Fact]
    public void NothingGetsStuckInLongMatches()
    {
        int rounds = Rounds, minutes = rounds > 0 ? 240 : 45;
        var jobs = (from map in Maps from level in Enum.GetValues<Difficulty>() from i in Enumerable.Range(0, Math.Max(1, rounds)) select (map, level, i)).ToList();
        if (rounds == 0) jobs = jobs.Where((_, k) => k % 3 == k / 3 % 3).ToList();
        var maps = Maps.ToDictionary(m => m, TestData.Map);
        var found = new ConcurrentBag<string>();
        var length = new ConcurrentBag<(string Match, int Minutes)>();
        Parallel.ForEach(jobs, job =>
        {
            var state = Match(maps[job.map], job.i, job.level);
            var dog = new Watchdog(state);
            string name = $"{job.map} {job.level} {job.i}";
            try
            {
                while (state.Winner < 0 && state.TickCount < (job.level == Difficulty.Easy ? Math.Min(minutes, 120) : minutes) * 600)
                {
                    state.Tick(Array.Empty<Command>());
                    // Ticket efter att leveranserna delades ut. Annars ser den som just blev ledig ut att inte ha något att göra.
                    if (state.TickCount % 10 == 1) dog.Look();
                    if (state.TickCount % 50 == 0) dog.CheckBooks();
                }
            }
            catch (Exception e)
            {
                found.Add($"{name}: [undantag] tick {state.TickCount} {e}");
            }
            foreach (var f in dog.Found) found.Add($"{name}: {f}");
            length.Add((name, state.Winner < 0 ? -1 : state.TickCount / 600));
        });
        foreach (var f in found.OrderBy(f => f)) output.WriteLine(f);
        if (rounds > 0)
        {
            foreach (var m in length.Where(l => l.Minutes < 0).OrderBy(l => l.Match)) output.WriteLine($"{m.Match}: ingen vinnare efter {minutes} minuter");
            if (Environment.GetEnvironmentVariable("HALLON_RAPPORT") is { } file)
                File.WriteAllLines(file, found.OrderBy(f => f).Concat(length.OrderBy(l => l.Match).Select(l => $"LÄNGD {l.Match}: {l.Minutes}")));
        }
        Assert.Empty(found);
    }
}
