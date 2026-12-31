using System.Collections.Generic;
using Godot;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Game.View;

/// <summary>
/// Stigrutan som någon arbetar på just nu. När en stig trampas upp nöts gräset fläck för fläck, och när den grusas
/// sjunker grushögen ihop medan gruset krattas ut åt sidorna. När arbetet är klart målar shadern rutan och
/// fläckarna är redan där, så att inget byter färg i ett slag.
/// </summary>
public partial class WayWork : Node2D, Lay.IDrawsWholeMap
{
    private const int Specks = 90, Pebbles = 420;

    /// <summary>Så länge ligger fläckarna kvar när rutan är målad, medan marken under dem byts.</summary>
    private const float Fade = 0.8f;

    private sealed class Job
    {
        public int Total, Left, SeenAt;
        public bool Gravel;
        public float Fading;
    }

    private static readonly Color[] Stone = { new("d8d1c1"), new("c4bcab"), new("e6e0d2"), new("aea695") };
    private static readonly Color[] Soil = { new("a98a5c"), new("9a7c50"), new("b79768"), new("8d7148") };

    private readonly MarkField _field;
    private readonly Dictionary<TilePoint, Job> _jobs = new();
    private readonly List<TilePoint> _over = new();

    /// <summary>Så långt utanför bilden ritas arbetet också, i världspixlar, så att det finns där när kameran flyttar sig.</summary>
    private const float Beyond = 3 * WorldView.Tile;

    /// <summary>Det som syns, räknat på marken, och det som ritades senast.</summary>
    private Rect2 _view, _drawn;

    public WayWork(MarkField field)
    {
        Name = "Vagarbete";
        _field = field;
        TextureFilter = TextureFilterEnum.LinearWithMipmaps;
    }

    public void Tick(GameState state, Eyesight eyes)
    {
        foreach (var p in state.People)
        {
            if (p.Job is not (PersonJob.Treading or PersonJob.LayingGravel) || !eyes.Sees(p.TargetTile)) continue;
            if (!_jobs.TryGetValue(p.TargetTile, out var job)) _jobs[p.TargetTile] = job = new Job { Gravel = p.Job == PersonJob.LayingGravel };
            job.Total = Mathf.Max(job.Total, p.Timer);
            (job.Left, job.SeenAt, job.Fading) = (p.Timer, state.TickCount, 0);
        }
        if (_jobs.Count == 0) return;
        if (state.TickCount % 2 == 0) QueueRedraw();
    }

    public bool IsSpreading(TilePoint tile) => _jobs.TryGetValue(tile, out var job) && job.Gravel;

    public void Advance(float seconds, int tick, Rect2 view)
    {
        _view = view;
        // Bara det som är i närheten av bilden ritas, så när kameran har lämnat det området ritas det om.
        if (_jobs.Count > 0 && !_drawn.Encloses(view)) QueueRedraw();
        foreach (var (tile, job) in _jobs)
        {
            if (tick - job.SeenAt < 2) continue;
            job.Left = 0;
            if ((job.Fading += seconds) > Fade) _over.Add(tile);
        }
        if (_over.Count == 0) return;
        foreach (var tile in _over) _jobs.Remove(tile);
        _over.Clear();
        QueueRedraw();
    }

    public override void _Draw()
    {
        _drawn = _view.Grow(Beyond);
        foreach (var (tile, job) in _jobs)
        {
            if (!_drawn.HasPoint(WorldView.TileCenter(tile))) continue;
            float done = 1 - job.Left / (float)Mathf.Max(1, job.Total), alpha = 1 - job.Fading / Fade;
            var r = new TileRandom(tile.X, tile.Y, job.Gravel ? 71 : 70);
            var tones = job.Gravel ? Stone : Soil;
            float half = job.Gravel ? 0.45f : 0.26f;
            int specks = job.Gravel ? Pebbles : Specks;
            for (int i = 0; i < specks; i++)
            {
                // Inifrån och ut: gruset krattas från högen, och stigen nöts från mitten
                float share = (i + 0.5f) / specks, angle = r.Next() * Mathf.Tau, reach = Mathf.Sqrt(r.Next());
                float size = job.Gravel ? r.Range(1.8f, 4.6f) : r.Range(3.5f, 9), tone = r.Next();
                if (share > done) continue;
                var at = new Vector2(tile.X + 0.5f, tile.Y + 0.5f) + new Vector2(Mathf.Cos(angle) * 0.5f, Mathf.Sin(angle) * half) * reach * Mathf.Lerp(0.45f, 1, done);
                DrawSetTransform(Lay.Point(_field.Shown(at, Ground.Path) * WorldView.Tile), angle, new Vector2(1, 0.55f));
                DrawCircle(Vector2.Zero, size, tones[(int)(tone * tones.Length)] with { A = (job.Gravel ? 1 : 0.75f) * alpha });
            }
            if (!job.Gravel || done > 0.95f) continue;
            var heap = Lay.Point(_field.Shown(new Vector2(tile.X + 0.5f, tile.Y + 0.56f), Ground.Path) * WorldView.Tile);
            DrawSetTransform(heap, 0, new Vector2(1 - 0.25f * done, 1 - done) * 1.05f);
            LifeArt.Draw(this, LifeArt.Pick("grushog", tile.X + tile.Y), Colors.White);
        }
    }
}
