using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;

namespace Hallonkriget.Game.View;

/// <summary>
/// Ett hallonsnår som någon tränger sig igenom: revorna böjs undan åt var sitt håll, en för en, så att det blir en öppning
/// där hen är. Revorna är egna bilder (art/terrain/revor.py), och i vila är de tillsammans samma snår som i ark_trad.
/// </summary>
public sealed partial class Thicket : YieldingPlant
{
    /// <summary>En del av snåret: platsen i arket och i snåret, och vilken reva den hör till (-1 är foten).</summary>
    private sealed record Part(Rect2 Region, Vector2 At, int Cane);

    /// <summary>En reva i vila: roten, mitten av bladen och toppen.</summary>
    private readonly record struct Cane(Vector2 Root, Vector2 Leaves, float Top);

    private sealed record Bush(Part[] Parts, Cane[] Canes);

    private static readonly Dictionary<Vector2, Bush> Bushes = new();
    private static Texture2D? _sheet;

    private readonly Bush _bush;
    private readonly float[] _angle, _speed;
    private readonly int[] _side;

    private static void Load()
    {
        if (_sheet is not null) return;
        _sheet = GD.Load<Texture2D>("res://art/terrain/revor@2x.png");
        using var doc = JsonDocument.Parse(FileAccess.GetFileAsString("res://art/terrain/revor.json"));
        foreach (var bush in doc.RootElement.EnumerateObject())
        {
            var parts = new List<Part>();
            var canes = new SortedDictionary<int, Cane>();
            foreach (var p in bush.Value.EnumerateArray())
            {
                float[] r = p.GetProperty("rect").EnumerateArray().Select(v => v.GetSingle() * 2).ToArray(), at = p.GetProperty("at").EnumerateArray().Select(v => v.GetSingle() * 2).ToArray();
                int cane = p.GetProperty("reva").GetInt32();
                parts.Add(new Part(new Rect2(r[0], r[1], r[2], r[3]), new Vector2(at[0], at[1]), cane));
                if (cane < 0 || canes.ContainsKey(cane)) continue;
                var line = p.GetProperty("linje").EnumerateArray().Select(q => new Vector2(q[0].GetSingle(), q[1].GetSingle()) * 2).ToArray();
                canes[cane] = new Cane(line[0], line[^3], -at[1]);
            }
            Bushes[TerrainArt.Get(bush.Name).Region.Position] = new Bush(parts.ToArray(), canes.Values.ToArray());
        }
    }

    /// <summary>Är bilden ett hallonsnår?</summary>
    public static bool Is(Sprite2D plant)
    {
        Load();
        return Bushes.ContainsKey(plant.RegionRect.Position) && plant.Texture == TerrainArt.Get("hallon_0").Texture;
    }

    public Thicket(Sprite2D plant) : base(plant)
    {
        _bush = Bushes[plant.RegionRect.Position];
        _angle = new float[_bush.Canes.Length];
        _speed = new float[_bush.Canes.Length];
        _side = new int[_bush.Canes.Length];
        Strips(_bush.Parts.Length);
    }

    /// <summary>Halva bredden på en revas blad.</summary>
    private const float Leaves = 20;

    public override bool Move(float seconds, List<Opening> openings)
    {
        bool bent = false, moved = false;
        for (int i = 0; i < _bush.Canes.Length; i++)
        {
            float to = Wanted(i, openings), before = _angle[i];
            Ease(ref _angle[i], ref _speed[i], to, openings.Count > 0 ? 11 : 4.5f, seconds);
            bent |= Mathf.Abs(_angle[i]) > 0.004f || to != 0;
            moved |= Mathf.Abs(_angle[i] - before) > 0.0005f;
        }
        if (moved) QueueRedraw();
        return bent;
    }

    private float Wanted(int i, List<Opening> openings)
    {
        var cane = _bush.Canes[i];
        float angle = 0;
        foreach (var o in openings)
        {
            // En reva som inte når upp över knäna döljer ingen
            float high = Mathf.SmoothStep(0, 26, cane.Top - o.Knee / Plant.Scale.Y);
            if (high <= 0) continue;
            float away = cane.Leaves.X - Local(o.X), half = o.Half / Plant.Scale.X + Leaves, reach = half * 2.3f;
            // Den som står nästan mitt för en reva ska inte få den att vela
            if (_side[i] == 0 || away * _side[i] < -5) _side[i] = away < 0 ? -1 : 1;
            float d = away * _side[i];
            if (d >= reach) continue;
            float shift = half - Mathf.Max(d, -half) * half / reach;
            float turn = _side[i] * shift / (-cane.Leaves.Y * 0.8f) * high;
            angle = Mathf.Abs(turn) > Mathf.Abs(angle) ? turn : angle;
        }
        if (openings.Count == 0) _side[i] = 0;
        return Mathf.Clamp(angle, -1.15f, 1.15f);
    }

    public override void _Draw()
    {
        Begin();
        float open = 0;
        foreach (float a in _angle) open = Mathf.Max(open, Mathf.Abs(a));
        for (int s = 0; s < _bush.Parts.Length; s++)
        {
            var p = _bush.Parts[s];
            float turn = p.Cane < 0 ? 0 : _angle[p.Cane];
            // Skuggan mellan revorna glesnar när ljuset kommer in
            if (p.Cane < 0) Fade(s, 1 - 0.75f * Mathf.Min(1, open * 1.6f));
            var root = p.Cane < 0 ? new Vector2(0, 0) : _bush.Canes[p.Cane].Root;
            float length = p.Cane < 0 ? 1 : _bush.Canes[p.Cane].Top + root.Y;
            float bottom = p.At.Y + p.Region.Size.Y;
            for (int k = 0; k <= Steps; k++)
            {
                float y = bottom - p.Region.Size.Y * k / Steps;
                Vector2 left = new(p.At.X, y), right = new(p.At.X + p.Region.Size.X, y);
                if (turn != 0)
                {
                    float t = Mathf.Max(0, (root.Y - y) / length), lean = turn * (0.6f + 0.8f * t);
                    // Revan böjs mer ju högre upp: medelvinkeln fram till höjden t ger platsen, vinkeln där vrider bladen
                    float mean = turn * (0.6f + 0.4f * t);
                    var spine = root + new Vector2(Mathf.Sin(mean), -Mathf.Cos(mean)) * (root.Y - y);
                    var across = new Vector2(Mathf.Cos(lean), Mathf.Sin(lean));
                    left = spine + across * (left.X - root.X);
                    right = spine + across * (right.X - root.X);
                }
                float v = p.Region.End.Y - p.Region.Size.Y * k / Steps;
                Level(k, left, right, new Vector2(p.Region.Position.X, v) / _sheet!.GetSize(), new Vector2(p.Region.End.X, v) / _sheet.GetSize());
            }
        }
        Put(_sheet!);
    }
}
