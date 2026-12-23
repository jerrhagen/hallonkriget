using System.Collections.Generic;
using Godot;
using Hallonkriget.Sim.Map;

namespace Hallonkriget.Game.View;

/// <summary>
/// Det som står på marken: träd, stubbar, säd, buskar och stenblock, i bitar om 4×4 rutor. Alla sorteras på djupet
/// tillsammans med folk och hus, som om de låg i samma nod.
///
/// Bitarna är till för farten. Motorn räknar om ordningen för alla syskon när ett läggs till, och sorterar alla barn i varje
/// bildruta vare sig de syns eller inte. På en stor karta är de över tiotusen, och ett träd som växte kostade då en hel
/// bildruta. Nu är syskonen några dussin, och en bit utanför bilden är gömd och kostar ingenting.
/// </summary>
public partial class Standing : Node2D
{
    private const int Chunk = 4;

    /// <summary>Så mycket kan en bild röra sig utanför sin plats när trädet darrar.</summary>
    private const float Sway = 24;

    private readonly GameMap _map;
    private readonly int _across;
    private readonly List<Sprite2D>?[] _tiles;
    private readonly Node2D[] _chunks;

    /// <summary>Det bitens bilder täcker. Träden är högre än sin ruta, så det är mer än bitens rutor.</summary>
    private readonly Rect2[] _bounds;
    private readonly bool[] _seen;

    public Standing(GameMap map)
    {
        _map = map;
        Name = "Staende";
        YSortEnabled = true;
        _across = (map.Width + Chunk - 1) / Chunk;
        _tiles = new List<Sprite2D>?[map.TileCount];
        _chunks = new Node2D[_across * ((map.Height + Chunk - 1) / Chunk)];
        _bounds = new Rect2[_chunks.Length];
        _seen = new bool[_chunks.Length];
        for (int i = 0; i < _chunks.Length; i++) AddChild(_chunks[i] = new Node2D { YSortEnabled = true, Visible = false });
    }

    /// <summary>Byter det som står på en ruta.</summary>
    public void Set(TilePoint tile, List<Sprite2D> sprites)
    {
        int index = _map.Index(tile), chunk = tile.Y / Chunk * _across + tile.X / Chunk;
        if (_tiles[index] is { } old)
            foreach (var sprite in old) sprite.QueueFree();
        _tiles[index] = sprites.Count > 0 ? sprites : null;
        foreach (var sprite in sprites)
        {
            _chunks[chunk].AddChild(sprite);
            // Bara utåt: att ett träd har blivit stubbe gör biten högst lite för stor.
            var covers = (sprite.Transform * sprite.GetRect()).Grow(Sway);
            _bounds[chunk] = _bounds[chunk].HasArea() ? _bounds[chunk].Merge(covers) : covers;
        }
    }

    /// <summary>Bilden med ett visst nummer på rutan, eller null om det inte står någon där.</summary>
    public Sprite2D? At(TilePoint tile, int index) =>
        _tiles[_map.Index(tile)] is { } there && index >= 0 && index < there.Count && IsInstanceValid(there[index]) ? there[index] : null;

    /// <summary>Visar de bitar som når in i bilden och gömmer de andra. area är det som syns, i världens mått.</summary>
    public void Show(Rect2 area)
    {
        for (int i = 0; i < _chunks.Length; i++)
        {
            bool seen = _bounds[i].Intersects(area);
            // Frågan till motorn kostar mer än jämförelsen, så den görs bara när något ändras.
            if (seen == _seen[i]) continue;
            _seen[i] = seen;
            _chunks[i].Visible = seen;
        }
    }
}
