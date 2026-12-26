using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace Hallonkriget.Game.Ui;

/// <summary>
/// Texterna säger "klicka", "högerklicka" och "skift", för de är skrivna för en mus. Här skrivs en text om till det som gäller med
/// fingrarna, när den visas. Den som skriver en ny rad skriver den alltså för datorn, som förut, och behöver inte tänka på plattan:
/// det mesta är ett ord som byts. En mening som säger något annat med fingrar (två grepp, skift, tangenterna) står i Sentences.
///
/// Klarar sig utan Godot. FingerWordsTests läser rådgivarens rader och handboken och säger till om en ny mening inte går att skriva om.
/// Den som visar en text frågar Tablet.Words, som låter bli på en dator.
/// </summary>
public static class FingerWords
{
    /// <summary>Hela meningar, eller början på en, där greppet är ett annat. Går före orden.</summary>
    private static readonly (Regex Mouse, string Fingers)[] Sentences =
    {
        // Rådgivaren
        (Rule(@"Klicka på huset och sedan på låset\."), "Tryck på huset och sedan på varan, så går den att släppa."),
        (Rule(@"Välj (dem sedan|gruppen|den) med vänster musknapp och (?:peka ut platsen|ge order) med höger\."), "Välj $1 med ett tryck, och tryck där de ska stå."),
        (Rule(@"Dra en ruta runt dem med vänster musknapp och peka ut platsen med höger\."), "Håll kvar på marken och dra en ruta runt dem, och tryck där de ska stå."),
        (Rule(@"klicka två gånger på (\w+), så är den spärrad"), "tryck på $1 och sedan på Spärra, så är den spärrad"),
        (Rule(@"Tvåan på tangentbordet får tiden att gå fortare, mellanslag får den att stanna\."), "Med knapparna överst går tiden fortare, eller stannar."),
        (Rule(@"\bdra en ruta runt"), "håll kvar på marken, dra en ruta runt"),
        (Rule(@"\bDra en ruta runt"), "Håll kvar på marken, dra en ruta runt"),
        // Handboken
        (Rule(@"Håller du skift blir det fem\."), "Håll kvar på bilden, så går det att beställa fem."),
        (Rule(@"Drar du ut en ruta väljer du"), "Håller du kvar på marken och drar ut en ruta väljer du"),
        (Rule(@"Högerklicka och dra för att"), "Håll kvar på marken och dra för att"),
        (Rule(@"Klicka på låset om det ska serveras här också\."), "Tryck på kaffet och sedan på Släpp in om det ska serveras här också."),
        (Rule(@"Öppna byggfliken med F1\."), "Öppna byggfliken."),
        (Rule(@"Tryck Q och dra"), "Välj Stig i byggfliken och dra"),
        (Rule(@"Tryck G och dra"), "Välj Grus i byggfliken och dra"),
        (Rule(@"Tryck Q igen när du är klar\."), "Tryck på bocken när du är klar."),
        (Rule(@", som öppnas med tangenten B"), ", som öppnas med boken överst"),
        // Gränssnittet
        (Rule(@"Skift ger fem\."), "Håll kvar för att beställa fem."),
        (Rule(@"Skift tar fem\."), "Håll kvar för att ta bort fem."),
        (Rule(@"Peka på (.+) och tryck B, så slås sidan upp\."), "Håll kvar på $1 i panelen och tryck på Mer i boken."),
        (Rule(@"förklaringarna när man pekar"), "förklaringarna när man trycker"),
        // En tangent inom parentes efter namnet
        (Rule(@" \((?:B|Q|G|E|H|[1-4]|F[1-9]|Esc|Enter|mellanslag)\)$"), ""),
    };

    /// <summary>Orden, i ordning.</summary>
    private static readonly (Regex Mouse, string Fingers)[] Words =
    {
        // "Klicka på mig och högerklicka på hans hus" är två tryck efter varandra.
        (Rule(@"\b([Kk])licka på ([^.:]+?) och högerklicka på\b"), "$1licka på $2 och sedan på"),
        (Rule(@"\bHögerklick"), "Klick"),
        (Rule(@"\bhögerklick"), "klick"),
        (Rule(@"\bKlickar\b"), "Trycker"),
        (Rule(@"\bklickar\b"), "trycker"),
        (Rule(@"\bKlicka\b"), "Tryck"),
        (Rule(@"\bklicka\b"), "tryck"),
        (Rule(@"\bKlick\b"), "Tryck"),
        (Rule(@"\bklick\b"), "tryck"),
    };

    private static Regex Rule(string pattern) => new(pattern, RegexOptions.CultureInvariant);

    private static readonly Dictionary<string, string> Known = new();

    /// <summary>Samma text för den som spelar med fingrarna.</summary>
    public static string Of(string text)
    {
        if (Known.TryGetValue(text, out string? known)) return known;
        string said = text;
        foreach (var (mouse, fingers) in Sentences) said = mouse.Replace(said, fingers);
        foreach (var (mouse, fingers) in Words) said = mouse.Replace(said, fingers);
        // Rutan med förklaringar byggs om två gånger i sekunden, och de flesta raderna är desamma.
        if (Known.Count > 500) Known.Clear();
        return Known[text] = said;
    }

    /// <summary>Greppen, i stället för handbokens sida om tangenter.</summary>
    public static readonly (string Title, (string Key, string Text)[] Lines)[] Gestures =
    {
        ("Kartan", new[]
        {
            ("Dra", "Flyttar kartan"),
            ("Nyp med två", "Närmare eller längre bort"),
            ("Tryck", "Väljer ett hus, en person eller en grupp"),
            ("Minikartan", "Ett tryck tittar dit, och på gården kommer man hem"),
        }),
        ("Armén", new[]
        {
            ("Tryck", "Med en grupp vald: gå dit, anfall gruppen eller ta huset"),
            ("Håll kvar och dra", "Med en grupp vald: går dit och ställer sig åt det hållet. Utan någon vald: en ruta runt flera grupper"),
            ("Rutan att kryssa i", "I arméfliken: lägger till en grupp"),
            ("Knapparna vid tummen", "Anfall, Storma och Halt. Krysset släpper gruppen"),
        }),
        ("Bygget", new[]
        {
            ("Ett hus", "Tryck dit det ska stå eller dra det dit. Bocken ställer ut det"),
            ("En stig", "Dra med ett finger. Då flyttar två fingrar kartan"),
            ("Ångra", "Tar tillbaka det sista man drog"),
        }),
        ("Panelen", new[]
        {
            ("Tryck", "Gör det, och säger i en ruta vad det var"),
            ("Håll kvar", "Rutan stannar, med knappar: fem på en gång, spärra, Mer i boken"),
        }),
        ("Tiden", new[]
        {
            ("Knapparna överst", "Paus, vanlig och dubbel fart"),
            ("Bakåtknappen", "Avbryter, och öppnar menyn"),
        }),
    };
}
