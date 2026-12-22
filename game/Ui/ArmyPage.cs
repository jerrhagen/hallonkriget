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

/// <summary>Arméfliken: alla grupper, och för den valda gruppen humöret och formationens kommandon.</summary>
public partial class ArmyPage : Page
{
    private const int Columns = 5;
    private const float Cell = 48;

    public ArmyPage(Hud hud) : base(hud)
    {
    }

    private Group? Selected => Hud.SelectedGroup >= 0 ? Hud.State.Groups[Hud.SelectedGroup] : null;

    protected override string Shape() => string.Join(",", Hud.MyGroups.Select(g => g.Id)) + "/" + Hud.SelectedGroup;

    protected override void Build()
    {
        if (Selected is { } group)
        {
            BuildCommands(group);
            AddChild(Style.Divider());
        }

        // Många grupper rullar för sig, så att kommandona står kvar.
        SizeFlagsVertical = SizeFlags.ExpandFill;
        var list = new VBoxContainer().Fill();
        list.AddThemeConstantOverride("separation", 3);
        foreach (var g in Hud.MyGroups) list.AddChild(GroupRow(g));
        if (!Hud.MyGroups.Any()) list.AddChild(Style.Wrapped(Style.Small("Inga soldater. Rekryter får utrustning i logen."), Hud.InnerWidth - 20));
        var scroll = new ScrollContainer { SizeFlagsVertical = SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        scroll.GetVScrollBar().CustomMinimumSize = new Vector2(14, 0);
        scroll.AddChild(list);
        AddChild(scroll);

        AddChild(Style.Divider());
        var trap = IconButton.WithPicture(new TrapIcon(), Cell, Style.BigButton);
        trap.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
        trap.OnPress(() => Hud.Tools.Toggle(MapTools.Tool.Trap));
        Live(() => trap.SetChosen(Hud.Tools.Current == MapTools.Tool.Trap));
        Hud.Card.Explain(trap, c => c.Title("Råttfälla")
            .Line("Läggs ut på en ruta och gillras av en hantlangare. Fienden ser den inte.")
            .Line($"{Hud.State.Traps.Count(t => t.Owner == Hud.Me)} av högst {GameState.MaxTraps}."));
        AddChild(trap);
    }

    private IEnumerable<Person> Members(Group g) => Hud.State.People.Where(p => p.Group == g.Id);

    /// <summary>En grupp i listan: enheten, hur många, humöret och vad den gör.</summary>
    private Control GroupRow(Group g)
    {
        var unit = Hud.Data.Units[g.Unit];
        var b = new Button { CustomMinimumSize = new Vector2(0, 44), FocusMode = FocusModeEnum.None };
        b.OnPress(() => Hud.SelectGroup(Hud.SelectedGroup == g.Id ? -1 : g.Id));
        var row = Row(6);
        row.MouseFilter = MouseFilterEnum.Ignore;
        row.SetAnchorsPreset(LayoutPreset.FullRect);
        row.OffsetLeft = 8;
        row.OffsetRight = -10;
        row.OffsetBottom = -3;
        var count = Style.Text("", 15);
        count.CustomMinimumSize = new Vector2(24, 0);
        var mood = new Meter("gron");
        var order = new IconView(Icons.Symbol("halt"), 26);
        b.AddChild(row.With(Icons.Unit(Hud.Data, unit, Hud.Faction, 36), count, mood, order));
        Hud.Card.Explain(b, c => c.Title(unit.Name).Line(OrderText(g)));
        Live(() =>
        {
            count.Text = g.Members.Count.ToString();
            mood.SetMood(Hud.MoodPercent(Members(g)));
            order.Path = Icons.Symbol(g.Order switch { GroupOrder.Move => "ga", GroupOrder.Idle => "halt", _ => "anfall" });
            b.ToggleMode = Hud.SelectedGroup == g.Id;
            b.SetPressedNoSignal(Hud.SelectedGroup == g.Id);
        });
        return b;
    }

    private static string OrderText(Group g) => g.Order switch
    {
        GroupOrder.Move => "Går dit den blev skickad.",
        GroupOrder.AttackGroup => "Anfaller.",
        GroupOrder.AttackBuilding => "Tar ett hus.",
        _ => "Står still.",
    };

    private void BuildCommands(Group g)
    {
        var unit = Hud.Data.Units[g.Unit];
        var name = Style.Title(unit.Name);
        name.MouseFilter = MouseFilterEnum.Stop;
        name.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
        Hud.Card.Explain(name, c => c.Title(unit.Name).Line(Catalog.Strength(unit)));
        AddChild(name);

        var mood = new Meter("gron");
        Live(() => mood.SetMood(Hud.MoodPercent(Members(g))));
        AddChild(mood);

        var grid = Grid(Columns);
        AddChild(grid);
        IconButton Add(string symbol, string title, string line, Action action)
        {
            var b = new IconButton(Icons.Symbol(symbol), Cell, Style.BigButton) { IconSize = 36 };
            b.OnPress(action);
            Hud.Card.Explain(b, c => c.Title(title).Line(line));
            grid.AddChild(b);
            return b;
        }
        void Order(CommandType type, int a = 0) => Hud.Submit(type, g.Id, a);

        var attack = Add("anfall", "Anfall", "Klicka på en fiende eller ett fiendehus.", () => Hud.Tools.Toggle(MapTools.Tool.Attack));
        var march = Add("ga", "Gå", "Klicka dit gruppen ska gå.", () => Hud.Tools.Toggle(MapTools.Tool.March));
        Add("halt", "Halt", "Stannar där gruppen är.", () => Order(CommandType.HaltGroup));
        Add("vand_vanster", "Vänster om", "", () => Order(CommandType.TurnGroup, (g.Facing + 7) % 8));
        Add("vand_hoger", "Höger om", "", () => Order(CommandType.TurnGroup, (g.Facing + 1) % 8));
        var deeper = Add("fler_rader", "Fler rader", "Smalare och djupare.", () => Order(CommandType.SetFormation, Width(g) - 1));
        var wider = Add("farre_rader", "Färre rader", "Bredare och grundare.", () => Order(CommandType.SetFormation, Width(g) + 1));
        var split = Add("dela", "Dela", "Hälften blir en egen grupp.", () => Order(CommandType.SplitGroup));
        var merge = Add("sla_ihop", "Slå ihop", "Med den närmaste gruppen av samma slag.", () =>
        {
            if (Mergeable(g) is { } other) Order(CommandType.MergeGroups, other.Id);
        });
        Live(() =>
        {
            attack.SetChosen(Hud.Tools.Current == MapTools.Tool.Attack);
            march.SetChosen(Hud.Tools.Current == MapTools.Tool.March);
            deeper.Disabled = Width(g) <= 1;
            wider.Disabled = Width(g) >= g.Members.Count;
            split.Disabled = g.Members.Count < 2;
            merge.Disabled = Mergeable(g) is null;
        });
    }

    /// <summary>Hur många som faktiskt står i bredd: Columns kan vara större än gruppen.</summary>
    private static int Width(Group g) => Math.Min(g.Columns, g.Members.Count);

    private Group? Mergeable(Group g) => Hud.MyGroups
        .Where(o => o.Id != g.Id && o.Unit == g.Unit && g.Members.Count < Hud.Data.Units[g.Unit].GroupMax)
        .MinBy(o => Math.Max(Math.Abs(o.Anchor.X - g.Anchor.X), Math.Abs(o.Anchor.Y - g.Anchor.Y)));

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
