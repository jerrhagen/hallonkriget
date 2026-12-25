using System.Collections.Generic;
using System.Text.Json;
using Godot;

namespace Hallonkriget.Game.View;

/// <summary>Bilderna i art/liv/ogonblick.py: nattfjärilarna, fisken och dropparna. Samma format som effekternas atlas.</summary>
public static class MomentArt
{
    private static readonly Dictionary<string, EffectSprite> Sprites = new();
    private static Texture2D? _texture;

    /// <summary>Ritar bilden name_i med fästet i origo.</summary>
    public static void Draw(CanvasItem on, string name, int i, Color tone)
    {
        if (_texture is null)
        {
            _texture = Pictures.Get("res://art/liv/ogonblick@2x.png");
            using var doc = JsonDocument.Parse(FileAccess.GetFileAsString("res://art/liv/ogonblick.json"));
            foreach (var e in doc.RootElement.EnumerateObject())
            {
                var v = e.Value;
                var size = new Vector2(v[2].GetSingle(), v[3].GetSingle());
                float scale = v[6].GetSingle() / 2;
                Sprites[e.Name] = new EffectSprite(new Rect2(v[0].GetSingle(), v[1].GetSingle(), size), new Rect2(-new Vector2(v[4].GetSingle(), v[5].GetSingle()) * scale, size * scale));
            }
        }
        var s = Sprites[$"{name}_{i}"];
        on.DrawTextureRectRegion(_texture, s.Target, s.Region, tone);
    }
}
