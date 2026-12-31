using System.Text.RegularExpressions;

namespace Hallonkriget.Sim.Tests.Release;

/// <summary>
/// Motorn kastar ett ljuds gamla volymer medan tråden som blandar ljudet kan vara mitt i att läsa dem, och lägger in nya bussar utan att
/// vänta på den. Då dör spelet, på en dator som har mycket att göra (docs/granskning/stabilitet.md). Det går inte att prova här, men väl att
/// spelet väntar i varje bildruta och att bussarna bara läggs till vid starten.
/// </summary>
public class MixerTests
{
    private static string Read(string file) => Regex.Replace(File.ReadAllText(file), "//.*", "");

    [Fact]
    public void EveryFrameWaitsForTheMixer()
    {
        string audio = Read(Path.Combine(ArchitectureTests.RepoRoot(), "game", "Audio", "GameAudio.cs"));
        // Först av allt: därefter finns det vägar som slutar i förtid.
        Assert.Matches(@"override void _Process\(double delta\)\s*\{\s*LetTheMixerPass\(\);", audio);
        Assert.Contains("ProcessMode = ProcessModeEnum.Always", audio);
    }

    [Fact]
    public void BusesAreOnlyAddedAtTheStart()
    {
        string game = Path.Combine(ArchitectureTests.RepoRoot(), "game");
        var calls = Directory.EnumerateFiles(game, "*.cs", SearchOption.AllDirectories)
            .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}.godot{Path.DirectorySeparatorChar}"))
            .SelectMany(f => Regex.Matches(Read(f), @"AudioServer\.(AddBus|RemoveBus|MoveBus|SetBusLayout|SetBusCount|BusCount\s*=[^=])\b").Select(m => $"{Path.GetFileName(f)}: {m.Value}"));
        Assert.Equal(new[] { "GameAudio.cs: AudioServer.AddBus" }, calls);
        string audio = Read(Path.Combine(game, "Audio", "GameAudio.cs"));
        Assert.Matches(@"AudioServer\.Lock\(\);\s*try\s*\{(\s*Add\w+\([^;]*\);)+", audio);
        Assert.Equal(2, Regex.Matches(audio, @"\bSetUpBuses\(\)").Count); // där den görs och där den kallas
    }
}
