using System;
using System.Collections.Generic;
using System.Text.Json;
using Godot;

namespace Hallonkriget.Game.View;

/// <summary>En liten bild i ett ark: arket och dess mått, var bilden ligger (i 2×-pixlar) och var foten står i den (i världspixlar).</summary>
public sealed record TerrainSprite(string Name, Texture2D Texture, Vector2 Sheet, Rect2 Region, Vector2 Foot)
{
    /// <summary>Hur mycket överkanten rör sig i vinden när den ligger i markens bitar.</summary>
    public float Bend { get; } = Wind.GroundBend(Name);

    /// <summary>Storleken i världen: 2×-bilden är dubbelt så stor som den ritas.</summary>
    public Vector2 Size => Region.Size / 2;
}

/// <summary>
/// Terrängens ark (art/terrain/terrang.py) och terrang.json som säger var allt ligger. Bilder i flera
/// varianter heter namn_0, namn_1 ... och hämtas med Pick, som väljer efter ett tal.
/// </summary>
public static class TerrainArt
{
    private static readonly Dictionary<string, TerrainSprite> Sprites = new();
    private static readonly Dictionary<string, TerrainSprite[]> Groups = new();

    /// <summary>Läser arken och alla namnen. Efteråt ändras ordlistorna aldrig, så flera trådar får fråga samtidigt.</summary>
    public static void Load()
    {
        if (Sprites.Count > 0) return;
        using var doc = JsonDocument.Parse(FileAccess.GetFileAsBytes("res://art/terrain/terrang.json"));
        foreach (var sheet in doc.RootElement.EnumerateObject())
        {
            var texture = Pictures.Get($"res://art/terrain/{sheet.Name}@2x.png");
            var size = texture.GetSize();
            foreach (var s in sheet.Value.GetProperty("sprites").EnumerateObject())
            {
                var r = s.Value.GetProperty("rect");
                var f = s.Value.GetProperty("foot");
                var region = new Rect2(r[0].GetSingle() * 2, r[1].GetSingle() * 2, r[2].GetSingle() * 2, r[3].GetSingle() * 2);
                Sprites[s.Name] = new TerrainSprite(s.Name, texture, size, region, new Vector2(f[0].GetSingle(), f[1].GetSingle()));
            }
        }
        foreach (string name in Sprites.Keys)
            if (name.EndsWith("_0", StringComparison.Ordinal)) Groups[name[..^2]] = Group(name[..^2]);
    }

    /// <summary>Arket med träden och buskarna. Deras slagskuggor lånar bilderna som schabloner.</summary>
    public static Texture2D Tall => Get("gran_full_0").Texture;

    private static TerrainSprite[] Group(string name)
    {
        var list = new List<TerrainSprite>();
        while (Sprites.TryGetValue($"{name}_{list.Count}", out var s)) list.Add(s);
        return list.ToArray();
    }

    public static TerrainSprite Get(string name)
    {
        Load();
        return Sprites[name];
    }

    /// <summary>En av varianterna name_0, name_1 ... Samma t (0..1) ger alltid samma bild.</summary>
    public static TerrainSprite Pick(string name, float t)
    {
        Load();
        var group = Groups[name];
        return group[Mathf.Clamp((int)(t * group.Length), 0, group.Length - 1)];
    }

    /// <summary>En stående bild med foten i nodens läge på marken, så att den sorteras rätt mot folk och hus. Lyfts av lagret den läggs i (Lay). tone är en egen färgton.</summary>
    public static Sprite2D Stand(TerrainSprite s, Vector2 foot, float scale = 1, Color? tone = null)
    {
        // Alfa två i tonen säger åt skuggaren att det är ett barrträd (vaxt_lov): då kan en blandskog ritas i samma svep.
        if (Wind.IsConifer(s.Name)) tone = (tone ?? Colors.White) with { A = 2 };
        var sprite = tone is { } own ? new TintedSprite { Tone = own } : new Sprite2D();
        sprite.Texture = s.Texture;
        sprite.RegionEnabled = true;
        sprite.RegionRect = s.Region;
        sprite.Centered = false;
        sprite.Offset = -s.Foot * 2;
        sprite.Position = foot;
        sprite.Scale = new Vector2(0.5f, 0.5f) * scale;
        sprite.Material = Wind.PlantMaterial(s.Name);
        return sprite;
    }
}

/// <summary>Tal som bara beror på rutan: samma ruta ser likadan ut varje gång, på alla datorer.</summary>
public struct TileRandom
{
    private uint _s;

    public TileRandom(int x, int y, int salt)
    {
        _s = (uint)(x * 73856093) ^ (uint)(y * 19349663) ^ (uint)(salt * 83492791) ^ 0x9e3779b9;
        for (int i = 0; i < 3; i++) Next();
    }

    public float Next()
    {
        _s ^= _s >> 16;
        _s *= 0x7feb352d;
        _s ^= _s >> 15;
        _s *= 0x846ca68b;
        _s ^= _s >> 16;
        _s += 0x6d2b79f5;
        uint t = _s;
        t = (t ^ (t >> 15)) * (t | 1);
        return ((t ^ (t >> 14)) & 0xffffff) / (float)0x1000000;
    }

    public float Range(float a, float b) => a + (b - a) * Next();
    public bool Chance(float p) => Next() < p;
}
