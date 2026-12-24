using System;
using System.Collections.Generic;
using Godot;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Map;

namespace Hallonkriget.Game.View;

/// <summary>
/// Marken: en enda yta som mark.gdshader målar, och ovanpå den allt som ligger platt (tuvor, blommor,
/// stenar, skuggor). Det platta byggs i bitar om 4×4 rutor, en triangellista per bit och ark, så att
/// en hel karta är några hundra ritanrop och bara de bitar som har ändrats räknas om.
/// </summary>
public partial class GroundView : Node2D
{
    private const int Chunk = 4;
    private const int Margin = 2 * WorldView.Tile;

    private GameMap _map = null!;
    private TerrainProps _props = null!;
    private Relief _relief = null!;
    private MeshInstance2D _painting = null!;
    private ImageTexture _heights = null!;
    private ShaderMaterial _material = null!;
    private int _cw, _ch;
    private Node2D[] _chunks = Array.Empty<Node2D>();
    private readonly List<GroundItem> _items = new();
    private readonly ShaderMaterial _swaying = new() { Shader = GD.Load<Shader>("res://Shaders/markvaxt.gdshader") };

    /// <summary>Bitar som ska räknas om, en per bildruta.</summary>
    private readonly Queue<int> _waiting = new();

    /// <summary>relief är kartans höjder i vyn. Den som bara visar en bild av en platt karta (menyn) lämnar den tom.</summary>
    public void Attach(GameMap map, MarkField field, TerrainProps props, Relief? relief = null)
    {
        _map = map;
        _props = props;
        if (relief is null) AddChild(relief = new Relief(map));
        _relief = relief;
        var material = new ShaderMaterial { Shader = GD.Load<Shader>("res://Shaders/mark.gdshader") };
        material.SetShaderParameter("falt_a", field.Texture(0));
        material.SetShaderParameter("falt_b", field.Texture(1));
        material.SetShaderParameter("falt_c", field.Texture(2));
        material.SetShaderParameter("falt_stig", field.Paths);
        material.SetShaderParameter("karta", new Vector2(map.Width, map.Height));
        material.SetShaderParameter("forskjutning", field.Shift);
        material.SetShaderParameter("brus", GD.Load<Texture2D>("res://art/terrain/mark_brus.png"));
        foreach (var name in new[] { "gras", "ang", "skog", "myr", "vatten", "grus", "sten", "jord" })
            material.SetShaderParameter(name, GD.Load<Texture2D>($"res://art/terrain/mark_{name}@2x.png"));
        // Ytan som shadern målar på: ett nät som följer höjderna, lite större än kartan så att färgen kan sluta ojämnt.
        _material = material;
        _heights = ImageTexture.CreateFromImage(_relief.HeightImage());
        material.SetShaderParameter("hojd", _heights);
        Sun.Apply(material);
        AddChild(_painting = new MeshInstance2D { Name = "Malning", Material = material, Mesh = _relief.Surface(Margin / WorldView.Tile) });

        _cw = (map.Width + Chunk - 1) / Chunk;
        _ch = (map.Height + Chunk - 1) / Chunk;
        _chunks = new Node2D[_cw * _ch];
        for (int i = 0; i < _chunks.Length; i++) AddChild(_chunks[i] = new Node2D { Name = $"Bit_{i % _cw}_{i / _cw}" });
    }

    /// <summary>Höjderna har ändrats: ytan och skuggningen görs om. Bitarna ovanpå byggs om av Rebuild, för rutorna som rördes.</summary>
    public void Reshape()
    {
        _painting.Mesh = _relief.Surface(Margin / WorldView.Tile);
        _heights.Update(_relief.HeightImage());
    }

    /// <summary>Bygger om de bitar som har en ändrad ruta, eller en ändrad granne.</summary>
    public void Rebuild(IEnumerable<TilePoint> changed)
    {
        var dirty = new bool[_chunks.Length];
        foreach (var p in changed)
        for (int dy = -1; dy <= 1; dy++)
        for (int dx = -1; dx <= 1; dx++)
        {
            int cx = Math.Clamp(p.X + dx, 0, _map.Width - 1) / Chunk, cy = Math.Clamp(p.Y + dy, 0, _map.Height - 1) / Chunk;
            dirty[cy * _cw + cx] = true;
        }
        // Hela kartan ritas på en gång när den är ny. Sedan tas en bit per bildruta: ett fällt träd kan
        // röra fyra bitar, och tillsammans tar de längre tid än en bildruta har.
        int count = 0;
        foreach (bool d in dirty) if (d) count++;
        for (int i = 0; i < dirty.Length; i++)
        {
            if (!dirty[i]) continue;
            if (count > 16) BuildChunk(i);
            else if (!_waiting.Contains(i)) _waiting.Enqueue(i);
        }
    }

    /// <summary>I den här bildrutan har simuleringen räknat ett tick. Då får bitarna vänta, men inte hur länge som helst.</summary>
    public bool Busy { get; set; }

    private int _waited;

    public override void _Process(double delta)
    {
        Sun.Apply(_material);
        if (Busy && _waited++ < 3) return;
        _waited = 0;
        if (_waiting.TryDequeue(out int chunk)) BuildChunk(chunk);
    }

    private void BuildChunk(int index)
    {
        var node = _chunks[index];
        foreach (var child in node.GetChildren()) child.QueueFree();
        _items.Clear();
        int x0 = index % _cw * Chunk, y0 = index / _cw * Chunk;
        for (int y = y0; y < Math.Min(y0 + Chunk, _map.Height); y++)
        for (int x = x0; x < Math.Min(x0 + Chunk, _map.Width); x++)
            _props.AddGround(new TilePoint(x, y), _items);
        if (_items.Count == 0) return;
        // Nerifrån och upp på skärmen täcker rätt: det som står närmast ritas sist. Lika läge avgörs av x,
        // så att ordningen är densamma varje gång.
        _items.Sort((a, b) => a.Layer != b.Layer ? a.Layer.CompareTo(b.Layer)
            : a.Position.Y != b.Position.Y ? a.Position.Y.CompareTo(b.Position.Y) : a.Position.X.CompareTo(b.Position.X));

        int start = 0;
        while (start < _items.Count)
        {
            var texture = _items[start].Sprite.Texture;
            int end = start;
            while (end < _items.Count && _items[end].Sprite.Texture == texture) end++;
            node.AddChild(new MeshInstance2D { Mesh = Quads(_items, start, end), Texture = texture, Material = _swaying });
            start = end;
        }
    }

    private static ArrayMesh Quads(List<GroundItem> items, int start, int end)
    {
        int n = end - start;
        var vertices = new Vector2[n * 4];
        var uvs = new Vector2[n * 4];
        var colors = new Color[n * 4];
        var indices = new int[n * 6];
        for (int i = 0; i < n; i++)
        {
            var item = items[start + i];
            var s = item.Sprite;
            var at = item.Position - s.Foot * item.Scale;
            var size = s.Size * item.Scale;
            var full = s.Texture.GetSize();
            var uv = new Rect2(s.Region.Position / full, s.Region.Size / full);
            int v = i * 4, t = i * 6;
            if (LiesFlat(item))
            {
                // Det som ligger platt (skuggor, pölar, plöjd jord) följer ytan: varje hörn lyfts för sig.
                vertices[v] = Lay.Point(at);
                vertices[v + 1] = Lay.Point(at + new Vector2(size.X, 0));
                vertices[v + 2] = Lay.Point(at + size);
                vertices[v + 3] = Lay.Point(at + new Vector2(0, size.Y));
            }
            else
            {
                // Det som sticker upp (tuvor, blommor, stenar) står rakt, med foten på marken.
                at.Y -= Lay.Height(item.Position);
                vertices[v] = at;
                vertices[v + 1] = at + new Vector2(size.X, 0);
                vertices[v + 2] = at + size;
                vertices[v + 3] = at + new Vector2(0, size.Y);
            }
            uvs[v] = uv.Position;
            uvs[v + 1] = uv.Position + new Vector2(uv.Size.X, 0);
            uvs[v + 2] = uv.End;
            uvs[v + 3] = uv.Position + new Vector2(0, uv.Size.Y);
            // Överkanten rör sig i vinden (markvaxt.gdshader), underkanten står fast
            var top = new Color(Wind.GroundBend(s.Name) * Mathf.Min(1, size.Y / 40), 0, 0);
            (colors[v], colors[v + 1], colors[v + 2], colors[v + 3]) = (top, top, Colors.Black, Colors.Black);
            (indices[t], indices[t + 1], indices[t + 2], indices[t + 3], indices[t + 4], indices[t + 5]) = (v, v + 1, v + 2, v, v + 2, v + 3);
        }
        var arrays = new Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = vertices;
        arrays[(int)Mesh.ArrayType.TexUV] = uvs;
        arrays[(int)Mesh.ArrayType.Color] = colors;
        arrays[(int)Mesh.ArrayType.Index] = indices;
        var mesh = new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
        return mesh;
    }

    /// <summary>Ligger bilden platt på marken, så att den ska böja sig med den? Skuggor och pölar (lager 0), åkerns jord och näckrosorna.</summary>
    private static bool LiesFlat(GroundItem item) =>
        item.Layer == 0 || item.Sprite.Name.StartsWith("aker_") || item.Sprite.Name.StartsWith("nackros");
}
