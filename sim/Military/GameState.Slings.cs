using System.Collections.Generic;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Determinism;
using Hallonkriget.Sim.Events;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.Military;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Sim;

/// <summary>
/// Det gubbarna lämnar efter sig på marken: Algots vedslunga, som kastar en stund, och det en gubbe hade i fickan när han gick hem
/// sur. Båda ligger på en ruta utan att vara i vägen.
/// </summary>
public sealed partial class GameState
{
    private readonly List<Sling> _slings = new();
    private readonly List<LostThing> _lostThings = new();

    /// <summary>Vedslungorna som står på kartan, högst en per gård.</summary>
    public IReadOnlyList<Sling> Slings => _slings;

    /// <summary>Det som gubbarna har tappat ur fickan och som ingen har tagit upp.</summary>
    public IReadOnlyList<LostThing> LostThings => _lostThings;

    // ---- Vedslungan ----

    private int BuildSling(Person hero, HeroTrick t)
    {
        _slings.Add(new Sling(hero.Owner, hero.Tile, TickCount, TickCount + t.Ticks));
        return 1;
    }

    private void UpdateSlings()
    {
        for (int i = _slings.Count - 1; i >= 0; i--)
        {
            var sling = _slings[i];
            int by = Toppler(sling);
            if (by < 0 && TickCount < sling.Until && !_players[sling.Owner].Defeated)
            {
                Throw(sling);
                continue;
            }
            _slings.RemoveAt(i);
            var t = SlingRules(sling.Owner);
            // Den som blir av med sin får bygga en ny direkt, om det finns ved. På ett slagfält gör det inte det.
            if (!IsBattlefield) _players[sling.Owner].AbilityReadyAt[t.Index] = TickCount;
            Emit(new GameEvent(GameEventKind.SlingDown, sling.Owner, by, At: sling.Tile));
        }
    }

    private HeroTrick SlingRules(byte owner)
    {
        foreach (var t in Data.Heroes.Abilities)
            if (t.Kind == TrickKind.Sling && t.Faction == _players[owner].Faction) return t;
        throw new System.InvalidOperationException("Den som har en vedslunga har egenskapen");
    }

    /// <summary>Den första fienden som står intill slungan och välter den, eller -1. Den som är mitt i ett steg eller står på led hinner inte.</summary>
    private int Toppler(Sling sling)
    {
        foreach (var p in _people)
            if (IsFoeOf(sling, p) && Chebyshev(p.Tile, sling.Tile) <= 1 && p.StepProgress >= p.StepTotal && p.PauseTicks == 0 && !IsInChurch(p)) return p.Id;
        return -1;
    }

    private bool IsFoeOf(Sling sling, Person p) =>
        p.Role == PersonRole.Soldier && p.Job == PersonJob.Soldiering && p.Mood > 0 && !Data.Units[p.Unit].Server && AreEnemies(p.Owner, sling.Owner);

    /// <summary>
    /// Kastar på den närmaste soldaten som gården ser. Veden slår ner på rutan eller en av dem intill, och träffar den första som står
    /// där, som skottet från en slangbella. Under kyrktiden vilar den som allt annat.
    /// </summary>
    private void Throw(Sling sling)
    {
        var t = SlingRules(sling.Owner);
        if (TickCount - (sling.LastThrowAt < 0 ? sling.BuiltAt : sling.LastThrowAt) < t.EveryTicks || IsChurchTime) return;
        Person? target = null;
        int nearest = t.Radius + 1;
        foreach (var p in _people)
        {
            if (Chebyshev(p.Tile, sling.Tile) is var d && d >= nearest || !IsFoeOf(sling, p) || !Sees(sling.Owner, p)) continue;
            (nearest, target) = (d, p);
        }
        if (target is null) return;
        sling.LastThrowAt = TickCount;
        var at = new TilePoint(target.Tile.X + Rng.Range(-1, 1), target.Tile.Y + Rng.Range(-1, 1));
        Person? hit = null;
        foreach (var p in _people)
            if (p.Tile == at && IsFoeOf(sling, p))
            {
                hit = p;
                break;
            }
        Emit(new GameEvent(GameEventKind.SlingThrew, sling.Owner, Target: hit?.Id ?? -1, At: at));
        if (hit is not null) Hurt(hit, OnField(IntMath.Max(1, t.Attack - Data.Units[hit.Unit].Defence)), null);
    }

    // ---- Det han tappade ----

    /// <summary>
    /// Gubben går hem sur. Det han hade i fickan ligger kvar där han stod, de egna omkring honom tappar humör och fienderna får lika
    /// mycket. Ingen går hem bara för det: den som har minst kvar har ett humör kvar.
    /// </summary>
    private void HeroLeaves(Person hero)
    {
        var rules = Data.Heroes;
        foreach (var p in _people)
        {
            if (p.Id == hero.Id || p.Inside || Chebyshev(p.Tile, hero.Tile) > rules.LeavesRadius) continue;
            if (p.Owner == hero.Owner && p.Mood > 0) p.Mood = IntMath.Max(1, p.Mood - OnField(rules.LeavesMood));
            else if (AreEnemies(p.Owner, hero.Owner) && p.Role == PersonRole.Soldier) Cheer(p, OnField(rules.LeavesMood));
        }
        var player = _players[hero.Owner];
        if (player.Pocket < 0) return;
        _lostThings.Add(new LostThing(player.Pocket, hero.Tile));
        Emit(new GameEvent(GameEventKind.PocketDropped, hero.Owner, Person: hero.Id, At: hero.Tile, Trick: player.Pocket));
        player.Pocket = -1;
    }

    /// <summary>Den gubbe, Sixten eller Major som kommer intill tar upp det, om fickan är tom. Vems det var spelar ingen roll.</summary>
    private void FindLostThings()
    {
        for (int i = _lostThings.Count - 1; i >= 0; i--)
        {
            var lost = _lostThings[i];
            if (Finder(lost) is not (>= 0 and var player, var hero)) continue;
            _lostThings.RemoveAt(i);
            _players[player].Pocket = lost.Thing;
            Emit(new GameEvent(GameEventKind.PocketFound, (byte)player, Person: hero, At: lost.Tile, Trick: lost.Thing));
        }
    }

    private (int Player, int Hero) Finder(LostThing lost)
    {
        foreach (var p in _people)
            if (p.Job == PersonJob.Soldiering && IsHero(p) && Chebyshev(p.Tile, lost.Tile) <= 1 && _players[p.Owner].Pocket < 0) return (p.Owner, p.Id);
        foreach (var s in _scouts)
            if (s is { IsOut: true, State: not Scouts.ScoutState.Fleeing } && Chebyshev(s.Tile, lost.Tile) <= 1 && _players[s.Owner].Pocket < 0) return (s.Owner, -1);
        return (-1, -1);
    }

    /// <summary>Det som ligger där ett hus ställs ut flyttas till dörren, som det bärarna har tappat.</summary>
    private void MoveLostThingsFromUnder(Building b)
    {
        foreach (var lost in _lostThings)
            if (b.Covers(lost.Tile)) lost.Tile = b.Entrance;
    }

    private void AddSlingsToHash(ref StateHasher h)
    {
        h.Add(_slings.Count);
        foreach (var s in _slings) s.AddToHash(ref h);
        h.Add(_lostThings.Count);
        foreach (var l in _lostThings) l.AddToHash(ref h);
    }
}
