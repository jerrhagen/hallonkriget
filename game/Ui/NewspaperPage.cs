using System.Linq;
using System.Text.Json;
using Godot;
using Hallonkriget.Game.View;

namespace Hallonkriget.Game.Ui;

/// <summary>
/// Tre Socknars Allehanda på köksbordet: förstasidan med rubriken, pressfotot, notisen, insändaren, vädret och
/// småannonserna. Papperet och fotona ritas av art/berattelse/tidning.py, texterna skrivs av NewspaperWriter.
/// Arket har fasta mått och krymper som en bild när fönstret är litet. På en telefon rullar det i stället.
/// </summary>
public partial class NewspaperPage : Control
{
    private static readonly Vector2 Sheet, Photo;
    private static readonly Color Ink = new("241d17"), Grey = new("574c40");

    private readonly string _mission;
    private readonly FrontPage _page;
    private Control? _paper;

    // Spalterna: fotot och insändaren till vänster, notisen och vädret i mitten, annonserna till höger.
    private const float Left = 38, Right = 970, Top = 126, Bottom = 650;
    private const float Middle = 494, MiddleEnd = 694, Adverts = 716;

    static NewspaperPage()
    {
        using var doc = JsonDocument.Parse(FileAccess.GetFileAsString("res://art/berattelse/tidning.json"));
        Vector2 Pair(string name) => new(doc.RootElement.GetProperty(name)[0].GetSingle(), doc.RootElement.GetProperty(name)[1].GetSingle());
        (Sheet, Photo) = (Pair("ark"), Pair("foto"));
    }

    public NewspaperPage(string mission, FrontPage page)
    {
        (_mission, _page) = (mission, page);
        MouseFilter = MouseFilterEnum.Ignore;
        ClipContents = true;
        TextureFilter = TextureFilterEnum.LinearWithMipmaps;
    }

    public override void _Ready()
    {
        var window = GetViewport().GetVisibleRect().Size;
        var board = TableArt.Load(this, "kartbord_bord");
        // På en telefon behövs två bord i bredd. De går omlott, annars syns skarven som ett ljust streck.
        for (float x = 0; x < window.X; x += TableArt.Board.X * window.Y / TableArt.Board.Y - (Phone.IsOn ? 1 : 0))
            AddChild(Picture(board, new Rect2(x, 0, TableArt.Board * window.Y / TableArt.Board.Y)));

        if (Phone.IsOn)
        {
            AddRolling(window);
            return;
        }
        // Till höger om arket är det plats för knapparna när fönstret är brett, annars under det.
        float scale = Mathf.Min((window.Y - 24) / Sheet.Y, (window.X - 170) / Sheet.X);
        var sheet = new Control { Size = Sheet, Scale = Vector2.One * scale, MouseFilter = MouseFilterEnum.Ignore };
        sheet.Position = new Vector2(Mathf.Max(12, Mathf.Min((window.X - Sheet.X * scale) / 2, window.X - 158 - Sheet.X * scale)), (window.Y - Sheet.Y * scale) / 2);
        AddChild(_paper = sheet);
        sheet.AddChild(Picture(HousePictures.For(this, "res://art/berattelse/tidning_ark.webp"), new Rect2(Vector2.Zero, Sheet)));
        Fill(sheet);
    }

    /// <summary>
    /// På telefonen är arket så brett som skärmen är bredvid kameran, annars går det inte att läsa, och rullar under fingret. Knappen har
    /// en egen rad under, som på berättelsens sidor, så att den aldrig ligger över en annons.
    /// </summary>
    private void AddRolling(Vector2 window)
    {
        const float air = 12, bar = 16;
        float room = window.X - Phone.Left - Phone.Right - bar, scale = (room - 2 * air) / Sheet.X;
        var scroll = new ScrollContainer
        {
            Position = new Vector2(Phone.Left, 0), Size = new Vector2(room + bar, window.Y - StoryPage.Row), HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
            MouseFilter = MouseFilterEnum.Pass,
        };
        var table = new Control { CustomMinimumSize = new Vector2(room, Sheet.Y * scale + 2 * air), MouseFilter = MouseFilterEnum.Ignore };
        AddChild(scroll.With(table));
        table.AddChild(_paper = new Control { Size = Sheet, Scale = Vector2.One * scale, Position = new Vector2(air, air), MouseFilter = MouseFilterEnum.Ignore });
        _paper.AddChild(Picture(HousePictures.For(this, "res://art/berattelse/tidning_ark.webp"), new Rect2(Vector2.Zero, Sheet)));
        Fill(_paper);
        AddChild(StoryPage.Foot(window, StoryPage.Row));
    }

    /// <summary>Den läggs på köksbordet när bladet före har vänts halvvägs.</summary>
    public void Lay()
    {
        if (_paper is { } paper) PaperLay.On(paper, new Vector2(46, 90), -0.07f, wait: 0.20);
    }

    private static TextureRect Picture(Texture2D texture, Rect2 at) => new()
    {
        Texture = texture, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, Position = at.Position, Size = at.Size, MouseFilter = MouseFilterEnum.Ignore,
    };

    private void Fill(Control sheet)
    {
        void Rule(float x, float y, float width, float thick = 1) => sheet.AddChild(new ColorRect { Color = Ink, Position = new Vector2(x, y), Size = new Vector2(width, thick), MouseFilter = MouseFilterEnum.Ignore });
        void Upright(float x, float y, float height) => sheet.AddChild(new ColorRect { Color = new Color(Ink, 0.55f), Position = new Vector2(x, y), Size = new Vector2(1, height), MouseFilter = MouseFilterEnum.Ignore });
        void Put(string text, int size, float leading, Rect2 at, Typeface.Cut cut = Typeface.Cut.Regular, HorizontalAlignment align = HorizontalAlignment.Left, Color? color = null) =>
            sheet.AddChild(Typeface.Set(text, size, leading, at, cut, align, color ?? Ink));
        const HorizontalAlignment center = HorizontalAlignment.Center;
        const float wide = Right - Left;

        // Tidningshuvudet.
        Put(_page.Name, 46, 50, new Rect2(Left, 18, wide, 56), Typeface.Cut.Bold, center);
        Rule(Left, 78, wide, 2);
        Put(_page.Date, 14, 18, new Rect2(Left, 81, 260, 20));
        Put(_page.Motto, 14, 18, new Rect2(Left, 81, wide, 20), Typeface.Cut.Italic, center, Grey);
        Put($"N:r {_page.Number}. Pris {_page.Price}", 14, 18, new Rect2(Right - 260, 81, 260, 20), align: HorizontalAlignment.Right);
        Rule(Left, 103, wide);
        Rule(Left, 106, wide);

        // Rubriken går över fotot och notisen, så stor den får plats.
        int size = 46;
        while (Typeface.Font(Typeface.Cut.Bold).GetStringSize(_page.Headline, HorizontalAlignment.Left, -1, size).X > MiddleEnd - Left) size--;
        Put(_page.Headline, size, 50, new Rect2(Left, Top - 15 + (46 - size) / 2f, MiddleEnd - Left, 54), Typeface.Cut.Bold);

        const float photo = Top + 52;
        sheet.AddChild(Picture(HousePictures.For(this, $"res://art/berattelse/tidning_{_mission}.webp"), new Rect2(new Vector2(Left, photo), Photo)));
        float under = photo + Photo.Y + 6;
        Put(_page.Caption, 15, 18, new Rect2(Left, under, Photo.X, 40), Typeface.Cut.Italic, color: Grey);
        // Notisens stycken dras in som i en tidning.
        Put(string.Join("\n", _page.Story.Select((s, i) => i == 0 ? s : "\u2003" + s)), 18, 22, new Rect2(Middle, photo - 4, MiddleEnd - Middle, 330));

        // Nedre halvan.
        const float lower = 520;
        Rule(Left, lower, Photo.X);
        Put("Ordet är fritt", 20, 24, new Rect2(Left, lower + 6, Photo.X, 26), Typeface.Cut.Bold);
        Put($"{_page.Letter}", 16, 20, new Rect2(Left, lower + 33, Photo.X, 84));
        float letter = Typeface.Height(_page.Letter, 16, 20, Photo.X);
        Put(_page.Signed, 16, 20, new Rect2(Left, lower + 33 + letter, Photo.X, 22), Typeface.Cut.Italic, HorizontalAlignment.Right);
        Rule(Middle, lower + 30, MiddleEnd - Middle);
        Put("Vädret", 20, 24, new Rect2(Middle, lower + 36, MiddleEnd - Middle, 26), Typeface.Cut.Bold);
        Put(_page.Weather, 14, 19, new Rect2(Middle, lower + 62, MiddleEnd - Middle, 66), Typeface.Cut.Typed);

        // Annonsspalten: fyra lika höga rutor.
        Upright((MiddleEnd + Adverts) / 2, Top - 4, Bottom - Top);
        Put("Småannonser", 24, 28, new Rect2(Adverts, Top - 6, Right - Adverts, 32), Typeface.Cut.Bold, center);
        const float first = Top + 30;
        float tall = (Bottom - 4 - first) / _page.Adverts.Length;
        for (int i = 0; i < _page.Adverts.Length; i++)
        {
            float y = first + i * tall;
            Rule(Adverts, y, Right - Adverts);
            // Luften hamnar lika över och under.
            float text = Typeface.Height(_page.Adverts[i].Text, 16, 20, Right - Adverts - 8), all = 24 + text;
            float at = y + (tall - all) / 2;
            Put(_page.Adverts[i].Title.ToUpper(), 16, 20, new Rect2(Adverts, at, Right - Adverts, 22), Typeface.Cut.Bold, center);
            Put(_page.Adverts[i].Text, 16, 20, new Rect2(Adverts + 4, at + 23, Right - Adverts - 8, text + 4), align: center);
        }
    }
}
