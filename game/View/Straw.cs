using System.Collections.Generic;
using Godot;

namespace Hallonkriget.Game.View;

/// <summary>
/// Säd, blast och högt gräs: stråna läggs ner där någon går, åt det håll hen går, och reser sig sakta bakom hen. I säden blir
/// det en fåra. Bilden är ett enda nät med många smala spalter, och varje spalt minns hur långt ner den är.
/// </summary>
public sealed partial class Straw : YieldingPlant
{
    /// <summary>Spalternas bredd, och så lågt ligger säden i fåran när den som gick där är borta.</summary>
    private const float Column = 13, Furrow = 0.34f;

    private readonly int _columns;
    private readonly float _width, _start;
    private readonly float[] _low, _lowSpeed, _lean, _leanSpeed, _ragged;
    private readonly bool _tuft;
    private readonly Laid? _laid;
    private Rect2 _drawn;

    /// <summary>tuft är en ensam tuva, som lutar som en enda sak i stället för spalt för spalt.</summary>
    public Straw(Sprite2D plant, bool tuft) : base(plant)
    {
        _tuft = tuft;
        // En rad som skördas kortas från vänster (WorldView.Reap): spalterna räknas på hela raden
        _width = plant.HasMeta("bredd") ? (float)plant.GetMeta("bredd") : plant.RegionRect.Size.X;
        _start = plant.Offset.X + plant.RegionRect.Size.X - _width;
        _columns = Mathf.CeilToInt(_width / Column);
        _low = new float[_columns + 1];
        _lowSpeed = new float[_columns + 1];
        _lean = new float[_columns + 1];
        _leanSpeed = new float[_columns + 1];
        _ragged = new float[_columns + 1];
        var random = new TileRandom((int)plant.Position.X, (int)plant.Position.Y, 77);
        for (int i = 0; i <= _columns; i++) _ragged[i] = random.Range(0.92f, 1.12f);
        Strips(_columns);
        if (!tuft && plant.RegionRect.Size.Y > 130) plant.GetParent().AddChild(_laid = new Laid(this));
    }

    public override void Close()
    {
        _laid?.QueueFree();
        base.Close();
    }

    // Raden kan ritas om med någon i sig, och då ska stråna på marken bort med den
    public override void _ExitTree()
    {
        if (_laid is not null && IsInstanceValid(_laid)) _laid.QueueFree();
    }

    public override void Inherit(YieldingPlant before)
    {
        if (before is not Straw s || s._columns != _columns || s._tuft != _tuft) return;
        s._low.CopyTo(_low, 0);
        s._lowSpeed.CopyTo(_lowSpeed, 0);
        s._lean.CopyTo(_lean, 0);
        s._leanSpeed.CopyTo(_leanSpeed, 0);
    }

    private float At(int column) => _start + _width * column / _columns;

    public override bool Move(float seconds, List<Opening> openings)
    {
        bool bent = false, moved = Plant.RegionRect != _drawn;
        float height = -Plant.Offset.Y;
        for (int i = 0; i <= _columns; i++)
        {
            float low = 0, lean = 0;
            foreach (var o in openings)
            {
                float away = (_tuft ? 0 : At(i)) - Local(o.X), half = o.Half / Plant.Scale.X;
                float near = 1 - Mathf.SmoothStep(half, half + (_tuft ? 44 : 38), Mathf.Abs(away));
                if (near <= 0) continue;
                float down = near * (1 - Mathf.Clamp(o.Knee / Plant.Scale.Y / height, 0.26f, 0.85f)) * _ragged[i];
                if (down <= low) continue;
                low = down;
                float side = Mathf.Clamp(away / half, -1, 1);
                lean = near * (o.Heading * 20 + side * (o.Heading == 0 ? 18 : 8));
            }
            // Fort ner, halvvägs upp så att jorden inte lyser igenom när hen har gått, och resten sakta: då syns fåran en stund
            float before = _low[i], leaned = _lean[i];
            bool rises = low < _low[i];
            Ease(ref _low[i], ref _lowSpeed[i], low, !rises ? 17 : _low[i] > Furrow ? 8 : 1.9f, seconds);
            Ease(ref _lean[i], ref _leanSpeed[i], lean, low > 0 ? 9 : 1.9f, seconds);
            bent |= _low[i] > 0.004f || low > 0 || Mathf.Abs(_lean[i]) > 0.1f;
            moved |= Mathf.Abs(_low[i] - before) > 0.0005f || Mathf.Abs(_lean[i] - leaned) > 0.02f;
        }
        if (_laid is not null) _laid.Visible = Plant.Visible;
        if (!moved) return bent;
        QueueRedraw();
        _laid?.QueueRedraw();
        return bent;
    }

    public override void _Draw()
    {
        var (region, sheet) = (Plant.RegionRect, Plant.Texture.GetSize());
        _drawn = region;
        float from = Plant.Offset.X, height = -Plant.Offset.Y, foot = region.Size.Y - height;
        Begin();
        for (int s = 0; s < _columns; s++)
        {
            float x0 = Mathf.Max(from, At(s)), x1 = Mathf.Max(from, At(s + 1));
            for (int k = 0; k <= Steps; k++)
            {
                float t = (float)k / Steps, y = foot - region.Size.Y * t, v = region.End.Y - region.Size.Y * t;
                Level(k, Bent(s, x0, y, height), Bent(s + 1, x1, y, height),
                    new Vector2(region.Position.X + x0 - from, v) / sheet, new Vector2(region.Position.X + x1 - from, v) / sheet);
            }
        }
        Put(Plant.Texture);
    }

    private Vector2 Bent(int column, float x, float y, float height)
    {
        if (y >= 0) return new Vector2(x, y);
        // Axen behåller sin form: det mesta av kortningen är i strået
        float t = -y / height, left = 1 - _low[column];
        float tall = t < 0.7f ? t / 0.7f * (left - 0.3f * Mathf.Lerp(left, 1, 0.45f)) : left - (1 - t) * Mathf.Lerp(left, 1, 0.45f);
        return new Vector2(x + _lean[column] * t * Mathf.Sqrt(t), -Mathf.Max(tall, t * 0.08f) * height);
    }

    /// <summary>
    /// Stråna som ligger på marken i fåran, knippe för knippe. En egen nod, för de ligger bakom den som går medan raden står
    /// framför. Samma bild som raden, lagd på sidan.
    /// </summary>
    private sealed partial class Laid : Node2D
    {
        private const int Every = 2, Sway = 34;
        private const float Behind = 41;

        private readonly Straw _row;

        public Laid(Straw row)
        {
            _row = row;
            var plant = row.Plant;
            (Position, Scale, Modulate) = (plant.Position - new Vector2(0, Behind), plant.Scale, plant.Modulate);
        }

        public override void _Draw()
        {
            if (!IsInstanceValid(_row.Plant)) return;
            var (region, sheet) = (_row.Plant.RegionRect, _row.Plant.Texture);
            float ground = Behind / _row.Plant.Scale.Y, length = region.Size.Y * 0.8f;
            for (int i = 1; i < _row._columns; i += Every)
            {
                float there = Mathf.SmoothStep(0.30f, 0.46f, _row._low[i]), x = _row.At(i);
                if (there <= 0 || x < _row.Plant.Offset.X) continue;
                int way = _row._lean[i] < 0 ? -1 : 1;
                float loose = _row._ragged[i] * 50 % 1;
                // Liggande åt det håll raden lutar, i två lager
                var at = new Vector2(x - way * length * 0.5f, ground - 38 - (i / Every % 2) * 26 - loose * 8);
                DrawSetTransform(at, way * (Mathf.Pi / 2 - 0.10f - 0.16f * loose), new Vector2(0.62f, 0.8f));
                float left = Mathf.Clamp(x - Sway / 2f - _row._start, 0, _row._width - Sway) - (_row._width - region.Size.X);
                if (left < 0) continue;
                DrawTextureRectRegion(sheet, new Rect2(-Sway / 2f, -region.Size.Y, Sway, region.Size.Y), new Rect2(region.Position.X + left, region.Position.Y, Sway, region.Size.Y), new Color(0.93f, 0.9f, 0.84f, there));
            }
            DrawSetTransform(Vector2.Zero, 0, Vector2.One);
        }
    }
}
