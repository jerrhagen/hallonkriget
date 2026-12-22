using Hallonkriget.Sim.Advice;
using Hallonkriget.Sim.Campaign;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Tests.Campaign;

namespace Hallonkriget.Sim.Tests.Advice;

/// <summary>Sixten som lärare i kampanjen: råden i "uppdrag" i data/radgivare.json.</summary>
public class LessonTests
{
    private static Advisor Teacher(IReadOnlyList<Lesson> lessons, bool chatter = true) =>
        new(AdvisorLines.Parse(TestData.Read("radgivare.json"), Faction.Torpet), 0) { Lessons = lessons, Chatter = chatter };

    private static Lesson[] Of(string mission) => Lesson.Parse(TestData.Read("radgivare.json"), mission, TestData.Game);

    private static List<Remark> Listen(GameState s, Advisor advisor, int ticks)
    {
        var said = new List<Remark>();
        for (int i = 0; i < ticks; i++)
        {
            s.Run(1);
            if (advisor.Update(s) is { } r) said.Add(r);
        }
        return said;
    }

    private static readonly Lesson[] Two =
    {
        new(Array.Empty<MissionCondition>(), new[] { new MissionCondition(ConditionKind.Placed, TestData.Game.Building("brunnen").Index, 1) }, "Bygg brunnen."),
        new(new[] { new MissionCondition(ConditionKind.Minute, -1, 3) }, Array.Empty<MissionCondition>(), "Tre minuter."),
    };

    private static GameState Empty() => TestMission.Start(""" "start": { "stock": { "brador": 5, "sten": 5 }, "people": { "barare": 3 } }, "buildings": ["brunnen"], "goals": [ { "make": "agg" } ]""");

    [Fact]
    public void AnAdviceIsRepeatedUntilItIsFollowed()
    {
        var s = Empty();
        var advisor = Teacher(Two);
        var said = Listen(s, advisor, Advisor.LessonRepeat + 50);
        Assert.Equal(new[] { "Bygg brunnen.", "Bygg brunnen." }, said.Select(r => r.Text));
        Assert.True(said[0].Tick <= 20);
        Assert.Null(said[0].Warning);
        s.Give(CommandType.PlaceBuilding, TestData.Game.Building("brunnen").Index, 12, 12);
        said = Listen(s, advisor, 5 * 600);
        Assert.DoesNotContain(said, r => r.Text == "Bygg brunnen.");
        Assert.Single(said, r => r.Text == "Tre minuter.");
    }

    [Fact]
    public void AdviceGoesSilentWithTheChatter() => Assert.Empty(Listen(Empty(), Teacher(Two, chatter: false), 600));

    [Fact]
    public void AnOrdinaryMatchHasNoAdvice() => Assert.Empty(Of("hemmanet"));

    /// <summary>Varje uppdrag börjar med ett råd om något som inte är gjort, och råden handlar bara om det som är upplåst.</summary>
    [Theory, MemberData(nameof(CampaignTests.All), MemberType = typeof(CampaignTests))]
    public void EveryMissionHasATeacher(string id)
    {
        var mission = TestData.Game.Campaign.Find(id)!;
        var lessons = Of(id);
        Assert.InRange(lessons.Length, 5, 12);
        var s = GameState.NewMatch(MatchSetup.ForMission(mission, TestData.Game));
        foreach (var l in lessons.Where(l => l.Until.Length > 0)) Assert.False(s.MeetsAll(0, l.Until), $"redan gjort från början: {l.Text}");
        foreach (var c in lessons.SelectMany(l => l.Until))
        {
            if (c.Kind is ConditionKind.Placed or ConditionKind.Built) Assert.True(mission.Unlocked[c.Index], TestData.Game.Buildings[c.Index].Id);
            if (c.Kind == ConditionKind.Equipped) Assert.True(mission.Units[c.Index], TestData.Game.Units[c.Index].Id);
        }
        // Det som är nytt i uppdraget nämns.
        foreach (int b in mission.NewBuildings.Where(b => !TestData.Game.Buildings[b].IsWall))
            Assert.True(lessons.SelectMany(l => l.Until).Any(c => c.Kind is ConditionKind.Placed && c.Index == b)
                || lessons.Any(l => l.Text.Contains(TestData.Game.Buildings[b].Name)), $"inget råd om {TestData.Game.Buildings[b].Id}");
        var said = Listen(s, Teacher(lessons), 100);
        Assert.Equal(lessons[0].Text, said[0].Text);
    }
}
