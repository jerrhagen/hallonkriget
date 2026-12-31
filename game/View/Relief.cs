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
/// sett snett uppifrån. Ytan mellan hörnen är bilinjär. Det är marken som den låg innan någon grävde (NaturalHeightAt):
/// simuleringen jämnar den under ett hus, men i bild är det huset som får en grund (HouseStand), så höjderna ändras aldrig.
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
    private readonly float[] _lift;

    /// <summary>Noden, var dess förälder står och dess rityta, som är densamma så länge noden finns.</summary>
    private readonly List<(Node2D Node, Vector2 From, Rid Item)> _following = new();
    private readonly HashSet<ulong> _known = new();

    /// <summary>Den högsta lyftningen på kartan, i världspixlar: så långt under bildens kant kan något stå och ändå synas.</summary>
    public float Highest { get; }

    public Relief(GameMap map)
    {
        Name = "Hojd";
        _map = map;
        (_cw, _ch) = (map.Width + 1, map.Height + 1);
        _lift = new float[_cw * _ch];
        for (int y = 0; y < _ch; y++)
        for (int x = 0; x < _cw; x++) Highest = Mathf.Max(Highest, _lift[y * _cw + x] = map.NaturalHeightAt(x, y) * StepPixels);
        _current = this;
    }

    public override void _EnterTree() => RenderingServer.FramePreDraw += PlaceAll;

    public override void _ExitTree()
    {
        RenderingServer.FramePreDraw -= PlaceAll;
        if (_current == this) _current = null;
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
    public void Follow(Node2D node) => Follow(node, Vector2.Zero);

    /// <summary>from är var nodens förälder står på marken.</summary>
    internal void Follow(Node2D node, Vector2 from)
    {
        if (node is Lay.ILiftsItself) return;
        if (_known.Add(node.GetInstanceId())) _following.Add((node, from, node.GetCanvasItem()));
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

    /// <summary>
    /// Strax innan bilden ritas, när alla har flyttat sig färdigt. Mätaren anropar den själv när den inte ritar. Den som är gömd, själv
    /// eller med sitt hus, ritas inte och ställs först när den syns igen: sent i en match är det de flesta, och varje fråga till motorn kostar.
    /// </summary>
    private void PlaceAll()
    {
        for (int i = _following.Count - 1; i >= 0; i--)
        {
            var (node, from, item) = _following[i];
            if (!IsInstanceValid(node))
            {
                _following.RemoveAt(i);
                continue;
            }
            // Den som är långt utanför bilden ställs dit när hen kommer in i den, och den som är gömd när den syns igen.
            if (node is PersonView { IsFar: true } || !node.IsVisibleInTree()) continue;
            var t = node.Transform;
            t.Origin = new Vector2(t.Origin.X, t.Origin.Y - LiftAt(from + t.Origin));
            RenderingServer.CanvasItemSetTransform(item, t);
        }
        if (_known.Count > _following.Count * 2 + 64)
        {
            _known.Clear();
            foreach (var (node, _, _) in _following) _known.Add(node.GetInstanceId());
        }
    }

    // ---- Ytan ----

    /// <summary>
    /// Markens yta som ett nät: varje ruta delad i fyra, så att nätet följer den bilinjära ytan på en bildpunkt när.
    /// Hörnens läge är lyft; UV är läget på marken i rutor, som shadern målar efter. margin rutor utanför kartan
    /// fortsätter marken på kantens höjd, så att målningen kan sluta ojämnt mot pappret.
    /// </summary>
    public ArrayMesh Surface(int margin) => SurfaceOf(margin, new Rect2I(0, 0, (_map.Width + 2 * margin) * Split, (_map.Height + 2 * margin) * Split))!;

    /// <summary>
    /// En del av samma yta: de fyrkanter i nätet som ligger i part och som only säger ja till (x och y i halva rutor från ytans hörn).
    /// Hörnen är desamma på bråket när, så delarna passar ihop och målas som om de var hela. Null om det inte blev någon.
    /// </summary>
    public ArrayMesh? SurfaceOf(int margin, Rect2I part, Func<int, int, bool>? only = null)
    {
        const int split = Split;
        int w = part.Size.X + 1, h = part.Size.Y + 1;
        var vertices = new Vector2[w * h];
        var uvs = new Vector2[w * h];
        for (int y = 0; y < h; y++)
        for (int x = 0; x < w; x++)
        {
            var tile = new Vector2((float)(part.Position.X + x) / split - margin, (float)(part.Position.Y + y) / split - margin);
            var ground = tile * WorldView.Tile;
            vertices[y * w + x] = new Vector2(ground.X, ground.Y - LiftAt(ground));
            uvs[y * w + x] = tile;
        }
        var indices = new int[(w - 1) * (h - 1) * 6];
        int n = 0;
        for (int y = 0; y < h - 1; y++)
        for (int x = 0; x < w - 1; x++)
        {
            if (only is not null && !only(part.Position.X + x, part.Position.Y + y)) continue;
            int i = y * w + x;
            (indices[n], indices[n + 1], indices[n + 2], indices[n + 3], indices[n + 4], indices[n + 5]) = (i, i + 1, i + w + 1, i, i + w + 1, i + w);
            n += 6;
        }
        if (n == 0) return null;
        if (n < indices.Length) Array.Resize(ref indices, n);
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
    public const int Split = 2;

    /// <summary>Hur mycket marken är lyft som minst och som mest i en rektangel av rutor, i världspixlar.</summary>
    internal (float Least, float Most) LiftIn(Rect2 tiles)
    {
        int x0 = Math.Clamp(Mathf.FloorToInt(tiles.Position.X), 0, _cw - 1), x1 = Math.Clamp(Mathf.CeilToInt(tiles.End.X), 0, _cw - 1);
        int y0 = Math.Clamp(Mathf.FloorToInt(tiles.Position.Y), 0, _ch - 1), y1 = Math.Clamp(Mathf.CeilToInt(tiles.End.Y), 0, _ch - 1);
        (float least, float most) = (float.MaxValue, 0);
        for (int y = y0; y <= y1; y++)
        for (int x = x0; x <= x1; x++) (least, most) = (Mathf.Min(least, _lift[y * _cw + x]), Mathf.Max(most, _lift[y * _cw + x]));
        return (least, most);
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

    /// <summary>
    /// HeightImage i fine punkter per ruta, redan utjämnad som hojd_i i mark.gdshader gör det, och margin rutor utanför kartan med. Mellan
    /// punkterna är kurvan så gott som rak, så ett uppslag ger samma svar som de fyra. height är bilden från HeightImage.
    /// </summary>
    public Image FineHeightImage(Image height, int fine, int margin)
    {
        var from = MemoryMarshal.Cast<byte, Half>(height.GetData()).ToArray();
        int w = (_map.Width + 2 * margin) * fine, h = (_map.Height + 2 * margin) * fine;
        // Först i sidled för varje rad i den grova bilden, och sedan i höjdled.
        var rows = new float[w * _ch * 4];
        var (at, weight) = Spline(w, _cw);
        for (int y = 0; y < _ch; y++)
        for (int x = 0; x < w; x++)
        for (int k = 0; k < 4; k++)
        for (int c = 0; c < 4; c++) rows[(y * w + x) * 4 + c] += weight[x * 4 + k] * (float)from[(y * _cw + at[x * 4 + k]) * 4 + c];
        var to = new Half[w * h * 4];
        (at, weight) = Spline(h, _ch);
        for (int y = 0; y < h; y++)
        for (int i = 0; i < w * 4; i++)
        {
            float sum = 0;
            for (int k = 0; k < 4; k++) sum += weight[y * 4 + k] * rows[at[y * 4 + k] * w * 4 + i];
            to[y * w * 4 + i] = (Half)sum;
        }
        return Image.CreateFromData(w, h, false, Image.Format.Rgbah, MemoryMarshal.AsBytes(to.AsSpan()).ToArray());

        // För varje fin punkt: vilka fyra hörn den vägs ihop av och hur mycket de väger
        (int[] At, float[] Weight) Spline(int count, int corners)
        {
            var (indices, weights) = (new int[count * 4], new float[count * 4]);
            for (int i = 0; i < count; i++)
            {
                float p = (i + 0.5f) / fine - margin;
                int whole = Mathf.FloorToInt(p);
                float f = p - whole, f2 = f * f, f3 = f2 * f;
                float w0 = (1 - 3 * f + 3 * f2 - f3) / 6, w1 = (4 - 6 * f2 + 3 * f3) / 6, w3 = f3 / 6;
                (weights[i * 4], weights[i * 4 + 1], weights[i * 4 + 2], weights[i * 4 + 3]) = (w0, w1, 1 - w0 - w1 - w3, w3);
                for (int k = 0; k < 4; k++) indices[i * 4 + k] = Math.Clamp(whole - 1 + k, 0, corners - 1);
            }
            return (indices, weights);
        }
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
