using System.Collections.Generic;
using System.Text.Json;
using Godot;

namespace Hallonkriget.Game.View;

/// <summary>
/// Det lösa vid platserna (art/platser/saker.py): sakerna gubben har i handen, Algots vedmangel (Mangle) och tecknen när något låter eller smäller, i
/// ett ark, och bussen i ett eget. Samma format som effekternas ark. Arken läses första gången något ur dem behövs, och det gör de bara
/// i en match med platser.
/// </summary>
public static class PlaceArt
{
    /// <summary>Ett ark med sina bilder.</summary>
    public sealed class SpriteSheet
    {
        private readonly string _file;
        private Dictionary<string, EffectSprite>? _sprites;
        private Texture2D? _texture;

        public SpriteSheet(string file) => _file = file;

        public Texture2D Texture => _texture ??= Pictures.Get(_file + "@2x.png");

        public EffectSprite? Find(string name)
        {
            if (_sprites is null)
            {
                _sprites = new Dictionary<string, EffectSprite>();
                using var doc = JsonDocument.Parse(FileAccess.GetFileAsString(_file + ".json"));
                foreach (var e in doc.RootElement.EnumerateObject())
                {
                    var v = e.Value;
                    var size = new Vector2(v[2].GetSingle(), v[3].GetSingle());
                    float scale = v[6].GetSingle() / 2;
                    _sprites[e.Name] = new EffectSprite(new Rect2(v[0].GetSingle(), v[1].GetSingle(), size), new Rect2(-new Vector2(v[4].GetSingle(), v[5].GetSingle()) * scale, size * scale));
                }
            }
            return _sprites.GetValueOrDefault(name);
        }

        /// <summary>Bilden som en egen nod, med origo i fästet.</summary>
        public Sprite2D Node(string name)
        {
            var s = Find(name)!;
            return new Sprite2D
            {
                Texture = Texture, RegionEnabled = true, RegionRect = s.Region, Centered = false, Offset = s.Target.Position / (s.Target.Size / s.Region.Size),
                Scale = s.Target.Size / s.Region.Size, TextureFilter = CanvasItem.TextureFilterEnum.LinearWithMipmaps,
            };
        }
    }

    private static readonly SpriteSheet Loose = new("res://art/platser/saker");

    public static readonly SpriteSheet Bus = new("res://art/platser/buss");

    private static readonly Dictionary<string, DollPart?> Hands = new();
    private static DollSheet? _held;

    public static Texture2D Texture => Loose.Texture;

    public static EffectSprite Get(string name) => Loose.Find(name)!;

    public static Sprite2D Node(string name) => Loose.Node(name);

    /// <summary>En av sakerna att hålla i handen, ritad i dockans mått med greppet i origo. Null när den inte finns här.</summary>
    public static DollPart? Held(string name)
    {
        if (Hands.TryGetValue(name, out var part)) return part;
        if (Loose.Find("hand_" + name) is { } s)
        {
            if (_held is null) (_held = new DollSheet("res://art/platser/saker@2x.png")).Load();
            part = new DollPart(_held, s.Region, s.Target);
        }
        return Hands[name] = part;
    }
}
