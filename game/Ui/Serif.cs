using Godot;

namespace Hallonkriget.Game.Ui;

/// <summary>
/// Det tryckta i kampanjen: bilderboken, tidningen och eftertexterna är satta med Old Standard (game/Fonts/, OFL).
/// Resten av gränssnittet har sitt vanliga typsnitt.
/// </summary>
public static class Serif
{
    public enum Cut { Regular, Italic, Bold }

    private static readonly FontFile?[] Loaded = new FontFile?[3];

    public static FontFile Font(Cut cut) => Loaded[(int)cut] ??= GD.Load<FontFile>($"res://Fonts/OldStandard-{cut}.ttf");

    public static Label Text(string text, int size, Cut cut = Cut.Regular, Color? color = null)
    {
        var label = Style.Text(text, size, color);
        label.AddThemeFontOverride("font", Font(cut));
        return label;
    }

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
