using System.Collections.Generic;
using System.Linq;
using Godot;
using Hallonkriget.Game.View;
using Hallonkriget.Sim.Data;

namespace Hallonkriget.Game.Ui;

/// <summary>
/// Det man har i handen när man spelar med fingrarna: vad ett tryck på kartan gör just nu, och knapparna som annars är höger
/// musknapp. Raden ligger bredvid rådgivaren, där högra tummen är. För ett hus som ska ställas ut är det i stället en bock och ett
/// kryss under huset, och de följer det.
///
/// Finns bara på en surfplatta, och syns inte så länge man spelar med en mus. Vad fingrarna gör står i MapTools.Fingers.cs.
/// </summary>
public sealed partial class HandBar : Control
{
    private const float Key = 58, TextWidth = 158, Corner = 128, Edge = 8;

    /// <summary>Så långt är det mellan krysset och bocken. Där emellan går det att ta tag i huset.</summary>
    private const float Handle = 44;

    private readonly Hud _hud;
    private readonly PanelContainer _row = new() { MouseFilter = MouseFilterEnum.Stop };
    private readonly Label _text = Style.Text("", Style.SmallSize);
    private readonly IconButton _undo, _drop, _done, _no, _yes;

    /// <summary>Huset bärs i fingret just nu: då skulle knapparna bara vara i vägen.</summary>
    public bool IsCarrying { get; set; }

    public HandBar(Hud hud)
    {
        _hud = hud;
        MouseFilter = MouseFilterEnum.Ignore;
        SetAnchorsPreset(LayoutPreset.FullRect);
        IconButton Button(string icon, System.Action press) => new IconButton(Icons.Symbol(icon), Key, Style.BigButton) { IconSize = Key * 0.7f, SizeFlagsVertical = SizeFlags.ShrinkCenter }.OnPress(press);
        _undo = Button("vand_vanster", () => _hud.Tools.Undo());
        _drop = Button("stang", () => _hud.Cancel());
        _done = Button("klart", () => _hud.Cancel());
        _no = Button("stang", () => _hud.Cancel());
        _yes = Button("klart", () => _hud.Tools.SetDown());
    }

    public override void _Ready()
    {
        _row.AddThemeStyleboxOverride("panel", Style.Nine("pratbubbla"));
        var row = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        row.AddThemeConstantOverride("separation", 8);
        Style.Wrapped(_text, TextWidth);
        this.With(_row.With(row.With(_text, _undo, _drop, _done)), _no, _yes);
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

    /// <summary>Vad ett tryck på kartan gör just nu, eller en tom rad när det väljer som vanligt.</summary>
    private string Says() => _hud.Tools.Current switch
    {
        MapTools.Tool.Path => "Dra dit stigen ska gå. Två fingrar flyttar kartan.",
        MapTools.Tool.Gravel => "Dra över stigen som ska grusas. Två fingrar flyttar kartan.",
        MapTools.Tool.Demolish => "Dra över det som ska bort, eller tryck på ett hus.",
        MapTools.Tool.Build when _hud.Tools.Placing is { IsWall: true } wall => $"Dra där du vill ha {NarratorLines.Small(wall.Name)}. Två fingrar flyttar kartan.",
        MapTools.Tool.Trap => "Tryck där fällan ska ligga.",
        MapTools.Tool.March => "Tryck dit de ska gå.",
        MapTools.Tool.Attack => "Tryck på det de ska anfalla.",
        MapTools.Tool.Point => "Tryck på platsen du vill visa.",
        MapTools.Tool.None when _hud.ScoutSelected => $"Tryck dit {_hud.ScoutName} ska gå.",
        MapTools.Tool.None when _hud.SelectedGroups.Count > 0 => "Tryck på marken: gå dit. Tryck på en fiende: anfall.",
        _ => "",
    };

    public override void _Process(double delta)
    {
        _hud.Tools.TakeBack();
        Visible = Tablet.Fingers && !_hud.Blocked && !_hud.IsReplay && !_hud.IsOpening;
        if (!Visible) return;
        var tools = _hud.Tools;
        string says = Says();
        _row.Visible = says != "";
        _no.Visible = _yes.Visible = tools.HasHouse && !IsCarrying;
        if (_row.Visible)
        {
            _text.Text = says;
            _undo.Visible = _done.Visible = tools.Draws;
            _drop.Visible = !tools.Draws;
            _undo.Disabled = !tools.CanUndo;
            _row.Size = _row.GetCombinedMinimumSize();
            _row.Position = Size - _row.Size - new Vector2(Corner, Edge);
        }
        if (_no.Visible) PlaceKeys(tools.Placing!);
    }

    /// <summary>Under huset, eller ovanför när det inte får plats där. Är huset utanför bild står knapparna vid kanten åt det hållet.</summary>
    private void PlaceKeys(BuildingDef def)
    {
        _yes.Dim = !_hud.Tools.CanPlace(def, MapTools.OriginFor(def, _hud.Tools.Hover));
        var middle = _hud.Tools.Middle;
        float half = def.Height * WorldView.Tile / 2f;
        var below = _hud.OnScreen(middle + new Vector2(0, half + WorldView.Tile));
        var size = new Vector2(Key * 2 + Handle, Key);
        var at = new Vector2(below.X - size.X / 2, below.Y + 4);
        if (at.Y + size.Y > Size.Y - Edge) at.Y = _hud.OnScreen(middle - new Vector2(0, half)).Y - size.Y - WorldView.Tile * 0.9f * _hud.Camera.Zoom.X;
        var least = new Vector2(Hud.PanelWidth + Edge, 64);
        at = at.Clamp(least, Size - size - Vector2.One * Edge);
        // Porträttet är det första av det rådgivaren tar. Bubblan flyttar sig själv.
        if (_hud.Taken?.Invoke().First() is { } portrait && portrait.Intersects(new Rect2(at, size))) at.X = Mathf.Max(least.X, portrait.Position.X - size.X - 6);
        (_no.Position, _yes.Position) = (at, at + new Vector2(Key + Handle, 0));
        _no.Size = _yes.Size = Vector2.One * Key;
    }
}
