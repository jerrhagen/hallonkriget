using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Hallonkriget.Game.View;

/// <summary>
/// Hagen eller gårdsplanen vid ett hus, som djuren ser den: var de får sätta fötterna och hur långt de når innan nosen är utanför
/// gärdsgården. Räknas ur husets bitar (husmatt.json): stängslen på sidorna lutar som husets gavel, sakerna står i vägen och huset
/// också. Allt är i världspixlar från husets nedre vänstra hörn, med y nedåt.
/// </summary>
public sealed class Yard
{
    /// <summary>Så långt från gärdsgården håller sig ett djur, och så stor är rutan i nätet av ställen att stå på.</summary>
    private const float Gap = 2, Step = 6;

    private readonly record struct Thing(float Left, float Right, float Top, float Foot);

    private readonly Rect2 _feet;
    private readonly float _left, _right;
    private readonly List<Thing> _things = new();
    private readonly List<(Vector2 Front, Vector2 Corner, float Side)> _houses = new();
    private readonly Dictionary<string, List<Vector2>> _spots = new();

    /// <summary>Så mycket går gärdsgården åt höger för varje pixel uppåt i bild. Noll där det inte finns någon.</summary>
    public float Lean { get; }

    /// <summary>feet är där fötterna får vara, wide hur bred tomten är, och taken där någon annan står.</summary>
    public Yard(HouseLook look, Rect2 feet, float wide, IEnumerable<Rect2>? taken = null)
    {
        (_feet, _left, _right) = (feet, 0, wide);
        var sides = look.Bits.Where(IsSide).ToArray();
        if (sides.Length > 0)
        {
            Lean = (sides[0].Feet[^1].X - sides[0].Feet[0].X) / (sides[0].Feet[0].Y - sides[0].Feet[^1].Y);
            foreach (var s in sides)
            {
                float at = Along(s.Feet[0]);
                if (s.Feet[0].X < wide / 2) _left = Mathf.Max(_left, at + Gap + 2);
                // Det högra stängslet skymmer marken bakom sig så högt som det är
                else _right = Mathf.Min(_right, at - Lean * (s.Feet[^1].Y - s.Place.Position.Y) - Gap);
            }
        }
        foreach (var b in look.Bits)
            if (b.IsHouse)
            {
                var front = b.Walls.Where(w => !w.Side).ToArray();
                var side = b.Walls.FirstOrDefault(w => w.Side);
                if (front.Length > 0) _houses.Add((front[0].From, front[^1].To, side.Side ? side.To.X : front[^1].To.X));
            }
            else if (b.Feet.Length > 0 && !b.IsGround && !IsSide(b)) _things.Add(new Thing(b.Place.Position.X + 3, b.Place.End.X - 3, b.Place.Position.Y, b.Feet.Max(f => f.Y) + 2));
        foreach (var r in taken ?? Array.Empty<Rect2>()) _things.Add(new Thing(r.Position.X, r.End.X, r.Position.Y, r.End.Y));
    }

    private static bool IsSide(HouseBit b) => !b.IsHouse && b.Feet.Length > 1 && Mathf.Abs(b.Feet[0].Y - b.Feet[^1].Y) > 40;

    /// <summary>Var en punkt är i sidled, mätt längs gärdsgården.</summary>
    private float Along(Vector2 at) => at.X + Lean * at.Y;

    /// <summary>Så långt utanför gärdsgården är något som når från x till y om de fötterna, eller noll.</summary>
    public float Outside(Vector2 feet, Vector2 span) => Mathf.Max(0, Mathf.Max(_left - Along(feet) - span.X, Along(feet) + span.Y - _right));

    /// <summary>Står fötterna på något som inte är mark?</summary>
    public bool OnSomething(Vector2 feet, float half)
    {
        foreach (var t in _things)
            if (feet.X + half > t.Left && feet.X - half < t.Right && feet.Y > t.Top && feet.Y < t.Foot) return true;
        foreach (var (front, corner, _) in _houses)
            if (feet.Y < front.Y + 3 && feet.X + half > front.X && Along(feet) - half < Along(corner) + 6) return true;
        return false;
    }

    /// <summary>Ryms djuret där, vänt åt det hållet, i den rörelsen?</summary>
    public bool Fits(string figure, Vector2 at, int heading, string motion)
    {
        float scale = PersonView.ScaleOf(figure);
        return _feet.HasPoint(at) && Outside(at, Klippdocka.Span(figure, motion, heading, Lean) * scale) <= 0 && !OnSomething(at, HoofsOf(figure));
    }

    /// <summary>Halva avståndet mellan fram- och bakben, från sidan.</summary>
    public static float HoofsOf(string figure) => DollLibrary.Get(figure).ShadowWidth * PersonView.ScaleOf(figure) * 0.3f;

    /// <summary>Alla ställen där djuret kan stå, åt något håll.</summary>
    public List<Vector2> Spots(string figure)
    {
        if (_spots.TryGetValue(figure, out var known)) return known;
        var found = new List<Vector2>();
        for (float y = _feet.Position.Y; y <= _feet.End.Y; y += Step)
        for (float x = _feet.Position.X; x <= _feet.End.X; x += Step)
            if (Fits(figure, new Vector2(x, y), 0, "vila") || Fits(figure, new Vector2(x, y), 4, "vila")) found.Add(new Vector2(x, y));
        return _spots[figure] = found;
    }

    /// <summary>Går det att gå raka vägen dit? Den som står fel, där någon har mjölkat den, får gå därifrån.</summary>
    public bool CanWalk(string figure, Vector2 from, Vector2 to)
    {
        int heading = Heading(to - from), steps = Mathf.Max(1, Mathf.CeilToInt(from.DistanceTo(to) / 5));
        bool inside = false;
        for (int i = 0; i <= steps; i++)
        {
            bool fits = Fits(figure, from.Lerp(to, i / (float)steps), heading, "ga");
            if (!fits && (inside || i == steps)) return false;
            inside |= fits;
        }
        return Fits(figure, to, heading, "vila");
    }

    /// <summary>Vilket av de åtta hållen en riktning är närmast, medurs från höger.</summary>
    public static int Heading(Vector2 way) => Mathf.PosMod(Mathf.RoundToInt(way.Angle() * 4 / Mathf.Pi), 8);
}
