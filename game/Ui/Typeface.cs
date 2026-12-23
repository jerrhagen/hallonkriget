using Godot;

namespace Hallonkriget.Game.Ui;

/// <summary>
/// Kampanjens sättning. Berättelsen, tidningen och eftertexterna är satta med Alegreya. Det någon har
/// skrivit för hand (dagboken, breven, lapparna på kartbordet) är Caveat, och Majors rapporter och vädertelegrammet är
/// skrivna på maskin med Courier Prime.
/// </summary>
public static class Typeface
{
    public enum Cut { Regular, Italic, Bold, Hand, Typed }

    public static Font Font(Cut cut) => Style.FontOf(KindOf(cut));

    /// <summary>Textens slag i temat, som är det enda stället där ett typsnitt väljs.</summary>
    private static string KindOf(Cut cut) => cut switch
    {
        Cut.Italic => Style.Slanted,
        Cut.Bold => Style.Head,
        Cut.Hand => Style.Hand,
        Cut.Typed => Style.Report,
        _ => Style.Story,
    };

    public static Label Text(string text, int size, Cut cut = Cut.Regular, Color? color = null) => Style.Text(text, size, color, KindOf(cut));

    /// <summary>En text på ett bestämt ställe, bruten på bredden. leading är avståndet mellan raderna.</summary>
    public static Label Set(string text, int size, float leading, Rect2 at, Cut cut = Cut.Regular, HorizontalAlignment align = HorizontalAlignment.Left, Color? color = null)
    {
        var label = Text(text, size, cut, color);
        label.HorizontalAlignment = align;
        label.VerticalAlignment = VerticalAlignment.Top;
        Lead(label, size, leading, cut);
        label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        (label.Position, label.Size) = (at.Position, at.Size);
        return label;
    }

    /// <summary>Radernas avstånd, som annars följer typsnittets egen höjd.</summary>
    public static void Lead(Label label, int size, float leading, Cut cut = Cut.Regular) =>
        label.AddThemeConstantOverride("line_spacing", Mathf.RoundToInt(leading - Font(cut).GetHeight(size)));

    /// <summary>Så hög blir texten när den bryts på bredden.</summary>
    public static float Height(string text, int size, float leading, float width, Cut cut = Cut.Regular)
    {
        float one = Font(cut).GetHeight(size);
        float all = Font(cut).GetMultilineStringSize(text, HorizontalAlignment.Left, width, size).Y;
        return Mathf.Round(all / one) * leading;
    }
}
