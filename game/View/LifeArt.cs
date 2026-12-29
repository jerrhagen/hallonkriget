using System.Collections.Generic;
using System.Text.Json;
using Godot;

namespace Hallonkriget.Game.View;

/// <summary>
/// Bilderna i art/liv/bilder.py: stegen och ställningen, luckorna och lakanet, högarna efter en rivning, och
/// fjärilarna och fåglarna. Samma format som effekternas atlas.
/// </summary>
public static class LifeArt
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

    /// <summary>Arkets mått.</summary>
    public static Vector2 Sheet { get; private set; }

    private static void Load()
    {
        if (_texture is not null) return;
        _texture = Pictures.Get("res://art/liv/liv@2x.png");
        Sheet = _texture.GetSize();
        using var doc = JsonDocument.Parse(FileAccess.GetFileAsString("res://art/liv/liv.json"));
        foreach (var e in doc.RootElement.EnumerateObject())
        {
            var v = e.Value;
            var size = new Vector2(v[2].GetSingle(), v[3].GetSingle());
            float scale = v[6].GetSingle() / 2;
            Sprites[e.Name] = new EffectSprite(new Rect2(v[0].GetSingle(), v[1].GetSingle(), size), new Rect2(-new Vector2(v[4].GetSingle(), v[5].GetSingle()) * scale, size * scale));
        }
    }

    public static EffectSprite Get(string name)
    {
        Load();
        return Sprites[name];
    }

    /// <summary>En av varianterna name_0, name_1 ...</summary>
    public static EffectSprite Pick(string name, int i)
    {
        if (!Groups.TryGetValue(name, out var group))
        {
            Load();
            var list = new List<EffectSprite>();
            while (Sprites.TryGetValue($"{name}_{list.Count}", out var s)) list.Add(s);
            Groups[name] = group = list.ToArray();
        }
        return group[Mathf.PosMod(i, group.Length)];
    }

    private static DollSheet? _held;

    /// <summary>En av bilderna att hålla i handen, ritad i dockans mått med greppet i origo. Null när den inte finns.</summary>
    public static DollPart? Held(string name)
    {
        Load();
        if (!Sprites.TryGetValue(name, out var s)) return null;
        if (_held is null) (_held = new DollSheet("res://art/liv/liv@2x.png")).Load();
        if (!Hands.TryGetValue(name, out var part)) Hands[name] = part = new DollPart(_held, s.Region, s.Target);
        return part;
    }

    private static readonly Dictionary<string, DollPart> Hands = new();

    public static void Draw(CanvasItem on, EffectSprite s, Color color) => on.DrawTextureRectRegion(Texture, s.Target, s.Region, color);

    /// <summary>Bilden som en egen nod, med origo i fästet.</summary>
    public static Sprite2D Node(EffectSprite s) => new()
    {
        Texture = Texture, RegionEnabled = true, RegionRect = s.Region, Centered = false, Scale = Vector2.One * (s.Target.Size.X / s.Region.Size.X), Offset = s.Target.Position / (s.Target.Size.X / s.Region.Size.X),
        TextureFilter = CanvasItem.TextureFilterEnum.LinearWithMipmaps,
    };
}
