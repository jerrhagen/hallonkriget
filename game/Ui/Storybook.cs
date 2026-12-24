using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Hallonkriget.Game.View;
using Hallonkriget.Sim.Campaign;
using Hallonkriget.Sim.Data;

namespace Hallonkriget.Game.Ui;

/// <summary>
/// Kampanjen som berättelse, sida för sida: bilden före ett uppdrag, bilden och tidningen efter det, och epilogen med
/// eftertexterna. Ett klick, mellanslag eller Enter vänder blad och vänsterpilen går tillbaka; Escape eller Hoppa över
/// slår ihop boken. Vad som händer sedan bestämmer den som öppnade den (Spel.cs).
/// </summary>
public partial class Storybook : Node
{
    /// <summary>En sida är en skapare: den ritas först när man kommer till den, och om igen när man bläddrar tillbaka.</summary>
    private readonly List<Func<Control>> _pages;
    private readonly string _last;
    private readonly Control _place = new() { Name = "Uppslag" };

    /// <summary>Nere till höger på varje sida, så att man kan bläddra utan att flytta musen.</summary>
    private readonly HBoxContainer _buttons = new()
    {
        Name = "Knappar", AnchorLeft = 1, AnchorTop = 1, AnchorRight = 1, AnchorBottom = 1, OffsetLeft = -18, OffsetTop = -14, OffsetRight = -18, OffsetBottom = -14,
        GrowHorizontal = Control.GrowDirection.Begin, GrowVertical = Control.GrowDirection.Begin,
    };

    /// <summary>Så mycket av sidans högra kant knapparna tar.</summary>
    public const float ButtonsWide = 290;

    private readonly Button _next = MenuParts.Button("Vidare", 40), _skip = MenuParts.Button("Hoppa över", 40);
    private int _at;
    private double _shown;

    /// <summary>Den som just klickat sig hit ska inte råka klicka förbi sidan också.</summary>
    private const double Settle = 0.3;

    public event Action? Finished;

    /// <param name="last">Knappen på sista sidan: vart man kommer sedan.</param>
    public Storybook(IEnumerable<Func<Control>> pages, string last) => (_pages, _last) = (pages.ToList(), last);

    // ---- Sidorna ----

    public static Func<Control> Before(Mission m) => () => new StoryPage(m.Id + "_fore", m.Name, m.BeforeDate, m.Before);

    public static Func<Control> After(Mission m) => () => new StoryPage(m.Id + "_efter", m.After.Title, "", m.After.Text, HandOf(m.After.Kind));

    /// <summary>Hur den som har skrivit det skriver.</summary>
    private static Typeface.Cut HandOf(string kind) => kind switch
    {
        "dagbok" or "brev" or "almanacka" => Typeface.Cut.Hand,
        "rapport" => Typeface.Cut.Typed,
        _ => Typeface.Cut.Regular,
    };

    public static Func<Control> Paper(Mission m) => () => new NewspaperPage(m.Id, Newspaper.Value.Write(m.Id, CampaignLog.ResultOf(m), m.Neighbour is not null));

    public static IEnumerable<Func<Control>> Epilogue(CampaignDef campaign) => campaign.Epilogue
        .Select(d => (Func<Control>)(() => new StoryPage(d.Kind, d.Title, "", d.Text))).Append(() => new CreditsPage(campaign.Credits));

    /// <summary>Det som följer på ett klarat uppdrag. Efter det sista tar sommaren slut.</summary>
    public static IEnumerable<Func<Control>> Following(GameData data, Mission m)
    {
        var pages = new List<Func<Control>> { After(m), Paper(m) };
        if (m == data.Campaign.Missions[^1]) pages.AddRange(Epilogue(data.Campaign));
        return pages;
    }

    private static readonly Lazy<NewspaperWriter> Newspaper = new(() => new NewspaperWriter(GameFiles.ReadText("tidningen.json")));

    // ---- Boken ----

    public override void _Ready()
    {
        var layer = new CanvasLayer { Name = "Lager", Layer = 5 };
        AddChild(layer);
        var root = new Control { Theme = Style.Build() };
        root.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        root.GuiInput += e =>
        {
            if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left }) Turn(1);
        };
        layer.AddChild(root);
        // Papperet syns en kort stund medan nästa sida tonas in.
        var paper = new ColorRect { Color = Style.Paper, MouseFilter = Control.MouseFilterEnum.Ignore };
        paper.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        root.AddChild(paper);
        _place.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        _place.MouseFilter = Control.MouseFilterEnum.Ignore;
        root.AddChild(_place);

        _buttons.AddThemeConstantOverride("separation", 8);
        _next.CustomMinimumSize = new Vector2(132, 40);
        _skip.CustomMinimumSize = new Vector2(112, 40);
        root.AddChild(_buttons.With(_skip.OnPress(() => Finished?.Invoke()), _next.OnPress(() => Turn(1))));
        ShowPage();
        FadeIn();
        GetTree().Root.SizeChanged += ShowPage;
    }

    public override void _ExitTree() => GetTree().Root.SizeChanged -= ShowPage;

    private void Turn(int by)
    {
        if (_shown < Settle) return;
        if (_at + by >= _pages.Count)
        {
            Finished?.Invoke();
            return;
        }
        if (_at + by < 0) return;
        _at += by;
        _shown = 0;
        ShowPage();
        FadeIn();
    }

    /// <summary>Den nya sidan tonas in över en halv sekund. Knapparna ligger still. En skärmbild väntar inte på det.</summary>
    private void FadeIn()
    {
        if (Regi.Active) return;
        _place.Modulate = new Color(1, 1, 1, 0);
        CreateTween().TweenProperty(_place, "modulate:a", 1, 0.45);
    }

    private void ShowPage()
    {
        _place.Clear();
        var page = _pages[_at]();
        page.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        _place.AddChild(page);
        _next.Text = _at == _pages.Count - 1 ? _last : "Vidare";
        _skip.Visible = _at < _pages.Count - 1;
    }

    public override void _Process(double delta) => _shown += delta;

    public override void _UnhandledInput(InputEvent e)
    {
        if (e is not InputEventKey { Pressed: true, Echo: false } key) return;
        switch (key.Keycode)
        {
            case Key.Escape:
                Finished?.Invoke();
                break;
            case Key.Space or Key.Enter or Key.KpEnter or Key.Right or Key.Pagedown:
                Turn(1);
                break;
            case Key.Left or Key.Pageup or Key.Backspace:
                Turn(-1);
                break;
            default:
                return;
        }
        GetViewport().SetInputAsHandled();
    }
}

/// <summary>
/// En helsidesbild med sin text i sidfoten. Bilderna är 16:9 (art/berattelse/) och har det viktiga ovanför Floor;
/// bilden skjuts upp så att texten inte står på någons fötter.
/// </summary>
public partial class StoryPage : Control
{
    /// <summary>Så långt ner i bilden står någon, i delar av höjden, och så mycket av himlen får gärna försvinna.</summary>
    private const float Floor = 0.905f, MostSky = 0.16f;

    private const int TitleSize = 22, DateSize = 18;
    private const float Leading = 25, Widest = 940, Side = 40, Head = 29, Above = 18, Least = 122;

    private readonly string _picture, _title, _date, _text;
    private readonly Typeface.Cut _cut;

    public StoryPage(string picture, string title, string date, string text, Typeface.Cut cut = Typeface.Cut.Regular)
    {
        (_picture, _title, _date, _text, _cut) = (picture, title, date, text.Replace("\n\n", "\n"), cut);
        MouseFilter = MouseFilterEnum.Ignore;
        ClipContents = true;
    }

    /// <summary>Handstilen är smal och låg och skrivmaskinen bred: så här stora är de lika lätta att läsa.</summary>
    private int TextSize => _cut switch { Typeface.Cut.Hand => 24, Typeface.Cut.Typed => 17, _ => 20 };

    public override void _Ready()
    {
        var window = GetViewport().GetVisibleRect().Size;
        // Texten till vänster och knapparna till höger, mitt i fönstret om det är bredare än så.
        float width = Even(Mathf.Min(Widest, window.X - Storybook.ButtonsWide - Side)), left = Mathf.Max(Side, (window.X - Widest - Storybook.ButtonsWide) / 2);
        float text = Typeface.Height(_text, TextSize, Leading, width, _cut);
        float foot = Mathf.Max(Least, Above + Head + text + 16), top = window.Y - foot;

        var picture = HousePictures.For(this, $"res://art/berattelse/{_picture}.webp");
        // Så stor att den fyller fönstret. I ett mycket brett fönster ryms inte alla på höjden då: bilden får vara mindre,
        // med papper på sidorna. Är det lite som fattas går det mer himmel i stället.
        float fill = Mathf.Max(window.X / picture.GetWidth(), window.Y / picture.GetHeight()), fits = top / (picture.GetHeight() * (Floor - MostSky));
        bool narrower = fits < fill * 0.9f;
        var size = picture.GetSize() * (narrower ? fits : fill);
        float up = Mathf.Max(0, size.Y * Floor - top);
        AddChild(new TextureRect
        {
            Texture = picture, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, Size = size, Position = new Vector2((window.X - size.X) / 2, -up),
            MouseFilter = MouseFilterEnum.Ignore, TextureFilter = TextureFilterEnum.LinearWithMipmaps,
        });

        if (narrower)
            foreach (float x in new[] { (window.X - size.X) / 2 - 2, (window.X + size.X) / 2 })
                AddChild(new ColorRect { Color = Style.Ink, Position = new Vector2(x, 0), Size = new Vector2(2, top), MouseFilter = MouseFilterEnum.Ignore });

        // Sidfoten är panelens papper, och av dess kanter syns bara den övre.
        var paper = new Panel { Position = new Vector2(-24, top), Size = new Vector2(window.X + 48, foot + 30), MouseFilter = MouseFilterEnum.Ignore };
        paper.AddThemeStyleboxOverride("panel", Style.Nine("panel"));
        AddChild(paper);

        // Rubriken och datumet står på samma linje.
        float line = top + Above + 16;
        float wide = Typeface.Font(Typeface.Cut.Bold).GetStringSize(_title, HorizontalAlignment.Left, -1, TitleSize).X;
        AddChild(OnLine(_title, TitleSize, Typeface.Cut.Bold, Style.Ink, left, line));
        AddChild(OnLine(_date, DateSize, Typeface.Cut.Italic, Style.Faded, left + wide + 12, line));
        AddChild(Typeface.Set(_text, TextSize, Leading, new Rect2(left, top + Above + Head, width, text), _cut));
    }

    /// <summary>
    /// Den bredd, inte bredare än widest, som ger lika många rader men inga stycken som slutar med ett ensamt ord.
    /// </summary>
    private float Even(float widest)
    {
        var parts = _text.Split('\n');
        // Antalet rader, och hur lång den kortaste slutraden är bland stycken som bryts.
        (int Lines, float Shortest) Break(float width)
        {
            var (lines, shortest) = (0, width);
            foreach (string part in parts)
            {
                using var set = new TextParagraph { Width = width };
                set.AddString(part, Typeface.Font(_cut), TextSize);
                int count = set.GetLineCount();
                lines += count;
                if (count > 1) shortest = Mathf.Min(shortest, set.GetLineWidth(count - 1));
            }
            return (lines, shortest);
        }

        const float enough = 170;
        var most = Break(widest);
        float best = widest, longest = most.Shortest;
        for (float width = widest - 10; width > widest * 0.8f && longest < enough; width -= 10)
        {
            var tried = Break(width);
            if (tried.Lines > most.Lines) break;
            if (tried.Shortest > longest) (best, longest) = (width, tried.Shortest);
        }
        return best;
    }

    private static Label OnLine(string text, int size, Typeface.Cut cut, Color color, float x, float y)
    {
        var label = Typeface.Text(text, size, cut, color);
        label.Position = new Vector2(x, y - Typeface.Font(cut).GetAscent(size));
        return label;
    }
}
