using Hallonkriget.Sim.Advice;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.Military;
using Hallonkriget.Sim.People;
using Hallonkriget.Sim.Tests.Campaign;

namespace Hallonkriget.Sim.Tests.Advice;

/// <summary>
/// Granskningen: matchen avgjordes en halv till två minuter efter det första hotet, utan förvarning. Utkiken säger till när
/// en armé lämnar sin gård, och rådgivaren talar om striden så länge den pågår.
/// </summary>
public class LookoutTests
{
    /// <summary>Två människors gårdar på Grannarna, med stugan på var sin sida.</summary>
    private static GameState Two() => GameState.NewMatch(MatchSetup.OnMap(7, TestData.Map("grannarna"), TestData.Game, (Faction.Torpet, false), (Faction.Storgarden, false)));

    private static Building Home(GameState s, int player) => s.Buildings.First(b => b.Owner == player && b.Def.IsStorage);

    private static Group Send(GameState s, string unit, int count, byte owner, TilePoint at) => s.SpawnGroupForTest(owner, TestData.Game.Unit(unit), count, at);

    private static List<(int Tick, Sim.Advice.Warning Warning)> Watch(GameState s, byte player, int ticks)
    {
        var lookout = new Lookout(player);
        var said = new List<(int, Sim.Advice.Warning)>();
        for (int i = 0; i < ticks; i++)
        {
            s.Run(1);
            if (s.TickCount % 10 == 0 && lookout.Update(s, Lookout.Approaching(s, player)) is { } w) said.Add((s.TickCount, w));
        }
        return said;
    }

    [Fact]
    public void AnArmyThatLeavesItsFarmIsSeenByTheOneItIsGoingTo()
    {
        var s = Two();
        var (ours, theirs) = (Home(s, 0), Home(s, 1));
        var rakes = Send(s, "rafsbrigaden", 12, 1, new TilePoint(theirs.Entrance.X, theirs.Entrance.Y + 2));
        var geese = Send(s, "gasskvadronen", 5, 1, new TilePoint(theirs.Entrance.X, theirs.Entrance.Y + 5));
        // Hemma på gården är det ingen annans sak.
        Assert.Empty(Watch(s, 0, 100));
        foreach (var g in new[] { rakes, geese }) s.Tick(new[] { new Command(s.TickCount, 1, CommandType.AttackBuilding, g.Id, ours.Id) });
        var mine = new Lookout(0);
        var other = new Lookout(1);
        var said = new List<(int Tick, Sim.Advice.Warning Warning)>();
        int taking = 0;
        while (taking == 0 && s.TickCount < 6000)
        {
            s.Run(1);
            if (ours.CaptureTicks > 0) taking = s.TickCount;
            if (s.TickCount % 10 != 0) continue;
            if (mine.Update(s, Lookout.Approaching(s, 0)) is { } w) said.Add((s.TickCount, w));
            Assert.Empty(Lookout.Approaching(s, 1));
            Assert.Null(other.Update(s, Lookout.Approaching(s, 1)));
        }
        Assert.True(said[0].Warning.IsNew);
        Assert.Equal((1, ours.Id), (said[0].Warning.Army.Enemy, said[0].Warning.Army.House));
        Assert.True(said[0].Warning.Army.Count >= 5);
        Assert.True(taking - said[0].Tick >= 40 * 10, $"{(taking - said[0].Tick) / 10} sekunder är för kort tid för att ställa upp sig");
        Assert.InRange(said[0].Warning.Army.Seconds, 30, 120);
    }

    /// <summary>Den som marscherar till en ruta vid vår gård är på väg hit. Den som går på sin egen mark, eller en ensam man, är det inte.</summary>
    [Fact]
    public void AMarchTowardsUsCountsButNotAWalkAtHome()
    {
        var s = Two();
        var (ours, theirs) = (Home(s, 0), Home(s, 1));
        int side = Math.Sign(ours.Entrance.X - theirs.Entrance.X);
        var g = Send(s, "rafsbrigaden", 6, 1, new TilePoint(theirs.Entrance.X, theirs.Entrance.Y + 3));
        s.Tick(new[] { new Command(s.TickCount, 1, CommandType.MoveGroup, g.Id, theirs.Entrance.X + side * 12, theirs.Entrance.Y) });
        Assert.Empty(Watch(s, 0, 300));
        s.Tick(new[] { new Command(s.TickCount, 1, CommandType.MoveGroup, g.Id, ours.Entrance.X - side * 8, ours.Entrance.Y) });
        var w = Assert.Single(Watch(s, 0, 600)).Warning;
        Assert.Equal((6, 0, -1), (w.Army.Men, w.Army.Animals, w.Army.House));

        var alone = Two();
        var scout = Send(alone, "rafsbrigaden", 1, 1, new TilePoint(theirs.Entrance.X, theirs.Entrance.Y + 3));
        alone.Tick(new[] { new Command(alone.TickCount, 1, CommandType.MoveGroup, scout.Id, ours.Entrance.X - side * 8, ours.Entrance.Y) });
        Assert.Empty(Watch(alone, 0, 600));
    }

    /// <summary>Mot datorn: varslet kommer minst en minut före den första striden, i match efter match.</summary>
    [Theory, InlineData(1UL), InlineData(2UL), InlineData(3UL)]
    public void TheComputersAttackIsAnnouncedAMinuteBefore(ulong seed)
    {
        // Spelare 0 är en människa som inte gör något: datorn anfaller en gård med bara gubben.
        var s = GameState.NewMatch(MatchSetup.OnMap(seed, TestData.Map("grannarna"), TestData.Game, (Faction.Torpet, false), (Faction.Storgarden, true)));
        var lookout = new Lookout(0);
        int warned = -1, house = -1, fight = -1;
        while (fight < 0 && s.TickCount < 90 * 600)
        {
            s.Run(1);
            if (s.TickCount % 10 != 0) continue;
            if (lookout.Update(s, Lookout.Approaching(s, 0)) is { } w)
            {
                if (warned < 0) (warned, _) = (s.TickCount, Assert.IsType<Sim.Advice.Warning>(w));
                if (w.Army.House >= 0 && house < 0) house = s.TickCount;
            }
            if (s.Buildings.Any(b => b.Owner == 0 && b.CaptureTicks > 0) || s.People.Any(p => p.Owner == 0 && p.CombatTicks > 0)) fight = s.TickCount;
        }
        Assert.True(warned > 0 && house > 0, "inget varsel");
        Assert.True(fight - warned >= 55 * 10, $"varslet kom {(fight - warned) / 10} sekunder före striden");
    }

    // ---- Rådgivaren ----

    private static Advisor Sixten(params Lesson[] lessons) => new(AdvisorLines.Parse(TestData.Read("radgivare.json"), Faction.Torpet), 0) { Lessons = lessons };

    private static List<Remark> Listen(GameState s, Advisor advisor, int ticks, Action? everyTick = null)
    {
        var said = new List<Remark>();
        for (int i = 0; i < ticks; i++)
        {
            everyTick?.Invoke();
            s.Run(1);
            if (advisor.Update(s) is { } r) said.Add(r);
        }
        return said;
    }

    [Fact]
    public void TheAdvisorSaysWhoIsComingHowManyAndWhen()
    {
        var s = Two();
        var (ours, theirs) = (Home(s, 0), Home(s, 1));
        var advisor = Sixten();
        var groups = new[] { Send(s, "rafsbrigaden", 12, 1, new TilePoint(theirs.Entrance.X, theirs.Entrance.Y + 2)), Send(s, "rafsbrigaden", 9, 1, new TilePoint(theirs.Entrance.X, theirs.Entrance.Y + 7)) };
        foreach (var g in groups) s.Tick(new[] { new Command(s.TickCount, 1, CommandType.AttackBuilding, g.Id, ours.Id) });
        Remark? r = null;
        for (int i = 0; i < 900 && r?.Warning is not (WarningKind.ArmyTakes or WarningKind.ArmyComes); i++) r = Listen(s, advisor, 1).FirstOrDefault();
        Assert.NotNull(r);
        Assert.Contains("man", r.Text);
        Assert.Contains("om e", r.Text); // om en minut, om ett par minuter
        Assert.DoesNotContain("{", r.Text);
        Assert.True(advisor.IsWar);
    }

    /// <summary>Uppdrag 7, 20:16: elva rekryter och tolv räfsor stod i logen, och Sixten talade om fiskeboden.</summary>
    [Fact]
    public void DuringAFightHeTalksAboutTheLoge()
    {
        var farm = new Farm(start: new TilePoint(5, 5));
        var s = farm.State;
        var barn = farm.PlaceDone("logen", 14, 5);
        for (int i = 0; i < 11; i++) s.SpawnPerson(0, PersonRole.Recruit, barn.Entrance);
        farm.Put(barn, "rafsa", 12);
        farm.RunUntil(() => s.RecruitsIn(barn).Count == 11, 100, "rekryterna är inne");
        var never = new Lesson(Array.Empty<Sim.Campaign.MissionCondition>(), new[] { new Sim.Campaign.MissionCondition(Sim.Campaign.ConditionKind.Traps, -1, 9) }, "Bygg fiskeboden.");
        var advisor = Sixten(never);
        Assert.Contains(Listen(s, advisor, 50), r => r.Text == never.Text);

        var ourMen = s.SpawnGroupForTest(0, TestData.Game.Unit("hogaffelgardet"), 5, new TilePoint(26, 20));
        var theirMen = s.SpawnGroupForTest(1, TestData.Game.Unit("hogaffelgardet"), 5, new TilePoint(30, 20));
        void KeepFighting()
        {
            foreach (var p in s.People) if (p.Group == ourMen.Id || p.Group == theirMen.Id) p.Mood = 90;
        }
        var said = Listen(s, advisor, 3000, KeepFighting);
        Assert.DoesNotContain(said, r => r.Text == never.Text);
        var loge = said.Where(r => r.Warning == WarningKind.RecruitsReady).ToList();
        Assert.Equal(2, loge.Count);
        Assert.Contains("elva rekryter", loge[0].Text, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("tolv", loge[0].Text);
        Assert.All(said, r => Assert.True(r.Warning <= WarningKind.GearWithoutRecruits, r.Text));
        // När det är över är rådet tillbaka.
        Assert.Equal(never, advisor.Current);
    }

    /// <summary>
    /// Med platserna slåss gubbens gäng från början av matchen. Tystnade rådgivaren då fick den som är ny inga råd om gården i flera minuter.
    /// </summary>
    [Theory, InlineData("ganget", false), InlineData("gubben", true), InlineData("hogaffelgardet", true)]
    public void OnlyTheGangFightsWithoutHoldingBackTheAdvice(string unit, bool holds)
    {
        var s = new Farm(start: new TilePoint(5, 5)).State;
        var never = new Lesson(Array.Empty<Sim.Campaign.MissionCondition>(), new[] { new Sim.Campaign.MissionCondition(Sim.Campaign.ConditionKind.Traps, -1, 9) }, "Bygg fiskeboden.");
        var advisor = Sixten(never);
        Listen(s, advisor, 50);
        var ourMen = Send(s, unit, unit == "gubben" ? 1 : 5, 0, new TilePoint(26, 20));
        var theirMen = Send(s, "hogaffelgardet", 5, 1, new TilePoint(30, 20));
        int fought = 0, war = 0;
        Listen(s, advisor, 600, () =>
        {
            foreach (var p in s.People) if (p.Group == ourMen.Id || p.Group == theirMen.Id) p.Mood = 90;
            if (s.People.Any(p => p.Group == ourMen.Id && p.CombatTicks > 0 && p.Foe >= 0)) fought++;
            if (advisor.IsWar) war++;
        });
        Assert.True(fought > 200, $"de slogs i {fought} tick");
        Assert.Equal(holds, war > 200);
        if (!holds) Assert.Equal((0, never), (war, advisor.Current));
    }

    /// <summary>
    /// Sjätte speltestet, uppdrag 6: tre dörrvakter var beställda och väntade på lock, och Sixten bad om att få rekryterna till räfsor.
    /// </summary>
    [Theory]
    [InlineData(3, false)]
    [InlineData(1, true)]
    public void RecruitsWhoAreSpokenForAreLeftAlone(int ordered, bool speaks)
    {
        var farm = new Farm(start: new TilePoint(5, 5));
        var s = farm.State;
        var barn = farm.PlaceDone("logen", 14, 5);
        for (int i = 0; i < 3; i++) s.SpawnPerson(0, PersonRole.Recruit, barn.Entrance);
        farm.Put(barn, "rafsa", 8);
        farm.RunUntil(() => s.RecruitsIn(barn).Count == 3, 100, "rekryterna är inne");
        farm.Command(CommandType.OrderUnits, barn.Id, TestData.Game.Unit("hogaffelgardet").Index, ordered);
        Assert.Equal(ordered, barn.Orders.Sum(o => o.Count));
        var ourMen = s.SpawnGroupForTest(0, TestData.Game.Unit("hogaffelgardet"), 5, new TilePoint(26, 20));
        var theirMen = s.SpawnGroupForTest(1, TestData.Game.Unit("hogaffelgardet"), 5, new TilePoint(30, 20));
        var said = Listen(s, Sixten(), 900, () =>
        {
            foreach (var p in s.People) if (p.Group == ourMen.Id || p.Group == theirMen.Id) p.Mood = 90;
        });
        Assert.Equal(speaks, said.Any(r => r.Warning is WarningKind.RecruitsReady));
        Assert.DoesNotContain(said, r => r.Warning is WarningKind.RecruitsWithoutGear or WarningKind.GearWithoutRecruits);
    }

    [Fact]
    public void AHouseAboutToFallIsNamed()
    {
        var farm = new Farm(start: new TilePoint(5, 5));
        var store = farm.PlaceDone("boden", 26, 20);
        var man = farm.State.SpawnGroupForTest(1, TestData.Game.Unit("rafsbrigaden"), 1, store.Entrance);
        farm.Command(CommandType.AttackBuilding, man.Id, store.Id, player: 1);
        var said = Listen(farm.State, Sixten(), 190);
        Assert.Contains("Boden", said.First(r => r.Warning == WarningKind.HouseFalls).Text);
    }

    // ---- Femte speltestet ----

    /// <summary>
    /// "Fem man går mot Boden", och en halv minut senare stod tjugo man och en traktor där: vågen räknades en grupp i taget,
    /// allteftersom de hann ut från Holgers gård. Varslet ska säga hur många som kommer.
    /// </summary>
    [Fact]
    public void AMissionsWholeWaveIsCountedFromTheStart()
    {
        var mission = TestData.Game.Campaign.Find("mobilisering")!;
        int last = Enumerable.Range(0, mission.Events.Length).Last(i => mission.Events[i].Wave.Length > 1);
        int men = mission.Events[last].Wave.Where(w => TestData.Game.Units[w.Unit].TakesHouses).Sum(w => w.Count);
        var s = GameState.NewMatch(MatchSetup.ForMission(mission, TestData.Game));
        var plan = new Sim.Campaign.MissionPlanPlayer(Sim.Campaign.MissionPlan.Parse(TestData.Read("ai/uppdrag/mobilisering.json"), TestData.Game));
        var lookout = new Lookout(0);
        while (s.Mission!.FiredAt[last] < 0 && s.Mission.Outcome == Sim.Campaign.MissionOutcome.Ongoing) s.Tick(plan.Next(s));
        Assert.True(s.Mission.FiredAt[last] >= 0, "spelplanen kom inte till det sista anfallet");
        Sim.Advice.Warning? w = null;
        for (int i = 0; i < 100 && w is null; i++)
        {
            s.Tick(plan.Next(s));
            w = lookout.Update(s, Lookout.Approaching(s, 0));
        }
        Assert.NotNull(w);
        Assert.Equal((men, true), (w.Army.Men, w.Army.House >= 0));
    }

    /// <summary>Uppdrag 7: Holgers drängar går till snåret mitt emellan gårdarna. Då är de inte "på väg hit".</summary>
    [Fact]
    public void ThoseWhoGoToTheThicketAreNotComingHere()
    {
        var s = GameState.NewMatch(MatchSetup.ForMission(TestData.Game.Campaign.Find("hallonsnaret")!, TestData.Game));
        var said = Listen(s, Sixten(), 600).Where(r => r.Warning is WarningKind.ArmyComes or WarningKind.ArmyTakes or WarningKind.ArmyToThicket).ToList();
        var r = Assert.Single(said);
        Assert.Equal(WarningKind.ArmyToThicket, r.Warning);
        Assert.StartsWith("Fem man går mot snåret.", r.Text);
    }

    /// <summary>
    /// Tre sekunder efter varje varsel sade Sixten "utrustning till tolv, och en tom loge", och varslet var borta innan det var läst.
    /// Rekryterna sov ut efter förra striden, och det fanns inget att göra åt det.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void TheWarningStaysWhileTheRecruitsAreOnTheirWay(bool recruitAsleep)
    {
        var farm = new Farm(start: new TilePoint(5, 5));
        var s = farm.State;
        var barn = farm.PlaceDone("logen", 14, 5);
        farm.Put(barn, "rafsa", 12);
        if (recruitAsleep)
        {
            var p = s.SpawnPerson(0, PersonRole.Recruit, farm.Home.Entrance);
            (p.Job, p.Target) = (PersonJob.Resting, farm.Home.Id);
            p.Timer = 100_000;
        }
        var men = s.SpawnGroupForTest(1, TestData.Game.Unit("rafsbrigaden"), 5, new TilePoint(34, 22));
        farm.Command(CommandType.AttackBuilding, men.Id, farm.Home.Id, player: 1);
        var said = Listen(s, Sixten(), 1200, () =>
        {
            foreach (var p in s.People) p.Mood = s.MaxMood(p);
        });
        var warning = said.First(r => r.Warning == WarningKind.ArmyTakes);
        Assert.DoesNotContain(said, r => r != warning && r.Tick >= warning.Tick && r.Tick < warning.Tick + Advisor.NewsPause && r.Warning > WarningKind.ArmyToThicket);
        // Finns det ingen rekryt någonstans ska det sägas, när varslet har fått stå.
        Assert.Equal(!recruitAsleep, said.Any(r => r.Warning == WarningKind.GearWithoutRecruits));
    }

    /// <summary>
    /// Uppdrag 8, mitt i anfallet: "utrustning till nitton, utbilda rekryter i Lillstugan", strax efter att Sixten hade sagt att alla sängar
    /// var tagna. Och de flesta av de nitton var slangbellor utan en enda kart till.
    /// </summary>
    [Theory]
    [InlineData("rafsa", false, false, 12)]
    [InlineData("rafsa", true, false, 0)]
    [InlineData("slangbella", false, false, 0)]
    [InlineData("slangbella", false, true, 12)]
    public void RecruitsAreAskedForOnlyWhenTheyWouldHelp(string gear, bool bedsTaken, bool ammo, int sets)
    {
        var farm = new Farm(start: new TilePoint(5, 5));
        var s = farm.State;
        var barn = farm.PlaceDone("logen", 14, 5);
        farm.Put(barn, gear, 12);
        if (ammo) farm.Put(barn, "kart", 4);
        while (bedsTaken && s.Population(0) < s.Beds(0)) s.SpawnPerson(0, PersonRole.Carrier, farm.Home.Entrance);
        var men = s.SpawnGroupForTest(1, TestData.Game.Unit("rafsbrigaden"), 5, new TilePoint(34, 22));
        farm.Command(CommandType.AttackBuilding, men.Id, farm.Home.Id, player: 1);
        var said = Listen(s, Sixten(), 1200, () =>
        {
            foreach (var p in s.People) p.Mood = s.MaxMood(p);
        });
        Assert.Contains(said, r => r.Warning == WarningKind.ArmyTakes);
        Assert.Equal(sets > 0, said.Any(r => r.Warning == WarningKind.GearWithoutRecruits));
    }
}
