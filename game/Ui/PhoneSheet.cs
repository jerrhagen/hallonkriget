using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Hallonkriget.Game.Ui;

/// <summary>
/// Menyernas blad på en telefon. Ett blad som är gjort för en dator krymps där tills det får plats, och då blev knapparna 3 till 5 mm.
/// Här tar bladet i stället hela skärmen, delas i flikar så att varje del får plats i full storlek, och allt man trycker på är minst 7 mm.
///
/// Sidan säger själv till: Nytt spel, Ladda, Repriser och Inställningar gör det. Lobbyn använder samma byggdelar men inte det här.
/// </summary>
public static class PhoneSheet
{
    /// <summary>
    /// Det minsta man trycker på, i gränssnittets enheter: drygt 7 mm på en Pixel 9 med storleken Vanlig (180). Med Liten är en enhet
    /// mindre, och då är det fler av dem. Fingret är lika stort.
    /// </summary>
    public static float Key => 44 * Mathf.Max(1, 1.8f / ((SceneTree)Engine.GetMainLoop()).Root.ContentScaleFactor);

    /// <summary>Bredare än så blir inget blad: då hamnar det som hör ihop för långt ifrån varandra.</summary>
    public const float Widest = 700;

    /// <summary>Gör alla knappar och fält i delen så stora att de går att träffa. Det som redan är större är som det är.</summary>
    public static void Enlarge(Node part)
    {
        if (part is BaseButton or LineEdit) ((Control)part).CustomMinimumSize = ((Control)part).CustomMinimumSize.Max(Vector2.One * Key);
        foreach (var child in part.GetChildren()) Enlarge(child);
    }

    /// <summary>
    /// Delar bladet i flikar, som ligger i raden med bladets namn. Bara den valda delen syns, och always ligger framme nere till höger
    /// vilken del det än är. Delarna måste lämna det hörnet tomt.
    /// </summary>
    public static void Divide(Sheet sheet, Control? always, params (string Name, Control Content)[] parts)
    {
        var top = (HBoxContainer)sheet.Rows.GetChild(0);
        var tabs = new HBoxContainer { SizeFlagsVertical = Control.SizeFlags.ShrinkCenter };
        var body = new MarginContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill };
        var buttons = new List<Button>();
        void Show(int chosen)
        {
            for (int i = 0; i < parts.Length; i++)
            {
                parts[i].Content.Visible = i == chosen;
                MenuParts.SetChosen(buttons[i], i == chosen);
            }
        }
        foreach (var (name, content) in parts)
        {
            int at = buttons.Count;
            var b = MenuParts.Button(name, Key);
            b.CustomMinimumSize = new Vector2(84, b.CustomMinimumSize.Y);
            b.AddToGroup(Valprov.Tabs);
            buttons.Add(b.OnPress(() => Show(at)));
            tabs.AddChild(b);
            body.AddChild(content);
        }
        if (always is not null)
        {
            (always.SizeFlagsHorizontal, always.SizeFlagsVertical) = (Control.SizeFlags.ShrinkEnd, Control.SizeFlags.ShrinkEnd);
            body.AddChild(always);
        }
        top.AddChild(tabs);
        top.MoveChild(tabs, 1);
        sheet.Rows.AddChild(body);
        Show(0);
    }

    /// <summary>Delar bredvid varandra i en flik.</summary>
    public static HBoxContainer Beside(params Control[] parts) => Row(new HBoxContainer(), 20, parts);

    /// <summary>Delar under varandra i en flik.</summary>
    public static VBoxContainer Under(float apart, params Control[] parts) => Row(new VBoxContainer(), apart, parts);

    private static T Row<T>(T box, float apart, Control[] parts) where T : BoxContainer
    {
        // Flikens yta får inte ta trycket från knappen som ligger framme i hörnet.
        box.MouseFilter = Control.MouseFilterEnum.Ignore;
        box.AddThemeConstantOverride("separation", (int)apart);
        return box.With(parts);
    }
}
