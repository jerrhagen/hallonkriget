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
    public void ThePathIsDrawnWhenTheDoorReachesTheStorage()
    {
        var s = Empty();
        int well = TestData.Game.Building("brunnen").Index;
        var advice = new Lesson(Array.Empty<MissionCondition>(), Array.Empty<MissionCondition>(), "Dra en stig.", well);
        Assert.False(advice.Once);
        Assert.False(advice.IsFollowed(s, 0));
        s.Give(CommandType.PlaceBuilding, well, 12, 12);
        s.Run(1);
        var b = s.Buildings.Single(x => x.Def.Index == well);
        s.Give(CommandType.PlanPath, b.Entrance.X, b.Entrance.Y);
        s.Run(1);
        Assert.False(advice.IsFollowed(s, 0));
        foreach (var p in s.PathHome(b)) s.Give(CommandType.PlanPath, p.X, p.Y);
        s.Run(1);
        Assert.True(advice.IsFollowed(s, 0));
    }

    [Fact]
    public void RecruitsAreCountedFromTheQueueToTheUnit()
    {
        var farm = new Farm(start: new Hallonkriget.Sim.Map.TilePoint(5, 5));
        var advice = new Lesson(Array.Empty<MissionCondition>(), Array.Empty<MissionCondition>(), "Folk.", Recruits: 2);
        Assert.False(advice.Once);
        farm.State.SpawnPerson(0, Hallonkriget.Sim.People.PersonRole.Recruit, farm.Home.Entrance);
        Assert.False(advice.IsFollowed(farm.State, 0));
        farm.State.Players[0].Equipped[TestData.Game.Unit("rafsbrigaden").Index]++;
        Assert.True(advice.IsFollowed(farm.State, 0));
    }

    /// <summary>Den som har ställt snickarboden på räfsor har gjort det rådet bad om, fast ingen räfsa är klar än.</summary>
    [Fact]
    public void AChosenRecipeIsEnough()
    {
        var farm = new Farm(start: new Hallonkriget.Sim.Map.TilePoint(5, 5));
        int rake = TestData.Game.GoodIndex("rafsa");
        var advice = new Lesson(Array.Empty<MissionCondition>(), new[] { new MissionCondition(ConditionKind.Made, rake, 1) }, "Välj räfsor.", Choose: rake);
        var shop = farm.PlaceDone("snickarboden", 20, 20);
        Assert.False(advice.IsFollowed(farm.State, 0));
        farm.State.Give(CommandType.SelectRecipe, shop.Id, Array.FindIndex(shop.Def.Recipes, r => r.Out[0].Good == rake));
        farm.State.Run(1);
        Assert.True(advice.IsFollowed(farm.State, 0));
        Assert.Contains(Of("gassen"), l => l.Choose == rake);
    }

    /// <summary>Tre fällor är utlagda på Sixtens ord. När de har slagit igen tjatar han inte om dem.</summary>
    [Fact]
    public void AFollowedAdviceIsNotRepeatedWhenItIsUndone()
    {
        var s = Empty();
        int well = TestData.Game.Building("brunnen").Index;
        var advisor = Teacher(new Lesson[] { new(Array.Empty<MissionCondition>(), new[] { new MissionCondition(ConditionKind.Placed, well, 1) }, "Bygg brunnen.") });
        Assert.Contains(Listen(s, advisor, 100), r => r.Text == "Bygg brunnen.");
        s.Give(CommandType.PlaceBuilding, well, 12, 12);
        Listen(s, advisor, 100);
        s.Give(CommandType.Demolish, s.Buildings.Single(b => b.Def.Index == well).Id);
        Assert.DoesNotContain(Listen(s, advisor, 3 * Advisor.LessonRepeat), r => r.Text == "Bygg brunnen.");
    }

    [Fact]
    public void AnIgnoredAdviceLetsTheNextOneThrough()
    {
        var never = new[] { new MissionCondition(ConditionKind.Traps, -1, 1) };
        var other = new[] { new MissionCondition(ConditionKind.Traps, -1, 2) };
        var advisor = Teacher(new Lesson[] { new(Array.Empty<MissionCondition>(), never, "Ett."), new(Array.Empty<MissionCondition>(), other, "Två.") });
        var said = Listen(Empty(), advisor, 4 * Advisor.LessonRepeat + 50).Where(r => r.Warning is null).Select(r => r.Text).ToList();
        Assert.Equal(new[] { "Ett.", "Ett.", "Två.", "Två.", "Ett." }, said.Take(5));
        Assert.Equal("Ett.", advisor.Current!.Text);
    }

    [Fact]
    public void AdviceGoesSilentWithTheChatter() => Assert.Empty(Listen(Empty(), Teacher(Two, chatter: false), 600));

    [Fact]
    public void AnOrdinaryMatchHasNoAdvice() => Assert.Empty(Of("hemmanet"));

    /// <summary>Den som börjar med en vanlig match får veta vad som ska göras. Det som nämns går att bygga i det lägret.</summary>
    [Theory, InlineData(Faction.Torpet), InlineData(Faction.Storgarden)]
    public void AMatchStartsWithAdvice(Faction faction)
    {
        var lessons = Lesson.ParseMatch(TestData.Read("radgivare.json"), faction, TestData.Game);
        Assert.InRange(lessons.Length, 10, 28);
        var farm = new Farm(start: new Hallonkriget.Sim.Map.TilePoint(5, 5));
        foreach (var l in lessons) Assert.False(l.IsFollowed(farm.State, 0), l.Text);
        foreach (var c in lessons.SelectMany(l => l.Until).Where(c => c.Kind == ConditionKind.Placed))
            Assert.True(TestData.Game.Buildings[c.Index].AllowedFor(faction), TestData.Game.Buildings[c.Index].Id);
        Assert.Equal(lessons[0].Text, Listen(farm.State, Teacher(lessons), 100)[0].Text);
    }

    /// <summary>Varje uppdrag börjar med ett råd om något som inte är gjort, och råden handlar bara om det som är upplåst.</summary>
    [Theory, MemberData(nameof(CampaignTests.All), MemberType = typeof(CampaignTests))]
    public void EveryMissionHasATeacher(string id)
    {
        var mission = TestData.Game.Campaign.Find(id)!;
        var lessons = Of(id);
        Assert.InRange(lessons.Length, 5, 12);
        var s = GameState.NewMatch(MatchSetup.ForMission(mission, TestData.Game));
        foreach (var l in lessons) Assert.False(l.IsFollowed(s, 0), $"redan gjort från början: {l.Text}");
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
