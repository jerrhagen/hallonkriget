using System.Linq;
using Hallonkriget.Sim.Data;

namespace Hallonkriget.Game.Ui;

/// <summary>Byggfliken: verktygen överst och sedan ett slags hus per rad.</summary>
public partial class BuildPage : Page
{
    private const int Columns = 5;
    private const float Cell = 48, IconSize = 38;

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
        Live(() => path.SetChosen(Hud.Tools.Current == MapTools.Tool.Path));
        Hud.Card.Explain(path, c => c.Title("Stig (Q)").Line("Alla går dubbelt så fort på en stig. Dra med musen."));
        tools.AddChild(path);
        foreach (var id in Catalog.Walls) tools.AddChild(House(Hud.Data.Building(id), Icons.Symbol(id)));
        tools.AddChild(Missing.Demolish(Hud, Cell, IconSize));
        AddChild(tools);

        foreach (var ids in Catalog.BuildingRows)
        {
            var row = Grid(Columns);
            foreach (var def in Catalog.Buildable(Hud.Data, ids, Hud.Faction)) row.AddChild(House(def, Icons.House(def, Hud.Faction)));
            AddChild(row);
        }
    }

    private IconButton House(BuildingDef def, string? icon)
    {
        var b = new IconButton(icon, Cell, Style.BigButton)
        {
            IconSize = IconSize,
            Placeholder = icon is null ? Purpose(def) : null,
        };
        b.OnPress(() => Hud.Tools.Place(Hud.Tools.Placing == def ? null : def));
        Live(() => b.SetChosen(Hud.Tools.Placing == def));
        Hud.Card.Explain(b, c =>
        {
            c.Title(def.Name).Cost(def.Cost).Line(Catalog.Describe(def)).Line(Catalog.Needs(def));
            if (def.MaxFor(Hud.Faction) is > 0 and var most)
                c.Line($"{Hud.MyBuildings.Count(x => x.Def == def)} av högst {most}.");
        });
        return b;
    }

    /// <summary>Tills huset är ritat: varan det ger, eller en symbol för det som görs där.</summary>
    private string Purpose(BuildingDef def) => def.Id switch
    {
        "boden" => Icons.Symbol("forrad"),
        "lillstugan" => Icons.Symbol("utbilda"),
        "kafferepet" => Icons.Symbol("mata"),
        "hundkojan" => Icons.Symbol("major@2x"),
        "mjolkpallen" => Icons.Good(Hud.Data, def.Recipes[0].In[0].Good),
        "logen" => Icons.Symbol("arme"),
        _ when def.Recipes.Length > 0 => Icons.Good(Hud.Data, def.Recipes[System.Math.Max(0, def.DefaultRecipe)].Out[0].Good),
        _ => Icons.Good(Hud.Data, def.Cost[0].Good),
    };
}
