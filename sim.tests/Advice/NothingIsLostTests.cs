using Hallonkriget.Game.Ui;
using Hallonkriget.Sim.Advice;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Tests.Campaign;
using System.Text.Json;

namespace Hallonkriget.Sim.Tests.Advice;

/// <summary>Det som får vänta på sin tur ska komma fram eller stå i loggen (game/Ui/WaitingLine.cs och AdvisorTurns.cs).</summary>
public class NothingIsLostTests
{
    private const double Frame = 0.1;

    /// <summary>Hörnet utan Godot: det som syntes, det som hamnade i loggen, och ett larm som går att tända.</summary>
    private sealed class Corner
    {
        public readonly Attention Order = new();
        public readonly List<Remark> Said = new();
        public readonly List<string> Log = new();
        public readonly AdvisorTurns Turns;
        public readonly Advisor Advisor;
        public readonly GameState State = TestMission.Start(""" "start": { "stock": { "brador": 5, "sten": 5 }, "people": { "barare": 3 } }, "buildings": ["brunnen"], "goals": [ { "make": "agg" } ]""");
        private double _shown;
        public bool Watched = true, Fights;

        public Corner(IReadOnlyList<Lesson> lessons, Faction faction = Faction.Torpet)
        {
            var advisor = Advisor = new Advisor(AdvisorLines.Parse(TestData.Read("radgivare.json"), faction), 0) { Lessons = lessons };
            Turns = new AdvisorTurns(() => Order) { Say = Say, Missed = (_, line) => Log.Add(line), Advice = () => null, IsWatched = () => Watched, Fights = () => Fights };
            Turns.Attach(State, 0, advisor);
        }

        private bool Say(Remark r, bool report)
        {
            if (Said.Count > 0) Turns.Replaced(Said[^1], _shown);
            Said.Add(r);
            _shown = 0;
            return true;
        }

        public void Run(double seconds, bool alarm = false, bool running = true)
        {
            for (double t = 0; t < seconds; t += Frame)
            {
                Order.Update(Frame, alarm, alarm || Fights, running);
                Turns.Update(Frame, running);
                if (Said.Count > 0 && !alarm && running)
                {
                    _shown += Frame;
                    Turns.Stands(Frame, _shown < 14 ? Said[^1].Text : null);
                }
            }
        }
    }

    public static IEnumerable<object[]> OnceLessons()
    {
        string file = TestData.Read("radgivare.json");
        using var doc = JsonDocument.Parse(file);
        var lists = doc.RootElement.GetProperty("uppdrag").EnumerateObject().Where(m => m.Value.ValueKind == JsonValueKind.Array).Select(m => (m.Name, Lessons: (IReadOnlyList<Lesson>)Lesson.Parse(file, m.Name, TestData.Game))).ToList();
        foreach (var faction in new[] { Faction.Torpet, Faction.Storgarden }) lists.Add((faction.ToString(), Lesson.ParseMatch(file, faction, TestData.Game, MatchStart.Normal, true)));
        foreach (var (name, lessons) in lists)
            foreach (var l in lessons.Where(l => l.Once)) yield return new object[] { name, l.Text };
    }

    [Fact]
    public void ThereAreSuchLessonsInMissionsAndInMatches() => Assert.True(OnceLessons().Select(o => o[0]).Distinct().Count() >= 5);

    /// <summary>Rådgivaren glömmer ett sådant råd i samma stund som han ger det. Ligger ett larm framme länge ska det komma efteråt.</summary>
    [Theory]
    [MemberData(nameof(OnceLessons))]
    public void AnAdviceGivenOnceComesWhenTheAlarmIsOver(string where, string text)
    {
        var corner = new Corner(new[] { new Lesson(Array.Empty<Hallonkriget.Sim.Campaign.MissionCondition>(), Array.Empty<Hallonkriget.Sim.Campaign.MissionCondition>(), text) });
        corner.Run(1, alarm: true);
        corner.Turns.Tick(new Remark(0, text, null), null);
        corner.Run(200, alarm: true);
        Assert.Empty(corner.Said);
        // Annat som väntar tränger inte ut det.
        for (int i = 0; i < 4; i++) corner.Turns.Tick(new Remark(i, $"Annat {i}.", null), null);
        corner.Run(60);
        Assert.True(corner.Said.Any(r => r.Text == text), where);
        Assert.DoesNotContain(text, corner.Log);
    }

    [Fact]
    public void AnAdviceGivenOnceThatWasCutShortComesBack()
    {
        const string once = "Alla på en gång, annars går de hem en i taget.";
        var corner = new Corner(new[] { new Lesson(Array.Empty<Hallonkriget.Sim.Campaign.MissionCondition>(), Array.Empty<Hallonkriget.Sim.Campaign.MissionCondition>(), once) });
        corner.Run(1);
        corner.Turns.Tick(new Remark(0, once, null), null);
        corner.Run(1);
        // Hur en strid gick tar platsen när det är dess tur, och rådet är inte läst.
        corner.Order.Stops(Voice.Advisor);
        corner.Turns.Tick(new Remark(1, "Tio äpplen till.", null), null);
        corner.Run(40);
        Assert.Equal(new[] { once, "Tio äpplen till.", once }, corner.Said.Select(r => r.Text));
    }

    /// <summary>Med --spola går matchen fram innan hörnet syns. Då ska inget gammalt komma tillbaka: bilderna till handboken och webbsidan tas så.</summary>
    [Fact]
    public void WhatWasSaidWhileTheMatchWasSpooledDoesNotComeBack()
    {
        const string first = "Allt det här stod när jag vaknade.", later = "Ta fler soldater.";
        var none = Array.Empty<Hallonkriget.Sim.Campaign.MissionCondition>();
        var corner = new Corner(new[] { new Lesson(none, none, first) }) { Watched = false };
        corner.Turns.Tick(new Remark(0, first, null), null);
        corner.Turns.Tick(new Remark(1, "Ett slag.", null), new BattleWords("Striden är över.", false, "vunnet"));
        corner.Turns.Tick(new Remark(2, first, null), new BattleWords("Striden är över igen.", false, "vunnet"));
        corner.Turns.Tick(new Remark(600, later, null), null);
        Assert.Equal(later, corner.Said[^1].Text);
        Assert.False(corner.Turns.IsAnyWaiting);
        int said = corner.Said.Count;
        corner.Watched = true;
        corner.Run(120);
        Assert.Equal(said, corner.Said.Count);
    }

    private static readonly Hallonkriget.Sim.Campaign.MissionCondition[] None = Array.Empty<Hallonkriget.Sim.Campaign.MissionCondition>();

    /// <summary>Medan någon av våra slåss är det striden som ska synas. Rådet om gården kommer när den är över.</summary>
    [Fact]
    public void AdviceAboutTheFarmWaitsWhileOurOwnAreFighting()
    {
        const string loge = "Det finns utrustning till sex, men inte en enda rekryt.", once = "Alla på en gång, annars går de hem en i taget.";
        var corner = new Corner(new[] { new Lesson(None, None, once) }) { Fights = true };
        corner.Run(1);
        corner.Turns.Tick(new Remark(0, "Något om kafferepet.", null), null);
        corner.Turns.Tick(new Remark(0, once, null), null);
        corner.Run(20);
        Assert.Empty(corner.Said);
        corner.Fights = false;
        corner.Run(40);
        Assert.Equal(new[] { "Något om kafferepet.", once }, corner.Said.Select(r => r.Text));
        Assert.Empty(corner.Log);

        // Varar striden länge står det i loggen i stället. Rådet som bara sägs en gång väntar ändå.
        corner = new Corner(new[] { new Lesson(None, None, once) }) { Fights = true };
        corner.Run(1);
        corner.Turns.Tick(new Remark(0, loge, null), null);
        corner.Turns.Tick(new Remark(0, once, null), null);
        corner.Run(300);
        Assert.Empty(corner.Said);
        Assert.Equal(new[] { loge }, corner.Log);
        corner.Fights = false;
        corner.Run(40);
        Assert.Equal(new[] { once }, corner.Said.Select(r => r.Text));
    }

    /// <summary>Det Sixten sade i logen är en varning, och de fick komma mitt i en strid. Bara de som handlar om striden får det.</summary>
    [Fact]
    public void OnlyWarningsAboutTheFightComeInIt()
    {
        var inFight = Enum.GetValues<WarningKind>().Where(Attention.IsAboutFight);
        Assert.Equal(new[] { WarningKind.HouseFalls, WarningKind.ThicketFalls, WarningKind.ThicketJam, WarningKind.ArmyComes, WarningKind.ArmyTakes, WarningKind.ArmyToThicket }, inFight);
        var corner = new Corner(Array.Empty<Lesson>()) { Fights = true };
        corner.Run(1);
        corner.Turns.Tick(new Remark(0, "Sex utan rekryt.", WarningKind.GearWithoutRecruits), null);
        corner.Turns.Tick(new Remark(0, "De har ingen sylt.", WarningKind.ThicketJam), null);
        Assert.DoesNotContain(corner.Said, r => r.Warning == WarningKind.GearWithoutRecruits);
        // Hur en annan strid gick får komma som förut.
        corner = new Corner(Array.Empty<Lesson>()) { Fights = true };
        corner.Run(1);
        corner.Turns.Tick(null, new BattleWords("Striden vid bodarna är över.", false, "vunnet"));
        corner.Run(Attention.Patience + 2);
        Assert.Single(corner.Said);
    }

    /// <summary>
    /// Hur en strid gick sägs inte när samma sak nyss är sagd, eller när spelaren redan har gett en order. Rådgivarens tre minuter började om ändå,
    /// så en ny spelare kunde sitta i över fyra minuter utan ett ord efter en strid som ingen fick höra om.
    /// </summary>
    [Theory, InlineData(false), InlineData(true)]
    public void AReportThatIsNeverHeardDoesNotStartTheSilenceOver(bool dropped)
    {
        var corner = new Corner(Array.Empty<Lesson>());
        var (s, advisor) = (corner.State, corner.Advisor);
        int spoke = -1;
        for (int second = 1; second < 400 && spoke < 0; second++)
        {
            for (int i = 0; i < 10; i++)
            {
                s.Run(1);
                if (advisor.Update(s) is { } r && advisor.IsChatter(r.Text)) spoke = second;
            }
            // Den första hörs. Den andra om samma sak kommer för tätt, eller blir för gammal medan ett larm syns.
            if (second == 10 && !dropped) corner.Turns.Tick(null, new BattleWords("Striden är över.", false, "vunnet"));
            if (second == 100) corner.Turns.Tick(null, new BattleWords("Striden är över igen.", false, "vunnet"));
            corner.Run(1, alarm: dropped && second is > 90 and < 170);
        }
        Assert.Equal(dropped ? 0 : 1, corner.Said.Count);
        Assert.Contains("Striden är över igen.", corner.Log);
        Assert.InRange(spoke, 180, 195);
    }

    /// <summary>Den som hörs räknas däremot som om rådgivaren hade sagt den själv.</summary>
    [Fact]
    public void AReportThatIsHeardStartsTheSilenceOver()
    {
        var corner = new Corner(Array.Empty<Lesson>());
        int spoke = -1;
        for (int second = 1; second < 400 && spoke < 0; second++)
        {
            for (int i = 0; i < 10; i++)
            {
                corner.State.Run(1);
                if (corner.Advisor.Update(corner.State) is { } r && corner.Advisor.IsChatter(r.Text)) spoke = second;
            }
            if (second == 100) corner.Turns.Tick(null, new BattleWords("Striden är över.", false, "vunnet"));
            corner.Run(1);
        }
        Assert.Single(corner.Said);
        Assert.InRange(spoke, 280, 285);
    }

    /// <summary>
    /// Gubbens gäng slåss från början av matchen. Hörnet och rådgivaren frågar samma regel om vem som gör att råden väntar, annars tystnar det ena
    /// när det andra talar (LookoutTests.OnlyTheGangFightsWithoutHoldingBackTheAdvice).
    /// </summary>
    [Fact]
    public void TheCornerAsksTheSameRuleAsTheAdvisor()
    {
        Assert.All(TestData.Game.Units, u => Assert.Equal(!u.Gang, Advisor.HoldsAdvice(u)));
        Assert.Contains("Advisor.HoldsAdvice(", Source().Single(f => f.Name == "Hud.cs").Text);
    }

    /// <summary>Pratet om regnet går samma väg: inte i en strid, och inte förrän det har varit lugnt en stund.</summary>
    [Fact]
    public void SmallTalkWaitsUntilTheFightHasBeenOverForAWhile()
    {
        string rain = AdvisorLines.Parse(TestData.Read("radgivare.json"), Faction.Torpet).Chatter.Single(l => l.StartsWith("När det regnar", StringComparison.Ordinal));
        var corner = new Corner(Array.Empty<Lesson>()) { Fights = true };
        corner.Run(1);
        corner.Turns.Tick(new Remark(0, rain, null), null);
        corner.Run(60);
        corner.Fights = false;
        corner.Run(Attention.Calm - 1);
        Assert.Empty(corner.Said);
        corner.Run(3);
        Assert.Equal(rain, Assert.Single(corner.Said).Text);
    }

    [Fact]
    public void WhatTheAdvisorNeverSaysIsInTheLog()
    {
        var corner = new Corner(Array.Empty<Lesson>());
        corner.Run(1, alarm: true);
        corner.Turns.Tick(new Remark(0, "Något om bodarna.", null), null);
        corner.Run(Attention.Stale + 2, alarm: true);
        corner.Run(20);
        Assert.Empty(corner.Said);
        Assert.Equal(new[] { "Något om bodarna." }, corner.Log);
    }

    [Fact]
    public void NothingGetsOldForTheAdvisorWhileTheMatchIsPaused()
    {
        var corner = new Corner(Array.Empty<Lesson>());
        corner.Run(1, alarm: true);
        corner.Turns.Tick(new Remark(0, "Något om bodarna.", null), null);
        corner.Run(Attention.Stale * 3, alarm: true, running: false);
        corner.Run(5);
        Assert.Single(corner.Said);
        Assert.Empty(corner.Log);
    }

    /// <summary>Ljudet följer med det som sägs (AdvisorCorner.Say). Det hörnet håller inne ska alltså inte höras, inte ens när det kommer på det.</summary>
    [Fact]
    public void AWarningIsSaidWhenItsTurnComesAndNotBefore()
    {
        var corner = new Corner(Array.Empty<Lesson>());
        corner.Run(1, alarm: true);
        corner.Turns.Tick(new Remark(0, "De går mot stugan.", WarningKind.ArmyTakes), null);
        corner.Turns.Tick(new Remark(0, "Det är tomt i logen.", WarningKind.GearWithoutRecruits), null);
        Assert.Empty(corner.Said);
        corner.Run(20);
        Assert.DoesNotContain(corner.Said, r => r.Warning == WarningKind.ArmyTakes);
    }

    // ---- Berättarens kö ----

    private static readonly Func<Queued<string>, bool> No = _ => false, Yes = _ => true;

    [Fact]
    public void NewsGetsOldWhileTheMatchRunsButNotInAPause()
    {
        var line = new WaitingLine<string>();
        line.Add("Drabbat samman");
        line.Update(Attention.Stale * 2, running: false);
        Assert.Null(line.Take(No));
        Assert.Single(line.Line);
        line.Update(Attention.Stale + 1, running: true);
        Assert.Null(line.Take(Yes));
        Assert.Empty(line.Line);
    }

    [Fact]
    public void HowABattleEndedAndALostStoreWaitUntilTheAlarmIsOver()
    {
        foreach (string key in new[] { "slag_slut", "forlorat_forrad", "tagit_forrad", "forlorat_hus" })
        {
            Assert.True(Attention.Keeps(key), key);
            Assert.Contains($"\"{key}\"", TestData.Read("berattaren.json"));
        }
        var line = new WaitingLine<string>();
        line.Add("Boden är förlorad", keeps: true);
        line.Add("Första slaget", first: true, keeps: true);
        line.Add("Andra slaget", first: true, keeps: true);
        for (int i = 0; i < 5; i++) line.Add($"Annat {i}");
        for (int s = 0; s < 300; s++)
        {
            line.Update(1, running: true);
            Assert.Null(line.Take(No));
        }
        Assert.Equal(new[] { "Första slaget", "Andra slaget", "Boden är förlorad" }, new[] { line.Take(Yes)!.Item, line.Take(Yes)!.Item, line.Take(Yes)!.Item });
        Assert.Null(line.Take(Yes));
    }

    // ---- Ljuden ----

    /// <summary>Klockan hörs högst var trettionde sekund. Ringer den för något annat än dörren är den tyst när någon ställer sig där.</summary>
    [Fact]
    public void OnlyTheDoorRingsTheBell()
    {
        Assert.NotEqual("vallingklocka", Attention.AlarmSound);
        var rings = Source().Where(f => f.Text.Contains("Play(\"vallingklocka\")") || f.Text.Contains("Invoke(\"vallingklocka\")")).ToList();
        var only = Assert.Single(rings);
        Assert.Equal("MatchListener.cs", only.Name);
        int at = only.Text.IndexOf("Invoke(\"vallingklocka\")", StringComparison.Ordinal);
        Assert.Contains("GameEventKind.CaptureStarted", only.Text[(at - 250)..at]);
    }

    /// <summary>Den som lyssnar på matchen vet inte vad hörnet håller inne, så varningen hörs bara därifrån den syns.</summary>
    [Fact]
    public void TheWarningIsHeardOnlyWhereItIsSeen()
    {
        Assert.DoesNotContain("\"varning\"", Source().Single(f => f.Name == "MatchListener.cs").Text);
        string say = Source().Single(f => f.Name == "AdvisorCorner.cs").Text;
        Assert.Contains("Play(\"varning\")", say[say.IndexOf("private bool Say(", StringComparison.Ordinal)..say.IndexOf("public override void _Ready()", StringComparison.Ordinal)]);
    }

    /// <summary>Larmet och rådgivaren har samma ljud. Det ska betyda titta på den röda raden, och inte komma en gång till när han förklarar den.</summary>
    [Fact]
    public void TheAdvisorIsQuietWhenAnAlarmHasJustSounded()
    {
        var order = new Attention();
        void Run(double seconds, bool alarm, bool running = true)
        {
            for (double t = 0; t < seconds; t += Frame) order.Update(Frame, alarm, alarm, running);
        }
        Run(5, alarm: false);
        Assert.True(order.IsHeard(WarningKind.GearWithoutRecruits));
        Assert.True(order.IsHeard(WarningKind.HouseFalls));
        Run(6, alarm: true);
        Assert.False(order.IsHeard(WarningKind.GearWithoutRecruits));
        Assert.False(order.IsHeard(WarningKind.HouseFalls));
        // I paus blir det inte längre sedan.
        Run(200, alarm: false, running: false);
        Assert.False(order.IsHeard(WarningKind.GearWithoutRecruits));
        // Han förklarar larmet en stund efter att det syntes, och det är fortfarande samma sak.
        Run(Attention.Calm + 1, alarm: false);
        Assert.True(order.IsHeard(WarningKind.GearWithoutRecruits));
        Assert.False(order.IsHeard(WarningKind.HouseFalls));
        Run(Attention.Patience + Attention.Stale, alarm: false);
        Assert.True(order.IsHeard(WarningKind.HouseFalls));
        Assert.Contains("Turn.IsHeard(", Source().Single(f => f.Name == "AdvisorCorner.cs").Text);
    }

    private static IEnumerable<(string Name, string Text)> Source()
    {
        string root = Path.Combine(ArchitectureTests.RepoRoot(), "game");
        foreach (string dir in new[] { "Ui", "Audio" })
            foreach (string f in Directory.GetFiles(Path.Combine(root, dir), "*.cs", SearchOption.AllDirectories)) yield return (Path.GetFileName(f), File.ReadAllText(f));
    }
}
