using System;
using System.Collections.Generic;
using Godot;
using Hallonkriget.Sim.Map;

namespace Hallonkriget.Game.View;

/// <summary>Landsvägens mitt som en mjuk linje, och hur fort man kör på den.</summary>
public sealed class Highway
{
    /// <summary>Så många punkter per ruta, och så många rutor fortsätter vägen utanför kartan åt varje håll.</summary>
    private const int Fine = 8, Outside = 2;

    /// <summary>Linjen jämnas över så många punkter åt varje håll. Då går den som mest en sjättedels ruta från den målade vägens mitt.</summary>
    private const int Slack = 14;

    /// <summary>Så många pixlar innan en kurva lättar han på gasen, och så mycket långsammare kör han i den tvärare.</summary>
    private const int Ahead = 260;
    private const float Easing = 0.32f, SharpBend = 0.24f;

    private readonly Trail _line;
    private readonly float[] _ease;

    /// <summary>
    /// Landsvägens mitt på marken från kartans vänstra kant till den högra, eller null när den inte går hela vägen.
    /// Lagret som bilen ligger i följer marken, så här räknas inget lyft.
    /// </summary>
    public static Highway? Of(GameMap map, MarkField field)
    {
        var rows = new List<float>();
        float? last = null;
        for (int x = 0; x < map.Width; x++)
        {
            float? best = null;
            for (int y = 0; y < map.Height; y++)
            {
                if (map.TerrainAt(new TilePoint(x, y)) != Terrain.Road) continue;
                int low = y;
                while (low + 1 < map.Height && map.TerrainAt(new TilePoint(x, low + 1)) == Terrain.Road) low++;
                float middle = (y + low) / 2f;
                if (best is null || last is { } l && Mathf.Abs(middle - l) < Mathf.Abs(best.Value - l)) best = middle;
                y = low;
            }
            if (best is not { } row || last is { } before && Mathf.Abs(row - before) > 3) return null;
            rows.Add(row);
            last = row;
        }
        return new Highway(rows, field);
    }

    private Highway(List<float> rows, MarkField field)
    {
        // Vägens rutor ligger i trappsteg. Jämnat över några rutor blir det mitten som den är målad.
        int w = rows.Count;
        float Row(int x) => x < 0 ? rows[0] : x >= w ? rows[^1] : rows[x];
        float Even(int x)
        {
            float sum = 0;
            for (int k = -3; k <= 3; k++) sum += Row(x + k) * (4 - Math.Abs(k));
            return sum / 16;
        }
        var points = new List<Vector2>();
        for (int i = -Outside * Fine; i <= (w + Outside) * Fine; i++)
        {
            float x = i / (float)Fine - 0.5f;
            int at = Mathf.FloorToInt(x);
            float f = x - at, g = 1 - f;
            // En kubisk B-spline: varken riktningen eller kröken gör hopp
            float row = (g * g * g * Even(at - 1) + (3 * f * f * f - 6 * f * f + 4) * Even(at) + (3 * g * g * g - 6 * g * g + 4) * Even(at + 1) + f * f * f * Even(at + 2)) / 6;
            points.Add(field.Shown(new Vector2(x + 0.5f, row + 0.5f), Ground.Road) * WorldView.Tile);
        }
        // Vägkanten slingrar sig mer än någon rattar: linjen genar lite i de tväraste krökarna
        var even = new List<Vector2>(points.Count);
        for (int i = 0; i < points.Count; i++)
        {
            int reach = Math.Min(Slack, Math.Min(i, points.Count - 1 - i));
            var (sum, weights) = (Vector2.Zero, 0);
            for (int k = -reach; k <= reach; k++) (sum, weights) = (sum + points[i + k] * (reach + 1 - Math.Abs(k)), weights + reach + 1 - Math.Abs(k));
            even.Add(sum / weights);
        }
        _line = new Trail(even);
        _ease = new float[(int)(_line.Length / 32) + 2];
        for (int i = 0; i < _ease.Length; i++)
        {
            // Den tväraste kurvan från strax bakom bilen och en bit fram
            float sharpest = 0;
            for (float ahead = -100; ahead <= Ahead; ahead += 40)
            {
                float at = i * 32 + ahead;
                sharpest = Mathf.Max(sharpest, Mathf.Abs((_line.At(at) - _line.At(at - 120)).AngleTo(_line.At(at + 120) - _line.At(at))) * (1 - Mathf.Max(0, ahead) / (Ahead * 1.6f)));
            }
            _ease[i] = 1 - Easing * Mathf.Min(1, sharpest / SharpBend);
        }
    }

    public float Length => _line.Length;

    public float Nearest(Vector2 to) => _line.Nearest(to);

    /// <summary>Hur stor del av farten han håller där: 1 på en raksträcka.</summary>
    public float Ease(float at)
    {
        at = Mathf.Clamp(at / 32, 0, _ease.Length - 1.001f);
        return Mathf.Lerp(_ease[(int)at], _ease[(int)at + 1], at - (int)at);
    }

    /// <summary>Båda axlarna på linjen. På väg uppåt eller nedåt i bild ses bilen kortare, och då står de närmare varandra.</summary>
    public RoadCar.Stance Stands(float at)
    {
        var way = Vector2.Right;
        var stance = default(RoadCar.Stance);
        for (int i = 0; i < 3; i++)
        {
            float length = RoadCar.Along(way).Length();
            stance = new RoadCar.Stance(_line.At(at + RoadCar.Rear * length), _line.At(at + RoadCar.Front * length));
            way = stance.Way;
        }
        return stance;
    }
}

/// <summary>
/// Bilen i bild. Mejeribilen (art/gomt/mejeribil.py) och bussen till hållplatsen (art/platser/saker.py) har samma axlar.
/// Bilen är ritad från ett håll för var fjärde grad, och resten vrids den, så att den vänder sig genom en kurva utan hopp. Måtten är
/// modellens: x framåt från mitten, hjulen Side ut åt varje håll, och marken sedd så
/// snett att hälften av djupet syns (Depth).
/// </summary>
public sealed partial class RoadCar : Node2D
{
    public const float Rear = -64, Front = 66, Side = 22;
    private const float Wheel = 11, Rim = 25, Depth = 0.5f;
    private const int Steepest = 36, Turn = 4;

    /// <summary>Hur bilen står på vägen: axlarnas mitt på marken, punkten mitt under bilen och åt vilket håll den är vänd i bild.</summary>
    public readonly record struct Stance(Vector2 Rear, Vector2 Front)
    {
        public Vector2 Way => (Front - Rear).Normalized();
        public Vector2 Middle => Rear.Lerp(Front, -RoadCar.Rear / (RoadCar.Front - RoadCar.Rear));

        /// <summary>De två bakhjulen på marken, det som är närmast oss först.</summary>
        public (Vector2 Near, Vector2 Far, Vector2 Way) BackWheels
        {
            get
            {
                var way = Way;
                var side = Across(way) * Side;
                return (Rear + side, Rear - side, way);
            }
        }
    }

    private readonly Sprite2D[] _seen = new Sprite2D[2 * Steepest / Turn + 1];
    private readonly Sprite2D _front, _back;
    private readonly Node2D _body;
    private int _shown = Steepest / Turn;
    private float _clock;

    /// <summary>Hur mycket den lutar på skärmen: så många pixlar ner per pixel åt höger.</summary>
    public float Slope { get; private set; }

    /// <summary>node ger en bild ur arket: car följt av vinkeln för bilen, och wheel för fälgen.</summary>
    public RoadCar(System.Func<string, Sprite2D> node, string car, string wheel)
    {
        AddChild(_body = new Node2D());
        for (int i = 0; i < _seen.Length; i++)
        {
            _body.AddChild(_seen[i] = node($"{car}{i * Turn - Steepest}"));
            _seen[i].Visible = i == _shown;
        }
        _body.AddChild(_back = node(wheel));
        _body.AddChild(_front = node(wheel));
    }

    /// <summary>En längdenhet framåt i modellen, i bild, när bilen är vänd åt way.</summary>
    public static Vector2 Along(Vector2 way) => way / Mathf.Sqrt(way.X * way.X + way.Y * way.Y / (Depth * Depth));

    /// <summary>En längdenhet åt sidan i modellen, mot oss.</summary>
    public static Vector2 Across(Vector2 way)
    {
        var along = Along(way);
        return new Vector2(-along.Y / Depth, along.X * Depth);
    }

    public void Show(in Stance stands, float driven, float speed, float seconds)
    {
        Position = stands.Middle;
        var (rear, front) = (Lay.Point(stands.Rear), Lay.Point(stands.Front));
        int near = Mathf.Clamp(Mathf.RoundToInt(Mathf.RadToDeg(stands.Way.Angle()) / Turn) + Steepest / Turn, 0, _seen.Length - 1);
        // Lite tröghet, så att den inte byter fram och tillbaka mitt emellan två bilder
        if (near != _shown && Mathf.Abs(Mathf.RadToDeg(stands.Way.Angle()) - (_shown * Turn - Steepest)) > Turn * 0.55f)
        {
            (_seen[_shown].Visible, _seen[near].Visible) = (false, true);
            _shown = near;
        }
        var drawn = Vector2.FromAngle(Mathf.DegToRad(_shown * Turn - Steepest));
        var (along, across) = (Along(drawn), Across(drawn));
        // Båda axlarna på marken, också där den lutar: bilden vrids efter linjen mellan dem
        float lean = (front - rear).Angle() - drawn.Angle();
        Slope = (front.Y - rear.Y) / (front.X - rear.X);
        _clock += seconds;
        float shakes = speed > 20 ? Mathf.Sin(driven * 0.13f) * 0.35f : Mathf.Sin(_clock * 30) * 0.3f;
        _body.Rotation = lean;
        _body.Position = (rear + front) / 2 - Lay.Point(Position) - (along * ((Rear + Front) / 2)).Rotated(lean) + new Vector2(0, shakes);
        foreach (var (rim, x) in new[] { (_back, Rear), (_front, Front) })
            rim.Transform = new Transform2D(along, new Vector2(0, 1), along * x + across * Rim - new Vector2(0, Wheel)) * new Transform2D(driven / Wheel, Vector2.One * 0.5f, 0, Vector2.Zero);
    }
}
