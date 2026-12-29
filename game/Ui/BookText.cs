using Godot;

namespace Hallonkriget.Game.Ui;

/// <summary>
/// Gårdsbokens bokstäver: Alegreya till rubrikerna, Alegreya Sans till texten och talen och Caveat till det som Sixten har
/// skrivit för hand. Typsnitten är temats (Style.cs). Det här är det enda stället i boken som väljer storlek; sidorna säger
/// bara vilket slag av text det är.
/// </summary>
public static class BookText
{
    // Alegreya Sans är lägre än spelmotorns typsnitt och handstilen lägre än så: de behöver mer för att bli lika lätta att läsa.
    public const int TitleSize = 24, NumberSize = 22, HeadingSize = 19, TextSize = 17, SmallSize = 15, HandSize = 22;

    /// <summary>Texten. Siffrorna är lika höga och lika breda, så att de står rätt i tabellerna.</summary>
    public static Font Plain => Style.FontOf("");

    private static Font Head => Style.FontOf(Style.Head);

    private static Font Written => Style.FontOf(Style.Hand);

    public static Label Title(string text) => Make(text, Head, TitleSize);

    public static float TitleWidth(string text) => Head.GetStringSize(text, HorizontalAlignment.Left, -1, TitleSize).X;

    public static Label Heading(string text) => Make(text, Head, HeadingSize);

    /// <summary>Ett tal som ska synas, som en enhets anfall.</summary>
    public static Label Number(string text) => Make(text, Plain, NumberSize);

    public static Label Text(string text, Color? color = null) => Make(text, Plain, TextSize, color);

    /// <summary>Namnet intill en bild.</summary>
    public static Label Name(string text) => Make(text, Plain, SmallSize);

    /// <summary>En förklaring.</summary>
    public static Label Small(string text) => Make(text, Plain, SmallSize, Style.Faded);

    public static Label Hand(string text) => Make(text, Written, HandSize, Style.Faded);

    // Typsnittet sätts på raden själv och inte bara i temat: sidorna mäter sina rader innan de sitter på bladet.
    private static Label Make(string text, Font font, int size, Color? color = null)
    {
        var label = Style.Text(Tablet.Words(text), size, color);
        label.AddThemeFontOverride("font", font);
        return label;
    }
}
