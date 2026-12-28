using Hallonkriget.Game.Ui;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Sim.Tests.Diary;

/// <summary>
/// Aron: "hade man kunnat tänka sig någon slags statistiksida ... som visar hur mycket arbetare inte kan arbeta pga brist på in eller fullt
/// på ut". Listan över husen som har stått still mest (game/Ui/Bottlenecks.cs) och orsaken (game/Ui/Idleness.cs).
/// </summary>
public class BottleneckTests
{
    private const int Minute = 60 * GameState.TicksPerSecond;

    private static Farm Empty()
    {
        var farm = new Farm(width: 60, height: 40, start: new TilePoint(5, 5));
        foreach (var b in farm.State.Buildings) for (int g = 0; g < farm.Data.Goods.Count; g++) while (b.TakeOutput(g)) { }
        return farm;
    }

    private static Building Staffed(Farm farm, string id, int x, int y)
    {
        var b = farm.PlaceDone(id, x, y);
        Assert.NotNull(farm.State.StaffAtOnce(b));
        return b;
    }

    /// <summary>Tiden går, och ingen blir hungrig.</summary>
    private static void Run(Farm farm, Bottlenecks watch, int ticks, Action? everyTick = null)
    {
        for (int i = 0; i < ticks; i++)
        {
            foreach (var p in farm.State.People) p.Mood = farm.State.MaxMood(p);
            everyTick?.Invoke();
            farm.Run(1);
            watch.Update(farm.State, 0);
        }
    }

    private static string[] Lines(Farm farm, Bottlenecks watch) => watch.Worst(farm.State, 0).Select(w => Bottlenecks.Text(farm.Data, w)).ToArray();

    [Fact]
    public void TheWorstComesFirstWithItsReason()
    {
        var (farm, watch) = (Empty(), new Bottlenecks());
        var smithy = farm.PlaceDone("smedjan", 14, 24);
        Run(farm, watch, 2 * Minute);
        var bakery = Staffed(farm, "bagarstugan", 20, 5);
        var saw = Staffed(farm, "sagboden", 30, 5);
        int planks = farm.G("brador");
        void Fill()
        {
            while (bakery.InputCount(farm.G("ved")) < 3 && bakery.PutInput(farm.G("ved"))) { }
            while (bakery.InputCount(farm.G("vatten")) < 3 && bakery.PutInput(farm.G("vatten"))) { }
            while (saw.OutputCount(planks) < Building.StockLimit) saw.AddByHand(planks);
        }
        Run(farm, watch, 3 * Minute, Fill);
        Assert.Equal(new[] { "Smedjan saknar smed", "Bagarstugan väntar på mjöl", "Sågboden har fullt med brädor" }, Lines(farm, watch));
        var worst = watch.Worst(farm.State, 0);
        Assert.Equal(smithy, worst[0].House);
        Assert.InRange(worst[0].Seconds, 5 * 60 - 1, 5 * 60 + 1);
        Assert.Equal("5 min", Bottlenecks.Minutes(worst[0].Seconds));
        // Mjölet kommer. Det som har varit står kvar en stund, men inte som om det vore nu.
        for (int i = 0; i < 4; i++) bakery.PutInput(farm.G("mjol"));
        Run(farm, watch, GameState.TicksPerSecond * 2, Fill);
        Assert.Contains("Bagarstugan väntade på mjöl", Lines(farm, watch));
    }

    [Fact]
    public void WhatHappenedMoreThanTenMinutesAgoIsForgotten()
    {
        var (farm, watch) = (Empty(), new Bottlenecks());
        var bakery = farm.PlaceDone("bagarstugan", 20, 5);
        Run(farm, watch, 2 * Minute);
        Assert.Single(watch.Worst(farm.State, 0));
        farm.State.StaffAtOnce(bakery);
        void Feed()
        {
            foreach (var g in new[] { "mjol", "vatten", "ved" }) while (bakery.InputCount(farm.G(g)) < 3 && bakery.PutInput(farm.G(g))) { }
            while (bakery.TakeOutput(farm.G("knackebrod"))) { }
        }
        Run(farm, watch, 8 * Minute, Feed);
        Assert.Single(watch.Worst(farm.State, 0));
        Run(farm, watch, 2 * Minute, Feed);
        Assert.Empty(watch.Worst(farm.State, 0));
    }

    /// <summary>Ett bygge, grannens hus, den som vilar hemma och det gården har nog av är inga flaskhalsar.</summary>
    [Fact]
    public void OnlyWhatThePlayerCanDoSomethingAboutCounts()
    {
        var (farm, watch) = (Empty(), new Bottlenecks());
        var s = farm.State;
        farm.Place("kvarnen", 30, 5);
        farm.PlaceDone("smedjan", 14, 24).TakenBy = 1;
        farm.PlaceDone("boden", 26, 14);
        farm.PlaceDone("kafferepet", 32, 14);
        farm.PlaceDone("lillstugan", 14, 14);
        var bakery = Staffed(farm, "bagarstugan", 20, 5);
        var baker = s.People.First(p => p.Id == bakery.WorkerId);
        baker.Mood = baker.MoodTimer = 1;
        farm.RunUntil(() => baker.Job == PersonJob.Resting, 600, "hemma");
        for (int i = 0; i < 90 * GameState.TicksPerSecond; i++)
        {
            baker.Timer = 100;
            farm.Run(1);
            watch.Update(s, 0);
        }
        Assert.False(bakery.HasWorker);
        Assert.Empty(watch.Worst(s, 0));
        // Grannen frågar efter sina, och får inga av våra.
        Assert.Empty(watch.Worst(s, 1));
    }

    [Fact]
    public void ALockedGoodIsSaidToBeLocked()
    {
        var (farm, watch) = (Empty(), new Bottlenecks());
        var shed = Staffed(farm, "vedboden", 20, 5);
        farm.Command(CommandType.BlockGood, shed.Id, farm.G("timmer"), 1);
        Run(farm, watch, 2 * Minute);
        Assert.Equal(new[] { "Vedboden har spärrat timmer" }, Lines(farm, watch));
    }

    /// <summary>En laddad match, eller ett hopp bakåt i en repris, börjar från tomt. Ett hopp framåt räknas inte som att husen stod still.</summary>
    [Fact]
    public void AJumpInTimeIsNotStandingStill()
    {
        var (farm, watch) = (Empty(), new Bottlenecks());
        farm.PlaceDone("bagarstugan", 20, 5);
        Run(farm, watch, 2 * Minute);
        for (int i = 0; i < 9 * Minute; i++) farm.Run(1);
        watch.Update(farm.State, 0);
        // En minut är kvar av de två, och sekunden just nu.
        Assert.InRange(watch.Worst(farm.State, 0).Single().Seconds, 59, 62);
        var early = Empty();
        early.PlaceDone("bagarstugan", 20, 5);
        early.Run(20);
        watch.Update(early.State, 0);
        Assert.Empty(watch.Worst(early.State, 0));
    }

    [Fact]
    public void AtMostFiveHousesAreListed()
    {
        var (farm, watch) = (Empty(), new Bottlenecks());
        for (int i = 0; i < 7; i++) farm.PlaceDone("bagarstugan", 6 + 7 * i, 20);
        Run(farm, watch, 2 * Minute);
        Assert.Equal(Bottlenecks.Most, watch.Worst(farm.State, 0).Count);
    }

    /// <summary>Varje orsak blir en hel mening om varje hus och varje vara, både nu och efteråt.</summary>
    [Fact]
    public void EveryReasonHasItsWords()
    {
        var farm = Empty();
        var bakery = farm.PlaceDone("bagarstugan", 20, 5);
        foreach (var kind in Enum.GetValues<IdleKind>().Where(k => new Idleness(k).IsStop))
            foreach (bool now in new[] { true, false })
                Assert.DoesNotContain("  ", Bottlenecks.Text(farm.Data, new Bottleneck(bakery, new Idleness(kind, farm.G("mjol")), 60, now)));
    }
}
