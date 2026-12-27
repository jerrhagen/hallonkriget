using Hallonkriget.Sim.Ai;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Events;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.Military;
using Hallonkriget.Sim.People;
using Hallonkriget.Sim.Places;

namespace Hallonkriget.Sim.Tests.Ai;

/// <summary>Datorns gubbe använder sina egenskaper och det han har i fickan när det lönar sig, i en match med platser.</summary>
public class ComputerTricksTests
{
    private const int Second = GameState.TicksPerSecond, Minute = 60 * Second;

    /// <summary>Datorn i väster, i det lägret, och en granne i öster som inte gör något. Den enda platsen är redan tagen, så att gubben står hemma.</summary>
    private static GameState Match(Faction faction, Difficulty level, bool places = true)
    {
        var map = new MapDef("prov", 120, 40, new[] { new TilePoint(8, 14), new TilePoint(98, 14) }, Array.Empty<TerrainArea>()) { Places = new[] { new MapPlace("jakttornet", new TilePoint(60, 34)) } };
        var players = new[] { new PlayerSetup(faction, true, map.Starts[0], level), new PlayerSetup(faction == Faction.Torpet ? Faction.Storgarden : Faction.Torpet, false, map.Starts[1]) };
        var s = GameState.NewMatch(new MatchSetup(5, 120, 40, players, TestData.Game, map) { Places = places ? PlaceRule.Places : PlaceRule.None });
        s.Computer(0)!.NextStep = 10_000;
        s.Tick(Array.Empty<Command>());
        if (places) s.Places[0].Flag = 0;
        while (s.TickCount < HeroLevel.For(level).From + 1) s.Tick(Array.Empty<Command>());
        return s;
    }

    private static Person Hero(GameState s) => s.People.Single(p => p.Owner == 0 && p.Unit >= 0 && s.Data.Units[p.Unit].Hero);

    private static List<GameEvent> Run(GameState s, int ticks, GameEventKind kind)
    {
        var heard = new List<GameEvent>();
        for (int i = 0; i < ticks; i++)
        {
            s.Tick(Array.Empty<Command>());
            heard.AddRange(s.Events.Where(e => e.Kind == kind && e.Player == 0));
        }
        return heard;
    }

    /// <summary>Räfsor omkring gubben, med det humöret i procent av fullt.</summary>
    private static void Rakes(GameState s, int count, int mood)
    {
        var unit = s.Data.Unit("rafsbrigaden");
        var g = s.NewGroupForTest(0, unit, Hero(s).Tile, 4, 4);
        for (int i = 0; i < count; i++) s.SpawnSoldierIn(g, unit);
        foreach (var p in s.People.Where(p => p.Group == g.Id)) p.Mood = s.MaxMood(p) * mood / 100;
    }

    // ---- Termosen ----

    [Theory]
    [InlineData(Difficulty.Easy, 6, false)]
    [InlineData(Difficulty.Easy, 12, true)]
    [InlineData(Difficulty.Normal, 4, false)]
    [InlineData(Difficulty.Normal, 8, true)]
    [InlineData(Difficulty.Hard, 5, true)]
    public void HolgerPoursCoffeeWhenTheMenAreTired(Difficulty level, int soldiers, bool pours)
    {
        var s = Match(Faction.Storgarden, level);
        Rakes(s, soldiers, 60);
        var used = Run(s, 9 * Second, GameEventKind.AbilityUsed);
        Assert.Equal(pours, used.Count > 0);
        if (pours) Assert.True(used[0].Count >= HeroLevel.For(level).Tired);
    }

    [Fact]
    public void TheThermosIsNotWastedOnThoseWhoAreFine()
    {
        var s = Match(Faction.Storgarden, Difficulty.Hard);
        Rakes(s, 10, 95);
        Assert.Empty(Run(s, 5 * Second, GameEventKind.AbilityUsed));
    }

    [Fact]
    public void WithoutPlacesHeUsesNothing()
    {
        var s = Match(Faction.Storgarden, Difficulty.Hard, places: false);
        Rakes(s, 10, 60);
        Assert.Empty(Run(s, 5 * Second, GameEventKind.AbilityUsed));
    }

    // ---- Den rökta abborren ----

    [Theory]
    [InlineData(Difficulty.Easy)]
    [InlineData(Difficulty.Normal)]
    [InlineData(Difficulty.Hard)]
    public void HeEatsThePerchInsteadOfGoingHome(Difficulty level)
    {
        var s = Match(Faction.Torpet, level);
        var hero = Hero(s);
        s.Players[0].Pocket = s.Data.Heroes.Pocket.Single(t => t.Kind == TrickKind.Eat).Index;
        // Hemma får han humöret tillbaka ändå, och ute behöver han inte äta förrän han är låg.
        int low = s.MaxMood(hero) * HeroLevel.For(level).HomePercent / 100 - 2;
        hero.Mood = low;
        Assert.Empty(Run(s, 9 * Second, GameEventKind.PocketUsed));
        Field.Put(s, hero, new TilePoint(40, 20));
        Assert.Empty(Run(s, 9 * Second, GameEventKind.PocketUsed));
        Field.Put(s, hero, new TilePoint(40, 20));
        hero.Mood = low;
        Assert.Single(Run(s, 9 * Second, GameEventKind.PocketUsed));
        Assert.False(s.Computer(0)!.Hero!.Resting);
        Assert.True(hero.Mood > low + 40);
        Assert.Equal(-1, s.Players[0].Pocket);
    }
}
