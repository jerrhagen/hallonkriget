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
    Thicket, Field, Yard,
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
    private readonly byte[][] _data = { Array.Empty<byte>(), Array.Empty<byte>(), Array.Empty<byte>() };
    private readonly ImageTexture[] _textures = new ImageTexture[3];
    private readonly byte[] _noise;
    private readonly int _noiseSize;

    public MarkField(int width, int height)
    {
        _w = width;
        _h = height;
        for (int i = 0; i < 3; i++)
        {
            _data[i] = new byte[width * height * 4];
            _textures[i] = ImageTexture.CreateFromImage(ToImage(i));
        }
        var noise = GD.Load<Texture2D>("res://art/terrain/mark_brus.png").GetImage();
        if (noise.IsCompressed()) noise.Decompress();
        noise.ClearMipmaps();
        noise.Convert(Image.Format.Rgb8);
        _noise = noise.GetData();
        _noiseSize = noise.GetWidth();
    }

    public Texture2D Texture(int i) => _textures[i];

    private Image ToImage(int i) => Image.CreateFromData(_w, _h, false, Image.Format.Rgba8, _data[i]);

    /// <summary>Läser av kartan. Vad som står på rutan ges av isHouse, eftersom murar inte har någon gårdsplan.</summary>
    public void Read(GameMap map, Func<TilePoint, bool> isHouse, Func<TilePoint, bool> isDoorAbove)
    {
        foreach (var d in _data) Array.Clear(d);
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
                _ => null,
            };
            if (kind is { } g) Set(x, y, g, 1);
            if (isHouse(p)) Set(x, y, Ground.Yard, 1);
            if (map.PathAt(p) == PathState.Trodden) Set(x, y, Ground.Path, PathWeight(map, p));
            else if (isDoorAbove(p)) Set(x, y, Ground.Path, 0.45f);
        }
        for (int i = 0; i < 3; i++) _textures[i].Update(ToImage(i));
    }

    /// <summary>
    /// Utjämningen äter upp det som är smalt. En ensam stigruta och en ände får därför mer vikt, så att
    /// stigen är lika bred hela vägen. Vikten sparas halverad, eftersom den kan bli större än ett.
    /// </summary>
    private float PathWeight(GameMap map, TilePoint p)
    {
        int around = 0, next = 0;
        for (int dy = -1; dy <= 1; dy++)
        for (int dx = -1; dx <= 1; dx++)
        {
            var q = new TilePoint(p.X + dx, p.Y + dy);
            if ((dx == 0 && dy == 0) || !map.Inside(q) || map.PathAt(q) != PathState.Trodden) continue;
            around++;
            if (dx == 0 || dy == 0) next++;
        }
        return next switch { 0 when around == 0 => 1.80f, 0 => 1.50f, 1 => 1.30f, 2 => 1.08f, _ => 0.96f } / 2;
    }

    private void Set(int x, int y, Ground kind, float weight) =>
        _data[(int)kind / 4][(y * _w + x) * 4 + (int)kind % 4] = (byte)Mathf.Clamp(Mathf.RoundToInt(weight * 255), 0, 255);

    /// <summary>Hur mycket av markslaget som finns i punkten (i rutor), 0..1 som i shadern. Stigen ges i full skala.</summary>
    public float Sample(Vector2 p, Ground kind)
    {
        var n = Noise(p / 16);
        float warp = kind switch { Ground.Field or Ground.Yard => 0.25f, Ground.Road => 0.40f, _ => Warp };
        var q = p + new Vector2(n.X - 0.5f, n.Y - 0.5f) * warp - new Vector2(0.5f, 0.5f);
        int ix = Mathf.FloorToInt(q.X), iy = Mathf.FloorToInt(q.Y);
        Span<float> wx = stackalloc float[4], wy = stackalloc float[4];
        Weights(q.X - ix, wx);
        Weights(q.Y - iy, wy);
        var data = _data[(int)kind / 4];
        int channel = (int)kind % 4;
        float sum = 0;
        for (int j = 0; j < 4; j++)
        {
            int y = Math.Clamp(iy - 1 + j, 0, _h - 1);
            float row = 0;
            for (int i = 0; i < 4; i++) row += wx[i] * data[(y * _w + Math.Clamp(ix - 1 + i, 0, _w - 1)) * 4 + channel];
            sum += wy[j] * row;
        }
        return sum / 255 * (kind == Ground.Path ? 2 : 1);
    }

    private static void Weights(float f, Span<float> w)
    {
        float f2 = f * f, f3 = f2 * f;
        w[0] = (1 - 3 * f + 3 * f2 - f3) / 6;
        w[1] = (4 - 6 * f2 + 3 * f3) / 6;
        w[2] = (1 + 3 * f + 3 * f2 - 3 * f3) / 6;
        w[3] = f3 / 6;
    }

    /// <summary>Formbruset i en punkt i texturen (0..1 är ett varv), bilinjärt som på grafikkortet.</summary>
    public Vector3 Noise(Vector2 uv)
    {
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
