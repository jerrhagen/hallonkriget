using System.Collections.Generic;
using Godot;
using Hallonkriget.Sim.Map;

namespace Hallonkriget.Game.View;

/// <summary>
/// Det i tjärnen. I var tionde match kommer det upp en gång, när någon har haft vattnet i bild en stund och det är lugnt. Det
/// simmar en bit, får syn på den som tittar och sjunker.
/// </summary>
public sealed partial class LakeSecret : Secret
{
    private const float Rises = 1.6f, Swims = 7, Stares = 2.8f, Sinks = 1.5f, Speed = 34, Waits = 9;

    private readonly bool _lives;
    private readonly List<Vector2> _deep = new();
    private Beast? _beast;
    private bool _done;
    private float _calm;

    public LakeSecret(Secrets all) : base(all)
    {
        _lives = all.Dice(17).Chance(0.1f);
        for (int y = 1; y < Map.Height - 1; y++)
        for (int x = 2; x < Map.Width - 3; x++)
            if (IsDeep(x, y) && (IsDeep(x - 1, y) || IsDeep(x + 1, y))) _deep.Add(new Vector2(x + 1, y + 0.6f) * T);
    }

    /// <summary>Tre rutor vatten på bredden, och vatten över och under.</summary>
    private bool IsDeep(int x, int y)
    {
        for (int dy = -1; dy <= 1; dy++)
        for (int dx = -1; dx <= 2; dx++)
            if (Map.TerrainAt(new TilePoint(x + dx, y + dy)) != Terrain.Water) return false;
        return true;
    }

    public override string Name => "tjarnen";

    private Vector2? Spot()
    {
        var middle = All.View.Grow(-Mathf.Min(All.View.Size.Y * 0.15f, 2 * T));
        Vector2? best = null;
        foreach (var p in _deep)
            if (middle.HasPoint(p) && (best is null || p.DistanceTo(middle.GetCenter()) < best.Value.DistanceTo(middle.GetCenter()))) best = p;
        return best;
    }

    public override void Show(float seconds)
    {
        if (_beast is { } b)
        {
            b.Age += seconds;
            float t = b.Age;
            if (t < Rises + Swims) b.Position += new Vector2(Speed * seconds, 0);
            b.Depth = t < Rises ? 1 - Mathf.SmoothStep(0, Rises, t) : t < Rises + Swims + Stares ? 0 : Mathf.SmoothStep(0, Sinks, t - Rises - Swims - Stares);
            b.Stares = t > Rises + Swims;
            b.QueueRedraw();
            if ((b.Ring -= seconds) <= 0)
            {
                b.Ring = 0.34f;
                b.Rings++;
                World.Effects.Ripple(b.Position + new Vector2(b.Rings % 2 == 0 ? 36 : -50, 1), 1.1f);
                World.Effects.Ripple(b.Position + new Vector2(b.Rings % 2 == 0 ? -88 : -9, 2), 0.8f);
            }
            if (t < Rises + Swims + Stares + Sinks) return;
            b.QueueFree();
            _beast = null;
            return;
        }
        if (!_lives || _done || Now < 3 * Minute) return;
        _calm = All.Zoom >= 0.45f && All.IsCalm && Spot() is not null ? _calm + seconds : 0;
        if (_calm < Waits) return;
        Surface();
    }

    private void Surface()
    {
        if (Spot() is not { } at) return;
        _done = true;
        World.Objects.AddChild(_beast = new Beast { Position = at - new Vector2(Speed * Swims / 2 - 20, 0) });
        Secrets.Sound("plask", at, 2, 0.6f);
        All.Report(All.Texts.Say("loggen.best"), WorldView.TileAt(at));
    }

    public override string? HintAt(Vector2 at) => _beast is { } b && new Rect2(b.Position + new Vector2(-105, -62), new Vector2(165, 70)).HasPoint(at) ? "best" : null;

    public override void Force() => Surface();

    private sealed partial class Beast : Node2D
    {
        public float Age, Depth = 1, Ring;
        public int Rings;
        public bool Stares;

        public override void _Draw()
        {
            // Bakifrån och fram: den minsta puckeln längst bort från huvudet. Var och en gungar för sig.
            foreach (var (name, x, late) in new[] { ("best_puckel_2", -88f, 1.5f), ("best_puckel_1", -52, 0.9f), ("best_puckel_0", -10, 0.4f), (Stares ? "best_fram" : "best_hals", 36, 0) })
            {
                float down = Mathf.Clamp(Depth * 1.6f - (1 - late) * 0.3f, 0, 1) * 60 + 2 + (Stares ? 0.8f : 2.4f) * (1 + Mathf.Sin(Age * 2.6f - late * 1.6f));
                DrawSetTransform(new Vector2(x, 0));
                SecretArt.DrawAboveWater(this, name, down);
            }
        }
    }
}
