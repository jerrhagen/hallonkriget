using System.Collections.Generic;
using System.Linq;
using Godot;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Commands;

namespace Hallonkriget.Game.Ui;

/// <summary>
/// Varor till en lagkamrat: det som ligger i förråden, och ett klick skickar. Lasset är framme efter en halv minut, och det
/// som är på väg står ovanför. Rutan öppnas från lappen med spelarna (PlayersNote) och ligger under den.
/// </summary>
public partial class GiftBox : PanelContainer
{
    private const int Few = 5;
    private static readonly int Columns = Phone.IsOn ? 7 : 5;

    private readonly Hud _hud;
    private readonly VBoxContainer _rows = new();
    private readonly Dictionary<int, GoodCell> _cells = new();
    private Label _under = null!;
    private GridContainer _grid = null!;

    /// <summary>Bara på en telefon: sent i en match finns det fler varor än skärmen är hög.</summary>
    private ScrollContainer? _scroll;
    private int _to = -1;
    private string _shape = "";

    /// <summary>Lappens underkant.</summary>
    public float Below { get; set; } = 40;

    public GiftBox(Hud hud)
    {
        _hud = hud;
        Visible = false;
        (AnchorLeft, AnchorRight) = (1, 1);
        GrowHorizontal = GrowDirection.Begin;
    }

    public override void _Ready()
    {
        AddThemeStyleboxOverride("panel", Style.Nine("pratbubbla"));
        _rows.AddThemeConstantOverride("separation", 6);
        AddChild(_rows);
    }

    public void Toggle(int player)
    {
        Visible = !Visible || _to != player;
        (_to, _shape) = (player, "");
        Refresh();
    }

    /// <summary>Svarar ja om den var öppen.</summary>
    public bool Close()
    {
        bool open = Visible;
        Visible = false;
        return open;
    }

    /// <summary>Det som finns kvar när det som redan är beställt har åkt.</summary>
    private int Stored(int good) => _hud.InStorage(good) - _hud.Waiting.Sending(good);

    public void Refresh()
    {
        if (!Visible) return;
        if (_hud.State.Players[_to].Defeated || _hud.Player.Defeated)
        {
            Visible = false;
            return;
        }
        var goods = Catalog.GoodGroups.SelectMany(g => g).Select(_hud.Data.GoodIndex).Where(g => _hud.InStorage(g) > 0).ToList();
        string shape = $"{_to}/{string.Join(",", goods)}";
        if (shape != _shape)
        {
            _shape = shape;
            Build(goods);
        }
        foreach (var (good, cell) in _cells)
        {
            cell.Set(Stored(good));
            cell.Disabled = Stored(good) <= 0;
        }
        var underway = _hud.State.Parcels.Where(p => p.From == _hud.Me && p.To == _to).ToList();
        _under.Text = underway.Count == 0 ? Tablet.Point($"Ett klick skickar {NarratorLines.Word(Few)}, med skift så många som får plats på lasset, {GameState.ParcelMax}.", $"Ett tryck skickar {NarratorLines.Word(Few)}. Håll kvar för att skicka {GameState.ParcelMax}.")
            : $"På väg: {string.Join(", ", underway.GroupBy(p => p.Good).Select(g => $"{g.Sum(p => p.Count)} {_hud.Data.Goods[g.Key].Name.ToLowerInvariant()}"))}. Framme om {(underway[0].ArrivesAt - _hud.State.TickCount) / GameState.TicksPerSecond + 1} s.";
        float top = Phone.IsOn ? Mathf.Max(Below, _hud.CornerTop(GetCombinedMinimumSize().X)) : Below;
        if (_scroll is not null)
        {
            _scroll.CustomMinimumSize = Vector2.Zero;
            float room = GetViewportRect().Size.Y - top - GetCombinedMinimumSize().Y - 4, all = _grid.GetCombinedMinimumSize().Y;
            _scroll.CustomMinimumSize = new Vector2(0, Mathf.Clamp(room, GoodCell.Height, Mathf.Max(GoodCell.Height, all)));
        }
        Size = Vector2.Zero;
        (OffsetLeft, OffsetRight, OffsetTop) = (-8, -8, top);
    }

    private void Build(List<int> goods)
    {
        _rows.Clear();
        _cells.Clear();
        var close = new IconButton(Icons.Symbol("stang"), Phone.Tall(28)) { IconSize = 18 };
        close.OnPress(() => Close());
        _rows.AddChild(new HBoxContainer().With(Style.Heading($"Till {_hud.Called(_to)}").Fill(), close));
        _grid = new GridContainer { Columns = Columns };
        foreach (int good in goods)
        {
            var cell = new GoodCell(Icons.Good(_hud.Data, good), pressable: true);
            void Send(int most)
            {
                _hud.Submit(CommandType.SendGoods, _to, good, Mathf.Min(Stored(good), most));
                Refresh();
            }
            cell.OnPress(() => Send(Input.IsKeyPressed(Key.Shift) ? GameState.ParcelMax : Few));
            _hud.Card.Explain(cell, c =>
            {
                c.Title(_hud.Data.Goods[good].Name);
                // Knappen säger det som åker, också när det inte finns så många.
                int most = Mathf.Min(Stored(good), GameState.ParcelMax);
                c.Do($"Skicka {(most > 0 ? Mathf.Min(most, Few) : Few)}", () => Send(Few), most > 0);
                if (most > Few) c.Do($"Skicka {most}", () => Send(GameState.ParcelMax));
            });
            _grid.AddChild(cell);
            _cells[good] = cell;
        }
        _under = Style.Wrapped(Style.Small(""), Columns * (GoodCell.Width + 3));
        if (goods.Count == 0) _rows.AddChild(Style.Text("Förråden är tomma."));
        // Texten ovanför, för varans namn kommer under musen.
        _scroll = Phone.IsOn ? new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled }.Rolling(_grid) : null;
        _rows.With(_under, _scroll is null ? _grid : _scroll);
    }
}
