using System.Collections.Generic;
using System.Text.Json;
using Godot;

namespace Hallonkriget.Game.View;

/// <summary>Bilderna i art/gomt/bilder.py. Samma format som effekternas atlas. Figurerna i art/gomt/figurer.py är klippdockor.</summary>
public static class SecretArt
{
    private static readonly Dictionary<string, EffectSprite> Sprites = new();
    private static Texture2D? _texture;

    private static Texture2D Texture
    {
        get
        {
            if (_texture is not null) return _texture;
            _texture = GD.Load<Texture2D>("res://art/gomt/gomt@2x.png");
            using var doc = JsonDocument.Parse(FileAccess.GetFileAsString("res://art/gomt/gomt.json"));
            foreach (var e in doc.RootElement.EnumerateObject())
            {
                var v = e.Value;
                var size = new Vector2(v[2].GetSingle(), v[3].GetSingle());
                float scale = v[6].GetSingle() / 2;
                Sprites[e.Name] = new EffectSprite(new Rect2(v[0].GetSingle(), v[1].GetSingle(), size), new Rect2(-new Vector2(v[4].GetSingle(), v[5].GetSingle()) * scale, size * scale));
            }
            return _texture;
        }
    }

    public static EffectSprite Get(string name)
    {
        _ = Texture;
        return Sprites[name];
    }

    public static void Draw(CanvasItem on, string name, Color? tone = null) => on.DrawTextureRectRegion(Texture, Get(name).Target, Get(name).Region, tone ?? Colors.White);

    /// <summary>Bara det som är ovanför linjen y = 0, för det som sticker upp ur vattnet. depth är hur långt ner det har sjunkit.</summary>
    public static void DrawAboveWater(CanvasItem on, string name, float depth)
    {
        var s = Get(name);
        float shown = Mathf.Min(s.Target.Size.Y, -s.Target.Position.Y - depth);
        if (shown <= 0.5f) return;
        float part = shown / s.Target.Size.Y;
        on.DrawTextureRectRegion(Texture, new Rect2(s.Target.Position + new Vector2(0, depth), new Vector2(s.Target.Size.X, shown)), new Rect2(s.Region.Position, new Vector2(s.Region.Size.X, s.Region.Size.Y * part)));
    }

    /// <summary>
    /// Ett tyg som vågar sig bort från fästet, i lodräta remsor. home är vilken kant som sitter fast: 0 den vänstra, 1 den högra.
    /// </summary>
    public static void DrawCloth(CanvasItem on, string name, Transform2D at, float time, float strength, int home, int strips = 22)
    {
        var s = Get(name);
        var sheet = Texture.GetSize();
        // Punkten t (0 till 1) längs tyget: hur mycket den har lyfts av vinden, och ljuset i vecket.
        (float Lift, Color Tone) At(float t)
        {
            float free = home == 0 ? t : 1 - t, phase = time * 6 - free * 7.5f, light = 0.90f + 0.10f * Mathf.Cos(phase);
            return (Mathf.Sin(phase) * strength * free, new Color(light, light, light));
        }
        on.DrawSetTransformMatrix(at);
        for (int i = 0; i < strips; i++)
        {
            float t0 = i / (float)strips, t1 = (i + 1) / (float)strips;
            var (a, b) = (At(t0), At(t1));
            Vector2 Point(float t, float y, float lift) => s.Target.Position + new Vector2(t * s.Target.Size.X, y * s.Target.Size.Y + lift);
            Vector2 Uv(float t, float y) => (s.Region.Position + new Vector2(t, y) * s.Region.Size) / sheet;
            on.DrawPrimitive(new[] { Point(t0, 0, a.Lift), Point(t1, 0, b.Lift), Point(t1, 1, b.Lift), Point(t0, 1, a.Lift) }, new[] { a.Tone, b.Tone, b.Tone, a.Tone },
                new[] { Uv(t0, 0), Uv(t1, 0), Uv(t1, 1), Uv(t0, 1) }, Texture);
        }
        on.DrawSetTransformMatrix(Transform2D.Identity);
    }

    /// <summary>Bilden som en egen nod, med origo i fästet.</summary>
    public static Sprite2D Node(string name)
    {
        var s = Get(name);
        float scale = s.Target.Size.X / s.Region.Size.X;
        return new Sprite2D
        {
            Texture = Texture, RegionEnabled = true, RegionRect = s.Region, Centered = false, Scale = Vector2.One * scale, Offset = s.Target.Position / scale, TextureFilter = CanvasItem.TextureFilterEnum.LinearWithMipmaps,
        };
    }
}
