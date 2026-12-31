using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Advice;
using Hallonkriget.Sim.Campaign;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.People;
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

    private static GameState Sawmill() => TestMission.Start(""" "start": { "stock": { "brador": 5, "sten": 5 }, "people": { "barare": 3 } }, "buildings": ["sagboden"], "goals": [ { "make": "agg" } ]""");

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
    public void AnAdviceThatIsRepeatedLetsAWarningBeReadFirst()
    {
        // En sekund efter varningen om bagaren utan vatten kom rådet om rekryterna en gång till och tog bubblan.
        var s = Empty();
        var advisor = Teacher(Two);
        Assert.Single(Listen(s, advisor, Advisor.LessonRepeat - 20));
        int warned = s.TickCount;
        advisor.Interrupt(warned);
        var again = Listen(s, advisor, Advisor.LessonPause + 50).First(r => r.Text == "Bygg brunnen.");
        Assert.True(again.Tick - warned >= Advisor.LessonPause);
    }

    private static readonly Lesson AfterAMinute = new(new[] { new MissionCondition(ConditionKind.Minute, -1, 1) }, Array.Empty<MissionCondition>(), "En minut.");

    [Fact]
    public void AnAdviceIsNotNewBecauseSomethingElseWasSaidInBetween()
    {
        // På telefonen kom rådet om brödet två gånger på 25 sekunder i nästan varje match: en rad emellan gjorde det nytt.
        var advisor = Teacher(new[] { AfterAMinute, Two[0] });
        var s = Empty();
        var said = Listen(s, advisor, Advisor.LessonRepeat + 50);
        Assert.Equal(new[] { "Bygg brunnen.", "En minut." }, said.Select(r => r.Text));
        // Det gäller ändå igen, och syns i ringen.
        Assert.Equal("Bygg brunnen.", advisor.Current?.Text);
    }

    [Fact]
    public void AnAdviceThatWasNotSaidAloudMakesTheNextOneComeAsSoonAsBefore()
    {
        // Upprepningen räknas också när den inte hörs. När den väntade på sin tur kom nästa råd senare, och den låtsade nybörjaren
        // förlorade oftare.
        var last = new Lesson(Array.Empty<MissionCondition>(), Two[1].Until, "Sedan det sista.");
        var said = Listen(Empty(), Teacher(new[] { AfterAMinute, Two[0], last }), 3 * Advisor.LessonRepeat);
        Assert.Equal(new[] { "Bygg brunnen.", "En minut.", "Sedan det sista." }, said.Take(3).Select(r => r.Text));
        Assert.InRange(said[2].Tick - said[1].Tick, Advisor.LessonRepeat, Advisor.LessonRepeat + Advisor.OncePause + 20);
    }

    [Fact]
    public void AnAdviceThatHadToWaitIsPointedOutAgainWithoutBeingSaid()
    {
        // Ett råd som går före blev följt med en gång. Då gäller det förra igen, och syns i ringen, men det sägs inte.
        var s = Empty();
        var well = TestData.Game.Building("brunnen").Index;
        var urgent = new Lesson(AfterAMinute.After, new[] { new MissionCondition(ConditionKind.Placed, well, 1) }, "Bråttom.");
        var later = new Lesson(Array.Empty<MissionCondition>(), new[] { new MissionCondition(ConditionKind.Placed, well, 2) }, "Bygg två.");
        var advisor = Teacher(new[] { urgent, later });
        Assert.Equal(new[] { "Bygg två.", "Bråttom." }, Listen(s, advisor, 620).Select(r => r.Text));
        s.Give(CommandType.PlaceBuilding, well, 12, 12);
        Assert.Empty(Listen(s, advisor, 150));
        Assert.Equal(later, advisor.Current);
    }

    [Fact]
    public void AnAdviceThatIsHeldBackComesWhenTheMapIsFree()
    {
        // På telefonen väntar råden tills det förra har varit borta en stund. Det som väntar är inte sagt och inte borta.
        var s = Empty();
        var advisor = Teacher(Two);
        advisor.HoldsBack = true;
        Assert.Empty(Listen(s, advisor, 300));
        advisor.HoldsBack = false;
        Assert.Equal("Bygg brunnen.", Assert.Single(Listen(s, advisor, 20)).Text);
        // Följs det medan nästa hålls inne är det följt ändå.
        advisor.HoldsBack = true;
        s.Give(CommandType.PlaceBuilding, TestData.Game.Building("brunnen").Index, 12, 12);
        Assert.Empty(Listen(s, advisor, Advisor.LessonRepeat + 50));
        Assert.Null(advisor.Current);
    }

    /// <summary>
    /// Speltestet: efter en laddning sades råden en gång till. Den som laddar spelar upp reprisen, och en rådgivare som
    /// lyssnar under tiden minns allt: den säger samma saker härefter som den som var med från början.
    /// </summary>
    [Fact]
    public void AnAdvisorWhoHeardTheReplayRemembersWhatWasSaid()
    {
        var lessons = Lesson.ParseMatch(TestData.Read("radgivare.json"), Faction.Torpet, TestData.Game);
        var setup = MatchSetup.OnMap(7, TestData.Map("grannarna"), TestData.Game, (Faction.Torpet, false), (Faction.Storgarden, true));
        var s = GameState.NewMatch(setup);
        var replay = Sim.Replay.Replay.For(setup);
        List<Remark> Play(Advisor advisor, int ticks)
        {
            var said = new List<Remark>();
            for (int i = 0; i < ticks; i++)
            {
                var commands = s.TickCount == 100 ? new[] { FirstHouse(s) } : Array.Empty<Command>();
                replay.Record(s.TickCount, commands);
                s.Tick(commands);
                replay.AfterTick(s);
                if (advisor.Update(s) is { } r) said.Add(r);
            }
            return said;
        }
        var first = Teacher(lessons);
        Assert.True(Play(first, 5 * 600).Count > 2);

        var loaded = Teacher(lessons);
        replay.Play(TestData.Game, afterTick: x => loaded.Update(x));
        Assert.Equal(first.Current, loaded.Current);
        var forgetful = Teacher(lessons);

        var saved = Sim.Replay.Replay.FromBytes(replay.ToBytes());
        var expected = Play(first, 5 * 600);
        List<Remark> After(Advisor advisor)
        {
            var copy = saved.Play(TestData.Game);
            var said = new List<Remark>();
            for (int i = 0; i < 5 * 600; i++)
            {
                copy.Tick(Array.Empty<Command>());
                if (advisor.Update(copy) is { } r) said.Add(r);
            }
            return said;
        }
        Assert.Equal(expected, After(loaded));
        Assert.NotEqual(expected, After(forgetful));
    }

    /// <summary>En skogshuggarkoja på första lediga plats till höger om stugan.</summary>
    private static Command FirstHouse(GameState s)
    {
        var hut = TestData.Game.Building("skogshuggarkojan");
        var home = s.Buildings[0].Origin;
        for (int r = 4; r < 15; r++)
            if (s.CanPlace(0, hut, new TilePoint(home.X + r, home.Y))) return new Command(s.TickCount, 0, CommandType.PlaceBuilding, hut.Index, home.X + r, home.Y);
        throw new InvalidOperationException("Ingen plats");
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

    /// <summary>Dörren på ängen får ingen stig, så ingen ska be om en. Nästa sågbod kan få en, och då kommer rådet tillbaka.</summary>
    [Fact]
    public void NobodyAsksForAPathThatCannotBeLaid()
    {
        var s = Sawmill();
        int mill = TestData.Game.Building("sagboden").Index;
        var advice = Lesson.Parse("""{ "uppdrag": { "a": [ { "efter": { "placed": "sagboden" }, "stig_till": "sagboden", "text": "Dra en stig." } ] } }""", "a", TestData.Game)[0];
        s.Give(CommandType.PlaceBuilding, mill, 12, 12);
        s.Run(1);
        Assert.True(advice.IsDue(s, 0) && !advice.IsFollowed(s, 0));
        s.Map.SetTerrain(s.Buildings.Single(x => x.Def.Index == mill).Entrance, Terrain.Meadow);
        Assert.True(Roads.IsOutOfReach(s, 0, mill));
        Assert.Empty(Listen(s, Teacher(new[] { advice }), Advisor.LessonRepeat + 50));
        s.Give(CommandType.PlaceBuilding, mill, 16, 12);
        s.Run(1);
        Assert.False(Roads.IsOutOfReach(s, 0, mill));
        Assert.False(advice.IsFollowed(s, 0));
    }

    /// <summary>
    /// Den som drar en stig till huset menar dörren. I sjätte speltestet slutade tre stigar en ruta för tidigt: rutan under pilen,
    /// eller på själva huset.
    /// </summary>
    [Theory, InlineData(0, 1), InlineData(-1, 1), InlineData(1, 1), InlineData(0, -1), InlineData(-1, 0)]
    public void APathThatStopsAtTheHouseReachesTheDoor(int dx, int dy)
    {
        var s = Sawmill();
        s.Give(CommandType.PlaceBuilding, TestData.Game.Building("sagboden").Index, 12, 12);
        s.Run(1);
        var b = s.Buildings.Single(x => x.Def.Id == "sagboden");
        // En stig rakt österifrån som slutar vid huset. Det som går att lägga läggs, som när man drar med musen.
        var end = new TilePoint(b.Entrance.X + dx, b.Entrance.Y + dy);
        var drawn = new List<TilePoint>();
        for (int x = b.Entrance.X + 7; x >= end.X; x--)
            if (new TilePoint(x, end.Y) is var p && s.Map.CanLayPath(p)) drawn.Add(p);
        foreach (var p in drawn) s.Give(CommandType.PlanPath, p.X, p.Y);
        s.Run(1);
        bool there = drawn.Contains(b.Entrance);
        var steps = Roads.LastStepsToDoor(s, 0, end, drawn);
        Assert.Equal(!there, steps.Count > 0);
        Assert.InRange(steps.Count, 0, 6);
        foreach (var p in steps) Assert.True(s.Map.CanLayPath(p));
        foreach (var p in steps) s.Give(CommandType.PlanPath, p.X, p.Y);
        s.Run(1);
        Assert.True(Roads.IsPath(s.Map, b.Entrance));
        // Stigen hänger ihop från dörren till där den började.
        var seen = new HashSet<TilePoint> { b.Entrance };
        for (bool more = true; more;)
        {
            more = false;
            foreach (var p in drawn.Concat(steps))
                if (!seen.Contains(p) && seen.Any(q => Math.Abs(q.X - p.X) <= 1 && Math.Abs(q.Y - p.Y) <= 1)) more = seen.Add(p);
        }
        Assert.Contains(drawn[0], seen);
        // Dörren har sin stig, så nästa drag förbi huset får vara i fred.
        Assert.Empty(Roads.LastStepsToDoor(s, 0, end, drawn));
    }

    /// <summary>En stig som slutar mitt på gården, eller vid grannens hus, fylls inte ut.</summary>
    [Fact]
    public void APathThatStopsElsewhereIsLeftAlone()
    {
        var s = Sawmill();
        s.Give(CommandType.PlaceBuilding, TestData.Game.Building("sagboden").Index, 12, 12);
        s.Run(1);
        var b = s.Buildings.Single(x => x.Def.Id == "sagboden");
        var away = new TilePoint(b.Entrance.X, b.Entrance.Y + 4);
        Assert.Empty(Roads.LastStepsToDoor(s, 0, away, new[] { away }));
        var near = new TilePoint(b.Entrance.X, b.Entrance.Y + 1);
        Assert.Single(Roads.LastStepsToDoor(s, 0, near, new[] { near }));
        Assert.Empty(Roads.LastStepsToDoor(s, 1, near, new[] { near }));
    }

    [Fact]
    public void RecruitsAreCountedFromTheQueueToTheUnit()
    {
        var farm = new Farm(start: new TilePoint(5, 5));
        var advice = new Lesson(Array.Empty<MissionCondition>(), Array.Empty<MissionCondition>(), "Folk.", Recruits: 2);
        Assert.False(advice.Once);
        farm.State.SpawnPerson(0, Hallonkriget.Sim.People.PersonRole.Recruit, farm.Home.Entrance);
        Assert.False(advice.IsFollowed(farm.State, 0));
        farm.State.SpawnSoldier(0, TestData.Game.Unit("rafsbrigaden"), new TilePoint(12, 12));
        Assert.True(advice.IsFollowed(farm.State, 0));
    }

    /// <summary>Den som har ställt snickarboden på räfsor har gjort det rådet bad om, fast ingen räfsa är klar än.</summary>
    [Fact]
    public void AChosenRecipeIsEnough()
    {
        var farm = new Farm(start: new TilePoint(5, 5));
        int rake = TestData.Game.GoodIndex("rafsa");
        var advice = new Lesson(Array.Empty<MissionCondition>(), new[] { new MissionCondition(ConditionKind.Made, rake, 1) }, "Välj räfsor.", Choose: rake);
        var shop = farm.PlaceDone("snickarboden", 20, 20);
        Assert.False(advice.IsFollowed(farm.State, 0));
        farm.State.Give(CommandType.SelectRecipe, shop.Id, Array.FindIndex(shop.Def.Recipes, r => r.Out[0].Good == rake));
        farm.State.Run(1);
        Assert.True(advice.IsFollowed(farm.State, 0));
        Assert.Contains(Of("gassen"), l => l.Choose == rake);
    }

    /// <summary>
    /// Den som lät handlaren turas om har redan bett om verktyg och kaffe. I sjätte speltestet sade både Sixten och Major "välj
    /// verktyg mot ved" två gånger till efter det.
    /// </summary>
    [Fact]
    public void AShopThatTakesTurnsBuysWhatTheAdviceAsksFor()
    {
        var farm = new Farm(start: new TilePoint(5, 5));
        Lesson Buy(string good) => new(Array.Empty<MissionCondition>(), Array.Empty<MissionCondition>(), "Köp.", Choose: TestData.Game.GoodIndex(good));
        for (int x = 0; x < 30; x++) farm.State.Map.SetTerrain(new TilePoint(x, 2), Terrain.Road);
        var shop = farm.PlaceDone("lanthandeln", 10, 3);
        Assert.False(Buy("verktyg").IsFollowed(farm.State, 0));
        farm.State.Give(CommandType.SelectRecipe, shop.Id, Building.InTurn);
        farm.State.Run(1);
        Assert.True(Buy("verktyg").IsFollowed(farm.State, 0));
        Assert.True(Buy("kaffe").IsFollowed(farm.State, 0));
        Assert.False(Buy("bensin").IsFollowed(farm.State, 0));
    }

    /// <summary>Den som har låtit smedjan turas om har gjort det rådet bad om, fast ingen högaffel är klar än.</summary>
    [Fact]
    public void AnAdviceCanAskAHouseToTakeTurns()
    {
        var farm = new Farm(start: new TilePoint(5, 5));
        var advice = new Lesson(Array.Empty<MissionCondition>(), Array.Empty<MissionCondition>(), "Turas om.", Turns: TestData.Game.Building("smedjan").Index);
        var smithy = farm.PlaceDone("smedjan", 20, 20);
        Assert.False(advice.Once);
        Assert.False(advice.IsFollowed(farm.State, 0));
        farm.State.Give(CommandType.SelectRecipe, smithy.Id, -1);
        farm.State.Run(1);
        Assert.True(advice.IsFollowed(farm.State, 0));
        foreach (var id in new[] { "hallonsnaret", "kaffebrist", "mobilisering" }) Assert.Contains(Of(id), l => l.Turns >= 0);
    }

    /// <summary>Uppmaningen att anfalla ska komma också till den som har rustat med något annat än räfsor. Kaffedrängen slåss inte.</summary>
    [Fact]
    public void AnAdviceCanWaitForSoldiersOfAnyKind()
    {
        var farm = new Farm(start: new TilePoint(5, 5));
        var advice = new Lesson(Array.Empty<MissionCondition>(), Array.Empty<MissionCondition>(), "Anfall.", Men: 3);
        var equipped = farm.State.Players[0].Equipped;
        equipped[TestData.Game.Unit("rafsbrigaden").Index] = 1;
        equipped[TestData.Game.Unit("kaffedrangen").Index] = 5;
        Assert.False(advice.IsDue(farm.State, 0));
        equipped[TestData.Game.Unit("slangbellepojkarna").Index] = 2;
        Assert.True(advice.IsDue(farm.State, 0));
    }

    /// <summary>Femte speltestet: "ställ fyra man i hallonsnåret" sades när åtta av grannens stod där. Ingen av de fem jag skickade blev kvar.</summary>
    [Theory, InlineData(Faction.Torpet), InlineData(Faction.Storgarden)]
    public void FourMenAreNotSentToAThicketTheNeighbourHolds(Faction me)
    {
        var other = me == Faction.Torpet ? Faction.Storgarden : Faction.Torpet;
        var s = GameState.NewMatch(MatchSetup.OnMap(3, TestData.Map("grannarna"), TestData.Game, (me, false), (other, false)));
        var lessons = Lesson.ParseMatch(TestData.Read("radgivare.json"), me, TestData.Game);
        var free = lessons.Single(l => l.NeighbourInThicket == false);
        var taken = lessons.Single(l => l.NeighbourInThicket == true);
        int rakes = TestData.Game.Unit("rafsbrigaden").Index;
        s.Players[0].Equipped[rakes] = 4;
        Assert.True(free.IsDue(s, 0));
        Assert.False(taken.IsDue(s, 0));

        s.SpawnGroupForTest(1, TestData.Game.Unit("rafsbrigaden"), 8, new TilePoint(47, 19));
        s.Run(20);
        Assert.Equal(1, s.ThicketHolder);
        Assert.False(free.IsDue(s, 0));
        Assert.True(taken.IsDue(s, 0));

        // Två av våra i samma ring: då håller ingen den, men grannens åtta står kvar.
        s.SpawnGroupForTest(0, TestData.Game.Unit("rafsbrigaden"), 2, new TilePoint(47, 23));
        s.Run(10);
        Assert.Equal(GameMap.NoOwner, s.ThicketHolder);
        Assert.False(free.IsDue(s, 0));
        Assert.True(taken.IsDue(s, 0));
    }

    /// <summary>Femte speltestet: Major bad om tre bärare till innan Lillstugan var byggd, för mejeribilen hade redan kommit med kaffet.</summary>
    [Theory, InlineData(Faction.Torpet), InlineData(Faction.Storgarden)]
    public void NobodyIsToBeTaughtBeforeThereIsASchool(Faction me)
    {
        var s = GameState.NewMatch(MatchSetup.OnMap(3, TestData.Map("grannarna"), TestData.Game, (me, false), (me == Faction.Torpet ? Faction.Storgarden : Faction.Torpet, false)));
        var carriers = Lesson.ParseMatch(TestData.Read("radgivare.json"), me, TestData.Game).Single(l => l.Text.Contains("tre bärare till"));
        s.Players[0].Produced[TestData.Game.GoodIndex("kaffe")] = 1;
        Assert.False(carriers.IsDue(s, 0));
        s.PlaceForTest(0, TestData.Game.Building("lillstugan"), new TilePoint(20, 32)).CompleteAtOnce([]);
        Assert.True(carriers.IsDue(s, 0));
    }

    /// <summary>
    /// Mejeribilens kaffe räknades som att handlaren hade köpt det, så Major bad aldrig om kaffe mot ved. Den som följde honom hade
    /// verktyg i mängd och inget kaffe åt rekryterna vid minut 32, och vann 25 av 100 på Skogstjärnen mot 46 för den som följde Sixten. Med rådet är det 41 mot 39 (regelversion 29).
    /// </summary>
    [Fact]
    public void TheCoffeeFromTheDairyIsNotTheCoffeeFromTheShop()
    {
        var farm = new Farm(start: new TilePoint(5, 5));
        var advice = Lesson.ParseMatch(TestData.Read("radgivare.json"), Faction.Storgarden, TestData.Game).Single(l => l.Text.StartsWith("Byt nu till kaffe"));
        for (int x = 0; x < 30; x++) farm.State.Map.SetTerrain(new TilePoint(x, 2), Terrain.Road);
        var shop = farm.PlaceDone("lanthandeln", 10, 3);
        int Trade(string good) => Array.FindIndex(shop.Def.Recipes, r => r.Out[0].Good == farm.G(good) && r.In[0].Good == farm.G("ved"));
        farm.State.Players[0].Produced[farm.G("kaffe")] = 5;
        farm.State.Players[0].Produced[farm.G("verktyg")] = 1;
        shop.SelectRecipe(Trade("verktyg"));
        Assert.True(advice.IsDue(farm.State, 0));
        Assert.False(advice.IsFollowed(farm.State, 0));
        shop.SelectRecipe(Trade("kaffe"));
        Assert.True(advice.IsFollowed(farm.State, 0));
    }

    /// <summary>Femte speltestet: rådet att ta grannens bod kom när tolv hade rustats, och då var två kvar.</summary>
    [Theory, InlineData(Faction.Torpet), InlineData(Faction.Storgarden)]
    public void NobodyIsToldToTakeTheStoreWithTwoMen(Faction me)
    {
        var s = GameState.NewMatch(MatchSetup.OnMap(3, TestData.Map("grannarna"), TestData.Game, (me, false), (me == Faction.Torpet ? Faction.Storgarden : Faction.Torpet, false)));
        var attack = Lesson.ParseMatch(TestData.Read("radgivare.json"), me, TestData.Game).Single(l => l.Text.Contains("har förlorat"));
        s.Players[0].Equipped[TestData.Game.Unit("rafsbrigaden").Index] = 14;
        s.SpawnGroupForTest(0, TestData.Game.Unit("rafsbrigaden"), 2, new TilePoint(24, 30));
        Assert.False(attack.IsDue(s, 0));
        s.SpawnGroupForTest(0, TestData.Game.Unit("rafsbrigaden"), 10, new TilePoint(24, 32));
        Assert.True(attack.IsDue(s, 0));
    }

    /// <summary>
    /// Sjätte speltestet: en kaffepyssling räcker till tio man, och det fick man veta av berättaren när tjugofyra redan hade blivit utan.
    /// </summary>
    [Theory, InlineData(Faction.Torpet), InlineData(Faction.Storgarden)]
    public void ASecondCoffeeBearerIsAskedForWhenThereAreMoreThanTen(Faction me)
    {
        var s = GameState.NewMatch(MatchSetup.OnMap(3, TestData.Map("grannarna"), TestData.NoGuard, (me, false), (me == Faction.Torpet ? Faction.Storgarden : Faction.Torpet, false)));
        int bearer = TestData.Game.Unit("kaffedrangen").Index;
        var second = Lesson.ParseMatch(TestData.Read("radgivare.json"), me, TestData.Game).Single(l => l.Until.Any(c => c.Index == bearer && c.Count == 2));
        s.Players[0].Equipped[bearer] = 1;
        s.SpawnGroupForTest(0, TestData.Game.Unit("rafsbrigaden"), 10, new TilePoint(24, 30));
        Assert.False(second.IsDue(s, 0));
        s.SpawnGroupForTest(0, TestData.Game.Unit("rafsbrigaden"), 1, new TilePoint(24, 32));
        Assert.True(second.IsDue(s, 0));
        Assert.False(second.IsFollowed(s, 0));
        s.Players[0].Equipped[bearer] = 2;
        Assert.True(second.IsFollowed(s, 0));
    }

    /// <summary>
    /// Sjunde speltestet: "klicka på Logen och beställ, ett klick för varje man" sades fast fem redan stod i kön. Den som har beställt behöver
    /// inte höra det, men rådet gäller tills de är rustade, så att det nästa inte kommer för tidigt.
    /// </summary>
    [Theory, InlineData(0), InlineData(3), InlineData(4)]
    public void NobodyIsToldToOrderWhatIsOrdered(int ordered)
    {
        var s = GameState.NewMatch(MatchSetup.OnMap(3, TestData.Map("grannarna"), TestData.Game, (Faction.Torpet, false), (Faction.Storgarden, false)));
        var rakes = TestData.Game.Unit("rafsbrigaden");
        var advice = new Lesson([], [new MissionCondition(ConditionKind.Equipped, rakes.Index, 4)], "Beställ.");
        var next = new Lesson([new MissionCondition(ConditionKind.Equipped, rakes.Index, 4)], [new MissionCondition(ConditionKind.Placed, TestData.Game.Building("koket").Index, 1)], "Köket.");
        var barn = s.PlaceForTest(0, TestData.Game.Building("logen"), new TilePoint(20, 32));
        barn.CompleteAtOnce([]);
        if (ordered > 0) s.Give(CommandType.OrderUnits, barn.Id, rakes.Index, ordered);
        s.Run(1);
        var advisor = Teacher([advice, next]);
        var said = Listen(s, advisor, 2 * Advisor.LessonRepeat).Where(r => r.Warning is null).Select(r => r.Text).ToList();
        Assert.Equal(ordered == 4 ? 0 : 2, said.Count(t => t == "Beställ."));
        Assert.DoesNotContain("Köket.", said);
        Assert.Same(advice, advisor.Current);
        // Bubblan och ringen följer Pointed. I åttonde speltestet stod rådet kvar i bubblan fast ingen hade sagt det.
        Assert.Same(ordered == 4 ? null : advice, advisor.Pointed);

        s.Players[0].Equipped[rakes.Index] = 4;
        Assert.Contains("Köket.", Listen(s, advisor, Advisor.LessonRepeat).Select(r => r.Text));
    }

    /// <summary>
    /// Sjunde speltestet: "anfallsmål: grannens bod, samtliga på en gång" sades medan vi stod i snåret och klockan gick för oss. Den som
    /// lydde hade gått ifrån en seger.
    /// </summary>
    [Theory, InlineData(Faction.Torpet), InlineData(Faction.Storgarden)]
    public void NobodyIsSentAwayWhileTheClockRunsForUs(Faction me)
    {
        var s = GameState.NewMatch(MatchSetup.OnMap(3, TestData.Map("grannarna"), TestData.Game, (me, false), (me == Faction.Torpet ? Faction.Storgarden : Faction.Torpet, false)));
        var attack = Lesson.ParseMatch(TestData.Read("radgivare.json"), me, TestData.Game).Single(l => l.Text.Contains("har förlorat"));
        s.SpawnGroupForTest(0, TestData.Game.Unit("rafsbrigaden"), 12, new TilePoint(47, 19));
        s.Run(20);
        Assert.Equal(0, s.ThicketHolder);
        Assert.True(attack.IsDue(s, 0), "utan sylt går ingen klocka");
        s.Players[0].Produced[TestData.Game.GoodIndex("sylt")] = 1;
        Assert.False(attack.IsDue(s, 0));

        // Åttonde speltestet: grannen kliver in i ringen, klockan stannar, och i samma stund kom rådet. Då behövs alla där de står.
        s.SpawnGroupForTest(1, TestData.Game.Unit("rafsbrigaden"), 5, new TilePoint(47, 23));
        s.Run(1 * GameState.TicksPerSecond);
        Assert.Equal(GameMap.NoOwner, s.ThicketHolder);
        Assert.False(attack.IsDue(s, 0), "de slåss om snåret");
    }

    [Fact]
    public void AnAdviceCanBeAboutTheChoiceAlone()
    {
        var farm = new Farm(start: new TilePoint(5, 5));
        int hen = TestData.Game.GoodIndex("hona");
        var advice = new Lesson(Array.Empty<MissionCondition>(), Array.Empty<MissionCondition>(), "Välj höns.", Choose: hen);
        var coop = farm.PlaceDone("honshuset", 20, 20);
        Assert.False(advice.Once);
        Assert.False(advice.IsFollowed(farm.State, 0));
        farm.State.Give(CommandType.SelectRecipe, coop.Id, Array.FindIndex(coop.Def.Recipes, r => r.Out[0].Good == hen));
        farm.State.Run(1);
        Assert.True(advice.IsFollowed(farm.State, 0));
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

    /// <summary>Den som lägger ut fällorna innan Sixten hinner be om det har också gjort det, även när de har slagit igen.</summary>
    [Fact]
    public void WhatWasDoneBeforeTheAdviceIsNotAskedForLater()
    {
        var s = Empty();
        int well = TestData.Game.Building("brunnen").Index;
        var advisor = Teacher(new Lesson[] { new(Array.Empty<MissionCondition>(), new[] { new MissionCondition(ConditionKind.Placed, well, 1) }, "Bygg brunnen.") });
        s.Give(CommandType.PlaceBuilding, well, 12, 12);
        s.Run(1);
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
        var said = Listen(Empty(), advisor, 10 * Advisor.LessonRepeat).Where(r => r.Warning is null).Select(r => r.Text).ToList();
        // Granskningen: samma råd upp till tjugo gånger. Två räcker, och ringen står kvar runt det första som inte är gjort.
        Assert.Equal(new[] { "Ett.", "Ett.", "Två.", "Två." }, said.Where(t => t is "Ett." or "Två."));
        Assert.Equal("Ett.", advisor.Current!.Text);
        Assert.True(advisor.HasSaidEnough);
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
        Assert.InRange(lessons.Length, 10, 38);
        var farm = new Farm(start: new TilePoint(5, 5));
        // Gården i provet har ingen vakt från start, så rådet om den är redan förbi.
        foreach (var l in lessons) Assert.Equal(l.Watch, l.IsFollowed(farm.State, 0));
        foreach (var c in lessons.SelectMany(l => l.Until).Where(c => c.Kind == ConditionKind.Placed))
            Assert.True(TestData.Game.Buildings[c.Index].AllowedFor(faction), TestData.Game.Buildings[c.Index].Id);
        Assert.Equal(lessons[0].Text, Listen(farm.State, Teacher(lessons), 100)[0].Text);
    }

    /// <summary>
    /// Femte speltestet: i uppdrag 10 tog kaffet slut på söndagen, när lanthandeln är stängd. Varningen för lite kaffe på lördagen
    /// kommer vid två koppar, och uppdraget börjar med 38. Då är det ett råd som säger till.
    /// </summary>
    [Fact]
    public void TheLastMissionWarnsOfSundayWhileTheShopIsOpen()
    {
        var s = GameState.NewMatch(MatchSetup.ForMission(TestData.Game.Campaign.Find("mobilisering")!, TestData.Game));
        var plan = new MissionPlanPlayer(MissionPlan.Parse(TestData.Read("ai/uppdrag/mobilisering.json"), TestData.Game));
        var advisor = Teacher(Of("mobilisering"));
        int said = 0;
        while (!GameClock.IsSunday(s.Clock))
        {
            s.Tick(plan.Next(s));
            if (advisor.Update(s) is { } r && r.Text.Contains("I morgon är Lanthandeln stängd")) said++;
        }
        Assert.Equal(1, said);
    }

    /// <summary>Varje uppdrag börjar med ett råd om något som inte är gjort, och råden handlar bara om det som är upplåst.</summary>
    [Theory, MemberData(nameof(CampaignTests.All), MemberType = typeof(CampaignTests))]
    public void EveryMissionHasATeacher(string id)
    {
        var mission = TestData.Game.Campaign.Find(id)!;
        var lessons = Of(id);
        // De sista uppdragen är långa, och striden där har råd om både det som ska rustas och var alla ska stå.
        Assert.InRange(lessons.Length, 5, mission.Number < 9 ? 13 : 17);
        var s = GameState.NewMatch(MatchSetup.ForMission(mission, TestData.Game));
        foreach (var l in lessons.Where(l => l.IsDue(s, 0))) Assert.False(l.IsFollowed(s, 0), $"redan gjort från början: {l.Text}");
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
