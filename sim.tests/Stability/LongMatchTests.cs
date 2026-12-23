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
        return GameState.NewMatch(MatchSetup.OnMap((ulong)(9000 + index), map, TestData.Game, players) with { Start = (index + (int)level) % 2 == 0 ? MatchStart.Normal : MatchStart.Quick });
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
