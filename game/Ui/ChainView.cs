using System.Collections.Generic;
using System.Linq;
using Godot;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Handbook;

namespace Hallonkriget.Game.Ui;

/// <summary>
/// En kedja uppritad från vänster till höger. Platserna är uträknade i sim/Handbook/Chain.cs; här blir de hus att klicka på, med
/// varan i hörnet, och streck med pilar emellan. Ett tal vid pilen är hur många som går åt när det är fler än en.
/// </summary>
public partial class ChainView : Control
{
    private const float Side = 48, HalfRow = 28;

    private readonly Chain _chain;
    private readonly float _step, _top;
    private readonly int _first, _last;

    public ChainView(BookPage page, GameData data, Chain chain, float width)
    {
        _chain = chain;
        MouseFilter = MouseFilterEnum.Ignore;
        _step = Mathf.Min(116, (width - Side) / Mathf.Max(1, chain.Layers - 1));
        (_first, _last) = (chain.Nodes.Min(n => n.Row), chain.Nodes.Max(n => n.Row));
        var lanes = chain.Edges.SelectMany(e => e.Rows).DefaultIfEmpty(_first).ToList();
        _top = lanes.Min() < _first ? 14 : 0;
        CustomMinimumSize = new Vector2((chain.Layers - 1) * _step + Side, Y(_last) + Side / 2 + (lanes.Max() > _last ? 14 : 0));
        foreach (var n in chain.Nodes)
        {
            var b = n.Good < 0 && chain.Unit is { } unit ? page.UnitButton(unit, Side).Button : page.HouseButton(n.House, Side, Icons.Good(data, n.Good)).Button;
            if (n.Good >= 0) page.Pointed(b, $"{n.House.Name}: {data.Goods[n.Good].Name.ToLowerInvariant()}");
            b.Position = new Vector2(X(n.Layer) - Side / 2, Y(n.Row) - Side / 2);
            b.Size = new Vector2(Side, Side);
            AddChild(b);
        }
    }

    private float X(int layer) => Side / 2 + (_chain.Layers - 1 - layer) * _step;

    /// <summary>Ett streck ovanför eller under alla husen behöver ingen hel rad.</summary>
    private float Y(int row) => row < _first ? _top - 6 - 4 * (_first - row - 1) : row > _last ? Y(_last) + Side / 2 + 6 + 4 * (row - _last - 1) : _top + Side / 2 + (row - _first) * HalfRow;

    public override void _Draw()
    {
        var font = GetThemeDefaultFont();
        foreach (var e in _chain.Edges)
        {
            var (from, to) = (_chain.Nodes[e.From], _chain.Nodes[e.To]);
            var stops = new List<Vector2> { new(X(from.Layer) + Side / 2 + 1, Y(from.Row)) };
            for (int i = 0; i < e.Rows.Length; i++)
            {
                float x = X(from.Layer - i - 1), y = Y(e.Rows[i]);
                stops.Add(new Vector2(x - Side / 2, y));
                stops.Add(new Vector2(x + Side / 2, y));
            }
            // Flera pilar in i samma hus landar under varandra, i samma ordning som de kommer.
            var arriving = _chain.Edges.Where(o => o.To == e.To).OrderBy(o => Y(o.Rows.Length > 0 ? o.Rows[^1] : _chain.Nodes[o.From].Row)).ToList();
            float apart = Mathf.Min(11, (Side - 10) / arriving.Count);
            var end = new Vector2(X(to.Layer) - Side / 2 - 2, Y(to.Row) + (arriving.IndexOf(e) - (arriving.Count - 1) / 2f) * apart);
            stops.Add(end);

            var line = new List<Vector2> { stops[0] };
            for (int i = 1; i < stops.Count; i++)
            {
                var (a, b) = (stops[i - 1], stops[i]);
                float middle = (a.X + b.X) / 2;
                for (int s = 1; s <= 14; s++) line.Add(a.BezierInterpolate(new Vector2(middle, a.Y), new Vector2(middle, b.Y), b, s / 14f));
            }
            DrawPolyline(line.ToArray(), Style.Faded, 1.8f, true);
            DrawPolyline(new[] { end + new Vector2(-6, -4), end, end + new Vector2(-6, 4) }, Style.Faded, 1.8f, true);
            if (e.Count < 2) continue;
            string text = e.Count.ToString();
            var at = end + new Vector2(-17, 5);
            DrawStringOutline(font, at, text, HorizontalAlignment.Left, -1, 13, 6, Style.Paper);
            DrawString(font, at, text, HorizontalAlignment.Left, -1, 13, Style.Ink);
        }
    }
}
