using System.Collections.Generic;
using System.Text.Json;
using Godot;

namespace Hallonkriget.Game.View;

/// <summary>
/// Bilderna i art/gomt/bilder.py, och mejeribilen från alla håll i art/gomt/mejeribil.py. Samma format som effekternas atlas.
/// Figurerna i art/gomt/figurer.py är klippdockor.
/// </summary>
public static class SecretArt
{
    /// <summary>Arken i game/art/gomt, i den ordning de letas igenom. Bilens läses först när en karta har en landsväg att köra på.</summary>
    private static readonly string[] Sheets = { "gomt", "mejeribil" };

    private static readonly Dictionary<string, (Texture2D Texture, EffectSprite Sprite)> Sprites = new();
    private static int _read;

    private static (Texture2D Texture, EffectSprite Sprite) Find(string name)
    {
        while (!Sprites.ContainsKey(name) && _read < Sheets.Length)
        {
            string file = $"res://art/gomt/{Sheets[_read++]}";
            var texture = Pictures.Get(file + "@2x.png");
            using var doc = JsonDocument.Parse(FileAccess.GetFileAsString(file + ".json"));
            foreach (var e in doc.RootElement.EnumerateObject())
            {
                var v = e.Value;
                var size = new Vector2(v[2].GetSingle(), v[3].GetSingle());
                float scale = v[6].GetSingle() / 2;
                Sprites[e.Name] = (texture, new EffectSprite(new Rect2(v[0].GetSingle(), v[1].GetSingle(), size), new Rect2(-new Vector2(v[4].GetSingle(), v[5].GetSingle()) * scale, size * scale)));
            }
        }
        return Sprites[name];
    }

    public static EffectSprite Get(string name) => Find(name).Sprite;

    public static void Draw(CanvasItem on, string name, Color? tone = null)
    {
        var (texture, s) = Find(name);
        on.DrawTextureRectRegion(texture, s.Target, s.Region, tone ?? Colors.White);
    }

    /// <summary>Bara det som är ovanför linjen y = 0, för det som sticker upp ur vattnet. depth är hur långt ner det har sjunkit.</summary>
    public static void DrawAboveWater(CanvasItem on, string name, float depth)
    {
        var (texture, s) = Find(name);
        float shown = Mathf.Min(s.Target.Size.Y, -s.Target.Position.Y - depth);
        if (shown <= 0.5f) return;
        float part = shown / s.Target.Size.Y;
        on.DrawTextureRectRegion(texture, new Rect2(s.Target.Position + new Vector2(0, depth), new Vector2(s.Target.Size.X, shown)), new Rect2(s.Region.Position, new Vector2(s.Region.Size.X, s.Region.Size.Y * part)));
    }

    /// <summary>
    /// Ett tyg som vågar sig bort från fästet, i lodräta remsor. home är vilken kant som sitter fast: 0 den vänstra, 1 den högra.
    /// </summary>
    public static void DrawCloth(CanvasItem on, string name, Transform2D at, float time, float strength, int home, int strips = 22)
    {
        var (texture, s) = Find(name);
        var sheet = texture.GetSize();
        // Punkten t (0 till 1) längs tyget: hur mycket den har lyfts av vinden, och ljuset i vecket.
        (float Lift, Color Tone) At(float t)
        {
            float free = home == 0 ? t : 1 - t, phase = time * 6 - free * 7.5f, light = 0.90f + 0.10f * Mathf.Cos(phase);
            return (Mathf.Sin(phase) * strength * free, new Color(light, light, light));
        }
        // Ett nät med två rader punkter, ritat på en gång: remsor för sig får synliga trappsteg i sömmarna.
        int n = strips + 1;
        var (points, uvs, colors, indices) = (new Vector2[2 * n], new Vector2[2 * n], new Color[2 * n], new int[6 * strips]);
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)strips;
            var (lift, tone) = At(t);
            for (int y = 0; y < 2; y++)
            {
                points[y * n + i] = at * (s.Target.Position + new Vector2(t * s.Target.Size.X, y * s.Target.Size.Y + lift));
                uvs[y * n + i] = (s.Region.Position + new Vector2(t, y) * s.Region.Size) / sheet;
                colors[y * n + i] = tone;
            }
            if (i == strips) break;
            int k = 6 * i;
            (indices[k], indices[k + 1], indices[k + 2], indices[k + 3], indices[k + 4], indices[k + 5]) = (i, i + 1, n + i + 1, i, n + i + 1, n + i);
        }
        on.DrawSetTransformMatrix(Transform2D.Identity);
        RenderingServer.CanvasItemAddTriangleArray(on.GetCanvasItem(), indices, points, colors, uvs, null, null, texture.GetRid());
    }

    /// <summary>Bilden som en egen nod, med origo i fästet.</summary>
    public static Sprite2D Node(string name)
    {
        var (texture, s) = Find(name);
        float scale = s.Target.Size.X / s.Region.Size.X;
        return new Sprite2D
        {
            Texture = texture, RegionEnabled = true, RegionRect = s.Region, Centered = false, Scale = Vector2.One * scale, Offset = s.Target.Position / scale, TextureFilter = CanvasItem.TextureFilterEnum.LinearWithMipmaps,
        };
    }
}
