using System.Collections.Concurrent;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.Tests.Stability;
using Xunit.Abstractions;

namespace Hallonkriget.Sim.Tests.Ai;

/// <summary>
/// Datorerna tänker en gång i sekunden, var och en på sitt tick. Den som tänker samtidigt som logens kö betas av får sin första
/// trupp färdig först, går först till hallonsnåret och får ta emot anfallet där. Det var alltid spelare 0, som vann 46,8 matcher av
/// 100 på en helt spegelvänd karta (F53). Nu lottas turen.
/// </summary>
[Collection(HeavyTests.Name)]
public class TurnOrderTests(ITestOutputHelper output)
{
    private static readonly IReadOnlyList<Command> None = Array.Empty<Command>();

    private static GameState Match(MapDef map, ulong seed, params Faction[] factions) =>
        GameState.NewMatch(MatchSetup.OnMap(seed, map, TestData.Game, factions.Select(f => new PlayerSetup(f, true)).ToArray()));

    /// <summary>Ticket i sekunden då var och en tänker, sett på det första huset i byggordningen.</summary>
    private static int[] Turns(GameState s)
    {
        var turns = Enumerable.Repeat(-1, s.Players.Count).ToArray();
        for (int t = 0; t < GameState.TicksPerSecond; t++)
        {
            s.Tick(None);
            for (int p = 0; p < turns.Length; p++) if (turns[p] < 0 && s.Computer(p)!.NextStep > 0) turns[p] = t;
        }
        return turns;
    }

    [Fact]
    public void WhoThinksFirstIsDrawnAndDoesNotFollowTheNumber()
    {
        var map = MirroredComputerTests.Mirrored();
        const int matches = 200;
        int first = Enumerable.Range(1, matches).Count(seed => Turns(Match(map, (ulong)seed, Faction.Torpet, Faction.Torpet)) is var t && t[0] == 0 && t[1] != 0);
        // Slumpen ensam ger ungefär 14 hit eller dit.
        Assert.InRange(first, 70, 130);
    }

    [Fact]
    public void EveryoneHasATurnOfTheirOwn()
    {
        for (ulong seed = 1; seed <= 5; seed++)
        {
            var turns = Turns(Match(TestData.Map("hallonbacken"), seed, Faction.Torpet, Faction.Storgarden, Faction.Torpet, Faction.Storgarden));
            Assert.DoesNotContain(-1, turns);
            Assert.Equal(4, turns.Distinct().Count());
        }
    }

    /// <summary>
    /// Samma läger och samma karta, med startplatserna bytta i varannan match: numret i listan ska inte avgöra. Åtta matcher i varje
    /// testkörning, som ser att alla får soldater vilken tur de än har. Med HALLON_LANGKORNING=40 spelas 3 200, och då märks tre på hundra.
    /// Varje match har sitt eget frö: matcher med samma frö delar lottningen och hänger ihop, och då räknas slumpen för snålt.
    /// </summary>
    [Fact]
    public void TheNumberInTheListDoesNotDecideTheMatch()
    {
        var maps = new[] { "grannarna", "slatten", "skogstjarnen", "myrbacken" }.Select(TestData.Map).ToArray();
        int matches = Math.Max(8, 80 * LongMatchTests.Rounds);
        var winners = new int[matches];
        var unarmed = new ConcurrentBag<string>();
        Parallel.ForEach(Partitioner.Create(Enumerable.Range(0, matches), EnumerablePartitionerOptions.NoBuffering), i =>
        {
            var map = maps[i % 4];
            if (i / 4 % 2 == 1) map = map with { Starts = Enumerable.Reverse(map.Starts).ToArray(), Territories = Enumerable.Reverse(map.Territories).ToArray() };
            var faction = (Faction)(i / 8 % 2);
            var s = Match(map, (ulong)(7000 + i), faction, faction);
            var most = new int[2];
            while (s.Winner < 0 && s.TickCount < 120 * 600)
            {
                s.Tick(None);
                if (s.TickCount % 600 == 0) for (byte p = 0; p < 2; p++) most[p] = Math.Max(most[p], s.ArmySize(p));
            }
            winners[i] = s.Winner;
            for (int p = 0; p < 2; p++) if (most[p] < 4) unarmed.Add($"{map.Id}, frö {7000 + i}: spelare {p} hade aldrig fler än {most[p]} soldater");
        });
        Assert.True(unarmed.IsEmpty, string.Join("\n", unarmed));
        int first = winners.Count(w => w == 0), decided = winners.Count(w => w >= 0);
        double share = 100.0 * first / decided, chance = 150 / Math.Sqrt(decided);
        output.WriteLine($"Spelare 0 vann {share:F1} av 100 i {decided} avgjorda matcher (slumpen ensam: 50 ± {chance:F1})");
        Assert.True(Math.Abs(share - 50) <= chance, $"spelare 0 vann {share:F1} av 100 i {decided} matcher, och slumpen ensam ger högst {chance:F1} hit eller dit");
    }
}
