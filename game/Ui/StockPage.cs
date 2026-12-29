using System.Collections.Generic;
using System.Linq;
using Godot;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Campaign;
using Hallonkriget.Sim.Commands;

namespace Hallonkriget.Game.Ui;

/// <summary>
/// Förrådsfliken: allt som ligger i stugan och bodarna. Två klick spärrar varan i alla hus som använder
/// den, så att den blir kvar i förrådet: det första frågar, för den som trodde att byggfliken var öppen kunde annars stoppa
/// hela gården utan att märka det. Ett klick släpper den. Byggplatser får den ändå. Spärren per hus finns när man valt huset.
/// Överst ligger knappen till bladet om husen som har stått still (IdleSheet), och bredvid den
/// knappen till översikten över hela gården (FarmPage).
/// </summary>
public partial class StockPage : Page
{
    /// <summary>Varan som spärras vid nästa klick på den, eller -1.</summary>
    private int _asked = -1;

    private const int Columns = 5;
    private static readonly int SmallColumns = Phone.IsOn ? 6 : 8;
    private static float CellHeight => Phone.Tall(33);

    /// <summary>Bladet med husen som har stått still, som ligger här i stället för varorna när det är framme.</summary>
    private readonly IdleSheet _idle;

    public StockPage(Hud hud) : base(hud) => _idle = new IdleSheet(hud);

    /// <summary>Lägger undan bladet om husen som står still. Svarar false när det inte var framme.</summary>
    public bool CloseSheet()
    {
        if (!_idle.IsOpen) return false;
        _idle.IsOpen = false;
        Hud.RefreshSoon();
        return true;
    }

    /// <summary>Sidan byggs om när en ny vara kommer till gården: då får den en stor ruta i sin grupp.</summary>
    protected override string Shape() => _idle.IsOpen ? "still" : Hud.Faction + "/" + string.Join(",", Around().Concat(Blocked()));

    /// <summary>Det som finns eller görs här, och det som rådgivaren just nu ber om en spärr på: det måste gå att klicka på innan det finns.</summary>
    private IEnumerable<int> Around() => Enumerable.Range(0, Hud.Data.Goods.Count).Where(g => Hud.IsAround(g) || Hud.IsAdvised(ConditionKind.Blocked, g));
    private IEnumerable<int> Blocked() => Enumerable.Range(0, Hud.Data.Goods.Count).Where(IsBlocked);

    protected override void Build()
    {
        if (_idle.IsOpen)
        {
            AddThemeConstantOverride("separation", 4);
            Live(_idle.Build(this, () => CloseSheet()));
            return;
        }
        AddThemeConstantOverride("separation", 2);
        var (still, count) = _idle.Opener();
        var whole = new Button { FocusMode = FocusModeEnum.None, CustomMinimumSize = still.CustomMinimumSize };
        var name = Style.Text("Hela gården", Style.SmallSize).Aligned(HorizontalAlignment.Center);
        whole.Containing(name, 10);
        (name.OffsetLeft, name.OffsetRight) = (4, -4);
        whole.CustomMinimumSize += new Vector2(92, 0);
        whole.OnPress(Hud.OpenFarm);
        AddChild(Row(3).With(still.Fill(), whole));
        Live(count);
        // En spärrad vara ska gå att hitta även när den inte finns.
        var shown = Around().Concat(Blocked()).ToHashSet();
        var rest = new List<int>();
        for (int i = 0; i < Catalog.GoodGroups.Length; i++)
        {
            var goods = Catalog.GoodGroups[i].Select(Hud.Data.GoodIndex).Where(Hud.IsUseful).ToList();
            rest.AddRange(goods.Where(g => !shown.Contains(g)));
            goods.RemoveAll(g => !shown.Contains(g));
            if (goods.Count == 0) continue;
            var grid = Grid(Columns);
            grid.AddThemeConstantOverride("h_separation", 0);
            grid.AddThemeConstantOverride("v_separation", 0);
            foreach (int good in goods) grid.AddChild(Cell(good));
            this.With(new SectionTitle(Catalog.GoodGroupNames[i]), grid);
        }
        if (rest.Count == 0) return;
        // Det som ingen på gården gör eller har än: små bilder utan tal.
        AddChild(new SectionTitle("Inte på gården än"));
        var small = Grid(SmallColumns);
        foreach (int good in rest)
        {
            var icon = new IconView(Icons.Good(Hud.Data, good), Hud.InnerWidth / SmallColumns - 3) { Alpha = 0.55f, MouseFilter = MouseFilterEnum.Stop };
            Hud.Card.Explain(icon, c => About(c, good));
            small.AddChild(icon);
        }
        AddChild(small);
    }

    private void About(Card c, int good)
    {
        c.Title(Hud.Data.Goods[good].Name).About(BookTopic.Of(Hud.Data.Goods[good]));
        c.Line(Names("Görs i", Hud.Data.Buildings.Where(d => Hud.InPlay(d) &&
            d.Recipes.Any(r => Catalog.AllowedFor(r, Hud.Faction) && r.Out.Any(a => a.Good == good)))));
        c.Line(Names("Används i", Hud.Data.Buildings.Where(d => Hud.InPlay(d) && Catalog.UsesGood(Hud.Data, d, good, Hud.Faction))));
    }

    private GoodCell Cell(int good)
    {
        var cell = new GoodCell(Icons.Good(Hud.Data, good), pressable: true) { FontSize = Style.SmallSize, CustomMinimumSize = new Vector2(Hud.InnerWidth / Columns, CellHeight) };
        void Toggle()
        {
            bool block = !IsBlocked(good);
            foreach (var b in Users(good)) Hud.Submit(CommandType.BlockGood, b.Id, good, block ? 1 : 0);
            string name = Hud.Data.Goods[good].Name;
            Hud.Notify(block ? $"{name}: spärrad. Inget hus hämtar varan förrän du {Tablet.Point("klickar på den igen", "släpper den")}." : $"{name}: inte spärrad längre.");
        }
        cell.OnPress(() =>
        {
            // Med ett finger är det lätt att träffa fel vara. Spärren är då en knapp i rutan.
            if (Tablet.Fingers && Hud.Card.Hold(cell)) return;
            if (!Users(good).Any()) return;
            if (!IsBlocked(good) && _asked != good)
            {
                _asked = good;
                Hud.RefreshSoon();
                return;
            }
            _asked = -1;
            Toggle();
        });
        cell.MouseExited += () => _asked = -1;
        Live(() =>
        {
            cell.Set(Hud.InStorage(good), IsBlocked(good));
            cell.Circled = !IsBlocked(good) && (_asked == good || Hud.IsAdvised(ConditionKind.Blocked, good));
        });
        Hud.Card.Explain(cell, c =>
        {
            About(c, good);
            if (c.IsHeld)
            {
                if (IsBlocked(good)) c.Line("Spärrad: inget hus hämtar den.", Style.Red);
                if (Users(good).Any()) c.Do(IsBlocked(good) ? "Släpp" : "Spärra", Toggle);
            }
            else if (IsBlocked(good)) c.Line("Spärrad: inget hus hämtar den. Klicka för att släppa.", Style.Red);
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
