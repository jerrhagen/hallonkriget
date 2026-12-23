using System.Collections.Generic;
using System.Linq;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Campaign;
using Hallonkriget.Sim.Commands;

namespace Hallonkriget.Game.Ui;

/// <summary>
/// Förrådsfliken: allt som ligger i stugan och bodarna. Två klick spärrar varan i alla hus som använder
/// den, så att den blir kvar i förrådet: det första frågar, för den som trodde att byggfliken var öppen kunde annars stoppa
/// hela gården utan att märka det. Ett klick släpper den. Byggplatser får den ändå. Spärren per hus finns när man valt huset.
/// </summary>
public partial class StockPage : Page
{
    /// <summary>Varan som spärras vid nästa klick på den, eller -1.</summary>
    private int _asked = -1;

    public StockPage(Hud hud) : base(hud)
    {
    }

    protected override string Shape() => Hud.Faction.ToString();

    protected override void Build()
    {
        AddThemeConstantOverride("separation", 6);
        for (int i = 0; i < Catalog.GoodGroups.Length; i++)
        {
            var grid = Grid(4);
            grid.AddThemeConstantOverride("v_separation", 0);
            foreach (var id in Catalog.GoodGroups[i])
            {
                int good = Hud.Data.GoodIndex(id);
                if (Hud.IsUseful(good)) grid.AddChild(Cell(good));
            }
            if (grid.GetChildCount() == 0)
            {
                grid.QueueFree();
                continue;
            }
            if (GetChildCount() > 0) AddChild(Style.Divider());
            AddChild(grid);
        }
    }

    private GoodCell Cell(int good)
    {
        var cell = new GoodCell(Icons.Good(Hud.Data, good), pressable: true);
        cell.OnPress(() =>
        {
            bool block = !IsBlocked(good);
            if (!Users(good).Any()) return;
            if (block && _asked != good)
            {
                _asked = good;
                Hud.RefreshSoon();
                return;
            }
            _asked = -1;
            foreach (var b in Users(good)) Hud.Submit(CommandType.BlockGood, b.Id, good, block ? 1 : 0);
            string name = Hud.Data.Goods[good].Name;
            Hud.Notify(block ? $"{name}: spärrad. Inget hus hämtar varan förrän du klickar på den igen." : $"{name}: inte spärrad längre.");
        });
        cell.MouseExited += () => _asked = -1;
        Live(() =>
        {
            cell.Set(Hud.InStorage(good), IsBlocked(good));
            cell.Circled = !IsBlocked(good) && (_asked == good || Hud.IsAdvised(ConditionKind.Blocked, good));
        });
        Hud.Card.Explain(cell, c =>
        {
            c.Title(Hud.Data.Goods[good].Name).About(BookTopic.Of(Hud.Data.Goods[good]));
            c.Line(Names("Görs i", Hud.Data.Buildings.Where(d => Hud.InPlay(d) &&
                d.Recipes.Any(r => Catalog.AllowedFor(r, Hud.Faction) && r.Out.Any(a => a.Good == good)))));
            c.Line(Names("Används i", Hud.Data.Buildings.Where(d => Hud.InPlay(d) && Catalog.UsesGood(Hud.Data, d, good, Hud.Faction))));
            if (IsBlocked(good)) c.Line("Spärrad: inget hus hämtar den. Klicka för att släppa.", Style.Red);
            else if (_asked == good) c.Line("Spärra? Klicka en gång till, så hämtar inget hus den.", Style.Red);
            else if (Users(good).Any()) c.Line("Klicka två gånger för att spärra: då hämtar inget hus den.");
        });
        return cell;
    }

    private static string Names(string label, IEnumerable<Sim.Data.BuildingDef> defs)
    {
        var names = defs.Select(d => d.Name).ToList();
        return names.Count == 0 ? "" : $"{label} {string.Join(", ", names)}.";
    }

    /// <summary>Husen som använder varan. Där den är spärrad från början (veden i logen) rörs den inte.</summary>
    private IEnumerable<Building> Users(int good) =>
        Hud.MyBuildings.Where(b => !b.Def.Blocked.Contains(good) && Catalog.UsesGood(Hud.Data, b.Def, good, Hud.Faction));

    private bool IsBlocked(int good)
    {
        var users = Users(good).ToList();
        return users.Count > 0 && users.All(b => Hud.Waiting.IsBlocked(b, good));
    }
}
