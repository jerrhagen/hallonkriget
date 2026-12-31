using System;
using Godot;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Map;

namespace Hallonkriget.Game.View;

/// <summary>De slags mark som shadern målar, i samma ordning som kanalerna i mark.gdshader.</summary>
public enum Ground
{
    Meadow, Stony, Forest, Bog,
    Scrap, Road, Path, Water,
    Thicket, Field, Yard, Worn,

    /// <summary>Grusvägen. Som Path ett eget, finare fält (PathNet) och ingen kanal i texturerna.</summary>
    Gravel,

    /// <summary>Branten: berg i dagen. Ligger i kanalen som stigen inte använder (blått i falt_b).</summary>
    Cliff,
}

/// <summary>
/// Kartans rutor som mjuka fält: ett tal per ruta och slags mark, utjämnat med samma kubiska kurva
/// och förskjutet med samma brus som mark.gdshader. Shadern målar med det, och vyn frågar det när
/// den strör ut tuvor, vass och stenar, så att de följer de målade kanterna och inte rutorna.
/// </summary>
public sealed class MarkField
{
    private const int Kinds = 12;      // tre texturer med fyra kanaler
    private const float Warp = 1.25f;  // samma som WARP i shadern

    private readonly int _w, _h;
    private int _read = -1;
    private readonly byte[][] _data = { Array.Empty<byte>(), Array.Empty<byte>(), Array.Empty<byte>() };
    private readonly byte[][] _before = new byte[3][];
    private readonly ImageTexture[] _textures = new ImageTexture[3];
    private readonly PathNet _net;
    private readonly ImageTexture _paths;
    private readonly byte[] _noise;
    private readonly int _noiseSize;

    public MarkField(int width, int height)
    {
        _w = width;
        _h = height;
        _net = new PathNet(width, height);
        for (int i = 0; i < 3; i++)
        {
            _data[i] = new byte[width * height * 4];
            _before[i] = new byte[width * height * 4];
            _textures[i] = ImageTexture.CreateFromImage(ToImage(i));
        }
        _paths = ImageTexture.CreateFromImage(PathImage());
        var noise = Pictures.Get("res://art/terrain/mark_brus.png").GetImage();
        // En gång på flera hundra starter utan fönster har bilden varit tom just här, och då föll hela gården på bruset i stigarna.
        // Orsaken är inte hittad. Stigarna går att rita utan brus, så gården startar ändå och säger till.
        if (noise is null || noise.IsEmpty())
        {
            GD.Print("Markens brus gick inte att läsa. Stigarna ritas utan det.");
            noise = Image.CreateEmpty(4, 4, false, Image.Format.Rgb8);
            noise.Fill(new Color(0.5f, 0.5f, 0.5f));
        }
        if (noise.IsCompressed()) noise.Decompress();
        noise.ClearMipmaps();
        noise.Convert(Image.Format.Rgb8);
        _noise = noise.GetData();
        _noiseSize = noise.GetWidth();
    }

    /// <summary>Kartans förskjutning av bruset, i rutor. Samma tal som forskjutning i mark.gdshader.</summary>
    public Vector2 Shift { get; } = TerrainProps.NoiseShift;

    public Texture2D Texture(int i) => _textures[i];

    /// <summary>Stigarna, PathNet.Fine bildpunkter per ruta.</summary>
    public Texture2D Paths => _paths;

    /// <summary>Är rutan upptrampad stig eller grusväg?</summary>
    public bool IsPath(int x, int y) => _net.Main[y * _w + x];
    public bool IsGravel(int x, int y) => _net.Gravel[y * _w + x];

    private Image PathImage() => Image.CreateFromData(_w * PathNet.Fine, _h * PathNet.Fine, false, Image.Format.Rg8, _net.Field);

    private Image ToImage(int i) => Image.CreateFromData(_w, _h, false, Image.Format.Rgba8, _data[i]);

    /// <summary>Läser av kartan. Vad som står på rutan ges av isHouse, eftersom murar inte har någon gårdsplan.</summary>
    public void Read(GameMap map, Func<TilePoint, bool> isHouse, Func<TilePoint, bool> isDoorAbove)
    {
        // Träd som fälls och säd som växer ändrar inte marken, och de är nästan alla ändringar.
        if (map.Version == _read) return;
        _read = map.Version;
        for (int i = 0; i < 3; i++)
        {
            _data[i].CopyTo(_before[i], 0);
            Array.Clear(_data[i]);
        }
        if (_net.Update(map, isDoorAbove))
        {
            _paths.Update(PathImage());
            // Bruset flyttar punkten högst 0,75 / 2 rutor, och en bildpunkt räcker en åttondel.
            if (_net.Changed.HasArea()) Changed?.Invoke(_net.Changed.Grow(0.55f));
        }
        for (int y = 0; y < _h; y++)
        for (int x = 0; x < _w; x++)
        {
            var p = new TilePoint(x, y);
            Ground? kind = map.TerrainAt(p) switch
            {
                Terrain.Meadow => Ground.Meadow,
                Terrain.Stony => Ground.Stony,
                Terrain.Forest => Ground.Forest,
                Terrain.Bog => Ground.Bog,
                Terrain.ScrapHeap => Ground.Scrap,
                Terrain.Road => Ground.Road,
                Terrain.Water => Ground.Water,
                Terrain.RaspberryThicket or Terrain.PlumTree => Ground.Thicket,
                Terrain.Field => Ground.Field,
                Terrain.Cliff => Ground.Cliff,
                _ => null,
            };
            if (kind is { } g) Set(x, y, g, g == Ground.Road && IsBend(map, p) ? BendWeight : 1);
            if (isHouse(p)) Set(x, y, Ground.Yard, 1);
            if (map.IsTrodden(p)) Set(x, y, Ground.Worn, 1);
        }
        for (int i = 0; i < 3; i++) _textures[i].Update(ToImage(i));
        Tell();
    }

    /// <summary>
    /// Säger vilken mark som ser annorlunda ut än förut: rutorna runt varje tal som har ändrats, så långt utjämningen (två rutor) och bruset
    /// (en halv WARP) når. Den målade marken (PaintedGround) målar om just det. Utan detta skulle en ny stig inte synas där.
    /// </summary>
    private void Tell()
    {
        bool water = false;
        var changed = new Rect2();
        int count = 0;
        for (int y = 0; y < _h; y++)
        for (int x = 0; x < _w; x++)
        {
            int at = (y * _w + x) * 4;
            bool same = true;
            for (int i = 0; i < 3; i++) same &= _data[i].AsSpan(at, 4).SequenceEqual(_before[i].AsSpan(at, 4));
            if (same) continue;
            water |= _data[1][at + 3] != _before[1][at + 3];
            var tile = new Rect2(x, y, 1, 1);
            changed = count++ == 0 ? tile : changed.Merge(tile);
            // Några få rutor sägs till var för sig: ett hus i var sin ände av kartan ska inte måla om allt emellan.
            if (count <= Few) _few[count - 1] = tile;
        }
        if (water) WaterVersion++;
        if (count > Few) Changed?.Invoke(changed.Grow(Reach));
        else for (int i = 0; i < count; i++) Changed?.Invoke(_few[i].Grow(Reach));
    }

    private const int Few = 24;
    private const float Reach = 1.5f + Warp / 2 + 0.05f;
    private readonly Rect2[] _few = new Rect2[Few];

    /// <summary>Marken har ändrats i de här rutorna.</summary>
    public event Action<Rect2>? Changed;

    /// <summary>Ändras när vatten har kommit till eller försvunnit, som när kartan läses första gången.</summary>
    public int WaterVersion { get; private set; }

    /// <summary>
    /// En sned väg är en trappa av rutor. Med full vikt på varje ruta blir den bredare än en rak, och
    /// grässträngen i mitten tar över.
    /// </summary>
    private const float BendWeight = 0.7f;

    private static bool IsBend(GameMap map, TilePoint p)
    {
        bool Road(int dx, int dy) => new TilePoint(p.X + dx, p.Y + dy) is var q && map.Inside(q) && map.TerrainAt(q) == Terrain.Road;
        return (Road(-1, 0) || Road(1, 0)) && (Road(0, -1) || Road(0, 1));
    }

    private void Set(int x, int y, Ground kind, float weight) =>
        _data[Slot(kind) / 4][(y * _w + x) * 4 + Slot(kind) % 4] = (byte)Mathf.Clamp(Mathf.RoundToInt(weight * 255), 0, 255);

    /// <summary>Kanalen markslaget ligger i, räknat över de tre texturerna.</summary>
    private static int Slot(Ground kind) => kind == Ground.Cliff ? (int)Ground.Path : (int)kind;

    /// <summary>Hur mycket av markslaget som finns i punkten (i rutor), 0..1 som i shadern.</summary>
    public float Sample(Vector2 p, Ground kind)
    {
        var n = Noise(p, 16);
        float warp = WarpOf(kind);
        var q = p + new Vector2(n.X - 0.5f, n.Y - 0.5f) * warp;
        if (kind is Ground.Path or Ground.Gravel) return _net.Sample(q, kind == Ground.Gravel);
        q -= new Vector2(0.5f, 0.5f);
        int ix = Mathf.FloorToInt(q.X), iy = Mathf.FloorToInt(q.Y);
        Span<float> wx = stackalloc float[4], wy = stackalloc float[4];
        Weights(q.X - ix, wx);
        Weights(q.Y - iy, wy);
        var data = _data[Slot(kind) / 4];
        int channel = Slot(kind) % 4;
        float sum = 0;
        for (int j = 0; j < 4; j++)
        {
            int y = Math.Clamp(iy - 1 + j, 0, _h - 1);
            float row = 0;
            for (int i = 0; i < 4; i++) row += wx[i] * data[(y * _w + Math.Clamp(ix - 1 + i, 0, _w - 1)) * 4 + channel];
            sum += wy[j] * row;
        }
        return sum / 255;
    }

    /// <summary>
    /// Var en punkt i fältet hamnar när shadern har slingrat det: stigens mitt mellan två rutor är en rät linje i
    /// fältet, och här på kartan ligger den där den syns. Punkter i rutor.
    /// </summary>
    public Vector2 Shown(Vector2 inField, Ground kind)
    {
        float warp = WarpOf(kind);
        var p = inField;
        // Bruset ändras sakta, så två varv räcker för att hitta punkten som förskjuts hit.
        for (int i = 0; i < 2; i++)
        {
            var n = Noise(p, 16);
            p = inField - new Vector2(n.X - 0.5f, n.Y - 0.5f) * warp;
        }
        return p;
    }

    private static float WarpOf(Ground kind) => kind switch { Ground.Field or Ground.Yard => 0.25f, Ground.Road => 0.40f, Ground.Path or Ground.Gravel => 0.75f, _ => Warp };

    private static void Weights(float f, Span<float> w)
    {
        float f2 = f * f, f3 = f2 * f;
        w[0] = (1 - 3 * f + 3 * f2 - f3) / 6;
        w[1] = (4 - 6 * f2 + 3 * f3) / 6;
        w[2] = (1 + 3 * f + 3 * f2 - 3 * f3) / 6;
        w[3] = f3 / 6;
    }

    /// <summary>
    /// Markens brus i en punkt (i rutor), där ett varv av texturen är size rutor. Bilinjärt som på grafikkortet, och
    /// förskjutet lika mycket som i shadern, så att varje karta får sina egna former och fläckar.
    /// </summary>
    public Vector3 Noise(Vector2 at, float size)
    {
        var uv = (at + Shift) / size;
        float x = uv.X * _noiseSize - 0.5f, y = uv.Y * _noiseSize - 0.5f;
        int ix = Mathf.FloorToInt(x), iy = Mathf.FloorToInt(y);
        float fx = x - ix, fy = y - iy;
        return Texel(ix, iy).Lerp(Texel(ix + 1, iy), fx).Lerp(Texel(ix, iy + 1).Lerp(Texel(ix + 1, iy + 1), fx), fy);
    }

    private Vector3 Texel(int x, int y)
    {
        int i = (Mathf.PosMod(y, _noiseSize) * _noiseSize + Mathf.PosMod(x, _noiseSize)) * 3;
        return new Vector3(_noise[i], _noise[i + 1], _noise[i + 2]) / 255f;
    }
}
