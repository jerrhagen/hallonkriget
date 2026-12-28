using Godot;

namespace Hallonkriget.Game.Ui;

/// <summary>
/// Raden vid musen på kartan. Medan ett hus ska placeras säger den varför det inte går att ställa där, eller vad som
/// saknas. Annars säger den vad huset under musen heter och hur det är med det, när musen har stått still en stund.
/// </summary>
public partial class MapHint : PanelContainer
{
    private const double Rest = 0.35;

    private readonly Hud _hud;
    private readonly Label _name = Style.Text("", Style.HeadSize, kind: Style.Head), _text = Style.Text("", Style.SmallSize);
    private Vector2 _at;
    private double _still;

    public MapHint(Hud hud)
    {
        _hud = hud;
        Visible = false;
        MouseFilter = MouseFilterEnum.Ignore;
    }

    public override void _Ready()
    {
        AddThemeStyleboxOverride("panel", Style.Nine("pratbubbla"));
        var rows = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        rows.AddThemeConstantOverride("separation", 0);
        AddChild(rows.With(_name, _text));
    }

    public override void _Process(double delta)
    {
        // Raden hör till kartan: ligger panelen, menyn eller Sixten under musen säger den inget.
        // Knappen man just klickade på kan ha försvunnit, och då pekar musen på ingenting fast den är över panelen.
        // Ett finger pekar bara så länge det är nere och en stund efteråt (Fingers.cs).
        bool onMap = !_hud.Blocked && !_hud.GiftCoversCorner && (Tablet.Fingers ? _hud.Tools.Shows : GetViewport().GuiGetHoveredControl() is null && GetViewport().GetMousePosition().X > Hud.MapLeft);
        _still = onMap && _hud.Tools.Mouse == _at ? _still + delta : 0;
        _at = _hud.Tools.Mouse;
        if (!onMap || !Fill())
        {
            Visible = false;
            return;
        }
        Visible = true;
        _text.AddThemeFontSizeOverride("font_size", Style.Reading(Style.SmallSize));
        if (Tablet.IsOn) Wrap(_hud.Card is { IsKept: true } read ? Mathf.Min(read.Size.X, GetViewportRect().Size.X - read.GetRect().End.X - 8) : 0);
        Size = GetCombinedMinimumSize();
        var screen = GetViewportRect().Size;
        var mouse = GetViewport().GetCanvasTransform() * View.Lay.Point(_at);
        var at = mouse + new Vector2(18, 26);
        var least = new Vector2(Hud.MapLeft + 4, 4);
        if (Tablet.Fingers) (at, least.Y) = (AboveFinger(mouse), 62);
        at = at.Clamp(least, (screen - Size - Vector2.One * 4).Max(least));
        // I nedre högra hörnet står rådgivaren med sin bubbla. Där flyttar raden sig åt vänster.
        foreach (var box in _hud.Taken?.Invoke() ?? System.Array.Empty<Rect2>())
            if (box.Intersects(new Rect2(at, Size))) at.X = Mathf.Max(least.X, box.Position.X - Size.X - 6);
        // På en telefon är lappen uppe till höger nära huset. Vad den säger ska gå att läsa medan man letar en plats.
        if (Phone.IsOn && _hud.CornerNote is { } note && note.Intersects(new Rect2(at, Size))) at.X = Mathf.Max(least.X, note.Position.X - Size.X - 6);
        // På en telefon är det så lågt att bocken och krysset ofta står ovanför huset, där raden också vill vara.
        if (Phone.IsOn && _hud.Hand?.Keys is { } keys && keys.Intersects(new Rect2(at, Size)))
        {
            float above = keys.Position.Y - Size.Y - 6, right = keys.End.X + 6;
            at = above >= least.Y ? new Vector2(at.X, above) : new Vector2(right + Size.X <= screen.X - Phone.Right ? right : keys.Position.X - Size.X - 6, keys.Position.Y);
        }
        if (_hud.Card is { IsKept: true } card) at = BesideCard(card.GetRect(), at, screen);
        Position = at;
    }

    /// <summary>Högst så bred som rutan om huset, medan den står framme, och så att den ryms bredvid. Noll är på en rad, som annars.</summary>
    private void Wrap(float most)
    {
        if (most == 0 && _text.AutowrapMode == TextServer.AutowrapMode.Off) return;
        (_text.AutowrapMode, _text.CustomMinimumSize) = (TextServer.AutowrapMode.Off, Vector2.Zero);
        if (most > 0 && GetCombinedMinimumSize().X > most) Style.Wrapped(_text, most - GetThemeStylebox("panel").GetMinimumSize().X);
    }

    /// <summary>
    /// Rutan om huset man just valde i byggfliken ligger ovanpå, och bredvid den finns sällan plats på en telefon. Då fortsätter raden
    /// under rutan, eller längst ner om knapparna till huset är där. Är rutan så hög att inget av det går skjuts raden åt höger, och i
    /// sista hand under lappen uppe till höger eller under knapparna.
    /// </summary>
    private Vector2 BesideCard(Rect2 card, Vector2 at, Vector2 screen)
    {
        var under = new Vector2(card.Position.X, card.End.Y + 6);
        float right = card.End.X + 6, note = _hud.CornerNote?.End.Y ?? at.Y, keys = _hud.Hand?.Keys?.End.Y ?? at.Y;
        foreach (var place in new[] { at, under, new(card.Position.X, screen.Y - Size.Y - 4), new(right, at.Y), new(right, note + 6), new(right, keys + 6) })
        {
            var box = new Rect2(place, Size);
            if (box.End.Y <= screen.Y && !box.Intersects(card) && _hud.Hand?.Keys?.Intersects(box) != true && _hud.CornerNote?.Intersects(box) != true) return place;
        }
        return at;
    }

    /// <summary>Under musen ligger handen, när man pekar med ett finger. Raden står ovanför det, och ovanför huset man håller i.</summary>
    private Vector2 AboveFinger(Vector2 at)
    {
        float up = 40;
        if (_hud.Tools is { HasHouse: true, Placing: { } def })
        {
            float tile = View.WorldView.Tile * _hud.Camera.Zoom.X;
            at = _hud.OnScreen(_hud.Tools.Middle);
            up = def.Height * tile / 2 + tile;
        }
        return at - new Vector2(Size.X / 2, Size.Y + up);
    }

    private bool Fill()
    {
        if (_hud.Tools.PlacingHint() is { Length: > 0 } hint) return Set("", hint, Style.Red);
        if (_hud.Tools.PlacingNote() is { Length: > 0 } note) return Set("", note, Style.Faded);
        if (_hud.Tools.Current == MapTools.Tool.Point && _hud.Marks is { } marks && _hud.State.Map.Inside(_hud.Tools.Hover))
            return Set(MapMarks.TextOf(marks.KindAt(_hud.Tools.Hover, _hud.Tools.Mouse)), "", Style.Ink);
        if (Tablet.Fingers) return _hud.Hovered() is { } touched && Set(touched.Name, touched.Status, touched.Color);
        if ((Visible || _still > Rest) && _hud.Tools.ScoutHint() is { Length: > 0 } scout) return Set(_hud.ScoutName, scout, Style.Faded);
        // Rutan får inte hoppa fram över varje hus man far förbi.
        return (Visible || _still > Rest) && _hud.Hovered() is { } house && Set(house.Name, house.Status, house.Color);
    }

    private bool Set(string name, string text, Color color)
    {
        (_name.Visible, _text.Visible) = (name != "", text != "");
        (_name.Text, _text.Text) = (name, text);
        _text.AddThemeColorOverride("font_color", color);
        return true;
    }
}
