using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Hallonkriget.Game.View;
using Hallonkriget.Sim.Buildings;

namespace Hallonkriget.Game.Ui;

/// <summary>
/// Bladet i förrådsfliken om de egna husen som har stått still mest de senaste tio minuterna, med orsaken och hur länge (Bottlenecks). Ett
/// klick på en rad flyttar kameran till huset och väljer det. Stänger man huset ligger bladet kvar.
///
/// Raderna har fasta platser, och ordningen ändras inte medan musen är på dem: då skulle klicket hamna på ett annat hus.
/// </summary>
public sealed partial class IdleSheet
{
    private const float Picture = 32, TimeWidth = 44;

    private readonly Hud _hud;

    public IdleSheet(Hud hud) => _hud = hud;

    public bool IsOpen { get; set; }

    private List<Bottleneck> Worst => _hud.Bottlenecks.Worst(_hud.State, _hud.Me);

    /// <summary>Raden överst i förrådsfliken som öppnar bladet, och det som håller antalet på den rätt.</summary>
    public (Button Button, Action Live) Opener()
    {
        var open = new Button { FocusMode = Control.FocusModeEnum.None, CustomMinimumSize = new Vector2(0, Phone.Tall(30)) };
        var count = Style.Small("");
        open.Containing(Row(6).With(Style.Text("Hus som står still", Style.SmallSize).Fill(), count, Style.Text("›")), 10);
        open.OnPress(() =>
        {
            IsOpen = true;
            _hud.RefreshSoon();
        });
        return (open, () => count.Text = Worst.Count(w => w.Now) is > 0 and var now ? now.ToString() : "");
    }

    /// <summary>Lägger ut bladet på sidan. Det som kommer tillbaka håller raderna rätt.</summary>
    public Action Build(Page page, Action close)
    {
        var back = new IconButton(Icons.Symbol("stang"), Phone.Tall(32)) { IconSize = 20, SizeFlagsVertical = Control.SizeFlags.ShrinkBegin };
        back.OnPress(close);
        _hud.Card.Explain(back, c => c.Title("Tillbaka till varorna (Esc)"));
        var title = new VBoxContainer().Fill();
        title.AddThemeConstantOverride("separation", 0);
        page.AddChild(Row(6).With(title.With(Style.Heading("Hus som står still"), Style.Small("De senaste tio minuterna")), back));

        var none = Style.Wrapped(Style.Text("", Style.SmallSize), Hud.InnerWidth);
        page.AddChild(none);
        var rows = Enumerable.Range(0, Bottlenecks.Most).Select(_ => new IdleRow(_hud)).ToList();
        foreach (var row in rows) page.AddChild(row);
        return () =>
        {
            var worst = Worst;
            if (rows.Any(r => r.Visible && r.IsHovered()) && rows.Where(r => r.Visible).All(r => worst.Any(w => w.House == r.House)))
                worst = rows.Where(r => r.Visible).Select(r => worst.First(w => w.House == r.House)).ToList();
            for (int i = 0; i < rows.Count; i++) rows[i].Set(i < worst.Count ? worst[i] : null);
            none.Visible = worst.Count == 0;
            none.Text = _hud.Bottlenecks.Counted < Bottlenecks.Least ? "Räkningen har just börjat. Titta igen om en minut." : "Inget hus har stått still i mer än en minut.";
        };
    }

    private static HBoxContainer Row(int separation)
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", separation);
        return row;
    }

    /// <summary>Ett hus: bilden, vad det väntar på och hur länge det har stått.</summary>
    private sealed partial class IdleRow : Button
    {
        private readonly Hud _hud;
        private readonly IconView _picture;
        private readonly Label _text = Style.Wrapped(Style.Text("", Style.SmallSize), Hud.InnerWidth - Picture - TimeWidth - 20);
        private readonly Label _time = Style.Small("").Aligned(HorizontalAlignment.Right);
        private Building? _pressed;

        public Building? House { get; private set; }

        public IdleRow(Hud hud)
        {
            _hud = hud;
            FocusMode = FocusModeEnum.None;
            Visible = false;
            CustomMinimumSize = new Vector2(0, Phone.Tall(46));
            _picture = new IconView("", Picture);
            _time.CustomMinimumSize = new Vector2(TimeWidth, 0);
            _text.VerticalAlignment = VerticalAlignment.Center;
            this.Containing(Row(4).With(_picture, _text, _time), 6);
            // Raden kan få ett annat hus medan fingret är nere. Det är huset man tryckte på som gäller.
            ButtonDown += () => _pressed = House;
            this.OnPress(() =>
            {
                if (_pressed is not { } b) return;
                _hud.SelectBuilding(b.Id);
                _hud.LookAt(new Vector2(b.Origin.X + b.Def.Width / 2f, b.Origin.Y + b.Def.Height / 2f) * WorldView.Tile);
            });
        }

        public void Set(Bottleneck? stop)
        {
            Visible = stop is not null;
            House = stop?.House;
            if (stop is null) return;
            _picture.Path = Icons.House(stop.House.Def, _hud.Faction) ?? Icons.Symbol("bygg");
            _text.Text = Bottlenecks.Text(_hud.Data, stop);
            _time.Text = Bottlenecks.Minutes(stop.Seconds);
        }
    }
}
