using System.Collections.Generic;
using System.Text.Json;
using Godot;

namespace Hallonkriget.Game.View;

/// <summary>En bild i effekternas atlas: var den ligger och var den ritas kring sitt fäste, i världspixlar. Sheet är ett eget ark (röken).</summary>
public sealed record EffectSprite(Rect2 Region, Rect2 Target, Texture2D? Sheet = null);

/// <summary>Stridens effekter (art/effekter/effekter.py). Allt ligger i en atlas, så att ett lager ritas i ett svep.</summary>
public static class EffectArt
{
    private static readonly Dictionary<string, EffectSprite> Sprites = new();
    private static readonly Dictionary<string, EffectSprite[]> Groups = new();
    private static Texture2D? _texture;

    public static Texture2D Texture
    {
        get
        {
            Load();
            return _texture!;
        }
    }

    private static void Load()
    {
        if (_texture is not null) return;
        _texture = Pictures.Get("res://art/effekter/effekter@2x.png");
        using var doc = JsonDocument.Parse(FileAccess.GetFileAsString("res://art/effekter/effekter.json"));
        foreach (var e in doc.RootElement.EnumerateObject())
        {
            var v = e.Value;
            var size = new Vector2(v[2].GetSingle(), v[3].GetSingle());
            // Atlasen är ritad i 2×.
            float scale = v[6].GetSingle() / 2;
            Sprites[e.Name] = new EffectSprite(new Rect2(v[0].GetSingle(), v[1].GetSingle(), size), new Rect2(-new Vector2(v[4].GetSingle(), v[5].GetSingle()) * scale, size * scale));
        }
    }

    public static EffectSprite Get(string name)
    {
        Load();
        return Sprites[name];
    }

    /// <summary>Varianterna name_0, name_1 ...</summary>
    public static EffectSprite[] All(string name)
    {
        if (Groups.TryGetValue(name, out var group)) return group;
        Load();
        var list = new List<EffectSprite>();
        while (Sprites.TryGetValue($"{name}_{list.Count}", out var s)) list.Add(s);
        if (list.Count == 0) list.Add(Sprites[name]);
        return Groups[name] = list.ToArray();
    }

    public static EffectSprite Pick(string name, float t)
    {
        var all = All(name);
        return all[Mathf.Clamp((int)(t * all.Length), 0, all.Length - 1)];
    }

    public static void Draw(CanvasItem on, EffectSprite s, Color color) => on.DrawTextureRectRegion(s.Sheet ?? Texture, s.Target, s.Region, color);
}
