using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Campaign;
using Hallonkriget.Sim.Data;

namespace Hallonkriget.Game.Ui;

/// <summary>
/// Kartbordet, kampanjens meny: kartan på köksbordet med en knappnål för varje klarat uppdrag och ett snöre mellan
/// dem, och träfigurerna vid det som står på tur. Till höger ligger bladet med det valda uppdraget: läget, målen och
/// vad som är nytt. Bilderna kommer från art/ui/kartbord.py, texterna ur uppdragens filer.
/// </summary>
public partial class CampaignTable : Node
{
    private const float SheetWidth = 412, Margin = 14;

    private readonly GameData _data;
    private readonly string _after;
    private readonly VBoxContainer _rows = new();
    private readonly CenterContainer _over = new() { Visible = false };
    private TableView _view = null!;
    private Mission _chosen = null!;

    public event Action<string>? StartRequested;
    public event Action? MenuRequested;

    /// <summary>after är uppdraget man kommer från. Är det klarat går träfigurerna därifrån till nästa.</summary>
    public CampaignTable(GameData data, string after = "") => (_data, _after) = (data, after);

    public override void _Ready()
    {
        var layer = new CanvasLayer { Name = "Lager", Layer = 5 };
        AddChild(layer);
        var root = new Control { Theme = Style.Build() };
        root.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        layer.AddChild(root);

        var came = _data.Campaign.Find(_after);
        var next = CampaignProgress.Next(_data);
        // Den som inte klarade uppdraget står kvar vid det.
        _chosen = came is not null && !CampaignProgress.IsDone(came) ? came : next ?? _data.Campaign.Missions[^1];
        _view = new TableView(_data, came is not null && CampaignProgress.IsDone(came) ? came : null) { Name = "Bord", RightEdge = SheetWidth + Margin };
        _view.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        _view.Chosen = _chosen;
        _view.Picked += m => { _chosen = m; ShowMission(); };
        root.AddChild(_view);

        var sheet = new PanelContainer
        {
            Name = "Blad", AnchorLeft = 1, AnchorRight = 1, AnchorBottom = 1,
            OffsetLeft = -SheetWidth - Margin, OffsetRight = -Margin, OffsetTop = Margin, OffsetBottom = -Margin,
        };
        root.AddChild(sheet);
        _rows.AddThemeConstantOverride("separation", 10);
        sheet.AddChild(_rows);

        _over.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        _over.MouseFilter = Control.MouseFilterEnum.Stop;
        root.AddChild(_over);
        ShowMission();
        GetTree().Root.SizeChanged += ForgetIcons;

        // Efter det sista uppdraget kommer skördefesten av sig själv.
        if (came is not null && next is null && came == _data.Campaign.Missions[^1]) ShowEpilogue();
    }

    public override void _ExitTree() => GetTree().Root.SizeChanged -= ForgetIcons;

    /// <summary>En egen metod: huvudmenyn kopplar in Icons.Forget själv, och de två avlöser varandra i samma bildruta.</summary>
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
        var story = new VBoxContainer();
        story.AddThemeConstantOverride("separation", 9);
        foreach (string part in m.Before.Split("\n\n")) story.AddChild(Style.Wrapped(Style.Tale(part, 17), width));
        body.AddChild(story);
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

        var extra = new HBoxContainer();
        extra.AddThemeConstantOverride("separation", 8);
        if (done) extra.AddChild(Wide("Vad som hände sedan", () => ShowPaper(m)));
        if (done && m == _data.Campaign.Missions[^1]) extra.AddChild(Wide("Skördefesten", ShowEpilogue));
        if (done) _rows.AddChild(extra);
        var buttons = new HBoxContainer();
        buttons.AddThemeConstantOverride("separation", 8);
        var go = Wide(done ? "Spela igen" : "Börja", () => StartRequested?.Invoke(m.Id), 44);
        go.ThemeTypeVariation = Style.MenuButton;
        _rows.AddChild(buttons.With(Wide("Till huvudmenyn", () => MenuRequested?.Invoke(), 44), go));
    }

    private static Button Wide(string text, Action press, float height = 36) => MenuParts.Button(text, height).Fill().OnPress(press);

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

    // ---- Det som läggs ovanpå bordet ----

    private void Lay(Control what)
    {
        _over.Clear();
        _over.Visible = true;
        var rows = new VBoxContainer();
        rows.AddThemeConstantOverride("separation", 12);
        var back = MenuParts.Button("Till kartbordet");
        back.CustomMinimumSize = new Vector2(168, 40);
        back.SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter;
        _over.AddChild(new PanelContainer().With(rows.With(what, back.OnPress(LiftOff))));
    }

    private void LiftOff()
    {
        _over.Visible = false;
        _over.Clear();
    }

    private void ShowPaper(Mission m) => Lay(new MissionPaper(m.After));

    /// <summary>Epilogen: båda gårdarna vid samma bord.</summary>
    public void ShowEpilogue()
    {
        // Med stort gränssnitt i ett lågt fönster får bilden vara mindre, så att texten och knappen syns.
        float wide = GetViewport().GetVisibleRect().Size.Y < 680 ? 640 : 800;
        var epilogue = _data.Campaign.Epilogue;
        var picture = new TextureRect
        {
            Texture = TableArt.Load("skordefest"), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, CustomMinimumSize = new Vector2(wide, wide / 2),
            TextureFilter = CanvasItem.TextureFilterEnum.LinearWithMipmaps,
        };
        var frame = new Panel { MouseFilter = Control.MouseFilterEnum.Ignore };
        frame.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        frame.AddThemeStyleboxOverride("panel", new StyleBoxFlat { DrawCenter = false, BorderColor = Style.Ink, BorderWidthBottom = 2, BorderWidthLeft = 2, BorderWidthRight = 2, BorderWidthTop = 2 });
        picture.AddChild(frame);
        var text = Style.Wrapped(Style.Tale(epilogue.Text.Replace("\n\n", "\n"), 17), wide);
        var rows = new VBoxContainer();
        rows.AddThemeConstantOverride("separation", 8);
        Lay(rows.With(picture, Style.Title(epilogue.Title), text));
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (e is not InputEventKey { Pressed: true, Keycode: Key.Escape }) return;
        if (_over.Visible) LiftOff();
        else MenuRequested?.Invoke();
    }
}

/// <summary>Bordet med kartan, nålarna, snöret och träfigurerna. Ett klick på en nål väljer uppdraget.</summary>
public partial class TableView : Control
{
    private const float PinReach = 26, WalkSeconds = 1.6f, Pause = 0.7f;

    private readonly GameData _data;
    private readonly IReadOnlyList<Mission> _missions;
    private readonly Texture2D _board = TableArt.Load("kartbord_bord"), _map = TableArt.Load("kartbord_karta"), _cup = TableArt.Load("kartbord_kopp"),
        _pencil = TableArt.Load("kartbord_penna"), _pin = TableArt.Load("kartbord_nal"), _torp = TableArt.Load("kartbord_torpet"), _stor = TableArt.Load("kartbord_storgarden");
    private readonly Mission? _from;
    private Mission? _hover;
    private Mission _chosen = null!;
    private float _clock;

    /// <summary>Så mycket av bordet till höger täcks av bladet.</summary>
    public float RightEdge { get; init; }

    public event Action<Mission>? Picked;

    public TableView(GameData data, Mission? from)
    {
        (_data, _missions, _from) = (data, data.Campaign.Missions, from);
        TextureFilter = TextureFilterEnum.LinearWithMipmaps;
    }

    public Mission Chosen
    {
        set
        {
            _chosen = value;
            QueueRedraw();
        }
    }

    /// <summary>Uppdraget träfigurerna står vid: det som är på tur, eller det sista.</summary>
    private Mission Stands => CampaignProgress.Next(_data) ?? _missions[^1];

    // ---- Var allt ligger ----

    private float Fit => Mathf.Min((Size.X - RightEdge - 24) / TableArt.Map.X, (Size.Y - 30) / TableArt.Map.Y);

    private Vector2 Corner => new Vector2(Size.X - RightEdge, Size.Y) / 2 - TableArt.Map * Fit / 2;

    private Vector2 PinAt(Mission m) => Corner + (TableArt.Paper.Position + TableArt.Paper.Size * new Vector2(m.Pin.X, m.Pin.Y) / 1000) * Fit;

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
        if (_from is null || _clock > WalkSeconds + Pause) return;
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
        foreach (var m in _missions) if (!CampaignProgress.IsDone(m)) DrawRing(m);
        for (int i = 1; i < done.Count; i++) DrawThread(PinAt(done[i - 1]), PinAt(done[i]));
        foreach (var m in done) Place(_pin, PinAt(m) - TableArt.Needle * Fit, new Vector2(40, 44));
        DrawFigures();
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

    private void DrawFigures()
    {
        var to = PinAt(Stands);
        float walked = _from is null ? 1 : Mathf.SmoothStep(0, 1, Mathf.Clamp((_clock - Pause) / WalkSeconds, 0, 1));
        var at = _from is null ? to : PinAt(_from).Lerp(to, walked);
        // De lyfts och ställs ner i små steg, som när någon flyttar dem med handen.
        float hop = walked is > 0 and < 1 ? Mathf.Abs(Mathf.Sin(walked * Mathf.Pi * 3)) * 12 * Fit : 0;
        // Grannen är med från det femte uppdraget, på andra sidan om ringen.
        var size = new Vector2(54, 76);
        var lift = new Vector2(0, hop);
        if (Stands.Neighbour is not null) Place(_stor, at + new Vector2(36, 6) * Fit - TableArt.Foot * Fit - lift, size);
        Place(_torp, at + new Vector2(-33, 9) * Fit - TableArt.Foot * Fit - lift, size);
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
