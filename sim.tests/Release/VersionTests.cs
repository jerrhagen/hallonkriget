using System.Text.RegularExpressions;
using Hallonkriget.Sim.Replay;

namespace Hallonkriget.Sim.Tests.Release;

/// <summary>Versionen står på ett ställe, och ändringslistan följer med den.</summary>
public class VersionTests
{
    private static string Read(params string[] path) => File.ReadAllText(Path.Combine(path.Prepend(ArchitectureTests.RepoRoot()).ToArray()));

    [Fact]
    public void TheProgramHasTheVersionInTheGodotProject()
    {
        var match = Regex.Match(Read("game", "project.godot"), "^config/version=\"(\\d+\\.\\d+\\.\\d+)\"\\r?$", RegexOptions.Multiline);
        Assert.True(match.Success, "config/version i game/project.godot ska vara tre tal, som 0.9.0");
        Assert.Equal(match.Groups[1].Value, GameVersion.Current);
    }

    /// <summary>Utgåvan på GitHub får sin text härifrån (tools/utgava.py), så den som höjer versionen skriver också vad som är nytt.</summary>
    [Fact]
    public void TheNewestChangesAreForThisVersion()
    {
        var headings = Regex.Matches(Read("CHANGELOG.md"), "^## (.+?)\\r?$", RegexOptions.Multiline).Select(m => m.Groups[1].Value).ToList();
        Assert.Equal(GameVersion.Current, headings[0]);
        Assert.All(headings, h => Assert.Equal(h, GameVersion.Clean(h)));
        for (int i = 1; i < headings.Count; i++) Assert.True(GameVersion.IsNewer(headings[i - 1], headings[i]), $"{headings[i - 1]} ska stå före {headings[i]}");
    }

    [Theory]
    [InlineData("0.10.0", "0.9.0", true)]
    [InlineData("v1.0.0", "0.9.9", true)]
    [InlineData("0.9.0", "0.9.0", false)]
    [InlineData("0.8.9", "0.9.0", false)]
    [InlineData("1.0", "0.9.0", false)]
    [InlineData("", "0.9.0", false)]
    [InlineData("prov", "0.9.0", false)]
    public void NewerIsCountedNumberByNumber(string version, string than, bool newer) => Assert.Equal(newer, GameVersion.IsNewer(version, than));

    [Theory]
    [InlineData("v0.9.0", "0.9.0")]
    [InlineData("0.9.0.1", null)]
    [InlineData(" 0.9.0", null)]
    [InlineData("0.-9.0", null)]
    [InlineData("[url=x]1.0.0[/url]", null)]
    [InlineData("99999999999.0.0", null)]
    public void OnlyAVersionIsShown(string text, string? shown) => Assert.Equal(shown, GameVersion.Clean(text));
}
