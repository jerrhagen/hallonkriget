using System.Text.RegularExpressions;

namespace Hallonkriget.Sim.Tests.Release;

/// <summary>
/// En fil som släpps till skräpsamlaren och läses igen fäller Godot ("Handle is not initialized", och ibland en krasch).
/// Det går inte att prova här, men väl att bara de två som håller reda på filerna läser dem (game/View/Pictures.cs och
/// HousePictures.cs). De som bara ber om en läsning i förväg hämtar bilden genom Pictures och får också göra det.
/// </summary>
public class LoadingTests
{
    private static readonly string[] Keepers = { "Pictures.cs", "HousePictures.cs" }, Early = { "WarmStart.cs", "Dockrigg.cs" };

    [Fact]
    public void OnlyTheKeepersLoadFiles()
    {
        string game = Path.Combine(ArchitectureTests.RepoRoot(), "game");
        var wrong = new List<string>();
        foreach (string file in Directory.EnumerateFiles(game, "*.cs", SearchOption.AllDirectories))
        {
            string name = Path.GetFileName(file);
            if (file.Contains($"{Path.DirectorySeparatorChar}.godot{Path.DirectorySeparatorChar}") || Keepers.Contains(name)) continue;
            string code = Regex.Replace(File.ReadAllText(file), "//.*", "");
            if (Regex.IsMatch(code, @"\bGD\.Load\b|\bResourceLoader\.(Load\b|LoadThreadedGet\b)") || (code.Contains("LoadThreadedRequest") && !Early.Contains(name))) wrong.Add(Path.GetRelativePath(game, file));
        }
        Assert.True(wrong.Count == 0, "De här ska läsa sina filer genom Pictures eller HousePictures: " + string.Join(", ", wrong));
    }
}
