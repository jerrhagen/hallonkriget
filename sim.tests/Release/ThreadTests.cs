using System.Text.RegularExpressions;

namespace Hallonkriget.Sim.Tests.Release;

/// <summary>
/// Det spelet gör på andra trådar får inte röra det som huvudtråden har, och huvudtråden får inte avsluta en bild som någon annan
/// är mitt i att lämna ifrån sig. Då dör spelet, en gång på tusentals matcher (docs/granskning/stabilitet.md). Det går inte att
/// prova här, men väl att allt sådant går genom de ställen som är gjorda för det, och som slumpklickens --skrap gör långsamma.
/// </summary>
public class ThreadTests
{
    [Fact]
    public void WorkOnOtherThreadsStartsInOnePlace() => OnlyIn(@"\bTask\.(Run|Factory)\b|\bnew Thread\b|\bThreadPool\.|\bWorkerThreadPool\.", "börja sitt arbete genom Background",
        "Background.cs",
        "HousePictures.cs",             // väntar bara på städaren
        "AutoSaves.cs",                 // en egen tråd som skriver byte till en fil. Klassen klarar sig utan Godot
        "SlowCleaner.cs", "Husprov.cs", "Arbetsprov.cs"); // prov

    /// <summary>Räknaren säger att bilden är ledig strax innan den är det. Bara de här vet vad som krävs mer.</summary>
    [Fact]
    public void OnlyTheKeepersAskWhoHasAPicture() => OnlyIn(@"\bGetReferenceCount\b", "låta HousePictures avgöra när en bild är ledig",
        "HousePictures.cs",
        "HouseArt.cs");                 // bilder som bara den själv har gjort och räknat med

    private static void OnlyIn(string pattern, string advice, params string[] allowed)
    {
        string game = Path.Combine(ArchitectureTests.RepoRoot(), "game");
        var wrong = new List<string>();
        foreach (string file in Directory.EnumerateFiles(game, "*.cs", SearchOption.AllDirectories))
        {
            if (file.Contains($"{Path.DirectorySeparatorChar}.godot{Path.DirectorySeparatorChar}") || allowed.Contains(Path.GetFileName(file))) continue;
            if (Regex.IsMatch(Regex.Replace(File.ReadAllText(file), "//.*", ""), pattern)) wrong.Add(Path.GetRelativePath(game, file));
        }
        Assert.True(wrong.Count == 0, $"De här ska {advice}: " + string.Join(", ", wrong));
    }
}
