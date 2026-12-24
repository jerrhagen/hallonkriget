using System;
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
///
/// När en match öppnas ställs bara det som syns dit med en gång. Resten kommer lite i taget i bildrutorna efter (Fill), eller
/// när kameran når dit.
///
/// Bilderna har sitt läge på marken och lyfts efter höjden en gång, när de ställs dit (Lay.Stand): de står still, och
/// tiotusen träd ska inte flyttas i varje bildruta. En rad säd skjuvas dessutom efter markens lutning i sidled. Rutan
/// ställs om när marken under den ändras (WorldView.SyncMap). Bitarnas mått räknas på marken, och den som frågar efter
/// det som syns ger marken som kan synas (Lay.Reach).
/// </summary>
public partial class Standing : Node2D, Lay.IDrawsWholeMap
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

    /// <summary>Fyller listan med det som ska stå på en ruta.</summary>
    private readonly Action<TilePoint, List<Sprite2D>> _grow;

    /// <summary>Rutorna som inte är ställda än, och hur många de är i varje bit och i allt.</summary>
    private readonly bool[] _waits;
    private readonly int[] _waiting;
    private int _left, _next;

    public Standing(GameMap map, Action<TilePoint, List<Sprite2D>> grow)
    {
        _map = map;
        _grow = grow;
        _waits = new bool[map.TileCount];
        Name = "Staende";
        YSortEnabled = true;
        _across = (map.Width + Chunk - 1) / Chunk;
        _tiles = new List<Sprite2D>?[map.TileCount];
        _chunks = new Node2D[_across * ((map.Height + Chunk - 1) / Chunk)];
        _bounds = new Rect2[_chunks.Length];
        _seen = new bool[_chunks.Length];
        _waiting = new int[_chunks.Length];
        for (int i = 0; i < _chunks.Length; i++) AddChild(_chunks[i] = new Node2D { YSortEnabled = true, Visible = false });
    }

    /// <summary>Rutan ska ställas i ordning när det finns tid, eller innan den syns.</summary>
    public void SetLater(TilePoint tile)
    {
        int index = _map.Index(tile);
        if (_waits[index]) return;
        _waits[index] = true;
        _waiting[ChunkOf(tile)]++;
        _left++;
    }

    /// <summary>Ställer dit det som väntar i så här många millisekunder.</summary>
    public void Fill(float milliseconds)
    {
        if (_left == 0) return;
        ulong until = Time.GetTicksUsec() + (ulong)(milliseconds * 1000);
        while (_left > 0 && Time.GetTicksUsec() < until)
        {
            FillChunk(_next);
            _next = (_next + 1) % _chunks.Length;
        }
    }

    private void FillChunk(int chunk)
    {
        if (_waiting[chunk] == 0) return;
        int x0 = chunk % _across * Chunk, y0 = chunk / _across * Chunk;
        for (int y = y0; y < y0 + Chunk && y < _map.Height; y++)
        for (int x = x0; x < x0 + Chunk && x < _map.Width; x++)
            if (_waits[_map.Index(new TilePoint(x, y))]) Set(new TilePoint(x, y));
    }

    private int ChunkOf(TilePoint tile) => tile.Y / Chunk * _across + tile.X / Chunk;

    /// <summary>Byter det som står på en ruta.</summary>
    public void Set(TilePoint tile)
    {
        int index = _map.Index(tile), chunk = ChunkOf(tile);
        if (_waits[index])
        {
            _waits[index] = false;
            _waiting[chunk]--;
            _left--;
        }
        var sprites = new List<Sprite2D>();
        _grow(tile, sprites);
        if (_tiles[index] is { } old)
            foreach (var sprite in old) sprite.QueueFree();
        _tiles[index] = sprites.Count > 0 ? sprites : null;
        // En rad säd är bred och följer markens lutning i sidled; ett träd står rakt.
        float lean = _map.TerrainAt(tile) == Terrain.Field ? WorldView.Tile : 0;
        foreach (var sprite in sprites)
        {
            _chunks[chunk].AddChild(sprite);
            Lay.Stand(sprite, lean);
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
        if (_left > 0)
        {
            // En ruta utan bilder har inget som den täcker än, så här går det efter bitens rutor. Träden är högre än sin ruta.
            var tiles = area.GrowSide(Side.Bottom, 2 * WorldView.Tile).Grow(WorldView.Tile);
            for (int i = 0; i < _chunks.Length; i++)
                if (_waiting[i] > 0 && tiles.Intersects(new Rect2(new Vector2(i % _across, i / _across) * Chunk * WorldView.Tile, Vector2.One * Chunk * WorldView.Tile))) FillChunk(i);
        }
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
