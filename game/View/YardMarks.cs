using System.Collections.Generic;
using Godot;

namespace Hallonkriget.Game.View;

/// <summary>Ett handdraget kritstreck runt fotavtrycket: huset som är valt. Läget är nedre vänstra hörnet.</summary>
public partial class ChalkRing : Node2D
{
    private static readonly Color Chalk = new("f6efdc");
    private static readonly Color Ink = new(0.17f, 0.13f, 0.10f, 0.45f);

    private readonly Vector2[] _line;

    public ChalkRing(Vector2 size, int seed) => _line = Line(new Rect2(0, -size.Y, size), seed);

    /// <summary>Strecket strax utanför en ruta, med runda hörn och en hand som darrar.</summary>
    public static Vector2[] Line(Rect2 around, int seed)
    {
        const float outside = 7, corner = 22;
        var r = new TileRandom(seed, 3, 61);
        var (a, b) = (around.Position - new Vector2(outside, outside), around.End + new Vector2(outside, outside));
        var points = new List<Vector2>();
        void Corner(Vector2 centre, float from)
        {
            for (int i = 0; i <= 4; i++) points.Add(centre + Vector2.FromAngle(from + i * Mathf.Pi / 8) * corner);
        }
        Corner(new Vector2(a.X + corner, a.Y + corner), Mathf.Pi);
        Corner(new Vector2(b.X - corner, a.Y + corner), Mathf.Pi * 1.5f);
        Corner(new Vector2(b.X - corner, b.Y - corner), 0);
        Corner(new Vector2(a.X + corner, b.Y - corner), Mathf.Pi / 2);
        points.Add(points[0]);

        // Handen darrar: en punkt var tjugonde pixel, lite fel.
        var line = new List<Vector2>();
        for (int i = 0; i + 1 < points.Count; i++)
        {
            int n = Mathf.Max(1, (int)(points[i].DistanceTo(points[i + 1]) / 20));
            for (int k = 0; k < n; k++)
                line.Add(points[i].Lerp(points[i + 1], k / (float)n) + new Vector2(r.Range(-1.6f, 1.6f), r.Range(-1.6f, 1.6f)));
        }
        line.Add(line[0]);
        return line.ToArray();
    }

    public static void Stroke(CanvasItem on, Vector2[] line)
    {
        on.DrawPolyline(line, Ink, 5.5f, true);
        on.DrawPolyline(line, Chalk, 3.2f, true);
    }

    public override void _Draw() => Stroke(this, _line);
}

/// <summary>Fiendens vimpel, nerstucken vid dörren till ett hus som är taget.</summary>
public partial class TakenFlag : Node2D
{
    private readonly Color _color;

    public TakenFlag(Color color) => _color = color;

    public override void _Draw()
    {
        DrawSetTransform(Vector2.Zero, 0.06f, new Vector2(1.15f, 1.15f));
        if (DollLibrary.Part("vimpelstang") is { } pole) DrawTextureRectRegion(pole.Texture, pole.Target, pole.Region);
        if (DollLibrary.Part("vimpel") is { } cloth) DrawTextureRectRegion(cloth.Texture, cloth.Target, cloth.Region, _color);
    }
}

/// <summary>
/// Platshållaren för ett hus som ingen har ritat än: en blyertsskiss på papper, lika för alla hus.
/// Läget är framväggens fot vid fotavtryckets vänsterkant.
/// </summary>
public partial class UnpaintedHouse : Node2D
{
    private static readonly Color Paper = new("e6dcc4"), Shade = new("cfc3a8"), Roof = new("bfb29a"), Pencil = new(0.27f, 0.23f, 0.19f, 0.8f);

    private readonly float _width;
    private float _done = 1;

    public UnpaintedHouse(int tiles, float foot)
    {
        _width = tiles * WorldView.Tile;
        Position = new Vector2(0, -foot);
    }

    public void SetProgress(float done)
    {
        _done = done;
        QueueRedraw();
    }

    public override void _Draw()
    {
        float x0 = _width * 0.16f, x1 = _width * 0.76f, wall = 34 + _width * 0.17f, rise = _width * 0.26f;
        var back = new Vector2(_width * 0.12f, -_width * 0.33f);
        var left = new Vector2(x0, 0);
        var right = new Vector2(x1, 0);
        var up = new Vector2(0, -wall);
        var top = new Vector2((x0 + x1) / 2, -wall - rise);
        if (_done < 1)
        {
            // Under bygget: stolparna först, sedan takstolen.
            float post = Mathf.Min(1, _done * 2);
            foreach (var foot in new[] { left, right, right + back }) DrawLine(foot, foot + up * post, Pencil, 4, true);
            if (_done > 0.5f) DrawPolyline(new[] { left + up, top, right + up, left + up }, Pencil, 4, true);
            if (_done > 0.75f) DrawPolyline(new[] { top, top + back, right + up + back, right + up }, Pencil, 4, true);
            return;
        }
        Fill(new[] { right, right + back, right + back + up, right + up }, Shade);
        Fill(new[] { left, right, right + up, top, left + up }, Paper);
        var eave = new Vector2(8, 6);
        Fill(new[] { top, top + back, right + back + up + eave, right + up + eave }, Roof);
        Fill(new[] { top, top + back, left + back + up + new Vector2(-8, 6), left + up + new Vector2(-8, 6) }, Roof);
        float door = Mathf.Min(_width * 0.55f, x1 - 34);
        Fill(new[] { new Vector2(door - 14, 0), new Vector2(door + 14, 0), new Vector2(door + 14, -50), new Vector2(door - 14, -50) }, Shade);
    }

    private void Fill(Vector2[] shape, Color color)
    {
        DrawColoredPolygon(shape, color);
        DrawPolyline(new List<Vector2>(shape) { shape[0] }.ToArray(), Pencil, 2.2f, true);
    }
}
