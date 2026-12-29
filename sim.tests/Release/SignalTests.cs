using System.Text.RegularExpressions;

namespace Hallonkriget.Sim.Tests.Release;

/// <summary>
/// När en sida avlöser en annan finns båda en kort stund. Kopplar de in samma statiska metod till samma signal får den nya nej
/// ("is already connected"), och när den gamla går tar den kopplingen med sig. Så var det i huvudmenyn. En egen metod i var och
/// en räcker, för då är det två olika kopplingar.
/// </summary>
public class SignalTests
{
    [Fact]
    public void NobodyConnectsAStaticMethod()
    {
        string game = Path.Combine(ArchitectureTests.RepoRoot(), "game");
        var wrong = new List<string>();
        foreach (string file in Directory.EnumerateFiles(game, "*.cs", SearchOption.AllDirectories))
        {
            if (file.Contains($"{Path.DirectorySeparatorChar}.godot{Path.DirectorySeparatorChar}")) continue;
            foreach (Match m in Regex.Matches(Regex.Replace(File.ReadAllText(file), "//.*", ""), @"\.\w+ \+= [A-Z]\w*(\.[A-Z]\w*)+;"))
                wrong.Add($"{Path.GetRelativePath(game, file)}: {m.Value}");
        }
        Assert.True(wrong.Count == 0, "De här ska koppla in en egen metod: " + string.Join(", ", wrong));
    }
}
