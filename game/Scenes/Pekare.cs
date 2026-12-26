using System.Collections.Generic;
using Godot;

namespace Hallonkriget.Game;

/// <summary>
/// --pekare ritar musen på en film. Den riktiga pekaren hör till skrivbordet och kommer aldrig med, så utan den här syns det inte
/// att någon klickar. Den glider till varje punkt, och ett klick ger en ring.
/// </summary>
public partial class Pekare : CanvasLayer
{
    private static readonly Vector2[] Arrow = { new(0, 0), new(0, 25), new(6, 19.5f), new(10, 29), new(14.5f, 27), new(10.5f, 18), new(18.5f, 17.5f) };
    private const float RingTime = 0.45f;

    private readonly Node2D _drawing = new();
    private readonly List<(Vector2 At, float Age)> _rings = new();
    private Vector2 _to = new(640, 360);

    public override void _Ready()
    {
        Layer = 120;
        _drawing.Position = _to;
        _drawing.Draw += Draw;
        AddChild(_drawing);
    }

    public void Goto(Vector2 at) => _to = at;

    /// <summary>Där musen är när filmen börjar.</summary>
    public void Start(Vector2 at) => _to = _drawing.Position = at;

    public void Click(Vector2 at)
    {
        _to = _drawing.Position = at;
        _rings.Add((at, 0));
    }

    public override void _Process(double delta)
    {
        _drawing.Position = _drawing.Position.Lerp(_to, 1 - Mathf.Exp(-(float)delta * 9));
        for (int i = _rings.Count - 1; i >= 0; i--)
        {
            _rings[i] = (_rings[i].At, _rings[i].Age + (float)delta);
            if (_rings[i].Age > RingTime) _rings.RemoveAt(i);
        }
        _drawing.QueueRedraw();
    }

    private void Draw()
    {
        foreach (var (at, age) in _rings)
            _drawing.DrawArc(at - _drawing.Position, 8 + 26 * age / RingTime, 0, Mathf.Tau, 40, new Color(0.75f, 0.12f, 0.1f, 1 - age / RingTime), 4, true);
        _drawing.DrawColoredPolygon(Arrow, new Color("fffaf0"));
        _drawing.DrawPolyline(new List<Vector2>(Arrow) { Arrow[0] }.ToArray(), new Color("2b2320"), 2, true);
    }
}
