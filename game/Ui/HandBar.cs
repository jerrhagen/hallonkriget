using System.Collections.Generic;
using System.Linq;
using Godot;
using Hallonkriget.Game.View;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Data;

namespace Hallonkriget.Game.Ui;

/// <summary>
/// Det man har i handen när man spelar med fingrarna: vad ett tryck på kartan gör just nu, och knapparna som annars är höger
/// musknapp. Raden ligger bredvid rådgivaren, där högra tummen är. Är grupper valda ligger också de order där som är bråttom: Anfall,
/// Storma och Halt, de av dem som de valda kan. På en telefon ligger den valdas porträtt först, och drar ut lådan med arméfliken. Är Algot eller Holger vald ligger egenskaperna, fickan och Hem där också (HeroTricks, HeroHome), och på en telefon, där det är
/// trångt, i stället: ett tryck på en fiende är redan anfall. För ett hus som ska ställas ut är det i stället en bock och ett kryss under huset, och de följer det.
///
/// Finns bara på en surfplatta, och syns inte så länge man spelar med en mus. Vad fingrarna gör står i MapTools.Fingers.cs.
/// </summary>
public sealed partial class HandBar : Control
{
    private const float Key = 58, TextWidth = 158;

    /// <summary>Så långt från kanten håller sig knapparna.</summary>
    public const float Edge = 8;

    /// <summary>Till höger om raden står rådgivarens porträtt.</summary>
    private static readonly float Corner = AdvisorCorner.PortraitSize + 8;

    /// <summary>Så långt är det mellan krysset och bocken. Där emellan går det att ta tag i huset.</summary>
    private const float Handle = 44;

    /// <summary>Krysset och bocken med det som är emellan. Under ett litet hus sticker de ut på båda sidor.</summary>
    public const float KeysWide = Key * 2 + Handle;

    private readonly Hud _hud;
    private readonly PanelContainer _row = new() { MouseFilter = MouseFilterEnum.Stop };
    private readonly Label _text = Style.Text("", Style.SmallSize), _over = Style.Text("", Style.SmallSize);
    private readonly IconButton _attack, _storm, _retreat, _halt, _undo, _drop, _done, _no, _yes;
    private readonly List<(HeroTricks.Slot Slot, IconButton Button)> _tricks = new();
    private readonly HBoxContainer _hero = new() { MouseFilter = MouseFilterEnum.Ignore };
    private readonly HBoxContainer _face = new() { MouseFilter = MouseFilterEnum.Ignore };
    private int _faceOf = -1;
    private List<HeroTricks.Slot>? _slots;
    private IconButton? _home;

    /// <summary>Vad ett tryck gör står kvar tills man har gett så här många order. Sedan tar raden mindre av kartan. På en telefon räcker en.</summary>
    private static readonly int Learned = Phone.IsOn ? 1 : 5;

    /// <summary>Huset bärs i fingret just nu: då skulle knapparna bara vara i vägen.</summary>
    public bool IsCarrying { get; set; }

    public HandBar(Hud hud)
    {
        _hud = hud;
        MouseFilter = MouseFilterEnum.Ignore;
        SetAnchorsPreset(LayoutPreset.FullRect);
        IconButton Button(string icon, string name, System.Action press) =>
            new IconButton(Icons.Symbol(icon), Key, Style.BigButton) { IconSize = 34, Caption = name, SizeFlagsVertical = SizeFlags.ShrinkCenter }.OnPress(press);
        _attack = Button("anfall", "Anfall", () => _hud.Tools.Toggle(MapTools.Tool.Attack));
        _storm = Button("storma", "Storma", () => Orders.Storm());
        _retreat = Button("retratt", "Reträtt", () => Orders.Retreat());
        _halt = Button("halt", "Halt", () => Orders.Give(CommandType.HaltGroup));
        _undo = Button("vand_vanster", "Ångra", () => _hud.Tools.Undo());
        _drop = Button("stang", "Släpp", () => _hud.Cancel());
        _done = Button("klart", "Klar", () => _hud.Cancel());
        _no = Button("stang", "Avbryt", () => _hud.Cancel());
        _yes = Button("klart", "Bygg här", () =>
        {
            _hud.Tools.SetDown();
            if (!_hud.Tools.HasHouse) _hud.TouchMap();
        });
        hud.Card.Explain(_attack, c => c.Title("Anfall").Line(Orders.AttackText()));
        hud.Card.Explain(_storm, c =>
        {
            c.Title("Storma").Line(GroupOrders.StormText);
            if (!Orders.CanStorm) c.Line(Orders.WhyNoStorm(), Style.Red);
        });
        hud.Card.Explain(_retreat, c =>
        {
            c.Title("Reträtt").Line(Orders.RetreatText);
            if (!Orders.CanRetreat) c.Line(Orders.WhyNoRetreat(), Style.Red);
        });
        hud.Card.Explain(_halt, c => c.Title("Halt").Line("Stannar på stället."));
    }

    private readonly OrderSwap _swap = new();

    private GroupOrders Orders => new(_hud, GroupOrders.Chosen(_hud));

    public override void _Ready()
    {
        _row.AddThemeStyleboxOverride("panel", Style.Nine("pratbubbla"));
        // Till höger, så att de står kvar när raden ovanför, som kan vara bredare, har gjort sitt.
        var row = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore, Alignment = BoxContainer.AlignmentMode.End };
        row.AddThemeConstantOverride("separation", 7);
        _hero.AddThemeConstantOverride("separation", 7);
        var rows = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        rows.AddThemeConstantOverride("separation", 4);
        Style.Wrapped(_text, TextWidth);
        Style.Wrapped(_over, Key * 4 + 21);
        this.With(_row.With(rows.With(_over, row.With(_text, _face, _hero, _attack, _storm, _retreat, _halt, _undo, _drop, _done))), _no, _yes);
        _no.Visible = _yes.Visible = false;
    }

    /// <summary>Det raden, knapparna och huset man håller i tar av skärmen, för rådgivarens bubbla.</summary>
    public IEnumerable<Rect2> Taken
    {
        get
        {
            if (!Visible) yield break;
            foreach (var c in new Control[] { _row, _no, _yes })
                if (c.Visible) yield return c.GetRect();
            if (_hud.Tools is not { HasHouse: true, Placing: { } def }) yield break;
            // Till och med dörrens ruta, och taket som sticker upp ovanför tomten
            var half = new Vector2(def.Width, def.Height + 1) * WorldView.Tile / 2;
            Vector2 from = _hud.OnScreen(_hud.Tools.Middle - half), to = _hud.OnScreen(_hud.Tools.Middle + half);
            yield return new Rect2(from, to - from);
        }
    }

    /// <summary>Den närmaste zoom där huset, med dörrens ruta och knapparna under, ryms i room.</summary>
    public static float FitsIn(BuildingDef def, Vector2 room) =>
        Mathf.Min((room.X - Edge * 2) / (def.Width * WorldView.Tile), (room.Y - Key - Edge * 2) / ((def.Height + 1) * WorldView.Tile));

    /// <summary>Så långt under husets mitt slutar knapparna i den zoomen.</summary>
    public static float Below(BuildingDef def, float zoom) => (def.Height / 2f + 1) * WorldView.Tile * zoom + 4 + Key;

    /// <summary>Krysset och bocken till huset man håller i, eller null när de inte syns.</summary>
    public Rect2? Keys => Visible && _no.Visible ? _no.GetRect().Merge(_yes.GetRect()) : null;

    /// <summary>Vad ett tryck på kartan gör just nu, eller en tom rad när det väljer som vanligt.</summary>
    private string Says() => _hud.Tools.Current switch
    {
        MapTools.Tool.Path when _hud.HasLaidOut => "Dra dit stigen ska gå. Tryck på en utlagd ruta för att ta bort den.",
        MapTools.Tool.Gravel when _hud.HasLaidOut => "Dra över stigen som ska grusas. Tryck på en beställd ruta för att ta bort gruset.",
        MapTools.Tool.Build when _hud.HasLaidOut => $"Dra där du vill ha {NarratorLines.Small(_hud.Tools.Placing!.Name)}. Tryck på en utlagd ruta för att ta bort den.",
        MapTools.Tool.Path => "Dra dit stigen ska gå. Två fingrar flyttar kartan.",
        MapTools.Tool.Gravel => "Dra över stigen som ska grusas. Två fingrar flyttar kartan.",
        MapTools.Tool.Demolish => "Dra över det som ska bort, eller tryck på ett hus.",
        MapTools.Tool.Build when _hud.Tools.Placing is { IsWall: true } wall => $"Dra där du vill ha {NarratorLines.Small(wall.Name)}. Två fingrar flyttar kartan.",
        MapTools.Tool.Trap => "Tryck där fällan ska ligga.",
        MapTools.Tool.March => "Tryck dit de ska gå.",
        MapTools.Tool.Attack => "Tryck på det de ska anfalla.",
        MapTools.Tool.Point => "Tryck på platsen du vill visa.",
        MapTools.Tool.None when _hud.ScoutSelected => $"Tryck dit {_hud.ScoutName} ska gå.",
        MapTools.Tool.None when _hud.SelectedGroups.Count > 0 && !Orders.CanFight => "Tryck på marken: gå dit.",
        MapTools.Tool.None when _hud.SelectedGroups.Count > 0 => "Tryck på marken: gå dit. Tryck på en fiende: anfall.",
        _ => "",
    };

    public override void _Process(double delta)
    {
        _hud.Tools.TakeBack();
        // Rutan med varor till en lagkamrat tar halva kartan på en telefon. Huset man höll i ligger kvar tills den stängs.
        Visible = Tablet.Fingers && !_hud.Blocked && !_hud.IsReplay && !_hud.IsOpening && !_hud.GiftCoversCorner;
        if (!Visible) return;
        var tools = _hud.Tools;
        string says = Says();
        bool groups = tools.Current is MapTools.Tool.None or MapTools.Tool.Attack or MapTools.Tool.March && _hud.SelectedGroups.Count > 0;
        _row.Visible = says != "";
        // De tänds först när de har fått sin plats: annars står de i skärmens hörn om något går fel på vägen.
        bool holds = tools.HasHouse && !IsCarrying;
        if (!holds) _no.Visible = _yes.Visible = false;
        if (_row.Visible)
        {
            _text.Text = _over.Text = says;
            _text.Visible = !groups;
            // På en telefon ligger bubblan ovanför raden, och då är knapparna nog.
            bool crowded = Phone.IsOn && _hud.Bubble?.Invoke() is not null;
            _over.Visible = groups && !crowded && (tools.Current != MapTools.Tool.None || tools.OrdersGiven < Learned);
            bool hero = groups && _hud.HeroSelected && _hud.Tricks.Slots.Count > 0 && (!Phone.IsOn || _hud.SelectedGroups.Count == 1);
            ShowTricks(hero);
            ShowFace(groups);
            var orders = Orders;
            bool gives = groups && !(hero && Phone.IsOn);
            // Så länge gruppen har låst sig ligger Reträtt på Stormas plats, och hos den som skjuter jämt.
            bool back = gives && orders.ShowsRetreat;
            (_attack.Visible, _storm.Visible, _retreat.Visible, _halt.Visible) = (gives && orders.CanFight, gives && !back && orders.EverStorms, back, gives);
            bool held = _swap.Holds(_hud, back);
            if (groups)
            {
                _attack.SetChosen(tools.Current == MapTools.Tool.Attack);
                _storm.Disabled = held || !orders.CanStorm;
                _storm.SetChosen(orders.IsStorming);
                _retreat.Disabled = held || !orders.CanRetreat;
                _retreat.SetChosen(orders.IsRetreating);
            }
            _undo.Visible = _done.Visible = tools.Draws;
            _drop.Visible = !tools.Draws;
            _undo.Disabled = !tools.CanUndo;
            _row.Size = _row.GetCombinedMinimumSize();
            _row.Position = Size - _row.Size - new Vector2(Corner, Edge);
        }
        if (holds) PlaceKeys(tools.Placing!);
    }

    /// <summary>Den valda gruppens porträtt på telefonen, tills arméfliken är framme. Till vänster, så att de andra står kvar när det går.</summary>
    private void ShowFace(bool groups)
    {
        _face.Visible = Phone.IsOn && groups && !_hud.DrawerOpen && _hud.SelectedGroups.Count > 0;
        if (!_face.Visible) return;
        var unit = _hud.Data.Units[_hud.State.Groups[_hud.SelectedGroups[0]].Unit];
        if (_faceOf == unit.Index && _face.GetChildCount() > 0) return;
        _faceOf = unit.Index;
        _face.Clear();
        var b = IconButton.WithPicture(Icons.Unit(_hud.Data, unit, _hud.Faction, 32), Key, Style.BigButton);
        (b.Caption, b.SizeFlagsVertical) = ("Fler order", SizeFlags.ShrinkCenter);
        _hud.Card.Explain(b, c => c.Title("Fler order").Line("Öppnar arméfliken med gruppen vald: humöret, skotten och resten av orderna. Ett dubbeltryck på gruppen gör samma sak."));
        _face.AddChild(b.OnPress(_hud.ShowChosen));
    }

    /// <summary>Knapparna byggs om när matchen är en annan: ett laddat spel kan ha andra regler.</summary>
    private void ShowTricks(bool show)
    {
        _hero.Visible = show;
        if (!show) return;
        if (_slots != _hud.Tricks.Slots)
        {
            _slots = _hud.Tricks.Slots;
            _tricks.Clear();
            _hero.Clear();
            foreach (var slot in _slots)
            {
                var button = _hud.Tricks.Button(slot, Vector2.One * Key, 34);
                _tricks.Add((slot, button));
                _hero.AddChild(button);
            }
            _home = null;
            if (!_hud.IsField) _hero.AddChild(_home = _hud.Home.Button(Vector2.One * Key, 34));
        }
        if (_home is not null) _hud.Home.Refresh(_home);
        foreach (var (slot, button) in _tricks) _hud.Tricks.Refresh(button, slot);
    }

    /// <summary>Under huset, eller ovanför när det inte får plats där. Är huset utanför bild står knapparna vid kanten åt det hållet.</summary>
    private void PlaceKeys(BuildingDef def)
    {
        _yes.Dim = !_hud.Tools.CanPlace(def, MapTools.OriginFor(def, _hud.Tools.Hover));
        var middle = _hud.Tools.Middle;
        float half = def.Height * WorldView.Tile / 2f;
        var below = _hud.OnScreen(middle + new Vector2(0, half + WorldView.Tile));
        var size = new Vector2(KeysWide, Key);
        var at = new Vector2(below.X - size.X / 2, below.Y + 4);
        var least = new Vector2(Hud.MapLeft + Edge, Mathf.Max(72, _hud.AlarmBottom + 4));
        if (at.Y + size.Y > Size.Y - Edge)
        {
            float above = _hud.OnScreen(middle - new Vector2(0, half)).Y - size.Y - WorldView.Tile * 0.9f * _hud.Camera.Zoom.X;
            // På en telefon kan lappen uppe till höger ligga där. Då står de längst ner, på huset.
            bool taken = Phone.IsOn && _hud.CornerNote?.Intersects(new Rect2(at.X, Mathf.Max(above, least.Y), size)) == true;
            at.Y = taken ? Size.Y - size.Y - Edge : above;
        }
        at = at.Min(Size - size - Vector2.One * Edge).Max(least);
        // Porträttet är det första av det rådgivaren tar, om rådgivaren är där. Bubblan flyttar sig själv.
        foreach (var portrait in _hud.Taken?.Invoke().Take(1) ?? Enumerable.Empty<Rect2>())
        {
            if (!portrait.Intersects(new Rect2(at, size))) continue;
            float aside = Mathf.Max(least.X, portrait.Position.X - size.X - 6);
            // Står rutan om huset där är det ovanför porträttet de ska stå, om än en bit upp på huset.
            if (_hud.Card is { IsKept: true } card && card.GetRect().Intersects(new Rect2(new Vector2(aside, at.Y), size))) at.Y = portrait.Position.Y - size.Y - 4;
            else at.X = aside;
        }
        (_no.Position, _yes.Position) = (at, at + new Vector2(Key + Handle, 0));
        _no.Size = _yes.Size = Vector2.One * Key;
        _no.Visible = _yes.Visible = true;
    }
}
