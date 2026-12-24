using System.Collections.Generic;
using Godot;

namespace Hallonkriget.Game.Ui;

/// <summary>
/// Gårdsbokens bokstäver: Alegreya till rubrikerna, Alegreya Sans till texten och talen och Caveat till det som Sixten har
/// skrivit för hand. Typsnitten ligger i Ui/typsnitt/ med sina licenser. Det här är det enda stället i boken som väljer
/// typsnitt och storlek; sidorna säger bara vilket slag av text det är.
/// </summary>
public static class BookText
{
    // Alegreya Sans är lägre än spelmotorns typsnitt och handstilen lägre än så: de behöver mer för att bli lika lätta att läsa.
    public const int TitleSize = 24, NumberSize = 22, HeadingSize = 19, TextSize = 17, SmallSize = 15, HandSize = 22;

    private static readonly Dictionary<string, Font> Fonts = new();

    /// <summary>Texten. Siffrorna är lika höga och lika breda, så att de står rätt i tabellerna.</summary>
    public static Font Plain => Face("AlegreyaSans-Medium", 0, columns: true);

    private static Font Head => Face("Alegreya", 700, columns: true);

    private static Font Written => Face("Caveat", 600, columns: false);

    /// <summary>Knapparna på bladet får samma bokstäver som texten.</summary>
    public static Theme Theme() => new() { DefaultFont = Plain, DefaultFontSize = TextSize };

    public static Label Title(string text) => Make(text, Head, TitleSize);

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
        var label = Style.Text(text, size, color);
        label.AddThemeFontOverride("font", font);
        return label;
    }

    private static Font Face(string file, int weight, bool columns)
    {
        if (Fonts.TryGetValue(file, out var known)) return known;
        var server = TextServerManager.GetPrimaryInterface();
        var font = new FontVariation { BaseFont = GD.Load<FontFile>($"res://Ui/typsnitt/{file}.ttf") };
        if (weight > 0) font.VariationOpentype = new Godot.Collections.Dictionary { [server.NameToTag("wght")] = weight };
        if (columns) font.OpentypeFeatures = new Godot.Collections.Dictionary { [server.NameToTag("lnum")] = 1, [server.NameToTag("tnum")] = 1 };
        return Fonts[file] = font;
    }
}
