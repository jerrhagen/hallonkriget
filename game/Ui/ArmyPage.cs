using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Hallonkriget.Game.View;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Military;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Game.Ui;

/// <summary>
/// Arméfliken: alla grupper, och överst de valda med humör, skott, bränsle, medaljer, kaffet under rasten
/// och formationens kommandon. Är flera valda gäller kommandona alla. Algot, Holger och kaffedrängen har bara de order de har nytta av
/// (IsLoner). Först i listan står Sixten eller Major (PetRow), som inte är någon soldat men skickas härifrån också. Fällan och logen ligger längst ner, vad som än är valt.
/// Spelar man med fingrarna står logen först på Sixtens eller Majors rad i stället, för den raden rullar aldrig undan.
/// </summary>
public partial class ArmyPage : Page
{
    private const float Cell = 48;

    /// <summary>
    /// Med stort gränssnitt är fönstret lågt, räknat i enheter. Då står kommandona sex i bredd och är lite mindre,
    /// så att de ryms på två rader och listan över grupperna får plats under.
    /// </summary>
    private bool Low => GetViewportRect().Size.Y < 660;
    private int Columns => Low ? 6 : 5;
    private float Command => Low ? 39 : Cell;

    /// <summary>Så här länge efter att en rad har valt sin grupp hör ett klick på samma ställe till raden, som då har hunnit flytta sig.</summary>
    private const ulong TwiceMs = 400;

    private int _scrolled;
    private string _shown = "";

    /// <summary>Raden man tryckte på och var den låg, så att den kan ligga kvar där när sidan görs om.</summary>
    private (int Group, float Y) _touched = (-1, 0);
    private Vector2 _pressedAt;
    private (Action? Again, Vector2 At, ulong Ms) _picked;
    private bool _swallows;

    public ArmyPage(Hud hud) : base(hud)
    {
    }

    /// <summary>Med fingrarna: så stora är knapparna med namn på, och så bred är rutan att kryssa i framför varje grupp.</summary>
    private float Named => Low ? 54 : 61;
    private static float Tick => Phone.Tall(44);

    /// <summary>Knapparna till de valda grupperna som har en tangent.</summary>
    private readonly Dictionary<Key, IconButton> _keyed = new();

    private readonly OrderSwap _swap = new();

    /// <summary>
    /// En tangent gör det som knappen gör, om den finns och går att trycka på. Sidan kan ligga en bildruta efter det som är valt, och medan
    /// man samlar ihop grupper finns knapparna inte än.
    /// </summary>
    public void Press(Key key)
    {
        if (Hud.Ticking) Hud.DoneTicking();
        Refresh();
        // Spärren vid bytet mellan Storma och Reträtt är för den som är på väg att trycka på skärmen. Tangenterna är olika.
        if (_swap.Release()) Refresh();
        if (_keyed.GetValueOrDefault(key) is { Disabled: false, Visible: true } b) b.EmitSignal(BaseButton.SignalName.Pressed);
    }

    /// <summary>Knappens namn i rutan, med tangenten inom parentes. En surfplatta har inga tangenter att visa.</summary>
    private static string WithKey(string title, Key key) => Tablet.IsOn ? title : $"{title} ({(key == Key.Backspace ? "Backsteg" : key)})";

    private List<Group> Chosen => GroupOrders.Chosen(Hud);

    protected override string Shape() => string.Join(",", Hud.MyGroups.Select(g => g.Id)) + "/" + string.Join(",", Hud.SelectedGroups) + "/" + Hud.SelectedSoldier?.Id + "/" + Low + "/" + Tablet.Fingers + "/" + (Hud.Home.Away is not null) + "/" + (Chosen.All(IsLoner) && CanRegroup(Chosen)) + "/" + Hud.Ticking + "/" + (Hud.Pet is not null) + "/" + (Hud.Lodge is not null);

    protected override void Build()
    {
        _keyed.Clear();
        // Medan man samlar ihop grupper ligger listan kvar som den är, och sidan om dem kommer sedan.
        var chosen = Hud.Ticking ? new List<Group>() : Chosen;
        Control? person = null;
        if (chosen.Count > 0)
        {
            BuildHeader(chosen);
            if (chosen.Count == 1 && Hud.SelectedSoldier is { } soldier && !Hud.Data.Units[soldier.Unit].Hero) person = SoldierRow(soldier);
            BuildCommands(chosen);
            if (!Tablet.Fingers && chosen.Any(g => Hud.Data.Units[g.Unit].Hero)) BuildTricks();
            AddChild(Style.Divider());
        }

        // Många grupper rullar för sig, så att kommandona står kvar.
        SizeFlagsVertical = SizeFlags.ExpandFill;
        // I ett lågt fönster behöver listan platsen när en grupp är vald, och då rullar det som annars ligger längst ner med den.
        // Med fingrarna är orderknapparna högre, och på en platta syntes annars bara en halv rad av listan.
        bool endsList = (Low || Tablet.Fingers) && chosen.Count > 0;
        var list = new VBoxContainer().Fill();
        list.AddThemeConstantOverride("separation", 3);
        // Den man klickade på rullar med listan i stället för att tränga undan den, och då ligger orderna stilla.
        if (person is not null) list.AddChild(person);
        Control? first = null, touched = null;
        // Husbonden står före de andra, där hans grupp brukar stå, också när han vilar.
        if (Hud.Home.Away is not null) list.AddChild(AwayRow());
        foreach (var g in Hud.MyGroups)
        {
            var row = Tablet.Fingers ? Ticked(g, GroupRow(g)) : GroupRow(g);
            list.AddChild(row);
            if (chosen.Contains(g)) first ??= row;
            if (g.Id == _touched.Group) touched = row;
        }
        if (!Hud.MyGroups.Any()) list.AddChild(Style.Wrapped(Style.Small(Hud.IsField ? "Ingen är kvar på fältet." : "Inga soldater. Rekryter får utrustning i logen."), Hud.InnerWidth - 20));
        if (endsList && Bottom() is { } ends) list.AddChild(ends);
        var scroll = new ScrollContainer { SizeFlagsVertical = SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        // Sixten eller Major ligger ovanför det som rullar: listan går till den valda gruppen, men honom ska man alltid hitta.
        var rows = new VBoxContainer { SizeFlagsVertical = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Ignore };
        rows.AddThemeConstantOverride("separation", 3);
        var lodge = Tablet.Fingers ? LodgeButton(Tick) : null;
        if (Hud.Pet is not null) rows.AddChild(PetRow(lodge));
        else if (lodge is not null) rows.AddChild(Row(3).With(lodge));
        AddChild(rows.With(scroll.Rolling(list)));
        KeepPlace(scroll, person ?? first, touched);
        // Med musen är det skift som samlar ihop dem, och när den släpps är det klart.
        if (!Tablet.Fingers) Live(() => { if (Hud.Ticking && !Input.IsKeyPressed(Key.Shift)) Hud.DoneTicking(); });

        if (endsList || Bottom() is not { } bottom) return;
        AddChild(Style.Divider());
        AddChild(bottom);
    }

    /// <summary>Det som inte hör till någon grupp: fällan, och med fingrarna Välj alla. På ett slagfält läggs inga fällor.</summary>
    private Control? Bottom()
    {
        var trap = Hud.IsField ? null : TrapButton(Tablet.Fingers ? Named : Low ? Command : Cell);
        if (trap is not null) trap.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
        if (!Tablet.Fingers) return LodgeButton(Low ? Command : Cell) is { } lodge ? trap is null ? lodge : Row(3).With(trap, lodge) : trap;
        // Utan skift och med ett finger är det svårare att samla ihop hela armén.
        var all = new IconButton(Icons.Symbol("folk", Hud.Faction), Named, Style.BigButton) { IconSize = 34, Caption = "Välj alla" };
        all.OnPress(() => Hud.SelectGroups(Fighters().Select(g => g.Id).ToList(), ticking: InList));
        Live(() => all.Disabled = !Fighters().Any());
        // Den som går runt med kaffet skulle sluta med det, och hjälten och hans gäng har sitt eget att göra.
        var stays = Hud.Data.Units.Where(u => u.AllowedFor(Hud.Faction) && (u.Household && (!u.Gang || Hud.State.HasGang) || u.Server)).Select(u => Catalog.UnitName(u, Hud.Faction));
        Hud.Card.Explain(all, c => c.Title("Välj alla").Line($"Alla som slåss, men inte {Sim.Advice.WentHome.Join(stays.Select(s => (s, 1)).ToList(), 3)}."));
        // Anfall, Storma och Halt ligger vid tummen. Resten finns på sidan om de valda, och den kommer när man är klar med att kryssa.
        var more = new Button { Text = "Fler order", CustomMinimumSize = new Vector2(0, Named), FocusMode = FocusModeEnum.None, Visible = Hud.Ticking }.Fill();
        more.OnPress(Hud.DoneTicking);
        return trap is null ? Row(3).With(all, more) : Row(3).With(all, trap, more);
    }

    /// <summary>Syns bara listan, utan någon sida om de valda ovanför?</summary>
    private bool InList => Hud.Ticking || Hud.SelectedGroups.Count == 0;

    /// <summary>
    /// Första klicket i listan tar fram sidan om gruppen, och då flyttar sig listan. Ett dubbelklick skulle annars träffa det som hamnar
    /// under musen, till exempel Halt eller Dela. Det andra klicket visar gruppen på kartan i stället.
    /// </summary>
    public override void _Input(InputEvent e)
    {
        if (e is not InputEventMouseButton { ButtonIndex: MouseButton.Left } click) return;
        if (click.Pressed)
        {
            bool again = _picked.Again is not null && (click.DoubleClick || Time.GetTicksMsec() - _picked.Ms < TwiceMs) && click.Position.DistanceTo(_picked.At) < Phone.Tall(12);
            var show = _picked.Again;
            _picked.Again = null;
            _pressedAt = click.Position;
            if (!again || !IsVisibleInTree()) return;
            _swallows = true;
            show?.Invoke();
        }
        else if (!_swallows) return;
        else _swallows = false;
        GetViewport().SetInputAsHandled();
    }

    /// <summary>Raden ligger kvar där den är, så nära det går, när sidan görs om.</summary>
    private void Touch(Group g, Control row) => _touched = (g.Id, row.GlobalPosition.Y);

    /// <summary>Går för sig själv och har ingen formation: Algot, Holger och kaffedrängen. Kaffedrängarna kan vara flera ihop.</summary>
    private bool IsLoner(Group g) => Hud.Data.Units[g.Unit] is { Hero: true } or { Server: true };

    /// <summary>En ensam, där antalet inte säger något: Algot, traktorn och vedkatapulten är alltid en, och kaffedrängen oftast.</summary>
    private bool IsJustOne(Group g) => g.Members.Count == 1 && (IsLoner(g) || Hud.Data.Units[g.Unit].GroupMax == 1);

    /// <summary>Är kaffedrängarna så många att de går att dela eller slå ihop?</summary>
    private bool CanRegroup(List<Group> chosen) => chosen.Any(g => g.Members.Count > 1) || Merges(chosen).Count > 0;

    private IEnumerable<Group> Fighters() => Hud.MyGroups.Where(g => Hud.Data.Units[g.Unit] is { Household: false, Server: false });

    /// <summary>Listan står kvar där den var när sidan görs om, och rullar fram en grupp som just har valts.</summary>
    private void KeepPlace(ScrollContainer scroll, Control? chosen, Control? touched)
    {
        string now = string.Join(",", Hud.SelectedGroups) + "/" + Hud.SelectedSoldier?.Id;
        bool changed = now != _shown, settled = false;
        float at = _scrolled, lay = _touched.Y;
        _touched.Group = -1;
        _shown = now;
        Live(() =>
        {
            if (settled) _scrolled = scroll.ScrollVertical;
        });
        // Först i nästa bildruta har raderna fått sina platser.
        GetTree().Connect(SceneTree.SignalName.ProcessFrame, Callable.From(() =>
        {
            if (!IsInstanceValid(scroll) || !scroll.IsInsideTree()) return;
            bool stays = touched is not null && IsInstanceValid(touched) && touched.IsInsideTree();
            var row = stays ? touched : changed && chosen is not null && IsInstanceValid(chosen) && chosen.IsInsideTree() ? chosen : null;
            if (row is not null)
            {
                float top = row.GlobalPosition.Y - scroll.GlobalPosition.Y + scroll.ScrollVertical;
                if (stays) at = top - (lay - scroll.GlobalPosition.Y);
                at = Mathf.Min(Mathf.Max(at, top + row.Size.Y - scroll.Size.Y), top);
            }
            scroll.ScrollVertical = Mathf.RoundToInt(at);
            settled = true;
        }), (uint)ConnectFlags.OneShot);
    }

    private IconButton TrapButton(float cell)
    {
        var trap = IconButton.WithPicture(new TrapIcon(), cell, Style.BigButton);
        if (Tablet.Fingers) trap.Caption = "Fälla";
        trap.OnPress(() => Hud.Tools.Toggle(MapTools.Tool.Trap));
        Live(() => trap.SetChosen(Hud.Tools.Current == MapTools.Tool.Trap));
        Hud.Card.Explain(trap, c => c.Title("Råttfälla")
            .Line("Läggs ut på en ruta och gillras av en hantlangare. Fienden ser den inte.")
            .Line($"{Hud.State.Traps.Count(t => t.Owner == Hud.Me)} av högst {GameState.MaxTraps}."));
        return trap;
    }

    /// <summary>Öppnar logen, också från de andra flikarna.</summary>
    public const Key LodgeKey = Key.F6;

    /// <summary>Till logens beställningar, utan att kameran lämnar det man tittar på. Finns inte utan en färdig loge.</summary>
    private IconButton? LodgeButton(float side)
    {
        if (Hud.Lodge is not { } any) return null;
        var b = new IconButton(Icons.House(any.Def, Hud.Faction), side, Style.BigButton) { IconSize = side * 0.8f, KeyName = LodgeKey.ToString(), SizeFlagsHorizontal = SizeFlags.ShrinkBegin };
        b.OnPress(Hud.OpenLodge);
        Hud.Card.Explain(b, c =>
        {
            if (Hud.Lodge is not { } lodge) return;
            int waits = Hud.Waiting.Orders(lodge).Sum(o => o.Count);
            c.Title(WithKey(lodge.Def.Name, LodgeKey)).Line("Beställ nya soldater. Kartan ligger kvar där du tittar.").Line(waits > 0 ? $"{waits} i kö." : "");
        });
        return b;
    }

    private IEnumerable<Person> Members(Group g) => GroupStatus.Members(Hud, g);

    /// <summary>Med fingrarna finns ingen skift: en ruta framför gruppen lägger till den eller tar bort den ur valet.</summary>
    private Control Ticked(Group g, Control row)
    {
        var tick = new IconButton(null, Tick) { IconSize = 28 };
        tick.OnPress(() =>
        {
            Touch(g, tick);
            AddOrRemove(g);
        });
        Live(() => tick.Path = Hud.SelectedGroups.Contains(g.Id) ? Icons.Symbol("klart") : null);
        var both = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        both.AddThemeConstantOverride("separation", 3);
        return both.With(tick, row.Fill());
    }

    private void AddOrRemove(Group g)
    {
        var now = Hud.SelectedGroups;
        Hud.SelectGroups(now.Contains(g.Id) ? now.Where(i => i != g.Id).ToList() : now.Append(g.Id).ToList(), ticking: InList);
    }

    private Vector2 PlaceOf(Group g) => WorldView.TileCenter(Hud.State.GroupCenter(g));

    /// <summary>Kameran dit, och en skylt med namnet över gruppen, för det kan stå flera där.</summary>
    private void Show(Group g)
    {
        Hud.LookAt(PlaceOf(g));
        Hud.Card.PutAway();
        Hud.PlaceWatch.Show(new PlaceWatch.Sign(g.Members[0], Hud.State.GroupCenter(g), GroupStatus.Of(Hud, g).Icon, Style.PaperLight) { Text = Catalog.UnitName(Hud.Data.Units[g.Unit], Hud.Faction) });
    }

    /// <summary>Porträttet på sidan om gruppen, och med fingrarna i listan: en egen knapp, som alltid visar var gruppen är.</summary>
    private IconButton Face(Group g, float side, float size)
    {
        var face = IconButton.WithPicture(Icons.Unit(Hud.Data, Hud.Data.Units[g.Unit], Hud.Faction, size), side);
        face.OnPress(() => Show(g));
        Hud.Card.Explain(face, c => c.Title(Catalog.UnitName(Hud.Data.Units[g.Unit], Hud.Faction)).Line("Visar var på kartan den är."));
        return face;
    }

    private void Pick(Group g)
    {
        _picked = (() =>
        {
            if (!Hud.State.Groups[g.Id].IsEmpty) Show(Hud.State.Groups[g.Id]);
        }, _pressedAt, Time.GetTicksMsec());
        Hud.SelectGroup(g.Id);
    }

    /// <summary>En grupp i listan: enheten, hur många, humöret och vad den gör.</summary>
    private Control GroupRow(Group g)
    {
        var unit = Hud.Data.Units[g.Unit];
        var b = new Button { CustomMinimumSize = new Vector2(0, 44), FocusMode = FocusModeEnum.None };
        b.OnPress(() =>
        {
            // Skift lägger till eller tar bort en grupp ur valet.
            var now = Hud.SelectedGroups;
            Touch(g, b);
            if (Input.IsKeyPressed(Key.Shift)) AddOrRemove(g);
            // Ett finger väljer här, släpper med krysset och tittar med porträttet. Ett tryck till får inte släppa gruppen i tysthet.
            else if (Tablet.Fingers) Pick(g);
            else
            {
                // Ett klick väljer och låter kameran stå: man tittar ofta redan på platsen dit gruppen ska, och flyttas kartan
                // hamnar högerklicket någon annanstans. Ett klick till går dit där gruppen är, och ser man den släpps den.
                var at = PlaceOf(g);
                if (now.Count != 1 || now[0] != g.Id) Pick(g);
                else if (Hud.Sees(at)) Hud.SelectGroups(Array.Empty<int>());
                else Hud.LookAt(at);
            }
        });
        var row = Row(6);
        row.MouseFilter = MouseFilterEnum.Ignore;
        row.SetAnchorsPreset(LayoutPreset.FullRect);
        row.OffsetLeft = 8;
        row.OffsetRight = -10;
        row.OffsetBottom = -3;
        var count = Style.Text("");
        count.CustomMinimumSize = new Vector2(24, 0);
        var mood = new Meter("gron");
        var order = new IconView(Icons.Symbol("halt"), 26);
        if (!Tablet.Fingers) row.AddChild(Icons.Unit(Hud.Data, unit, Hud.Faction, 36));
        b.AddChild(row.With(count, mood, order));
        // Siffran som väljer den, i luften till vänster om bilden. Den ligger för sig, så att inget flyttar sig när den kommer.
        var number = Style.Text("", Style.SmallSize, Style.Red);
        number.MouseFilter = MouseFilterEnum.Ignore;
        number.SetAnchorsPreset(LayoutPreset.LeftWide);
        (number.OffsetLeft, number.OffsetTop, number.OffsetBottom) = (5, 4, -3);
        number.VerticalAlignment = VerticalAlignment.Center;
        number.AddThemeConstantOverride("outline_size", 5);
        number.AddThemeConstantOverride("line_spacing", -7);
        number.AddThemeColorOverride("font_outline_color", Style.PaperLight);
        b.AddChild(number);
        Hud.Card.Explain(b, c => c.Title(Catalog.UnitName(unit, Hud.Faction)).About(BookTopic.Of(unit)).Line(GroupStatus.Of(Hud, g).Text)
            .Line(c.IsHeld || Hud.Sees(PlaceOf(g)) ? "" : Tablet.Fingers ? "Tryck på porträttet för att se den på kartan." : Hud.SelectedGroups.Contains(g.Id) ? "Klicka igen för att se den på kartan." : "Klicka för att välja den, och igen för att se den.")
            .Do("Visa på kartan", () => Hud.LookAt(PlaceOf(g))));
        Live(() =>
        {
            number.Text = Hud.Keys.NumbersOf(g.Id);
            count.Text = IsJustOne(g) ? "" : g.Members.Count.ToString();
            mood.SetMood(Hud.MoodPercent(Members(g)));
            // Ikonen säger varför gruppen står still, också utan att man väljer den.
            var now = GroupStatus.Of(Hud, g);
            (order.Path, order.Urgent) = (now.Icon, now.IsUrgent);
            MenuParts.SetChosen(b, Hud.SelectedGroups.Contains(g.Id));
        });
        return Tablet.Fingers ? Row(3).With(Face(g, Tick, 36), b.Fill()) : b;
    }

    /// <summary>
    /// Sixten eller Major: vad han gör just nu, i två rader så att det mesta får plats. Ett klick visar honom på kartan och väljer honom,
    /// så att nästa klick på kartan skickar honom.
    /// </summary>
    private Control PetRow(Control? before)
    {
        var (b, row) = LongRow();
        b.OnPress(() =>
        {
            _picked = (ShowPet, _pressedAt, Time.GetTicksMsec());
            // Den som har dragit sig tillbaka går inte att skicka, men var han ligger går att se.
            if (Hud.State.CanSendScout(Hud.Me)) Hud.SelectScout();
            ShowPet();
        });
        var says = Style.Small("").Fill();
        says.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        says.MaxLinesVisible = 2;
        says.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        says.VerticalAlignment = VerticalAlignment.Center;
        says.ClipText = true;
        says.SizeFlagsVertical = SizeFlags.Fill;
        says.AddThemeConstantOverride("line_spacing", -1);
        row.With(new IconView(Icons.Symbol(Hud.Faction == Faction.Torpet ? "sixten@2x" : "major@2x"), 36), says);
        Hud.Card.Explain(b, c =>
        {
            if (Hud.Pet is not { } pet) return;
            c.Title(Hud.ScoutName).Line(pet.Doing);
            if (Hud.State.CanSendScout(Hud.Me)) c.Line(Tablet.Point("Klicka för att välja honom, och högerklicka sedan dit han ska gå.", "Tryck för att välja honom, och tryck sedan dit han ska gå."));
            else c.Line("Går inte att skicka just nu.", Style.Red);
        });
        Live(() =>
        {
            if (Hud.Pet is not { } pet) return;
            says.Text = pet.Doing;
            MenuParts.SetChosen(b, Hud.ScoutSelected);
        });
        // Med fingrarna är platsen framför raden tom annars, för honom kryssar man inte i.
        return before is null ? InLine(b) : Row(3).With(before, b.Fill());
    }

    private void ShowPet()
    {
        if (Hud.Pet is not { } pet) return;
        Hud.LookAt(pet.Position);
        if (Tablet.Fingers) Hud.Card.PutAway();
    }

    /// <summary>En rad om någon som inte är en grupp: en knapp lika hög som gruppernas, och det som ska ligga på den.</summary>
    private static (Button Button, HBoxContainer Row) LongRow()
    {
        var b = new Button { CustomMinimumSize = new Vector2(0, Phone.Tall(44)), FocusMode = FocusModeEnum.None };
        var row = Row(6);
        row.MouseFilter = MouseFilterEnum.Ignore;
        row.SetAnchorsPreset(LayoutPreset.FullRect);
        row.OffsetLeft = 8;
        row.OffsetRight = -10;
        row.OffsetBottom = -3;
        b.AddChild(row);
        return (b, row);
    }

    /// <summary>Med fingrarna har grupperna en ruta att kryssa i. Den finns inte här, men raden börjar där de andra gör.</summary>
    private static Control InLine(Button b)
    {
        if (!Tablet.Fingers) return b;
        var both = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        both.AddThemeConstantOverride("separation", 3);
        return both.With(new Control { CustomMinimumSize = new Vector2(Tick, 0), MouseFilter = MouseFilterEnum.Ignore }, b.Fill());
    }

    /// <summary>Algot eller Holger när han har gett upp: han är ingen grupp då, men han är inte borta. Ett tryck visar var han är.</summary>
    private Control AwayRow()
    {
        var (b, row) = LongRow();
        b.OnPress(() => { if (Hud.Home.Away is { } p) Hud.Home.Show(p); });
        var says = Style.Text("").Fill();
        var what = new IconView(Icons.Symbol("sang"), 26);
        row.With(Icons.Unit(Hud.Data, Hud.Data.Units.First(u => u.Hero), Hud.Faction, 36), says, what);
        Hud.Card.Explain(b, c => { if (Hud.Home.Away is { } p) Hud.Home.Explain(p, c); });
        Live(() =>
        {
            if (Hud.Home.Away is not { } p) return;
            (says.Text, what.Path) = (HeroHome.Says(p), HeroHome.Icon(p));
        });
        return InLine(b);
    }

    // ---- De valda grupperna ----

    private void BuildHeader(List<Group> chosen)
    {
        var first = Hud.Data.Units[chosen[0].Unit];
        bool alone = chosen.Count == 1;
        IEnumerable<Person> All() => chosen.SelectMany(Members);

        var head = Row(8);
        // Alltid lika hög: kommandona under får inte flytta sig när raden om vad gruppen gör ändras.
        float faceWidth = Low ? Cell : 60;
        head.CustomMinimumSize = new Vector2(0, faceWidth);
        if (alone)
        {
            head.AddChild(Face(chosen[0], faceWidth, faceWidth - 8));
        }
        else
        {
            // Ett ansikte per slag, högst tre, och så stora att namnet får plats.
            var faces = Row(0);
            var kinds = chosen.Select(g => g.Unit).Distinct().Take(3).ToList();
            faceWidth = kinds.Count * (kinds.Count > 2 ? 34 : 44);
            foreach (int unit in kinds) faces.AddChild(Icons.Unit(Hud.Data, Hud.Data.Units[unit], Hud.Faction, faceWidth / kinds.Count));
            head.AddChild(faces);
        }
        var name = Style.Title(alone ? Catalog.UnitName(first, Hud.Faction) : $"{chosen.Count} grupper").Fill();
        name.ClipText = true;
        int size = Style.TitleSize;
        while (size > Style.SmallSize && GetThemeFont("font", Style.Head).GetStringSize(name.Text, HorizontalAlignment.Left, -1, size).X > Hud.InnerWidth - faceWidth - Cell - 18) size--;
        name.AddThemeFontSizeOverride("font_size", size);
        if (alone)
        {
            name.MouseFilter = MouseFilterEnum.Stop;
            Hud.Card.Explain(name, c => c.Title(Catalog.UnitName(first, Hud.Faction)).About(BookTopic.Of(first)).Line(Catalog.Describe(first, Hud.Faction)).Line(Catalog.Strength(first, Hud.State.OnField(first.Mood))));
        }
        var status = Style.Small("");
        status.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        status.ClipText = true;
        var words = new VBoxContainer().Fill();
        words.AddThemeConstantOverride("separation", 0);
        words.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        var mood = new Meter("gron");
        var moodRow = new VBoxContainer { MouseFilter = MouseFilterEnum.Stop, SizeFlagsVertical = SizeFlags.ShrinkCenter }.Fill();
        Hud.Card.Explain(moodRow, c => c.Title("Humör").Line(Hud.IsField ? "Sjunker av strid. " + PersonTexts.OffTheField : "Sjunker av hunger och av strid. " + (alone ? PersonTexts.AtZero(Hud.State, first, Members(chosen[0]).FirstOrDefault()) : "Den som når noll går hem.")));
        words.With(name, new Control { CustomMinimumSize = new Vector2(0, 4) }, moodRow.With(mood));
        // Husbonden och hans gäng äter hemma och går inte att mata. På ett slagfält blir ingen hungrig.
        bool eats = !Hud.IsField && chosen.Any(g => !Hud.Data.Units[g.Unit].Household);
        AddChild(eats ? head.With(words, FeedButton(chosen)) : head.With(words));
        // Raden står under huvudet, där en hel mening får plats.
        AddChild(status);

        // Antalet och det gruppen har med sig, i en rad.
        var facts = Row(12);
        facts.CustomMinimumSize = new Vector2(0, 30);
        bool one = alone && IsJustOne(chosen[0]);
        // En ensam kaffedräng har varken antal eller skott, och vad som är på brickan står i raden ovanför.
        if (!one || !first.Server) AddChild(facts);
        IconCount Fact(string icon, string title, string line)
        {
            var f = new IconCount(icon, 26) { MouseFilter = MouseFilterEnum.Stop };
            Hud.Card.Explain(f, c => c.Title(title).Line(line));
            facts.AddChild(f);
            return f;
        }
        var count = one ? null : Fact(Icons.Symbol("folk", Hud.Faction), "Antal", "Så många är kvar.");
        IconCount? shots = null, fuel = null;
        if (alone && first.IsRanged)
            shots = Fact(first.Ammo is { } ammo ? Icons.Good(Hud.Data, ammo.Good) : Icons.Symbol("patron"), "Skott kvar",
                Hud.IsField ? $"Räcker hela slaget. {GroupStatus.OutOnTheField(first)}" : first.Hero ? "Den som har skjutit slut går hem till stugan och laddar." : "Den som har skjutit slut går till logen och hämtar.");
        if (!Hud.IsField && alone && first.Fuel is { } tank) fuel = Fact(Icons.Good(Hud.Data, tank.Good), $"{Hud.Data.Goods[tank.Good].Name} kvar", "Går åt när den kör. Fylls på vid en egen loge.");
        var coffee = Fact(Icons.Good(Hud.Data, Hud.Data.GoodIndex("kaffe")), "Kaffe på rasten", "Så många har fått sin kopp. Den som blir utan tappar humöret.");
        var medals = Fact(Icons.Symbol("medalj"), "Medaljer", "Har klarat tre sammanstötningar och slår hårdare.");

        Live(() =>
        {
            var people = All().ToList();
            var now = GroupStatus.Of(Hud, chosen);
            status.Text = now.Text;
            status.AddThemeColorOverride("font_color", now.Color);
            mood.SetMood(Hud.MoodPercent(people));
            count?.Set(people.Count.ToString());
            if (shots is not null)
            {
                int left = people.Sum(p => p.Shots), full = people.Sum(Hud.State.MaxShots);
                shots.Set($"{left}/{full}", left * 4 <= full ? Style.Red : Style.Ink);
            }
            if (fuel is not null)
            {
                int left = people.Sum(p => p.Fuel) / GameState.TicksPerSecond;
                fuel.Set($"{left / 60}:{left % 60:00}", left < 60 ? Style.Red : Style.Ink);
            }
            var drinkers = people.Where(p => Hud.Data.Units[p.Unit] is { Recruits: > 0, Hero: false, Server: false }).ToList();
            coffee.Visible = Hud.State.IsCoffeeBreak && Hud.State.HasCoffeeBreak(Hud.Me) && drinkers.Count > 0;
            int got = drinkers.Count(p => !p.CoffeeDue);
            coffee.Set($"{got}/{drinkers.Count}", got < drinkers.Count ? Style.Red : Style.Ink);
            int brave = people.Count(p => p.Medal);
            medals.Visible = brave > 0;
            medals.Set(brave.ToString());
        });
    }

    /// <summary>Den i gruppen som man klickade på: namnet, det egna humöret, medaljen och kikaren.</summary>
    private Control SoldierRow(Person p)
    {
        var name = Style.Text(Hud.NameOf(p)).Fill();
        name.ClipText = true;
        name.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        var medal = new IconView(Icons.Symbol("medalj"), 24);
        var mood = new Meter("gron");
        // Namnet står ovanför strecket: på Storgården har alla efternamn.
        var words = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore, SizeFlagsVertical = SizeFlags.ShrinkCenter }.Fill();
        words.AddThemeConstantOverride("separation", 0);
        var row = Row(6);
        row.MouseFilter = MouseFilterEnum.Stop;
        Hud.Card.Explain(row, c => c.Title(Hud.NameOf(p)).Line($"{PersonTexts.Trade(Hud.State, p)}. Humör {Hud.MoodPercent(new[] { p })}.").Line(p.Medal ? "Har medalj och slår hårdare." : ""));
        Live(() =>
        {
            medal.Visible = p.Medal;
            mood.SetMood(Hud.MoodPercent(new[] { p }));
        });
        return row.With(Hud.World.Portrait(p, 40), words.With(name, mood), medal, PersonPage.FollowButton(Hud, p));
    }

    /// <summary>
    /// Skålen bredvid humöret: mata de valda. Medan de väntar på maten eller är på väg till kafferepet är den vald, och ett
    /// tryck till ångrar. På datorn säger rutan det, och med fingrarna, där ingen ruta syns av sig själv, står det på knappen.
    /// </summary>
    private IconButton FeedButton(List<Group> chosen)
    {
        var feed = new IconButton(Icons.Symbol("mata"), Cell, Style.BigButton) { IconSize = Tablet.IsOn ? 28 : 36, Caption = Tablet.IsOn ? "Mata" : "", SizeFlagsVertical = SizeFlags.ShrinkCenter };
        _keyed[Key.M] = feed;
        feed.KeyName = nameof(Key.M);
        bool Fed() => chosen.Any(Hud.Waiting.IsBeingFed);
        feed.OnPress(() =>
        {
            var fed = chosen.Where(Hud.Waiting.IsBeingFed).ToList();
            foreach (var g in fed) Hud.Submit(CommandType.CancelFeeding, g.Id);
            if (fed.Count > 0) return;
            foreach (var g in chosen.Where(g => Hud.State.CanFeed(Hud.Me, g.Id))) Hud.Submit(CommandType.FeedGroup, g.Id);
        });
        Live(() =>
        {
            bool fed = Fed();
            feed.Disabled = !fed && !chosen.Any(g => Hud.State.CanFeed(Hud.Me, g.Id));
            feed.SetChosen(fed);
            if (Tablet.IsOn) feed.Caption = fed ? "Ångra" : "Mata";
        });
        Hud.Card.Explain(feed, c =>
        {
            // Det är två olika saker för den som håller hallonsnåret. I femte speltestet gick tolv man hem för att äta, och grannen kom.
            var hungry = chosen.SelectMany(Members).Where(p => p.Mood < Hud.State.MaxMood(p) && !Hud.Data.Units[p.Unit].Household).ToList();
            int walks = hungry.Count(p => !Hud.State.ServerCanFeed(p));
            string server = Hud.Data.Units.First(u => u.Server && u.AllowedFor(Hud.Faction)).NameIn(Hud.Faction);
            c.Title(WithKey("Mata", Key.M));
            if (Fed())
            {
                c.Line(walks == 0 ? $"{server} kommer till dem med mat." : walks == hungry.Count ? "De går till kafferepet och kommer sedan tillbaka." : "En del går till kafferepet, och de andra får mat där de står.")
                    .Line("Klicka igen för att ångra. Den som redan äter får äta klart.");
                return;
            }
            if (feed.Disabled || hungry.Count == 0) c.Line($"{server} går till dem med mat. Annars går de själva till kafferepet och kommer sedan tillbaka.");
            else if (walks == 0) c.Line($"{server} går till dem med mat, och de står kvar.");
            else c.Line($"{(walks == hungry.Count ? "De" : walks == 1 ? "En av dem" : $"{walks} av dem")} går själva till kafferepet och kommer sedan tillbaka.{(walks == hungry.Count ? " Under tiden är platsen tom." : "")}")
                .Line($"{server} kommer till dem när det finns mat att bära ut.");
            if (feed.Disabled) c.Line(chosen.SelectMany(Members).All(p => p.Mood >= Hud.State.MaxMood(p) || Hud.Data.Units[p.Unit].Household) ? "Ingen är hungrig." : "Det finns ingen mat.", Style.Red);
        });
        return feed;
    }

    /// <summary>
    /// Med fingrarna ligger Anfall, Storma (eller Reträtt) och Halt vid tummen (HandBar), och de som är kvar här är större och har sitt namn på sig.
    /// </summary>
    private void BuildCommands(List<Group> chosen)
    {
        bool fingers = Tablet.Fingers;
        // Det som ingen av de valda har nytta av ligger inte här.
        bool loner = chosen.All(IsLoner), lines = !loner && chosen.Any(g => Hud.Data.Units[g.Unit].GroupMax > 1);
        var grid = Grid(fingers ? 4 : Columns);
        AddChild(grid);
        var orders = new GroupOrders(Hud, chosen);
        IconButton Button(string symbol, string name) => fingers
            ? new IconButton(Icons.Symbol(symbol), Named, Style.BigButton) { IconSize = 34, Caption = name }
            : new IconButton(Icons.Symbol(symbol), Command, Style.BigButton) { IconSize = Command * 0.75f };
        IconButton Add(string symbol, string title, Key key, string line, Action action)
        {
            var b = _keyed[key] = Button(symbol, title);
            // Backsteg är ett helt ord och ryms inte i hörnet. Det står i rutan när man pekar.
            b.KeyName = key == Key.Backspace ? "" : key.ToString();
            b.OnPress(action);
            Hud.Card.Explain(b, c => c.Title(WithKey(title, key)).Line(line));
            grid.AddChild(b);
            return b;
        }
        void Order(CommandType type, Func<Group, int>? a = null) => orders.Give(type, a);

        IconButton? attack = null, storm = null, retreat = null;
        Control? empty = null;
        if (!fingers && orders.CanFight) attack = Add("anfall", "Anfall", Key.T, orders.AttackText(), () => Hud.Tools.Toggle(MapTools.Tool.Attack));
        // Den som varken stormar eller gör reträtt har en tom plats, så att Gå och de andra ligger där de brukar.
        if (!fingers && !loner && !orders.EverStorms) grid.AddChild(empty = new Control { CustomMinimumSize = new Vector2(Command, 0), MouseFilter = MouseFilterEnum.Ignore });
        if (!fingers && !loner && orders.EverStorms)
        {
            storm = Add("storma", "Storma", Key.Y, "", orders.Storm);
            Hud.Card.Explain(storm, c =>
            {
                c.Title(WithKey("Storma", Key.Y)).Line(GroupOrders.StormText);
                if (!orders.CanStorm) c.Line(orders.WhyNoStorm(), Style.Red);
            });
        }
        // Så länge gruppen har låst sig ligger Reträtt på samma plats, så att inget flyttar sig. Hos den som skjuter ligger den där jämt.
        if (!fingers && !loner)
        {
            retreat = Add("retratt", "Reträtt", Key.Backspace, "", orders.Retreat);
            retreat.Visible = false;
            Hud.Card.Explain(retreat, c =>
            {
                c.Title(WithKey("Reträtt", Key.Backspace)).Line(orders.RetreatText);
                if (!orders.CanRetreat) c.Line(orders.WhyNoRetreat(), Style.Red);
            });
        }
        var march = Add("ga", "Gå", Key.U, Tablet.Point("Högerklicka på marken. Dra för att välja åt vilket håll de ska stå.", "Tryck på marken. Håll kvar fingret tills ringen är hel och dra, så väljer du åt vilket håll de ska stå."), () => Hud.Tools.Toggle(MapTools.Tool.March));
        if (!loner)
        {
            Add("vand_vanster", "Vänster om", Key.J, "", () => Order(CommandType.TurnGroup, g => (Hud.Waiting.Facing(g) + 7) % 8));
            Add("vand_hoger", "Höger om", Key.K, "", () => Order(CommandType.TurnGroup, g => (Hud.Waiting.Facing(g) + 1) % 8));
        }
        // Vid tummen på telefonen står husbondens egenskaper där Halt annars är.
        if (!fingers || Phone.IsOn && Hud.HeroAlone) Add("halt", "Halt", Key.N, "Stannar på stället.", () => Order(CommandType.HaltGroup));
        var deeper = !lines ? null : Add("fler_rader", "Fler rader", Key.O, "Smalare och djupare.", () => Order(CommandType.SetFormation, g => Math.Max(1, Width(g) - 1)));
        var wider = !lines ? null : Add("farre_rader", "Färre rader", Key.P, "Bredare och grundare.", () => Order(CommandType.SetFormation, g => Math.Min(g.Members.Count, Width(g) + 1)));
        bool regroup = loner ? CanRegroup(chosen) : lines;
        var split = !regroup ? null : Add("dela", "Dela", Key.L, "Hälften blir en egen grupp.", () =>
        {
            foreach (var g in chosen.Where(g => g.Members.Count > 1 && !Hud.Waiting.IsSplitting(g)))
            {
                Hud.Submit(CommandType.SplitGroup, g.Id);
                Hud.Keys.Splits(g);
            }
        });
        var merge = !regroup ? null : Add("sla_ihop", "Slå ihop", Key.I, chosen.Count > 1 ? "De valda av samma slag." : "Med den närmaste gruppen av samma slag.", () =>
        {
            foreach (var (into, from) in Merges(chosen)) Hud.Submit(CommandType.MergeGroups, into.Id, from.Id);
        });
        Live(() =>
        {
            attack?.SetChosen(Hud.Tools.Current == MapTools.Tool.Attack);
            march.SetChosen(Hud.Tools.Current == MapTools.Tool.March);
            bool back = retreat is not null && orders.ShowsRetreat, held = _swap.Holds(Hud, back);
            if (storm is not null)
            {
                storm.Disabled = held || !orders.CanStorm;
                storm.SetChosen(orders.IsStorming);
            }
            if (retreat is not null)
            {
                retreat.Visible = back;
                if ((storm ?? empty) is { } place) place.Visible = !retreat.Visible;
                retreat.Disabled = held || !orders.CanRetreat;
                retreat.SetChosen(orders.IsRetreating);
            }
            if (deeper is not null) deeper.Disabled = chosen.All(g => Width(g) <= 1);
            if (wider is not null) wider.Disabled = chosen.All(g => Width(g) >= g.Members.Count);
            if (split is null || merge is null) return;
            // Det som väntar i paus ser nedtryckt ut.
            split.SetChosen(chosen.Any(Hud.Waiting.IsSplitting));
            split.Disabled = chosen.All(g => g.Members.Count < 2);
            merge.SetChosen(chosen.Any(Hud.Waiting.IsMerging));
            merge.Disabled = Merges(chosen).Count == 0;
        });
    }

    /// <summary>Det Algot eller Holger kan göra, fickan och Hem, som inte finns på ett slagfält. Med fingrarna ligger de vid tummen (HandBar).</summary>
    private void BuildTricks()
    {
        var slots = Hud.Tricks.Slots;
        // Fyra med fickan, annars tre.
        int count = Math.Max(3, slots.Count + (Hud.IsField ? 0 : 1));
        var size = new Vector2((Hud.InnerWidth - 4 * (count - 1)) / count, Command + 6);
        var row = Row(4);
        foreach (var slot in slots)
        {
            var b = Hud.Tricks.Button(slot, size, Command * 0.62f);
            row.AddChild(b);
            Live(() => Hud.Tricks.Refresh(b, slot));
        }
        AddChild(row);
        if (Hud.IsField) return;
        var home = Hud.Home.Button(size, Command * 0.62f);
        row.AddChild(home);
        Live(() => Hud.Home.Refresh(home));
    }

    /// <summary>Hur många som faktiskt står i bredd: Columns kan vara större än gruppen.</summary>
    private int Width(Group g) => Math.Min(Hud.Waiting.Columns(g), g.Members.Count);

    /// <summary>
    /// Vilka grupper som går in i vilka. En ensam vald grupp tar in den närmaste av samma slag; av flera
    /// valda går de av samma slag in i den första som har plats.
    /// </summary>
    private List<(Group Into, Group From)> Merges(List<Group> chosen)
    {
        var result = new List<(Group, Group)>();
        int Max(Group g) => Hud.Data.Units[g.Unit].GroupMax;
        if (chosen.Count == 1)
        {
            var g = chosen[0];
            var near = Hud.MyGroups.Where(o => o.Id != g.Id && o.Unit == g.Unit && g.Members.Count < Max(g))
                .MinBy(o => Math.Max(Math.Abs(o.Anchor.X - g.Anchor.X), Math.Abs(o.Anchor.Y - g.Anchor.Y)));
            if (near is not null) result.Add((g, near));
            return result;
        }
        foreach (var same in chosen.GroupBy(g => g.Unit))
        {
            var into = same.First();
            int size = into.Members.Count;
            foreach (var g in same.Skip(1))
            {
                if (size >= Max(into)) break;
                result.Add((into, g));
                size += g.Members.Count;
            }
        }
        return result;
    }

    /// <summary>Råttfällan ur terrängens ark.</summary>
    private sealed partial class TrapIcon : Control
    {
        public TrapIcon()
        {
            MouseFilter = MouseFilterEnum.Ignore;
            TextureFilter = TextureFilterEnum.LinearWithMipmaps;
            CustomMinimumSize = new Vector2(36, 36);
        }

        public override void _Draw()
        {
            var s = TerrainArt.Get("rattfalla_gillrad");
            float scale = 34 / Mathf.Max(s.Region.Size.X, s.Region.Size.Y);
            var size = s.Region.Size * scale;
            DrawTextureRectRegion(s.Texture, new Rect2((Size - size) / 2, size), s.Region);
        }
    }
}
