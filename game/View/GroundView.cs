using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Hallonkriget.Game.Ui;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Map;

namespace Hallonkriget.Game.View;

/// <summary>
/// Marken: en enda yta som mark.gdshader målar, och ovanpå den allt som ligger platt (tuvor, blommor,
/// stenar, skuggor). Det platta byggs i bitar om 4×4 rutor, en triangellista per bit och ark, så att
/// en hel karta är några hundra ritanrop och bara de bitar som har ändrats räknas om.
///
/// När en match öppnas räknas bara det som syns med en gång. Resten kommer lite i taget i bildrutorna efter (Fill), eller när
/// kameran når dit, precis som det som står på marken (Standing).
/// </summary>
public partial class GroundView : Node2D
{
    private const int Chunk = 4;

    /// <summary>Så många rutor utanför kartan är marken målad innan färgen slutar ojämnt mot pappret. Mer än en halv ruta är skogsmark.</summary>
    public float Painted { get; init; } = 0.45f;

    private int Margin => Mathf.CeilToInt(Painted + 1);

    private GameMap _map = null!;
    private MarkField _field = null!;
    private TerrainProps _props = null!;
    private Relief _relief = null!;
    private MeshInstance2D _painting = null!;
    private ImageTexture _heights = null!;
    private ShaderMaterial _material = null!;
    private int _cw, _ch;
    private Node2D[] _chunks = Array.Empty<Node2D>();
    private readonly ShaderMaterial _swaying = new() { Shader = Pictures.Shader("markvaxt") };

    /// <summary>Bitar som ska räknas om, en per bildruta.</summary>
    private readonly Queue<int> _waiting = new();

    /// <summary>Bitarna som ska räknas innan de syns, eller när det finns tid: när nästan allt är nytt är det för många på en gång.</summary>
    private bool[] _later = Array.Empty<bool>();
    private int _left, _next;
    private readonly List<int> _now = new();

    /// <summary>relief är kartans höjder i vyn. Den som bara visar en bild av en platt karta (menyn) lämnar den tom.</summary>
    public void Attach(GameMap map, MarkField field, TerrainProps props, Relief? relief = null)
    {
        (_map, _field, _props) = (map, field, props);
        if (relief is null) AddChild(relief = new Relief(map));
        _relief = relief;
        var material = GroundPatterns.Material();
        // Ytan som shadern målar på: ett nät som följer höjderna, lite större än kartan så att färgen kan sluta ojämnt.
        _material = material;
        var heights = _relief.HeightImage();
        _heights = ImageTexture.CreateFromImage(heights);
        Fill(material);
        AddChild(_painting = new MeshInstance2D { Name = "Malning", Material = material, Mesh = _relief.Surface(Margin) });
        if (PaintedGround.IsOn)
        {
            _painted = new PaintedGround(this, field, _relief, _painting, Margin, new Vector2I(map.Width, map.Height), heights, Fill);
            foreach (var node in _painted.Nodes) AddChild(node);
            AddChild(_painted);
        }

        _cw = (map.Width + Chunk - 1) / Chunk;
        _ch = (map.Height + Chunk - 1) / Chunk;
        _chunks = new Node2D[_cw * _ch];
        _later = new bool[_chunks.Length];
        // Ordlistorna fylls i innan trådarna börjar, så att de bara läses.
        TerrainArt.Load();
        LifeArt.Pick("grushog", 0);
        WeightTrials.Follow(this, ChooseGround);
        for (int i = 0; i < _chunks.Length; i++) AddChild(_chunks[i] = WeightTrials.AsPlant(new Node2D { Name = $"Bit_{i % _cw}_{i / _cw}" }));
    }

    private ShaderMaterial? _plain;
    private GroundCopy? _copy;

    /// <summary>På en platta kan marken målas i en mindre bild, eller med en enda färg för varje slag av mark (WeightTrials).</summary>
    private void ChooseGround()
    {
        bool half = WeightTrials.Is(WeightTrials.Trial.HalfGround);
        if (!half && _copy is not null)
        {
            _copy.QueueFree();
            _copy = null;
        }
        else if (half && _copy is null) AddChild(_copy = new GroundCopy(_painting, _material, 0.5f));
        _painting.Material = _copy?.Shown ?? (WeightTrials.Is(WeightTrials.Trial.PlainGround) ? Plain() : _material);
    }

    /// <summary>Marken i det billigaste utförandet, för att mäta med på en platta (WeightTrials). Den läser samma fält.</summary>
    private ShaderMaterial Plain()
    {
        _plain ??= new ShaderMaterial { Shader = Pictures.Shader("mark_enkel") };
        foreach (string name in new[] { "falt_a", "falt_b", "falt_c", "falt_stig", "karta", "malat" }) _plain.SetShaderParameter(name, _material.GetShaderParameter(name));
        return _plain;
    }

    /// <summary>Den målade marken (PaintedGround), när den är på.</summary>
    private PaintedGround? _painted;

    /// <summary>Allt som markens skuggare vill ha utom mönstren.</summary>
    private void Fill(ShaderMaterial material)
    {
        material.SetShaderParameter("falt_a", _field.Texture(0));
        material.SetShaderParameter("falt_b", _field.Texture(1));
        material.SetShaderParameter("falt_c", _field.Texture(2));
        material.SetShaderParameter("falt_stig", _field.Paths);
        material.SetShaderParameter("karta", new Vector2(_map.Width, _map.Height));
        material.SetShaderParameter("forskjutning", _field.Shift);
        material.SetShaderParameter("malat", Painted);
        material.SetShaderParameter("brus", Pictures.Get("res://art/terrain/mark_brus.png"));
        material.SetShaderParameter("hojd", _heights);
        Sun.Apply(material);
    }

    /// <summary>Bygger om de bitar som har en ändrad ruta, eller en ändrad granne. Är de många syns de först när Show har räknat dem.</summary>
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
        // En bit per bildruta: ett fällt träd kan röra fyra bitar, och tillsammans tar de längre tid än en bildruta har.
        // Är det många, som när kartan är ny, räknas de som syns på en gång (Show) och resten efterhand.
        int count = dirty.Count(d => d);
        for (int i = 0; i < dirty.Length; i++)
        {
            if (!dirty[i] || _later[i]) continue;
            if (count > 16)
            {
                _later[i] = true;
                _left++;
            }
            else if (!_waiting.Contains(i)) _waiting.Enqueue(i);
        }
    }

    /// <summary>Räknar de bitar som når in i bilden och fortfarande väntar. area är det som syns, i världens mått.</summary>
    public void Show(Rect2 area)
    {
        if (_left == 0) return;
        // Tuvorna och skuggorna sticker ut utanför sin ruta.
        var near = area.Grow(2 * WorldView.Tile);
        const float size = Chunk * WorldView.Tile;
        for (int i = 0; i < _chunks.Length; i++)
            if (_later[i] && near.Intersects(new Rect2(i % _cw * size, i / _cw * size, size, size))) _now.Add(i);
        BuildNow();
    }

    /// <summary>Räknar några av bitarna som väntar, en på varje kärna.</summary>
    public void Fill()
    {
        for (int tried = 0; _now.Count < Math.Min(_left, Together) && tried < _chunks.Length; tried++, _next = (_next + 1) % _chunks.Length)
            if (_later[_next]) _now.Add(_next);
        BuildNow();
    }

    private static readonly int Together = Math.Clamp(System.Environment.ProcessorCount, 1, 4);

    /// <summary>
    /// Bitarna beror inte på varandra. Det som ska ligga på dem räknas ut på alla kärnor, och bara det som lämnas till motorn
    /// görs här i tur och ordning.
    /// </summary>
    private void BuildNow()
    {
        if (_now.Count == 0) return;
        var patches = new List<Patch>[_now.Count];
        Parallel.For(0, _now.Count, i => patches[i] = Compose(_now[i]));
        for (int i = 0; i < _now.Count; i++)
        {
            Place(_now[i], patches[i]);
            _later[_now[i]] = false;
        }
        _left -= _now.Count;
        _now.Clear();
    }

    /// <summary>I den här bildrutan har simuleringen räknat ett tick. Då får bitarna vänta, men inte hur länge som helst.</summary>
    public bool Busy { get; set; }

    private int _waited, _light = -1;

    public override void _Process(double delta)
    {
        if (_light != Sun.Version)
        {
            _light = Sun.Version;
            Sun.Apply(_material);
            if (_painted is not null) foreach (var material in _painted.Lit) Sun.Apply(material);
        }
        if (Busy && _waited++ < 3) return;
        _waited = 0;
        if (_waiting.TryDequeue(out int chunk)) Place(chunk, Compose(chunk));
    }

    /// <summary>Det på en bit som ligger i samma ark, som motorn vill ha det.</summary>
    private sealed record Patch(Texture2D Texture, Vector2[] Corners, Vector2[] Uvs, Color[] Colors, int[] Triangles);

    /// <summary>Räknar ut vad som ligger på en bit. Rör ingenting i motorn, så det går att göra på vilken tråd som helst.</summary>
    private List<Patch> Compose(int index)
    {
        var items = new List<GroundItem>();
        var patches = new List<Patch>();
        int x0 = index % _cw * Chunk, y0 = index / _cw * Chunk;
        for (int y = y0; y < Math.Min(y0 + Chunk, _map.Height); y++)
        for (int x = x0; x < Math.Min(x0 + Chunk, _map.Width); x++)
            _props.AddGround(new TilePoint(x, y), items);
        // Nerifrån och upp på skärmen täcker rätt: det som står närmast ritas sist. Lika läge avgörs av x,
        // så att ordningen är densamma varje gång.
        items.Sort((a, b) => a.Layer != b.Layer ? a.Layer.CompareTo(b.Layer)
            : a.Position.Y != b.Position.Y ? a.Position.Y.CompareTo(b.Position.Y) : a.Position.X.CompareTo(b.Position.X));

        int start = 0;
        while (start < items.Count)
        {
            var texture = items[start].Sprite.Texture;
            int end = start;
            while (end < items.Count && items[end].Sprite.Texture == texture) end++;
            patches.Add(Quads(items, start, end));
            start = end;
        }
        return patches;
    }

    private void Place(int index, List<Patch> patches)
    {
        var node = _chunks[index];
        foreach (var child in node.GetChildren()) child.QueueFree();
        foreach (var patch in patches)
        {
            var arrays = new Godot.Collections.Array();
            arrays.Resize((int)Mesh.ArrayType.Max);
            arrays[(int)Mesh.ArrayType.Vertex] = patch.Corners;
            arrays[(int)Mesh.ArrayType.TexUV] = patch.Uvs;
            arrays[(int)Mesh.ArrayType.Color] = patch.Colors;
            arrays[(int)Mesh.ArrayType.Index] = patch.Triangles;
            var mesh = new ArrayMesh();
            mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
            node.AddChild(new MeshInstance2D { Mesh = mesh, Texture = patch.Texture, Material = _swaying });
        }
    }

    private static Patch Quads(List<GroundItem> items, int start, int end)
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
            var uv = new Rect2(s.Region.Position / s.Sheet, s.Region.Size / s.Sheet);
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
            if (item.Turn != 0)
                for (int k = v; k < v + 4; k++) vertices[k] = (vertices[k] - Lay.Point(item.Position)).Rotated(item.Turn) + Lay.Point(item.Position);
            uvs[v] = uv.Position;
            uvs[v + 1] = uv.Position + new Vector2(uv.Size.X, 0);
            uvs[v + 2] = uv.End;
            uvs[v + 3] = uv.Position + new Vector2(0, uv.Size.Y);
            // Överkanten rör sig i vinden (markvaxt.gdshader), underkanten står fast. Grönt är hur långt hörnet är lyft från sin plats
            // på marken, så att skuggaren vet vilken skugga det står i.
            float bend = s.Bend * Mathf.Min(1, size.Y / 40);
            for (int c = 0; c < 4; c++)
            {
                var ground = LiesFlat(item) ? at + new Vector2(c is 1 or 2 ? size.X : 0, c >= 2 ? size.Y : 0) : new Vector2(vertices[v + c].X, item.Position.Y);
                colors[v + c] = new Color(c < 2 ? bend : 0, (ground.Y - vertices[v + c].Y) / 255, 0);
            }
            (indices[t], indices[t + 1], indices[t + 2], indices[t + 3], indices[t + 4], indices[t + 5]) = (v, v + 1, v + 2, v, v + 2, v + 3);
        }
        return new Patch(items[start].Sprite.Texture, vertices, uvs, colors, indices);
    }

    /// <summary>Ligger bilden platt på marken, så att den ska böja sig med den? Skuggor och pölar (lager 0), åkerns jord och näckrosorna.</summary>
    private static bool LiesFlat(GroundItem item) =>
        item.Layer == 0 || item.Sprite.Name.StartsWith("aker_") || item.Sprite.Name.StartsWith("nackros");
}
