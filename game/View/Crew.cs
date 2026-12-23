using System.Collections.Generic;
using Godot;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Game.View;

/// <summary>
/// Hantlangarna på ett bygge. Simuleringen säger bara att de bygger, och har dem stående vid dörren hela tiden. Här går
/// de runt på tomten till det som BuildSite säger att de gör, klättrar uppför stegen och kliver ner igen när de är klara.
/// </summary>
public sealed class Crew
{
    /// <summary>Världspixlar per tick: en hantlangare går lugnt mellan sysslorna och klättrar långsammare.</summary>
    private const float Walk = 7.5f, Climb = 5;

    private sealed class Builder
    {
        public Vector2 At;
        public float Lift, Before;
        public string? Motion;
        public int Side = 1, SeenAt, Admires;
        public int Site;
    }

    private readonly WorldView _world;
    private readonly Dictionary<int, Builder> _builders = new();
    private readonly List<int> _gone = new();

    public Crew(WorldView world) => _world = world;

    /// <summary>Det här bygget blev klart: de som arbetade där tittar på det en stund.</summary>
    public void Finished(int building, int tick)
    {
        foreach (var b in _builders.Values)
            if (b.Site == building) b.Admires = tick + 26;
    }

    /// <summary>
    /// Var hantlangaren står efter det här ticket, räknat från sim, eller null när hen inte bygger och är nere på marken.
    /// </summary>
    public Vector2? Step(Person p, GameState state, Vector2 sim, Vector2 now)
    {
        bool works = p.Job == PersonJob.Building && !p.IsMoving && _world.HouseOf(p.Target)?.Site is not null;
        if (!_builders.TryGetValue(p.Id, out var b))
        {
            if (!works) return null;
            _builders[p.Id] = b = new Builder { At = now };
        }
        b.SeenAt = state.TickCount;
        b.Before = b.Lift;
        if (!works)
        {
            // Klar, eller på väg till något annat: först ner från taket
            b.Motion = null;
            if (b.Lift > 0)
            {
                b.Lift = Mathf.Max(0, b.Lift - Climb * 1.6f);
                b.Motion = "stampa";
                return b.At - sim;
            }
            if (state.TickCount < b.Admires && p.Job == PersonJob.Idle) return b.At - sim;
            _builders.Remove(p.Id);
            return null;
        }

        var site = _world.HouseOf(p.Target)!.Site!;
        b.Site = p.Target;
        int index = 0;
        foreach (var q in state.People)
            if (q.Id < p.Id && q.Target == p.Target && q.Job == PersonJob.Building) index++;
        var (at, lift, motion, side) = site.Place(index, state.TickCount);
        b.Side = side;
        bool up = b.Lift > 1, high = lift > 1;
        if (high && !up)
        {
            // Till stegen och upp
            var foot = site.LadderFoot ?? at;
            if (Go(b, foot)) b.Lift = Mathf.Min(lift, b.Lift + Climb);
            b.Motion = "stampa";
        }
        else if (up && !high)
        {
            var foot = site.LadderFoot ?? at;
            if (Go(b, new Vector2(foot.X, b.At.Y))) b.Lift = Mathf.Max(0, b.Lift - Climb);
            b.Motion = "stampa";
        }
        else if (up)
        {
            // Uppe på stegen först till rätt höjd, sedan i sidled
            float off = lift - b.Lift;
            b.Lift += Mathf.Clamp(off, -Climb, Climb);
            bool there = Mathf.Abs(off) < Climb * 3 && Go(b, at);
            b.Motion = there ? motion : "stampa";
        }
        else b.Motion = Go(b, at) ? motion : null;
        if (b.Lift > 0) site.Climbed(state.TickCount);
        if (b.Motion == motion && state.TickCount % 7 == p.Id % 7) site.WorkDust(b.At, b.Lift, motion, side);
        return b.At - sim;
    }

    private static bool Go(Builder b, Vector2 to)
    {
        b.At = b.At.MoveToward(to, Walk);
        return b.At.DistanceTo(to) < 5;
    }

    /// <summary>Hur högt över marken figuren ritas, mjukt mellan två tick.</summary>
    public float LiftOf(int person, float alpha) => _builders.Count > 0 && _builders.TryGetValue(person, out var b) ? Mathf.Lerp(b.Before, b.Lift, alpha) : 0;

    /// <summary>Rörelsen och åt vilket håll hen tittar, eller null för det vanliga.</summary>
    public (string? Motion, int Side)? Doing(int person) => _builders.TryGetValue(person, out var b) ? (b.Motion, b.Side) : null;

    /// <summary>Står hen och ser på sitt färdiga bygge?</summary>
    public bool Admires(int person, int tick) => _builders.TryGetValue(person, out var b) && tick < b.Admires && b.Lift <= 0;

    /// <summary>Glömmer dem som inte finns längre.</summary>
    public void Forget(int tick)
    {
        if (_builders.Count == 0 || tick % 50 != 0) return;
        _gone.Clear();
        foreach (var (id, b) in _builders) if (tick - b.SeenAt > 20) _gone.Add(id);
        foreach (int id in _gone) _builders.Remove(id);
    }
}
