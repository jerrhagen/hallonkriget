using System;
using System.IO;
using System.Linq;
using Hallonkriget.Game.Ui;
using Hallonkriget.Sim.Data;
using SimReplay = Hallonkriget.Sim.Replay.Replay;
using Xunit;

namespace Hallonkriget.Sim.Tests.Release;

/// <summary>Nionde speltestet: Fortsätt i huvudmenyn erbjöd ett uppdrag som redan var vunnet (game/Ui/WonMatches.cs).</summary>
public sealed class WonMatchesTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("hallon_").FullName;
    private static readonly DateTime Noon = new(2026, 12, 27, 12, 0, 0, DateTimeKind.Local);

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private static SimReplay Mission(string id) => SimReplay.For(MatchSetup.ForMission(TestData.Game.Campaign.Find(id)!, TestData.Game));

    private static SimReplay Match(ulong seed, Difficulty difficulty = Difficulty.Normal)
    {
        var players = new[] { new PlayerSetup(Faction.Torpet, IsComputer: false), new PlayerSetup(Faction.Storgarden, IsComputer: true, null, difficulty) };
        return SimReplay.For(MatchSetup.OnMap(seed, TestData.Map("grannarna"), TestData.Game, players));
    }

    [Fact]
    public void The_save_from_before_the_victory_is_over_and_one_from_after_it_is_not()
    {
        var mission = Mission("flaskkavalleriet");
        Assert.False(WonMatches.Includes(_folder, mission, Noon));
        WonMatches.Note(_folder, mission, Noon.AddMinutes(20));
        Assert.True(WonMatches.Includes(_folder, Mission("flaskkavalleriet"), Noon));
        // Samma uppdrag en gång till, och ute igen mitt i.
        Assert.False(WonMatches.Includes(_folder, Mission("flaskkavalleriet"), Noon.AddMinutes(30)));
    }

    [Fact]
    public void Only_that_match_is_won()
    {
        WonMatches.Note(_folder, Match(7), Noon);
        Assert.True(WonMatches.Includes(_folder, Match(7), Noon.AddMinutes(-1)));
        Assert.False(WonMatches.Includes(_folder, Match(8), Noon.AddMinutes(-1)));
        Assert.False(WonMatches.Includes(_folder, Match(7, Difficulty.Hard), Noon.AddMinutes(-1)));
        Assert.False(WonMatches.Includes(_folder, Mission("midsommar"), Noon.AddMinutes(-1)));
    }

    [Fact]
    public void The_list_does_not_grow_and_a_broken_one_hides_nothing()
    {
        string path = Path.Combine(_folder, WonMatches.FileName);
        File.WriteAllText(path, "trasig\nockså\ttrasig\n\t\t\n");
        Assert.False(WonMatches.Includes(_folder, Match(1), Noon));
        for (int i = 1; i <= WonMatches.Kept + 5; i++) WonMatches.Note(_folder, Match((ulong)i), Noon.AddMinutes(i));
        WonMatches.Note(_folder, Match(50), Noon.AddDays(1));
        Assert.Equal(WonMatches.Kept, File.ReadAllLines(path).Length);
        Assert.False(WonMatches.Includes(_folder, Match(1), Noon));
        Assert.True(WonMatches.Includes(_folder, Match(50), Noon.AddHours(12)));
        Assert.Equal(new[] { WonMatches.FileName }, Directory.GetFiles(_folder).Select(f => Path.GetFileName(f)!));
    }
}
