using Hallonkriget.Sim.Advice;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Events;
using Hallonkriget.Sim.Map;

namespace Hallonkriget.Sim.Tests.Advice;

/// <summary>Det rådgivaren förklarar första gången det händer.</summary>
public class FirstTimesTests
{
    private static readonly string Json = TestData.Read("radgivare.json");

    private static GameState Match() => GameState.NewMatch(MatchSetup.OnMap(3, TestData.Map("grannarna"), TestData.Game, (Faction.Torpet, false), (Faction.Storgarden, true)));

    private static List<string> Said(GameState s, FirstTimes firsts, int ticks, Func<GameState, Command?>? play = null)
    {
        var said = new List<string>();
        for (int i = 0; i < ticks; i++)
        {
            s.Tick(play?.Invoke(s) is { } c ? new[] { c } : Array.Empty<Command>());
            firsts.Read(s);
            while (firsts.Next() is { } line) said.Add(line);
        }
        return said;
    }

    [Fact]
    public void HeTellsTheOneWhoHasNotTriedThatHeCanBeSent()
    {
        var said = Said(Match(), new FirstTimes(Json, Faction.Torpet, 0), FirstTimes.IntroduceAfter + 100);
        Assert.Single(said, l => l.Contains("högerklicka"));
        said = Said(Match(), new FirstTimes(Json, Faction.Torpet, 0), FirstTimes.IntroduceAfter + 100,
            s => s.TickCount == 50 ? new Command(50, 0, CommandType.SendScout, 30, 30, -1) : null);
        Assert.DoesNotContain(said, l => l.Contains("högerklicka"));
    }

    [Fact]
    public void EachThingIsSaidOnce()
    {
        var s = GameState.NewMatch(MatchSetup.OnMap(3, TestData.Map("grannarna"), TestData.Game, (Faction.Torpet, true), (Faction.Storgarden, true)));
        var said = Said(s, new FirstTimes(Json, Faction.Storgarden, 1), 35 * 600);
        Assert.Contains(said, l => l.Contains("pipan"));
        Assert.Equal(said.Count, said.Distinct().Count());
    }
}
