using System;
using System.Collections.Generic;
using Godot;
using Hallonkriget.Sim.Map;

namespace Hallonkriget.Game.View;

/// <summary>
/// Markens höjd i vyn, och det enda stället som vet hur den syns. Kartan har en höjd per hörn i rutnätet
/// (GameMap.HeightAt), och marken ritas förskjuten uppåt på skärmen med StepPixels världspixlar per steg, som
/// kullarna i ett gammalt spel sett snett uppifrån.
///
/// All annan kod i vyn räknar som förut i markens egna koordinater, där kartan är platt: en person står på
/// (x, y) och går till (x, y). Tre saker korsar gränsen till skärmen, och alla går genom den här klassen:
///
/// - Lift(punkt på marken) svarar var den syns. Det som ritar flera saker i en och samma nod (effekterna,
///   ringarna under fötterna, markeringarna) frågar här.
/// - Follow(nod) håller en nod lyft: nodens Position är kvar på marken, och bara det som skickas till
///   grafikkortet flyttas, varje bildruta. WorldView låter allt som läggs i dess lager följa med, så ingen av
///   klasserna som ritar folk, hus eller djur behöver veta om höjden. Place gör samma sak en gång, för det som
///   står still (träd, säd, stenar).
/// - Unlift(punkt på skärmen) är vägen tillbaka, för musen.
///
/// Det som står längre ner på skärmen ritas framför det som står högre upp, som förut: lagren sorteras på
/// det lyfta läget. Ytan mellan hörnen är bilinjär, så marken under ett hus som har jämnats är precis plan.
/// </summary>
public sealed partial class Relief : Node
{
    /// <summary>Så många världspixlar lyfts marken per steg höjd. En ruta är 128.</summary>
    public const float StepPixels = 6;

    private static Relief? _current;

    private readonly GameMap _map;
    private readonly int _cw, _ch;
    private float[] _lift;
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
        Read();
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
            highest = Mathf.Max(highest, _lift[y * _cw + x] = _map.HeightAt(x, y) * StepPixels);
        Highest = highest;
        return true;
    }

    // ---- Marken och skärmen ----

    /// <summary>Hur många världspixlar marken är lyft i en punkt på marken. Noll när ingen karta visas (menyns bild).</summary>
    public static float At(Vector2 ground) => _current is { } r ? r.LiftAt(ground) : 0;

    /// <summary>Var en punkt på marken syns.</summary>
    public static Vector2 Lift(Vector2 ground) => new(ground.X, ground.Y - At(ground));

    /// <summary>Var något som svävar up världspixlar över en punkt på marken syns.</summary>
    public static Vector2 Lift(Vector2 ground, float up) => new(ground.X, ground.Y - At(ground) - up);

    /// <summary>Punkten på marken som syns just här. Där en kulle skymmer det som ligger bakom gäller det som ligger närmast.</summary>
    public static Vector2 Unlift(Vector2 seen) => _current is { } r ? r.GroundAt(seen) : seen;

    /// <summary>
    /// Hur marken lutar i sidled kring en punkt, över bredden width: lyftets ändring per världspixel åt höger.
    /// Det som är brett och står på marken (en rad säd, en gärdsgård) skjuvas så mycket för att följa den.
    /// </summary>
    public static float Lean(Vector2 ground, float width) =>
        _current is { } r && width > 0 ? (r.LiftAt(ground + new Vector2(width / 2, 0)) - r.LiftAt(ground - new Vector2(width / 2, 0))) / width : 0;

    /// <summary>Rektangeln på marken som kan synas i en rektangel på skärmen: det som står i en sänka nedanför kanten lyfts inte in, men det på en kulle gör det.</summary>
    public static Rect2 Reach(Rect2 seen) => _current is { } r ? seen.GrowSide(Side.Bottom, r.Highest) : seen;

    private float LiftAt(Vector2 ground)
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
    private Vector2 GroundAt(Vector2 seen)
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

    /// <summary>Håller noden lyft efter marken under dess Position, tills den tas bort.</summary>
    public void Follow(Node2D node)
    {
        if (_known.Add(node.GetInstanceId())) _following.Add(node);
    }

    /// <summary>
    /// Ställer en nod som står still på marken: lyft efter marken under dess Position, och med lean skjuvad efter
    /// markens lutning i sidled över den bredden. Ska göras om när noden flyttas eller vrids, eller marken ändras.
    /// </summary>
    public static void Place(Node2D node, float lean = 0)
    {
        if (_current is null) return;
        var t = node.Transform;
        float up = At(t.Origin);
        if (lean > 0)
        {
            float k = Lean(t.Origin, lean);
            t.X = new Vector2(t.X.X, t.X.Y - k * t.X.X);
        }
        t.Origin = new Vector2(t.Origin.X, t.Origin.Y - up);
        RenderingServer.CanvasItemSetTransform(node.GetCanvasItem(), t);
    }

    /// <summary>Strax innan bilden ritas, när alla har flyttat sig färdigt.</summary>
    private void PlaceAll()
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
        const int split = 2;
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

    /// <summary>
    /// Höjderna som en bild åt shadern, en bildpunkt per hörn med två flyttal. Rött är höjden i steg, utjämnad över
    /// ett par rutor: höjderna är hela steg, och utan det syns varje steg som en rand i skuggningen. Grönt är hur
    /// marken kröker sig i stort: hur mycket högre punkten ligger än landskapet några rutor omkring, över noll på ett
    /// krön och under noll i en sänka. Shadern läser lutningen ur det röda och skuggar marken.
    /// </summary>
    public Image HeightImage()
    {
        var near = new float[_cw * _ch];
        for (int i = 0; i < near.Length; i++) near[i] = _lift[i] / StepPixels;
        Blur(near, 4);
        var far = (float[])near.Clone();
        Blur(far, 14);
        var both = new float[near.Length * 2];
        for (int i = 0; i < near.Length; i++) (both[i * 2], both[i * 2 + 1]) = (near[i], near[i] - far[i]);
        var data = new byte[both.Length * sizeof(float)];
        Buffer.BlockCopy(both, 0, data, 0, data.Length);
        return Image.CreateFromData(_cw, _ch, false, Image.Format.Rgf, data);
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
