using System.Collections.Concurrent;
using Hallonkriget.Sim.Advice;
using Hallonkriget.Sim.Campaign;
using Hallonkriget.Sim.Commands;
using Xunit.Abstractions;

namespace Hallonkriget.Sim.Tests.Stability;

/// <summary>
/// Inspector i varje tick av matcher där datorn spelar och en spelare trycker på allt, och av kampanjens uppdrag. Det som
/// inte står i kontrollsumman ska följa av det som står där, kartan och husen ska säga samma sak, och inget ska hänga sig.
/// HALLON_LANGKORNING gör det längre, som i LongMatchTests.
/// </summary>
[Collection(HeavyTests.Name)]
public class InspectionTests(ITestOutputHelper output)
{
    private static readonly string[] Maps = { "grannarna", "slatten", "skogstjarnen", "myrbacken", "hallonbacken" };

    [Fact]
    public void TheStateHoldsTogetherInAMatch()
    {
        int rounds = LongMatchTests.Rounds, minutes = rounds > 0 ? 120 : 25;
        Run(Enumerable.Range(0, rounds > 0 ? rounds * Maps.Length : 4).ToList(), i =>
        {
            var state = LongMatchTests.Match(TestData.Map(Maps[(i + 1) % Maps.Length]), i, (Difficulty)(i % 3));
            // En av tre matcher får datorn spela ifred, och en av tre trycker spelaren mycket.
            var random = i % 3 == 0 ? null : new RandomCommands((ulong)(700 + i), percent: i % 3 == 1 ? 6 : 40);
            return ($"{Maps[(i + 1) % Maps.Length]} {i}", state, () => random?.Next(state, _ => true) ?? new List<Command>(), minutes * 600);
        });
    }

    /// <summary>Två lag som skickar lass till varandra, och en spelare som trycker på allt: också det HumanReturns och SendGoods gör.</summary>
    [Fact]
    public void TheStateHoldsTogetherWithTeams()
    {
        int rounds = LongMatchTests.Rounds, minutes = rounds > 0 ? 120 : 25;
        Run(Enumerable.Range(0, Math.Max(1, rounds)).ToList(), i =>
        {
            var state = LongMatchTests.TeamMatch(TestData.Map(i % 2 == 0 ? "hallonbacken" : "grannarna"), i + 1, (Difficulty)(i % 3));
            var random = new RandomCommands((ulong)(900 + i), percent: 6);
            var loads = new Determinism.Rng((ulong)(60 + i));
            return ($"lag {i}", state, () =>
            {
                var commands = random.Next(state, _ => true);
                LongMatchTests.SendLoads(state, commands, loads);
                return commands;
            }, minutes * 600);
        });
    }

    /// <summary>Slagfälten, där inget av gårdens hus finns: spelaren trycker på allt, också på det som inte går där.</summary>
    [Fact]
    public void TheStateHoldsTogetherOnABattlefield()
    {
        Run(Enumerable.Range(0, Math.Max(4, 4 * LongMatchTests.Rounds)).ToList(), i =>
        {
            string map = i % 2 == 0 ? "slagfaltet" : "stora_slaget";
            var state = LongMatchTests.Match(TestData.Map(map), i, (Difficulty)(i % 3));
            var random = i % 4 == 0 ? null : new RandomCommands((ulong)(500 + i), percent: i % 4 == 3 ? 40 : 6);
            return ($"{map} {i}", state, () => random?.Next(state, _ => true) ?? new List<Command>(), 25 * 600);
        });
    }

    [Fact]
    public void TheStateHoldsTogetherInAMission()
    {
        var missions = TestData.Game.Campaign.Missions;
        Run(Enumerable.Range(0, LongMatchTests.Rounds > 0 ? 2 * missions.Count : 3).ToList(), i =>
        {
            var mission = missions[LongMatchTests.Rounds > 0 ? i % missions.Count : missions.Count - 2 - 3 * i];
            var state = GameState.NewMatch(MatchSetup.ForMission(mission, TestData.Game, (ulong)(90 + i)));
            var pilot = new MissionPlanPlayer(MissionPlan.Parse(TestData.Read(Path.Combine("ai", "uppdrag", mission.Id + ".json")), TestData.Game));
            var random = i < missions.Count ? null : new RandomCommands((ulong)(800 + i), percent: 6);
            return ($"uppdrag {mission.Id} {i}", state, () =>
            {
                var commands = random?.Next(state, _ => true) ?? new List<Command>();
                commands.AddRange(pilot.Next(state));
                return commands;
            }, 45 * 600);
        });
    }

    /// <summary>Rådgivaren som spelet skapar honom (AdvisorCorner.AdvisorFor), med råden för uppdraget eller för en vanlig match.</summary>
    private static Advisor AdvisorFor(GameState state, byte player)
    {
        var faction = state.Players[player].Faction;
        string file = TestData.Read("radgivare.json");
        var lessons = state.Mission is { } mission ? Lesson.Parse(file, mission.Mission.Id, state.Data) : Lesson.ParseMatch(file, faction, state.Data, state.Start);
        return new Advisor(AdvisorLines.Parse(file, faction), player) { Lessons = lessons, Firsts = new FirstTimes(file, faction, player) };
    }

    private void Run(List<int> jobs, Func<int, (string Name, GameState State, Func<List<Command>> Commands, int Ticks)> start)
    {
        var found = new ConcurrentBag<string>();
        Parallel.ForEach(jobs, job =>
        {
            var (name, state, commands, ticks) = start(job);
            var inspector = new Inspector(state);
            var advisors = Enumerable.Range(0, state.Players.Count).Select(p => AdvisorFor(state, (byte)p)).ToList();
            try
            {
                while (state.TickCount < ticks && state.Winner < 0 && state.Mission is not { Outcome: not MissionOutcome.Ongoing })
                {
                    state.Tick(commands());
                    inspector.Check();
                    if (state.TickCount % 10 == 1) inspector.Linger();
                    // Rådgivaren ser allt som händer, också det ingen spelare skulle göra. Han får inte kasta för det.
                    foreach (var advisor in advisors) advisor.Update(state);
                }
            }
            catch (Exception e)
            {
                found.Add($"{name}: [undantag] tick {state.TickCount} {e}");
            }
            foreach (var f in inspector.Found.Take(15)) found.Add($"{name}: {f}");
            if (inspector.Found.Count > 15) found.Add($"{name}: och {inspector.Found.Count - 15} till");
        });
        foreach (var f in found.OrderBy(f => f)) output.WriteLine(f);
        Assert.True(found.IsEmpty, string.Join("\n", found.OrderBy(f => f)));
    }
}
