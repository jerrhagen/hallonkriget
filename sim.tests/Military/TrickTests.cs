using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Events;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Sim.Tests.Military;

/// <summary>Algots och Holgers egenskaper (sim/Military/GameState.Tricks.cs): när de går att använda, vad de kostar och vad de gör.</summary>
public class TrickTests
{
    private const int Second = GameState.TicksPerSecond;
    private static readonly Command[] None = Array.Empty<Command>();
    private static readonly int Thermos = TestData.Game.Heroes.Abilities.Single(a => a.Id == "termosen").Index;

    /// <summary>Holger är nummer 1. Han står ute på fältet med fyra räfsor omkring sig.</summary>
    private static (GameState State, Person Holger, Person[] Rakes) OnTheField()
    {
        var s = GameState.NewMatch(new MatchSetup(5, 80, 40, new[] { new PlayerSetup(Faction.Torpet, false, new TilePoint(5, 12)), new PlayerSetup(Faction.Storgarden, false, new TilePoint(65, 12)) }, TestData.Game));
        s.Tick(None);
        var holger = s.HeroOf(1)!;
        Field.Put(s, holger, new TilePoint(40, 30));
        var rakes = Enumerable.Range(0, 4).Select(i => s.SpawnSoldier(1, s.Data.Unit("rafsbrigaden"), new TilePoint(39 + i, 32))).ToArray();
        return (s, holger, rakes);
    }

    private static void Use(GameState s, int player, int ability) => s.Tick(new[] { new Command(s.TickCount, (byte)player, CommandType.UseAbility, ability) });

    private static void Run(GameState s, int ticks)
    {
        for (int i = 0; i < ticks; i++) s.Tick(None);
    }

    [Fact]
    public void TheThermosCheersThoseAroundHolger()
    {
        var (s, _, rakes) = OnTheField();
        var far = s.SpawnSoldier(1, s.Data.Unit("rafsbrigaden"), new TilePoint(50, 32));
        foreach (var p in rakes.Append(far)) p.Mood = 40;
        Assert.Equal(TrickAnswer.Ready, s.CanUseAbility(1, Thermos));
        Use(s, 1, Thermos);
        Assert.All(rakes, p => Assert.InRange(p.Mood, 59, 60));
        Assert.InRange(far.Mood, 39, 40);
        var used = Assert.Single(s.Events, e => e.Kind == GameEventKind.AbilityUsed);
        Assert.Equal(((byte)1, Thermos), (used.Player, used.Trick));
        Assert.InRange(used.Count, 4, 5);
        Assert.Equal(TrickAnswer.Empty, s.CanUseAbility(1, Thermos));
    }

    [Fact]
    public void TheThermosIsFilledAtHomeWithCoffeeFromTheStore()
    {
        var (s, holger, rakes) = OnTheField();
        int coffee = s.Data.GoodIndex("kaffe");
        var home = s.Buildings.First(b => b.Owner == 1);
        while (home.TakeOutput(coffee)) { }
        rakes[0].Mood = 40;
        Use(s, 1, Thermos);
        Run(s, 2 * Second);
        Assert.Equal(TrickAnswer.Empty, s.CanUseAbility(1, Thermos));

        // Hemma, men utan kaffe. Tre rutor framför dörren, där han står när matchen börjar.
        Field.Put(s, holger, new TilePoint(home.Entrance.X, home.Entrance.Y + 3));
        for (int i = 0; i < 3; i++) home.PutOnTop(coffee);
        Run(s, 2 * Second);
        Assert.Equal(TrickAnswer.Empty, s.CanUseAbility(1, Thermos));
        home.PutOnTop(coffee);
        Run(s, 2 * Second);
        Assert.Equal((TrickAnswer.Ready, 0), (s.CanUseAbility(1, Thermos), home.OutputCount(coffee)));
    }

    [Fact]
    public void NothingIsWastedWhenItHelpsNobody()
    {
        var (s, holger, rakes) = OnTheField();
        foreach (var p in rakes.Append(holger)) p.Mood = s.MaxMood(p);
        Use(s, 1, Thermos);
        Assert.DoesNotContain(s.Events, e => e.Kind == GameEventKind.AbilityUsed);
        Assert.Equal(TrickAnswer.NobodyNear, s.CanUseAbility(1, Thermos));
        rakes[0].Mood = 40;
        Assert.Equal(TrickAnswer.Ready, s.CanUseAbility(1, Thermos));
    }

    [Fact]
    public void OnlyTheRightHeroOutInTheFieldCanUseIt()
    {
        var (s, holger, rakes) = OnTheField();
        rakes[0].Mood = 40;
        Assert.Equal(TrickAnswer.None, s.CanUseAbility(0, Thermos));
        foreach (int wrong in new[] { -1, 99, int.MinValue, int.MaxValue }) Assert.Equal(TrickAnswer.None, s.CanUseAbility(1, wrong));
        (holger.Job, holger.Timer) = (PersonJob.Resting, 100);
        Run(s, 1);
        Assert.Equal(TrickAnswer.HeroAway, s.CanUseAbility(1, Thermos));
        rakes[0].Mood = 40;
        Use(s, 1, Thermos);
        Assert.InRange(rakes[0].Mood, 39, 40);
    }

    /// <summary>Det som inte är byggt än finns inte i spelet, men talen läses och kontrolleras.</summary>
    [Fact]
    public void WhatIsOffIsReadButNotInTheGame()
    {
        var all = GameData.FromFiles(TestData.Read, everything: true).Heroes;
        Assert.Equal(new[] { "skolklockan", "vedslungan", "visselpipan", "termosen" }, all.Abilities.Select(a => a.Id));
        Assert.Equal(new[] { Faction.Torpet, Faction.Torpet, Faction.Storgarden, Faction.Storgarden }, all.Abilities.Select(a => a.Faction!.Value));
        Assert.Equal(new[] { "rokt_abborre", "smallare", "dragspelet" }, all.Pocket.Select(a => a.Id));
        Assert.All(TestData.Game.Heroes.Abilities, a => Assert.Contains(all.Abilities, b => b.Id == a.Id && b.Kind == a.Kind));
    }
}
