using System;
using System.Collections.Generic;
using Godot;
using Hallonkriget.Sim.Data;

namespace Hallonkriget.Game.Ui;

/// <summary>
/// Rutan som visas när musen hålls över något: namn, kostnad och en rad om vad det är. Den står
/// utanför panelen, i höjd med det man pekar på, och följer med när talen i spelet ändras.
/// </summary>
public partial class Card : PanelContainer
{
    private const float TextWidth = 216;

    private readonly VBoxContainer _rows = new();
    private readonly Hud _hud;
    private Control? _target;
    private Action<Card>? _fill;
    private double _age;
    private readonly NameTag _tag = new() { TopLevel = true };
    private string _name = "";
    private GoodAmount[] _cost = Array.Empty<GoodAmount>();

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
        AddChild(_tag);
    }

    /// <summary>
    /// Kopplar rutan till en kontroll. Innehållet byggs varje gång den visas. Med ett namn står det också på en lapp alldeles
    /// ovanför kontrollen, för små bilder som är svåra att skilja åt, och bredvid namnet det som saken kostar.
    /// </summary>
    public void Explain(Control target, Action<Card> fill, string name = "", GoodAmount[]? cost = null)
    {
        target.MouseEntered += () =>
        {
            (_name, _cost) = (name, cost ?? Array.Empty<GoodAmount>());
            Open(target, fill);
        };
        target.MouseExited += () => Close(target);
        target.TreeExiting += () => Close(target);
    }

    private void Open(Control target, Action<Card> fill)
    {
        (_target, _fill) = (target, fill);
        Topic = null;
        Rebuild();
        Visible = true;
    }

    private void Close(Control target)
    {
        if (_target != target) return;
        (_target, _fill) = (null, null);
        Topic = null;
        Visible = false;
    }

    /// <summary>Tar undan rutan när menyn eller Gårdsboken lägger sig över det man pekar på.</summary>
    public void PutAway()
    {
        if (_target is { } target) Close(target);
    }

    private void Rebuild()
    {
        _age = 0;
        _rows.Clear();
        _fill?.Invoke(this);
        Size = Vector2.Zero;
        Place();
    }

    public override void _Process(double delta)
    {
        if (_target is null) return;
        _age += delta;
        if (_age > 0.5) Rebuild();
        else Place();
    }

    private void Place()
    {
        if (_target is null) return;
        Size = GetCombinedMinimumSize();
        var target = _target.GetGlobalRect();
        var screen = GetViewportRect().Size;
        Vector2 at;
        if (target.Position.X < Hud.PanelWidth) at = new Vector2(Hud.PanelWidth + 4, target.Position.Y - 4);
        else if (target.Position.Y < screen.Y / 2) at = new Vector2(target.Position.X, target.End.Y + 8);
        else at = new Vector2(target.Position.X - Size.X - 8, target.Position.Y);
        Position = at.Clamp(new Vector2(4, 4), (screen - Size - new Vector2(4, 4)).Max(new Vector2(4, 4)));
        _tag.Show(_name, Array.ConvertAll(_cost, c => (Icons.Good(_hud.Data, c.Good), c.Count, _hud.ToSpare(c.Good) < c.Count)), target);
    }

    /// <summary>Lappen med namnet, ovanför det man pekar på.</summary>
    internal sealed partial class NameTag : Control
    {
        private const int FontSize = Style.SmallSize;
        private const float Icon = 20;
        private string _text = "";
        private (string Icon, int Count, bool Lacks)[] _cost = Array.Empty<(string, int, bool)>();

        public NameTag()
        {
            MouseFilter = MouseFilterEnum.Ignore;
            ZIndex = 11;
        }

        /// <summary>right är hur långt åt höger lappen får stå.</summary>
        public void Show(string text, (string Icon, int Count, bool Lacks)[] cost, Rect2 target, float right = Hud.PanelWidth)
        {
            Visible = text != "";
            if (!Visible) return;
            if (_text != text || !cost.AsSpan().SequenceEqual(_cost)) QueueRedraw();
            (_text, _cost) = (text, cost);
            float width = Measure(text) + 14;
            foreach (var c in cost) width += Icon + 12 + Measure(c.Count.ToString());
            Size = new Vector2(width, 23);
            Position = new Vector2(Mathf.Clamp(target.GetCenter().X - Size.X / 2, 6, right - Size.X - 6), target.Position.Y - Size.Y + 1);
        }

        public override void _Draw()
        {
            DrawRect(new Rect2(Vector2.Zero, Size), Style.PaperLight);
            DrawRect(new Rect2(Vector2.Zero, Size), Style.Ink, false, 1.4f);
            DrawString(GetThemeDefaultFont(), new Vector2(7, 16), _text, HorizontalAlignment.Left, -1, FontSize, Style.Ink);
            float x = 7 + Measure(_text) + 9;
            foreach (var (icon, count, lacks) in _cost)
            {
                Icons.Draw(this, icon, new Rect2(x, 1, Icon, Icon));
                DrawString(GetThemeDefaultFont(), new Vector2(x + Icon + 3, 16), count.ToString(), HorizontalAlignment.Left, -1, FontSize, lacks ? Style.Red : Style.Ink);
                x += Icon + 12 + Measure(count.ToString());
            }
        }

        private float Measure(string text) => GetThemeDefaultFont().GetStringSize(text, HorizontalAlignment.Left, -1, FontSize).X;
    }

    // ---- Innehållet ----

    public Card Title(string text)
    {
        _rows.AddChild(Style.Heading(text));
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
        if (text != "") _rows.AddChild(Style.Wrapped(Style.Text(text, Style.Reading(Style.SmallSize), color ?? Style.Faded), TextWidth * Style.Reading(100) / 100f));
        return this;
    }

    /// <summary>Varor med antal på en rad. Det som inte finns i förrådet är rött.</summary>
    public Card Cost(IEnumerable<GoodAmount> cost)
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 12);
        foreach (var c in cost)
        {
            var item = new IconCount(Icons.Good(_hud.Data, c.Good), 26, c.Count.ToString());
            if (_hud.InStorage(c.Good) < c.Count) item.Set(c.Count.ToString(), Style.Red);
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
