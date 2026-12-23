using System.Text.Json;
using Godot;
using Hallonkriget.Sim.Campaign;

namespace Hallonkriget.Game.Ui;

/// <summary>Måtten på kartbordet och papperen (art/ui/kartbord.py), i enheter.</summary>
public static class TableArt
{
    public static readonly Vector2 Board, Map, Needle, Foot, Sheet;
    public static readonly Rect2 Paper;

    /// <summary>Dagbokens första linje och avståndet mellan dem.</summary>
    public static readonly float FirstLine, LineStep;

    static TableArt()
    {
        using var doc = JsonDocument.Parse(FileAccess.GetFileAsString("res://art/ui/kartbord.json"));
        var root = doc.RootElement;
        Vector2 Pair(string name) => new(root.GetProperty(name)[0].GetSingle(), root.GetProperty(name)[1].GetSingle());
        (Board, Map, Needle, Foot, Sheet) = (Pair("bord"), Pair("karta"), Pair("nal"), Pair("fot"), Pair("ark"));
        var p = root.GetProperty("papper");
        Paper = new Rect2(p[0].GetSingle(), p[1].GetSingle(), p[2].GetSingle(), p[3].GetSingle());
        (FirstLine, LineStep) = (root.GetProperty("forsta_raden").GetSingle(), root.GetProperty("radavstand").GetSingle());
    }

    public static Texture2D Load(string name) => GD.Load<Texture2D>(Icons.Symbol(name));
}

/// <summary>
/// Det som ligger på bordet efter ett uppdrag: en sida ur Sixtens dagbok, ett brev från Algots syster eller ett
/// urklipp ur bygdens tidning. Dagboken skrivs på sina linjer.
/// </summary>
public partial class MissionPaper : Control
{
    /// <summary>Så högt över linjen står bokstäverna.</summary>
    private const float Above = 4;

    private readonly Document _document;

    public MissionPaper(Document document)
    {
        _document = document;
        CustomMinimumSize = TableArt.Sheet;
        MouseFilter = MouseFilterEnum.Ignore;
        TextureFilter = TextureFilterEnum.LinearWithMipmaps;
    }

    public override void _Ready()
    {
        string paper = _document.Kind switch { "dagbok" => "dagbok", "brev" => "brev", _ => "tidning" };
        AddChild(new TextureRect
        {
            Texture = TableArt.Load("papper_" + paper), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, Size = TableArt.Sheet, MouseFilter = MouseFilterEnum.Ignore,
        });
        var (left, right, titleBase) = paper switch { "dagbok" => (56f, 24f, TableArt.FirstLine - TableArt.LineStep), "brev" => (38f, 38f, 52f), _ => (34f, 38f, 63f) };
        // Dagboken och brevet är skrivna för hand, tidningen är tryckt.
        string kind = paper == "tidning" ? Style.Story : Style.Hand;
        int size = paper == "tidning" ? Style.TextSize : Style.HandSize;
        var title = Style.Text(_document.Title, paper == "tidning" ? Style.HeadSize + 2 : Style.HandSize + 2, kind: paper == "tidning" ? Style.Head : Style.Hand);
        AddChild(title);
        var font = title.GetThemeFont("font");
        title.Position = new Vector2(left, titleBase - Above - font.GetAscent(title.GetThemeFontSize("font_size")));

        // Raderna läggs med linjernas avstånd. I brevet och tidningen är de tätare.
        float step = paper == "dagbok" ? TableArt.LineStep : 23, first = paper == "dagbok" ? TableArt.FirstLine : titleBase + 38;
        var body = Style.Text(_document.Text.Replace("\n\n", "\n"), size, kind: kind);
        AddChild(body);
        font = body.GetThemeFont("font");
        body.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        body.VerticalAlignment = VerticalAlignment.Top;
        body.AddThemeConstantOverride("line_spacing", Mathf.RoundToInt(step - font.GetHeight(size)));
        body.Position = new Vector2(left, first - Above - font.GetAscent(size));
        body.Size = new Vector2(TableArt.Sheet.X - left - right, TableArt.Sheet.Y - body.Position.Y - 16);
    }
}
