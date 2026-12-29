using System;
using System.Collections.Generic;
using Godot;
using Hallonkriget.Sim.Data;

namespace Hallonkriget.Game.Ui;

/// <summary>
/// Rutan som visas när musen hålls över något: namn, kostnad och en rad om vad det är. Den står
/// utanför panelen, i höjd med det man pekar på, och följer med när talen i spelet ändras.
///
/// Med fingrarna finns inget att peka med utan att trycka. Håller man kvar fingret på något stannar rutan (Hold) tills man trycker
/// någon annanstans, och får då knappar för det som på en dator är skift, ett klick till eller tangenten B (Do). I byggfliken
/// räcker ett vanligt tryck på ett hus (Keep), och då står rutan kvar tills man rör vid kartan eller trycker på huset igen.
/// </summary>
public partial class Card : PanelContainer
{
    private const float TextWidth = 216;

    /// <summary>Under raden överst, där rutan står när man spelar med fingrarna.</summary>
    private const float Top = 72;

    private readonly VBoxContainer _rows = new();
    private readonly Hud _hud;
    private Control? _target;
    private Action<Card>? _fill;
    private double _age;

    // Bara på en platta: det som går att hålla kvar på, och knapparna i rutan som står kvar.
    private readonly Dictionary<Control, Action<Card>> _known = new();
    private readonly List<Button> _keys = new();
    private float _keysWidth;
    private HBoxContainer? _keyRow;
    private bool _hidesKeys, _saysHold;

    /// <summary>Så många gånger har spelaren hållit kvar. Efter några behöver rutan inte säga att det går.</summary>
    public int TimesHeld { get; set; }

    private const int TimesToLearn = 3;

    /// <summary>Så stor är en knapp i rutan: lätt att träffa med ett finger.</summary>
    private const float KeyWidth = 50, KeyHeight = 44, KeyGap = 5;

    /// <summary>Rutan står kvar tills man trycker någon annanstans, och har knappar.</summary>
    public bool IsHeld { get; private set; }

    // Så länge det här gäller står rutan kvar fast man trycker på annat: huset den handlar om är det man har i handen.
    private Func<bool>? _meanwhile;

    /// <summary>Rutan stannar tills man rör vid kartan (Hud.TouchMap), och inte bara till nästa tryck.</summary>
    public bool IsKept => IsHeld && _meanwhile is not null;

    /// <summary>Är det target som rutan står kvar för?</summary>
    public bool IsKeptFor(Control target) => IsKept && _target == target;

    /// <summary>Sidan i Gårdsboken om det man pekar på, eller null. B slår upp den.</summary>
    public BookTopic? Topic { get; private set; }

    public Card(Hud hud)
    {
        _hud = hud;
        Visible = false;
        MouseFilter = MouseFilterEnum.Ignore;
        ZIndex = 10;
    }

    public override void _Ready()
    {
        AddThemeStyleboxOverride("panel", Style.Nine("pratbubbla"));
        _rows.AddThemeConstantOverride("separation", 2);
        AddChild(_rows);
    }

    /// <summary>
    /// Kopplar rutan till en kontroll. Innehållet byggs varje gång den visas. På en telefon kommer onlyHeld bara när man håller kvar: där
    /// har ett tryck redan gjort något, och rutan skulle täcka det. tabletToo: det gäller fingrarna på en platta också.
    /// </summary>
    public void Explain(Control target, Action<Card> fill, bool onlyHeld = false, bool tabletToo = false)
    {
        if (!onlyHeld || !Phone.IsOn) target.MouseEntered += () => { if (!tabletToo || !Tablet.Fingers) Open(target, fill); };
        target.MouseExited += () => Close(target);
        target.TreeExiting += () => LetGo(target);
        if (Tablet.IsOn) _known[target] = fill;
    }

    /// <summary>Rutan om target stannar, med sina knappar. Svarar false om det inte finns något att säga om den.</summary>
    public bool Hold(Control target)
    {
        if (!_known.TryGetValue(target, out var fill)) return false;
        if (_target != target) _meanwhile = null;
        (_target, _fill, IsHeld, MouseFilter) = (target, fill, true, MouseFilterEnum.Stop);
        Rebuild();
        Visible = true;
        return true;
    }

    /// <summary>Som Hold, men rutan står kvar också när man trycker på annat än kartan, så länge meanwhile gäller.</summary>
    public void Keep(Control target, Func<bool> meanwhile)
    {
        if (!Hold(target)) return;
        _meanwhile = meanwhile;
        if (LineWidth < TextWidth) Rebuild();
    }

    /// <summary>
    /// Så breda är raderna. I telefonens största storlek, med kameran i kanten, är det så smalt att krysset och bocken till huset inte
    /// ryms bredvid rutan, och då får den bli smalare så länge.
    /// </summary>
    private float LineWidth => !IsKept || !Phone.IsOn ? TextWidth
        : Mathf.Min(TextWidth, _hud.ScreenSize.X - Phone.Right - Hud.MapLeft - 4 - GetThemeStylebox("panel").GetMinimumSize().X - HandBar.KeysWide - HandBar.Edge * 2);

    private void LetGo(Control target)
    {
        _known.Remove(target);
        if (_target == target) PutAway();
    }

    private void Open(Control target, Action<Card> fill)
    {
        // Ett tryck på paus eller en flik ska inte ta rutan om huset man just valde.
        if (IsKept && Tablet.Fingers) return;
        (_target, _fill, IsHeld, MouseFilter) = (target, fill, false, MouseFilterEnum.Ignore);
        Rebuild();
        Visible = true;
    }

    private void Close(Control target)
    {
        if (_target != target || IsHeld) return;
        (_target, _fill) = (null, null);
        Topic = null;
        Visible = false;
    }

    /// <summary>Tar undan rutan när menyn eller Gårdsboken lägger sig över det man pekar på.</summary>
    public void PutAway()
    {
        (IsHeld, MouseFilter, _meanwhile) = (false, MouseFilterEnum.Ignore, null);
        if (_target is { } target) Close(target);
    }

    private void Rebuild()
    {
        _age = 0;
        Topic = null;
        _rows.Clear();
        _keys.Clear();
        _keyRow = null;
        (_hidesKeys, _saysHold) = (false, false);
        _fill?.Invoke(this);
        if (Topic is { } topic) Do("Mer i boken", () => _hud.OpenBook(topic));
        // Att det går att hålla kvar syns ingenstans, så det sägs tills man har gjort det några gånger.
        if (_hidesKeys && !_saysHold && Tablet.Fingers && TimesHeld < TimesToLearn) Line("Håll kvar, så stannar rutan och får knappar.");
        if (Tablet.IsOn) LetFingersThrough(_rows);
        Size = Vector2.Zero;
        Place();
    }

    /// <summary>
    /// Rutan ligger över kartan ett par sekunder efter ett tryck, och ett finger som landar på den ska ta i kartan. Raderna inuti fångar
    /// det annars, fast rutan själv inte gör det. Står rutan kvar är det den som tar emot, och knapparna i den tar sina egna tryck.
    /// </summary>
    private static void LetFingersThrough(Control box)
    {
        if (box is BaseButton) return;
        box.MouseFilter = MouseFilterEnum.Ignore;
        foreach (var inside in box.GetChildren())
            if (inside is Control c) LetFingersThrough(c);
    }

    public override void _Process(double delta)
    {
        if (_target is null) return;
        _age += delta;
        if (IsHeld && (!Tablet.Fingers || !_target.IsVisibleInTree() || _meanwhile?.Invoke() == false))
        {
            PutAway();
            return;
        }
        // En knapp som fingret ligger på får inte bytas ut under det.
        if (_age > 0.5 && !_keys.Exists(k => k.ButtonPressed)) Rebuild();
        else Place();
    }

    private void Place()
    {
        if (_target is null) return;
        Size = GetCombinedMinimumSize();
        var target = _target.GetGlobalRect();
        var screen = GetViewportRect().Size;
        Vector2 at;
        if (target.Position.X < Hud.MapLeft) at = new Vector2(Hud.MapLeft + 4, target.Position.Y - 4);
        else if (target.Position.Y < screen.Y / 2) at = new Vector2(target.Position.X, target.End.Y + 8);
        else at = new Vector2(target.Position.X - Size.X - 8, target.Position.Y);
        // Handen ligger under fingret, så där går det inte att läsa.
        if (Tablet.Fingers && target.Position.X < Hud.MapLeft) at.Y = Mathf.Max(target.GetCenter().Y + 10 - Size.Y, Top);
        // Knapparna till det man har i handen ska gå att nå, också medan rutan står kvar efter ett tryck.
        // Är huset så stort på skärmen att rutan inte får plats ovanför det ligger den kvar: annars täckte den raden överst.
        if (_hud.Hand is { } hand)
            foreach (var box in hand.Taken)
                if (box.Intersects(new Rect2(at, Size)) && (!IsKept || box.Position.Y - Size.Y - 6 >= Top)) at.Y = box.Position.Y - Size.Y - 6;
        // Rådgivarens bubbla ligger ovanpå, och med fingrarna vilar inget på porträttet när man vill läsa rutan.
        // På en telefon får inte båda plats, och då viker bubblan (Gard). Annars hamnade rutan över knappen man trycker på.
        if (Tablet.Fingers && !Phone.IsOn && _hud.Taken?.Invoke() is { } taken)
            foreach (var box in taken)
                if (box.Intersects(new Rect2(at, Size))) at.X = box.Position.X - Size.X - 6;
        Position = at.Clamp(new Vector2(4, 4), (screen - Size - new Vector2(4, 4)).Max(new Vector2(4, 4)));
    }

    /// <summary>Lappen med namnet, ovanför det man pekar på. Gårdsboken har den i sina rutnät, där rutan inte får plats.</summary>
    internal sealed partial class NameTag : Control
    {
        private const int FontSize = Style.SmallSize;
        private string _text = "";

        public NameTag()
        {
            MouseFilter = MouseFilterEnum.Ignore;
            ZIndex = 11;
        }

        /// <summary>right är hur långt åt höger lappen får stå.</summary>
        public void Show(string text, Rect2 target, float right)
        {
            Visible = text != "";
            if (!Visible) return;
            if (_text != text) QueueRedraw();
            _text = text;
            Size = new Vector2(Measure(text) + 14, 23);
            Position = new Vector2(Mathf.Clamp(target.GetCenter().X - Size.X / 2, 6, right - Size.X - 6), target.Position.Y - Size.Y + 1);
        }

        public override void _Draw()
        {
            DrawRect(new Rect2(Vector2.Zero, Size), Style.PaperLight);
            DrawRect(new Rect2(Vector2.Zero, Size), Style.Ink, false, 1.4f);
            DrawString(GetThemeDefaultFont(), new Vector2(7, 16), _text, HorizontalAlignment.Left, -1, FontSize, Style.Ink);
        }

        private float Measure(string text) => GetThemeDefaultFont().GetStringSize(text, HorizontalAlignment.Left, -1, FontSize).X;
    }

    // ---- Innehållet ----

    public Card Title(string text)
    {
        _rows.AddChild(Style.Heading(Tablet.Words(text)));
        return this;
    }

    /// <summary>En knapp i rutan, när den står kvar. Annars ingenting, så på en dator är rutan som den är utan den.</summary>
    public Card Do(string text, Action press, bool isOn = true)
    {
        if (!IsHeld)
        {
            _hidesKeys = true;
            return this;
        }
        float width = Mathf.Max(KeyWidth, GetThemeDefaultFont().GetStringSize(text, HorizontalAlignment.Left, -1, Style.TextSize).X + 24);
        var key = new Button { Text = text, Disabled = !isOn, FocusMode = FocusModeEnum.None, CustomMinimumSize = new Vector2(width, KeyHeight) };
        key.Pressed += () =>
        {
            press();
            // Talen i rutan har ändrats. Knappen själv finns kvar tills den har svarat.
            Callable.From(() => { if (IsHeld) Rebuild(); }).CallDeferred();
        };
        if (_keyRow is null) _rows.AddChild(new Control { CustomMinimumSize = new Vector2(0, 4), MouseFilter = MouseFilterEnum.Ignore });
        if (_keyRow is null || _keysWidth + width > LineWidth + 8)
        {
            _keyRow = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
            _keyRow.AddThemeConstantOverride("separation", (int)KeyGap);
            _rows.AddChild(_keyRow);
            _keysWidth = 0;
        }
        _keyRow.AddChild(key);
        _keysWidth += width + KeyGap;
        _keys.Add(key);
        return this;
    }

    /// <summary>Färre och fler, på en rad: minus fem, minus en, plus en och plus fem.</summary>
    public Card Count(Action<int> change, bool fewer, bool more, int many)
    {
        foreach (int by in new[] { -many, -1, 1, many }) Do(by < 0 ? $"−{-by}" : $"+{by}", () => change(by), by < 0 ? fewer : more);
        return this;
    }

    /// <summary>Det här står det mer om i Gårdsboken.</summary>
    public Card About(BookTopic topic)
    {
        Topic = topic;
        return this;
    }

    public Card Line(string text, Color? color = null)
    {
        text = Tablet.Words(text);
        _saysHold |= Tablet.Fingers && text.Contains("Håll kvar");
        if (text != "") _rows.AddChild(Style.Wrapped(Style.Text(text, Style.Reading(Style.SmallSize), color ?? Style.Faded), LineWidth * Style.Reading(100) / 100f));
        return this;
    }

    /// <summary>Varor med antal på en rad. Det som inte finns i förrådet är rött. toSpare räknar bort det som andra byggen väntar på.</summary>
    public Card Cost(IEnumerable<GoodAmount> cost, bool toSpare = false)
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 12);
        foreach (var c in cost)
        {
            var item = new IconCount(Icons.Good(_hud.Data, c.Good), 26, c.Count.ToString());
            if ((toSpare ? _hud.ToSpare(c.Good) : _hud.InStorage(c.Good)) < c.Count) item.Set(c.Count.ToString(), Style.Red);
            row.AddChild(item);
        }
        if (row.GetChildCount() > 0) _rows.AddChild(row);
        else row.QueueFree();
        return this;
    }

    /// <summary>Ett recept: det som går åt, en pil och det som blir.</summary>
    public Card Recipe(Recipe recipe)
    {
        _rows.AddChild(new RecipeRow(_hud.Data).Set(recipe));
        return this;
    }
}
