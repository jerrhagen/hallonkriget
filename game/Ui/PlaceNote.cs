using System.Linq;
using Godot;
using Hallonkriget.Game.View;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Places;

namespace Hallonkriget.Game.Ui;

/// <summary>
/// En rad i hörnet uppe till höger, under lappen om snåret: en plats betalar oss om en stund, eller någon håller på att ta den.
/// Ett klick flyttar kameran dit. På en telefon finns den inte: där säger skylten på kartan och Kartknappens ring samma sak.
/// </summary>
public sealed partial class PlaceNote : PanelContainer
{
    private const float Corner = 8;

    private readonly Hud _hud;
    private readonly IconView _icon = new("", 24);
    private readonly Label _text = Style.Text("", Style.SmallSize);
    private Place? _place;

    public PlaceNote(Hud hud)
    {
        _hud = hud;
        Visible = false;
        MouseDefaultCursorShape = CursorShape.PointingHand;
        (AnchorLeft, AnchorRight) = (1, 1);
        GrowHorizontal = GrowDirection.Begin;
    }

    public override void _Ready()
    {
        AddThemeStyleboxOverride("panel", Style.Nine("pratbubbla"));
        var row = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        row.AddThemeConstantOverride("separation", 7);
        AddChild(row.With(_icon, _text));
        if (_hud.State.Places.Count > 0) _hud.Card.Explain(this, c => { if (_place is { } p) c.Title(p.Def.Name).Line(Catalog.Describe(_hud.Data, p.Def, _hud.Faction)); });
    }

    public void Refresh()
    {
        var watch = _hud.PlaceWatch;
        // Den som håller på att förloras är mest bråttom, och sedan den som betalar först.
        _place = Phone.IsOn ? null
            : _hud.State.Places.FirstOrDefault(p => _hud.IsOurSide(p.Flag) && watch.IsBeingTaken(p))
              ?? _hud.State.Places.Where(p => p.Flag == _hud.Me && watch.PaysIn(p) is not null).MinBy(p => watch.PaysIn(p));
        Visible = _place is not null;
        if (_place is not { } place) return;
        bool danger = watch.IsBeingTaken(place);
        _icon.Path = PlaceArt.Icon(_hud.Data, place.Def);
        _text.Text = danger ? $"{_hud.Called(place.Taker)} håller på att ta {place.Def.Name}" : $"{place.Def.Name} betalar {When(watch.PaysIn(place) ?? 0)}";
        _text.AddThemeColorOverride("font_color", danger ? Style.Red : Style.Ink);
        var size = GetCombinedMinimumSize();
        float top = _hud.UnderCornerNote(size.X);
        (OffsetLeft, OffsetRight, OffsetTop, OffsetBottom) = (-Corner - size.X, -Corner, top, top + size.Y);
    }

    /// <summary>I hela stycken, så att raden inte ändrar sig varje sekund. Skylten på kartan räknar sekunderna.</summary>
    private static string When(int ticks) => (ticks / GameState.TicksPerSecond) switch
    {
        > 45 => "om en minut",
        > 20 => "om en halv minut",
        _ => "strax",
    };

    public override void _GuiInput(InputEvent e)
    {
        if (e is not InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true } || _place is not { } place) return;
        AcceptEvent();
        _hud.LookAt(WorldView.TileCenter(place.Tile));
    }
}
