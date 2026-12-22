using System.Collections.Generic;
using System.Text.Json;
using Godot;

namespace Hallonkriget.Game.Ui;

/// <summary>
/// Gränssnittets utseende: temat, färgerna och de niodelade materialen från art/ui/. Måtten läses ur
/// game/art/ui/material.json. Vad varje material är till för står i art/ui/MATERIAL.md.
/// </summary>
public static class Style
{
    // Text. Alltid mörk på ljust papper.
    public static readonly Color Ink = new("2b2119");
    public static readonly Color Faded = new("5a4a3b");
    public static readonly Color Red = new("8a2f20");
    public static readonly Color Green = new("46542a");

    /// <summary>Rödpennan på kartbordet. Bara för ringen runt det rådgivaren talar om.</summary>
    public static readonly Color Pencil = new("b5301f");

    /// <summary>Ett varv och lite till, inte riktigt runt, som när man ringar in något i en katalog. Runt en knapp är
    /// ringen fyrkantig: en rund ring över en sned räfsa ser ut som en förbudsskylt.</summary>
    public static Vector2[] PencilRing(Vector2 middle, Vector2 radius, bool square = false)
    {
        const int steps = 44;
        var points = new Vector2[steps + 1];
        for (int i = 0; i <= steps; i++)
        {
            float turn = i / (float)steps, angle = -2.2f + turn * Mathf.Tau * 1.09f;
            var way = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            if (square) way /= Mathf.Pow(Mathf.Pow(Mathf.Abs(way.X), 7) + Mathf.Pow(Mathf.Abs(way.Y), 7), 1 / 7f);
            points[i] = middle + way * radius * (1.03f - 0.09f * turn + 0.015f * Mathf.Sin(angle * 3));
        }
        return points;
    }

    // Ytor.
    public static readonly Color Paper = new("e6d9ba");
    public static readonly Color PaperLight = new("fbf5e6");

    /// <summary>Så blek är en ikon på en avstängd knapp, och en vara det finns noll av.</summary>
    public const float Dim = 0.4f;

    // Knapparnas slag, som ThemeTypeVariation.
    public const string BigButton = "StorKnapp";
    public const string TabButton = "Flik";
    public const string FlatButton = "PlattKnapp";

    private static readonly Dictionary<string, (int[] Texture, int[] Content)> Margins = new();

    private static void LoadMargins()
    {
        if (Margins.Count > 0) return;
        using var doc = JsonDocument.Parse(FileAccess.GetFileAsString("res://art/ui/material.json"));
        foreach (var m in doc.RootElement.EnumerateObject())
            Margins[m.Name] = (Ints(m.Value.GetProperty("texture_margins")), Ints(m.Value.GetProperty("content_margins")));

        static int[] Ints(JsonElement e)
        {
            var result = new int[e.GetArrayLength()];
            int i = 0;
            foreach (var v in e.EnumerateArray()) result[i++] = v.GetInt32();
            return result;
        }
    }

    /// <summary>Ett niodelat material, till exempel "panel" eller "knapp_liten_vanlig".</summary>
    public static StyleBoxTexture Nine(string name)
    {
        LoadMargins();
        var (texture, content) = Margins[name];
        var box = new StyleBoxTexture
        {
            Texture = GD.Load<Texture2D>($"res://art/ui/{name}.png"),
            AxisStretchHorizontal = StyleBoxTexture.AxisStretchMode.TileFit,
            AxisStretchVertical = StyleBoxTexture.AxisStretchMode.TileFit,
        };
        for (int side = 0; side < 4; side++)
        {
            box.SetTextureMargin((Side)side, texture[side]);
            box.SetContentMargin((Side)side, content[side]);
        }
        return box;
    }

    public static Theme Build()
    {
        var theme = new Theme { DefaultFontSize = 15 };
        theme.SetColor("font_color", "Label", Ink);
        foreach (var c in new[] { "font_color", "font_hover_color", "font_pressed_color", "font_hover_pressed_color", "font_focus_color" })
            theme.SetColor(c, "Button", Ink);
        theme.SetColor("font_disabled_color", "Button", new Color(Ink, 0.45f));

        // Den lilla knappen är den vanliga: textknappar och små ikonknappar.
        ButtonStyles(theme, "Button", "knapp_liten_vanlig", "knapp_liten_pekad", "knapp_liten_nedtryckt", "knapp_liten_avstangd");
        theme.SetTypeVariation(BigButton, "Button");
        ButtonStyles(theme, BigButton, "knapp_stor_vanlig", "knapp_stor_pekad", "knapp_stor_nedtryckt", "knapp_stor_avstangd");
        theme.SetTypeVariation(TabButton, "Button");
        ButtonStyles(theme, TabButton, "flik_vanlig", "flik_pekad", "flik_vald", "flik_vanlig");
        // En rad eller ruta som går att trycka på men som ser ut som panelen tills man pekar på den.
        theme.SetTypeVariation(FlatButton, "Button");
        ButtonStyles(theme, FlatButton, null, "knapp_liten_pekad", "knapp_liten_nedtryckt", null);

        theme.SetStylebox("panel", "PanelContainer", Nine("panel"));

        foreach (var state in new[] { "normal", "focus", "read_only" }) theme.SetStylebox(state, "LineEdit", Nine("falt"));
        theme.SetColor("font_color", "LineEdit", Ink);
        theme.SetColor("font_placeholder_color", "LineEdit", new Color(Faded, 0.7f));
        theme.SetColor("caret_color", "LineEdit", Ink);
        theme.SetColor("selection_color", "LineEdit", new Color("d9c08c"));
        theme.SetColor("font_selected_color", "LineEdit", Ink);

        theme.SetStylebox("scroll", "VScrollBar", Nine("rullist_spar"));
        theme.SetStylebox("scroll_focus", "VScrollBar", Nine("rullist_spar"));
        theme.SetStylebox("grabber", "VScrollBar", Nine("rullist_grepp_vanlig"));
        theme.SetStylebox("grabber_highlight", "VScrollBar", Nine("rullist_grepp_pekad"));
        theme.SetStylebox("grabber_pressed", "VScrollBar", Nine("rullist_grepp_nedtryckt"));

        theme.SetConstant("separation", "VBoxContainer", 4);
        theme.SetConstant("separation", "HBoxContainer", 4);
        theme.SetConstant("h_separation", "GridContainer", 3);
        theme.SetConstant("v_separation", "GridContainer", 3);
        return theme;
    }

    private static void ButtonStyles(Theme theme, string type, string? normal, string hover, string pressed, string? disabled)
    {
        StyleBox Box(string? name) => name is null ? new StyleBoxEmpty() : Nine(name);
        theme.SetStylebox("normal", type, Box(normal));
        theme.SetStylebox("hover", type, Box(hover));
        theme.SetStylebox("pressed", type, Box(pressed));
        theme.SetStylebox("hover_pressed", type, Box(pressed));
        theme.SetStylebox("disabled", type, Box(disabled));
        theme.SetStylebox("focus", type, new StyleBoxEmpty());
    }

    // ---- Text: 20 för en byggnads namn, 16 för rubriker, 15 för text och siffror, 13 för förklaringar ----

    public static Label Text(string text, int size = 15, Color? color = null)
    {
        var label = new Label { Text = text, MouseFilter = Control.MouseFilterEnum.Ignore, VerticalAlignment = VerticalAlignment.Center };
        label.AddThemeFontSizeOverride("font_size", size);
        label.AddThemeColorOverride("font_color", color ?? Ink);
        return label;
    }

    public static Label Title(string text) => Text(text, 20);

    public static Label Heading(string text) => Text(text, 16);

    public static Label Small(string text) => Text(text, 13, Faded);

    /// <summary>En text som bryts på den bredd den får.</summary>
    public static Label Wrapped(Label label, float width)
    {
        label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        label.CustomMinimumSize = new Vector2(width, 0);
        // Höjden räknas ur bredden den har, så den ska stämma redan innan den hamnar i en behållare.
        label.Size = new Vector2(width, 0);
        return label;
    }

    /// <summary>Strecket mellan två avsnitt.</summary>
    public static Control Divider()
    {
        var line = new Panel { CustomMinimumSize = new Vector2(0, 6), MouseFilter = Control.MouseFilterEnum.Ignore };
        line.AddThemeStyleboxOverride("panel", Nine("avdelare"));
        return line;
    }
}
