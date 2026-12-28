using System.Collections.Generic;
using System.Linq;
using Godot;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Campaign;
using Hallonkriget.Sim.Data;

namespace Hallonkriget.Game.Ui;

/// <summary>
/// Byggfliken: verktygen överst och sedan husen i grupper med en liten rubrik (Catalog.BuildingGroups). Ett hus som det finns
/// material till har sin fulla färg, de andra är bleka men går att ställa ut ändå. Det som inte går att bygga är avstängt.
/// Namnet och priset står på en lapp vid musen och resten i rutan bredvid panelen. Med fingrarna kommer rutan när man trycker på huset (Pick).
/// </summary>
public partial class BuildPage : Page
{
    private const int Columns = 5;
    private const float Cell = 48, IconSize = 38;

    /// <summary>Knapparna är lägre än de är breda, så att rubrikerna får plats utan att fliken blir högre.</summary>
    private static float CellHeight => Phone.Tall(43);

    public BuildPage(Hud hud) : base(hud)
    {
    }

    /// <summary>Husen som spelaren får bygga, under sina rubriker.</summary>
    private static List<(string Name, List<BuildingDef> Houses)> Groups(GameData data, GameState state, byte player) =>
        Catalog.BuildingGroups.Select(g => (g.Name, Houses: Catalog.Buildable(data, g.Houses, state.Players[player].Faction).Where(def => state.IsUnlocked(player, def)).ToList()))
            .Where(g => g.Houses.Count > 0).ToList();

    /// <summary>Husens bilder, för den som vill börja läsa dem innan fliken byggs.</summary>
    public static IEnumerable<string> Pictures(GameData data, GameState state, byte player) =>
        Groups(data, state, player).SelectMany(g => g.Houses).Select(def => Icons.House(def, state.Players[player].Faction)).OfType<string>();

    protected override string Shape() => Hud.Faction.ToString();

    protected override void Build()
    {
        AddThemeConstantOverride("separation", 2);

        var tools = Grid(Columns);
        var path = Tool(Icons.Symbol("stig"), "Stig");
        path.OnPress(() => Hud.Tools.Toggle(MapTools.Tool.Path));
        Live(() =>
        {
            path.SetChosen(Hud.Tools.Current == MapTools.Tool.Path);
            path.Circled = Hud.IsPathAdvised;
        });
        Hud.Card.Explain(path, c => c.Title("Stig (Q)").Line($"Alla går dubbelt så fort på en stig. Dra {Tablet.Point("med musen", "med fingret")} mellan pilen vid husets dörr och en stig som redan finns."));
        tools.AddChild(path);
        if (Hud.Data.Gravel is { } rules && Hud.State.IsGravelUnlocked(Hud.Me))
        {
            var gravel = Tool(Icons.Symbol("grusvag"), "Grus");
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
        var demolish = Tool(Icons.Symbol("riv"), "Riv");
        demolish.OnPress(() => Hud.Tools.Toggle(MapTools.Tool.Demolish));
        Live(() => demolish.SetChosen(Hud.Tools.Current == MapTools.Tool.Demolish));
        Hud.Card.Explain(demolish, c => c.Title("Riv").Line("Stigar, gärdsgårdar och staket: dra över dem. Ett hus: klicka på det. Materialet kommer inte tillbaka."));
        tools.AddChild(demolish);
        AddChild(tools);

        // Ett uppdrag i kampanjen låser upp husen efter hand. De som är låsta syns inte.
        var groups = Groups(Hud.Data, Hud.State, Hud.Me);
        Icons.Prepare(this, Pictures(Hud.Data, Hud.State, Hud.Me).ToList(), IconSize);
        for (int i = 0; i < groups.Count; i++)
        {
            // Två små grupper får plats bredvid varandra, när rubrikerna ryms över sina egna hus.
            if (i > 0 && i + 1 < groups.Count && groups[i].Houses.Count + groups[i + 1].Houses.Count <= Columns && HasRoom(groups[i]) && HasRoom(groups[i + 1]))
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

    private static bool HasRoom((string Name, List<BuildingDef> Houses) group) =>
        Style.FontOf(Style.Head).GetStringSize(group.Name, HorizontalAlignment.Left, -1, Style.SmallSize).X <= group.Houses.Count * (Cell + 3) - 6;

    /// <summary>En rubrik och husen under den. Den första har också det som finns att bygga av.</summary>
    private Control Group(string name, List<BuildingDef> houses, float width, bool first)
    {
        var line = new SectionTitle(name);
        if (first) line.AddChild(InStock());
        var row = Grid(Columns);
        foreach (var def in houses) row.AddChild(House(def, Icons.House(def, Hud.Faction)));
        var group = new VBoxContainer { CustomMinimumSize = new Vector2(width, 0) };
        if (width == 0) group.Fill();
        group.AddThemeConstantOverride("separation", 0);
        return group.With(line, row);
    }

    /// <summary>Bräderna och stenen som inte är lovade till något bygge.</summary>
    private Control InStock()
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

    private IconButton House(BuildingDef def, string? icon)
    {
        // Ett hus utan bild får en ritning tills bilden finns.
        var b = Tool(icon ?? Icons.Symbol("bygg"), def.IsWall ? WallName(def) : "");
        b.OnPress(() =>
        {
            if (Input.IsKeyPressed(Key.Shift)) Hud.OpenBook(BookTopic.Of(def));
            else if (Tablet.Fingers && !def.IsWall) Pick(b, def);
            else Hud.Tools.Place(Hud.Tools.Placing == def ? null : def);
        });
        Live(() =>
        {
            b.SetChosen(Hud.Tools.Placing == def);
            b.Circled = Hud.IsAdvised(ConditionKind.Placed, def.Index);
            b.Disabled = Hud.Tools.IsOneTooMany(def) && Hud.Tools.Placing != def;
            b.Dim = Lacks(def) != "";
        });
        Hud.Card.Explain(b, c =>
        {
            c.Title(def.Name).About(BookTopic.Of(def)).Cost(def.Cost, toSpare: true).Line(Catalog.Describe(Hud.Data, def, Hud.IsUseful)).Line(Catalog.Needs(def));
            if (Hud.Eyes.Lookout(def) is > 0 and var far) c.Line($"Med en vedkastare på plats ser den {NarratorLines.Word(far)} rutor, längre än de andra husen.");
            if (def.MorningTrades > 0) c.Recipe(def.Recipes[0]).Line($"Högst {def.MorningTrades} om dagen.");
            if (Hud.Tools.IsOneTooMany(def)) c.Line(def.MaxFor(Hud.Faction) == 1 ? "Det finns redan ett. Fler får man inte ha." : $"Det finns redan {NarratorLines.Word(def.MaxFor(Hud.Faction))}. Fler får man inte ha.", Style.Red);
            else
            {
                if (def.MaxFor(Hud.Faction) is > 0 and var most) c.Line($"{Hud.MyBuildings.Count(x => x.Def == def)} av högst {most}.");
                c.Line(Lacks(def) is { Length: > 0 } lacks ? $"Det fattas {lacks}. Ställs huset ut väntar bygget på det." : "", Style.Red);
            }
        });
        return b;
    }

    /// <summary>
    /// Ett tryck med fingret väljer huset och visar rutan om det, och rutan står kvar medan man bestämmer sig: bilden på knappen säger
    /// inte vad huset är till för. Ett tryck till på samma hus lägger undan båda. Har kartan tagit bort rutan kommer den i stället fram
    /// igen. Verktygen och gärdsgårdarna har namnet på knappen och drar man med direkt, så de gör som förut.
    /// </summary>
    private void Pick(IconButton b, BuildingDef def)
    {
        bool away = Hud.Tools.Placing == def && Hud.Card.IsKeptFor(b);
        // Rutan först: huset ställs bredvid den, och på en telefon ligger lådan kvar för dess skull.
        if (away) Hud.Card.PutAway();
        else Hud.Card.Keep(b, () => Hud.Tools.Placing == def && !Hud.NewsOpen);
        Hud.Tools.Place(away ? null : def);
    }

    private static string WallName(BuildingDef def) => def.Id == "staket" ? "Staket" : "Gärde";

    /// <summary>"tre brädor och en sten" som fattas för att bygga huset nu, eller en tom rad.</summary>
    private string Lacks(BuildingDef def)
    {
        var lacks = def.Cost.Select(c => (c.Good, Count: c.Count - Hud.ToSpare(c.Good))).Where(c => c.Count > 0)
            .Select(c => $"{(c.Count == 1 ? "en" : NarratorLines.Word(c.Count))} {(c.Count == 1 && Hud.Data.Goods[c.Good].Id == "brador" ? "bräda" : NarratorLines.Small(Hud.Data.Goods[c.Good].Name))}");
        return string.Join(" och ", lacks);
    }

    /// <summary>name står bara på en platta, och bara på det som inte är ett hus: där går det inte att peka för att få veta vad det är.</summary>
    private static IconButton Tool(string icon, string name = "")
    {
        bool named = Tablet.IsOn && name != "";
        return new(icon, Cell, Style.BigButton) { IconSize = named ? IconSize - 8 : IconSize, Caption = named ? name : "", DimTo = 0.6f, CustomMinimumSize = new Vector2(Cell, named ? 50 : CellHeight) };
    }
}
