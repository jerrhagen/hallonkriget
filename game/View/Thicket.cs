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
    /// <summary>En del av snåret: platsen i arket och i snåret, och vilken reva den hör till (-1 är foten). Bären hänger på sin reva.</summary>
    private sealed record Part(Rect2 Region, Vector2 At, int Cane, bool Berries);

    /// <summary>En reva i vila: roten, mitten av bladen och toppen.</summary>
    private readonly record struct Cane(Vector2 Root, Vector2 Leaves, float Top);

    private sealed record Bush(Part[] Parts, Cane[] Canes);

    private static readonly Dictionary<Vector2, Bush> Bushes = new();
    private static Texture2D? _sheet;

    private readonly Bush _bush;
    private readonly float[] _angle, _speed, _fold, _foldSpeed;
    private readonly int[] _side;
    private readonly List<(float From, float To, float Knee)> _gaps = new();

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
                parts.Add(new Part(new Rect2(r[0], r[1], r[2], r[3]), new Vector2(at[0], at[1]), cane, canes.ContainsKey(cane)));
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
        return plant.Texture == TerrainArt.Get("hallon_0").Texture && Bushes.ContainsKey(plant.RegionRect.Position);
    }

    public Thicket(Sprite2D plant) : base(plant)
    {
        _bush = Bushes[plant.RegionRect.Position];
        _angle = new float[_bush.Canes.Length];
        _speed = new float[_bush.Canes.Length];
        _fold = new float[_bush.Canes.Length];
        _foldSpeed = new float[_bush.Canes.Length];
        _side = new int[_bush.Canes.Length];
        Strips(_bush.Parts.Length);
    }

    public override void Inherit(YieldingPlant before)
    {
        if (before is not Thicket t || t._bush != _bush) return;
        t._angle.CopyTo(_angle, 0);
        t._speed.CopyTo(_speed, 0);
        t._fold.CopyTo(_fold, 0);
        t._foldSpeed.CopyTo(_foldSpeed, 0);
        t._side.CopyTo(_side, 0);
    }

    /// <summary>Halva bredden på en revas blad, och hur långt en reva går att böja.</summary>
    private const float Leaves = 27, Furthest = 1.25f;

    /// <summary>Så långt från roten är bladen ungefär, i punkter på kartan.</summary>
    private const float Reach = 55;

    public override bool Move(float seconds, List<Opening> openings)
    {
        Gather(openings);
        bool bent = false;
        float most = 0;
        for (int i = 0; i < _bush.Canes.Length; i++)
        {
            var (angle, fold) = Wanted(i);
            float pace = _gaps.Count > 0 ? 15 : 4.2f, before = _angle[i], folded = _fold[i];
            // Den som byter sida dyker förbi knäna i stället för att svepa över ansiktet på den som går
            if (angle * before < 0) fold = Mathf.Max(fold, 0.75f * Mathf.Min(1, 4 * Mathf.Abs(before)));
            Ease(ref _angle[i], ref _speed[i], angle, pace, seconds);
            Ease(ref _fold[i], ref _foldSpeed[i], fold, fold > folded ? pace * 1.6f : pace * 0.7f, seconds);
            bent |= Mathf.Abs(_angle[i]) > 0.004f || _fold[i] > 0.004f;
            most = Mathf.Max(most, Mathf.Abs(_angle[i] - before) + Mathf.Abs(_fold[i] - folded));
        }
        Stirred(most * Reach, seconds);
        return bent || _gaps.Count > 0;
    }

    /// <summary>Luckorna i snåret. Står två så nära att ingen reva får plats emellan blir det en enda.</summary>
    private void Gather(List<Opening> openings)
    {
        _gaps.Clear();
        foreach (var o in openings) _gaps.Add((Local(o.X) - o.Half / Size.X, Local(o.X) + o.Half / Size.X, o.Knee / Size.Y));
        _gaps.Sort((a, b) => a.From.CompareTo(b.From));
        for (int i = _gaps.Count - 1; i > 0; i--)
        {
            var (a, b) = (_gaps[i - 1], _gaps[i]);
            if (b.From - a.To > Leaves * 2) continue;
            _gaps[i - 1] = (a.From, Mathf.Max(a.To, b.To), Mathf.Min(a.Knee, b.Knee));
            _gaps.RemoveAt(i);
        }
    }

    /// <summary>Så mycket ska revan böjas åt sidan, och så mycket ska den vikas ner när det inte räcker.</summary>
    private (float Angle, float Fold) Wanted(int i)
    {
        var cane = _bush.Canes[i];
        float most = 0, turn = 0, fold = 0;
        foreach (var (from, to, knee) in _gaps)
        {
            // En reva som inte når upp över knäna döljer ingen
            float high = Mathf.SmoothStep(0, 22, cane.Top - knee);
            float away = cane.Leaves.X - (from + to) / 2, half = (to - from) / 2 + Leaves, reach = half * 1.5f + 34;
            // Den som står nästan mitt för en reva ska inte få den att vela
            if (_side[i] == 0 || away * _side[i] < -6) _side[i] = away < 0 ? -1 : 1;
            float d = Mathf.Max(away * _side[i], 0);
            if (high <= 0 || d >= reach) continue;
            // De närmaste går ända ut till kanten, och de utanför makar på sig
            float shift = half * (1 - d / reach) * high, tall = -cane.Leaves.Y;
            if (shift <= most) continue;
            most = shift;
            turn = _side[i] * Mathf.Min(Mathf.Asin(Mathf.Min(shift / tall, 1)) / 0.87f, Furthest);
            float left = shift - Mathf.Sin(Furthest * 0.87f) * tall;
            fold = Mathf.Clamp(left / 24, 0, 1) * Mathf.Clamp(1 - knee / cane.Top, 0, 0.7f);
        }
        if (_gaps.Count == 0) _side[i] = 0;
        return (turn, fold);
    }

    public override void _Draw()
    {
        Begin();
        float open = 0;
        foreach (float a in _angle) open = Mathf.Max(open, Mathf.Abs(a));
        // Skuggan mellan revorna glesnar när ljuset kommer in. Foten är den första delen
        Fade(0, 1 - 0.75f * Mathf.Min(1, open * 1.6f));
        var sheet = _sheet!.GetSize();
        foreach (var p in _bush.Parts)
        {
            // Bären hänger rakt ner från sin reva. På en som är nervikt hamnar de under bladen, annars ligger de kvar som en röd hög
            Vector2 middle = p.At + p.Region.Size / 2, hangs = p.Berries ? Along(p.Cane, middle, out _) : middle;
            float seen = p.Berries ? (1 - Mathf.SmoothStep(0.10f, 0.55f, _fold[p.Cane])) * (1 - 0.4f * Mathf.SmoothStep(0.6f, Furthest, Mathf.Abs(_angle[p.Cane]))) : 1;
            for (int k = 0; k <= Steps; k++)
            {
                float y = p.At.Y + p.Region.Size.Y * (Steps - k) / Steps, v = p.Region.End.Y - p.Region.Size.Y * k / Steps;
                Vector2 left = new(p.At.X, y), right = new(p.At.X + p.Region.Size.X, y);
                if (p.Berries) (left, right) = (hangs + (left - middle) * seen, hangs + (right - middle) * seen);
                else if (p.Cane >= 0)
                {
                    left = Along(p.Cane, left, out var across);
                    right = left + across * p.Region.Size.X;
                }
                Level(k, left, right, new Vector2(p.Region.Position.X, v) / sheet, new Vector2(p.Region.End.X, v) / sheet);
            }
        }
        Put(_sheet);
    }

    /// <summary>Var en punkt på revan hamnar när den böjs, och åt vilket håll bladen pekar där.</summary>
    private Vector2 Along(int cane, Vector2 at, out Vector2 across)
    {
        across = Vector2.Right;
        var root = _bush.Canes[cane].Root;
        float up = root.Y - at.Y, turn = _angle[cane], upright = 1 - _fold[cane];
        if (up <= 0) return at;
        // Revan böjs mer ju högre upp: medelvinkeln dit upp ger platsen, och vinkeln där vrider bladen
        float t = up / (_bush.Canes[cane].Top + root.Y), mean = turn * (0.6f + 0.4f * t), lean = Mathf.Clamp(turn * (0.6f + 0.8f * t), -1.45f, 1.45f);
        // Bladen på den som ligger ner får inte hänga under marken
        across = new Vector2(Mathf.Cos(lean), Mathf.Sin(lean) * upright * (1 - 0.38f * Mathf.Abs(lean)));
        return root + new Vector2(Mathf.Sin(mean), -Mathf.Cos(mean) * upright) * up + across * (at.X - root.X);
    }
}
