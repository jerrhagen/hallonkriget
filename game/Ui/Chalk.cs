using System;
using System.Collections.Generic;
using Godot;
using Hallonkriget.Game.View;
using Hallonkriget.Sim.Map;

namespace Hallonkriget.Game.Ui;

/// <summary>
/// Hjälpen på marken ritas som någon på gården skulle ha gjort det: krita på gräset, och pinnar med snöre emellan, som
/// när ett hus stakas ut. Strecken darrar men ligger still, för allt darr räknas ur platsen.
///
/// Line, Cross, String och Peg ritar där de blir tillsagda, i bilden: den som anropar lyfter punkterna med Lay.Point.
/// Around och Circle får rutor och en punkt på marken och lyfter själva, ruta för ruta, så att strecket följer backen.
/// </summary>
public static class Chalk
{
    private const int T = WorldView.Tile;

    public static readonly Color White = new("f6efdc");
    public static readonly Color Red = new("d2543c");
    public static readonly Color Green = new("b9cf7c");
    private static readonly Color Ink = new(0.17f, 0.13f, 0.10f);

    /// <summary>Ett kritstreck mellan två punkter. dashed: bara vartannat stycke, för det som är en gräns och inget hinder.</summary>
    public static void Line(CanvasItem on, Vector2 a, Vector2 b, Color color, float thick = 5, bool dashed = false)
    {
        int n = Mathf.Max(2, Mathf.RoundToInt(a.DistanceTo(b) / 15));
        var side = (b - a).Orthogonal().Normalized();
        var r = new TileRandom(Mathf.RoundToInt(a.X + b.X), Mathf.RoundToInt(a.Y + b.Y), 81);
        var points = new Vector2[n + 1];
        for (int i = 0; i <= n; i++) points[i] = a.Lerp(b, i / (float)n) + (i == 0 || i == n ? Vector2.Zero : side * r.Range(-2.2f, 2.2f));
        for (int i = 0; i < n; i++)
        {
            if (dashed && i % 4 >= 2) continue;
            on.DrawLine(points[i] + new Vector2(1, 1.6f), points[i + 1] + new Vector2(1, 1.6f), new Color(Ink, 0.38f * color.A), thick + 1.6f, true);
        }
        for (int i = 0; i < n; i++)
        {
            if (dashed && i % 4 >= 2) continue;
            // Kritan tar olika bra: strecket blir smalare och tunnare här och där
            float press = r.Range(0.62f, 1);
            on.DrawLine(points[i], points[i + 1], new Color(color, color.A * (0.62f + 0.38f * press)), thick * press, true);
        }
    }

    /// <summary>Ett kryss: här går det inte.</summary>
    public static void Cross(CanvasItem on, Vector2 at, Color color, float reach = 34)
    {
        Line(on, at + new Vector2(-reach, -reach * 0.72f), at + new Vector2(reach, reach * 0.78f), color, 9);
        Line(on, at + new Vector2(reach * 0.94f, -reach * 0.8f), at + new Vector2(-reach * 0.96f, reach * 0.7f), color, 9);
    }

    /// <summary>Strecket runt en samling rutor, bara i ytterkanten.</summary>
    public static void Around(CanvasItem on, IReadOnlyCollection<TilePoint> tiles, Color color, float thick = 5, bool dashed = false)
    {
        var inside = tiles as HashSet<TilePoint> ?? new HashSet<TilePoint>(tiles);
        foreach (var p in inside)
        {
            if (!inside.Contains(new TilePoint(p.X, p.Y - 1))) Line(on, Corner(p.X, p.Y), Corner(p.X + 1, p.Y), color, thick, dashed);
            if (!inside.Contains(new TilePoint(p.X, p.Y + 1))) Line(on, Corner(p.X, p.Y + 1), Corner(p.X + 1, p.Y + 1), color, thick, dashed);
            if (!inside.Contains(new TilePoint(p.X - 1, p.Y))) Line(on, Corner(p.X, p.Y), Corner(p.X, p.Y + 1), color, thick, dashed);
            if (!inside.Contains(new TilePoint(p.X + 1, p.Y))) Line(on, Corner(p.X + 1, p.Y), Corner(p.X + 1, p.Y + 1), color, thick, dashed);
        }
    }

    /// <summary>Rutornas hörn, lite fel: samma hörn för alla streck som möts där.</summary>
    private static Vector2 Corner(int x, int y)
    {
        var r = new TileRandom(x, y, 82);
        return Lay.Point(new Vector2(x * T + r.Range(-5, 5), y * T + r.Range(-5, 5)));
    }

    /// <summary>En streckad cirkel på marken kring middle: så långt når det. Den följer marken över kullarna (Lay).</summary>
    public static void Circle(CanvasItem on, Vector2 middle, float radius, Color color, float thick = 5)
    {
        int n = Mathf.Max(24, Mathf.RoundToInt(radius * Mathf.Tau / 34));
        Vector2 At(int i)
        {
            float angle = Mathf.Tau * i / n;
            return Lay.Point(middle + Vector2.FromAngle(angle) * (radius + 3 * Mathf.Sin(angle * 7 + 1)));
        }
        for (int i = 0; i < n; i += 2) Line(on, At(i), At(i + 1), color, thick);
    }

    /// <summary>Ett snöre mellan två pinnar. Det hänger lite.</summary>
    public static void String(CanvasItem on, Vector2 a, Vector2 b, float alpha = 1)
    {
        const int n = 8;
        var line = new Vector2[n + 1];
        for (int i = 0; i <= n; i++)
        {
            float t = i / (float)n;
            line[i] = a.Lerp(b, t) + new Vector2(0, 7 * 4 * t * (1 - t));
        }
        on.DrawPolyline(line, new Color(Ink, 0.55f * alpha), 4.2f, true);
        on.DrawPolyline(line, new Color(White, alpha), 2.4f, true);
    }

    /// <summary>En pinne med vitt band, foten i at. Samma bild som marken får när en stig är planerad.</summary>
    public static void Peg(CanvasItem on, Vector2 at, int look, float alpha = 1)
    {
        var s = TerrainArt.Pick("pinne", (look & 1) * 0.6f);
        on.DrawTextureRectRegion(s.Texture, new Rect2(at - s.Foot, s.Size), s.Region, new Color(1, 1, 1, alpha));
    }
}
