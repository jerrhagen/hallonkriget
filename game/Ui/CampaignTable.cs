using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Campaign;
using Hallonkriget.Sim.Data;

namespace Hallonkriget.Game.Ui;

/// <summary>
/// Kartbordet, kampanjens meny: kartan på köksbordet med sommarens väg i blyerts, en knappnål för varje klarat uppdrag
/// och ett rött snöre mellan dem, och träpjäserna där kriget har ställt dem. Till höger ligger bladet med det valda
/// uppdraget: uppgiften, målen, vad som är nytt, och för det som är klarat sidorna att läsa om. Bilderna kommer från
/// art/ui/kartbord.py och art/berattelse/pjaser.py, texterna ur uppdragens filer och pjäsernas platser ur kampanj.json.
/// </summary>
public partial class CampaignTable : Node
{
    private const float SheetWidth = 412, Margin = 14;

    private readonly GameData _data;
    private readonly string _after, _at;
    private readonly VBoxContainer _rows = new();
    private readonly PanelContainer _sheet = new() { Name = "Blad", AnchorLeft = 1, AnchorRight = 1, AnchorBottom = 1, OffsetTop = Margin, OffsetBottom = -Margin };
    private TableView _view = null!;
    private Mission _chosen = null!;

    public event Action<Mission>? StartRequested;
    public event Action? MenuRequested;

    /// <summary>Sidor ur berättelsen att läsa om, och uppdraget de hör till.</summary>
    public event Action<Mission, IEnumerable<Func<Control>>>? ReadRequested;

    /// <summary>
    /// after är uppdraget man kommer från. Var det just det som klarades flyttas pjäserna dit de ska stå inför nästa.
    /// at är uppdraget bladet ska visa, om man bara har varit borta och läst.
    /// </summary>
    public CampaignTable(GameData data, string after = "", string at = "") => (_data, _after, _at) = (data, after, at);

    public override void _Ready()
    {
        Phone.Measure(GetViewport());
        var layer = new CanvasLayer { Name = "Lager", Layer = 5 };
        AddChild(layer);
        var root = new Control { Theme = Style.Build() };
        root.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        layer.AddChild(root);

        var came = _data.Campaign.Find(_after);
        var next = CampaignProgress.Next(_data);
        // Den som inte klarade uppdraget står kvar vid det.
        _chosen = _data.Campaign.Find(_at) ?? (came is not null && !CampaignProgress.IsDone(came) ? came : next ?? _data.Campaign.Missions[^1]);
        _view = new TableView(_data, came is not null && CampaignProgress.IsDone(came) ? came : null) { Name = "Bord" };
        _view.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        _view.Chosen = _chosen;
        _view.Picked += m => { _chosen = m; ShowMission(); };
        root.AddChild(_view);

        root.AddChild(_sheet);
        _rows.AddThemeConstantOverride("separation", 10);
        _sheet.AddChild(_rows);
        PlaceSheet();
        SetProcess(Phone.IsOn);

        ShowMission();
        GetTree().Root.SizeChanged += ForgetIcons;
    }

    /// <summary>Bladet ligger till höger, och på en telefon håller det sig undan för kameran när den är åt det hållet.</summary>
    private void PlaceSheet()
    {
        (_sheet.OffsetLeft, _sheet.OffsetRight) = (-SheetWidth - Margin - Phone.Right, -Margin - Phone.Right);
        _view.RightEdge = SheetWidth + Margin + Phone.Right;
        _view.QueueRedraw();
    }

    /// <summary>Bara på en telefon: kameran byter sida när man vänder på den.</summary>
    public override void _Process(double delta)
    {
        if (Phone.Measure(GetViewport())) PlaceSheet();
    }

    public override void _ExitTree() => GetTree().Root.SizeChanged -= ForgetIcons;

    /// <summary>En egen metod: det är likadant i huvudmenyn, och de två avlöser varandra i samma bildruta.</summary>
    private void ForgetIcons() => Icons.Forget();

    // ---- Bladet ----

    private void ShowMission()
    {
        const float width = SheetWidth - 54;
        var m = _chosen;
        bool done = CampaignProgress.IsDone(m);
        _view.Chosen = m;
        _rows.Clear();
        var head = new VBoxContainer();
        head.AddThemeConstantOverride("separation", 0);
        _rows.AddChild(head.With(Style.Title($"{m.Number}. {m.Name}"), Style.Small(m.Date)));

        var body = new VBoxContainer().Fill();
        body.AddThemeConstantOverride("separation", 12);
        body.AddChild(Style.Wrapped(Style.Tale(m.Order), width));
        body.AddChild(Style.Divider());
        var goals = new VBoxContainer();
        goals.AddThemeConstantOverride("separation", 3);
        foreach (var g in m.Goals) goals.AddChild(Line(Goals.Picture(_data, g, 30), g.Text));
        if (m.TimeLimit > 0) goals.AddChild(Line(new IconView(Icons.Symbol("klocka"), 28), $"{m.TimeLimit / (60 * GameState.TicksPerSecond)} minuter"));
        body.AddChild(goals);

        body.With(Style.Divider(), Style.Heading("Nytt"));
        var news = new GridContainer { Columns = 2 };
        news.AddThemeConstantOverride("h_separation", 10);
        news.AddThemeConstantOverride("v_separation", 4);
        foreach (int b in m.NewBuildings)
        {
            var def = _data.Buildings[b];
            news.AddChild(New(new IconView((def.IsWall ? null : Icons.House(def, Faction.Torpet)) ?? Icons.Symbol(def.Id), 38), def.Name, width));
        }
        if (m.Gravel && !_data.Campaign.Missions.Any(o => o.Number < m.Number && o.Gravel)) news.AddChild(New(new IconView(Icons.Symbol("grusvag"), 38), "Grusväg", width));
        foreach (int u in m.NewUnits) news.AddChild(New(Icons.Unit(_data, _data.Units[u], Faction.Torpet, 38), Catalog.UnitName(_data.Units[u], Faction.Torpet), width));
        body.AddChild(news);

        var scroll = new ScrollContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        _rows.AddChild(scroll.Rolling(body));

        if (done) _rows.AddChild(ReadAgain(m));
        var buttons = new HBoxContainer();
        buttons.AddThemeConstantOverride("separation", 8);
        var go = Wide(done ? "Spela igen" : "Börja", () => StartRequested?.Invoke(m), 44);
        go.ThemeTypeVariation = Style.MenuButton;
        _rows.AddChild(buttons.With(Wide("Till huvudmenyn", () => MenuRequested?.Invoke(), 44), go));
    }

    /// <summary>Det som är klarat går att läsa om: bilden före, bilden efter och tidningen, och efter det sista slutet.</summary>
    private VBoxContainer ReadAgain(Mission m)
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 6);
        void Add(string text, Func<IEnumerable<Func<Control>>> pages) => row.AddChild(Wide(text, () => ReadRequested?.Invoke(m, pages())));
        Add("Före", () => new[] { Storybook.Before(m) });
        Add("Efter", () => new[] { Storybook.After(m) });
        Add("Tidningen", () => new[] { Storybook.Paper(m) });
        if (m == _data.Campaign.Missions[^1]) Add("Slutet", () => Storybook.Epilogue(_data.Campaign));
        var rows = new VBoxContainer();
        return rows.With(Style.Small("Läs igen"), row);
    }

    private static Button Wide(string text, Action press, float height = 36) => MenuParts.Button(text, Phone.IsOn ? PhoneSheet.Key : height).Fill().OnPress(press);

    private static HBoxContainer Line(Control icon, string text)
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 10);
        return row.With(icon, Style.Text(text));
    }

    private static Control New(Control icon, string name, float width)
    {
        var row = Line(icon, name);
        row.CustomMinimumSize = new Vector2(width / 2 - 8, 40);
        return row;
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (e is InputEventKey { Pressed: true, Keycode: Key.Escape }) MenuRequested?.Invoke();
    }
}

/// <summary>Bordet med kartan, sommarens väg, nålarna, snöret och träpjäserna. Ett klick på en nål väljer uppdraget.</summary>
public partial class TableView : Control
{
    private const float PinReach = 26;

    /// <summary>När pjäserna börjar flyttas, hur länge en flytt varar och hur långt efter varandra de börjar, i sekunder.</summary>
    private const float Pause = 0.7f, Move = 1.1f, Apart = 0.22f;

    private readonly GameData _data;
    private readonly IReadOnlyList<Mission> _missions;
    private readonly Texture2D _board, _map, _cup, _pencil, _pin;

    /// <summary>En pjäs på väg: From är null om den just ställs dit, To om den tas bort.</summary>
    private sealed record Moving(Texture2D Picture, Vector2? From, Vector2? To, int Turn);

    private readonly List<Moving> _pieces;
    private readonly bool _moves;
    private Mission? _hover;
    private Mission _chosen = null!;
    private float _clock;

    /// <summary>Så mycket av bordet till höger täcks av bladet.</summary>
    public float RightEdge { get; set; }

    public event Action<Mission>? Picked;

    public TableView(GameData data, Mission? from)
    {
        (_data, _missions) = (data, data.Campaign.Missions);
        Texture2D Art(string name) => TableArt.Load(this, "kartbord_" + name);
        (_board, _map, _cup, _pencil, _pin) = (Art("bord"), Art("karta"), Art("kopp"), Art("penna"), Art("nal"));
        TextureFilter = TextureFilterEnum.LinearWithMipmaps;

        // Pjäserna står som inför uppdraget på tur. De flyttas bara när det var det senaste som just klarades:
        // den som spelar om ett gammalt ändrar inte kriget.
        int step = CampaignProgress.Next(data)?.Number - 1 ?? _missions.Count;
        _moves = from is not null && from.Number == step;
        _pieces = Moves(data.Campaign.Table[_moves ? step - 1 : step], data.Campaign.Table[step]);
    }

    private static List<Moving> Moves(TablePiece[] before, TablePiece[] now)
    {
        static Vector2? At(TablePiece[] pieces, string name) => Array.Find(pieces, p => p.Name == name) is { } p ? new Vector2(p.At.X, p.At.Y) / 1000 : null;
        var moves = new List<Moving>();
        int turn = 0;
        // Först tas det bort som ska bort, sedan flyttas resten och det nya ställs ner.
        foreach (string name in before.Select(p => p.Name).Union(now.Select(p => p.Name)).OrderBy(n => At(now, n) is not null).ThenBy(n => At(before, n) is null))
        {
            var (from, to) = (At(before, name), At(now, name));
            moves.Add(new Moving(TableArt.Piece(name), from, to, from == to ? 0 : turn++));
        }
        return moves;
    }

    public Mission Chosen
    {
        set
        {
            _chosen = value;
            QueueRedraw();
        }
    }

    // ---- Var allt ligger ----

    private float Fit => Mathf.Min((Size.X - RightEdge - 24) / TableArt.Map.X, (Size.Y - 30) / TableArt.Map.Y);

    private Vector2 Corner => new Vector2(Size.X - RightEdge, Size.Y) / 2 - TableArt.Map * Fit / 2;

    /// <summary>En plats på pappret, från 0 till 1 åt båda hållen.</summary>
    private Vector2 OnPaper(Vector2 at) => Corner + (TableArt.Paper.Position + TableArt.Paper.Size * at) * Fit;

    private Vector2 PinAt(Mission m) => OnPaper(new Vector2(m.Pin.X, m.Pin.Y) / 1000);

    private bool IsOpen(Mission m) => CampaignProgress.IsOpen(_data, m);

    // ---- Musen ----

    private Mission? Under(Vector2 at) => _missions.Where(IsOpen).Select(m => (Mission: m, Far: Math.Min(at.DistanceTo(PinAt(m)), at.DistanceTo(PinAt(m) + new Vector2(14, -23) * Fit))))
        .Where(x => x.Far < PinReach).OrderBy(x => x.Far).Select(x => x.Mission).FirstOrDefault();

    public override void _GuiInput(InputEvent e)
    {
        if (e is InputEventMouseMotion motion && Under(motion.Position) is var over && over != _hover)
        {
            _hover = over;
            MouseDefaultCursorShape = over is null ? CursorShape.Arrow : CursorShape.PointingHand;
            QueueRedraw();
        }
        if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } click && Under(click.Position) is { } hit) Picked?.Invoke(hit);
    }

    public override void _Process(double delta)
    {
        if (!_moves || _clock > Pause + Move + Apart * _pieces.Count) return;
        _clock += Math.Min((float)delta, 0.05f);
        QueueRedraw();
    }

    // ---- Bilden ----

    public override void _Draw()
    {
        // Bordet upprepar sig i sidled och är lika högt som fönstret.
        float tall = Mathf.Max(1, Size.Y / TableArt.Board.Y);
        for (float x = 0; x < Size.X; x += TableArt.Board.X * tall)
            DrawTextureRect(_board, new Rect2(x, 0, TableArt.Board * tall), false);
        Place(_map, Corner, TableArt.Map);
        Place(_pencil, Corner + new Vector2(38, 545) * Fit, new Vector2(190, 60));
        Place(_cup, Corner + new Vector2(652, 478) * Fit, new Vector2(170, 170));

        var done = _missions.Where(CampaignProgress.IsDone).ToList();
        DrawSummer(done.Count);
        foreach (var m in _missions) if (!CampaignProgress.IsDone(m)) DrawRing(m);
        for (int i = 1; i < done.Count; i++) DrawThread(PinAt(done[i - 1]), PinAt(done[i]));
        foreach (var m in done) Place(_pin, PinAt(m) - TableArt.Needle * Fit, new Vector2(40, 44));
        foreach (var m in _missions) DrawDate(m);
        DrawPieces();
        if (_hover is { } h) DrawTag(h);
    }

    private void Place(Texture2D picture, Vector2 at, Vector2 size) => DrawTextureRect(picture, new Rect2(at, size * Fit), false);

    /// <summary>Det som inte är gjort är en ring med blyerts och en siffra, och det valda en i rött.</summary>
    private void DrawRing(Mission m)
    {
        bool open = IsOpen(m);
        var ink = m == _chosen ? Style.Red : new Color(Style.Ink, open ? 0.9f : 0.4f);
        var at = PinAt(m);
        DrawCircle(at, 13 * Fit, new Color(Style.Paper, 0.85f));
        DrawArc(at, 13 * Fit, 0.3f, 6.45f, 28, ink, (open ? 2.4f : 1.4f) * Fit, true);
        Number(m, at, ink);
    }

    private void Number(Mission m, Vector2 at, Color color)
    {
        const int size = Style.HandSize - 2;
        var font = GetThemeFont("font", Style.Hand);
        string text = m.Number.ToString();
        float width = font.GetStringSize(text, HorizontalAlignment.Left, -1, size).X;
        DrawString(font, at + new Vector2(-width / 2, size * 0.3f), text, HorizontalAlignment.Left, -1, size, color);
    }

    /// <summary>Snöret hänger lite mellan nålarna.</summary>
    private void DrawThread(Vector2 a, Vector2 b)
    {
        // Det sitter där nålen går ner i kartan.
        var up = new Vector2(3, -5) * Fit;
        (a, b) = (a + up, b + up);
        var middle = (a + b) / 2 + new Vector2(0, 10 + a.DistanceTo(b) * 0.04f) * Fit;
        var line = new Vector2[21];
        for (int i = 0; i < line.Length; i++)
        {
            float t = i / 20f;
            line[i] = a.Lerp(middle, t).Lerp(middle.Lerp(b, t), t);
        }
        DrawPolyline(line.Select(p => p + new Vector2(2, 3) * Fit).ToArray(), new Color(Style.Ink, 0.25f), 3 * Fit, true);
        DrawPolyline(line, Style.Ink, 3.6f * Fit, true);
        DrawPolyline(line, new Color("b4473a"), 2 * Fit, true);
    }

    /// <summary>Vägen genom resten av sommaren: ett streckat blyertsstreck från den sista nålen genom platserna som är kvar.</summary>
    private void DrawSummer(int done)
    {
        if (done >= _missions.Count) return;
        var at = _missions.Select(PinAt).ToArray();
        var line = new List<Vector2>();
        for (int i = Math.Max(1, done); i < at.Length; i++)
            for (int k = 0; k < 24; k++)
                line.Add(at[i - 1].CubicInterpolate(at[i], at[Math.Max(0, i - 2)], at[Math.Min(at.Length - 1, i + 1)], k / 24f));
        line.Add(at[^1]);

        // Strecken mäts längs kurvan, så att de är lika långa överallt.
        float dash = 9 * Fit, gap = 6 * Fit, left = dash;
        bool on = true;
        var stroke = new List<Vector2> { line[0] };
        for (int i = 1; i < line.Count; i++)
        {
            var from = line[i - 1];
            while (from.DistanceTo(line[i]) is var far && far > left)
            {
                from = from.MoveToward(line[i], left);
                stroke.Add(from);
                if (on) DrawPolyline(stroke.ToArray(), new Color(Style.Ink, 0.5f), 1.7f * Fit, true);
                stroke = new List<Vector2> { from };
                on = !on;
                left = on ? dash : gap;
            }
            left -= from.DistanceTo(line[i]);
            stroke.Add(line[i]);
        }
    }

    /// <summary>Datumet, på en liten lapp under nålen.</summary>
    private void DrawDate(Mission m)
    {
        const int size = 18;
        var font = Typeface.Font(Typeface.Cut.Hand);
        string text = ShortDate(m.Date);
        float width = font.GetStringSize(text, HorizontalAlignment.Left, -1, size).X;
        var at = PinAt(m) + new Vector2(-width / 2 - 5, 17 * Fit);
        var slip = new Rect2(at.Round(), new Vector2(width + 10, 18));
        bool open = IsOpen(m);
        DrawRect(slip, open ? Style.PaperLight : new Color("ecdfbf"));
        // Den valda är inringad i rött, eller har en röd lapp när ringen är utbytt mot en nål.
        if (m == _chosen && CampaignProgress.IsDone(m)) DrawRect(slip.Grow(1), Style.Red, false, 2);
        else DrawRect(slip, new Color(Style.Ink, open ? 0.7f : 0.35f), false, 1);
        DrawString(font, slip.Position + new Vector2(5, 14), text, HorizontalAlignment.Left, -1, size, new Color(Style.Ink, open ? 1 : 0.7f));
    }

    /// <summary>"Lördagen den 9 augusti 1958" blir "9/8".</summary>
    private static string ShortDate(string date)
    {
        string[] months = { "januari", "februari", "mars", "april", "maj", "juni", "juli", "augusti", "september", "oktober", "november", "december" };
        var words = date.Split(' ');
        int month = Array.FindIndex(words, w => months.Contains(w));
        return month < 1 ? "" : $"{words[month - 1]}/{Array.IndexOf(months, words[month]) + 1}";
    }

    private void DrawPieces()
    {
        // De som står närmast ritas sist.
        foreach (var (picture, at, lift, alpha) in _pieces.Select(Now).OrderBy(p => p.At.Y))
            if (alpha > 0) DrawTextureRect(picture, new Rect2(at - (TableArt.Foot + new Vector2(0, lift)) * Fit, new Vector2(54, 76) * Fit), false, new Color(1, 1, 1, alpha));
    }

    /// <summary>
    /// Var en pjäs är just nu. De flyttas i små hopp, en efter en, som när någon ställer om dem med handen. En ny
    /// sätts ner uppifrån och en gammal lyfts bort.
    /// </summary>
    private (Texture2D Picture, Vector2 At, float Lift, float Alpha) Now(Moving p)
    {
        float t = _moves ? Mathf.SmoothStep(0, 1, Mathf.Clamp((_clock - Pause - p.Turn * Apart) / Move, 0, 1)) : 1;
        if (p.To is not { } to) return (p.Picture, OnPaper(p.From!.Value), t * 46, 1 - t);
        if (p.From is not { } from) return (p.Picture, OnPaper(to), (1 - t) * 46, t);
        int hops = Math.Max(1, Mathf.RoundToInt(from.DistanceTo(to) * 9));
        return (p.Picture, OnPaper(from.Lerp(to, t)), from == to ? 0 : Mathf.Abs(Mathf.Sin(t * Mathf.Pi * hops)) * 12, 1);
    }

    /// <summary>En lapp med namnet vid den nål man pekar på.</summary>
    private void DrawTag(Mission m)
    {
        const int size = Style.HandSize;
        var font = GetThemeFont("font", Style.Hand);
        string text = $"{m.Number}. {m.Name}";
        var box = Style.Nine("pratbubbla");
        var wide = new Vector2(font.GetStringSize(text, HorizontalAlignment.Left, -1, size).X + 26, 34);
        var at = PinAt(m) + new Vector2(-wide.X / 2, 18 * Fit);
        at.X = Mathf.Clamp(at.X, 6, Size.X - RightEdge - wide.X - 6);
        DrawStyleBox(box, new Rect2(at, wide));
        DrawString(font, at + new Vector2(13, 24), text, HorizontalAlignment.Left, -1, size, Style.Ink);
    }
}
