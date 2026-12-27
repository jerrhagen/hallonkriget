using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Events;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.Military;
using Hallonkriget.Sim.People;
using Hallonkriget.Sim.Scouts;

namespace Hallonkriget.Sim.Tests.Military;

/// <summary>
/// Skolklockan, vedslungan, visselpipan, smällarna och dragspelet, och det som händer när gubben går hem sur (docs/beslut.md, F53).
/// Termosen och det gemensamma provas i TrickTests.
/// </summary>
public class SignalTests
{
    private const int Second = GameState.TicksPerSecond;
    private static readonly Command[] None = Array.Empty<Command>();
    private static readonly HeroRules Rules = TestData.Game.Heroes;
    private static readonly HeroTrick Bell = Rules.Abilities.Single(a => a.Kind == TrickKind.LineUp), Sling = Rules.Abilities.Single(a => a.Kind == TrickKind.Sling),
        Whistle = Rules.Abilities.Single(a => a.Kind == TrickKind.Charge);
    private static readonly HeroTrick Crackers = Rules.Pocket.Single(a => a.Kind == TrickKind.Scare), Accordion = Rules.Pocket.Single(a => a.Kind == TrickKind.Hurry);

    /// <summary>Torpet i väster och Storgården i öster på en tom karta. Algot och Holger står mitt på, tio rutor isär.</summary>
    private static (GameState State, Person Algot, Person Holger) Match(ulong seed = 5)
    {
        var s = GameState.NewMatch(new MatchSetup(seed, 120, 40, new[] { new PlayerSetup(Faction.Torpet, false, new TilePoint(5, 12)), new PlayerSetup(Faction.Storgarden, false, new TilePoint(105, 12)) }, TestData.Game));
        s.Tick(None);
        var (algot, holger) = (s.HeroOf(0)!, s.HeroOf(1)!);
        Field.Put(s, algot, new TilePoint(50, 20));
        Field.Put(s, holger, new TilePoint(65, 20));
        return (s, algot, holger);
    }

    private static Person Put(GameState s, byte owner, string unit, int x, int y)
    {
        var g = s.SpawnGroupForTest(owner, TestData.Game.Unit(unit), 1, new TilePoint(x, y));
        var p = s.People.First(q => q.Id == g.Members[0]);
        (p.Tile, p.From, p.Job) = (new TilePoint(x, y), new TilePoint(x, y), PersonJob.Soldiering);
        return p;
    }

    private static void Use(GameState s, int player, HeroTrick t) => s.Tick(new[] { new Command(s.TickCount, (byte)player, CommandType.UseAbility, t.Index) });
    private static void UsePocket(GameState s, int player) => s.Tick(new[] { new Command(s.TickCount, (byte)player, CommandType.UsePocket) });

    private static List<GameEvent> Run(GameState s, int ticks)
    {
        var heard = new List<GameEvent>();
        for (int i = 0; i < ticks; i++)
        {
            s.Tick(None);
            heard.AddRange(s.Events);
        }
        return heard;
    }

    private static int Apart(TilePoint a, TilePoint b) => Math.Max(Math.Abs(a.X - b.X), Math.Abs(a.Y - b.Y));

    // ---- Skolklockan ----

    [Fact]
    public void TheBellLinesUpGrownUpFoesNearAlgot()
    {
        var (s, algot, holger) = Match();
        Field.Put(s, holger, new TilePoint(54, 20));
        Person near = Put(s, 1, "rafsbrigaden", 53, 23), goose = Put(s, 1, "gasskvadronen", 48, 20), far = Put(s, 1, "rafsbrigaden", 50 + Bell.Radius + 1, 20), mine = Put(s, 0, "rafsbrigaden", 49, 21);
        near.Facing = 1;
        Use(s, 0, Bell);
        var used = Assert.Single(s.Events, e => e.Kind == GameEventKind.AbilityUsed);
        Assert.Equal((2, algot.Tile), (used.Count, used.At));
        Assert.All(new[] { near, holger }, p => Assert.Equal(PauseKind.LinedUp, p.Pause));
        Assert.All(new[] { goose, far, mine, algot }, p => Assert.Equal(PauseKind.None, p.Pause));
        Assert.Equal(1, near.Facing);
        Assert.Equal(TrickAnswer.Cooling, s.CanUseAbility(0, Bell.Index));
    }

    /// <summary>Så länge de står på led går de inte och slår inte, och ett slag väcker dem inte. Sedan är allt som vanligt.</summary>
    [Fact]
    public void ThoseInLineStandStillAlsoWhenTheyAreHit()
    {
        var (s, algot, holger) = Match();
        algot.Shots = holger.Shots = 0;
        var rake = Put(s, 1, "rafsbrigaden", 51, 20);
        var foe = Put(s, 0, "rafsbrigaden", 52, 20);
        rake.Mood = foe.Mood = 60;
        Use(s, 0, Bell);
        var at = rake.Tile;
        int mood = rake.Mood;
        var heard = Run(s, Bell.Ticks - 2);
        Assert.DoesNotContain(heard, e => e.Kind == GameEventKind.Strike && e.Person == rake.Id);
        Assert.Contains(heard, e => e.Kind is GameEventKind.Strike or GameEventKind.Shot && e.Target == rake.Id);
        Assert.True(rake.Mood < mood);
        Assert.Equal((at, PauseKind.LinedUp), (rake.Tile, rake.Pause));
        rake.Mood = 60;
        Assert.Contains(Run(s, 6 * Second), e => e.Kind == GameEventKind.Strike && e.Person == rake.Id);
    }

    [Fact]
    public void WhoeverIsMidStepFinishesItBeforeStandingInLine()
    {
        var (s, algot, _) = Match();
        algot.Shots = 0;
        var rake = Put(s, 1, "rafsbrigaden", 60, 23);
        s.Tick(new[] { new Command(s.TickCount, 1, CommandType.MoveGroup, rake.Group, 40, 23) });
        for (int i = 0; i < 60 * Second && !(Apart(rake.Tile, algot.Tile) is 3 or 4 && rake.StepProgress < rake.StepTotal / 2); i++) s.Tick(None);
        rake.Mood = 60;
        var tile = rake.Tile;
        Assert.InRange(Apart(tile, algot.Tile), 3, 4);
        Use(s, 0, Bell);
        Assert.Equal(PauseKind.LinedUp, rake.Pause);
        // Algot ska inte vara i vägen när den går vidare.
        Field.Put(s, algot, new TilePoint(20, 30));
        Run(s, 3 * Second);
        Assert.Equal(tile, rake.Tile);
        Assert.True(rake.StepProgress >= rake.StepTotal, "steget är klart");
        Run(s, Bell.Ticks - Second);
        Assert.NotEqual(tile, rake.Tile);
    }

    [Fact]
    public void TheBellStopsAStormAndHolgerCannotBlowTheWhistleInLine()
    {
        var (s, _, holger) = Match();
        Field.Put(s, holger, new TilePoint(54, 21));
        var rakes = s.SpawnGroupForTest(1, TestData.Game.Unit("rafsbrigaden"), 4, new TilePoint(55, 18));
        s.Tick(None);
        s.Tick(new[] { new Command(s.TickCount, 1, CommandType.StormGroup, rakes.Id) });
        var men = s.People.Where(p => p.Group == rakes.Id).ToArray();
        Assert.All(men, p => Assert.True(p.StormTicks > 0));
        for (int i = 0; i < 2 * Second && !men.Any(p => Apart(p.Tile, s.HeroOf(0)!.Tile) <= Bell.Radius); i++) s.Tick(None);
        Use(s, 0, Bell);
        Assert.All(men.Where(p => p.Pause == PauseKind.LinedUp), p => Assert.Equal(0, p.StormTicks));
        Assert.Contains(men, p => p.Pause == PauseKind.LinedUp);
        Assert.Equal(TrickAnswer.InLine, s.CanUseAbility(1, Whistle.Index));
        Run(s, Bell.Ticks);
        Assert.NotEqual(TrickAnswer.InLine, s.CanUseAbility(1, Whistle.Index));
    }

    [Fact]
    public void ABellWithNobodyToHearItIsNotWasted()
    {
        var (s, _, _) = Match();
        Put(s, 1, "gasskvadronen", 51, 21);
        Assert.Equal(TrickAnswer.NobodyNear, s.CanUseAbility(0, Bell.Index));
        Use(s, 0, Bell);
        Assert.DoesNotContain(s.Events, e => e.Kind == GameEventKind.AbilityUsed);
        Put(s, 1, "rafsbrigaden", 53, 20);
        Assert.Equal(TrickAnswer.Ready, s.CanUseAbility(0, Bell.Index));
    }

    // ---- Vedslungan ----

    private static void Stock(GameState s, int player, string good, int count)
    {
        var home = s.Buildings.First(b => b.Owner == player);
        int g = s.Data.GoodIndex(good);
        while (home.TakeOutput(g)) { }
        for (int i = 0; i < count; i++) home.PutOnTop(g);
    }

    [Fact]
    public void TheSlingStandsForAMinuteAndCostsFourLogsAndAPlank()
    {
        var (s, algot, _) = Match();
        Stock(s, 0, "ved", 4);
        Stock(s, 0, "brador", 1);
        Use(s, 0, Sling);
        var sling = Assert.Single(s.Slings);
        Assert.Equal(((byte)0, algot.Tile, -1), (sling.Owner, sling.Tile, sling.LastThrowAt));
        Assert.Equal(60 * Second, sling.Until - sling.BuiltAt);
        var home = s.Buildings.First(b => b.Owner == 0);
        Assert.Equal((0, 0), (home.OutputCount(s.Data.GoodIndex("ved")), home.OutputCount(s.Data.GoodIndex("brador"))));
        Stock(s, 0, "ved", 9);
        Stock(s, 0, "brador", 9);
        Assert.Equal(TrickAnswer.Cooling, s.CanUseAbility(0, Sling.Index));
        Run(s, 30 * Second);
        Assert.InRange(s.AbilityTicksLeft(0, Sling.Index), 29 * Second, 30 * Second);
        var down = Assert.Single(Run(s, 31 * Second), e => e.Kind == GameEventKind.SlingDown);
        Assert.Equal(((byte)0, -1, sling.Tile), (down.Player, down.Person, down.At));
        Assert.Empty(s.Slings);
        Assert.Equal(TrickAnswer.Ready, s.CanUseAbility(0, Sling.Index));
        Stock(s, 0, "brador", 0);
        Assert.Equal(TrickAnswer.CannotPay, s.CanUseAbility(0, Sling.Index));
    }

    /// <summary>Den kastar på fiendens soldater inom räckhåll, också när Algot har gått, men inte på folket som arbetar.</summary>
    [Fact]
    public void TheSlingThrowsAtSoldiersWithinReach()
    {
        var (s, algot, holger) = Match();
        Field.Put(s, holger, new TilePoint(100, 30));
        Use(s, 0, Sling);
        Field.Put(s, algot, new TilePoint(20, 20));
        var worker = s.People.First(p => p.Owner == 1 && p.Role == PersonRole.Carrier);
        (worker.Tile, worker.From) = (new TilePoint(53, 20), new TilePoint(53, 20));
        Put(s, 1, "rafsbrigaden", 50 + Sling.Radius + 1, 20);
        Assert.DoesNotContain(Run(s, 6 * Second), e => e.Kind == GameEventKind.SlingThrew);
        var (s2, a2, h2) = Match();
        Field.Put(s2, h2, new TilePoint(100, 30));
        Use(s2, 0, Sling);
        Field.Put(s2, a2, new TilePoint(20, 20));
        var rakes = Enumerable.Range(0, 5).Select(i => Put(s2, 1, "hogaffelgardet", 50 + Sling.Radius, 18 + i)).ToArray();
        int mood = rakes.Sum(p => p.Mood);
        var thrown = Run(s2, 30 * Second).Where(e => e.Kind == GameEventKind.SlingThrew).ToList();
        Assert.InRange(thrown.Count, 30 * Second / Sling.EveryTicks - 1, 30 * Second / Sling.EveryTicks + 1);
        var hits = thrown.Where(e => e.Target >= 0).ToList();
        Assert.NotEmpty(hits);
        Assert.True(rakes.Sum(p => p.Mood) <= mood - hits.Count * (Sling.Attack - s2.Data.Unit("hogaffelgardet").Defence));
        Assert.InRange(s2.Slings[0].LastThrowAt, s2.TickCount - Sling.EveryTicks, s2.TickCount);
        Assert.All(thrown, e => Assert.Equal((byte)0, e.Player));
    }

    [Fact]
    public void AFoeWhoReachesTheSlingTopplesItAndAlgotMayBuildANewOne()
    {
        var (s, algot, _) = Match();
        Use(s, 0, Sling);
        var at = s.Slings[0].Tile;
        Field.Put(s, algot, new TilePoint(20, 20));
        Put(s, 0, "rafsbrigaden", at.X + 1, at.Y);
        Run(s, 1);
        Assert.Single(s.Slings);
        var rake = Put(s, 1, "rafsbrigaden", at.X, at.Y + 1);
        var down = Assert.Single(Run(s, 1), e => e.Kind == GameEventKind.SlingDown);
        Assert.Equal(((byte)0, rake.Id, at), (down.Player, down.Person, down.At));
        Assert.Empty(s.Slings);
        Stock(s, 0, "ved", 4);
        Stock(s, 0, "brador", 1);
        Assert.Equal(TrickAnswer.Ready, s.CanUseAbility(0, Sling.Index));
    }

    [Fact]
    public void HeDoesNotBuildASlingWithAFoeAtHisElbow()
    {
        var (s, _, _) = Match();
        Put(s, 1, "rafsbrigaden", 51, 20);
        Assert.Equal(TrickAnswer.FoeTooNear, s.CanUseAbility(0, Sling.Index));
        Use(s, 0, Sling);
        Assert.Empty(s.Slings);
    }

    // ---- Visselpipan ----

    [Fact]
    public void OnTheWhistleHisMenStormAndNobodyIsWindedAfterwards()
    {
        var (s, _, holger) = Match();
        Field.Put(s, holger, new TilePoint(56, 26));
        var target = Enumerable.Range(0, 3).Select(i => Put(s, 0, "rafsbrigaden", 54 + i, 20)).ToArray();
        foreach (var p in target) p.Mood = 60;
        var rakes = s.SpawnGroupForTest(1, TestData.Game.Unit("rafsbrigaden"), 5, new TilePoint(56, 25));
        var far = Put(s, 1, "rafsbrigaden", 56 + Whistle.Radius + 2, 26);
        s.Tick(None);
        var men = s.People.Where(p => p.Group == rakes.Id).ToArray();
        Use(s, 1, Whistle);
        Assert.Equal(5, Assert.Single(s.Events, e => e.Kind == GameEventKind.AbilityUsed).Count);
        Assert.All(men, p => Assert.True(p.StormTicks > 0 && p.OnSignal));
        Assert.False(far.OnSignal);
        bool struck = false;
        for (int i = 0; i < 8 * Second; i++)
        {
            s.Tick(None);
            struck |= s.Events.Any(e => e.Kind == GameEventKind.Shock);
            Assert.All(men, p => Assert.Equal(0, p.WindedTicks));
        }
        Assert.True(struck, "någon kom fram i språng");
        Assert.All(men, p => Assert.False(p.OnSignal));
        // Signalen är inte gruppens eget språng: det har de kvar.
        Assert.Equal(0, rakes.StormReadyAt);
    }

    [Fact]
    public void TheWhistleTurnsAMarchIntoAnAttack()
    {
        var (s, _, holger) = Match();
        Field.Put(s, holger, new TilePoint(56, 26));
        var foe = Put(s, 0, "rafsbrigaden", 56, 20);
        var rakes = s.SpawnGroupForTest(1, TestData.Game.Unit("rafsbrigaden"), 3, new TilePoint(56, 25));
        s.Tick(None);
        s.Tick(new[] { new Command(s.TickCount, 1, CommandType.MoveGroup, rakes.Id, 80, 30) });
        Use(s, 1, Whistle);
        Assert.Equal((GroupOrder.AttackGroup, foe.Group), (rakes.Order, rakes.Target));
    }

    [Fact]
    public void NobodyStormsWhenThereIsNoFoeNear()
    {
        var (s, algot, _) = Match();
        Field.Put(s, algot, new TilePoint(20, 20));
        Put(s, 1, "rafsbrigaden", 64, 21);
        Assert.Equal(TrickAnswer.NobodyNear, s.CanUseAbility(1, Whistle.Index));
        Put(s, 0, "rafsbrigaden", 60, 21);
        Assert.Equal(TrickAnswer.Ready, s.CanUseAbility(1, Whistle.Index));
    }

    private static Building Kennel(GameState s, byte owner, int x, int y)
    {
        var b = s.PlaceForTest(owner, s.Data.Building("hundkojan"), new TilePoint(x, y));
        b.CompleteAtOnce(Array.Empty<GoodAmount>());
        return b;
    }

    [Fact]
    public void MajorAndTheDogsRunToHolgerBiteAndGoHome()
    {
        var (s, _, holger) = Match();
        Field.Put(s, holger, new TilePoint(85, 20));
        var kennels = new[] { Kennel(s, 1, 100, 20), Kennel(s, 1, 100, 24) };
        for (int i = 0; i < 4; i++) Put(s, 1, "rafsbrigaden", 84 + i, 22);
        for (int i = 0; i < 6; i++) Put(s, 0, "hogaffelgardet", 80 + i, 17).Mood = 900;
        s.Tick(None);
        Use(s, 1, Whistle);
        var major = s.ScoutOf(1)!;
        Assert.Equal(ScoutState.Charging, major.State);
        Assert.Equal(kennels.Select(k => k.Id), major.Pack);
        Assert.Equal(2, s.Events.Count(e => e.Kind == GameEventKind.DogJoined));
        var heard = Run(s, 30 * Second);
        var bites = heard.Where(e => e.Kind == GameEventKind.Bit && s.People.Any(p => p.Id == e.Target && p.Owner == 0 && p.Role == PersonRole.Soldier)).ToList();
        Assert.True(bites.Count >= 6, $"{bites.Count} bett");
        Assert.DoesNotContain(heard, e => e.Kind == GameEventKind.ChasedOff);
        Run(s, 60 * Second);
        Assert.Equal((ScoutState.Home, 0), (major.State, major.Pack.Count));
        Assert.All(kennels, k => Assert.Equal(0, k.AwayUntil));
    }

    /// <summary>Major stannar inte hos Holger när det slåss en bit bort: han springer ända fram till fienden.</summary>
    [Fact]
    public void MajorRunsPastHolgerToTheNearestFoe()
    {
        var (s, _, holger) = Match();
        Field.Put(s, holger, new TilePoint(85, 20));
        for (int i = 0; i < 3; i++) Put(s, 1, "rafsbrigaden", 80, 18 + i);
        var foe = Put(s, 0, "hogaffelgardet", 76, 20);
        foe.Mood = 900;
        Put(s, 0, "hogaffelgardet", 60, 20);
        s.Tick(None);
        Use(s, 1, Whistle);
        var major = s.ScoutOf(1)!;
        Assert.Equal((ScoutState.Charging, foe.Tile), (major.State, major.Goal));
        Assert.Contains(Run(s, 20 * Second), e => e.Kind == GameEventKind.Bit && e.Target == foe.Id);
    }

    /// <summary>Hundarna hör visselpipan på fyrtio rutors håll. Den som vaktar gården medan Holger är hos grannen gör det också sedan.</summary>
    [Fact]
    public void TheDogsStayAtHomeWhenHolgerIsTooFarAway()
    {
        var (s, _, holger) = Match();
        Field.Put(s, holger, new TilePoint(40, 26));
        Kennel(s, 1, 100, 20);
        Put(s, 1, "rafsbrigaden", 41, 26);
        Put(s, 0, "rafsbrigaden", 41, 21);
        Use(s, 1, Whistle);
        Assert.Contains(s.Events, e => e.Kind == GameEventKind.AbilityUsed);
        Assert.Equal((ScoutState.Home, 0), (s.ScoutOf(1)!.State, s.ScoutOf(1)!.Pack.Count));
    }

    // ---- Smällarna och dragspelet ----

    [Fact]
    public void TheCrackersScareTheAnimalsAndStopTheOneWhoStorms()
    {
        var (s, _, _) = Match();
        Person goose = Put(s, 1, "gasskvadronen", 52, 21), hen = Put(s, 1, "honschocktruppen", 53, 22), rake = Put(s, 1, "rafsbrigaden", 48, 18), own = Put(s, 0, "gasskvadronen", 51, 20);
        rake.StormTicks = 30;
        s.Players[0].Pocket = Crackers.Index;
        var before = new[] { goose, hen, rake, own }.Select(p => p.Mood).ToArray();
        UsePocket(s, 0);
        Assert.Equal(3, Assert.Single(s.Events, e => e.Kind == GameEventKind.PocketUsed).Count);
        Assert.InRange(before[0] - goose.Mood, Crackers.Mood, Crackers.Mood + 1);
        Assert.InRange(before[1] - hen.Mood, 2 * Crackers.Mood, 2 * Crackers.Mood + 1);
        Assert.Equal((0, before[3]), (rake.StormTicks, own.Mood));
        Assert.True(rake.WindedTicks > 0);
        Assert.InRange(before[2] - rake.Mood, 0, 1);
        Assert.Equal(TrickAnswer.None, s.CanUsePocket(0));
    }

    [Fact]
    public void TheCrackersChaseOffTheNeighboursDogAndStayInThePocketWhenNobodyHears()
    {
        var (s, algot, _) = Match();
        s.Players[0].Pocket = Crackers.Index;
        Assert.Equal(TrickAnswer.NobodyNear, s.CanUsePocket(0));
        UsePocket(s, 0);
        Assert.Equal(Crackers.Index, s.Players[0].Pocket);
        var major = s.ScoutOf(1)!;
        (major.State, major.Tile, major.From, major.Goal, major.Timer) = (ScoutState.Busy, new TilePoint(53, 22), new TilePoint(53, 22), new TilePoint(53, 22), 300);
        UsePocket(s, 0);
        Assert.Equal(ScoutState.Fleeing, major.State);
        Assert.Equal(algot.Id, Assert.Single(s.Events, e => e.Kind == GameEventKind.ChasedOff).Person);
    }

    [Fact]
    public void TheAccordionMakesThoseAroundHimWalkHalfAsFastAgain()
    {
        var (s, _, _) = Match();
        Person near = Put(s, 0, "rafsbrigaden", 52, 24), far = Put(s, 0, "rafsbrigaden", 50, 20 + Accordion.Radius + 2);
        var carrier = s.People.First(p => p.Owner == 0 && p.Role == PersonRole.Carrier);
        (carrier.Tile, carrier.From) = (new TilePoint(51, 21), new TilePoint(51, 21));
        int before = s.EffectiveSpeed(near);
        s.Players[0].Pocket = Accordion.Index;
        UsePocket(s, 0);
        Assert.Equal(before * 150 / 100, s.EffectiveSpeed(near));
        Assert.True(carrier.HurryTicks > 0);
        Assert.Equal(0, far.HurryTicks);
        Run(s, Accordion.Ticks);
        Assert.Equal((0, before), (near.HurryTicks, s.EffectiveSpeed(near)));
    }

    // ---- När han går hem sur ----

    private static void Lose(GameState s, Person hero)
    {
        hero.Mood = 1;
        s.HurtForTest(hero, 50);
    }

    [Fact]
    public void WhatHeHadInHisPocketFallsToTheGroundAndTheOtherOnePicksItUp()
    {
        var (s, algot, holger) = Match();
        s.Players[0].Pocket = Accordion.Index;
        var tile = algot.Tile;
        Lose(s, algot);
        var dropped = Assert.Single(s.Events, e => e.Kind == GameEventKind.PocketDropped);
        Assert.Equal(((byte)0, algot.Id, Accordion.Index, tile), (dropped.Player, dropped.Person, dropped.Trick, dropped.At));
        Assert.Equal((-1, Accordion.Index, tile), (s.Players[0].Pocket, Assert.Single(s.LostThings).Thing, s.LostThings[0].Tile));
        // Har han redan något i fickan får det ligga.
        s.Players[1].Pocket = Crackers.Index;
        Field.Put(s, holger, new TilePoint(tile.X + 1, tile.Y + 1));
        Run(s, 1);
        Assert.Single(s.LostThings);
        s.Players[1].Pocket = -1;
        var found = Assert.Single(Run(s, 1), e => e.Kind == GameEventKind.PocketFound);
        Assert.Equal(((byte)1, holger.Id, Accordion.Index), (found.Player, found.Person, found.Trick));
        Assert.Equal((0, Accordion.Index), (s.LostThings.Count, s.Players[1].Pocket));
    }

    [Fact]
    public void MajorOrSixtenCanFetchIt()
    {
        var (s, algot, holger) = Match();
        Field.Put(s, holger, new TilePoint(100, 30));
        s.Players[0].Pocket = Crackers.Index;
        Lose(s, algot);
        var lost = s.LostThings[0].Tile;
        Run(s, 3 * Second);
        s.Tick(new[] { new Command(s.TickCount, 1, CommandType.SendScout, lost.X, lost.Y, -1) });
        var found = Assert.Single(Run(s, 60 * Second), e => e.Kind == GameEventKind.PocketFound);
        Assert.Equal(((byte)1, -1, Crackers.Index), (found.Player, found.Person, found.Trick));
        Assert.Equal(Crackers.Index, s.Players[1].Pocket);
    }

    /// <summary>
    /// Allt på en gång, mitt i: några på led, några som stormar på signalen, Major på väg, en slunga som kastar, någon som går fortare och
    /// en sak på marken. Ögonblicksbilden i sparfilen ska ha med det, och matchen gå likadant efteråt.
    /// </summary>
    [Fact]
    public void ASaveInTheMiddleOfItAllLoadsToTheSameMatch()
    {
        var (s, algot, holger) = Match();
        Field.Put(s, holger, new TilePoint(85, 20));
        Field.Put(s, algot, new TilePoint(74, 20));
        Kennel(s, 1, 100, 20);
        // Två är så nära att de hör klockan, och två så långt bort att de fortfarande springer.
        foreach (var (x, y) in new[] { (78, 19), (78, 21), (83, 25), (83, 26) }) Put(s, 1, "rafsbrigaden", x, y).Mood = 300;
        for (int i = 0; i < 3; i++) Put(s, 0, "hogaffelgardet", 75, 19 + i).Mood = 300;
        Stock(s, 0, "ved", 4);
        Stock(s, 0, "brador", 1);
        s.Tick(None);
        s.Players[0].Pocket = Accordion.Index;
        UsePocket(s, 0);
        Use(s, 1, Whistle);
        Use(s, 0, Sling);
        s.Players[0].Pocket = Crackers.Index;
        Run(s, 5);
        Use(s, 0, Bell);
        Lose(s, algot);
        Assert.Contains(s.People, p => p.Pause == PauseKind.LinedUp);
        Assert.Contains(s.People, p => p.HurryTicks > 0);
        Assert.Contains(s.People, p => p.OnSignal);
        Assert.Equal((1, 1, ScoutState.Charging), (s.Slings.Count, s.LostThings.Count, s.ScoutOf(1)!.State));
        var copy = Sim.Replay.Snapshot.Read<GameState>(Sim.Replay.Snapshot.Write(s, s.Data), s.Data);
        for (int i = 0; i < 90 * Second; i++)
        {
            Assert.True(s.Hash() == copy.Hash(), $"Matcherna går isär {i} tick efter laddningen");
            s.Tick(None);
            copy.Tick(None);
        }
    }

    /// <summary>De egna omkring tappar tio, men ingen går hem bara för det. De som jagade honom får tio.</summary>
    [Fact]
    public void HisPeopleLoseHeartAndTheOthersGainIt()
    {
        var (s, algot, _) = Match();
        Person own = Put(s, 0, "rafsbrigaden", 52, 22), low = Put(s, 0, "rafsbrigaden", 49, 22), foe = Put(s, 1, "rafsbrigaden", 53, 19), far = Put(s, 0, "rafsbrigaden", 50, 20 + Rules.LeavesRadius + 1);
        foreach (var p in new[] { own, foe, far }) p.Mood = 40;
        low.Mood = 6;
        Lose(s, algot);
        Assert.Equal((30, 1, 50, 40), (own.Mood, low.Mood, foe.Mood, far.Mood));
        Assert.Equal(PersonJob.ToHome, algot.Job);
    }
}
