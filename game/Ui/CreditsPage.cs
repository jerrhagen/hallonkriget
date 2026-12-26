using System.Collections.Generic;
using System.Linq;
using Godot;
using Hallonkriget.Sim.Campaign;

namespace Hallonkriget.Game.Ui;

/// <summary>
/// Eftertexterna, som den sista skylten i en journalfilm: ljus text på mörkt, rollerna i två spalter och träfigurerna
/// uppställda längst ner. Texterna står i data/campaign/kampanj.json.
/// </summary>
public partial class CreditsPage : Control
{
    private static readonly Color Light = new("efe5cb"), Dim = new("b8a98a");
    private static readonly string[] Cast = { "algot", "sixten", "prosten", "hona", "gass", "sylt", "ko", "sugga", "major", "holger" };

    private readonly IReadOnlyList<Document> _credits;

    public CreditsPage(IReadOnlyList<Document> credits)
    {
        _credits = credits;
        MouseFilter = MouseFilterEnum.Ignore;
        TextureFilter = TextureFilterEnum.LinearWithMipmaps;
    }

    public override void _Ready()
    {
        var dark = new ColorRect { Color = new Color("211913"), MouseFilter = MouseFilterEnum.Ignore };
        dark.SetAnchorsPreset(LayoutPreset.FullRect);
        AddChild(dark);
        var place = new CenterContainer { MouseFilter = MouseFilterEnum.Ignore };
        place.SetAnchorsPreset(LayoutPreset.FullRect);
        AddChild(place);
        var rows = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        // En telefon är för låg för allt under varandra: rollerna till vänster, och till höger det som står efter dem.
        var after = rows;
        if (Phone.IsOn)
        {
            (place.OffsetLeft, place.OffsetRight, place.OffsetBottom) = (Phone.Left, -Phone.Right, -30);
            after = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore, SizeFlagsVertical = SizeFlags.ShrinkCenter, CustomMinimumSize = new Vector2(272, 0) };
            after.AddThemeConstantOverride("separation", 8);
        }
        // I ett lågt fönster med stort gränssnitt står raderna tätare.
        bool low = GetViewport().GetVisibleRect().Size.Y < 680;
        rows.AddThemeConstantOverride("separation", low ? 6 : 12);
        if (Phone.IsOn)
        {
            var side = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
            side.AddThemeConstantOverride("separation", 20);
            place.AddChild(side.With(rows, after));
        }
        else place.AddChild(rows);

        rows.AddChild(Middle(Typeface.Text("Grannfejden 1958", low ? 34 : 42, Typeface.Cut.Bold, Light)));
        rows.AddChild(Middle(Typeface.Text("De medverkande", 18, Typeface.Cut.Italic, Dim)));
        var cast = new GridContainer { Columns = 2, SizeFlagsHorizontal = SizeFlags.ShrinkCenter, MouseFilter = MouseFilterEnum.Ignore };
        cast.AddThemeConstantOverride("h_separation", 22);
        cast.AddThemeConstantOverride("v_separation", low ? 0 : 3);
        foreach (var c in _credits.Where(c => c.Kind == "roll"))
        {
            var name = Typeface.Text(c.Title, 19, Typeface.Cut.Regular, Light);
            name.HorizontalAlignment = HorizontalAlignment.Right;
            // Lika breda spalter, så att mitten av skylten är mellan dem.
            name.CustomMinimumSize = new Vector2(Phone.IsOn ? 130 : 400, 0);
            var role = Typeface.Text(c.Text, 19, Typeface.Cut.Italic, Dim);
            role.CustomMinimumSize = new Vector2(Phone.IsOn ? 290 : 400, 0);
            cast.With(name, role);
        }
        rows.AddChild(cast);

        after.AddChild(Figures());
        foreach (var c in _credits.Where(c => c.Kind != "roll"))
        {
            var text = Typeface.Text(c.Text, c.Kind == "liten" ? 14 : 18, Typeface.Cut.Regular, c.Kind == "liten" ? Dim : Light);
            if (Phone.IsOn) text.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            Typeface.Lead(text, c.Kind == "liten" ? 14 : 18, c.Kind == "liten" ? 18 : 24);
            after.AddChild(Middle(text));
        }
        after.AddChild(Middle(Typeface.Text("Slut", low ? 24 : 30, Typeface.Cut.Bold, Light)));
    }

    private static Label Middle(Label label)
    {
        label.HorizontalAlignment = HorizontalAlignment.Center;
        label.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        return label;
    }

    private static HBoxContainer Figures()
    {
        var row = new HBoxContainer { SizeFlagsHorizontal = SizeFlags.ShrinkCenter, MouseFilter = MouseFilterEnum.Ignore };
        row.AddThemeConstantOverride("separation", 2);
        foreach (var who in Cast)
            row.AddChild(new TextureRect
            {
                Texture = TableArt.Piece(who), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, CustomMinimumSize = Phone.IsOn ? new Vector2(25, 35) : new Vector2(54, 76), MouseFilter = MouseFilterEnum.Ignore,
            });
        return row;
    }
}
