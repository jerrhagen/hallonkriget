using System.Linq;
using Godot;
using Hallonkriget.Sim.Campaign;
using Hallonkriget.Sim.Data;

namespace Hallonkriget.Game.Ui;

/// <summary>Byggfliken: verktygen överst och sedan ett slags hus per rad.</summary>
public partial class BuildPage : Page
{
    private const int Columns = 5;
    private const float Cell = 48, IconSize = 40;

    public BuildPage(Hud hud) : base(hud)
    {
    }

    protected override string Shape() => Hud.Faction.ToString();

    protected override void Build()
    {
        AddThemeConstantOverride("separation", 9);

        var tools = Grid(Columns);
        var path = new IconButton(Icons.Symbol("stig"), Cell, Style.BigButton) { IconSize = IconSize };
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
            var gravel = new IconButton(Icons.Symbol("grusvag"), Cell, Style.BigButton) { IconSize = IconSize };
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
        var demolish = new IconButton(Icons.Symbol("riv"), Cell, Style.BigButton) { IconSize = IconSize };
        demolish.OnPress(() => Hud.Tools.Toggle(MapTools.Tool.Demolish));
        Live(() => demolish.SetChosen(Hud.Tools.Current == MapTools.Tool.Demolish));
        Hud.Card.Explain(demolish, c => c.Title("Riv").Line("Stigar, gärdsgårdar och staket: dra över dem. Ett hus: klicka på det. Materialet kommer inte tillbaka."));
        tools.AddChild(demolish);
        AddChild(tools);

        foreach (var ids in Catalog.BuildingRows)
        {
            // Ett uppdrag i kampanjen låser upp husen efter hand. De som är låsta syns inte.
            var houses = Catalog.Buildable(Hud.Data, ids, Hud.Faction).Where(def => Hud.State.IsUnlocked(Hud.Me, def)).ToList();
            if (houses.Count == 0) continue;
            var row = Grid(Columns);
            foreach (var def in houses) row.AddChild(House(def, Icons.House(def, Hud.Faction)));
            AddChild(row);
        }
    }

    private IconButton House(BuildingDef def, string? icon)
    {
        // Ett hus utan bild får en blek ritning tills bilden finns.
        var b = new IconButton(icon ?? Icons.Symbol("bygg"), Cell, Style.BigButton) { IconSize = IconSize, Dim = icon is null };
        b.OnPress(() =>
        {
            if (Input.IsKeyPressed(Key.Shift)) Hud.OpenBook(BookTopic.Of(def));
            else Hud.Tools.Place(Hud.Tools.Placing == def ? null : def);
        });
        Live(() =>
        {
            b.SetChosen(Hud.Tools.Placing == def);
            b.Circled = Hud.IsAdvised(ConditionKind.Placed, def.Index);
        });
        Hud.Card.Explain(b, c =>
        {
            c.Title(def.Name).About(BookTopic.Of(def)).Cost(def.Cost).Line(Catalog.Describe(Hud.Data, def, Hud.IsUseful)).Line(Catalog.Needs(def));
            if (def.MorningTrades > 0) c.Recipe(def.Recipes[0]).Line($"Högst {def.MorningTrades} om dagen.");
            if (def.MaxFor(Hud.Faction) is > 0 and var most)
                c.Line($"{Hud.MyBuildings.Count(x => x.Def == def)} av högst {most}.");
        });
        return b;
    }
}
