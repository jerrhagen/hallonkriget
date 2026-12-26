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
/// och formationens kommandon. Är flera valda gäller kommandona alla.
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

    private int _scrolled;
    private string _shown = "";

    public ArmyPage(Hud hud) : base(hud)
    {
    }

    private List<Group> Chosen => Hud.SelectedGroups.Select(id => Hud.State.Groups[id]).Where(g => !g.IsEmpty).ToList();

    protected override string Shape() => string.Join(",", Hud.MyGroups.Select(g => g.Id)) + "/" + string.Join(",", Hud.SelectedGroups) + "/" + Hud.SelectedSoldier?.Id + "/" + Low;

    protected override void Build()
    {
        var chosen = Chosen;
        Control? person = null;
        if (chosen.Count > 0)
        {
            BuildHeader(chosen);
            if (chosen.Count == 1 && Hud.SelectedSoldier is { } soldier && !Hud.Data.Units[soldier.Unit].Hero) person = SoldierRow(soldier);
            if (person is not null && !Low) AddChild(person);
            BuildCommands(chosen);
            AddChild(Style.Divider());
        }

        // Många grupper rullar för sig, så att kommandona står kvar.
        SizeFlagsVertical = SizeFlags.ExpandFill;
        var list = new VBoxContainer().Fill();
        list.AddThemeConstantOverride("separation", 3);
        // I ett lågt fönster rullar den man klickade på med listan i stället för att tränga undan den.
        if (person is not null && Low) list.AddChild(person);
        Control? first = null;
        foreach (var g in Hud.MyGroups)
        {
            var row = GroupRow(g);
            list.AddChild(row);
            if (chosen.Contains(g)) first ??= row;
        }
        if (!Hud.MyGroups.Any()) list.AddChild(Style.Wrapped(Style.Small("Inga soldater. Rekryter får utrustning i logen."), Hud.InnerWidth - 20));
        var scroll = new ScrollContainer { SizeFlagsVertical = SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        AddChild(scroll.Rolling(list));
        KeepPlace(scroll, person is not null && Low ? person : first);

        // Med en vald grupp står fällan sist bland kommandona, så att listan får plats.
        if (chosen.Count > 0) return;
        AddChild(Style.Divider());
        var trap = TrapButton(Cell);
        trap.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
        AddChild(trap);
    }

    /// <summary>Listan står kvar där den var när sidan görs om, och rullar fram en grupp som just har valts.</summary>
    private void KeepPlace(ScrollContainer scroll, Control? chosen)
    {
        string now = string.Join(",", Hud.SelectedGroups) + "/" + Hud.SelectedSoldier?.Id;
        bool changed = now != _shown, settled = false;
        int at = _scrolled;
        _shown = now;
        Live(() =>
        {
            if (settled) _scrolled = scroll.ScrollVertical;
        });
        // Först i nästa bildruta har raderna fått sina platser.
        GetTree().Connect(SceneTree.SignalName.ProcessFrame, Callable.From(() =>
        {
            if (!IsInstanceValid(scroll) || !scroll.IsInsideTree()) return;
            scroll.ScrollVertical = at;
            if (changed && IsInstanceValid(chosen) && chosen!.IsInsideTree()) scroll.EnsureControlVisible(chosen);
            settled = true;
        }), (uint)ConnectFlags.OneShot);
    }

    private IconButton TrapButton(float cell)
    {
        var trap = IconButton.WithPicture(new TrapIcon(), cell, Style.BigButton);
        trap.OnPress(() => Hud.Tools.Toggle(MapTools.Tool.Trap));
        Live(() => trap.SetChosen(Hud.Tools.Current == MapTools.Tool.Trap));
        Hud.Card.Explain(trap, c => c.Title("Råttfälla")
            .Line("Läggs ut på en ruta och gillras av en hantlangare. Fienden ser den inte.")
            .Line($"{Hud.State.Traps.Count(t => t.Owner == Hud.Me)} av högst {GameState.MaxTraps}."));
        return trap;
    }

    private IEnumerable<Person> Members(Group g) => GroupStatus.Members(Hud, g);

    /// <summary>En grupp i listan: enheten, hur många, humöret och vad den gör.</summary>
    private Control GroupRow(Group g)
    {
        var unit = Hud.Data.Units[g.Unit];
        var b = new Button { CustomMinimumSize = new Vector2(0, 44), FocusMode = FocusModeEnum.None };
        b.OnPress(() =>
        {
            // Skift lägger till eller tar bort en grupp ur valet.
            var now = Hud.SelectedGroups;
            if (Input.IsKeyPressed(Key.Shift)) Hud.SelectGroups(now.Contains(g.Id) ? now.Where(i => i != g.Id).ToList() : now.Append(g.Id).ToList());
            else
            {
                // Ett klick väljer och låter kameran stå: man tittar ofta redan på platsen dit gruppen ska, och flyttas kartan
                // hamnar högerklicket någon annanstans. Ett klick till går dit där gruppen är, och ser man den släpps den.
                var at = WorldView.TileCenter(Hud.State.GroupCenter(g));
                if (now.Count != 1 || now[0] != g.Id) Hud.SelectGroup(g.Id);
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
        b.AddChild(row.With(Icons.Unit(Hud.Data, unit, Hud.Faction, 36), count, mood, order));
        Hud.Card.Explain(b, c => c.Title(Catalog.UnitName(unit, Hud.Faction)).About(BookTopic.Of(unit)).Line(GroupStatus.Of(Hud, g).Text)
            .Line(Hud.Sees(WorldView.TileCenter(Hud.State.GroupCenter(g))) ? "" : Hud.SelectedGroups.Contains(g.Id) ? "Klicka igen för att se den på kartan." : "Klicka för att välja den, och igen för att se den."));
        Live(() =>
        {
            count.Text = g.Members.Count.ToString();
            mood.SetMood(Hud.MoodPercent(Members(g)));
            // Ikonen säger varför gruppen står still, också utan att man väljer den.
            order.Path = GroupStatus.Of(Hud, g).Icon;
            MenuParts.SetChosen(b, Hud.SelectedGroups.Contains(g.Id));
        });
        return b;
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
            head.AddChild(Icons.Unit(Hud.Data, first, Hud.Faction, faceWidth));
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
            Hud.Card.Explain(name, c => c.Title(Catalog.UnitName(first, Hud.Faction)).About(BookTopic.Of(first)).Line(Catalog.Describe(first, Hud.Faction)).Line(Catalog.Strength(first)));
        }
        var status = Style.Small("");
        status.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        status.ClipText = true;
        var words = new VBoxContainer().Fill();
        words.AddThemeConstantOverride("separation", 0);
        words.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        var mood = new Meter("gron");
        var moodRow = new VBoxContainer { MouseFilter = MouseFilterEnum.Stop, SizeFlagsVertical = SizeFlags.ShrinkCenter }.Fill();
        Hud.Card.Explain(moodRow, c => c.Title("Humör").Line("Sjunker av hunger och av strid. Den som når noll går hem."));
        words.With(name, new Control { CustomMinimumSize = new Vector2(0, 4) }, moodRow.With(mood));
        AddChild(head.With(words, FeedButton(chosen)));
        // Raden står under huvudet, där en hel mening får plats.
        AddChild(status);

        // Antalet och det gruppen har med sig, i en rad.
        var facts = Row(12);
        facts.CustomMinimumSize = new Vector2(0, 30);
        AddChild(facts);
        IconCount Fact(string icon, string title, string line)
        {
            var f = new IconCount(icon, 26) { MouseFilter = MouseFilterEnum.Stop };
            Hud.Card.Explain(f, c => c.Title(title).Line(line));
            facts.AddChild(f);
            return f;
        }
        var count = Fact(Icons.Symbol("folk", Hud.Faction), "Antal", "Så många är kvar.");
        IconCount? shots = null, fuel = null;
        if (alone && first.IsRanged)
            shots = Fact(first.Ammo is { } ammo ? Icons.Good(Hud.Data, ammo.Good) : Icons.Symbol("patron"), "Skott kvar",
                first.Hero ? "Den som har skjutit slut går hem till stugan och laddar." : "Den som har skjutit slut går till logen och hämtar.");
        if (alone && first.Fuel is { } tank) fuel = Fact(Icons.Good(Hud.Data, tank.Good), "Bensin kvar", "Går åt när den kör. Tankar vid en egen loge.");
        var coffee = Fact(Icons.Good(Hud.Data, Hud.Data.GoodIndex("kaffe")), "Kaffe på rasten", "Så många har fått sin kopp. Den som blir utan tappar humöret.");
        var medals = Fact(Icons.Symbol("medalj"), "Medaljer", "Har klarat tre sammanstötningar och slår hårdare.");

        Live(() =>
        {
            var people = All().ToList();
            var now = GroupStatus.Of(Hud, chosen);
            status.Text = now.Text;
            status.AddThemeColorOverride("font_color", now.Color);
            mood.SetMood(Hud.MoodPercent(people));
            count.Set(people.Count.ToString());
            if (shots is not null)
            {
                int left = people.Sum(p => p.Shots), full = people.Count * first.MaxShots;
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

    /// <summary>Skålen bredvid humöret: mata de valda.</summary>
    private IconButton FeedButton(List<Group> chosen)
    {
        var feed = new IconButton(Icons.Symbol("mata"), Cell, Style.BigButton) { IconSize = 36, SizeFlagsVertical = SizeFlags.ShrinkCenter };
        feed.OnPress(() =>
        {
            foreach (var g in chosen.Where(g => Hud.State.CanFeed(Hud.Me, g.Id))) Hud.Submit(CommandType.FeedGroup, g.Id);
        });
        Live(() =>
        {
            feed.Disabled = !chosen.Any(g => Hud.State.CanFeed(Hud.Me, g.Id));
            feed.SetChosen(chosen.Any(g => Hud.Waiting.IsFeeding(g) || Members(g).Any(p => p.MealDue)));
        });
        Hud.Card.Explain(feed, c =>
        {
            // Det är två olika saker för den som håller hallonsnåret. I femte speltestet gick tolv man hem för att äta, och grannen kom.
            var hungry = chosen.SelectMany(Members).Where(p => p.Mood < Hud.State.MaxMood(p) && !Hud.Data.Units[p.Unit].Hero).ToList();
            int walks = hungry.Count(p => !Hud.State.ServerCanFeed(p));
            string server = Hud.Data.Units.First(u => u.Server && u.AllowedFor(Hud.Faction)).NameIn(Hud.Faction);
            c.Title("Mata");
            if (feed.Disabled || hungry.Count == 0) c.Line($"{server} går till dem med mat. Annars går de själva till kafferepet och kommer sedan tillbaka.");
            else if (walks == 0) c.Line($"{server} går till dem med mat, och de står kvar.");
            else c.Line($"{(walks == hungry.Count ? "De" : walks == 1 ? "En av dem" : $"{walks} av dem")} går själva till kafferepet och kommer sedan tillbaka.{(walks == hungry.Count ? " Under tiden är platsen tom." : "")}")
                .Line($"{server} kommer till dem när det finns mat att bära ut.");
            if (feed.Disabled) c.Line(chosen.SelectMany(Members).All(p => p.Mood >= Hud.State.MaxMood(p) || Hud.Data.Units[p.Unit].Hero) ? "Ingen är hungrig." : "Det finns ingen mat.", Style.Red);
        });
        return feed;
    }

    private void BuildCommands(List<Group> chosen)
    {
        var grid = Grid(Columns);
        AddChild(grid);
        IconButton Add(string symbol, string title, string line, Action action)
        {
            var b = new IconButton(Icons.Symbol(symbol), Command, Style.BigButton) { IconSize = Command * 0.75f };
            b.OnPress(action);
            Hud.Card.Explain(b, c => c.Title(title).Line(line));
            grid.AddChild(b);
            return b;
        }
        void Order(CommandType type, Func<Group, int>? a = null)
        {
            foreach (var g in chosen) Hud.Submit(type, g.Id, a?.Invoke(g) ?? 0);
        }

        bool thicket = Hud.State.HasThicketVictory;
        string holds = thicket ? " Står fienden i hallonsnåret går de dit och håller det." : "";
        var attack = Add("anfall", "Anfall", Tablet.Point(
            thicket ? $"Högerklicka på en fiende eller ett fiendehus.{holds} Klicka här först om de ska jaga i stället." : "Högerklicka på en fiende eller ett fiendehus, eller klicka här först.",
            $"Tryck på en fiende eller ett fiendehus på kartan.{holds} Tryck här först om de {(thicket ? "ska jaga i stället" : "står så tätt att det är svårt att träffa rätt")}."),
            () => Hud.Tools.Toggle(MapTools.Tool.Attack));
        var storm = Add("storma", "Storma", "", () =>
        {
            foreach (var g in chosen.Where(g => Hud.State.CanStorm(Hud.Me, g.Id))) Hud.Submit(CommandType.StormGroup, g.Id);
        });
        Hud.Card.Explain(storm, c =>
        {
            c.Title("Storma").Line("Springer sista biten och slår mycket hårt en gång. Sedan är de andfådda.");
            if (storm.Disabled) c.Line(WhyNoStorm(chosen), Style.Red);
        });
        var march = Add("ga", "Gå", Tablet.Point("Högerklicka på marken. Dra för att välja åt vilket håll de ska stå.", "Tryck på marken. Håll kvar fingret tills ringen är hel och dra, så väljer du åt vilket håll de ska stå."), () => Hud.Tools.Toggle(MapTools.Tool.March));
        Add("vand_vanster", "Vänster om", "", () => Order(CommandType.TurnGroup, g => (Hud.Waiting.Facing(g) + 7) % 8));
        Add("vand_hoger", "Höger om", "", () => Order(CommandType.TurnGroup, g => (Hud.Waiting.Facing(g) + 1) % 8));
        Add("halt", "Halt", "Stannar på stället.", () => Order(CommandType.HaltGroup));
        var deeper = Add("fler_rader", "Fler rader", "Smalare och djupare.", () => Order(CommandType.SetFormation, g => Math.Max(1, Width(g) - 1)));
        var wider = Add("farre_rader", "Färre rader", "Bredare och grundare.", () => Order(CommandType.SetFormation, g => Math.Min(g.Members.Count, Width(g) + 1)));
        var split = Add("dela", "Dela", "Hälften blir en egen grupp.", () =>
        {
            foreach (var g in chosen.Where(g => g.Members.Count > 1 && !Hud.Waiting.IsSplitting(g))) Hud.Submit(CommandType.SplitGroup, g.Id);
        });
        var merge = Add("sla_ihop", "Slå ihop", chosen.Count > 1 ? "De valda av samma slag." : "Med den närmaste gruppen av samma slag.", () =>
        {
            foreach (var (into, from) in Merges(chosen)) Hud.Submit(CommandType.MergeGroups, into.Id, from.Id);
        });
        grid.AddChild(TrapButton(Command));
        Live(() =>
        {
            attack.SetChosen(Hud.Tools.Current == MapTools.Tool.Attack);
            march.SetChosen(Hud.Tools.Current == MapTools.Tool.March);
            storm.Disabled = !chosen.Any(g => Hud.State.CanStorm(Hud.Me, g.Id));
            storm.SetChosen(chosen.Any(g => Hud.Waiting.IsStorming(g) || Members(g).Any(p => p.StormTicks > 0)));
            deeper.Disabled = chosen.All(g => Width(g) <= 1);
            wider.Disabled = chosen.All(g => Width(g) >= g.Members.Count);
            // Det som väntar i paus ser nedtryckt ut.
            split.SetChosen(chosen.Any(Hud.Waiting.IsSplitting));
            split.Disabled = chosen.All(g => g.Members.Count < 2);
            merge.SetChosen(chosen.Any(Hud.Waiting.IsMerging));
            merge.Disabled = Merges(chosen).Count == 0;
        });
    }

    /// <summary>Varför ingen av de valda kan storma: det som är närmast att gå över.</summary>
    private string WhyNoStorm(List<Group> chosen)
    {
        var best = chosen.Select(g => (Group: g, Why: Hud.State.StormStatusOf(Hud.Me, g.Id))).Where(x => x.Why != StormStatus.NotThisUnit).ToList();
        if (best.Count == 0) return "De här stormar inte.";
        return best[0].Why switch
        {
            // Bara de som vilar räknas: en grupp som aldrig har stormat har tiden noll, och då stod det "en sekund".
            StormStatus.Resting => $"Vilar i {GroupStatus.Seconds(Math.Max(1, (best.Where(x => x.Why == StormStatus.Resting).Min(x => x.Group.StormReadyAt) - Hud.State.TickCount) / GameState.TicksPerSecond))} till.",
            StormStatus.OnBreak => "De har rast.",
            StormStatus.InChurch => "Det är kyrktid.",
            StormStatus.Locked => "De är redan framme.",
            _ => $"Ingen fiende inom {Hud.Data.Combat.Storm.Reach} rutor.",
        };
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
