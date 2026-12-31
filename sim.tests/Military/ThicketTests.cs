using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.Military;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Sim.Tests.Military;

/// <summary>Hallonsnåret, det andra sättet att vinna en vanlig match (data/snaret.json, GameState.Thicket.cs).</summary>
public class ThicketTests
{
    private const int Minute = 600;
    private static readonly TilePoint Here = new(44, 19), There = new(51, 19), Outside = new(30, 19);
    private static int Hold => TestData.Game.Thicket!.HoldTicks;
    private static int Jars => TestData.Game.Thicket!.Jars;
    private static int First => TestData.Game.Thicket!.JarsToStart;
    private static int Jam => TestData.Game.GoodIndex("sylt");

    private static GameState Match(VictoryRule victory = VictoryRule.ThicketOrStores, bool computer = false, ulong seed = 3) =>
        GameState.NewMatch(MatchSetup.OnMap(seed, TestData.Map("grannarna"), TestData.NoGuard, (Faction.Torpet, false), (Faction.Storgarden, computer)) with { Victory = victory });

    private static void Run(GameState s, int ticks)
    {
        for (int i = 0; i < ticks && s.Winner < 0; i++) s.Tick(Array.Empty<Command>());
    }

    /// <summary>En ensam soldat som står kvar där hen ställs.</summary>
    private static Person Put(GameState s, byte owner, string unit, TilePoint at)
    {
        var g = s.SpawnGroupForTest(owner, TestData.Game.Unit(unit), 1, at);
        return s.People.First(p => p.Id == g.Members[0]);
    }

    /// <summary>Någon som står där och inte blir hungrig medan testet pågår.</summary>
    private static void RunFed(GameState s, int ticks)
    {
        for (int i = 0; i < ticks && s.Winner < 0; i++)
        {
            foreach (var p in s.People) if (p.Role == PersonRole.Soldier) p.Mood = s.MaxMood(p);
            s.Tick(Array.Empty<Command>());
        }
    }

    [Fact]
    public void TheClockGoesWhileOnlyOneFarmHasAManThere()
    {
        var s = Match();
        Run(s, 100);
        Assert.Equal(GameMap.NoOwner, s.ThicketHolder);
        s.Players[0].Produced[Jam] = First;
        Put(s, 0, "rafsbrigaden", Here);
        Run(s, 100);
        Assert.Equal(0, s.ThicketHolder);
        Assert.Equal(100, s.Players[0].ThicketTicks);
        Assert.Equal(0, s.Players[1].ThicketTicks);
        Assert.Equal(Hold - 100, s.ThicketTicksLeft(0));

        // En räfsa från andra sidan, för långt bort för att slåss: då räknas ingen.
        var other = Put(s, 1, "rafsbrigaden", new TilePoint(55, 25));
        Run(s, 20);
        Assert.Equal(GameMap.NoOwner, s.ThicketHolder);
        int before = s.Players[0].ThicketTicks;
        Assert.InRange(before, 100, 110);
        Assert.True(other.Mood > 0);
    }

    /// <summary>Som med husen: djuren står i vägen, men det krävs en människa för att hålla något. Kaffedrängen är inte där
    /// för att slåss, och gubben finns från början och blir aldrig hungrig: han får stå där, men det räknas inte.</summary>
    [Theory, InlineData("gasskvadronen"), InlineData("kaffedrangen"), InlineData("gubben")]
    public void BirdsCoffeeHandsAndTheOldManDoNotHoldIt(string unit)
    {
        var s = Match();
        Put(s, 0, unit, Here);
        Run(s, 100);
        Assert.Equal(GameMap.NoOwner, s.ThicketHolder);
        Assert.Equal(0, s.Players[0].ThicketTicks);
    }

    [Fact]
    public void BirdsStandInTheWay()
    {
        var s = Match();
        Put(s, 0, "rafsbrigaden", new TilePoint(41, 13));
        Put(s, 1, "gasskvadronen", new TilePoint(55, 26));
        Run(s, 20);
        Assert.Equal(GameMap.NoOwner, s.ThicketHolder);
    }

    /// <summary>Det går att ta tillbaka: medan grannen håller snåret går den egna klockan bakåt, men aldrig under noll.</summary>
    [Fact]
    public void TheNeighbourWindsTheClockBack()
    {
        var s = Match();
        s.Players[0].ThicketTicks = 300;
        s.Players[1].Produced[Jam] = First;
        Put(s, 1, "rafsbrigaden", There);
        Run(s, 100);
        Assert.Equal(300 - 100 * TestData.Game.Thicket!.UnwindPercent / 100, s.Players[0].ThicketTicks);
        Assert.Equal(100, s.Players[1].ThicketTicks);
        Run(s, 600);
        Assert.Equal(0, s.Players[0].ThicketTicks);
    }

    /// <summary>
    /// Snåret hålls för syltens skull: den som inte har kokat sin första burk får ingen tid, men vrider tillbaka grannens som förut
    /// och bestämmer vem som plockar. Utan det gick grannens klocka i sjutton minuter innan den hade kokat något.
    /// </summary>
    [Fact]
    public void TheClockWaitsForTheFirstJar()
    {
        var s = Match();
        s.Players[1].ThicketTicks = 300;
        Put(s, 0, "rafsbrigaden", Here);
        Run(s, 100);
        Assert.Equal(0, s.ThicketHolder);
        Assert.False(s.HasStartedJam(0));
        Assert.Equal(0, s.Players[0].ThicketTicks);
        Assert.True(s.Players[1].ThicketTicks < 300);
        Assert.False(s.MayPickInThicket(1));
        s.Players[0].Produced[Jam] = First;
        Run(s, 100);
        Assert.True(s.HasStartedJam(0));
        Assert.Equal(100, s.Players[0].ThicketTicks);
    }

    /// <summary>Står ingen där står klockan still.</summary>
    [Fact]
    public void AnEmptyThicketKeepsTheTime()
    {
        var s = Match();
        s.Players[0].ThicketTicks = 300;
        Put(s, 0, "rafsbrigaden", Outside);
        Run(s, 100);
        Assert.Equal(300, s.Players[0].ThicketTicks);
    }

    [Fact]
    public void ItTakesBothTheTimeAndTheJam()
    {
        var s = Match();
        Put(s, 0, "rafsbrigaden", Here);
        s.Players[0].Produced[Jam] = Jars - 1;
        RunFed(s, Hold + 100);
        Assert.Equal(Hold, s.Players[0].ThicketTicks);
        Assert.Equal(-1, s.Winner);
        s.Players[0].Produced[Jam] = Jars;
        Run(s, 10);
        Assert.Equal(0, s.Winner);
        Assert.True(s.WonAtThicket);
        // Grannen har alla sina förråd kvar och är inte utslagen.
        Assert.False(s.Players[1].Defeated);
    }

    /// <summary>Den som har tiden och sylten måste stå där när det avgörs.</summary>
    [Fact]
    public void NobodyWinsFromAFar()
    {
        var s = Match();
        s.Players[0].ThicketTicks = Hold;
        s.Players[0].Produced[Jam] = Jars;
        Run(s, 100);
        Assert.Equal(-1, s.Winner);
    }

    [Fact]
    public void OnlyTheStoresCountWhenTheHostSaysSo()
    {
        var s = Match(VictoryRule.StoresOnly);
        Assert.False(s.HasThicketVictory);
        Put(s, 0, "rafsbrigaden", Here);
        s.Players[0].Produced[Jam] = Jars;
        Run(s, 200);
        Assert.Equal(0, s.Players[0].ThicketTicks);
        Assert.True(s.MayPickInThicket(1));
    }

    [Fact]
    public void TheStoresStillDecideAMatch()
    {
        var s = Match();
        Assert.True(s.HasThicketVictory);
        var home = s.Buildings.First(b => b.Owner == 1);
        foreach (var p in s.People.Where(p => p.Owner == 1 && p.Role == PersonRole.Soldier).ToList()) p.Mood = 1;
        for (int i = 0; i < 8; i++) Put(s, 0, "rafsbrigaden", new TilePoint(home.Entrance.X - 4 + i, home.Entrance.Y + 1));
        Run(s, Minute + s.TicksToTake(home));
        Assert.Equal(0, s.Winner);
        Assert.False(s.WonAtThicket);
    }

    /// <summary>Kampanjen har sina egna mål. Uppdrag 7 handlar om samma sak men på sitt eget sätt.</summary>
    [Fact]
    public void AMissionIsNotAffected()
    {
        foreach (var mission in TestData.Game.Campaign.Missions)
        {
            var s = GameState.NewMatch(MatchSetup.ForMission(mission, TestData.Game));
            Assert.False(s.HasThicketVictory);
            Assert.True(s.MayPickInThicket(0));
        }
    }

    /// <summary>Den som håller snåret bestämmer vem som plockar.</summary>
    [Fact]
    public void TheHolderKeepsTheOtherPickersOut()
    {
        int Picked(bool guarded)
        {
            var s = Match();
            var hut = s.PlaceForTest(0, TestData.Game.Building("barplockarstugan"), new TilePoint(41, 24));
            hut.CompleteAtOnce(Array.Empty<Hallonkriget.Sim.Data.GoodAmount>());
            hut.SelectRecipe(0);
            // Så långt från stugan att de inte slår den som går ut.
            if (guarded) Put(s, 1, "rafsbrigaden", new TilePoint(54, 13));
            Run(s, 10);
            s.StaffAtOnce(hut);
            Run(s, 3 * Minute);
            return s.Players[0].Produced[TestData.Game.GoodIndex("hallon")];
        }
        Assert.True(Picked(false) >= 4);
        Assert.Equal(0, Picked(true));
    }

    [Fact]
    public void TheChoiceIsPartOfTheReplay()
    {
        foreach (var victory in new[] { VictoryRule.ThicketOrStores, VictoryRule.StoresOnly })
        {
            var setup = MatchSetup.OnMap(9, TestData.Map("grannarna"), TestData.Game, (Faction.Torpet, true), (Faction.Storgarden, true)) with { Victory = victory };
            var replay = Sim.Replay.Replay.For(setup);
            var state = GameState.NewMatch(setup);
            for (int i = 0; i < 300; i++)
            {
                replay.Record(state.TickCount, Array.Empty<Command>());
                state.Tick(Array.Empty<Command>());
                replay.AfterTick(state);
            }
            var loaded = Sim.Replay.Replay.FromBytes(replay.ToBytes());
            Assert.Equal(victory, loaded.Victory);
            Assert.Equal(setup.Map!.Thicket, loaded.Map.Thicket);
            Assert.Equal(state.Hash(), loaded.Play(TestData.Game).Hash());
        }
    }

    // ---- Kartorna ----

    public static readonly TheoryData<string> Maps = new() { "grannarna", "slatten", "myrbacken", "skogstjarnen", "hallonbacken" };

    /// <summary>
    /// Ett snår per karta, mitt emellan: platsen är sin egen spegelbild och ungefär lika lång väg bort för alla. Med fyra gårdar
    /// är det vägen som räknas och inte kartans mitt: dörrarna sitter mitt under husen, så de två i söder hade sex till nio
    /// sekunder längre från mitten på Hallonbacken, och den ena vann var sjunde match i stället för var fjärde.
    /// </summary>
    [Theory, MemberData(nameof(Maps))]
    public void EveryMapHasOneThicketHalfway(string id)
    {
        var def = TestData.Map(id);
        var a = def.Thicket ?? throw new Exception($"{id} har inget snår");
        if (def.Starts.Length == 2) Assert.Equal(def.Width - 1, a.X0 + a.X1);
        var s = GameState.NewMatch(MatchSetup.OnMap(1, def, TestData.Game, def.Starts.Select((_, i) => ((Faction)(i % 2), false)).ToArray()));
        var berries = s.Map.AllTiles().Where(p => s.Map.TerrainAt(p) == Terrain.RaspberryThicket).ToList();
        Assert.All(berries, p => Assert.True(s.IsAtThicket(p), $"{p} ligger utanför snåret"));
        Assert.True(berries.Count >= 20, $"{berries.Count} rutor hallon");

        var paths = new Pathfinder(s.Map);
        var ways = new List<int>();
        for (int i = 0; i < def.Starts.Length; i++)
        {
            var door = s.Buildings.First(b => b.Owner == i).Entrance;
            // Den närmaste gångbara rutan i mitten av platsen.
            var middle = new TilePoint((a.X0 + a.X1 + (2 * door.X > def.Width ? 1 : 0)) / 2, (a.Y0 + a.Y1 + (2 * door.Y > def.Height ? 1 : 0)) / 2);
            var goal = s.Map.AllTiles().Where(p => s.Map.IsWalkable(p, MoveClass.Foot)).MinBy(p => GameState.Distance(p, middle));
            Assert.True(paths.FindPath(door, goal, MoveClass.Foot, new List<TilePoint>()));
            ways.Add(paths.LastCost);
        }
        Assert.True(ways.Min() * 100 >= ways.Max() * 85, $"vägen till snåret: {string.Join(", ", ways)}");
    }

    // ---- Datorn ----

    /// <summary>
    /// Datorn kokar sylt, håller vakt vid snåret och har resten av armén till annat. Räknat över tre matcher: en som är slut minut 44
    /// (frö 11) säger annars mer om anfallet än om snåret (F7a).
    /// </summary>
    [Fact]
    public void TheComputerPlaysForTheThicket()
    {
        const int matches = 3;
        int[] held = new int[2], jam = new int[2];
        for (ulong seed = 11; seed < 11 + matches; seed++)
        {
            var s = GameState.NewMatch(MatchSetup.OnMap(seed, TestData.Map("grannarna"), TestData.NoGuard, (Faction.Torpet, true), (Faction.Storgarden, true)));
            while (s.TickCount < 60 * Minute && s.Winner < 0)
            {
                s.Tick(Array.Empty<Command>());
                if (s.TickCount % 10 == 0 && s.ThicketHolder != GameMap.NoOwner) held[s.ThicketHolder]++;
            }
            for (int p = 0; p < 2; p++) jam[p] += s.Players[p].Produced[Jam];
        }
        Assert.All(held, h => Assert.True(h > 60 * matches, $"höll snåret i {string.Join(" och ", held)} sekunder"));
        Assert.All(jam, n => Assert.True(n >= 4 * matches, $"kokade {string.Join(" och ", jam)} burkar"));
    }

    /// <summary>
    /// Den som skyndar sig till snåret innan grannen har någon armé vinner inte utan att grannen hinner svara: datorn bygger
    /// logen genast och kommer dit, om inte annat gubben själv.
    /// </summary>
    [Theory, InlineData(12), InlineData(22)]
    public void TheComputerAnswersAnEarlyGuard(int minute)
    {
        var s = Match(computer: true);
        Run(s, minute * Minute);
        for (int i = 0; i < 3; i++) Put(s, 0, "rafsbrigaden", new TilePoint(43 + i, 19));
        s.Players[0].Produced[Jam] = Jars;
        int until = s.TickCount + Hold + Minute;
        bool answered = false;
        while (s.TickCount < until && s.Winner < 0)
        {
            RunFed(s, 10);
            answered |= s.People.Any(p => p.Owner == 1 && p.Role == PersonRole.Soldier && s.IsAtThicket(p.Tile));
        }
        Assert.True(answered, $"ingen kom på {Hold / Minute} minuter");
        Assert.Contains(s.Buildings, b => b.Owner == 1 && b.Def.Barracks);
    }

    /// <summary>Datorns vakt möter den som redan står där i anfallsordning. Gick den in i marsch fick den som stod still alla första slagen (F7a).</summary>
    [Fact]
    public void TheComputersGuardArrivesReadyToFight()
    {
        var s = Match(computer: true);
        var foe = s.SpawnGroupForTest(0, TestData.Game.Unit("rafsbrigaden"), 3, new TilePoint(48, 19));
        var home = s.Buildings.First(b => b.Owner == 1).Entrance;
        s.SpawnGroupForTest(1, TestData.Game.Unit("rafsbrigaden"), 8, new TilePoint(home.X, home.Y + 4));
        bool Near(Group a, Group b, int tiles) => a.Members.Any(m => b.Members.Any(n => Chebyshev(s.People.First(p => p.Id == m).Tile, s.People.First(p => p.Id == n).Tile) <= tiles));
        static int Chebyshev(TilePoint a, TilePoint b) => Math.Max(Math.Abs(a.X - b.X), Math.Abs(a.Y - b.Y));
        IEnumerable<Group> Guards() => s.Computer(1)!.Guard.Select(id => s.Groups[id]).Where(g => !g.IsEmpty);
        for (int i = 0; i < 6 * Minute && !Guards().Any(g => Near(g, foe, 3)); i++) RunFed(s, 1);
        var arriving = Guards().First(g => Near(g, foe, 3));
        Assert.Equal((GroupOrder.AttackGroup, foe.Id), (arriving.Order, arriving.Target));
    }

    /// <summary>
    /// Har grannens klocka gått långt skickar svår också dem som är för få. Normal lämnar aldrig gården tom för snårets skull: den
    /// som följde rådgivaren mötte annars allt grannen hade just när det såg ut att gå vägen, och vann fem matcher av hundra.
    /// </summary>
    [Theory, InlineData(Difficulty.Normal, false), InlineData(Difficulty.Hard, true)]
    public void OnlyHardSendsThoseWhoAreTooFew(Difficulty level, bool goes)
    {
        var s = GameState.NewMatch(MatchSetup.OnMap(3, TestData.Map("grannarna"), TestData.NoGuard, new PlayerSetup(Faction.Torpet, false), new PlayerSetup(Faction.Storgarden, true, null, level)));
        s.Computer(1)!.StoodReady = true;
        var theirs = s.Buildings.First(b => b.Owner == 1).Entrance;
        s.SpawnGroupForTest(0, TestData.Game.Unit("rafsbrigaden"), 6, Here);
        s.SpawnGroupForTest(1, TestData.Game.Unit("rafsbrigaden"), 4, new TilePoint(theirs.X, theirs.Y + 4));
        s.Players[0].Produced[Jam] = First;
        s.Players[0].ThicketTicks = Hold * 65 / 100;
        bool went = false;
        for (int i = 0; i < 60; i++)
        {
            RunFed(s, 10);
            went |= s.Computer(1)!.Guard.Count > 0;
        }
        Assert.Equal(goes, went);
    }

    /// <summary>
    /// Sjunde speltestet (Skogstjärnen, normal): arton man i ringen i nio minuter utan att någon kom, och sedan hela armén den sista
    /// halvminuten. När halva klockan har gått kommer nu en handfull, fast de är för få, och de flesta stannar hemma.
    /// </summary>
    [Fact]
    public void AHandfulDisturbsTheClockHalfway()
    {
        var s = GameState.NewMatch(MatchSetup.OnMap(3, TestData.Map("grannarna"), TestData.NoGuard, new PlayerSetup(Faction.Torpet, false), new PlayerSetup(Faction.Storgarden, true, null, Difficulty.Normal)));
        s.Computer(1)!.StoodReady = true;
        var theirs = s.Buildings.First(b => b.Owner == 1).Entrance;
        s.SpawnGroupForTest(0, TestData.Game.Unit("rafsbrigaden"), 15, Here);
        s.SpawnGroupForTest(1, TestData.Game.Unit("rafsbrigaden"), 12, new TilePoint(theirs.X, theirs.Y + 4));
        s.Players[0].Produced[Jam] = First;
        var plan = TestData.Game.Computer!.Normal;
        int Sent() => s.Computer(1)!.Guard.Sum(id => s.Groups[id].Members.Count);

        s.Players[0].ThicketTicks = Hold * (plan.DisturbPercent - 5) / 100;
        RunFed(s, 100);
        Assert.Equal(0, Sent());

        s.Players[0].ThicketTicks = Hold * plan.DisturbPercent / 100;
        int most = 0;
        bool met = false;
        for (int i = 0; i < 3 * Minute && !met; i++)
        {
            RunFed(s, 1);
            most = Math.Max(most, Sent());
            met = s.People.Any(p => p.Owner == 1 && p.Role == PersonRole.Soldier && s.IsAtThicket(p.Tile));
        }
        Assert.True(met, "ingen kom till snåret");
        Assert.InRange(most, 3, 6);
        Assert.True(s.Players[0].ThicketTicks < Hold * 9 / 10);
    }

    /// <summary>De som störde är borta. Då går inte en handfull till: resten är hemma tills grannen nästan har vunnit.</summary>
    [Fact]
    public void TheHandfulIsNotSentOneAfterTheOther()
    {
        var s = GameState.NewMatch(MatchSetup.OnMap(3, TestData.Map("grannarna"), TestData.NoGuard, new PlayerSetup(Faction.Torpet, false), new PlayerSetup(Faction.Storgarden, true, null, Difficulty.Normal)));
        var ai = s.Computer(1)!;
        ai.StoodReady = true;
        var theirs = s.Buildings.First(b => b.Owner == 1).Entrance;
        s.SpawnGroupForTest(0, TestData.Game.Unit("rafsbrigaden"), 15, Here);
        s.SpawnGroupForTest(1, TestData.Game.Unit("rafsbrigaden"), 12, new TilePoint(theirs.X, theirs.Y + 4));
        s.Players[0].Produced[Jam] = First;
        s.Players[0].ThicketTicks = Hold * TestData.Game.Computer!.Normal.DisturbPercent / 100;
        for (int i = 0; i < Minute && ai.Guard.Count == 0; i++) RunFed(s, 1);
        Assert.NotEmpty(ai.Guard);
        foreach (int id in ai.Guard) foreach (int m in s.Groups[id].Members.ToList()) s.People.First(p => p.Id == m).Mood = 0;
        for (int i = 0; i < 200; i++) s.Tick(Array.Empty<Command>());
        Assert.DoesNotContain(ai.Guard, id => !s.Groups[id].IsEmpty);
    }

    /// <summary>
    /// En på tre: mot en vakt på åtta går ingen för att störa. Två datorer som störde varandras små vakter avgjorde bara tre matcher av
    /// tio vid snåret, mot nära fyra förut.
    /// </summary>
    [Fact]
    public void ASmallGuardIsLeftInPeace()
    {
        var s = GameState.NewMatch(MatchSetup.OnMap(3, TestData.Map("grannarna"), TestData.NoGuard, new PlayerSetup(Faction.Torpet, false), new PlayerSetup(Faction.Storgarden, true, null, Difficulty.Normal)));
        var ai = s.Computer(1)!;
        ai.StoodReady = true;
        var theirs = s.Buildings.First(b => b.Owner == 1).Entrance;
        s.SpawnGroupForTest(0, TestData.Game.Unit("rafsbrigaden"), 8, Here);
        s.SpawnGroupForTest(1, TestData.Game.Unit("rafsbrigaden"), 8, new TilePoint(theirs.X, theirs.Y + 4));
        s.Players[0].Produced[Jam] = First;
        s.Players[0].ThicketTicks = Hold * TestData.Game.Computer!.Normal.DisturbPercent / 100;
        RunFed(s, 100);
        Assert.Empty(ai.Guard);
    }

    // ---- Lag ----

    /// <summary>Två mot två på hallonbacken: 0 och 1 är ett lag, 2 och 3 det andra.</summary>
    private static GameState TwoAgainstTwo() => GameState.NewMatch(MatchSetup.OnMap(3, TestData.Map("hallonbacken"), TestData.Game,
        Enumerable.Range(0, 4).Select(i => new PlayerSetup(i % 2 == 0 ? Faction.Torpet : Faction.Storgarden, false, Team: (byte)(1 + i / 2))).ToArray()));

    private static TilePoint InTheThicket(GameState s, int dx)
    {
        var a = s.Thicket!.Value;
        return new TilePoint((a.X0 + a.X1) / 2 + dx, (a.Y0 + a.Y1) / 2);
    }

    [Fact]
    public void ATeamHoldsItTogether()
    {
        var s = TwoAgainstTwo();
        s.Players[0].Produced[Jam] = First;
        // Lagkamrater stör inte varandra, och bådas klockor går, också om bara den ena har kokat. Den första av dem står som hållare.
        Put(s, 1, "rafsbrigaden", InTheThicket(s, -2));
        Run(s, 100);
        Assert.Equal(1, s.ThicketHolder);
        Put(s, 0, "rafsbrigaden", InTheThicket(s, 2));
        Run(s, 100);
        Assert.Equal(0, s.ThicketHolder);
        Assert.Equal(new[] { 200, 200, 0, 0 }, s.Players.Select(p => p.ThicketTicks));
        Assert.True(s.MayPickInThicket(0) && s.MayPickInThicket(1));
        Assert.False(s.MayPickInThicket(2) || s.MayPickInThicket(3));

        // En fiende gör att ingen håller det.
        Put(s, 3, "gasskvadronen", InTheThicket(s, 0));
        Run(s, 10);
        Assert.Equal(GameMap.NoOwner, s.ThicketHolder);
    }

    [Fact]
    public void ATeamWinsThereTogetherWithTheJamOfBoth()
    {
        var s = TwoAgainstTwo();
        Put(s, 1, "rafsbrigaden", InTheThicket(s, 0));
        s.Players[0].Produced[Jam] = Jars - 3;
        s.Players[1].Produced[Jam] = 2;
        s.Players[2].Produced[Jam] = 50;
        s.Players[0].ThicketTicks = s.Players[1].ThicketTicks = Hold - 20;
        RunFed(s, 100);
        Assert.Equal(Jars - 1, s.JarsMade(0));
        Assert.Equal(-1, s.Winner);
        s.Players[1].Produced[Jam] = 3;
        RunFed(s, 20);
        Assert.True(s.WonAtThicket);
        Assert.Equal(new[] { true, true, false, false }, s.Players.Select(p => s.HasWon(p.Id)));
    }
}
