using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Godot;
using Hallonkriget.Sim.Map;

namespace Hallonkriget.Game.View;

/// <summary>
/// Kartans höjder i vyn: lyftet i varje hörn, noderna som följer marken, ytan som marken målas på och höjderna som en
/// bild åt shadern. Hur en punkt på marken blir en punkt i bild står i Lay, som frågar den här klassen; ingen annan
/// behöver känna till den.
///
/// Marken ritas förskjuten uppåt på skärmen med StepPixels världspixlar per steg, som kullarna i ett gammalt spel
/// sett snett uppifrån. Ytan mellan hörnen är bilinjär, så marken under ett hus som har jämnats är precis plan.
/// Det som står längre ner på skärmen ritas framför det som står högre upp, som förut: lagren sorteras på det
/// lyfta läget.
/// </summary>
public sealed partial class Relief : Node
{
    /// <summary>Så många världspixlar lyfts marken per steg höjd. En ruta är 128.</summary>
    public const float StepPixels = 6;

    private static Relief? _current;

    private readonly GameMap _map;
    private readonly int _cw, _ch;
    private float[] _lift;

    /// <summary>Från och till vilket hörn höjden har ändrats i varje rad sedan ytan ritades om. Från är större än till där inget har hänt.</summary>
    private readonly int[] _from, _to;
    private int _seen = -1;
    private readonly List<Node2D> _following = new();
    private readonly HashSet<ulong> _known = new();

    /// <summary>Den högsta lyftningen på kartan, i världspixlar: så långt under bildens kant kan något stå och ändå synas.</summary>
    public float Highest { get; private set; }

    /// <summary>Kartans höjdversion när höjderna lästes senast. Ändras den ska marken ritas om.</summary>
    public int Version => _seen;

    public Relief(GameMap map)
    {
        Name = "Hojd";
        _map = map;
        (_cw, _ch) = (map.Width + 1, map.Height + 1);
        _lift = new float[_cw * _ch];
        (_from, _to) = (new int[_ch], new int[_ch]);
        Read();
        Array.Fill(_from, _cw);
        Array.Fill(_to, -1);
        _current = this;
    }

    public override void _EnterTree() => RenderingServer.FramePreDraw += PlaceAll;

    public override void _ExitTree()
    {
        RenderingServer.FramePreDraw -= PlaceAll;
        if (_current == this) _current = null;
    }

    /// <summary>Läser höjderna på nytt om de har ändrats. Svarar om de hade det.</summary>
    public bool Read()
    {
        if (_map.HeightVersion == _seen) return false;
        _seen = _map.HeightVersion;
        float highest = 0;
        for (int y = 0; y < _ch; y++)
        for (int x = 0; x < _cw; x++)
        {
            float lift = _map.HeightAt(x, y) * StepPixels;
            highest = Mathf.Max(highest, lift);
            if (_lift[y * _cw + x] == lift) continue;
            _lift[y * _cw + x] = lift;
            (_from[y], _to[y]) = (Math.Min(_from[y], x), Math.Max(_to[y], x));
        }
        Highest = highest;
        return true;
    }

    // ---- Marken och skärmen ----

    /// <summary>Kartan som visas just nu. Null när ingen karta visas (menyns bild): då är marken platt.</summary>
    internal static Relief? Current => _current;

    /// <summary>Hur många världspixlar marken är lyft i en punkt på marken.</summary>
    internal float LiftAt(Vector2 ground)
    {
        float x = Mathf.Clamp(ground.X / WorldView.Tile, 0, _cw - 1), y = Mathf.Clamp(ground.Y / WorldView.Tile, 0, _ch - 1);
        int ix = Math.Min((int)x, _cw - 2), iy = Math.Min((int)y, _ch - 2);
        float fx = x - ix, fy = y - iy;
        int i = iy * _cw + ix;
        float top = _lift[i] + (_lift[i + 1] - _lift[i]) * fx, low = _lift[i + _cw] + (_lift[i + _cw + 1] - _lift[i + _cw]) * fx;
        return top + (low - top) * fy;
    }

    /// <summary>
    /// Går rutorna i kolumnen söderifrån, från den lägsta punkten som alls kan synas här, och tar den första vars
    /// yta täcker punkten. Inom en ruta är lyftet rätlinjigt i höjdled, så svaret är exakt.
    /// </summary>
    internal Vector2 GroundAt(Vector2 seen)
    {
        const float tile = WorldView.Tile;
        float x = Mathf.Clamp(seen.X / tile, 0, _cw - 1);
        int ix = Math.Min((int)x, _cw - 2);
        float fx = x - ix;
        int from = Math.Clamp(Mathf.FloorToInt((seen.Y + Highest) / tile), 0, _ch - 2), to = Math.Clamp(Mathf.FloorToInt(seen.Y / tile), 0, _ch - 2);
        for (int iy = from; iy >= to; iy--)
        {
            int i = iy * _cw + ix;
            float top = _lift[i] + (_lift[i + 1] - _lift[i]) * fx, low = _lift[i + _cw] + (_lift[i + _cw + 1] - _lift[i + _cw]) * fx;
            // Rutans övre och nedre kant på skärmen.
            float a = iy * tile - top, b = (iy + 1) * tile - low;
            if (b <= a) continue;
            if (seen.Y >= a && seen.Y <= b) return new Vector2(seen.X, (iy + (seen.Y - a) / (b - a)) * tile);
        }
        // Utanför kartan, ovanför eller nedanför: marken fortsätter på kantens höjd.
        float edge = seen.Y < 0 ? LiftAt(new Vector2(seen.X, 0)) : LiftAt(new Vector2(seen.X, (_ch - 1) * tile));
        return new Vector2(seen.X, seen.Y + edge);
    }

    // ---- Noderna ----

    /// <summary>Allt som läggs i lagret följer marken, utom det som står i except (det som står still och ställs med Place).</summary>
    public void FollowChildrenOf(Node layer, Node? except = null)
    {
        foreach (var child in layer.GetChildren())
            if (child != except && child is Node2D node) Follow(node);
        layer.ChildEnteredTree += child =>
        {
            if (child != except && child is Node2D node) Follow(node);
        };
    }

    /// <summary>Håller noden lyft efter marken under dess Position, tills den tas bort. Den som ritar hela kartan själv lämnas ifred.</summary>
    public void Follow(Node2D node)
    {
        if (node is Lay.IDrawsWholeMap) return;
        if (_known.Add(node.GetInstanceId())) _following.Add(node);
    }

    /// <summary>Ställer en nod som står still (Lay.Stand): lyft efter marken under dess Position, och skjuvad efter lutningen över bredden lean.</summary>
    internal void Place(Node2D node, float lean)
    {
        var t = node.Transform;
        float up = LiftAt(t.Origin);
        if (lean > 0)
        {
            float k = (LiftAt(t.Origin + new Vector2(lean / 2, 0)) - LiftAt(t.Origin - new Vector2(lean / 2, 0))) / lean;
            t.X = new Vector2(t.X.X, t.X.Y - k * t.X.X);
        }
        t.Origin = new Vector2(t.Origin.X, t.Origin.Y - up);
        RenderingServer.CanvasItemSetTransform(node.GetCanvasItem(), t);
    }

    /// <summary>Strax innan bilden ritas, när alla har flyttat sig färdigt. Mätaren anropar den själv när den inte ritar.</summary>
    internal void PlaceAll()
    {
        for (int i = _following.Count - 1; i >= 0; i--)
        {
            var node = _following[i];
            if (!IsInstanceValid(node) || node.IsQueuedForDeletion())
            {
                _following.RemoveAt(i);
                continue;
            }
            var t = node.Transform;
            t.Origin = new Vector2(t.Origin.X, t.Origin.Y - LiftAt(t.Origin));
            RenderingServer.CanvasItemSetTransform(node.GetCanvasItem(), t);
        }
        if (_known.Count > _following.Count * 2 + 64)
        {
            _known.Clear();
            foreach (var node in _following) _known.Add(node.GetInstanceId());
        }
    }

    // ---- Ytan ----

    /// <summary>
    /// Markens yta som ett nät: varje ruta delad i fyra, så att nätet följer den bilinjära ytan på en bildpunkt när.
    /// Hörnens läge är lyft; UV är läget på marken i rutor, som shadern målar efter. margin rutor utanför kartan
    /// fortsätter marken på kantens höjd, så att målningen kan sluta ojämnt mot pappret.
    /// </summary>
    public ArrayMesh Surface(int margin)
    {
        const int split = Split;
        int w = (_map.Width + 2 * margin) * split + 1, h = (_map.Height + 2 * margin) * split + 1;
        var vertices = new Vector2[w * h];
        var uvs = new Vector2[w * h];
        for (int y = 0; y < h; y++)
        for (int x = 0; x < w; x++)
        {
            var tile = new Vector2((float)x / split - margin, (float)y / split - margin);
            var ground = tile * WorldView.Tile;
            vertices[y * w + x] = new Vector2(ground.X, ground.Y - LiftAt(ground));
            uvs[y * w + x] = tile;
        }
        var indices = new int[(w - 1) * (h - 1) * 6];
        int n = 0;
        for (int y = 0; y < h - 1; y++)
        for (int x = 0; x < w - 1; x++)
        {
            int i = y * w + x;
            (indices[n], indices[n + 1], indices[n + 2], indices[n + 3], indices[n + 4], indices[n + 5]) = (i, i + 1, i + w + 1, i, i + w + 1, i + w);
            n += 6;
        }
        var arrays = new Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = vertices;
        arrays[(int)Mesh.ArrayType.TexUV] = uvs;
        arrays[(int)Mesh.ArrayType.Index] = indices;
        var mesh = new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
        return mesh;
    }

    /// <summary>I så många delar delas varje ruta åt varje håll i nätet.</summary>
    private const int Split = 2;

    /// <summary>
    /// Flyttar de punkter i ytan som hör till hörnen som har ändrats. Ett bygge jämnar en handfull rutor fyra gånger, och
    /// att göra om nätet för hela kartan tog tio millisekunder varje gång.
    /// </summary>
    public void Reshape(ArrayMesh surface, int margin)
    {
        int w = (_map.Width + 2 * margin) * Split + 1, h = (_map.Height + 2 * margin) * Split + 1;
        for (int y = 0; y < h; y++)
        {
            // Punkten ligger mellan två rader av hörn. Utanför kartan fortsätter marken på kantens höjd.
            float row = (float)y / Split - margin;
            int above = Math.Clamp((int)MathF.Floor(row), 0, _ch - 1), below = Math.Clamp((int)MathF.Ceiling(row), 0, _ch - 1);
            int from = Math.Min(_from[above], _from[below]), to = Math.Max(_to[above], _to[below]);
            if (from > to) continue;
            int x0 = from == 0 ? 0 : (from - 1 + margin) * Split, x1 = to == _cw - 1 ? w - 1 : (to + 1 + margin) * Split;
            var points = new Vector2[x1 - x0 + 1];
            for (int x = x0; x <= x1; x++)
            {
                var ground = new Vector2((float)x / Split - margin, row) * WorldView.Tile;
                points[x - x0] = new Vector2(ground.X, ground.Y - LiftAt(ground));
            }
            var bytes = MemoryMarshal.AsBytes(points.AsSpan());
            surface.SurfaceUpdateVertexRegion(0, (y * w + x0) * (bytes.Length / points.Length), bytes.ToArray());
        }
        Array.Fill(_from, _cw);
        Array.Fill(_to, -1);
    }

    /// <summary>
    /// Marken som en bild åt shadern, en bildpunkt per hörn. Rött och grönt är hur marken lutar åt höger och nedåt på
    /// kartan, i steg per ruta. Blått är hur den kröker sig i stort: hur mycket högre punkten ligger än landskapet några
    /// rutor omkring, över noll på ett krön och under noll i en sänka. Alfa är höjden i steg. Allt är utjämnat över ett par
    /// rutor: höjderna är hela steg, och utan det syns varje steg som en rand i skuggningen.
    ///
    /// Lutningen räknas ut här och inte i shadern. Där kostade den tjugo uppslag i varje bildpunkt, nu är det fyra för allt.
    /// </summary>
    public Image HeightImage()
    {
        var near = new float[_cw * _ch];
        for (int i = 0; i < near.Length; i++) near[i] = _lift[i] / StepPixels;
        Blur(near, 1);
        var far = (float[])near.Clone();
        Blur(far, 10);
        var shape = new Half[near.Length * 4];
        for (int y = 0; y < _ch; y++)
        for (int x = 0; x < _cw; x++)
        {
            int i = y * _cw + x;
            shape[i * 4] = (Half)((near[y * _cw + Math.Min(x + 1, _cw - 1)] - near[y * _cw + Math.Max(x - 1, 0)]) / 2);
            shape[i * 4 + 1] = (Half)((near[Math.Min(y + 1, _ch - 1) * _cw + x] - near[Math.Max(y - 1, 0) * _cw + x]) / 2);
            shape[i * 4 + 2] = (Half)(near[i] - far[i]);
            shape[i * 4 + 3] = (Half)near[i];
        }
        return Image.CreateFromData(_cw, _ch, false, Image.Format.Rgbah, MemoryMarshal.AsBytes(shape.AsSpan()).ToArray());
    }

    /// <summary>Jämnar ut med vikterna 1, 2, 1 åt varje håll, passes varv. Fyra varv är ungefär en och en halv ruta.</summary>
    private void Blur(float[] a, int passes)
    {
        var b = new float[a.Length];
        for (int pass = 0; pass < passes; pass++)
        {
            for (int y = 0; y < _ch; y++)
            for (int x = 0; x < _cw; x++)
                b[y * _cw + x] = (a[y * _cw + Math.Max(x - 1, 0)] + 2 * a[y * _cw + x] + a[y * _cw + Math.Min(x + 1, _cw - 1)]) / 4;
            for (int y = 0; y < _ch; y++)
            for (int x = 0; x < _cw; x++)
                a[y * _cw + x] = (b[Math.Max(y - 1, 0) * _cw + x] + 2 * b[y * _cw + x] + b[Math.Min(y + 1, _ch - 1) * _cw + x]) / 4;
        }
    }
}
