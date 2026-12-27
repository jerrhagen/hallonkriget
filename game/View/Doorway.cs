using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Hallonkriget.Game.View;

/// <summary>
/// Dörröppningen i ett hus där någon går in eller ut. Den som är på väg över tröskeln ritas innanför: framför mörkret i öppningen men
/// bakom dörrposterna, väggen runt om och dörrbladet. Husets bild är hel, så väggen runt öppningen ritas en gång till ovanpå hen, ur
/// samma ark, så länge någon är där.
/// </summary>
public sealed partial class Doorway : Node2D
{
    /// <summary>Så långt innanför tröskeln går hen innan mörkret har tagit över.</summary>
    public const float Deep = 11;

    /// <summary>Så mycket av väggen ritas om, åt sidorna och uppåt, och luften runt dörren i delarnas ark.</summary>
    private const float Beside = 26, Above = 44, Air = 7;

    private readonly Node2D _inside = new();
    private readonly MeshInstance2D _wall;
    private readonly HouseArt _art;
    private readonly HouseStand _stand;
    private readonly HouseBit[] _pieces;
    private readonly PartSpec _door;
    private readonly Vector2 _corner, _holder;

    /// <summary>corner är husets nedre vänstra hörn i världen, och holder var nodens förälder sitter, räknat från hörnet.</summary>
    public Doorway(HouseArt art, HouseStand stand, PartSpec door, Vector2 corner, Vector2 holder)
    {
        (_art, _stand, _door, _corner, _holder) = (art, stand, door, corner, holder);
        AddChild(_inside);
        var bit = art.Look.Bits[door.Bit];
        float left = door.Pivot.X, right = left + door.Width, top = door.Place.Position.Y + Air, sill = door.Pivot.Y;
        // Remsan ovanför går en bit in under taket framför dörren, så att ingen springa blir kvar mellan dem
        float under = door.Cover is { } cover ? Mathf.Clamp(cover.At.Y + 3, top, sill) : top;
        var around = new[]
        {
            new Rect2(left - Beside, top - Above, right - left + 2 * Beside, under - top + Above),
            new Rect2(left - Beside, top, Beside, sill - top),
            new Rect2(right, top, Beside, sill - top),
        };
        _pieces = around.SelectMany(r => Cut(bit with { Goods = bit.Goods.SelectMany(p => Cut(p, r)).ToArray() }, r)).ToArray();
        AddChild(_wall = new MeshInstance2D { Texture = art.Done, Position = new Vector2(0, stand.Front) - holder });
        Redraw();
        Visible = false;

        static HouseBit[] Cut(HouseBit b, Rect2 to) => b.Place.Intersection(to) is var r && r.HasArea()
            ? new[] { b with { Sheet = new Rect2(b.Sheet.Position + r.Position - b.At, r.Size), At = r.Position } } : Array.Empty<HouseBit>();
    }

    /// <summary>Väggen runt dörren, med de varor som hänger där nu.</summary>
    public void Redraw() => HouseStand.Give(_wall, _stand.Picture(_art.Look, _pieces, _art.Done.GetSize()));

    /// <summary>Samma material som huset, så att fönstren intill är lika tända.</summary>
    public Material? Wall { set => _wall.Material = value; }

    /// <summary>Tar emot någon på tröskeln.</summary>
    public void Take(Node2D walker)
    {
        walker.GetParent()?.RemoveChild(walker);
        _inside.AddChild(walker);
        Visible = true;
    }

    /// <summary>Var en punkt på golvet innanför dörren, given på marken i världen, är i noden som hen ritas i.</summary>
    public Vector2 Spot(Vector2 ground) => new Vector2(ground.X - _corner.X, ground.Y - _corner.Y - _stand.Up(_door.Bit, _door.Pivot)) - _holder;

    /// <summary>Väggen ritas inte om när ingen är där.</summary>
    public void Rest()
    {
        if (Visible && _inside.GetChildCount() == 0) Visible = false;
    }

    /// <summary>
    /// Det som ligger framför den som är på väg mot dörren: taket över farstun eller markisen, som ritas en gång till medan dörren är
    /// öppen, och en sak som står mellan dörren och vägen (korvställningen). Var och en sorteras bland folket för sig.
    /// </summary>
    public static IEnumerable<(MeshInstance2D Node, int Bit)> InFront(HouseArt art, HouseStand stand, IEnumerable<int>? atWork = null)
    {
        foreach (int i in Apart(art).Union(atWork ?? Array.Empty<int>()))
        {
            var bit = art.Look.Bits[i];
            var foot = bit.Feet.Aggregate(Vector2.Zero, (a, b) => a + b) / bit.Feet.Length;
            yield return (Sorted(art.Done, new[] { bit }, foot.Y - stand.Ground(foot)), i);
        }
        foreach (var door in art.Parts)
        {
            if (!door.IsDoor || door.Cover is not { } cover) continue;
            var steps = art.Look.Bits[door.Bit].Step?.At.Y ?? door.Pivot.Y;
            // Taket på en farstukvist når nästan till trappan, en takfot en bit ut från väggen
            var under = new Vector2(door.Pivot.X, door.Pivot.Y + Mathf.Max(10, (steps - door.Pivot.Y) * 0.6f));
            yield return (Sorted(art.PartSheet, new[] { cover }, under.Y - stand.Ground(under)), -1);
        }

        MeshInstance2D Sorted(Texture2D sheet, HouseBit[] bits, float y)
        {
            y = Mathf.Max(y, stand.Front + 0.6f);
            var node = new MeshInstance2D { Texture = sheet, Position = new Vector2(0, y) };
            HouseStand.Give(node, stand.Picture(art.Look, bits, sheet.GetSize(), y));
            return node;
        }
    }

    /// <summary>Numren på de saker som står mellan dörren och den som kommer.</summary>
    public static int[] Apart(HouseArt art) => art.Parts.Where(p => p.IsDoor).SelectMany(p => p.InFront).Where(i => art.Look.Bits[i] is { IsHouse: false, Feet.Length: > 0 }).Distinct().ToArray();
}
