using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Map;

namespace Hallonkriget.Sim.Tests.Stability;

/// <summary>
/// Lagen och återkomsten kom med flerspelarläget, och vakterna gick över dem i felsökningen (docs/granskning/felsokning.md).
/// Här står det som föll: frågor om en spelare som inte finns, och ett kommando som gällde en gård det inte var tänkt för.
/// </summary>
public class TeamEdgeTests
{
    private static GameState Match(bool teams, bool computers = false) => GameState.NewMatch(new MatchSetup(5, 120, 30, new[]
    {
        new PlayerSetup(Faction.Torpet, false, new TilePoint(5, 12), Team: teams ? (byte)1 : (byte)0),
        new PlayerSetup(Faction.Storgarden, computers, new TilePoint(35, 12), Team: teams ? (byte)1 : (byte)0),
        new PlayerSetup(Faction.Torpet, computers, new TilePoint(65, 12), Team: teams ? (byte)2 : (byte)0),
        new PlayerSetup(Faction.Storgarden, computers, new TilePoint(95, 12), Team: teams ? (byte)2 : (byte)0),
    }, TestData.Game));

    /// <summary>
    /// Den som inte finns är ingens lagkamrat, har inte vunnit och har inga burkar. Med lag kastade frågorna för ett nummer
    /// utanför listan, och utan lag svarade de olika beroende på vilken av de två som inte fanns. LookingTests hittade det.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void NobodyIsOnTheSideOfSomeoneWhoIsNotThere(bool teams)
    {
        var s = Match(teams);
        foreach (var (a, b) in new[] { (9, 8), (0, 9), (9, 0), (1, 9), (9, 1), (-1, 0), (0, -1), (255, 1), (1, 255) })
        {
            Assert.True(s.AreEnemies(a, b), $"AreEnemies({a}, {b})");
            Assert.False(s.AreTeammates(a, b), $"AreTeammates({a}, {b})");
        }
        Assert.False(s.AreEnemies(9, 9));
        Assert.False(s.AreTeammates(9, 9));
        Assert.Equal(0, s.JarsMade(9));
        Assert.Equal(0, s.JarsMade(-1));
        typeof(GameState).GetProperty(nameof(GameState.Winner))!.SetValue(s, 0);
        Assert.True(s.HasWon(0));
        Assert.Equal(teams, s.HasWon(1));
        Assert.False(s.HasWon(2));
        Assert.False(s.HasWon(9));
        Assert.False(s.HasWon(-1));
        // De som finns svarar som förut.
        Assert.Equal(!teams, s.AreEnemies(0, 1));
        Assert.Equal(teams, s.AreTeammates(0, 1));
        Assert.True(s.AreEnemies(1, 2));
        Assert.False(s.AreEnemies(2, 2));
    }

    /// <summary>
    /// HumanReturns ger en människa gården tillbaka av datorn som tog över den. Kärnan frågade inte om det någonsin hade varit
    /// en människas gård: kommandot stängde av en datorspelare som hade varit dator från början, och gården stod sedan utan
    /// någon som skötte den. Nätet vägrar kommandot från en gäst, men kärnan ska inte lita på vem som skickar.
    /// </summary>
    [Fact]
    public void TheComputerThatAlwaysPlayedKeepsItsFarm()
    {
        var s = Match(teams: false, computers: true);
        s.Tick(new[] { new Command(s.TickCount, 0, CommandType.HumanReturns, 1) });
        Assert.True(s.Players[1].IsComputer);
        Assert.NotNull(s.Computer(1));

        // Den som var människa när matchen började får tillbaka sin gård, också flera gånger.
        for (int round = 0; round < 2; round++)
        {
            s.Tick(new[] { new Command(s.TickCount, 0, CommandType.ComputerTakeover, (int)Difficulty.Normal) });
            Assert.True(s.Players[0].IsComputer);
            s.Tick(new[] { new Command(s.TickCount, 2, CommandType.HumanReturns, 0) });
            Assert.False(s.Players[0].IsComputer);
            Assert.Null(s.Computer(0));
        }
    }

    /// <summary>
    /// I ett lag är snåret vårt när någon i laget håller det. Men höll vi det själva, och hade en lagkamrat med lägre nummer,
    /// sade bevakaren att lagkamraten höll det och att det inte var vårt: "vi själva" gällde bara när hållaren var en annan.
    /// </summary>
    [Fact]
    public void TheThicketWeHoldOurselvesIsOursAlsoInATeam()
    {
        var map = TestData.Map("hallonbacken");
        var players = map.Starts.Select((_, i) => new PlayerSetup(i % 2 == 0 ? Faction.Torpet : Faction.Storgarden, false, null, Difficulty.Normal, Team: (byte)(1 + i / 2))).ToArray();
        var s = GameState.NewMatch(MatchSetup.OnMap(3, map, TestData.Game, players));
        var thicket = map.Thicket!.Value;
        s.SpawnGroupForTest(1, TestData.Game.Unit("rafsbrigaden"), 3, new TilePoint((thicket.X0 + thicket.X1) / 2, (thicket.Y0 + thicket.Y1) / 2));
        Hallonkriget.Sim.Advice.ThicketWatch mine = new(1), mates = new(0), theirs = new(2);
        var said = new List<(int Watcher, Hallonkriget.Sim.Advice.ThicketReport Report)>();
        for (int i = 0; i < 300; i++)
        {
            foreach (var p in s.People) p.Mood = s.MaxMood(p);
            s.Tick(Array.Empty<Command>());
            if (s.TickCount % 10 != 0) continue;
            if (mine.Update(s) is { } a) said.Add((1, a));
            if (mates.Update(s) is { } b) said.Add((0, b));
            if (theirs.Update(s) is { } c) said.Add((2, c));
        }
        Assert.Equal(1, s.ThicketHolder);
        Assert.Equal(new[] { 0, 1, 2 }, said.Select(r => r.Watcher).Distinct().Order());
        Assert.All(said, r => Assert.Equal(r.Watcher != 2, r.Report.Ours));
        Assert.All(said.Where(r => r.Watcher != 2), r => Assert.Equal(r.Watcher, r.Report.Player));
    }
}
