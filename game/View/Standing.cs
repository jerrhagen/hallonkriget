using System;
using System.Collections.Generic;
using Godot;
using Hallonkriget.Game.Ui;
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

    /// <summary>Bitens slagskuggor, färdiga att lägga i en samling (Stamps), eller null när de ska räknas om.</summary>
    private readonly (float[] Data, int Count)?[] _casts;
    private readonly int[] _version;

    /// <summary>Hur mycket som är gallrat i varje bit (Overview.Thinning), och hur mycket det ska vara.</summary>
    private readonly int[] _thinned;
    private int _thinning;

    /// <summary>Så många millisekunder i en bildruta får gallringen ta. På väg in ska allt vara tillbaka med en gång.</summary>
    private const float ThinTime = 1.5f;

    public Standing(GameMap map, Action<TilePoint, List<Sprite2D>> grow)
    {
        _map = map;
        _grow = grow;
        _waits = new bool[map.TileCount];
        Name = "Staende";
        YSortEnabled = true;
        WeightTrials.Follow(this, () => Visible = !WeightTrials.Is(WeightTrials.Trial.NoPlants));
        _across = (map.Width + Chunk - 1) / Chunk;
        _tiles = new List<Sprite2D>?[map.TileCount];
        _chunks = new Node2D[_across * ((map.Height + Chunk - 1) / Chunk)];
        _bounds = new Rect2[_chunks.Length];
        _seen = new bool[_chunks.Length];
        _waiting = new int[_chunks.Length];
        _casts = new (float[], int)?[_chunks.Length];
        _version = new int[_chunks.Length];
        _thinned = new int[_chunks.Length];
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
        if (_tiles[index] is not null || sprites.Count > 0)
        {
            _casts[chunk] = null;
            _version[chunk]++;
        }
        _tiles[index] = sprites.Count > 0 ? sprites : null;
        // En rad säd är bred och följer markens lutning i sidled; ett träd står rakt.
        float lean = _map.TerrainAt(tile) == Terrain.Field ? WorldView.Tile : 0;
        foreach (var sprite in sprites)
        {
            _chunks[chunk].AddChild(sprite);
            if (_thinned[chunk] > 0) sprite.VisibilityLayer = Stays(tile, sprites.IndexOf(sprite), sprite, _thinned[chunk]) ? 1u : 0;
            Lay.Stand(sprite, lean);
            // Bara utåt: att ett träd har blivit stubbe gör biten högst lite för stor.
            var covers = (sprite.Transform * sprite.GetRect()).Grow(Sway);
            _bounds[chunk] = _bounds[chunk].HasArea() ? _bounds[chunk].Merge(covers) : covers;
        }
    }

    /// <summary>Bilden med ett visst nummer på rutan, eller null om det inte står någon där.</summary>
    public Sprite2D? At(TilePoint tile, int index) =>
        _tiles[_map.Index(tile)] is { } there && index >= 0 && index < there.Count && IsInstanceValid(there[index]) ? there[index] : null;

    /// <summary>Allt som står på en ruta. Väntar rutan på sin tur ställs den i ordning nu.</summary>
    public IReadOnlyList<Sprite2D> On(TilePoint tile)
    {
        int index = _map.Index(tile);
        if (_waits[index]) Set(tile);
        return _tiles[index] ?? (IReadOnlyList<Sprite2D>)Array.Empty<Sprite2D>();
    }

    // ---- Slagskuggorna ----

    private bool Near(int chunk, Rect2 area) => area.Intersects(new Rect2(new Vector2(chunk % _across, chunk / _across) * Chunk * WorldView.Tile, Vector2.One * Chunk * WorldView.Tile));

    /// <summary>Ett tal som ändras när det som kastar skugga inom området har ändrats, eller området når andra bitar.</summary>
    public int CastVersion(Rect2 area)
    {
        int sum = 17;
        // Bara bitarna kring området prövas: det här frågas i varje bildruta, och en stor karta har över tusen.
        const float size = Chunk * WorldView.Tile;
        int down = _chunks.Length / _across;
        int left = Math.Clamp((int)(area.Position.X / size) - 1, 0, _across), right = Math.Clamp((int)(area.End.X / size) + 2, 0, _across);
        int top = Math.Clamp((int)(area.Position.Y / size) - 1, 0, down), low = Math.Clamp((int)(area.End.Y / size) + 2, 0, down);
        for (int y = top; y < low; y++)
        for (int x = left; x < right; x++)
            if (y * _across + x is var i && Near(i, area)) sum = sum * 31 + i * 1009 + _version[i];
        return sum;
    }

    /// <summary>Lägger skuggorna av allt högt inom området i samlingen: träd, buskar, stenblock och skrothögar.</summary>
    public void AddCasts(Rect2 area, Stamps stamps)
    {
        for (int i = 0; i < _chunks.Length; i++)
        {
            if (!Near(i, area)) continue;
            var (data, count) = _casts[i] ??= CastsOf(i);
            stamps.Add(data, count);
        }
    }

    /// <summary>Ett träds skugga som skuggbild läser den: bredd, höjd, slag och böjning, och var trädets bild ligger i arket.</summary>
    internal static (Color Look, Color Own) TreeCast(Sprite2D tree)
    {
        var region = tree.RegionRect;
        var sheet = tree.Texture.GetSize();
        // Foten sitter strax ovanför bildens underkant
        float foot = -tree.Offset.Y * tree.Scale.Y;
        return (new Color(region.Size.X * tree.Scale.X, foot, 0, Wind.BendOf(tree)),
            new Color(region.Position.X / sheet.X, region.Position.Y / sheet.Y, region.Size.X / sheet.X, foot / tree.Scale.Y / sheet.Y));
    }

    private (float[], int) CastsOf(int chunk)
    {
        var data = new float[Stamps.SizeOf(64)];
        int count = 0, x0 = chunk % _across * Chunk, y0 = chunk / _across * Chunk;
        var tall = TerrainArt.Tall;
        for (int y = y0; y < y0 + Chunk && y < _map.Height; y++)
        for (int x = x0; x < x0 + Chunk && x < _map.Width; x++)
        {
            var tile = new TilePoint(x, y);
            var terrain = _map.TerrainAt(tile);
            if (terrain is Terrain.Field or Terrain.Water || _tiles[_map.Index(tile)] is not { } sprites) continue;
            foreach (var s in sprites)
            {
                var size = s.RegionRect.Size * s.Scale;
                // Stubbar, plantor och vass är för låga för att det ska synas
                if (size.Y < 34) continue;
                bool tree = s.Texture == tall;
                if (!tree && (terrain is not (Terrain.Stony or Terrain.ScrapHeap) || !Wind.IsStill(s.Material))) continue;
                if (Stamps.SizeOf(count + 1) > data.Length) Array.Resize(ref data, data.Length * 2);
                var (look, own) = tree ? TreeCast(s) : (new Color(size.X, -s.Offset.Y * s.Scale.Y * 0.75f, 3, 0), default);
                Stamps.Write(data, Stamps.SizeOf(count++), s.Position, Vector2.One, look, own);
            }
        }
        return (data, count);
    }

    // ---- På långt håll ----

    /// <summary>
    /// Står den kvar när så mycket är gallrat? Platsen avgör, så att det är samma varje gång. Det som betyder något (hallonen, plommonen,
    /// stenen och skrotet) står alltid kvar. Skördarna gömmer bilder med Visible, så här används lagret i stället.
    /// </summary>
    private bool Stays(TilePoint tile, int index, Sprite2D sprite, int thinning)
    {
        int turn = tile.X + tile.Y * 2 + index;
        switch (_map.TerrainAt(tile))
        {
            case Terrain.RaspberryThicket or Terrain.PlumTree or Terrain.Stony or Terrain.ScrapHeap: return true;
            case Terrain.Field: return thinning < 2 || index % 3 != 1 && (thinning == 2 || index % 3 != 0);
        }
        // Skogen: vartannat träd och vart fjärde av de små, och bara hälften så många när hela den största kartan syns. Kronorna är bredare än
        // rutorna, så de går ihop ändå.
        float tall = sprite.RegionRect.Size.Y * sprite.Scale.Y;
        if (tall > 110) return thinning < 3 || turn % (tall > 150 ? thinning == 3 ? 2 : 4 : thinning == 3 ? 4 : 8) == 0;
        return thinning switch { 1 => turn % 2 == 0, 2 => turn % 4 == 0, _ => false };
    }

    private void Thin(int chunk)
    {
        _thinned[chunk] = _thinning;
        int x0 = chunk % _across * Chunk, y0 = chunk / _across * Chunk;
        for (int y = y0; y < y0 + Chunk && y < _map.Height; y++)
        for (int x = x0; x < x0 + Chunk && x < _map.Width; x++)
        {
            var tile = new TilePoint(x, y);
            if (_tiles[_map.Index(tile)] is not { } sprites) continue;
            for (int i = 0; i < sprites.Count; i++)
                if (IsInstanceValid(sprites[i])) sprites[i].VisibilityLayer = _thinning == 0 || Stays(tile, i, sprites[i], _thinning) ? 1u : 0;
        }
    }

    /// <summary>Visar de bitar som når in i bilden och gömmer de andra. area är det som syns, i världens mått, och thinning hur mycket av det som gallras.</summary>
    public void Show(Rect2 area, int thinning)
    {
        _thinning = thinning;
        if (_left > 0)
        {
            // En ruta utan bilder har inget som den täcker än, så här går det efter bitens rutor. Träden är högre än sin ruta.
            var tiles = area.GrowSide(Side.Bottom, 2 * WorldView.Tile).Grow(WorldView.Tile);
            for (int i = 0; i < _chunks.Length; i++)
                if (_waiting[i] > 0 && tiles.Intersects(new Rect2(new Vector2(i % _across, i / _across) * Chunk * WorldView.Tile, Vector2.One * Chunk * WorldView.Tile))) FillChunk(i);
        }
        ulong until = Time.GetTicksUsec() + (ulong)(ThinTime * 1000);
        for (int i = 0; i < _chunks.Length; i++)
        {
            bool seen = _bounds[i].Intersects(area);
            if (seen && _thinned[i] != thinning && (thinning == 0 || !_seen[i] || Time.GetTicksUsec() < until)) Thin(i);
            // Frågan till motorn kostar mer än jämförelsen, så den görs bara när något ändras.
            if (seen == _seen[i]) continue;
            _seen[i] = seen;
            _chunks[i].Visible = seen;
        }
    }
}
