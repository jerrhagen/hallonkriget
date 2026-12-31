using Hallonkriget.Game.Ui;
using Hallonkriget.Sim.Advice;
using Hallonkriget.Sim.Campaign;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Sim.Tests.Advice;

/// <summary>Varslen vid hallonsnåret: ingen vinner där utan att det har sagts i god tid.</summary>
public class ThicketWatchTests
{
    private const int Minute = 600;
    private static int Hold => TestData.Game.Thicket!.HoldTicks;
    private static int Jam => TestData.Game.GoodIndex("sylt");

    private static GameState Match(Faction me = Faction.Torpet) => GameState.NewMatch(MatchSetup.OnMap(3, TestData.Map("grannarna"), TestData.Game,
        (me, false), (me == Faction.Torpet ? Faction.Storgarden : Faction.Torpet, false)));

    private static void Guard(GameState s, byte owner) => s.SpawnGroupForTest(owner, TestData.Game.Unit("rafsbrigaden"), 3, new TilePoint(47, 19));

    private static List<(int Tick, ThicketReport Report)> Watch(GameState s, ThicketWatch watch, int ticks)
    {
        var said = new List<(int, ThicketReport)>();
        for (int i = 0; i < ticks && s.Winner < 0; i++)
        {
            foreach (var p in s.People) p.Mood = s.MaxMood(p);
            s.Tick(Array.Empty<Command>());
            if (s.TickCount % 10 == 0 && watch.Update(s) is { } r) said.Add((s.TickCount, r));
        }
        return said;
    }

    [Fact]
    public void TheNeighboursVictoryIsAnnouncedInGoodTime()
    {
        var s = Match();
        Guard(s, 1);
        s.Players[1].Produced[Jam] = 99;
        ThicketWatch mine = new(0), theirs = new(1);
        var said = Watch(s, mine, Hold + Minute);
        Assert.Equal(1, s.Winner);
        Assert.Equal(new[] { ThicketNews.Taken, ThicketNews.Half, ThicketNews.Soon, ThicketNews.Last }, said.Select(r => r.Report.News));
        Assert.All(said, r => Assert.False(r.Report.Ours));
        // Den första raden kommer när de ställer sig där, och den som vill svara har hela tiden på sig.
        Assert.True(s.TickCount - said[0].Tick >= Hold - 100);
        Assert.InRange(said[2].Report.Left, 3 * Minute - 10, 3 * Minute);
        Assert.Null(theirs.Update(s));
    }

    [Fact]
    public void WithoutJamItSaysSo()
    {
        var s = Match();
        Guard(s, 0);
        // En burk räcker för att klockan ska gå, men inte för att vinna.
        s.Players[0].Produced[Jam] = 1;
        var said = Watch(s, new ThicketWatch(0), Hold + Minute);
        Assert.Equal(-1, s.Winner);
        Assert.Equal(ThicketNews.JamMissing, said[^1].Report.News);
        Assert.All(said, r => Assert.True(r.Report is { Ours: true, HasJam: false }));
    }

    /// <summary>Sjätte speltestet: vi stod i hallonen, den första burken blev kokt och klockan började gå, och ingen sade det.</summary>
    [Fact]
    public void ItIsSaidWhenTheClockStarts()
    {
        var s = Match();
        Guard(s, 0);
        ThicketWatch mine = new(0), theirs = new(1);
        var said = Watch(s, mine, Minute);
        Assert.Equal((ThicketNews.Taken, false), (Assert.Single(said).Report.News, said[0].Report.Counts));
        theirs.Update(s);
        s.Players[0].Produced[Jam] = TestData.Game.Thicket!.JarsToStart;
        said = Watch(s, mine, Minute);
        Assert.Equal((ThicketNews.Started, true, true), (Assert.Single(said).Report.News, said[0].Report.Ours, said[0].Report.Counts));
        Assert.Equal((ThicketNews.Started, false), (theirs.Update(s)!.News, theirs.Update(s) is not null));
        // Den som kommer in i ett laddat spel får inte höra det en gång till.
        var late = new ThicketWatch(0);
        late.StartFrom(s);
        Assert.Empty(Watch(s, late, 100));
    }

    /// <summary>Med sylten redan kokad går klockan från början, och då räcker det att säga vem som står där.</summary>
    [Fact]
    public void WithJamInTheCellarTheClockIsNotAnnouncedTwice()
    {
        var s = Match();
        s.Players[0].Produced[Jam] = 1;
        Guard(s, 0);
        Assert.Equal((ThicketNews.Taken, true), (Assert.Single(Watch(s, new ThicketWatch(0), Minute)).Report.News, true));
    }

    /// <summary>Kameran går till dem som står kvar, inte till den som är på väg efter någon i utkanten.</summary>
    [Fact]
    public void TheCameraGoesToTheCrowdAndNotToTheStraggler()
    {
        var s = Match();
        s.SpawnGroupForTest(0, TestData.Game.Unit("rafsbrigaden"), 1, new TilePoint(54, 25));
        s.SpawnGroupForTest(0, TestData.Game.Unit("rafsbrigaden"), 4, new TilePoint(44, 16));
        s.Players[0].Produced[Jam] = 99;
        s.Players[0].ThicketTicks = Hold - 5;
        for (int i = 0; i < 20 && s.Winner < 0; i++) s.Tick(Array.Empty<Command>());
        Assert.Equal(0, s.Winner);
        var at = ThicketWatch.Crowd(s)!.Value;
        Assert.InRange(at.X, 41, 47);
        Assert.InRange(at.Y, 13, 19);
    }

    /// <summary>Slaget står om hallonen också när någon har ställt en stuga vid kanten.</summary>
    [Fact]
    public void AFightInTheThicketIsNotOnTheNeighboursFarm()
    {
        var s = Match();
        s.PlaceForTest(1, TestData.Game.Building("barplockarstugan"), new TilePoint(50, 22)).CompleteAtOnce(Array.Empty<Hallonkriget.Sim.Data.GoodAmount>());
        Assert.Equal("vid hallonsnåret", NarratorLines.PlaceOf(s, new TilePoint(49, 20), 0));
        Assert.StartsWith("på grannens gård, vid", NarratorLines.PlaceOf(s, s.Buildings.First(b => b.Owner == 1).Entrance, 0));
    }

    /// <summary>Byter det ägare fram och tillbaka sägs det inte varje gång.</summary>
    [Fact]
    public void AThicketThatChangesHandsIsNotShoutedAboutEveryTime()
    {
        var s = Match();
        var watch = new ThicketWatch(0);
        int said = 0;
        for (int turn = 0; turn < 10; turn++)
        {
            var g = s.SpawnGroupForTest((byte)(turn % 2), TestData.Game.Unit("rafsbrigaden"), 1, new TilePoint(47, 19));
            said += Watch(s, watch, 100).Count;
            foreach (int id in g.Members.ToList()) s.People.First(p => p.Id == id).Mood = 1;
            for (int i = 0; i < 200 && !g.IsEmpty; i++) s.Tick(Array.Empty<Command>());
        }
        Assert.InRange(said, 2, 4);
    }

    /// <summary>Sixten och Major säger till när grannen har fyra minuter kvar, och det får avbryta allt utom ett hus som faller.</summary>
    [Theory, InlineData(Faction.Torpet), InlineData(Faction.Storgarden)]
    public void TheAdvisorSaysWhenTheNeighbourIsAboutToWin(Faction me)
    {
        var s = Match(me);
        var advisor = new Advisor(AdvisorLines.Parse(TestData.Read("radgivare.json"), me), 0) { Chatter = false };
        Guard(s, 1);
        s.Players[1].ThicketTicks = Hold - Advisor.ThicketLate - 200;
        s.Players[1].Produced[Jam] = 99;
        var said = new List<Remark>();
        while (s.Winner < 0)
        {
            foreach (var p in s.People) p.Mood = s.MaxMood(p);
            s.Tick(Array.Empty<Command>());
            if (advisor.Update(s) is { } r) said.Add(r);
        }
        var late = said.Where(r => r.Warning == WarningKind.ThicketFalls).ToList();
        Assert.Equal(Advisor.MostTimes, late.Count);
        Assert.Contains("fyra minuter", late[0].Text, StringComparison.OrdinalIgnoreCase);
        Assert.True(s.TickCount - late[0].Tick >= Advisor.ThicketLate - 100);
    }

    /// <summary>Den som går till hallonen är inte på väg till gården.</summary>
    [Fact]
    public void AGuardOnItsWayToTheThicketIsNotAnAttack()
    {
        var s = Match();
        var hut = s.PlaceForTest(0, TestData.Game.Building("barplockarstugan"), new TilePoint(38, 20));
        hut.CompleteAtOnce(Array.Empty<Hallonkriget.Sim.Data.GoodAmount>());
        var g = s.SpawnGroupForTest(1, TestData.Game.Unit("rafsbrigaden"), 5, new TilePoint(70, 20));
        s.Tick(new[] { new Command(s.TickCount, 1, CommandType.MoveGroup, g.Id, 46, 19) });
        for (int i = 0; i < 400; i++)
        {
            s.Tick(Array.Empty<Command>());
            Assert.Empty(Lookout.Approaching(s, 0));
        }
        s.Tick(new[] { new Command(s.TickCount, 1, CommandType.AttackBuilding, g.Id, hut.Id) });
        Assert.NotEmpty(Lookout.Approaching(s, 0));
    }

    /// <summary>Varje rad som berättaren behöver finns, och luckorna fylls i.</summary>
    [Fact]
    public void TheNarratorHasALineForEverything()
    {
        var lines = NarratorLines.Parse(TestData.Read("berattaren.json"));
        foreach (string who in new[] { "vi", "grannen" })
        foreach (string key in new[] { "snaret", "snaret_vantar", "snaret_borjar", "snaret_tid", "snaret_tid_utan_sylt", "snaret_utan_sylt" })
        {
            string text = lines.Say($"{key}_{who}", 0, ("minuter", "tre minuter"));
            Assert.NotEmpty(text);
            Assert.DoesNotContain("{", text);
        }
        foreach (string key in new[] { "avgorandet_snaret_vinst", "avgorandet_snaret_forlust", "slut_snaret_vinst", "slut_snaret_forlust", "slut_sist_snaret" }) Assert.NotEmpty(lines.Say(key, 0));
    }

    /// <summary>
    /// Femte speltestet: "om fyra minuter är det avgjort", när grannen inte hade en enda burk. Då är det burkarna som räknas,
    /// och det sägs också när tiden redan är ute.
    /// </summary>
    [Theory, InlineData(Faction.Torpet), InlineData(Faction.Storgarden)]
    public void WithoutJamTheAdvisorCountsJarsAndNotMinutes(Faction me)
    {
        var s = Match(me);
        var advisor = new Advisor(AdvisorLines.Parse(TestData.Read("radgivare.json"), me), 0) { Chatter = false };
        Guard(s, 1);
        s.Players[1].ThicketTicks = Hold - 100;
        s.Players[1].Produced[Jam] = 9;
        var said = new List<Remark>();
        for (int i = 0; i < 900; i++)
        {
            foreach (var p in s.People) p.Mood = s.MaxMood(p);
            s.Tick(Array.Empty<Command>());
            if (advisor.Update(s) is { } r) said.Add(r);
        }
        Assert.Equal(-1, s.Winner);
        Assert.DoesNotContain(said, r => r.Warning == WarningKind.ThicketFalls);
        Assert.Contains(said, r => r.Warning == WarningKind.ThicketJam && r.Text.Contains("en burk sylt", StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>Råden om snåret hör till matcher där det går att vinna där.</summary>
    [Theory, InlineData(Faction.Torpet), InlineData(Faction.Storgarden)]
    public void TheLessonsAboutTheThicketCanBeLeftOut(Faction me)
    {
        string file = TestData.Read("radgivare.json");
        var with = Lesson.ParseMatch(file, me, TestData.Game);
        var without = Lesson.ParseMatch(file, me, TestData.Game, thicket: false);
        Assert.Equal(7, with.Length - without.Length);
        Assert.DoesNotContain(without, l => l.Text.Contains("snåret"));
    }

    /// <summary>
    /// Rådet om vedtraven vid landsvägen sägs bara när man inte ser hela kartan, tills någon har ställt ut en och lärt upp en vedkastare,
    /// för utan ser den inte långt. Det får vänta på råden om snåret, för dit är det bråttom.
    /// </summary>
    [Theory, InlineData(Faction.Torpet), InlineData(Faction.Storgarden)]
    public void TheLookoutByTheRoadIsForThoseWhoDoNotSeeEverything(Faction me)
    {
        string file = TestData.Read("radgivare.json");
        var all = Lesson.ParseMatch(file, me, TestData.Game);
        var seen = Lesson.ParseMatch(file, me, TestData.Game, sight: SightRule.Seen);
        var lookout = Assert.Single(seen, l => all.All(a => a.Text != l.Text));
        Assert.Equal(all.Length + 1, seen.Length);
        Assert.Equal(new[] { (ConditionKind.Placed, TestData.Game.Building("vedtraven").Index), (ConditionKind.Profession, TestData.Game.ProfessionIndex("vedkastare")) },
            lookout.Until.Select(c => (c.Kind, c.Index)));
        Assert.Contains("vedkastare", lookout.Text);
        Assert.Contains(lookout.After, c => c.Kind == ConditionKind.Equipped);
        Assert.True(System.Array.IndexOf(seen, lookout) > System.Array.FindLastIndex(seen, l => l.NeighbourInThicket is not null));
    }
}
