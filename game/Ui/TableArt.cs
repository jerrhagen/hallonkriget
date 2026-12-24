using System.Text.Json;
using Godot;

namespace Hallonkriget.Game.Ui;

/// <summary>Måtten på kartbordet (art/ui/kartbord.py), i enheter, och träpjäserna (art/berattelse/pjaser.py).</summary>
public static class TableArt
{
    public static readonly Vector2 Board, Map, Needle, Foot;
    public static readonly Rect2 Paper;

    static TableArt()
    {
        using var doc = JsonDocument.Parse(FileAccess.GetFileAsString("res://art/ui/kartbord.json"));
        var root = doc.RootElement;
        Vector2 Pair(string name) => new(root.GetProperty(name)[0].GetSingle(), root.GetProperty(name)[1].GetSingle());
        (Board, Map, Needle, Foot) = (Pair("bord"), Pair("karta"), Pair("nal"), Pair("fot"));
        var p = root.GetProperty("papper");
        Paper = new Rect2(p[0].GetSingle(), p[1].GetSingle(), p[2].GetSingle(), p[3].GetSingle());
    }

    public static Texture2D Load(string name) => GD.Load<Texture2D>(Icons.Symbol(name));

    /// <summary>En av träpjäserna, med namnet den har i kampanj.json.</summary>
    public static Texture2D Piece(string name) => name switch
    {
        "algot" => Load("kartbord_torpet"),
        "holger" => Load("kartbord_storgarden"),
        _ => GD.Load<Texture2D>($"res://art/berattelse/pjas_{name}.png"),
    };
}
