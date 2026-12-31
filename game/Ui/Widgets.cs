using System;
using Godot;

namespace Hallonkriget.Game.Ui;

/// <summary>
/// En knapp med en ikon. Ikonen följer med ner när knappen trycks in, och bleknar när den är avstängd.
/// Mark är ett litet tal i hörnet.
/// </summary>
public partial class IconButton : Button
{
    private const int CaptionSize = 13, KeyNameSize = 14;

    private string? _path;
    private string _mark = "", _caption = "";
    private Color _markColor = Style.Ink;
    private bool _dim, _bright, _circled;
    private Control? _picture;

    /// <summary>Ikonens sida. Marginalen i materialet avgör var den hamnar.</summary>
    public float IconSize { get; init; } = 24;

    public IconButton(string? path, float side, string variation = "")
    {
        _path = path;
        CustomMinimumSize = new Vector2(side, side);
        ThemeTypeVariation = variation;
        FocusMode = FocusModeEnum.None;
    }

    /// <summary>En knapp med en egen bild i stället för en ikon: ett yrke, en enhet eller råttfällan.</summary>
    public static IconButton WithPicture(Control picture, float side, string variation = "", string? badge = null)
    {
        var b = new IconButton(null, side, variation) { _picture = picture, Badge = badge };
        b.AddChild(picture);
        return b;
    }

    /// <summary>Namnet under ikonen, där det inte går att peka för att få veta vad den är: på en surfplatta.</summary>
    public string Caption { get => _caption; set => Set(ref _caption, value); }

    public string? Path { get => _path; set => Set(ref _path, value); }
    public string Mark { get => _mark; set => Set(ref _mark, value); }

    /// <summary>Tangenten som gör samma sak, i övre vänstra hörnet. Bara på datorn: plattan och telefonen har inga tangenter att visa.</summary>
    public string KeyName { get; set; } = "";

    /// <summary>En liten bild i övre högra hörnet: huset där yrket arbetar.</summary>
    public string? Badge { get; init; }
    public float BadgeSize { get; init; } = 22;
    public Color MarkColor { get => _markColor; set => Set(ref _markColor, value); }

    /// <summary>Blek ikon fast knappen går att trycka på, som en vara det finns noll av.</summary>
    public bool Dim { get => _dim; set => Set(ref _dim, value); }

    /// <summary>Så långt från mitten ikonen står, när något annat ska få plats bredvid.</summary>
    public Vector2 Shift { get; init; }

    /// <summary>Hur blekt namnet är på en avstängd knapp. Säger det vad som fattas ska det gå att läsa.</summary>
    public float CaptionDim { get; init; } = Style.Dim;

    /// <summary>Hur blek. En avstängd knapp är alltid lika blek.</summary>
    public float DimTo { get; init; } = Style.Dim;

    /// <summary>Ikonen behåller färgen fast knappen är avstängd: yrken som finns på gården men inte kan utbildas nu.</summary>
    public bool Bright { get => _bright; set => Set(ref _bright, value); }

    /// <summary>Inringad med rödpenna: det är den här rådgivaren talar om.</summary>
    public bool Circled { get => _circled; set => Set(ref _circled, value); }

    /// <summary>Så långt nedanför sin vanliga plats går ringens underkant. Flikarnas ord når ner till kanten, och ringen gick över g:na i Bygg.</summary>
    public float RingBelow { get; init; }

    /// <summary>Så mycket högre upp än vanligt står ordet. På flikarna stod g:na annars på kantlinjen när gränssnittet är stort.</summary>
    public float CaptionLift { get; init; }

    private void Set<T>(ref T field, T value)
    {
        if (Equals(field, value)) return;
        field = value;
        QueueRedraw();
    }

    /// <summary>Knappen är vald: stigverktyget, hastigheten, receptet.</summary>
    public void SetChosen(bool chosen)
    {
        ToggleMode = chosen;
        SetPressedNoSignal(chosen);
    }

    private Rect2 Inner()
    {
        var box = GetThemeStylebox(GetDrawMode() switch
        {
            DrawMode.Pressed or DrawMode.HoverPressed => "pressed",
            DrawMode.Hover => "hover",
            DrawMode.Disabled => "disabled",
            _ => "normal",
        });
        // Den platta knappen har ingen ram i viloläget; ikonen ska ändå stå på samma ställe som när man pekar.
        if (box is StyleBoxEmpty) box = GetThemeStylebox("hover");
        var from = new Vector2(box.GetMargin(Side.Left), box.GetMargin(Side.Top));
        return new Rect2(from, Size - from - new Vector2(box.GetMargin(Side.Right), box.GetMargin(Side.Bottom)));
    }

    public override void _Draw()
    {
        var inner = Inner();
        if (Caption != "")
        {
            var font = GetThemeDefaultFont();
            int size = CaptionSize;
            while (size > 9 && font.GetStringSize(Caption, HorizontalAlignment.Left, -1, size).X > Size.X - 8) size--;
            DrawString(font, new Vector2(0, inner.End.Y - 1 - CaptionLift), Caption, HorizontalAlignment.Center, Size.X, size, new Color(Style.Ink, Disabled ? CaptionDim : 1));
            inner.Size -= new Vector2(0, CaptionSize - 1);
        }
        float alpha = Disabled && !_bright ? Style.Dim : _dim ? DimTo : 1;
        var at = inner.GetCenter() - Vector2.One * IconSize / 2 + Shift;
        if (_picture is not null)
        {
            _picture.Position = inner.GetCenter() - _picture.CustomMinimumSize / 2 - (Badge is null ? Vector2.Zero : new Vector2(BadgeSize * 0.3f, 0));
            _picture.Modulate = new Color(1, 1, 1, alpha);
        }
        if (_path is not null) Icons.Draw(this, _path, new Rect2(at, IconSize, IconSize), alpha);
    }

    /// <summary>Talet i hörnet ritas av ett eget lager, så att det hamnar ovanpå klippdockan.</summary>
    public override void _Ready()
    {
        var top = new Control { MouseFilter = MouseFilterEnum.Ignore };
        top.SetAnchorsPreset(LayoutPreset.FullRect);
        AddChild(top);
        top.Draw += () =>
        {
            if (Badge is not null) Icons.Draw(top, Badge, new Rect2(Size.X - BadgeSize - 1, 1, BadgeSize, BadgeSize), Disabled && !_bright ? 0.6f : 1);
            var below = new Vector2(0, RingBelow / 2);
            if (_circled) top.DrawPolyline(Style.PencilRing(Size / 2 + below, Size / 2 - Vector2.One * 2 + below, square: true), new Color(Style.Pencil, 0.9f), 2.6f, true);
            var font = GetThemeDefaultFont();
            if (KeyName != "" && !Tablet.IsOn)
            {
                // Som siffran vid gruppens bild (ArmyPage), men i bläck: flera av ikonerna har rött i hörnet.
                var corner = new Vector2(3, 14);
                float strength = Disabled ? 0.6f : 1;
                top.DrawStringOutline(font, corner, KeyName, HorizontalAlignment.Left, -1, KeyNameSize, 7, new Color(Style.PaperLight, strength));
                top.DrawString(font, corner, KeyName, HorizontalAlignment.Left, -1, KeyNameSize, new Color(Style.Ink, strength));
            }
            if (_mark == "") return;
            const int size = Style.SmallSize;
            float width = font.GetStringSize(_mark, HorizontalAlignment.Left, -1, size).X;
            var at = new Vector2(Size.X - width - 5, Size.Y - 7);
            top.DrawStringOutline(font, at, _mark, HorizontalAlignment.Left, -1, size, 5, Style.PaperLight);
            top.DrawString(font, at, _mark, HorizontalAlignment.Left, -1, size, _markColor);
        };
        Draw += top.QueueRedraw;
    }
}

/// <summary>En mätare, 0–100: bygget, det som görs just nu eller humöret.</summary>
public partial class Meter : TextureProgressBar
{
    private string _color = "";

    public Meter(string color, float width = 0)
    {
        NinePatchStretch = true;
        StretchMarginLeft = StretchMarginRight = 8;
        TextureUnder = Style.Picture("matare_bakgrund");
        TextureOver = Style.Picture("matare_ram");
        CustomMinimumSize = new Vector2(width, 14);
        SizeFlagsVertical = SizeFlags.ShrinkCenter;
        SizeFlagsHorizontal = SizeFlags.ExpandFill;
        MouseFilter = MouseFilterEnum.Ignore;
        Step = 0.5;
        SetColor(color);
    }

    public void SetColor(string color)
    {
        if (_color == color) return;
        _color = color;
        TextureProgress = Style.Picture("matare_" + color);
    }

    /// <summary>Humöret i procent: grönt över 60, gult från 30, rött under.</summary>
    public void SetMood(int percent)
    {
        SetColor(percent > 60 ? "gron" : percent >= 30 ? "gul" : "rod");
        Value = percent;
    }
}

/// <summary>
/// Rutan för panelens sidor. Får sidan inte plats på höjden, som när gränssnittet är stort, rullar den. Den ritas då så
/// mycket mindre som rullisten är bred, så att raderna får plats bredvid den. Annars har allt samma mått på alla sidor.
/// På en telefon är listen bara ett streck i lådans kant, och då behöver inget krympa.
/// </summary>
public partial class Fitted : Control
{
    private const float Beside = 1 - 17 / Hud.InnerWidth;

    private readonly ScrollContainer _scroll;
    private readonly Control _content;

    public Fitted(ScrollContainer scroll, Control content)
    {
        (_scroll, _content) = (scroll, content);
        MouseFilter = MouseFilterEnum.Ignore;
        ClipContents = true;
        AddChild(scroll);
    }

    /// <summary>Så mycket bredare än rutan är sidan. Då syns varken högerkanten eller rullisten, och det ska aldrig hända på en telefon.</summary>
    public float Outside => Mathf.Max(0, _scroll.GetCombinedMinimumSize().X * _scroll.Scale.X - Size.X);

    public override void _Process(double delta)
    {
        float needed = _content.GetCombinedMinimumSize().Y;
        // Lite för hög får krympa in: då behövs ingen rullist.
        float scale = needed <= Size.Y || Phone.IsOn ? 1 : Mathf.Max(Size.Y / needed, Beside);
        if (Mathf.IsEqualApprox(_scroll.Scale.X, scale) && _scroll.Size.IsEqualApprox(Size / scale)) return;
        _scroll.Scale = Vector2.One * scale;
        _scroll.Size = Size / scale;
    }
}

/// <summary>Rubriken över en grupp i en flik, med ett tunt pennstreck efter.</summary>
public partial class SectionTitle : HBoxContainer
{
    public SectionTitle(string name)
    {
        // Raden är lite lägre än texten vill, för bokstäverna har luft över sig.
        const float height = 18;
        AddThemeConstantOverride("separation", 8);
        var title = Style.Text(name, Style.SmallSize, Style.Faded, Style.Head);
        CustomMinimumSize = title.CustomMinimumSize = new Vector2(0, height);
        this.With(title, new Rule().Fill());
    }

    private sealed partial class Rule : Control
    {
        public Rule() => MouseFilter = MouseFilterEnum.Ignore;

        public override void _Draw() => DrawLine(new Vector2(0, Size.Y * 0.62f), new Vector2(Size.X, Size.Y * 0.62f), new Color(Style.Ink, 0.3f), 1.2f, true);
    }
}

/// <summary>En ikon med ett tal bredvid.</summary>
public partial class IconCount : HBoxContainer
{
    public IconView Icon { get; }
    private readonly Label _label;

    public IconCount(string path, float size, string text = "", int fontSize = Style.TextSize)
    {
        MouseFilter = MouseFilterEnum.Pass;
        AddThemeConstantOverride("separation", 4);
        Icon = new IconView(path, size);
        AddChild(Icon);
        _label = Style.Text(text, fontSize);
        AddChild(_label);
    }

    public void Set(string text, Color? color = null)
    {
        if (_label.Text != text) _label.Text = text;
        _label.AddThemeColorOverride("font_color", color ?? Style.Ink);
    }
}

public static class ControlExtensions
{
    public static T With<T>(this T parent, params Node[] children) where T : Node
    {
        foreach (var c in children) parent.AddChild(c);
        return parent;
    }

    /// <summary>Tar bort alla barn. De kan vara mitt i en signal, så de frigörs först när bildrutan är klar.</summary>
    public static void Clear(this Node node)
    {
        foreach (var child in node.GetChildren())
        {
            node.RemoveChild(child);
            child.QueueFree();
        }
    }

    public static T OnPress<T>(this T button, Action action) where T : BaseButton
    {
        button.Pressed += action;
        return button;
    }

    /// <summary>Rullistens bredd. På en telefon rullar man med fingret, och listen visar bara var man är.</summary>
    public static readonly int BarWidth = Phone.IsOn ? 5 : 14;

    /// <summary>Lägger listan i rutan. När den rullar får den luft till höger: rullisten ligger annars ovanpå raderna.</summary>
    public static ScrollContainer Rolling(this ScrollContainer scroll, Control list)
    {
        var margin = new MarginContainer { MouseFilter = Control.MouseFilterEnum.Pass }.Fill();
        var bar = scroll.GetVScrollBar();
        bar.CustomMinimumSize = new Vector2(BarWidth, 0);
        void Fit() => margin.AddThemeConstantOverride("margin_right", bar.Visible ? BarWidth + 3 : 0);
        bar.VisibilityChanged += Fit;
        Fit();
        return scroll.With(margin.With(list));
    }

    public static T Fill<T>(this T control) where T : Control
    {
        control.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        return control;
    }
}

/// <summary>En vara i ett rutnät: ikonen, antalet och ett lås om varan är spärrad. I ett förråd har den en pil per spärr.</summary>
public partial class GoodCell : Button
{
    public const float Width = 60;
    public static float Height => Phone.Tall(36);

    public float IconSize { get; init; } = 28;
    public int FontSize { get; init; } = Style.TextSize;

    private readonly string? _path;
    private readonly bool _pressable;

    /// <summary>Händer det något när man trycker på den, mer än att rutan med förklaringen kommer?</summary>
    public bool IsPressable => _pressable;
    private string _count = "";
    private bool _locked, _short, _empty, _notIn, _notOut, _circled;

    /// <summary>Utan bild ritas bara talet; då ligger något annat, som en rekryt, på ikonens plats.</summary>
    public GoodCell(string? path, bool pressable)
    {
        _path = path;
        _pressable = pressable;
        CustomMinimumSize = new Vector2(Width, Height);
        ThemeTypeVariation = Style.FlatButton;
        FocusMode = FocusModeEnum.None;
    }

    public override void _Ready()
    {
        if (_pressable) return;
        foreach (var state in new[] { "hover", "pressed", "hover_pressed" }) AddThemeStyleboxOverride(state, new StyleBoxEmpty());
    }

    /// <summary>Inringad med rödpenna: det är den här varan rådgivaren talar om.</summary>
    public bool Circled
    {
        set
        {
            if (_circled != value) QueueRedraw();
            _circled = value;
        }
    }

    /// <summary>Noll ritas blekt. Något som saknas och behövs ritas rött.</summary>
    public void Set(int count, bool locked = false, bool missing = false) => Set(count.ToString(), count == 0, locked, missing);

    public void Set(string text, bool empty, bool locked = false, bool missing = false)
    {
        if (_count == text && _locked == locked && _short == missing && _empty == empty) return;
        (_count, _locked, _short, _empty) = (text, locked, missing, empty);
        QueueRedraw();
    }

    /// <summary>I ett förråd: notIn tas inte emot, notOut lämnas inte ut.</summary>
    public void SetStored(int count, bool notIn, bool notOut)
    {
        if (_notIn != notIn || _notOut != notOut) QueueRedraw();
        (_notIn, _notOut) = (notIn, notOut);
        // Under noll: varan har aldrig funnits, och då säger ett tal ingenting.
        if (count < 0) Set("", empty: true);
        else Set(count);
    }

    /// <summary>Det som finns mot det som går åt: "3/10". Går inget åt, som av ammunitionen, står bara antalet.</summary>
    public void SetNeed(int count, int need, bool locked = false) =>
        Set(need > 0 ? $"{count}/{need}" : count.ToString(), count == 0, locked, count < need);

    public override void _Draw()
    {
        if (_path is not null) Icons.Draw(this, _path, new Rect2(1, (Size.Y - IconSize) / 2 - 1, IconSize, IconSize), _empty ? Style.Dim : 1);
        if (_notIn) Icons.Draw(this, Icons.Symbol("ej_in"), new Rect2(-4, Size.Y - 21, 18, 18));
        if (_notOut) Icons.Draw(this, Icons.Symbol("ej_ut"), new Rect2(IconSize - 15, Size.Y - 21, 18, 18));
        if (_locked) Icons.Draw(this, Icons.Symbol("sparra"), new Rect2(IconSize - 14, Size.Y - 21, 20, 20));
        var color = _short ? Style.Red : _empty ? new Color(Style.Ink, 0.5f) : Style.Ink;
        DrawString(GetThemeDefaultFont(), new Vector2(IconSize + (FontSize < Style.TextSize ? 3 : 6), Size.Y / 2 + FontSize * 0.27f), _count, HorizontalAlignment.Left, -1, FontSize, color);
        if (_circled) DrawPolyline(Style.PencilRing(Size / 2, Size / 2 - Vector2.One, square: true), new Color(Style.Pencil, 0.9f), 2.6f, true);
    }
}
