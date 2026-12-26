namespace Hallonkriget.Sim.Tests.Release;

/// <summary>Journalfilmen som spelas när spelet startas (game/Ui/JournalFilm.cs). Den görs av tools/trailer.py kort --spelet.</summary>
public class JournalFilmTests
{
    private const int LargestMegabytes = 25;

    private static string Game => Path.Combine(ArchitectureTests.RepoRoot(), "game");

    [Fact]
    public void TheFilmIsThereAndIsSmall()
    {
        var film = new FileInfo(Path.Combine(Game, "film", "journalfilmen.ogv"));
        Assert.True(film.Exists, "Filmen saknas: python tools/trailer.py kort --spelet");
        Assert.InRange(film.Length, 1_000_000, LargestMegabytes * 1_000_000);
        var head = new byte[4];
        using var file = film.OpenRead();
        file.ReadExactly(head);
        Assert.Equal("OggS"u8.ToArray(), head);
    }

    /// <summary>Plattan och telefonen visar den inte, och ska inte behöva hämta den.</summary>
    [Fact]
    public void OnlyTheComputersCarryIt()
    {
        string platform = "";
        var without = new List<string>();
        var all = new List<string>();
        foreach (string line in File.ReadLines(Path.Combine(Game, "export_presets.cfg")))
        {
            if (line.StartsWith("platform=")) all.Add(platform = line.Split('"')[1]);
            if (line.StartsWith("exclude_filter=") && line.Contains("film/")) without.Add(platform);
        }
        Assert.Equal(4, all.Count);
        Assert.Equal(new[] { "Android" }, without);
    }
}
