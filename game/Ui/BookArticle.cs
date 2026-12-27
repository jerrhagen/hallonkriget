using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Handbook;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Game.Ui;

/// <summary>
/// Skriver en sida i Gårdsboken: ett hus, en vara, ett yrke, en enhet eller ett avsnitt. Var varorna kommer ifrån och vart de går
/// räknar sim/Handbook/Links.cs ut ur speldatan, så en ny byggnad eller ett ändrat recept syns här av sig självt.
/// </summary>
public sealed class BookArticle
{
    private const float Cell = 38;

    /// <summary>Luften mellan två bilder överst, och mellan dem och rubriken.</summary>
    private const int Between = 4, BesideTitle = 16;

    private readonly BookPage _page;
    private readonly GameData _data;
    private readonly Book _book;
    private readonly Faction? _faction;
    private readonly VBoxContainer _rows;
    private readonly float _width;

    public BookArticle(BookPage page, GameData data, Book book, Faction? faction, VBoxContainer rows, float width) =>
        (_page, _data, _book, _faction, _rows, _width) = (page, data, book, faction, rows, width);

    public void Write(BookTopic topic)
    {
        switch (topic.Tab)
        {
            case BookTab.Houses: House(_data.Buildings[topic.Index]); break;
            case BookTab.Goods: Good(_data.Goods[topic.Index]); break;
            case BookTab.Folk: Profession(_data.Professions[topic.Index]); break;
            case BookTab.Army: Unit(_data.Units[topic.Index]); break;
            default: Advice(topic.Index); break;
        }
    }

    // ---- Hus ----

    private void House(BuildingDef def)
    {
        var text = _book.For(def);
        var side = Seen(def.Faction);
        // Bredvid två bilder får en lång kostnad inte plats på en rad.
        var facts = Flow(14);
        foreach (var c in def.Cost) facts.AddChild(Amount(c.Good, c.Count.ToString()));
        facts.AddChild(BookText.Small(def.Buildable ? $"{Seconds(def.BuildTicks)} sekunder att bygga" : "Står från början"));
        var lines = new List<Control> { facts };
        var inside = Row(14);
        if (def.Worker is { } w)
        {
            var worker = _data.Professions[_data.ProfessionIndex(w)];
            inside.AddChild(Row(6).With(_page.FolkButton(worker, Cell).Button, BookText.Name(worker.Name)));
        }
        // En säng i ett hörn har alla hus med en arbetare. Det som är värt att veta är förråden och logen.
        if (def.Beds > 1) inside.AddChild(new IconCount(Icons.Symbol("sang"), 26, $"{def.Beds} sängar", 13));
        if (inside.GetChildCount() > 0) lines.Add(inside);
        else inside.Free();
        Head(def.IsWall ? new IconView(BookPage.Picture(def, _page.Side(def.Faction)), 112) : OnEach(def.Faction, (f, size) => new IconView(BookPage.Picture(def, f), size), def.Name), def.Name, Only(def.Faction), text.Text, lines);
        Say(text.Advice, Style.Faded);
        // Det en samlare hämtar i terrängen står i receptet.
        if (def.NextTo is not null) Say(Catalog.Needs(def), Style.Faded);

        var recipes = Links.Recipes(_data, def, side);
        if (recipes.Count > 0)
        {
            Heading(def.IsTrade ? "Bytena" : "Så görs det");
            foreach (var r in recipes) Recipe(def, r, side);
            // Ett hus som gör mycket olika har en kedja för varje vara, och de står på varornas sidor.
            if (!def.IsTrade && recipes.Count <= 2)
                foreach (var r in recipes) Draw(_book.ChainFor(r.Out[0].Good, side ?? _page.Side(def.Faction)), $"Hela vägen till {_data.Goods[r.Out[0].Good].Name.ToLowerInvariant()}");
        }
        if (def.Table > 0)
        {
            Heading("Det som ställs på bordet");
            foreach (var f in _data.Foods) _rows.AddChild(Flow(6).With(From(f.Good, side), Arrow(), Named(f.Good), Note($"{f.Mood} i humör{Bonus(f)}")));
        }
        if (def.School is { } school)
        {
            Heading("Det en elev kostar");
            foreach (var pay in school.Pay)
                foreach (var a in pay) OnOneLine(6, From(a.Good, side), Arrow(), Named(a.Good, a.Count), BookText.Small(pay == school.Pay[0] ? "till varje elev" : "eller, om det inte finns kaffe"));
            foreach (int tool in _data.Professions.Select(p => p.Tool).Where(t => t >= 0).Distinct())
                OnOneLine(6, From(tool, side), Arrow(), Named(tool, 1), BookText.Small("till de flesta yrken"));
        }
        if (def.Barracks)
        {
            Heading("Det soldaterna bär");
            foreach (var u in _data.Units.Where(u => u.Gear.Length > 0 && Links.Allowed(u.Faction, side)))
            {
                var gear = Flow(4);
                foreach (var a in u.Gear) gear.AddChild(_page.GoodButton(a.Good, Cell).Button);
                if (u.Recruits > 0) gear.AddChild(BookText.Small("och " + Recruits(u.Recruits)));
                _rows.AddChild(Row(4).With(_page.UnitButton(u, Cell).Button, Beside(NameOf(u), 142), gear));
            }
        }
        if (def.FixedUnit >= 0) Guard(def, _data.Units[def.FixedUnit], side);
    }

    /// <summary>Vedtraven och hundkojan: det som bärs dit, och enheten som sitter i.</summary>
    private void Guard(BuildingDef def, UnitDef unit, Faction? side)
    {
        Heading("Vaktar");
        var row = Flow(6);
        if (unit.Ammo is { } ammo) row.With(From(ammo.Good, side), Arrow(), Named(ammo.Good), Arrow());
        if (unit.Eats >= 0) row.With(From(unit.Eats, side), Arrow(), Named(unit.Eats), Arrow());
        _rows.AddChild(row.With(_page.UnitButton(unit, Cell).Button, BookText.Small(Catalog.Strength(unit))));
    }

    /// <summary>En rad: husen där råvarorna görs, råvarorna, det som blir och husen som ska ha det. Allt går att klicka på.</summary>
    private void Recipe(BuildingDef def, Recipe r, Faction? side)
    {
        var row = Row(6);
        if (r.In.Length > 0)
        {
            var into = Column(2);
            foreach (var a in r.In) into.AddChild(Row(4).With(From(a.Good, side), Arrow(), Named(a.Good, a.Count)));
            row.AddChild(into);
        }
        else if ((r.Gather ?? def.Gather) is { } g) row.AddChild(Beside($"{Capital(BookJson.Name(g.Terrain))} inom {g.Radius} rutor", 104));
        var time = Column(-2);
        time.With(Arrow(), BookText.Small(def.MorningTrades > 0 ? "" : $"{Seconds(r.Ticks)} s"));
        foreach (var l in time.GetChildren().OfType<Label>()) l.HorizontalAlignment = HorizontalAlignment.Center;
        row.AddChild(time);
        var made = Column(2);
        foreach (var a in r.Out) made.AddChild(Named(a.Good, a.Count));
        row.AddChild(made);
        foreach (var c in row.GetChildren().OfType<Control>()) c.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        _rows.AddChild(row);
        if (def.IsTrade) return;

        // Vart det går. Veden går till nästan allt, så det får bli flera rader.
        var consumers = new List<Control>();
        // Köket vill ha ved till både pannkakor och sylt, men är ett hus.
        foreach (var u in r.Out.SelectMany(a => Links.Uses(_data, a.Good, side)).DistinctBy(u => u.Unit is { } unit ? BookTopic.Of(unit) : u.House is { } house ? BookTopic.Of(house) : (object)u.Kind))
            if (Consumer(u) is { } c) consumers.Add(c);
        if (consumers.Count == 0) return;
        var on = Flow(3).With(consumers.ToArray<Node>());
        row.AddChild(Arrow());
        row.AddChild(on);
        if (row.GetCombinedMinimumSize().X <= _width) return;
        // På telefonens smalaste blad får de en egen rad under.
        var arrow = row.GetChild(row.GetChildCount() - 2);
        row.RemoveChild(arrow);
        row.RemoveChild(on);
        _rows.AddChild(Row(6).With(arrow, on));
    }

    // ---- Varor ----

    private void Good(GoodDef good)
    {
        // Hör varan till den andra gården läses sidan som den.
        var owner = Links.Owner(_data, good.Index);
        var side = _faction is null ? null : Seen(owner);
        Head(new IconView(Icons.Good(_data, good.Index), 84), good.Name, Only(owner), _book.For(good), Array.Empty<Control>());

        Heading("Kommer från");
        foreach (var s in Links.Sources(_data, good.Index, side))
        {
            // Pannkakorna tar fyra varor, och de får inte plats på en rad.
            var recipe = Flow(6);
            foreach (var a in s.Recipe.In) recipe.AddChild(Named(a.Good, a.Count));
            if (s.Recipe.In.Length == 0 && (s.Recipe.Gather ?? s.House.Gather) is { } g) recipe.AddChild(BookText.Small(Capital(BookJson.Name(g.Terrain))));
            var made = Row(6).With(Arrow(), Amount(good.Index, s.Recipe.Out.First(a => a.Good == good.Index).Count.ToString()));
            if (s.House.MorningTrades == 0) made.AddChild(BookText.Small($"{Seconds(s.Recipe.Ticks)} s"));
            _rows.AddChild(Row(6).With(_page.HouseButton(s.House, Cell).Button, Beside(s.House.Name, 124), recipe.With(made)));
        }

        Heading("Går till");
        var grid = new GridContainer { Columns = 2 };
        grid.AddThemeConstantOverride("h_separation", 8);
        float half = _width / 2 - 8;
        foreach (var u in Links.Uses(_data, good.Index, side))
            if (Consumer(u) is { } c) grid.AddChild(Row(6).With(c, Beside(Meaning(u, good.Index), half - Cell - 8)));
        _rows.AddChild(grid);

        var chain = _book.ChainFor(good.Index, side ?? Faction.Torpet) ?? _book.ChainFor(good.Index, Faction.Storgarden);
        Draw(chain, "Hela kedjan");
    }

    private string Meaning(Use u, int good) => u.Kind switch
    {
        UseKind.Recipe => $"{u.House!.Name}: {string.Join(" och ", u.Recipe!.Out.Select(a => _data.Goods[a.Good].Name.ToLowerInvariant()))}",
        UseKind.Food => $"Kafferepet: {_data.Food(good)!.Mood} i humör",
        UseKind.Lesson => u.Count == 1 ? "En elev i Lillstugan" : $"En elev i Lillstugan, {u.Count} stycken",
        UseKind.Tool => "En elev som ska ha ett yrke",
        UseKind.Gear => NameOf(u.Unit!),
        UseKind.Ammo => $"{NameOf(u.Unit!)}: skotten",
        UseKind.Fuel => $"{NameOf(u.Unit!)}: bränslet",
        UseKind.Fed => $"{NameOf(u.Unit!)}: hundens mat",
        UseKind.Building => "Nästan alla byggen",
        UseKind.Gravel => $"Grusväg, {u.Count} per ruta",
        _ => "Kafferasten",
    };

    // ---- Folk ----

    private void Profession(ProfessionDef p)
    {
        var house = Links.Workplace(_data, p) ?? (p.Role == PersonRole.Recruit ? _data.Buildings.FirstOrDefault(b => b.Barracks) : null);
        var picture = OnEach(house?.Faction ?? FactionRule.Both, (f, size) => new DollIcon(Icons.Figure(p, f), size, whole: true), p.Name);
        Head(picture, p.Name, house is null ? "" : Only(house.Faction), _book.For(p), Array.Empty<Control>());
        if (house is not null)
        {
            Heading(p.Role == PersonRole.Recruit ? "Väntar i" : "Arbetar i");
            _rows.AddChild(Row(8).With(_page.HouseButton(house, 52).Button, BookText.Text(house.Name)));
        }
        if (_data.Buildings.FirstOrDefault(b => b.School is not null) is not { School: { } school } room) return;
        Heading("Lärs upp i");
        var parts = new List<Control> { _page.HouseButton(room, 52).Button, BookText.Text(room.Name) };
        foreach (var a in school.Pay[0]) parts.Add(Named(a.Good, a.Count));
        if (p.Tool >= 0) parts.Add(Named(p.Tool, 1));
        parts.Add(BookText.Small($"{Seconds(school.Ticks)} s"));
        OnOneLine(6, parts.ToArray());
        if (p.Role == PersonRole.Carrier)
            foreach (var f in Links.Camps(FactionRule.Both, _faction)) Say($"På {Catalog.Name(f)} bär de {Goods(p.For(f).Load)} åt gången.", Style.Faded);
    }

    // ---- Armén ----

    private void Unit(UnitDef unit)
    {
        var text = _book.For(unit);
        var side = _page.Side(unit.Faction);
        var camps = Links.Camps(unit.Faction, _faction);
        // Samma enhet heter olika på de två gårdarna, och reglerna är desamma: båda namnen är rubriker, det egna först.
        var names = Links.Names(unit).OrderBy(n => n.Camp == side ? 0 : 1).ToList();
        // Bara enheter med en egen figur visas från topp till tå; katapulten, traktorn och husen visas som varan eller huset.
        var picture = OnEach(unit.Faction, (f, size) => unit.Fixed is { } id ? new IconView(BookPage.Picture(_data.Building(id), f), size) : Whole(unit, f, size), names.Select(n => n.Name).ToArray());
        Head(picture, names.ConvertAll(n => (n.Name, names.Count > 1 ? "På " + Catalog.Name(n.Camp!.Value) : Only(unit.Faction))), text.Text, Array.Empty<Control>());
        foreach (var f in camps)
            if (unit.LookOf(f).Story is { Length: > 0 } story)
                if (camps.Count == 1) Say(story);
                else _rows.AddChild(Row(8).With(Top(Style.Wrapped(BookText.Small(Catalog.Name(f)), 74)), Text(story, _width - 82)));
        Say(text.Strong);
        Say(text.Weak, Style.Faded);

        var numbers = Flow(22);
        void Number(string name, string value) => numbers.AddChild(Column(-2).With(BookText.Small(name), BookText.Number(value)));
        if (unit.Attack > 0) Number("Anfall", unit.Attack.ToString());
        if (unit.Fixed is null)
        {
            Number("Försvar", unit.Defence.ToString());
            Number("Humör", unit.Mood.ToString());
            Number("Fart", Book.Speed(unit).ToString());
        }
        Number("Når", unit.IsRanged ? $"{unit.Range} rutor" : unit.Reach > 1 ? $"{unit.Reach} rutor" : "nära");
        if (unit.MinRange > 0) Number("Inte närmare än", $"{unit.MinRange} rutor");
        if (unit.Storm > 0) Number("Vid stormning", $"+{unit.Storm}");
        _rows.AddChild(numbers);

        if (unit.Gear.Length > 0 || unit.Recruits > 0 || unit.Fixed is not null)
        {
            Heading(unit.Fixed is null ? "Det en beställning kostar" : "Sitter i");
            // Kavalleriet bär fyra saker, och de får inte plats på en rad i ett litet fönster.
            var row = Flow(6);
            if (unit.Fixed is { } house) row.With(_page.HouseButton(_data.Building(house), Cell).Button, BookText.Text(_data.Building(house).Name));
            // Fem gäss på en gång kostar fem gäss.
            foreach (var a in unit.Gear) row.AddChild(Named(a.Good, a.Count * unit.Squad));
            if (unit.Recruits > 0 && _data.Professions.FirstOrDefault(p => p.Role == PersonRole.Recruit) is { } recruit)
                row.AddChild(Row(6).With(_page.FolkButton(recruit, Cell).Button, BookText.Name(Recruits(unit.Recruits))));
            if (unit.Ammo is { } ammo) row.AddChild(Row(6).With(BookText.Small("Skjuter"), Named(ammo.Good)));
            if (unit.Fuel is { } fuel && unit.Gear.All(a => a.Good != fuel.Good)) row.AddChild(Row(6).With(BookText.Small("Går på"), Named(fuel.Good)));
            if (unit.Eats >= 0) row.AddChild(Row(6).With(BookText.Small("Äter"), Named(unit.Eats)));
            _rows.AddChild(row);
        }

        Strikes(unit);
        Draw(_book.ChainFor(unit, side), "Hela kedjan");
    }

    /// <summary>Hur många slag det tar, åt båda hållen, mot var och en som går i fält.</summary>
    private void Strikes(UnitDef unit)
    {
        Heading("Så många slag eller träffar tar det");
        var others = _data.Units.Where(u => u.Fixed is null && u != unit).ToList();
        var whole = StrikeTable(unit, others, others.Count);
        // Knapparna får sina rätta mått först när de sitter på bladet.
        _rows.AddChild(whole);
        if (whole.GetCombinedMinimumSize().X <= _width) return;
        // På telefonens smalaste blad delas tabellen i två. Figurerna blir då så stora att talen får plats under dem.
        whole.Free();
        int half = (others.Count + 1) / 2;
        _rows.With(StrikeTable(unit, others.GetRange(0, half), half), StrikeTable(unit, others.GetRange(half, others.Count - half), half));
    }

    /// <summary>En rad figurer med talen under. columns är hur många som ska få plats i bredd, så att två tabeller under varandra blir lika.</summary>
    private GridContainer StrikeTable(UnitDef unit, List<UnitDef> others, int columns)
    {
        float cell = Mathf.Min(Cell, (_width - 88) / columns - 3);
        var grid = new GridContainer { Columns = others.Count + 1 };
        // Ett tresiffrigt tal är bredare än den minsta figuren, och tar då av luften emellan.
        grid.AddThemeConstantOverride("h_separation", 1);
        grid.AddChild(new Control { CustomMinimumSize = new Vector2(82, 0) });
        foreach (var u in others) grid.AddChild(_page.UnitButton(u, cell).Button);
        void Line(string name, Func<UnitDef, int> strikes)
        {
            grid.AddChild(BookText.Small(name));
            foreach (var u in others)
            {
                int n = strikes(u);
                var label = BookText.Text(n > 0 ? n.ToString() : "–", n is > 0 and <= 6 ? Style.Ink : Style.Faded);
                label.HorizontalAlignment = HorizontalAlignment.Center;
                grid.AddChild(label);
            }
        }
        if (unit.Attack > 0) Line("Att slå ut", u => Links.StrikesToBeat(unit, u));
        if (unit.Fixed is null) Line("Den tål av", u => Links.StrikesToBeat(u, unit));
        return grid;
    }

    private Control Whole(UnitDef unit, Faction side, float size)
    {
        var small = Icons.Unit(_data, unit, side, size);
        if (small is IconView machine) return machine;
        small.Free();
        return new DollIcon(Icons.Figure(unit, side), size, whole: true);
    }

    /// <summary>
    /// Bilden överst. Det som båda gårdarna har visas som det ser ut på var och en, bredvid varandra med gårdens namn under och
    /// den egna först. Det som bara den ena har är en ensam bild, och då står det vid namnet. titles är rubrikerna intill.
    /// </summary>
    private Control OnEach(FactionRule rule, Func<Faction, float, Control> picture, params string[] titles)
    {
        var camps = Links.Camps(rule, _faction);
        if (camps.Count == 1) return picture(camps[0], 116);
        // Bredvid två bilder ska det gå in fyra eller fem ord på en rad också i det smalaste bladet.
        // Ett långt namn går inte att bryta. På telefonens smalaste blad blir bilderna så små att det får plats.
        float size = Mathf.Min(_width > 480 ? 112 : 88, Mathf.Floor((_width - BesideTitle - titles.Max(BookText.TitleWidth) - Between) / 2));
        var row = Row(Between);
        foreach (var f in camps)
        {
            var name = BookText.Small(Catalog.Name(f));
            name.HorizontalAlignment = HorizontalAlignment.Center;
            row.AddChild(Column(0).With(picture(f, size), name));
        }
        return row;
    }

    // ---- Råd och avsnitt ----

    private void Advice(int index)
    {
        switch (index)
        {
            case BookTopic.Steps:
            case BookTopic.Tips:
                var entries = index == BookTopic.Steps ? _book.Steps : _book.Advice;
                _rows.AddChild(BookText.Title(index == BookTopic.Steps ? "De första tio minuterna" : "Tio råd från Sixten"));
                for (int i = 0; i < entries.Count; i++)
                    _rows.AddChild(Row(10).With(Top(Style.Wrapped(BookText.Title((i + 1).ToString()), 26)), Column(0).With(BookText.Heading(entries[i].Title), index == BookTopic.Tips ? Style.Wrapped(BookText.Hand(entries[i].Text), _width - 40) : Text(entries[i].Text, _width - 40, Style.Faded))));
                break;
            case BookTopic.Keys:
                _rows.AddChild(BookText.Title(Tablet.Point("Tangenter och klick", "Med fingrarna")));
                foreach (var group in Tablet.Fingers ? Gestures() : _book.Keys)
                {
                    Heading(group.Title);
                    var grid = new GridContainer { Columns = 2 };
                    grid.AddThemeConstantOverride("h_separation", 12);
                    foreach (var line in group.Lines) grid.With(Top(Text(line.Key, 150)), Text(line.Text, _width - 164, Style.Faded));
                    _rows.AddChild(grid);
                }
                break;
            default:
                var chapter = _book.Chapters[index - BookTopic.FirstChapter];
                _rows.AddChild(BookText.Title(chapter.Title));
                Say(chapter.Lead, Style.Faded);
                foreach (string line in chapter.Lines)
                {
                    if (line.StartsWith("# ")) Heading(line[2..]);
                    else if (line.StartsWith("- ")) _rows.AddChild(Row(8).With(Top(BookText.Text("•")), Text(line[2..], _width - 18)));
                    else Say(line);
                }
                break;
        }
    }

    private static IEnumerable<KeyGroup> Gestures() =>
        FingerWords.Gestures.Select(g => new KeyGroup(g.Title, g.Lines.Select(l => new KeyLine(l.Key, l.Text)).ToArray()));

    // ---- Byggstenar ----

    /// <summary>Överst: bilden, namnet, vilken gård det gäller och texten.</summary>
    private void Head(Control picture, string name, string only, string text, IEnumerable<Control> more) => Head(picture, new[] { (name, only) }, text, more);

    private void Head(Control picture, IEnumerable<(string Name, string Only)> names, string text, IEnumerable<Control> more)
    {
        picture.SizeFlagsVertical = Control.SizeFlags.ShrinkBegin;
        float width = _width - picture.GetCombinedMinimumSize().X - BesideTitle;
        var words = Column(6);
        foreach (var (name, only) in names)
        {
            var title = Flow(12).With(BookText.Title(name));
            if (only != "") title.AddChild(BookText.Small(only));
            words.AddChild(title);
        }
        if (text != "") words.AddChild(Text(text, width));
        foreach (var c in more) words.AddChild(c);
        _rows.AddChild(Row(BesideTitle).With(picture, words));
    }

    private void Heading(string text) => _rows.With(Style.Divider(), BookText.Heading(text));

    private void Say(string text, Color? color = null)
    {
        if (text != "") _rows.AddChild(Text(text, _width, color));
    }

    /// <summary>Kedjan bakom en vara. Är det bara ett hus till bakom står det redan på raden ovanför.</summary>
    private void Draw(Chain? chain, string title)
    {
        if (chain is null || chain.Nodes.Length < 3) return;
        Heading(title);
        _rows.AddChild(new ChainView(_page, _data, chain, _width));
    }

    private static Label Text(string text, float width, Color? color = null) => Style.Wrapped(BookText.Text(text, color), width);

    /// <summary>En förklaring sist på en rad. Är den längre än hela bladet bryts den.</summary>
    private Label Note(string text)
    {
        var label = BookText.Small(text);
        return label.GetCombinedMinimumSize().X <= _width ? label : Style.Wrapped(label, _width);
    }

    /// <summary>Ett namn intill en bild, brutet på den bredd det får.</summary>
    private static Label Beside(string text, float width) => Style.Wrapped(BookText.Name(text), width);

    private static Label Arrow() => BookText.Text("→", Style.Faded);

    private static T Top<T>(T control) where T : Control
    {
        control.SizeFlagsVertical = Control.SizeFlags.ShrinkBegin;
        return control;
    }

    private static HBoxContainer Row(int separation)
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", separation);
        return row;
    }

    /// <summary>En rad som bryts bara om den är bredare än bladet, som den kan vara på en telefon.</summary>
    private void OnOneLine(int separation, params Control[] parts)
    {
        var row = Row(separation).With(parts);
        _rows.AddChild(row);
        if (row.GetCombinedMinimumSize().X <= _width) return;
        foreach (var part in parts) row.RemoveChild(part);
        row.Free();
        _rows.AddChild(Flow(separation).With(parts));
    }

    private static VBoxContainer Column(int separation)
    {
        var column = new VBoxContainer();
        column.AddThemeConstantOverride("separation", separation);
        return column;
    }

    /// <summary>En rad som bryts när den är bredare än platsen.</summary>
    private static HFlowContainer Flow(int separation)
    {
        var flow = new HFlowContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, SizeFlagsVertical = Control.SizeFlags.ShrinkCenter };
        flow.AddThemeConstantOverride("h_separation", separation);
        flow.AddThemeConstantOverride("v_separation", 3);
        return flow;
    }

    /// <summary>Husen där varan kommer ifrån. I spelet det egna lägrets.</summary>
    private Control From(int good, Faction? side)
    {
        var row = Row(2);
        foreach (var house in Links.Sources(_data, good, side).Select(s => s.House).Distinct()) row.AddChild(_page.HouseButton(house, Cell).Button);
        return row;
    }

    /// <summary>En vara med namn och antal, som en knapp till dess sida.</summary>
    private Button Named(int good, int count = 0)
    {
        string name = _data.Goods[good].Name;
        var label = BookText.Name(count > 0 ? $"{count} {name.ToLowerInvariant()}" : name);
        var b = MenuParts.Button("", Cell);
        var content = Row(4).With(new IconView(Icons.Good(_data, good), 26), label);
        b.CustomMinimumSize = new Vector2(26 + 4 + BookText.Plain.GetStringSize(label.Text, HorizontalAlignment.Left, -1, BookText.SmallSize).X + 18, Cell);
        b.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        b.Containing(content, 7);
        return b.OnPress(() => _page.Open(BookTopic.Of(_data.Goods[good])));
    }

    private IconCount Amount(int good, string count) => _page.Pointed(new IconCount(Icons.Good(_data, good), 26, count) { MouseFilter = Control.MouseFilterEnum.Stop }, _data.Goods[good].Name);

    /// <summary>Den som ska ha varan, som en knapp. Byggena, grusvägen och kafferasten har ingen egen sida.</summary>
    private Control? Consumer(Use u) => u.Kind switch
    {
        UseKind.Gear or UseKind.Ammo or UseKind.Fuel or UseKind.Fed => _page.UnitButton(u.Unit!, Cell).Button,
        UseKind.Building => Symbol("bygg", "Byggen"),
        UseKind.Gravel => Symbol("grusvag", "Grusväg"),
        UseKind.Break => _data.Units.FirstOrDefault(x => x.Server) is { } server ? _page.UnitButton(server, Cell).Button : null,
        _ => u.House is { } house ? _page.HouseButton(house, Cell).Button : null,
    };

    private Control Symbol(string name, string text)
    {
        var box = new CenterContainer { CustomMinimumSize = new Vector2(Cell, Cell) };
        return _page.Pointed(box.With(new IconView(Icons.Symbol(name), Cell - 10)), text);
    }

    /// <summary>Lägret vars recept visas: det egna, eller det andra för ett hus som bara finns där. Null är båda.</summary>
    private Faction? Seen(FactionRule rule) => rule == FactionRule.Both ? _faction : _page.Side(rule);

    /// <summary>Enhetens namn på gården boken läses på. I huvudmenyn läses den inte på någon, och då står båda namnen.</summary>
    private string NameOf(UnitDef unit) => _faction is null ? _page.Both(unit) : unit.NameIn(_page.Side(unit.Faction));

    private static string Only(FactionRule rule) => rule switch
    {
        FactionRule.Torpet => "Bara på Torpet",
        FactionRule.Storgarden => "Bara på Storgården",
        _ => "",
    };

    private string Bonus(FoodDef f) => f.Bonus switch
    {
        FoodBonus.Speed => $", och går {f.BonusPercent} procent fortare",
        FoodBonus.Work => $", och arbetar {f.BonusPercent} procent fortare",
        // Anfallets tal är inte procent utan läggs till varje slag.
        FoodBonus.Attack => $" till {string.Join(" eller ", f.With.Select(w => _data.Goods[w].Name.ToLowerInvariant()))}, och soldater får {f.BonusPercent} till i anfall",
        _ => "",
    };

    private static string Goods(int n) => n == 1 ? "en vara" : $"{NarratorLines.Word(n)} varor";

    private static string Recruits(int n) => n == 1 ? "en rekryt" : $"{NarratorLines.Word(n)} rekryter";

    private static int Seconds(int ticks) => ticks / GameState.TicksPerSecond;

    private static string Capital(string s) => s.Length == 0 ? s : char.ToUpperInvariant(s[0]) + s[1..];
}
