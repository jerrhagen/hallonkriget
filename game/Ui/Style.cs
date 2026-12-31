using System.Collections.Generic;
using System.Text.Json;
using Godot;
using Hallonkriget.Game.View;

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

    // Vad ett hus tid har gått till, i översikten över gården (FarmPage). De fyra första går att skilja åt också för den som ser rött och
    // grönt lika, och den sista är med flit nästan pappersfärgad: det är som det ska.
    public static readonly Color Working = new("5d8f3a"), Short = new("e09a2a"), Full = new("3f74ad"), Vacant = new("a8325a"), Away = new("b8aa8c");

    /// <summary>Staplarna och kurvorna i översikten, där det bara finns en sak att visa.</summary>
    public static readonly Color Chart = new("7a5a3c");

    /// <summary>Så blek är en ikon på en avstängd knapp, och en vara det finns noll av.</summary>
    public const float Dim = 0.4f;

    // Knapparnas slag, som ThemeTypeVariation.
    public const string BigButton = "StorKnapp";
    public const string TabButton = "Flik";
    public const string FlatButton = "PlattKnapp";

    /// <summary>Huvudmenyns och bladens stora knappar: samma knapp med större text.</summary>
    public const string MenuButton = "MenyKnapp";

    // Textens slag, som ThemeTypeVariation på en Label. Utan slag är den gränssnittets korta text.
    /// <summary>Rubriker och namn.</summary>
    public const string Head = "Rubrik";

    /// <summary>Det som berättas: berättaren, uppdragens texter, slutscenen.</summary>
    public const string Story = "Berattelse";

    /// <summary>Samma i kursiv: datum, bildtexter och underskrifter i kampanjens bok och tidningen.</summary>
    public const string Slanted = "Kursiv";

    /// <summary>Rapporter från fronten, skrivna på maskin.</summary>
    public const string Report = "Rapport";

    /// <summary>Det som någon har skrivit för hand: dagboken, brevet, en lapp.</summary>
    public const string Hand = "Handskrift";

    // Textens storlekar. Handstilen är smal och låg och behöver mer för att bli lika lätt att läsa.
    public const int TitleSize = 24, HeadSize = 19, TextSize = 17, SmallSize = 15, HandSize = 23;

    /// <summary>Upphovet till typsnitten, som står i Inställningar.</summary>
    public const string FontCredits = "Typsnitten är Alegreya och Alegreya Sans av Juan Pablo del Peral och Huerta Tipográfica, Courier Prime av Alan Dague-Greene "
        + "och Caveat av Pablo Impallari. Fria enligt SIL Open Font License.";

    private static readonly Dictionary<string, (int[] Size, int[] Texture, int[] Content)> Margins = new();

    private static void LoadMargins()
    {
        if (Margins.Count > 0) return;
        using var doc = JsonDocument.Parse(FileAccess.GetFileAsString("res://art/ui/material.json"));
        foreach (var m in doc.RootElement.EnumerateObject())
            Margins[m.Name] = (Ints(m.Value.GetProperty("size")), Ints(m.Value.GetProperty("texture_margins")), Ints(m.Value.GetProperty("content_margins")));

        static int[] Ints(JsonElement e)
        {
            var result = new int[e.GetArrayLength()];
            int i = 0;
            foreach (var v in e.EnumerateArray()) result[i++] = v.GetInt32();
            return result;
        }
    }

    // ---- Materialen i skärmens punkter ----

    /// <summary>Hur många bildpunkter per enhet materialen är ritade i (ZOOMS i art/ui/material.py).</summary>
    private const int MaterialDetail = 4;

    private sealed record Material(Image Source, Vector2I Units, ImageTexture Texture);

    private static readonly Dictionary<string, Material> Materials = new();
    private static float _scale = 1;

    /// <summary>
    /// Materialets bild, omräknad till så många punkter som den får på skärmen men med måtten i enheter, så att marginalerna
    /// gäller oavsett skala. Alla som använder materialet delar bilden, och den byts på plats av Fit.
    /// </summary>
    public static Texture2D Picture(string name)
    {
        if (Materials.TryGetValue(name, out var known)) return known.Texture;
        var source = Pictures.Get($"res://art/ui/{name}@{MaterialDetail}x.png").GetImage();
        source.Convert(Image.Format.Rgba8);
        var made = Materials[name] = new Material(source, source.GetSize() / MaterialDetail, new ImageTexture());
        Fill(made);
        return made.Texture;
    }

    /// <summary>Fönstret eller gränssnittet har bytt storlek: materialen räknas om till de nya punkterna.</summary>
    public static void Fit(Viewport viewport)
    {
        float scale = Mathf.Clamp(viewport.GetFinalTransform().X.X, 1, MaterialDetail);
        if (Mathf.IsEqualApprox(scale, _scale)) return;
        _scale = scale;
        foreach (var m in Materials.Values) Fill(m);
    }

    private static void Fill(Material m)
    {
        var copy = (Image)m.Source.Duplicate();
        copy.Resize(Mathf.RoundToInt(m.Units.X * _scale), Mathf.RoundToInt(m.Units.Y * _scale), Image.Interpolation.Lanczos);
        m.Texture.SetImage(copy);
        m.Texture.SetSizeOverride(m.Units);
    }

    /// <summary>Ett niodelat material, till exempel "panel" eller "knapp_liten_vanlig".</summary>
    public static StyleBoxTexture Nine(string name)
    {
        LoadMargins();
        var (_, texture, content) = Margins[name];
        var box = new StyleBoxTexture
        {
            Texture = Picture(name),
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

    /// <summary>Larmets ram: samma papper som berättarens, i rödpennans färg. Ingenting annat i spelet ser ut så.</summary>
    public static StyleBox Alarm(bool pointedAt)
    {
        var box = Nine("pratbubbla");
        box.ModulateColor = pointedAt ? new Color("c8442f") : Pencil;
        return box;
    }

    /// <summary>Texten på larmets ram.</summary>
    public static readonly Color OnAlarm = PaperLight;

    // ---- Typsnitten ----

    private static readonly Dictionary<string, Font> Fonts = new();

    /// <summary>
    /// Ett typsnitt ur Ui/typsnitt/. Vikten gäller de filer som har alla vikter i sig. columns ger siffror som är lika höga
    /// och lika breda, så att de står i kolumn; utan det är siffrorna gammaldags och passar i löpande text.
    /// </summary>
    private static Font Face(string file, int weight = 0, bool columns = false)
    {
        string key = $"{file}/{weight}/{columns}";
        if (Fonts.TryGetValue(key, out var known)) return known;
        var text = TextServerManager.GetPrimaryInterface();
        var font = new FontVariation { BaseFont = Pictures.Keep<FontFile>($"res://Ui/typsnitt/{file}.ttf") };
        if (weight > 0) font.VariationOpentype = new Godot.Collections.Dictionary { [text.NameToTag("wght")] = weight };
        if (columns) font.OpentypeFeatures = new Godot.Collections.Dictionary { [text.NameToTag("lnum")] = 1, [text.NameToTag("tnum")] = 1 };
        // Tecken som handstilen och skrivmaskinen saknar, som pilen.
        if (file is "Caveat" or "CourierPrime-Regular") font.Fallbacks = new Godot.Collections.Array<Font> { Face("AlegreyaSans-Medium", columns: true) };
        return Fonts[key] = font;
    }

    /// <summary>Temat är det enda stället där ett typsnitt väljs. Annan kod säger vilket slag av text det är.</summary>
    public static Theme Build()
    {
        var plain = Face("AlegreyaSans-Medium", columns: true);
        var theme = new Theme { DefaultFont = plain, DefaultFontSize = TextSize };
        void Kind(string name, Font font, int size)
        {
            theme.SetTypeVariation(name, "Label");
            theme.SetFont("font", name, font);
            theme.SetFontSize("font_size", name, size);
        }
        Kind(Head, Face("Alegreya", 700, columns: true), HeadSize);
        Kind(Story, Face("Alegreya", 500), HeadSize);
        Kind(Slanted, Face("Alegreya-Italic", 500), HeadSize);
        Kind(Report, Face("CourierPrime-Regular"), SmallSize);
        Kind(Hand, Face("Caveat", 600), HandSize);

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
        theme.SetTypeVariation(MenuButton, "Button");
        theme.SetFont("font", MenuButton, Face("AlegreyaSans-Bold", columns: true));
        theme.SetFontSize("font_size", MenuButton, HeadSize);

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
        if (Phone.IsOn)
        {
            // Bara ett streck: man rullar med fingret.
            StyleBoxFlat Line(float alpha) => new() { BgColor = new Color(Ink, alpha), CornerRadiusTopLeft = 2, CornerRadiusTopRight = 2, CornerRadiusBottomLeft = 2, CornerRadiusBottomRight = 2 };
            foreach (var part in new[] { "scroll", "scroll_focus" }) theme.SetStylebox(part, "VScrollBar", Line(0.08f));
            foreach (var part in new[] { "grabber", "grabber_highlight", "grabber_pressed" }) theme.SetStylebox(part, "VScrollBar", Line(0.5f));
        }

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
        theme.SetStylebox("focus", type, new KeyFocus.Ring());
    }

    /// <summary>Typsnittet för ett slag av text, för den som måste mäta en rad innan den visas.</summary>
    public static Font FontOf(string kind) => (_theme ??= Build()).GetFont("font", kind);

    private static Theme? _theme;

    // ---- Text ----

    /// <summary>En rad text. kind är slaget (Head, Story, Slanted, Report, Hand), och size 0 är slagets egen storlek.</summary>
    public static Label Text(string text, int size = TextSize, Color? color = null, string kind = "")
    {
        var label = new Label { Text = text, MouseFilter = Control.MouseFilterEnum.Ignore, VerticalAlignment = VerticalAlignment.Center, ThemeTypeVariation = kind };
        if (size > 0) label.AddThemeFontSizeOverride("font_size", size);
        label.AddThemeColorOverride("font_color", color ?? Ink);
        return label;
    }

    /// <summary>En byggnads eller ett blads namn.</summary>
    public static Label Title(string text) => Text(text, TitleSize, kind: Head);

    public static Label Heading(string text) => Text(text, HeadSize, kind: Head);

    /// <summary>En förklaring.</summary>
    public static Label Small(string text) => Text(text, SmallSize, Faded);

    /// <summary>Löpande text som berättar något.</summary>
    public static Label Tale(string text, int size = 0) => Text(text, size, kind: Story);

    /// <summary>Storleken på det som läses: berättaren, rådgivaren och förklaringarna. Den som har valt större text får två steg till.</summary>
    public static int Reading(int size) => Settings.LargeText ? Mathf.RoundToInt(size * 1.2f) : size;

    public static Label Aligned(this Label label, HorizontalAlignment side)
    {
        label.HorizontalAlignment = side;
        return label;
    }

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
