using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Hallonkriget.Game.View;

/// <summary>Ett hus som inte finns än, ritat i någon annans lager: det man håller i och ska ställa ut. Det står på marken som det färdiga huset gör, och där finns inga varor än.</summary>
public sealed class HouseGhost
{
    private readonly HouseArt _art;
    private readonly HouseStand _stand;
    private readonly Vector2 _corner;
    private readonly Mesh? _foot, _yard;

    /// <summary>Huset i den ordning det är målat: en eller flera bitar, och sedan de delar som sitter på dem, var och en med det som ligger framför den.</summary>
    private readonly List<(Mesh Bits, List<(PartSpec Part, Mesh? Cover)> Parts)> _layers = new();

    public HouseGhost(HouseArt art, Vector2 corner)
    {
        (_art, _corner, _stand) = (art, corner, new HouseStand(art, corner));
        var bits = new List<HouseBit>();
        for (int i = 0; i < art.Look.Bits.Length; i++)
        {
            bits.Add(art.Look.Bits[i]);
            var parts = art.Parts.Where(p => p.Bit == i && p.Ware is null).Select(p => (p, p.Cover is { } c ? (Mesh?)_stand.Picture(art.Look, new[] { c }, art.PartSheet.GetSize()) : null)).ToList();
            if (parts.Count == 0 && i < art.Look.Bits.Length - 1) continue;
            _layers.Add((_stand.Picture(art.Look, bits, art.Done.GetSize()), parts));
            bits.Clear();
        }
        _foot = _stand.Foot();
        _yard = art.Ground is null ? null : HouseStand.Laid(corner, art.Look.Ground, fades: true);
    }

    /// <summary>Anropas från _Draw. Lagret ska upprepa sina bilder (TextureRepeat), för stenen i foten.</summary>
    public void Draw(CanvasItem on, Color tone)
    {
        Transform2D ground = new(0, _corner), standing = new(0, _corner + new Vector2(0, _stand.Front));
        if (_yard is not null) on.DrawMesh(_yard, _art.Ground, ground, tone);
        if (_foot is not null) on.DrawMesh(_foot, HouseStand.Stone.Texture, standing, tone);
        foreach (var (bits, parts) in _layers)
        {
            on.DrawMesh(bits, _art.Done, standing, tone);
            foreach (var (p, cover) in parts)
            {
                on.DrawTextureRectRegion(_art.PartSheet, new Rect2(_corner + p.Place.Position - new Vector2(0, _stand.Up(p.Bit, p.Pivot)), p.Place.Size), p.Region, tone);
                if (cover is not null) on.DrawMesh(cover, _art.PartSheet, standing, tone);
            }
        }
        if (_art.Mill is { } mill)
        {
            var size = mill.Vanes.GetSize() / 2;
            on.DrawTextureRect(mill.Vanes, new Rect2(_corner + _stand.Seen(mill.Hub.Bit, mill.Hub.At) - size / 2, size), false, tone);
        }
    }
}
