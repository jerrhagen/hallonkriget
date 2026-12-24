using System.Collections.Generic;
using System.Linq;
using Godot;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Game.View;

/// <summary>
/// För den som minns ett annat krig: en ledig hantlangare går fram till ett hus som är färdigt sedan länge och hamrar på samma
/// ställe, för alltid. Det händer när kameran har stått still en och en halv minut, och han slutar när man tittar bort.
/// </summary>
public sealed class LabourerSecret : Secret
{
    private const float Waits = 90, Near = 3.6f * T;

    private int _who = -1;
    private Vector2 _at;
    private bool _forced;

    public LabourerSecret(Secrets all) : base(all) { }

    public override string Name => "hantlangaren";

    public override void Tick()
    {
        // Han ser inte att man ser, men han märker när man flyttar sig.
        if (!_forced && (All.Still < Waits || !All.IsCalm)) _who = -1;
        else if (_who < 0 && Now % Second == 0) Pick();
        if (_who < 0) return;
        if (World.PersonById(_who) is not { Job: PersonJob.Idle }) _who = -1;
        else All.Occupy(_who, new Pastime(_at, "hamra", 1));
    }

    private void Pick()
    {
        foreach (var p in World.People)
        {
            if (!p.Visible || p.Person.Role != PersonRole.Laborer || p.Person.Job != PersonJob.Idle || !All.View.HasPoint(p.Position)) continue;
            foreach (var h in World.Houses)
            {
                // Vid det vänstra hörnet, vänd mot väggen
                if (h.Building.Stage != BuildingStage.Done || h.Building.Def.Width < 2 || h.Building.Owner != p.Person.Owner || h.LeftCorner is not { } corner) continue;
                var at = corner + new Vector2(-15, 4);
                if (at.DistanceTo(p.Position) > Near || !IsOpen(p.Position, at, h.Building.Id + 1)) continue;
                (_who, _at) = (p.Person.Id, at);
                return;
            }
        }
    }

    /// <summary>Kommer han dit rakt fram, utan att gå genom något? Husets egen gård, framför väggen, får han gå på.</summary>
    private bool IsOpen(Vector2 from, Vector2 to, int house)
    {
        for (float t = 0; t <= 1; t += 0.08f)
            if (WorldView.TileAt(from.Lerp(to, t)) is var p && (!Map.Inside(p) || Map.OccupantAt(p) != house && !Map.IsWalkable(p, MoveClass.Foot))) return false;
        return true;
    }

    public override string? HintAt(Vector2 at) => _who >= 0 && World.ViewOf(_who) is { Visible: true } man && (man.Position - new Vector2(0, man.Tall / 2)).DistanceTo(at) < 30 ? "hamrar" : null;

    public override void Force()
    {
        _forced = true;
        Pick();
    }
}

/// <summary>
/// Krabban vid stranden. Det finns inga krabbor i småländska tjärnar. Den går åt sidan längs vattnet när någon har zoomat in på
/// stranden, vinkar med klon ibland och gräver ner sig när man klickar på den.
/// </summary>
public sealed class CrabSecret : Secret
{
    private const float Size = 0.42f, Waits = 7, Shore = 0.40f, Step = 12;

    private readonly bool _lives;
    private List<Vector2> _beach = new();
    private SecretDoll? _crab;
    private float _calm, _along, _rest, _digs = -1;
    private int _way = 1, _comesBack;
    private TileRandom _random;

    public CrabSecret(Secrets all) : base(all)
    {
        _random = all.Dice(20);
        _lives = _random.Chance(0.5f);
    }

    public override string Name => "krabban";

    /// <summary>En bit strand i bilden att gå på, sedd ovanifrån: där vattnet börjar nedanför eller ovanför gräset.</summary>
    private List<Vector2> FindBeach()
    {
        var view = All.View;
        List<Vector2> best = new();
        if (!SeesWater(view)) return best;
        for (int side = -1; side <= 1; side += 2)
        {
            var run = new List<Vector2>();
            for (float x = view.Position.X; x < view.End.X; x += Step)
            {
                float? y = null;
                for (float probe = view.Position.Y; probe < view.End.Y; probe += 8)
                {
                    float here = Water(x, probe), next = Water(x, probe + 8 * side);
                    if (here >= Shore || next < Shore) continue;
                    if (run.Count > 0 && Mathf.Abs(probe - run[^1].Y) > 14) continue;
                    y = probe;
                    break;
                }
                var tile = WorldView.TileAt(new Vector2(x, y ?? 0));
                if (y is { } shore && All.InTheClear(new Vector2(x, shore)) && Map.Inside(tile) && Map.TerrainAt(tile) is Terrain.Clearing or Terrain.Meadow or Terrain.Water) run.Add(new Vector2(x, shore));
                else
                {
                    if (run.Count > best.Count) best = run;
                    run = new List<Vector2>();
                }
            }
            if (run.Count > best.Count) best = run;
        }
        return best.Count < 8 ? new() : best.Take(26).ToList();
    }

    /// <summary>Att leta efter strandlinjen kostar några millisekunder. Finns det inget vatten i bilden är det inte värt det.</summary>
    private bool SeesWater(Rect2 view)
    {
        var (a, b) = (WorldView.TileAt(view.Position), WorldView.TileAt(view.End));
        for (int y = a.Y; y <= b.Y; y++)
        for (int x = a.X; x <= b.X; x++)
            if (new TilePoint(x, y) is var p && Map.Inside(p) && Map.TerrainAt(p) == Terrain.Water) return true;
        return false;
    }

    private float Water(float x, float y) => World.Field.Sample(new Vector2(x, y) / T, Ground.Water);

    public override void Show(float seconds)
    {
        if (_crab is not { } crab)
        {
            if (!_lives || Now < _comesBack) return;
            _calm = All.Zoom >= 0.95f && All.IsCalm && All.Still > 1 ? _calm + seconds : 0;
            if (_calm < Waits) return;
            _calm = 0;
            Emerge();
            return;
        }
        if (seconds <= 0) return;
        if (_digs >= 0)
        {
            _digs += seconds;
            crab.Scale = new Vector2(1, Mathf.Clamp(1 - _digs * 2.2f, 0, 1));
            if (_digs < 0.5f) return;
            Leave();
            return;
        }
        crab.Scale = new Vector2(1, Mathf.Min(1, crab.Scale.Y + seconds * 2));
        if (!All.View.Grow(2 * T).HasPoint(crab.Position))
        {
            Leave();
            return;
        }
        if ((_rest -= seconds) > 0)
        {
            crab.MoveTo(crab.Position, seconds, null);
            return;
        }
        _along += _way * 30 * seconds / Step;
        if (_along < 0 || _along > _beach.Count - 1 || _random.Chance(0.25f * seconds))
        {
            _along = Mathf.Clamp(_along, 0, _beach.Count - 1);
            (_way, _rest) = (_along <= 0 ? 1 : _along >= _beach.Count - 1 ? -1 : -_way, _random.Range(2, 5.5f));
        }
        int i = Mathf.Min((int)_along, _beach.Count - 2);
        crab.MoveTo(_beach[i].Lerp(_beach[i + 1], _along - i), seconds, "ga");
    }

    private void Emerge()
    {
        _beach = FindBeach();
        if (_beach.Count == 0) return;
        _along = _beach.Count / 2f;
        (_digs, _rest) = (-1, 1);
        World.Objects.AddChild(_crab = new SecretDoll("krabba", Size) { Position = _beach[_beach.Count / 2], Scale = new Vector2(1, 0) });
    }

    private void Leave()
    {
        _crab!.QueueFree();
        _crab = null;
        _comesBack = Now + 3 * Minute;
    }

    private bool IsUnder(Vector2 at) => _crab is { } c && c.Middle.DistanceTo(at) < Mathf.Max(16, 12 / All.Zoom);

    public override void Click(Vector2 at)
    {
        if (!IsUnder(at) || _digs >= 0) return;
        _digs = 0;
        World.Effects.Puff(_crab!.Position, 2, 0.4f, exhaust: false);
    }

    public override string? HintAt(Vector2 at) => IsUnder(at) ? "krabba" : null;

    public override void Force()
    {
        Emerge();
        if (_crab is null) GD.PrintErr("--gomt=krabban: det finns ingen strand i bilden.");
    }
}
