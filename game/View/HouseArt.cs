using System;
using System.Collections.Generic;
using System.Text.Json;
using Godot;

namespace Hallonkriget.Game.View;

/// <summary>
/// Ett hus bilder och mått. Bilden är 2× (256 px per ruta), dess underkant är fotavtryckets underkant.
/// Måtten kommer ur art/husmatt.py och är i världspixlar från fotavtryckets nedre vänstra hörn, med y
/// uppåt som minus, så att de går att använda rakt av som lägen i BuildingView.
/// </summary>
public sealed record HouseArt(Texture2D Done, Texture2D? Frame, float Foot, Vector2[] Smoke, Rect2[] Walls, Rect2? Pen)
{
    private static readonly Dictionary<string, HouseArt?> Cache = new();
    private static JsonDocument? _measures;

    /// <summary>Var framväggens fot brukar stå, när huset saknar mått: se art/STIL.md.</summary>
    public static float UsualFoot(int tiles) => tiles switch { 1 => 42, 2 => 60, _ => 90 };

    /// <summary>Husets bild i lägrets färger, eller null när den inte är ritad än.</summary>
    public static HouseArt? Find(string id, string faction, int tiles)
    {
        string name = $"{id}_{faction}";
        if (Cache.TryGetValue(name, out var known)) return known;
        return Cache[name] = Load(name, tiles);
    }

    public static Texture2D? Site(int tiles) => Texture($"byggplats_{tiles}x{tiles}");

    private static Texture2D? Texture(string name)
    {
        string path = $"res://art/buildings/{name}.png";
        return ResourceLoader.Exists(path) ? GD.Load<Texture2D>(path) : null;
    }

    private static HouseArt? Load(string name, int tiles)
    {
        if (Texture(name) is not { } done) return null;
        var frame = Texture(name + "_stomme");
        float foot = UsualFoot(tiles);
        var smoke = Array.Empty<Vector2>();
        var walls = Array.Empty<Rect2>();
        Rect2? pen = null;
        _measures ??= JsonDocument.Parse(FileAccess.FileExists("res://art/buildings/husmatt.json")
            ? FileAccess.GetFileAsString("res://art/buildings/husmatt.json") : "{}");
        if (_measures.RootElement.TryGetProperty(name, out var m))
        {
            if (m.TryGetProperty("fot", out var f)) foot = f.GetSingle();
            if (m.TryGetProperty("rok", out var r)) smoke = Read(r, e => new Vector2(e[0].GetSingle(), -e[1].GetSingle()));
            if (m.TryGetProperty("hus", out var h)) walls = Read(h, Area);
            if (m.TryGetProperty("hage", out var p)) pen = Area(p);
        }
        return new HouseArt(done, frame, foot, smoke, walls, pen);
    }

    private static T[] Read<T>(JsonElement list, Func<JsonElement, T> read)
    {
        var result = new T[list.GetArrayLength()];
        for (int i = 0; i < result.Length; i++) result[i] = read(list[i]);
        return result;
    }

    /// <summary>[x0, y0, x1, y1] med y uppåt blir en rektangel med y nedåt.</summary>
    private static Rect2 Area(JsonElement e) =>
        new(e[0].GetSingle(), -e[3].GetSingle(), e[2].GetSingle() - e[0].GetSingle(), e[3].GetSingle() - e[1].GetSingle());
}
