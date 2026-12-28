using System.Text.Json;
using Hallonkriget.Game.Ui;
using Hallonkriget.Sim.Events;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.Tests.Campaign;

namespace Hallonkriget.Sim.Tests.Diary;

/// <summary>Berättarens rader om platserna och om det gubben får i fickan (game/Ui/NarratorLines.cs, berattaren.json).</summary>
public class PlaceNewsTests
{
    private static readonly NarratorLines Lines = NarratorLines.Parse(TestData.Read("berattaren.json"));

    /// <summary>Tre gårdar, där den första och den tredje är i lag, och Kvarndammen mitt emellan.</summary>
    private static GameState Match()
    {
        var map = new MapDef("prov", 120, 40, new[] { new TilePoint(5, 12), new TilePoint(105, 12), new TilePoint(5, 28) }, Array.Empty<TerrainArea>()) { Places = new[] { new MapPlace("kvarndammen", new TilePoint(60, 20)) } };
        var players = new List<PlayerSetup> { new(Faction.Torpet, false, map.Starts[0], Team: 1), new(Faction.Storgarden, false, map.Starts[1], Team: 2), new(Faction.Storgarden, false, map.Starts[2], Team: 1) };
        return GameState.NewMatch(new MatchSetup(5, 120, 40, players, TestData.Game, map) { Places = PlaceRule.Places });
    }

    /// <summary>Gubben går till dammen och hissar. Händelserna som kom då.</summary>
    private static List<GameEvent> Raise(GameState s, int player)
    {
        foreach (var hero in s.Players.Select(p => s.HeroOf(p.Id)!).ToList()) Field.Put(s, hero, hero.Owner == player ? s.Places[0].Tile : new TilePoint(10 + 40 * hero.Owner, 36));
        var heard = new List<GameEvent>();
        for (int i = 0; i < 22 * GameState.TicksPerSecond; i++)
        {
            s.Run(1);
            heard.AddRange(s.Events);
        }
        Assert.Equal((byte)player, s.Places[0].Flag);
        return heard;
    }

    private static string? Told(GameState s, List<GameEvent> heard, byte me, GameEventKind kind)
    {
        var news = NarratorLines.PlaceNews(s, heard.Single(e => e.Kind == kind), me);
        if (news is not { } n) return null;
        string line = Lines.Say(n.Key, 0, n.Fill);
        Assert.NotEqual("", line);
        Assert.DoesNotContain("{", line);
        return (n.Quiet ? "(loggen) " : "") + line;
    }

    [Fact]
    public void EveryoneHearsWhoseFlagItIs()
    {
        var s = Match();
        s.Run(1);
        var heard = Raise(s, 1);
        Assert.Contains("Holger har hissat gårdens vimpel vid Kvarndammen.", Told(s, heard, 1, GameEventKind.PlaceTaken));
        Assert.Equal("(loggen) Grannen har hissat sin vimpel vid Kvarndammen.", Told(s, heard, 0, GameEventKind.PlaceTaken));

        heard = Raise(s, 0);
        Assert.Contains("Algot har hissat vår i dess ställe.", Told(s, heard, 0, GameEventKind.PlaceTaken));
        Assert.StartsWith("Grannens vimpel hänger nu vid Kvarndammen.", Told(s, heard, 1, GameEventKind.PlaceTaken));
        // Lagkamraten säger inget om det vi tog, men hör när det går förlorat.
        Assert.Null(Told(s, heard, 2, GameEventKind.PlaceTaken));
        heard = Raise(s, 1);
        Assert.StartsWith("Grannens vimpel hänger nu vid Kvarndammen.", Told(s, heard, 2, GameEventKind.PlaceTaken));
    }

    [Fact]
    public void OnlyWeKnowWhatIsInOurPocket()
    {
        var s = Match();
        s.Run(1);
        Raise(s, 0);
        var heard = new List<GameEvent>();
        for (int i = s.TicksToPayment(s.Places[0]) + 2; i > 0; i--)
        {
            s.Run(1);
            heard.AddRange(s.Events);
        }
        Assert.StartsWith("En rökt abborre har överlämnats till Algot vid Kvarndammen.", Told(s, heard, 0, GameEventKind.PocketFilled));
        Assert.Null(Told(s, heard, 1, GameEventKind.PocketFilled));
    }

    /// <summary>Också det som är avstängt i datan har en rad, så att den finns när regeln är byggd.</summary>
    [Fact]
    public void EverythingInThePocketHasALine()
    {
        using var heroes = JsonDocument.Parse(TestData.Read("gubbarna.json"));
        foreach (var thing in heroes.RootElement.GetProperty("pocket").EnumerateArray()) Assert.NotEqual("", Lines.Say($"ficka_{thing.GetProperty("id").GetString()}", 0));
    }
}
