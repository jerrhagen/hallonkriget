using System.Text.Json;
using System.Text.RegularExpressions;
using Hallonkriget.Game.Ui;

namespace Hallonkriget.Sim.Tests.Handbook;

/// <summary>Texterna är skrivna för en mus. Den som spelar med fingrarna på en platta får dem omskrivna, och ingen får bli kvar.</summary>
public class FingerWordsTests
{
    private static readonly Regex ForAMouse = new(@"klick|skift\b|musknapp|\bmusen\b|mellanslag|tangent|\bF[1-9]\b|med höger\b|\btryck(er)? (?-i:[A-Z])\b", RegexOptions.IgnoreCase);

    [Theory]
    [InlineData("Klicka på mig och högerklicka på ett av grannens hus.", "Tryck på Skicka och sedan på ett av grannens hus.")]
    [InlineData("Klicka på figuren eller på porträttet och högerklicka på ett hus eller en ruta.", "Tryck på figuren, eller på Skicka vid porträttet, och sedan på ett hus eller en ruta.")]
    [InlineData("Klicka på Logen och beställ Krattkompaniet, ett klick för varje man.", "Tryck på Logen och beställ Krattkompaniet, ett tryck för varje man.")]
    [InlineData("Välj dem, högerklicka mitt i ringen.", "Välj dem, tryck mitt i ringen.")]
    [InlineData("Vill du ta grannens: dra en ruta runt hela armén och högerklicka på hans bod.", "Vill du ta grannens: håll kvar på marken, dra en ruta runt hela armén och tryck på hans bod.")]
    [InlineData("Klicka för att beställa. Skift ger fem.", "Tryck för att beställa. Håll kvar för att beställa fem.")]
    [InlineData("Gårdsboken (B)", "Gårdsboken")]
    [InlineData("Välj Skogshuggarkojan till vänster, under Bygg.", "Välj Skogshuggarkojan till vänster, under Bygg.")]
    [InlineData("Kylan gör knäna stela (och humöret).", "Kylan gör knäna stela (och humöret).")]
    public void ATextSaysWhatToDoWithAFinger(string mouse, string fingers) => Assert.Equal(fingers, FingerWords.Of(mouse));

    [Fact]
    public void NothingTheAdvisorSaysNeedsAMouse()
    {
        using var doc = JsonDocument.Parse(TestData.Read("radgivare.json"));
        Check(Strings(doc.RootElement));
    }

    [Fact]
    public void NothingInTheMissionsNeedsAMouse()
    {
        foreach (string file in Directory.GetFiles(Path.Combine(ArchitectureTests.RepoRoot(), "data", "campaign"), "*.json"))
        {
            using var doc = JsonDocument.Parse(File.ReadAllText(file));
            Check(Strings(doc.RootElement));
        }
    }

    /// <summary>Som i Gårdsboken, med talen ifyllda. Sidan om tangenterna byts mot den om greppen, och skärmens delar står bara i häftet.</summary>
    [Fact]
    public void NothingInTheBookNeedsAMouse()
    {
        var book = BookTests.Book;
        Check(book.Chapters.SelectMany(c => c.Lines.Append(c.Lead).Append(c.Title))
            .Concat(book.Steps.Concat(book.Advice).SelectMany(e => new[] { e.Title, e.Text }))
            .Concat(TestData.Game.Buildings.SelectMany(b => new[] { book.For(b).Text, book.For(b).Advice }))
            .Concat(TestData.Game.Units.SelectMany(u => new[] { book.For(u).Text, book.For(u).Strong, book.For(u).Weak }))
            .Concat(TestData.Game.Goods.Select(g => book.For(g))).Concat(TestData.Game.Professions.Select(p => book.For(p))));
        Check(book.Gestures.SelectMany(g => g.Lines).SelectMany(l => new[] { l.Key, l.Text }));
    }

    /// <summary>Raderna i gränssnittets kod. Den som har skrivit en egen rad för fingrarna (Tablet.Point) har redan svarat, och en
    /// inställning för musen får heta det.</summary>
    [Fact]
    public void NothingInTheInterfaceNeedsAMouse()
    {
        var lines = Directory.GetFiles(Path.Combine(ArchitectureTests.RepoRoot(), "game", "Ui"), "*.cs").Where(f => Path.GetFileName(f) != "FingerWords.cs")
            .SelectMany(File.ReadAllLines).Where(l => !l.TrimStart().StartsWith("//") && !l.Contains("Tablet.Point(") && !l.Contains("Tablet.Say(") && !l.Contains("BookTopic.") && !l.Contains("Tangenter och klick")
                && !l.Contains("\"Musen mot kanten\""));
        Check(lines.SelectMany(l => Regex.Matches(l, "\"([^\"]* [^\"]*)\"").Select(m => Regex.Replace(m.Groups[1].Value, @"\{[^}]*\}", ""))));
    }

    private static void Check(IEnumerable<string> texts)
    {
        var left = texts.Select(FingerWords.Of).Where(t => ForAMouse.IsMatch(t)).Distinct().ToList();
        Assert.True(left.Count == 0, "Går inte att göra med ett finger. Skriv om det i game/Ui/FingerWords.cs:\n" + string.Join("\n", left));
    }

    private static IEnumerable<string> Strings(JsonElement e) => e.ValueKind switch
    {
        JsonValueKind.String => new[] { e.GetString()! },
        JsonValueKind.Array => e.EnumerateArray().SelectMany(Strings),
        JsonValueKind.Object => e.EnumerateObject().Where(p => !p.Name.StartsWith('_')).SelectMany(p => Strings(p.Value)),
        _ => Array.Empty<string>(),
    };
}
