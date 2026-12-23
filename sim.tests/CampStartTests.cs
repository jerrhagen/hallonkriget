using Hallonkriget.Sim.Advice;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Campaign;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Map;

namespace Hallonkriget.Sim.Tests;

/// <summary>Lägren skiljer sig från första minuten (data/start.json): Torpets höns och rosteri, Storgårdens ko och mjölkpall.</summary>
public class CampStartTests
{
    private const int Minute = 600;

    private static GameState Match(string map, Faction first = Faction.Torpet, bool computer = false, MatchStart start = MatchStart.Normal)
    {
        var def = TestData.Map(map);
        return GameState.NewMatch(MatchSetup.OnMap(5, def, TestData.Game, def.Starts.Select((_, i) => new PlayerSetup((Faction)(((int)first + i) % 2), computer)).ToArray()) with { Start = start });
    }

    private static int G(string id) => TestData.Game.GoodIndex(id);

    private static IEnumerable<string> Houses(GameState s, int player) => s.Buildings.Where(b => b.Owner == player && b.Def.Buildable).Select(b => b.Def.Id).Order();

    [Theory, MemberData(nameof(QuickStartTests.Maps), MemberType = typeof(QuickStartTests))]
    public void EachCampHasItsOwnFirstHousesOnEveryMap(string map)
    {
        foreach (var first in new[] { Faction.Torpet, Faction.Storgarden })
        {
            var s = Match(map, first);
            foreach (var p in s.Players)
            {
                Assert.Equal(p.Faction == Faction.Torpet ? new[] { "honshuset", "rosteriet" } : new[] { "ladugarden", "mjolkpallen" }, Houses(s, p.Id));
                Assert.All(s.Buildings.Where(b => b.Owner == p.Id), b => Assert.Equal(BuildingStage.Done, b.Stage));
            }
        }
    }

    /// <summary>En karta för en har ingen granne att skilja sig från, och där står bara stugan, som i uppdragen.</summary>
    [Fact]
    public void AFarmWithoutNeighboursStartsWithTheCottage()
    {
        var s = GameState.NewMatch(MatchSetup.OnMap(1, TestData.Map("hemmanet"), TestData.Game, (Faction.Torpet, false)));
        Assert.Single(s.Buildings);
    }

    /// <summary>
    /// De första tio minuterna, utan att någon gör något: Torpet har rostat sin säd till kaffe, Storgården har fått kaffe för
    /// mjölken. Sedan är det slut, och var och en vet vad den behöver bygga.
    /// </summary>
    [Fact]
    public void TheFirstCoffeeComesInDifferentWays()
    {
        var s = Match("grannarna");
        for (int i = 0; i < 10 * Minute; i++) s.Tick(Array.Empty<Command>());
        var (torpet, storgarden) = (s.Players[0], s.Players[1]);
        Assert.True(torpet.Produced[G("surrogatkaffe")] >= 4);
        Assert.Equal(0, torpet.Produced[G("kaffe")]);
        Assert.True(storgarden.Produced[G("kaffe")] >= 3);
        Assert.Equal(0, storgarden.Produced[G("surrogatkaffe")]);
        Assert.True(torpet.Produced[G("agg")] > 0);
        Assert.True(storgarden.Produced[G("mjolk")] > 0);
    }

    /// <summary>Mejeribilen kommer inte på söndagen. Rosteriet bryr sig inte om vilken dag det är.</summary>
    [Fact]
    public void OnSundaysOnlyTheRoastingGoesOn()
    {
        var s = Match("grannarna");
        while (!GameClock.IsSunday(s.TickCount))
        {
            foreach (var p in s.People) p.Mood = s.MaxMood(p);
            s.Tick(Array.Empty<Command>());
        }
        foreach (var b in s.Buildings)
        {
            while (b.Def.Id == "rosteriet" && b.TakeOutput(G("surrogatkaffe"))) { }
            if (b.Def.Id == "rosteriet") for (int i = 0; i < 2; i++) { b.PutInput(G("sad")); b.PutInput(G("ved")); }
            if (b.Def.Id == "mjolkpallen") for (int i = 0; i < 5; i++) b.PutInput(G("mjolk"));
        }
        int roasted = s.Players[0].Produced[G("surrogatkaffe")], bought = s.Players[1].Produced[G("kaffe")];
        while (GameClock.IsSunday(s.TickCount))
        {
            foreach (var p in s.People) p.Mood = s.MaxMood(p);
            s.Tick(Array.Empty<Command>());
        }
        Assert.True(s.Players[0].Produced[G("surrogatkaffe")] > roasted);
        Assert.Equal(bought, s.Players[1].Produced[G("kaffe")]);
    }

    /// <summary>Rådgivaren ber inte om det som redan står, och de två säger olika saker i olika ordning.</summary>
    [Theory, InlineData(Faction.Torpet, "akern"), InlineData(Faction.Storgarden, "angen")]
    public void TheFirstAdviceIsAboutTheCampsOwnTroubles(Faction me, string first)
    {
        var s = Match("grannarna", me);
        var lessons = Lesson.ParseMatch(TestData.Read("radgivare.json"), me, TestData.Game);
        Assert.All(lessons, l => Assert.False(l.IsFollowed(s, 0), $"redan gjort från början: {l.Text}"));
        int Asks(string id) => Array.FindIndex(lessons, l => l.Until.Any(c => c.Kind == ConditionKind.Placed && c.Index == TestData.Game.Building(id).Index));
        Assert.InRange(Asks(first), 0, Asks("lanthandeln") - 1);
        Assert.Contains(me == Faction.Torpet ? "rosteri" : "ko", lessons[0].Text);
    }

    [Fact]
    public void TheQuickStartKeepsTheDifference()
    {
        var s = Match("grannarna", start: MatchStart.Quick);
        Assert.Subset(Houses(s, 0).ToHashSet(), new HashSet<string> { "honshuset", "rosteriet" });
        Assert.Subset(Houses(s, 1).ToHashSet(), new HashSet<string> { "ladugarden", "mjolkpallen", "angen" });
        Assert.DoesNotContain("rosteriet", Houses(s, 1));
        Assert.DoesNotContain("ladugarden", Houses(s, 0));
    }
}
