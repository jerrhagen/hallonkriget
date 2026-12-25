using System.Text.Json;
using Godot;
using Hallonkriget.Game.View;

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

    /// <summary>En av bordets bilder, så länge owner visar den.</summary>
    public static Texture2D Load(Node owner, string name) => HousePictures.For(owner, Icons.Symbol(name));

    /// <summary>En av träpjäserna, med namnet den har i kampanj.json.</summary>
    public static Texture2D Piece(string name) => name switch
    {
        "algot" => Pictures.Get(Icons.Symbol("kartbord_torpet")),
        "holger" => Pictures.Get(Icons.Symbol("kartbord_storgarden")),
        _ => Pictures.Get($"res://art/berattelse/pjas_{name}.png"),
    };
}
