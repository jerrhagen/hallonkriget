using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Hallonkriget.Game.View;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Buildings;

namespace Hallonkriget.Game.Ui;

/// <summary>
/// Översikten över hela gården, på ett blad i menyn (GameMenu) som öppnas från förrådsfliken. Tre flikar: vad varje hus tid har gått till,
/// varornas väg genom gården, och kurvor över matchen. Allt räknas på de senaste tio minuterna eller hela matchen. Räkningen är
/// Bottlenecks och FarmBooks, och här syns bara det egna.
///
/// Ett klick på ett hus lägger undan bladet, flyttar kartan dit och väljer huset, som i listan över husen som står still (IdleSheet).
/// Matchen står still medan bladet är framme. Mot andra går den vidare, och då följer talen med.
///
/// När matchen är slut öppnas bladet från slutscenen (EndScene, MissionEnd). Då heter det Statistik och visar hela matchen från början, husen som blev tagna är
/// med, och det finns ingen karta att gå till och inget råd att ge.
/// </summary>
public partial class FarmPage : Sheet
{
    private const float Widest = 960, Tallest = 684;

    /// <summary>Fliken och tiden som var valda när bladet stängdes.</summary>
    private static int _tab;
    private static bool _whole;

    private readonly Hud _hud;
    private readonly Action _close;
    private readonly bool _over;
    private readonly List<Button> _tabs = new();
    private readonly List<Control> _parts = new();
    private readonly Card.NameTag _tag = new() { TopLevel = true, Visible = false };
    private readonly List<HouseRow> _houses = new();
    private readonly List<GoodRow> _goods = new();
    private readonly List<Curve> _curves = new();
    private readonly VBoxContainer _houseList = new(), _goodList = new();
    private readonly Label _noHouses = Style.Small("Räkningen har just börjat."), _noGoods = Style.Small("Räkningen har just börjat.");
    private readonly Label _room = Style.Small("");

    /// <summary>Vad det valda är. På telefonen får raden inte plats, och där säger knapparna samma sak.</summary>
    private readonly ChoiceLine<bool>? _about = Phone.IsOn ? null : new(290, new[] { (false, "De senaste tio minuterna."), (true, "Hela matchen, eller sedan den laddades.") });
    private int _shown = -1;

    /// <param name="over">Matchen är slut, och bladet ligger på slutscenen.</param>
    public FarmPage(Hud hud, Action close, bool over = false) : base(over ? "Statistik" : "Hela gården", 0, close)
    {
        (_hud, _close, _over) = (hud, close, over);
        if (over) _whole = true;
    }

    /// <summary>Bladets bredd inuti ramen.</summary>
    private float Inner => CustomMinimumSize.X - 36;

    public override void _Ready()
    {
        var room = GetViewportRect().Size;
        float beside = Phone.IsOn ? 2 * Mathf.Max(Phone.Left, Phone.Right) : _over ? 0 : Hud.PanelWidth;
        CustomMinimumSize = new Vector2(Mathf.Min(Widest, room.X - beside - 16), Mathf.Min(Tallest, room.Y - 20));
        bool narrow = CustomMinimumSize.X < 700;
        Rows.AddThemeConstantOverride("separation", Phone.IsOn ? 6 : 10);

        var top = (HBoxContainer)Rows.GetChild(0);
        if (narrow) ((Label)top.GetChild(0)).Text = "";
        var tabs = new HBoxContainer { SizeFlagsVertical = SizeFlags.ShrinkCenter };
        tabs.AddThemeConstantOverride("separation", 3);
        foreach (string name in new[] { "Husen", "Varorna", "Kurvor" })
        {
            int at = _tabs.Count;
            var b = MenuParts.Button(name, Phone.Tall(32));
            b.CustomMinimumSize = new Vector2(84, Phone.Tall(32));
            b.AddToGroup(Valprov.Tabs);
            _tabs.Add(b.OnPress(() => ShowPart(at)));
            tabs.AddChild(b);
        }
        var time = new Choice<bool>(_whole, whole => { _whole = whole; if (_about is not null) _about.Chosen = whole; Refresh(true); }, 84, (false, "10 min"), (true, "Hela matchen")) { SizeFlagsVertical = SizeFlags.ShrinkCenter };
        foreach (var b in time.GetChildren().OfType<Button>()) b.CustomMinimumSize = new Vector2(b.GetIndex() == 0 ? 70 : 112, b.CustomMinimumSize.Y);
        if (_about is not null) _about.Chosen = _whole;
        var apart = new Control { CustomMinimumSize = new Vector2(narrow ? 0 : 12, 0), MouseFilter = MouseFilterEnum.Ignore };
        top.With(time, apart, tabs);
        top.MoveChild(time, 1);
        top.MoveChild(apart, 2);
        top.MoveChild(tabs, 3);

        var body = new MarginContainer { SizeFlagsVertical = SizeFlags.ExpandFill };
        foreach (var part in new[] { Houses(), Goods(), Curves() })
        {
            _parts.Add(part);
            body.AddChild(part);
        }
        Rows.With(_room, body);
        AddChild(_tag);
        ShowPart(_tab);
    }

    private void ShowPart(int chosen)
    {
        _tab = chosen;
        _tag.Visible = false;
        for (int i = 0; i < _tabs.Count; i++)
        {
            _parts[i].Visible = i == chosen;
            MenuParts.SetChosen(_tabs[i], i == chosen);
        }
        Refresh(true);
    }

    /// <summary>Mot andra går matchen vidare medan man läser.</summary>
    public override void _Process(double delta) => Refresh(false);

    private void Refresh(bool now)
    {
        if (!now && _shown == _hud.Bottlenecks.Whole) return;
        _shown = _hud.Bottlenecks.Whole;
        ShowRoom();
        if (_tab == 0) ShowHouses(now);
        else if (_tab == 1) ShowGoods();
        else foreach (var curve in _curves) curve.Set(_hud.Books.Curve(_whole));
    }

    /// <summary>
    /// Raden överst, likadan på alla flikarna: står husen med fullt är det förråden eller bärarna det beror på. Den finns där också när inget
    /// är fel, så att bladet ligger still.
    /// </summary>
    private void ShowRoom()
    {
        var (stored, room) = FarmBooks.Room(_hud.State, _hud.Me);
        var note = _over ? StoreNote.Room : _hud.Books.Note(_hud.State, _hud.Me, _hud.Bottlenecks);
        bool CanGet(string house) => !_hud.IsReplay && _hud.InPlay(_hud.Data.Building(house));
        _room.Text = note switch
        {
            StoreNote.Full => $"Förråden är {(stored < room ? "nästan " : "")}fulla, {stored} av {room} varor. Då kan ingen bära mer dit från husen.{(CanGet("boden") ? " Bygg en bod till." : "")}",
            StoreNote.Carriers => $"Förråden har plats, {stored} av {room} varor, men bärarna hinner inte hämta allt från husen.{(CanGet("lillstugan") ? " Utbilda fler bärare." : "")}",
            _ when room == 0 => "Gården har inget förråd kvar.",
            _ => $"I förråden ligger {stored} av {room} varor.",
        };
        _room.AddThemeColorOverride("font_color", note == StoreNote.Room ? Style.Faded : Style.Red);
    }

    private static HBoxContainer Row(int separation)
    {
        var row = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        row.AddThemeConstantOverride("separation", separation);
        return row;
    }

    /// <summary>En lista som rullar, med en rad ovanför. beside är luft i den raden, lika bred som rullisten när den är framme.</summary>
    private static VBoxContainer Listed(Control head, VBoxContainer list, Label none, Control? beside = null)
    {
        var part = new VBoxContainer();
        part.AddThemeConstantOverride("separation", 6);
        list.AddThemeConstantOverride("separation", 3);
        list.AddChild(none);
        var scroll = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, SizeFlagsVertical = SizeFlags.ExpandFill };
        scroll.Rolling(list.Fill());
        if (beside is not null)
        {
            var bar = scroll.GetVScrollBar();
            void Fit() => beside.CustomMinimumSize = new Vector2(bar.Visible ? ControlExtensions.BarWidth + 3 : 0, 0);
            bar.VisibilityChanged += Fit;
            Fit();
        }
        return part.With(head, scroll);
    }

    // ---- Husen ----

    /// <summary>Det ett hus tid går till: namnet, färgen, och texten på den.</summary>
    private static readonly (string Name, Color Color, Color Ink, Func<HouseShare, int> Of)[] Times =
    {
        ("Arbetar", Style.Working, Style.PaperLight, h => h.Work),
        ("Väntar på varor", Style.Short, Style.Ink, h => h.Short),
        ("Har fullt", Style.Full, Style.PaperLight, h => h.Full),
        ("Utan arbetare", Style.Vacant, Style.PaperLight, h => h.Vacant),
        ("Äter eller vilar", Style.Away, Style.Ink, h => h.Away),
    };

    private Control Houses()
    {
        var legend = Row(Phone.IsOn ? 10 : 16);
        foreach (var (name, color, _, _) in Times)
            legend.AddChild(Row(5).With(new ColorRect { Color = color, CustomMinimumSize = new Vector2(13, 13), SizeFlagsVertical = SizeFlags.ShrinkCenter, MouseFilter = MouseFilterEnum.Ignore }, Style.Small(name)));
        if (_about is not null)
        {
            legend.AddChild(new Control { MouseFilter = MouseFilterEnum.Ignore }.Fill());
            legend.AddChild(_about);
        }
        return Listed(legend, _houseList, _noHouses);
    }

    private void ShowHouses(bool sort)
    {
        var shares = _hud.Bottlenecks.Shares(_hud.State, _hud.Me, _whole, taken: _over);
        // Ordningen ändras inte medan musen är på en rad: då skulle klicket hamna på ett annat hus.
        if (!sort && _houses.Any(r => r.Visible && r.IsHovered()))
        {
            var before = _houses.Where(r => r.Visible).Select(r => r.House).ToList();
            shares = shares.OrderBy(h => before.IndexOf(h.House) is >= 0 and var at ? at : int.MaxValue).ToList();
        }
        while (_houses.Count < shares.Count)
        {
            var row = new HouseRow(this);
            _houses.Add(row);
            _houseList.AddChild(row);
        }
        for (int i = 0; i < _houses.Count; i++) _houses[i].Set(i < shares.Count ? shares[i] : null);
        _noHouses.Visible = shares.Count == 0;
    }

    private void GoTo(Building house)
    {
        _close();
        _hud.SelectBuilding(house.Id);
        _hud.LookAt(new Vector2(house.Origin.X + house.Def.Width / 2f, house.Origin.Y + house.Def.Height / 2f) * WorldView.Tile);
    }

    /// <summary>Ett hus: bilden, namnet med det som mest har stoppat det, och tiden som en delad stapel.</summary>
    private sealed partial class HouseRow : Button
    {
        private readonly FarmPage _page;
        private readonly IconView _picture = new("", 34);
        private readonly Label _name = Style.Text(""), _why = Style.Small("");
        private readonly Control _bar = new() { MouseFilter = MouseFilterEnum.Ignore, SizeFlagsVertical = SizeFlags.ShrinkCenter, CustomMinimumSize = new Vector2(0, 24) };
        private HouseShare? _share;
        private Building? _pressed;

        public Building? House => _share?.House;

        public HouseRow(FarmPage page)
        {
            _page = page;
            FocusMode = FocusModeEnum.None;
            ThemeTypeVariation = Style.FlatButton;
            CustomMinimumSize = new Vector2(0, Phone.Tall(46));
            float width = page.Inner > 800 ? 250 : page.Inner > 640 ? 200 : 180;
            foreach (var label in new[] { _name, _why })
            {
                label.CustomMinimumSize = new Vector2(width, 19);
                (label.ClipText, label.TextOverrunBehavior) = (true, TextServer.OverrunBehavior.TrimEllipsis);
            }
            var text = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore, Alignment = BoxContainer.AlignmentMode.Center };
            text.AddThemeConstantOverride("separation", 0);
            this.Containing(Row(8).With(_picture, text.With(_name, _why), _bar.Fill()), 4);
            _bar.Draw += DrawBar;
            _bar.Resized += _bar.QueueRedraw;
            ButtonDown += () => _pressed = House;
            if (page._over) Disabled = true;
            else this.OnPress(() => { if (_pressed is { } b) _page.GoTo(b); });
            if (Tablet.IsOn) return;
            MouseEntered += () => _page._tag.Show(Words(), _bar.GetGlobalRect(), _page.GetViewportRect().Size.X);
            MouseExited += () => _page._tag.Visible = false;
        }

        public void Set(HouseShare? share)
        {
            _share = share;
            Visible = share is not null;
            if (share is null) return;
            var hud = _page._hud;
            _picture.Path = Icons.House(share.House.Def, hud.Faction) ?? Icons.Symbol("bygg");
            _name.Text = share.House.Def.Name;
            // Kortare än en tiondel av tiden är vanlig väntan mellan två lass.
            _why.Text = share.House.IsTaken ? "blev taget" : share.Why is { } why && why.Seconds * 10 >= share.All ? Bottlenecks.Reason(hud.Data, _page._over ? why with { Now = false } : why) : "";
            _why.Visible = _why.Text != "";
            _bar.QueueRedraw();
        }

        /// <summary>"Arbetar 62 % · Väntar på varor 38 %".</summary>
        private string Words() => _share is not { } h ? "" : string.Join(" · ", Times.Where(t => t.Of(h) > 0).Select(t => $"{t.Name} {Percent(t.Of(h), h.All)}"));

        private static string Percent(int part, int all) => part * 100 < all ? "under 1 %" : $"{(part * 100 + all / 2) / all} %";

        private void DrawBar()
        {
            if (_share is not { } h) return;
            const float gap = 2;
            var font = GetThemeDefaultFont();
            float x = 0;
            foreach (var (_, color, ink, of) in Times)
            {
                int part = of(h);
                if (part == 0) continue;
                float width = _bar.Size.X * part / h.All;
                _bar.DrawRect(new Rect2(x, 0, Mathf.Max(1, width - gap), _bar.Size.Y), color);
                string text = Percent(part, h.All);
                if (font.GetStringSize(text, HorizontalAlignment.Left, -1, Style.SmallSize).X + 12 < width)
                    _bar.DrawString(font, new Vector2(x + 6, _bar.Size.Y / 2 + 5), text, HorizontalAlignment.Left, -1, Style.SmallSize, ink);
                x += width;
            }
        }
    }

    // ---- Varorna ----

    /// <summary>Kolumnernas bredd: en stapel med sitt tal, och det som ligger i förråden.</summary>
    private float FlowWidth => Inner > 800 ? 200 : Inner > 640 ? 120 : 100;
    private float StateWidth => Inner > 640 ? 165 : 130;
    private const float StoredWidth = 68;

    private Control Goods()
    {
        Label Head(string text, float width, HorizontalAlignment side = HorizontalAlignment.Left)
        {
            var label = Style.Small(text).Aligned(side);
            label.CustomMinimumSize = new Vector2(width, 0);
            return label;
        }
        // Raden och raderna under den har tio enheter mellan delarna, så luften för rullisten ligger inuti den sista.
        var beside = new Control { MouseFilter = MouseFilterEnum.Ignore };
        var head = Row(0).With(Row(10).With(Head("", 28), Head("Vara", 0).Fill(), Head("Gjort eller fått", FlowWidth), Head("Gått åt", FlowWidth), Head("I förråden", StoredWidth, HorizontalAlignment.Right), Head("", StateWidth)).Fill(), beside);
        return Listed(head, _goodList, _noGoods, beside);
    }

    private void ShowGoods()
    {
        var order = Catalog.GoodGroups.SelectMany(g => g).Select(_hud.Data.GoodIndex).ToList();
        var flows = _hud.Books.Flows(_hud.State, _hud.Me, _whole, _hud.Bottlenecks, order);
        // Efter matchen är det inget som tar slut eller fattas längre.
        if (_over) flows = flows.OrderBy(f => order.IndexOf(f.Good)).Select(f => f with { State = GoodState.Fine }).ToList();
        while (_goods.Count < flows.Count)
        {
            var row = new GoodRow(this);
            _goods.Add(row);
            _goodList.AddChild(row);
        }
        int most = flows.Select(f => Math.Max(f.In, f.Out)).DefaultIfEmpty(0).Max();
        for (int i = 0; i < _goods.Count; i++) _goods[i].Set(i < flows.Count ? flows[i] : null, most);
        _noGoods.Visible = flows.Count == 0;
    }

    /// <summary>En vara: vad som har kommit in och gått åt, vad som finns, och om den tar slut eller i vilket hus det är fullt av den.</summary>
    private sealed partial class GoodRow : HBoxContainer
    {
        private readonly FarmPage _page;
        private readonly IconView _picture = new("", 28);
        private readonly Label _name = Style.Text(""), _stored = Style.Text("").Aligned(HorizontalAlignment.Right), _state = Style.Text("", Style.SmallSize);
        private readonly Flow _in, _out;

        public GoodRow(FarmPage page)
        {
            _page = page;
            MouseFilter = MouseFilterEnum.Ignore;
            AddThemeConstantOverride("separation", 10);
            CustomMinimumSize = new Vector2(0, 32);
            (_in, _out) = (new Flow(page.FlowWidth), new Flow(page.FlowWidth));
            _stored.CustomMinimumSize = new Vector2(StoredWidth, 0);
            _state.CustomMinimumSize = new Vector2(page.StateWidth, 0);
            foreach (var label in new[] { _name, _state }) (label.ClipText, label.TextOverrunBehavior) = (true, TextServer.OverrunBehavior.TrimEllipsis);
            this.With(_picture, _name.Fill(), _in, _out, _stored, _state);
        }

        public void Set(GoodFlow? flow, int most)
        {
            Visible = flow is not null;
            if (flow is null) return;
            _picture.Path = Icons.Good(_page._hud.Data, flow.Good);
            _name.Text = _page._hud.Data.Goods[flow.Good].Name;
            _in.Set(flow.In, most);
            _out.Set(flow.Out, most);
            _stored.Text = flow.Stored.ToString();
            _state.Text = flow.State switch
            {
                GoodState.Gone => "Slut",
                GoodState.Ending => $"Slut om {flow.Minutes} min",
                GoodState.Heaping => $"Fullt {PersonTexts.In(flow.FullIn!.Def)}",
                GoodState.Plenty => "Nog i förråden",
                _ => "",
            };
            _state.AddThemeColorOverride("font_color", flow.State is GoodState.Gone or GoodState.Ending ? Style.Red : flow.State == GoodState.Plenty ? Style.Faded : Style.Ink);
        }
    }

    /// <summary>En stapel med talet efter sig.</summary>
    private sealed partial class Flow : Control
    {
        private int _count, _most;

        public Flow(float width)
        {
            CustomMinimumSize = new Vector2(width, 0);
            MouseFilter = MouseFilterEnum.Ignore;
        }

        public void Set(int count, int most)
        {
            if ((_count, _most) == (count, most)) return;
            (_count, _most) = (count, most);
            QueueRedraw();
        }

        public override void _Draw()
        {
            const float number = 40, high = 14;
            float width = _most == 0 ? 0 : (Size.X - number) * _count / _most;
            if (_count > 0) DrawRect(new Rect2(0, (Size.Y - high) / 2, Mathf.Max(2, width), high), Style.Chart);
            DrawString(GetThemeDefaultFont(), new Vector2(_count > 0 ? Mathf.Max(2, width) + 6 : 0, Size.Y / 2 + 5), _count.ToString(), HorizontalAlignment.Left, -1, Style.TextSize, _count > 0 ? Style.Ink : Style.Faded);
        }
    }

    // ---- Kurvorna ----

    private Control Curves()
    {
        var data = _hud.Data;
        Func<FarmBooks.Point, int> Stored(params string[] goods)
        {
            var which = goods.Select(data.GoodIndex).ToArray();
            return p => which.Sum(g => p.Stored[g]);
        }
        Curve Good(string id) => new(data.Goods[data.GoodIndex(id)].Name, Icons.Good(data, data.GoodIndex(id)), Stored(id));
        // Surrogatet är en egen vara bland Varorna. Den gård som kan rosta det dricker båda, och då säger namnet att båda är räknade.
        int surrogate = data.GoodIndex("surrogatkaffe");
        bool roasts = data.Buildings.Any(b => _hud.InPlay(b) && b.Recipes.Any(r => r.Out.Any(o => o.Good == surrogate)));
        _curves.AddRange(new[]
        {
            new Curve("Folk", Icons.Symbol("folk", _hud.Faction), p => p.People),
            new Curve("Soldater", Icons.Symbol("arme"), p => p.Soldiers),
            new Curve("Mat", Icons.Symbol("mata"), Stored(data.Foods.Select(f => data.Goods[f.Good].Id).Where(id => id != "kaffe").ToArray())),
            roasts ? new Curve("Kaffe och surrogat", Icons.Good(data, data.GoodIndex("kaffe")), Stored("kaffe", "surrogatkaffe")) : Good("kaffe"),
            Good("timmer"), Good("brador"), Good("ved"), Good("verktyg"),
        });
        var grid = new GridContainer { Columns = 4 };
        grid.AddThemeConstantOverride("h_separation", Phone.IsOn ? 14 : 22);
        grid.AddThemeConstantOverride("v_separation", Phone.IsOn ? 8 : 22);
        foreach (var curve in _curves)
        {
            curve.SizeFlagsVertical = SizeFlags.ExpandFill;
            grid.AddChild(curve.Fill());
        }
        return grid;
    }

    /// <summary>
    /// En sak över tiden, med sin egen skala. Överst står hur många det är nu, eller där man pekar. Minuterna under kurvan räknas från
    /// matchens början.
    /// </summary>
    private sealed partial class Curve : Control
    {
        private const float Head = 28, Foot = 18;

        private readonly string _name, _icon;
        private readonly Func<FarmBooks.Point, int> _of;
        private readonly InkBatch _ink = new();
        private IReadOnlyList<FarmBooks.Point> _points = Array.Empty<FarmBooks.Point>();
        private float _pointed = -1;

        public Curve(string name, string icon, Func<FarmBooks.Point, int> of)
        {
            (_name, _icon, _of) = (name, icon, of);
            CustomMinimumSize = new Vector2(0, 90);
            MouseFilter = MouseFilterEnum.Pass;
            MouseExited += () => Point(-1);
        }

        public void Set(IReadOnlyList<FarmBooks.Point> points)
        {
            _points = points;
            QueueRedraw();
        }

        public override void _GuiInput(InputEvent e)
        {
            if (e is InputEventMouse m) Point(m.Position.X);
        }

        private void Point(float x)
        {
            if (x == _pointed) return;
            _pointed = x;
            QueueRedraw();
        }

        public override void _Draw()
        {
            var font = GetThemeDefaultFont();
            void Write(string text, float x, float y, HorizontalAlignment side, Color color, int size = Style.SmallSize) => DrawString(font, new Vector2(x, y), text, side, Size.X - x, size, color);
            Icons.Draw(this, _icon, new Rect2(0, 0, 24, 24));
            Write(_name, 29, 17, HorizontalAlignment.Left, Style.Ink);
            float bottom = Size.Y - Foot, high = bottom - Head;
            if (_points.Count == 0)
            {
                DrawLine(new Vector2(0, bottom), new Vector2(Size.X, bottom), new Color(Style.Ink, 0.4f), 1.2f, true);
                return;
            }
            int first = _points[0].Second, last = _points[^1].Second, most = 1;
            foreach (var p in _points) most = Math.Max(most, _of(p));
            Vector2 At(FarmBooks.Point p) => new(last == first ? Size.X : Size.X * (p.Second - first) / (last - first), bottom - high * _of(p) / most);

            // Linjen där det var som flest, och marken.
            _ink.Line(new Vector2(0, Head), new Vector2(Size.X, Head), new Color(Style.Ink, 0.15f), 1);
            _ink.Line(new Vector2(0, bottom), new Vector2(Size.X, bottom), new Color(Style.Ink, 0.4f), 1.2f);
            // En punkt per enhet räcker. I en lång match är de flera, och då är det den högsta som syns.
            var line = new List<Vector2>();
            foreach (var p in _points)
            {
                var at = At(p);
                if (line.Count > 1 && at.X - line[^1].X < 1) line[^1] = new Vector2(line[^1].X, Mathf.Min(line[^1].Y, at.Y));
                else line.Add(at);
            }
            _ink.Line(System.Runtime.InteropServices.CollectionsMarshal.AsSpan(line), Style.Chart, 2);

            var shown = _points[^1];
            if (_pointed >= 0)
            {
                foreach (var p in _points) if (Mathf.Abs(At(p).X - _pointed) < Mathf.Abs(At(shown).X - _pointed)) shown = p;
                _ink.Line(new Vector2(At(shown).X, Head), new Vector2(At(shown).X, bottom), new Color(Style.Ink, 0.4f), 1);
            }
            _ink.Disc(At(shown), 4, Style.Chart);
            _ink.Show(this);

            Write(_of(shown).ToString(), 0, 18, HorizontalAlignment.Right, Style.Ink, Style.HeadSize);
            Write($"{first / 60} min", 0, Size.Y - 3, HorizontalAlignment.Left, Style.Faded, 13);
            Write($"{(_pointed >= 0 ? shown.Second : last) / 60} min", 0, Size.Y - 3, HorizontalAlignment.Right, Style.Faded, 13);
            // Linjen överst är så många som det var som mest.
            float after = 29 + font.GetStringSize(_name, HorizontalAlignment.Left, -1, Style.SmallSize).X + 7;
            string top = $"som mest {most}";
            if (after + font.GetStringSize(top, HorizontalAlignment.Left, -1, 13).X + 36 < Size.X) Write(top, after, 17, HorizontalAlignment.Left, Style.Faded, 13);
        }
    }
}
