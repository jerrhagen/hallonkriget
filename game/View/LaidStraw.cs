using System.Collections.Generic;
using Godot;

namespace Hallonkriget.Game.View;

/// <summary>
/// Stråna som ligger på marken i fårorna, knippe för knippe, i ett enda nät för hela kartan. De ligger under allt som står:
/// under den som går där, och under raderna som står kvar. Samma bilder som raderna, lagda på sidan (Straw).
/// </summary>
public sealed partial class LaidStraw : Node2D
{
    /// <summary>Så många gånger i sekunden läggs de om. De bleknar bara fram och bort, så det räcker.</summary>
    private const float Pace = 1 / 20f;

    private readonly List<Straw> _rows = new();
    private readonly List<Vector2> _points = new(), _uvs = new();
    private readonly List<Color> _colors = new();
    private readonly List<int> _indices = new();
    private float _since;
    private bool _stale;

    public LaidStraw()
    {
        Name = "Stran";
        TextureFilter = TextureFilterEnum.LinearWithMipmaps;
    }

    public void Add(Straw row)
    {
        _rows.Add(row);
        _stale = true;
    }

    public void Remove(Straw row) => _stale |= _rows.Remove(row);

    /// <summary>En rad har rört sig så att det syns.</summary>
    public void Stir() => _stale = true;

    public void Advance(float seconds)
    {
        _since += seconds;
        if (!_stale || _since < Pace) return;
        (_stale, _since) = (false, 0);
        QueueRedraw();
    }

    /// <summary>Ett knippe: mitten av foten, hur det är vridet, halva bredden och längden, och platsen i arket (0 till 1).</summary>
    public void Bundle(Vector2 foot, float turn, float half, float length, Rect2 uv, Color color)
    {
        // Knippet ligger på marken, där den är: läget räknas på den platta kartan och lyfts efter höjden.
        foot = Lay.Point(foot);
        int at = _points.Count;
        Vector2 across = Vector2.Right.Rotated(turn) * half, along = Vector2.Up.Rotated(turn) * length;
        _points.AddRange([foot + along - across, foot + along + across, foot + across, foot - across]);
        _uvs.AddRange([uv.Position, new Vector2(uv.End.X, uv.Position.Y), uv.End, new Vector2(uv.Position.X, uv.End.Y)]);
        for (int i = 0; i < 4; i++) _colors.Add(color);
        _indices.AddRange([at, at + 1, at + 2, at, at + 2, at + 3]);
    }

    public override void _Draw()
    {
        _points.Clear();
        _uvs.Clear();
        _colors.Clear();
        _indices.Clear();
        foreach (var row in _rows) row.LayOut(this);
        if (_points.Count == 0) return;
        // Bara den mogna säden lägger strån på marken, så alla ligger i samma ark
        RenderingServer.CanvasItemAddTriangleArray(GetCanvasItem(), _indices.ToArray(), _points.ToArray(), _colors.ToArray(), _uvs.ToArray(), null, null, _rows[0].Sheet.GetRid());
    }
}
