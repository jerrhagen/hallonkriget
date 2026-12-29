using System;
using System.Linq;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.People;
using Xunit;

namespace Hallonkriget.Sim.Tests.Ai;

/// <summary>Datorspelaren på grannarna: byggordningen, Lillstugan, logen och anfallet.</summary>
public class ComputerTests
{
    private static GameState Match(ulong seed, Difficulty difficulty = Difficulty.Normal)
    {
        var setup = MatchSetup.OnMap(seed, TestData.Map("grannarna"), TestData.Game,
            new PlayerSetup(Faction.Torpet, true, null, difficulty), new PlayerSetup(Faction.Storgarden, true, null, difficulty));
        return GameState.NewMatch(setup);
    }

    private static void RunMinutes(GameState state, int minutes)
    {
        var none = Array.Empty<Command>();
        for (int t = 0; t < minutes * 60 * GameState.TicksPerSecond && state.Winner < 0; t++) state.Tick(none);
    }

    private static bool Has(GameState s, byte player, string building) =>
        s.Buildings.Any(b => b.Owner == player && b.Def.Id == building && b.Stage == BuildingStage.Done);

    /// <summary>
    /// På en stor gård är vägarna långa, och pysslingen bär en vara i taget: där får Torpet fler bärare. Utan dem räckte inte bärarna när
    /// kriget blev långt (F7a). En gård som är mindre får inga extra, för då avgör de också den första striden.
    /// </summary>
    [Fact]
    public void ABigFarmGetsMoreCarriers()
    {
        var big = TestData.Game.Computer!.BigFarm;
        Assert.Equal(0, big.MoreCarriers(Faction.Torpet, 20));
        Assert.Equal(0, big.MoreCarriers(Faction.Torpet, big.Houses));
        Assert.Equal(1, big.MoreCarriers(Faction.Torpet, big.Houses + 1));
        Assert.Equal(big.Torpet, big.MoreCarriers(Faction.Torpet, big.Houses + 50));
        Assert.True(big.Torpet > big.Storgarden);
    }

    [Fact]
    public void TheComputerBuildsTheBreadEconomyAndTrainsATrader()
    {
        var s = Match(1);
        RunMinutes(s, 30);
        foreach (byte p in new byte[] { 0, 1 })
        {
            foreach (var id in new[] { "kafferepet", "lillstugan", "lanthandeln", "bagarstugan", "fiskeboden" })
                Assert.True(Has(s, p, id), $"spelare {p} saknar {id}");
            Assert.Contains(s.People, q => q.Owner == p && q.Profession == "handlare");
            Assert.True(s.Players[p].Eaten.Sum() > 10, $"spelare {p} har bara ätit {s.Players[p].Eaten.Sum()} gånger");
        }
    }

    [Fact]
    public void TwoComputersPlayTheSameMatchTwice()
    {
        var a = Match(7);
        var b = Match(7);
        RunMinutes(a, 20);
        RunMinutes(b, 20);
        Assert.Equal(a.Hash(), b.Hash());
    }

    /// <summary>
    /// Den som får vara i fred av spelaren tar inget hus före minut 75. Till snåret går den när sylten är klar, och har ingen stoppat
    /// den där är matchen slut innan dess.
    /// </summary>
    [Fact]
    public void AnEasyComputerDoesNotAttackFirstBeforeMinuteSeventyFive()
    {
        var s = GameState.NewMatch(MatchSetup.OnMap(3, TestData.Map("grannarna"), TestData.Game,
            new PlayerSetup(Faction.Torpet, false), new PlayerSetup(Faction.Storgarden, true, null, Difficulty.Easy)));
        RunMinutes(s, 75);
        Assert.True(s.Winner < 0 || s.WonAtThicket);
        Assert.Equal(0, s.Players[1].BuildingsTaken);
    }

    /// <summary>Stabilitetsgranskningen: lätt mot lätt tog aldrig slut. Nu gör den det.</summary>
    [Fact]
    public void TwoEasyComputersFinishTheMatch()
    {
        var s = Match(3, Difficulty.Easy);
        RunMinutes(s, 200);
        Assert.True(s.Winner >= 0, "matchen tar aldrig slut");
    }

    /// <summary>
    /// Sjätte speltestet (Grannarna, lätt, snabbstart, frö 903): grannen hade tio burkar från minut 28, gick aldrig till snåret och kom
    /// med hela armén minut 78. Nu väntar en lätt dator en stund, ställer dit några få och kan vinna där.
    /// </summary>
    [Fact]
    public void AnEasyComputerWithItsJamGoesToTheThicketInTheEnd()
    {
        var setup = MatchSetup.OnMap(903, TestData.Map("grannarna"), TestData.Game,
            new PlayerSetup(Faction.Torpet, false), new PlayerSetup(Faction.Storgarden, true, null, Difficulty.Easy)) with { Start = MatchStart.Quick };
        var s = GameState.NewMatch(setup);
        int wait = TestData.Game.Computer!.Easy.GuardWait;
        while (s.JarsMade(1) < TestData.Game.Thicket!.Jars && s.TickCount < 60 * 600) s.Tick(Array.Empty<Command>());
        int jam = s.TickCount;
        while (s.TickCount < jam + wait)
        {
            s.Tick(Array.Empty<Command>());
            Assert.NotEqual(1, s.ThicketHolder);
        }
        while (s.ThicketHolder != 1 && s.TickCount < jam + wait + 5 * 600) s.Tick(Array.Empty<Command>());
        Assert.Equal(1, s.ThicketHolder);
        RunMinutes(s, 3);
        Assert.InRange(s.People.Count(p => p.Owner == 1 && p.Role == PersonRole.Soldier && s.IsAtThicket(p.Tile)), 1, 5);
    }

    // ---- Vad gården gör: samma regel för alla hus med flera recept ----

    /// <summary>En datorgård utan byggordning kvar, där testet ställer ut husen.</summary>
    private static (GameState State, Building Store) Workshop(Faction faction)
    {
        var s = GameState.NewMatch(new MatchSetup(5, 60, 40, new[]
        {
            new PlayerSetup(faction, true, new TilePoint(5, 5), Difficulty.Normal),
            new PlayerSetup(faction == Faction.Torpet ? Faction.Storgarden : Faction.Torpet, false),
        }, TestData.Game));
        s.Computer(0)!.NextStep = 10_000;
        return (s, Done(s, "boden", 5, 14));
    }

    private static Building Done(GameState s, string id, int x, int y)
    {
        var b = s.PlaceForTest(0, s.Data.Building(id), new TilePoint(x, y));
        b.CompleteAtOnce(Array.Empty<Hallonkriget.Sim.Data.GoodAmount>());
        return b;
    }

    private static string Makes(GameState s, Building b) => s.Data.Goods[b.Def.Recipes[b.SelectedRecipe].Out[0].Good].Id;

    private static void Give(GameState s, Building store, string good, int count)
    {
        for (int i = 0; i < count; i++) Assert.True(store.PutInput(s.Data.GoodIndex(good)));
    }

    private static void RunSeconds(GameState s, int seconds)
    {
        for (int t = 0; t < seconds * GameState.TicksPerSecond; t++) s.Tick(Array.Empty<Command>());
    }

    [Fact]
    public void TheSmithMakesIronFirstAndThenWhatIsMissing()
    {
        var (s, store) = Workshop(Faction.Storgarden);
        var smith = Done(s, "smedjan", 12, 14);
        Give(s, store, "skrot", 5);
        Give(s, store, "ved", 5);
        RunSeconds(s, 10);
        Assert.Equal("jarn", Makes(s, smith));

        Give(s, store, "jarn", 5);
        Give(s, store, "brador", 5);
        RunSeconds(s, 10);
        Assert.Equal("hogaffel", Makes(s, smith));

        Give(s, store, "hogaffel", 4);
        RunSeconds(s, 10);
        Assert.Equal("kastrullock", Makes(s, smith));
    }

    [Fact]
    public void OnlyTheFarmThatCanUseItMakesIt()
    {
        foreach (var (faction, animal) in new[] { (Faction.Torpet, "gris"), (Faction.Storgarden, "sugga") })
        {
            var (s, store) = Workshop(faction);
            var sty = Done(s, "grisstian", 12, 14);
            Give(s, store, "potatis", 5);
            Give(s, store, "ho", 5);
            RunSeconds(s, 10);
            // Suggan behövs bara i Storgårdens loge.
            Assert.Equal(animal, Makes(s, sty));
        }
    }

    [Fact]
    public void AHouseThatHasMadeEnoughStopsTakingMaterial()
    {
        var (s, store) = Workshop(Faction.Torpet);
        var mill = Done(s, "kvarnen", 12, 14);
        int grain = s.Data.GoodIndex("sad");
        RunSeconds(s, 10);
        Assert.False(mill.IsBlocked(grain));
        Give(s, store, "mjol", 20);
        RunSeconds(s, 10);
        Assert.True(mill.IsBlocked(grain));
        for (int i = 0; i < 10; i++) store.TakeOutput(s.Data.GoodIndex("mjol"));
        RunSeconds(s, 10);
        Assert.False(mill.IsBlocked(grain));
    }

    /// <summary>
    /// Som i Knights and Merchants går bärarna på vägen. Datorns stignät ska därför hänga ihop hela vägen hem, och bärarna
    /// ska vara på stig, grus eller landsväg nio tiondelar av tiden de går (81 procent innan de fick en vilja att hålla sig där).
    /// </summary>
    [Fact]
    public void CarriersKeepToThePaths()
    {
        long walked = 0, onWay = 0;
        int houses = 0, whole = 0;
        var path = new List<TilePoint>();
        for (ulong seed = 5; seed <= 7; seed++)
        {
            var s = Match(seed);
            for (int second = 0; second < 40 * 60; second++)
            {
                RunSeconds(s, 1);
                foreach (var p in s.People.Where(p => p.Role == PersonRole.Carrier && p.IsMoving))
                {
                    walked++;
                    if (s.Map.IsWay(p.Tile)) onWay++;
                }
            }
            var finder = new Pathfinder(s.Map);
            foreach (var home in s.Buildings.Where(b => !b.Def.Buildable))
                foreach (var b in s.Buildings.Where(b => b.Owner == home.Owner && b != home && b.Stage == BuildingStage.Done && s.Map.CanLayPath(b.Entrance)))
                {
                    houses++;
                    if (finder.FindPath(b.Entrance, home.Entrance, MoveClass.Foot, path, offPath: 200) && path.All(s.Map.IsWay)) whole++;
                }
        }
        Assert.True(onWay * 10 >= walked * 9, $"bärarna går på väg {100 * onWay / walked} procent av tiden");
        Assert.True(whole * 10 >= houses * 9, $"{whole} av {houses} hus har hel stig hem");
    }

    // ---- Försvaret efteråt, och vem som anfalls ----

    [Fact]
    public void TheComputerTakesItsBarnBackWhenTheEnemyHasLeft()
    {
        var (s, _) = Workshop(Faction.Torpet);
        var barn = Done(s, "logen", 20, 14);
        barn.Plunder(1);
        RunSeconds(s, 120);
        Assert.False(barn.IsTaken, "gubben eller en soldat ska ha stått vid logen tills den är gårdens igen");
    }

    /// <summary>Med fyra gårdar anfalls den närmaste grannen, inte en loge längre bort, och hos grannen logen före förråden.</summary>
    [Fact]
    public void TheNearestNeighbourIsAttackedFirst()
    {
        var map = TestData.Map("hallonbacken");
        var s = GameState.NewMatch(MatchSetup.OnMap(4, map, TestData.Game, map.Starts
            .Select((_, i) => new PlayerSetup(i % 2 == 0 ? Faction.Torpet : Faction.Storgarden, true, null, Difficulty.Normal)).ToArray()));
        var homes = s.Buildings.Where(b => !b.Def.Buildable).ToList();
        Assert.Equal(4, homes.Count);
        for (byte p = 0; p < 4; p++)
        {
            var others = homes.Where(h => h.Owner != p).OrderBy(h => GameState.Distance(homes[p].Entrance, h.Entrance)).ToList();
            Assert.Equal(others[0].Owner, s.EnemyBuildingToTake(p, homes[p])!.Owner);

            var far = s.FindSpot(others[^1].Owner, s.Data.Building("logen"), others[^1])!.Value;
            var barn = s.PlaceForTest(others[^1].Owner, s.Data.Building("logen"), far);
            barn.CompleteAtOnce(Array.Empty<Hallonkriget.Sim.Data.GoodAmount>());
            Assert.Equal(others[0].Owner, s.EnemyBuildingToTake(p, homes[p])!.Owner);
            barn.Plunder(others[0].Owner);
        }
        var next = homes[1];
        var spot = s.FindSpot(1, s.Data.Building("logen"), next)!.Value;
        s.PlaceForTest(1, s.Data.Building("logen"), spot).CompleteAtOnce(Array.Empty<Hallonkriget.Sim.Data.GoodAmount>());
        var attacker = homes.Where(h => h.Owner != 1).OrderBy(h => GameState.Distance(next.Entrance, h.Entrance)).First();
        if (s.EnemyBuildingToTake(attacker.Owner, attacker) is { Owner: 1 } target) Assert.True(target.Def.Barracks);
    }
}
