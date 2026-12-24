using Hallonkriget.Sim.Advice;
using Hallonkriget.Sim.Campaign;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Sim.Tests.Advice;

/// <summary>Det rådgivaren sade fel, funnet vid genomläsningen i felsökningen (docs/granskning/felsokning.md).</summary>
public class AdvisorEdgeTests
{
    private static AdvisorLines Lines(Faction f = Faction.Torpet) => AdvisorLines.Parse(TestData.Read("radgivare.json"), f);

    private static List<Remark> Run(GameState s, Advisor advisor, int ticks, Action? everyTick = null)
    {
        var said = new List<Remark>();
        for (int i = 0; i < ticks && s.Winner < 0; i++)
        {
            everyTick?.Invoke();
            s.Tick(Array.Empty<Command>());
            if (advisor.Update(s) is { } r) said.Add(r);
        }
        return said;
    }

    /// <summary>
    /// Grannen har hållit snåret tiden ut men saknar sylten. Då är inget avgjort, och det finns inga minuter kvar att räkna:
    /// rådgivaren sade "om inget minuter är det avgjort".
    /// </summary>
    [Fact]
    public void TheAdvisorDoesNotCountMinutesThatAreGone()
    {
        var s = GameState.NewMatch(MatchSetup.OnMap(3, TestData.Map("grannarna"), TestData.Game, (Faction.Torpet, false), (Faction.Storgarden, false)));
        var advisor = new Advisor(Lines(), 0) { Chatter = false };
        s.SpawnGroupForTest(1, TestData.Game.Unit("rafsbrigaden"), 3, new TilePoint(47, 19));
        s.Players[1].ThicketTicks = TestData.Game.Thicket!.HoldTicks;
        var said = Run(s, advisor, 900, () =>
        {
            foreach (var p in s.People) p.Mood = s.MaxMood(p);
        });
        Assert.True(s.Winner < 0 && s.ThicketHolder == 1 && s.ThicketTicksLeft(1) == 0);
        Assert.DoesNotContain(said, r => r.Text.Contains("inget minuter"));
        Assert.DoesNotContain(said, r => r.Warning == WarningKind.ThicketFalls);
    }

    /// <summary>
    /// Två andra gårdar slåss med varandra långt borta. Det tystade varningen om att vårt folk svälter, så länge det pågick
    /// och en minut till: rådgivaren frågade om någon fiende slogs, inte om någon slogs med oss.
    /// </summary>
    [Fact]
    public void OtherPeoplesFightsDoNotHideOurHunger()
    {
        var players = new[] { new PlayerSetup(Faction.Torpet, false, new TilePoint(4, 4)), new PlayerSetup(Faction.Storgarden, false, new TilePoint(50, 4)), new PlayerSetup(Faction.Torpet, false, new TilePoint(50, 30)) };
        var s = GameState.NewMatch(new MatchSetup(5, 64, 44, players, TestData.Game));
        var advisor = new Advisor(Lines(), 0) { Chatter = false };
        var unit = TestData.Game.Unit("rafsbrigaden");
        s.SpawnGroupForTest(1, unit, 3, new TilePoint(40, 20));
        s.SpawnGroupForTest(2, unit, 3, new TilePoint(40, 21));
        int fights = 0;
        var said = Run(s, advisor, Advisor.Grace + 300, () =>
        {
            foreach (var p in s.People) p.Mood = p.Owner == 0 ? 5 : s.MaxMood(p);
            if (s.People.Any(p => p.Owner != 0 && p.CombatTicks > 0)) fights++;
        });
        Assert.True(fights > 100, $"De andra slogs bara i {fights} tick");
        Assert.Contains(said, r => r.Warning == WarningKind.Starving);
    }

    /// <summary>
    /// "Så många ska ha kallats in": soldaterna, rekryterna och de som står i kö. Den som har gett upp är rekryt igen, och
    /// räknades då två gånger, som den soldat hen var och som den rekryt hen är. Rådet "Fem räfsor till" var följt efter första anfallet.
    /// </summary>
    [Fact]
    public void ASoldierWhoGaveUpIsNotCountedTwice()
    {
        var farm = new Farm(start: new TilePoint(5, 5));
        var s = farm.State;
        var unit = TestData.Game.Unit("rafsbrigaden");
        var advice = new Lesson(Array.Empty<MissionCondition>(), Array.Empty<MissionCondition>(), "Folk.", Recruits: 4);
        // Två rustades och gick hem igen: de är rekryter nu.
        s.Players[0].Equipped[unit.Index] = 2;
        for (int i = 0; i < 2; i++) s.SpawnPerson(0, PersonRole.Recruit, farm.Home.Entrance);
        Assert.False(advice.IsFollowed(s, 0), "Två rekryter räknades som fyra");
        for (int i = 0; i < 2; i++) s.SpawnSoldier(0, unit, new TilePoint(12 + i, 12));
        Assert.True(advice.IsFollowed(s, 0));
    }

    /// <summary>
    /// Gubben blir aldrig hungrig och äter aldrig, men efter en strid kan han ha nästan inget humör kvar. Han räknades då som
    /// en som svälter, för alltid. Och gränsen var densamma för en gås med fyrtio i humör som för en dräng med hundra.
    /// </summary>
    [Fact]
    public void TheOldManIsNotHungry()
    {
        var farm = new Farm(start: new TilePoint(5, 5));
        var s = farm.State;
        var advisor = new Advisor(Lines(), 0) { Chatter = false };
        var hero = s.People.Single(p => p.Unit >= 0 && TestData.Game.Units[p.Unit].Hero);
        var said = Run(s, advisor, Advisor.FightMemory + Advisor.Grace + 300, () =>
        {
            foreach (var p in s.People) p.Mood = p == hero ? 5 : s.MaxMood(p);
        });
        Assert.DoesNotContain(said, r => r.Warning is WarningKind.Starving or WarningKind.NoTable or WarningKind.EmptyTable);
    }

    /// <summary>I ett uppdrag utan lanthandel finns inget kaffe att köpa, och då är det inget att säga om att den stänger i morgon.</summary>
    [Fact]
    public void NoSaturdayCoffeeWhereThereIsNoShop()
    {
        var mission = TestData.Game.Campaign.Find("midsommar")!;
        var s = GameState.NewMatch(MatchSetup.ForMission(mission, TestData.Game));
        Assert.DoesNotContain(TestData.Game.Buildings, b => b.IsTrade && s.IsUnlocked(0, b));
        var advisor = new Advisor(Lines(), 0) { Chatter = false };
        var said = Run(s, advisor, GameClock.WeekTicks * 5 / 7 + Advisor.Grace + 40, () =>
        {
            foreach (var p in s.People) p.Mood = s.MaxMood(p);
        });
        Assert.DoesNotContain(said, r => r.Warning == WarningKind.LowCoffeeSaturday);
    }

    /// <summary>
    /// Högaffelgardet och fläskkavalleriet delar på den stickade mössan. Med en mössa och resten till båda räknade rådgivaren
    /// en uppsättning för var och en, och sade "utrustning till två" fast det räcker till en.
    /// </summary>
    [Fact]
    public void GearThatTwoUnitsShareIsCountedOnce()
    {
        var players = new[] { new PlayerSetup(Faction.Storgarden, false, new TilePoint(4, 4)), new PlayerSetup(Faction.Torpet, false, new TilePoint(50, 30)) };
        var s = GameState.NewMatch(new MatchSetup(5, 64, 44, players, TestData.Game));
        var advisor = new Advisor(Lines(Faction.Storgarden), 0) { Chatter = false };
        var barracks = s.PlaceForTest(0, TestData.Game.Building("logen"), new TilePoint(20, 8));
        barracks.CompleteAtOnce(Array.Empty<Data.GoodAmount>());
        foreach (string good in new[] { "stickad_mossa", "hogaffel", "kastrullock", "sugga", "tralans", "lader" })
            Assert.True(barracks.PutInput(TestData.Game.GoodIndex(good)), good);
        // En strid, så att rådgivaren tittar i logen.
        var unit = TestData.Game.Unit("rafsbrigaden");
        s.SpawnGroupForTest(0, unit, 3, new TilePoint(30, 20));
        s.SpawnGroupForTest(1, unit, 3, new TilePoint(30, 21));
        var said = Run(s, advisor, Advisor.Grace + 300, () =>
        {
            foreach (var p in s.People) p.Mood = s.MaxMood(p);
        });
        Assert.DoesNotContain(said, r => r.Warning == WarningKind.GearWithoutRecruits);
    }

    /// <summary>
    /// Den som är ute kan inte göra något åt det som är fel, och i hörnet tiger rådgivaren då. Men rådgivaren själv frågade
    /// inte, så ljudets egen (game/Audio/MatchListener.cs) plingade för varningar som ingen sade, och den som spelades upp
    /// när en match laddades fortsatte att räkna.
    /// </summary>
    [Fact]
    public void TheAdvisorSaysNothingToSomeoneWhoIsOut()
    {
        var players = new[] { new PlayerSetup(Faction.Torpet, false, new TilePoint(4, 4)), new PlayerSetup(Faction.Storgarden, false, new TilePoint(50, 4)), new PlayerSetup(Faction.Torpet, false, new TilePoint(26, 34)) };
        var s = GameState.NewMatch(new MatchSetup(5, 64, 44, players, TestData.Game));
        var advisor = new Advisor(Lines(), 0) { Chatter = false };
        var said = Run(s, advisor, Advisor.Grace + 300, () =>
        {
            foreach (var p in s.People) p.Mood = p.Owner == 0 ? 5 : s.MaxMood(p);
        });
        Assert.Contains(said, r => r.Warning == WarningKind.Starving);
        Assert.Contains(WarningKind.Starving, advisor.Active);

        s.Players[0].Defeated = true;
        said = Run(s, advisor, Advisor.Grace + 300, () =>
        {
            foreach (var p in s.People) p.Mood = p.Owner == 0 ? 5 : s.MaxMood(p);
        });
        Assert.True(s.Winner < 0, "Matchen tog slut, så provet prövade inget");
        Assert.Empty(said);
        Assert.Empty(advisor.Active);
    }
}
