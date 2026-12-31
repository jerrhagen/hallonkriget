using System;
using Godot;

namespace Hallonkriget.Game.Ui;

/// <summary>
/// Prickar, streck och linjer som ritas i ett enda svep. Motorn gör annars minst två ritanrop av varje mjuk cirkel, och på
/// minikartan med alla hus och soldater blev det fler än för hela gården. Kanterna är lika mjuka som motorns egna
/// (DrawCircle, DrawLine och DrawPolyline med antialiased).
///
///     var ink = new InkBatch();
///     ink.Disc(at, 2, color);
///     ink.Show(on);            // i on:s _Draw, sedan är den tom igen
/// </summary>
public sealed class InkBatch
{
    /// <summary>Motorns mjuka kant utanför formen, i gränssnittets mått. Det som är smalare än en enhet får en smalare.</summary>
    private const float Soft = 1.25f;

    // Fält som återanvänds, för minikartan ritas om tio gånger i sekunden. Motorn får bara så mycket av dem som är ritat.
    private Vector2[] _points = new Vector2[64];
    private Color[] _colors = new Color[64];
    private int[] _corners = new int[384];
    private int _pointCount, _cornerCount;

    /// <summary>Det som läggs till nu ritas så här stort kring den punkten. En skala på ett är som vanligt.</summary>
    public (Vector2 About, float Scale) Grown { get; set; } = (Vector2.Zero, 1);

    private static float Edge(float width) => width < 1 ? Soft * width : Soft;

    private int Point(Vector2 at, Color color)
    {
        if (_pointCount == _points.Length)
        {
            Array.Resize(ref _points, _pointCount * 2);
            Array.Resize(ref _colors, _pointCount * 2);
        }
        (_points[_pointCount], _colors[_pointCount]) = (Grown.Scale == 1 ? at : Grown.About + (at - Grown.About) * Grown.Scale, color);
        return _pointCount++;
    }

    private void Triangle(int a, int b, int c)
    {
        if (_cornerCount + 3 > _corners.Length) Array.Resize(ref _corners, _corners.Length * 2);
        _corners[_cornerCount++] = a;
        _corners[_cornerCount++] = b;
        _corners[_cornerCount++] = c;
    }

    private void Quad(int a, int b, int c, int d)
    {
        Triangle(a, b, c);
        Triangle(a, c, d);
    }

    /// <summary>Hållen runt en cirkel med så många hörn. Minikartan har hundratals prickar, och de har bara ett par storlekar.</summary>
    private static readonly Vector2[]?[] Rounds = new Vector2[MostSides + 1][];
    private const int MostSides = 48;

    private static Vector2[] Round(int sides)
    {
        var round = new Vector2[sides];
        for (int i = 0; i < sides; i++) round[i] = Vector2.FromAngle(i * Mathf.Tau / sides);
        return round;
    }

    /// <summary>En fylld cirkel.</summary>
    public void Disc(Vector2 at, float radius, Color color)
    {
        // På minikartan är de några punkter stora. Fler hörn än så syns inte.
        int sides = Mathf.Clamp((int)(radius * 5) + 10, 12, MostSides);
        var clear = new Color(color, 0);
        float outer = radius + Edge(radius);
        int middle = Point(at, color), first = middle + 1;
        var round = Rounds[sides] ??= Round(sides);
        for (int i = 0; i < sides; i++)
        {
            var way = round[i];
            Point(at + way * radius, color);
            Point(at + way * outer, clear);
        }
        for (int i = 0; i < sides; i++)
        {
            int a = first + i * 2, b = first + (i + 1) % sides * 2;
            Triangle(middle, a, b);
            Quad(a, a + 1, b + 1, b);
        }
    }

    /// <summary>En cirkel som bara är en linje.</summary>
    public void Ring(Vector2 at, float radius, int sides, Color color, float width)
    {
        Span<Vector2> points = stackalloc Vector2[sides + 1];
        for (int i = 0; i <= sides; i++) points[i] = at + Vector2.FromAngle(i % sides * Mathf.Tau / sides) * radius;
        Line(points, color, width);
    }

    public void Line(Vector2 from, Vector2 to, Color color, float width) => Line(stackalloc[] { from, to }, color, width);

    /// <summary>En streckad linje som börjar och slutar med ett streck: luckorna är lika långa som strecken, ungefär dash.</summary>
    public void Dashes(Vector2 from, Vector2 to, Color color, float width, float dash)
    {
        int count = Mathf.Max(1, (int)(from.DistanceTo(to) / dash) / 2 * 2 + 1);
        var step = (to - from) / count;
        for (int i = 0; i < count; i += 2) Line(from + step * i, from + step * (i + 1), color, width);
    }

    /// <summary>En linje genom punkterna. Slutar den där den började är den sluten.</summary>
    public void Line(ReadOnlySpan<Vector2> points, Color color, float width)
    {
        int n = points.Length;
        if (n < 2) return;
        bool closed = n > 2 && points[0].IsEqualApprox(points[^1]);
        float half = width / 2, edge = Edge(width);
        var clear = new Color(color, 0);
        int first = _pointCount;
        var start = (points[1] - points[0]).Normalized();
        if (!closed) Across(points[0] - start * edge, start.Orthogonal(), clear);
        int along = _pointCount;
        for (int i = 0; i < n; i++)
        {
            var before = i > 0 ? points[i] - points[i - 1] : closed ? points[0] - points[n - 2] : points[1] - points[0];
            var after = i < n - 1 ? points[i + 1] - points[i] : closed ? points[1] - points[0] : before;
            Vector2 a = before.Normalized().Orthogonal(), b = after.Normalized().Orthogonal(), side = (a + b).Normalized();
            if (side == Vector2.Zero) side = a;
            // Längre i ett hörn, så att linjen är lika bred genom det, men inte hur långt som helst i ett vasst.
            side *= 1 / Mathf.Max(0.35f, side.Dot(a));
            Across(points[i], side, color);
        }
        for (int i = 0; i < n - 1; i++) Strip(along + i * 4, along + (i + 1) * 4);
        if (!closed)
        {
            // En mjuk kant också i ändarna.
            Strip(first, along);
            var end = (points[^1] - points[^2]).Normalized();
            Across(points[^1] + end * edge, end.Orthogonal(), clear);
            Strip(along + (n - 1) * 4, _pointCount - 4);
        }

        void Across(Vector2 at, Vector2 side, Color tone)
        {
            Point(at + side * (half + edge), clear);
            Point(at + side * half, tone);
            Point(at - side * half, tone);
            Point(at - side * (half + edge), clear);
        }
        void Strip(int a, int b)
        {
            for (int k = 0; k < 3; k++) Quad(a + k, a + k + 1, b + k + 1, b + k);
        }
    }

    // ---- Precis som motorn ----
    //
    // Motorns egna linjer, hörn för hörn, så att det som byter till ett svep blir likadant i varje punkt.

    /// <summary>Motorns DrawLine med antialiased.</summary>
    public void Stroke(Vector2 from, Vector2 to, Color color, float width)
    {
        color = new Color(Short(color.R), Short(color.G), Short(color.B), Short(color.A));
        var clear = new Color(color, 0);
        Vector2 side = (from - to).Orthogonal().Normalized(), t = side * width * 0.5f, soft = side * Edge(width), end = (from - to).Normalized() * Edge(width);
        int first = _pointCount;
        Point(from + t, color);
        Point(from - t, color);
        Point(to - t, color);
        Point(to + t, color);
        Point(from + t + soft + end, clear);
        Point(from - t - soft + end, clear);
        Point(to - t - soft - end, clear);
        Point(to + t + soft - end, clear);
        Quad(first, first + 1, first + 2, first + 3);
        Quad(first, first + 4, first + 7, first + 3);
        Quad(first + 1, first + 5, first + 6, first + 2);
        Quad(first, first + 4, first + 5, first + 1);
        Quad(first + 3, first + 7, first + 6, first + 2);

        // Så exakt har motorn färgen på en linje: sexton bitar, och resten av talet borta.
        static float Short(float x) => BitConverter.Int32BitsToSingle(BitConverter.SingleToInt32Bits(x) & ~0x1fff);
    }

    /// <summary>Motorns DrawPolyline med antialiased, för en linje som inte är sluten.</summary>
    public void Chain(Vector2[] points, Color color, float width)
    {
        var clear = new Color(color, 0);
        float edge = Edge(width);
        int n = points.Length, first = _pointCount;
        var before = (points[1] - points[0]).Normalized();
        for (int i = 0; i < n; i++)
        {
            var way = i == n - 1 ? before : (points[i + 1] - points[i]).Normalized();
            // Mitt emellan de två bitarna, och längre i ett hörn
            var side = (before - way).Normalized();
            if (side.IsZeroApprox()) side = way.Orthogonal();
            else side *= Mathf.Clamp(1 / Mathf.Sin(Mathf.Atan2(side.Cross(before), side.Dot(before))), -3, 3);
            Vector2 half = side * (width * 0.5f), soft = side * edge, end = i == 0 ? -way * edge : i == n - 1 ? way * edge : Vector2.Zero;
            Point(points[i] + half, color);
            Point(points[i] - half, color);
            Point(points[i] + half + soft + end, clear);
            Point(points[i] - half - soft + end, clear);
            before = way;
        }
        Strip(0, 1);
        Strip(0, 2);
        Strip(1, 3);
        foreach (int i in stackalloc[] { first, first + (n - 1) * 4 })
        {
            Triangle(i + 2, i, i + 3);
            Triangle(i, i + 1, i + 3);
        }

        void Strip(int a, int b)
        {
            for (int i = first; i < first + (n - 1) * 4; i += 4)
            {
                Triangle(i + a, i + b, i + 4 + a);
                Triangle(i + b, i + 4 + a, i + 4 + b);
            }
        }
    }

    /// <summary>En trekant eller en annan form utan bukter, med skarp kant.</summary>
    public void Shape(ReadOnlySpan<Vector2> points, Color color)
    {
        int first = _pointCount;
        foreach (var p in points) Point(p, color);
        for (int i = 2; i < points.Length; i++) Triangle(first, first + i - 1, first + i);
    }

    /// <summary>Ritar allt på on, som måste vara mitt i sin _Draw, och börjar om från början.</summary>
    public void Show(CanvasItem on) => Leave(on.GetCanvasItem());

    /// <summary>
    /// Det ritade som en form, och börjar om från början. För det som ska synas på många ställen på en gång: motorn har kvar hörnen, och
    /// ett svep får den på nytt i varje bildruta.
    /// </summary>
    public ArrayMesh Form()
    {
        var arrays = new Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = _points[.._pointCount];
        arrays[(int)Mesh.ArrayType.Color] = _colors[.._pointCount];
        arrays[(int)Mesh.ArrayType.Index] = _corners[.._cornerCount];
        var form = new ArrayMesh();
        form.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
        _pointCount = _cornerCount = 0;
        return form;
    }

    /// <summary>Lägger allt på en rityta, också en som får ligga kvar, och börjar om från början.</summary>
    public void Leave(Rid item)
    {
        if (_cornerCount > 0)
            RenderingServer.CanvasItemAddTriangleArray(item, new ReadOnlySpan<int>(_corners, 0, _cornerCount), new ReadOnlySpan<Vector2>(_points, 0, _pointCount), new ReadOnlySpan<Color>(_colors, 0, _pointCount),
                default, default, default, default, -1);
        _pointCount = _cornerCount = 0;
    }
}
