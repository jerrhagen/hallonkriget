using System.Collections.Generic;
using System.Linq;
using Godot;
using Hallonkriget.Sim.Campaign;
using Hallonkriget.Sim.Data;

namespace Hallonkriget.Game.Ui;

/// <summary>
/// Byggfliken: verktygen överst och sedan husen i grupper med en liten rubrik (Catalog.BuildingGroups). Ett hus som det finns
/// material till har sin fulla färg, de andra är bleka men går att ställa ut ändå. Det som inte går att bygga är avstängt.
/// Namnet och priset står på en lapp vid musen och resten i rutan bredvid panelen.
/// </summary>
public partial class BuildPage : Page
{
    private const int Columns = 5;
    private const float Cell = 48, IconSize = 38;

    /// <summary>Knapparna är lägre än de är breda, så att rubrikerna får plats utan att fliken blir högre.</summary>
    private const float CellHeight = 43;

    public BuildPage(Hud hud) : base(hud)
    {
    }

    protected override string Shape() => Hud.Faction.ToString();

    protected override void Build()
    {
        AddThemeConstantOverride("separation", 2);

        var tools = Grid(Columns);
        var path = Tool(Icons.Symbol("stig"));
        path.OnPress(() => Hud.Tools.Toggle(MapTools.Tool.Path));
        Live(() =>
        {
            path.SetChosen(Hud.Tools.Current == MapTools.Tool.Path);
            path.Circled = Hud.IsPathAdvised;
        });
        Hud.Card.Explain(path, c => c.Title("Stig (Q)").Line("Alla går dubbelt så fort på en stig. Dra med musen, från pilen vid husets dörr till en stig som redan finns."));
        tools.AddChild(path);
        if (Hud.Data.Gravel is { } rules && Hud.State.IsGravelUnlocked(Hud.Me))
        {
            var gravel = Tool(Icons.Symbol("grusvag"));
            gravel.OnPress(() => Hud.Tools.Toggle(MapTools.Tool.Gravel));
            Live(() =>
            {
                gravel.SetChosen(Hud.Tools.Current == MapTools.Tool.Gravel);
                gravel.Circled = Hud.IsGravelAdvised;
            });
            Hud.Card.Explain(gravel, c => c.Title("Grusväg (G)").Cost(new[] { rules.Stone })
                .Line("Per ruta. Dra över en stig som finns. Alla går en tredjedel fortare än på stig, och tre kan mötas i stället för två. Inget hus får stå på den."));
            tools.AddChild(gravel);
        }
        foreach (var id in Catalog.Walls.Where(id => Hud.State.IsUnlocked(Hud.Me, Hud.Data.Building(id)))) tools.AddChild(House(Hud.Data.Building(id), Icons.Symbol(id)));
        var demolish = Tool(Icons.Symbol("riv"));
        demolish.OnPress(() => Hud.Tools.Toggle(MapTools.Tool.Demolish));
        Live(() => demolish.SetChosen(Hud.Tools.Current == MapTools.Tool.Demolish));
        Hud.Card.Explain(demolish, c => c.Title("Riv").Line("Stigar, gärdsgårdar och staket: dra över dem. Ett hus: klicka på det. Materialet kommer inte tillbaka."));
        tools.AddChild(demolish);
        AddChild(tools);

        // Ett uppdrag i kampanjen låser upp husen efter hand. De som är låsta syns inte.
        var groups = Catalog.BuildingGroups.Select(g => (g.Name, Houses: Catalog.Buildable(Hud.Data, g.Houses, Hud.Faction).Where(def => Hud.State.IsUnlocked(Hud.Me, def)).ToList()))
            .Where(g => g.Houses.Count > 0).ToList();
        for (int i = 0; i < groups.Count; i++)
        {
            // De två sista är små och får plats bredvid varandra.
            if (i > 0 && i + 1 == groups.Count - 1 && groups[i].Houses.Count + groups[i + 1].Houses.Count <= Columns)
            {
                float width = groups[i].Houses.Count * (Cell + 3) + (Columns - groups[i].Houses.Count - groups[i + 1].Houses.Count) * (Cell + 3);
                AddChild(Row(0).With(Group(groups[i].Name, groups[i].Houses, width - 3, i == 0), new Control { CustomMinimumSize = new Vector2(3, 0) }, Group(groups[i + 1].Name, groups[i + 1].Houses, 0, false)));
                i++;
            }
            else AddChild(Group(groups[i].Name, groups[i].Houses, 0, i == 0));
        }
        if (Hud.Mission is not null && Catalog.BuildingGroups.Any(g => Catalog.Buildable(Hud.Data, g.Houses, Hud.Faction).Any(def => !Hud.State.IsUnlocked(Hud.Me, def))))
            AddChild(Style.Wrapped(Style.Small("Resten av husen kommer i senare uppdrag."), Hud.InnerWidth - 8));
    }

    /// <summary>En rubrik och husen under den. Den första har också det som finns att bygga av.</summary>
    private Control Group(string name, List<BuildingDef> houses, float width, bool first)
    {
        var title = Style.Text(name, Style.SmallSize, Style.Faded, Style.Head);
        // Raden är lite lägre än texten vill, för bokstäverna har luft över sig.
        title.CustomMinimumSize = new Vector2(0, 18);
        var line = Row(8);
        line.CustomMinimumSize = new Vector2(0, 18);
        line.With(title, new Rule { SizeFlagsHorizontal = SizeFlags.ExpandFill });
        if (first) line.AddChild(Material());
        var row = Grid(Columns);
        foreach (var def in houses) row.AddChild(House(def, Icons.House(def, Hud.Faction)));
        var group = new VBoxContainer { CustomMinimumSize = new Vector2(width, 0) };
        if (width == 0) group.Fill();
        group.AddThemeConstantOverride("separation", 0);
        return group.With(line, row);
    }

    /// <summary>Bräderna och stenen som inte är lovade till något bygge.</summary>
    private Control Material()
    {
        var row = Row(8);
        row.MouseFilter = MouseFilterEnum.Stop;
        foreach (string id in new[] { "brador", "sten" })
        {
            int good = Hud.Data.GoodIndex(id);
            var count = new IconCount(Icons.Good(Hud.Data, good), 20, "0", Style.SmallSize);
            row.AddChild(count);
            Live(() => count.Set(Hud.ToSpare(good).ToString(), Hud.ToSpare(good) == 0 ? Style.Red : Style.Ink));
        }
        Hud.Card.Explain(row, c => c.Title("Att bygga av").Line("Brädor och sten som inte är lovade till något bygge. Bleka hus räcker de inte till, men de går att ställa ut ändå. Då väntar bygget."));
        return row;
    }

    /// <summary>Ett tunt pennstreck efter rubriken.</summary>
    private sealed partial class Rule : Control
    {
        public Rule() => MouseFilter = MouseFilterEnum.Ignore;

        public override void _Draw() => DrawLine(new Vector2(0, Size.Y * 0.62f), new Vector2(Size.X, Size.Y * 0.62f), new Color(Style.Ink, 0.3f), 1.2f, true);
    }

    private IconButton House(BuildingDef def, string? icon)
    {
        // Ett hus utan bild får en ritning tills bilden finns.
        var b = Tool(icon ?? Icons.Symbol("bygg"));
        b.OnPress(() => Hud.Tools.Place(Hud.Tools.Placing == def ? null : def));
        Live(() =>
        {
            b.SetChosen(Hud.Tools.Placing == def);
            b.Circled = Hud.IsAdvised(ConditionKind.Placed, def.Index);
            b.Disabled = Hud.Tools.IsOneTooMany(def) && Hud.Tools.Placing != def;
            b.Dim = Lacks(def) != "";
        });
        Hud.Card.Explain(b, c =>
        {
            c.Title(def.Name).Line(Catalog.Describe(Hud.Data, def, Hud.IsUseful)).Line(Catalog.Needs(def));
            if (def.MorningTrades > 0) c.Recipe(def.Recipes[0]).Line($"Högst {def.MorningTrades} om dagen.");
            if (Hud.Tools.IsOneTooMany(def)) c.Line(def.MaxFor(Hud.Faction) == 1 ? "Det finns redan ett. Fler får man inte ha." : $"Det finns redan {NarratorLines.Word(def.MaxFor(Hud.Faction))}. Fler får man inte ha.", Style.Red);
            else
            {
                if (def.MaxFor(Hud.Faction) is > 0 and var most) c.Line($"{Hud.MyBuildings.Count(x => x.Def == def)} av högst {most}.");
                c.Line(Lacks(def) is { Length: > 0 } lacks ? $"Det fattas {lacks}. Ställs huset ut väntar bygget på det." : "", Style.Red);
            }
        }, def.Name, def.Cost);
        return b;
    }

    /// <summary>"tre brädor och en sten" som fattas för att bygga huset nu, eller en tom rad.</summary>
    private string Lacks(BuildingDef def)
    {
        var lacks = def.Cost.Select(c => (c.Good, Count: c.Count - Hud.ToSpare(c.Good))).Where(c => c.Count > 0)
            .Select(c => $"{(c.Count == 1 ? "en" : NarratorLines.Word(c.Count))} {(c.Count == 1 && Hud.Data.Goods[c.Good].Id == "brador" ? "bräda" : NarratorLines.Small(Hud.Data.Goods[c.Good].Name))}");
        return string.Join(" och ", lacks);
    }

    private static IconButton Tool(string icon) => new(icon, Cell, Style.BigButton) { IconSize = IconSize, CustomMinimumSize = new Vector2(Cell, CellHeight) };
}
