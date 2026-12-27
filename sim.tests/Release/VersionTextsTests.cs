using Hallonkriget.Game.Ui;
using Hallonkriget.Sim.Replay;

namespace Hallonkriget.Sim.Tests.Release;

/// <summary>Det spelet säger när två versioner möts (game/Ui/VersionTexts.cs).</summary>
public class VersionTextsTests
{
    [Fact]
    public void TheLobbySaysWhoShouldUpdate()
    {
        Assert.Contains("Hämta den nya", VersionTexts.ForGuest("0.10.0", "0.9.0"));
        Assert.Contains("Värden behöver hämta", VersionTexts.ForGuest("0.8.0", "0.9.0"));
        Assert.Contains("(0.9.0)", VersionTexts.ForGuest("", "0.9.0"));
        Assert.Contains("båda två", VersionTexts.ForGuest("0.9.0", "0.9.0"));
        Assert.Contains("båda två", VersionTexts.ForHost("0.9.0", "0.9.0"));
        Assert.Equal("Någon med 0.10.0 försökte ansluta. Du har 0.9.0.", VersionTexts.ForHost("0.10.0", "0.9.0"));
        Assert.Equal("Någon med en annan version försökte ansluta.", VersionTexts.ForHost("", "0.9.0"));
    }

    private static string? Problem(string version, bool fits, int rules = Sim.Replay.Replay.RulesVersion, int format = Sim.Replay.Replay.FormatVersion) =>
        VersionTexts.SaveProblem(new ReplayHeader(format, rules, version), fits, "0.9.0");

    [Fact]
    public void ASavedGameOpensAsLongAsTheRulesAreTheSame()
    {
        Assert.Null(Problem("0.8.0", fits: true));
        Assert.Null(Problem("0.10.0", fits: true));
        Assert.Null(Problem("", fits: true));
    }

    [Fact]
    public void ASavedGameThatDoesNotOpenSaysWhy()
    {
        Assert.Equal("Sparad i version 0.8.0. Går inte att öppna i 0.9.0.", Problem("0.8.0", false, rules: 3));
        Assert.Equal("Sparad i en äldre version. Går inte att öppna i 0.9.0.", Problem("", false, rules: 3));
        Assert.Equal("Sparad i version 1.2.0. Hämta den för att öppna spelet.", Problem("1.2.0", false, rules: 900, format: 90));
        Assert.Equal("Sparad i en nyare version. Hämta den för att öppna spelet.", Problem("", false, rules: 900));
        Assert.StartsWith("Sparad med andra regler", Problem("0.9.0", false));
    }

    [Fact]
    public void OnlyANewerReleaseIsNews()
    {
        Assert.Equal("0.10.0", VersionTexts.NewerIn("""{"url":"x","tag_name":"v0.10.0","draft":false,"body":"Nytt"}""", "0.9.0"));
        Assert.Null(VersionTexts.NewerIn("""{"tag_name":"v0.9.0"}""", "0.9.0"));
        Assert.Null(VersionTexts.NewerIn("""{"tag_name":"v0.8.0"}""", "0.9.0"));
    }

    /// <summary>En platta frågar efter apk:n. En utgåva kan vara utan den, och då finns det inget att hämta dit.</summary>
    [Theory]
    [InlineData("""[{"name":"Hallonkriget-0.10.0-windows.zip"},{"name":"Hallonkriget-0.10.0-android.apk"}]""", "0.10.0")]
    [InlineData("""[{"name":"Hallonkriget-0.10.0-windows.zip"}]""", null)]
    [InlineData("""[]""", null)]
    [InlineData("""null""", null)]
    [InlineData("""[7,{"name":null},{}]""", null)]
    public void ATabletOnlyHearsOfAReleaseItCanInstall(string files, string? expected)
    {
        string answer = $$"""{"tag_name":"v0.10.0","assets":{{files}}}""";
        Assert.Equal(expected, VersionTexts.NewerIn(answer, "0.9.0", "-android.apk"));
        Assert.Equal("0.10.0", VersionTexts.NewerIn(answer, "0.9.0"));
    }

    [Fact]
    public void AnAnswerWithoutFilesIsNoNewsForATablet() => Assert.Null(VersionTexts.NewerIn("""{"tag_name":"v0.10.0"}""", "0.9.0", "-android.apk"));

    /// <summary>Ett hotells inloggningssida, ett fel från GitHub eller skräp: ingenting att visa, och ingen krasch.</summary>
    [Theory]
    [InlineData("")]
    [InlineData("<html>Logga in</html>")]
    [InlineData("""{"message":"Not Found","status":"404"}""")]
    [InlineData("""{"tag_name":7}""")]
    [InlineData("""{"tag_name":"provbygge"}""")]
    [InlineData("""["v9.0.0"]""")]
    [InlineData("""{"tag_name":null}""")]
    public void AStrangeAnswerIsNoNews(string answer) => Assert.Null(VersionTexts.NewerIn(answer, "0.9.0"));
}
