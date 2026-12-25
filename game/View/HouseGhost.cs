using Godot;

namespace Hallonkriget.Game.View;

/// <summary>Ett hus som inte finns än, ritat i någon annans lager: det man håller i och ska ställa ut. Det står på marken som det färdiga huset gör.</summary>
public sealed class HouseGhost
{
    private readonly HouseArt _art;
    private readonly HouseStand _stand;
    private readonly Vector2 _corner;
    private readonly Mesh _house;
    private readonly Mesh? _foot, _yard;

    public HouseGhost(HouseArt art, Vector2 corner)
    {
        (_art, _corner, _stand) = (art, corner, new HouseStand(art, corner));
        _house = _stand.Picture(art.Look, art.Done.GetSize());
        _foot = _stand.Foot();
        _yard = art.Ground is null ? null : HouseStand.Laid(corner, art.Look.Ground, fades: true);
    }

    /// <summary>Anropas från _Draw. Lagret ska upprepa sina bilder (TextureRepeat), för stenen i foten.</summary>
    public void Draw(CanvasItem on, Color tone)
    {
        Transform2D ground = new(0, _corner), standing = new(0, _corner + new Vector2(0, _stand.Front));
        if (_yard is not null) on.DrawMesh(_yard, _art.Ground, ground, tone);
        if (_foot is not null) on.DrawMesh(_foot, HouseStand.Stone.Texture, standing, tone);
        on.DrawMesh(_house, _art.Done, standing, tone);
        if (_art.Mill is { } mill)
        {
            var size = mill.Vanes.GetSize() / 2;
            on.DrawTextureRect(mill.Vanes, new Rect2(_corner + _stand.Seen(mill.Hub.Bit, mill.Hub.At) - size / 2, size), false, tone);
        }
        foreach (var p in _art.Parts)
            on.DrawTextureRectRegion(_art.PartSheet, new Rect2(_corner + p.Place.Position - new Vector2(0, _stand.Up(p.Bit, p.Pivot)), p.Place.Size), p.Region, tone);
    }
}
