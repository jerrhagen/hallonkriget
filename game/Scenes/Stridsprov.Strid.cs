using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Hallonkriget.Game.View;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.Military;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Game;

/// <summary>
/// Cyklarna, ekipagen och djuren i strid, vart och ett för sig mot några räfsor: hur de slåss, och hjulspåren in i striden och ut ur den.
///
///     --visa=strid_cyklar     Cykelkåren stormar, kliver av, slåss till fots, sitter upp och kör hem (strid_cyklar_lodrat: uppifrån och ner)
///     --visa=strid_cyklar_forlust   samma, men de förlorar och går hem
///     --visa=strid_traktor|strid_skrinda|strid_piska|strid_katapult|strid_rosa|strid_suggor|strid_hons|strid_gass
///
/// --studs=20 spelar så många sekunder utan bilder och säger hur mycket var och en rörde sig fram och tillbaka medan hen slogs på sin ruta.
/// Kör Godot med --headless --fixed-fps 30.
/// </summary>
public partial class Stridsprov
{
    /// <summary>Den som ska hem när fienden är slagen, och vart.</summary>
    private readonly List<(Group Group, TilePoint To)> _goHome = new();

    private bool FightScene(string name)
    {
        if (!name.StartsWith("strid_")) return false;
        Ground(Terrain.Meadow, -14, -9, 14, 9);
        switch (name)
        {
            case "strid_cyklar": Duel(("cykelkaren", 6, 3), ("rafsbrigaden", 5, 5), mood: 45, storms: true); break;
            case "strid_cyklar_lodrat": Duel(("cykelkaren", 6, 3), ("rafsbrigaden", 5, 5), mood: 45, storms: true, upright: true); break;
            case "strid_cyklar_forlust": Duel(("cykelkaren", 4, 2), ("hogaffelgardet", 6, 6), mood: 100); break;
            case "strid_traktor": Duel(("traktorn", 1, 1), ("rafsbrigaden", 4, 4), mood: 100); break;
            case "strid_skrinda": Duel(("hoskrindan", 1, 1), ("rafsbrigaden", 4, 4), mood: 100); break;
            case "strid_suggor": Duel(("flaskkavalleriet", 4, 2), ("rafsbrigaden", 5, 5), mood: 100, storms: true); break;
            case "strid_piska": Duel(("angpiskan", 1, 1), ("rafsbrigaden", 4, 4), mood: 100, owner: 0); break;
            case "strid_katapult": Duel(("vedkatapulten", 1, 1), ("rafsbrigaden", 4, 4), mood: 100, owner: 0); break;
            case "strid_rosa": Duel(("rosa", 1, 1), ("rafsbrigaden", 4, 4), mood: 100, owner: 0); break;
            case "strid_hons": Duel(("honschocktruppen", 8, 4), ("rafsbrigaden", 4, 4), mood: 100, owner: 0); break;
            default: Duel(("gasskvadronen", 6, 3), ("rafsbrigaden", 4, 4), mood: 100, owner: 0); break;
        }
        Fuel();
        return true;
    }

    private void Duel((string Unit, int Count, int Columns) who, (string Unit, int Count, int Columns) against, int mood, byte owner = 1, bool storms = false, bool upright = false)
    {
        int far = storms ? 6 : 5, side = owner == 1 ? 1 : -1;
        TilePoint Spot(int d) => upright ? At(0, -d) : At(side * d, 0);
        int ahead = upright ? South : owner == 1 ? West : East, back = (ahead + 4) % 8;
        var ours = Squad(owner, who.Unit, who.Count, Spot(far), ahead, who.Columns);
        var theirs = Squad((byte)(1 - owner), against.Unit, against.Count, Spot(-1), back, against.Columns);
        foreach (var p in State.People.Where(p => p.Group == theirs.Id && p.Owner == theirs.Owner)) Set(p, nameof(Person.Mood), State.MaxMood(p) * mood / 100);
        Attack(ours, theirs);
        if (!storms) Attack(theirs, ours);
        else _storms.Add(ours);
        _goHome.Add((ours, Spot(far + 2)));
    }

    /// <summary>När fienden har gett upp väntar de en liten stund, och sedan får de order att gå hem.</summary>
    private void OrderHome()
    {
        for (int i = _goHome.Count - 1; i >= 0; i--)
        {
            var (group, to) = _goHome[i];
            if (State.TickCount < 60 || State.People.Any(p => p.Unit >= 0 && p.Owner != group.Owner && p.Job == PersonJob.Soldiering)) continue;
            _restedAt ??= State.TickCount;
            if (State.TickCount - _restedAt < 45) continue;
            if (!group.IsEmpty) Call(State, "MoveGroup", group.Owner, group.Id, to);
            _goHome.RemoveAt(i);
        }
    }

    private int? _restedAt;

    // ---- Mätningen ----

    private sealed class Bounce
    {
        public Vector2 At, Turn;
        public float Way, Sums;
        public int Back, Frames;
    }

    private readonly Dictionary<int, Bounce> _bounces = new();
    private int _bounceFrames, _bounceTo;

    /// <summary>Hur långt figuren flyttade sig i bild medan simuleringen sade att hen stod på sin ruta och slogs, och hur ofta hen vände om. Sant när det är klart.</summary>
    private bool Bounced(WorldView world)
    {
        foreach (var p in State.People)
        {
            if (p.Unit < 0 || world.ViewOf(p.Id) is not { } view || !view.Visible) continue;
            var at = Lay.Ground(view.GetChildren().OfType<Klippdocka>().First().GlobalPosition);
            if (!_bounces.TryGetValue(p.Id, out var b)) _bounces[p.Id] = b = new Bounce { At = at, Turn = at };
            bool fights = p.CombatTicks > 0 && p.StepProgress >= p.StepTotal && p.Job == PersonJob.Soldiering;
            if (!fights)
            {
                (b.At, b.Turn) = (at, at);
                continue;
            }
            b.Frames++;
            b.Sums += b.At.DistanceTo(at);
            // Ett varv: minst fem pixlar åt ett håll och sedan lika långt tillbaka
            var gone = at - b.Turn;
            if (gone.Length() > b.Way) b.Way = gone.Length();
            else if (b.Way > 5 && gone.Length() < b.Way - 5) (b.Back, b.Turn, b.Way) = (b.Back + 1, at, 0);
            b.At = at;
        }
        if (++_bounceFrames < _bounceTo) return false;
        foreach (var units in _bounces.Where(b => b.Value.Frames > 0 && State.People.Any(p => p.Id == b.Key && p.Unit >= 0)).GroupBy(b => Data.Units[State.People.First(p => p.Id == b.Key).Unit].Id))
        {
            float seconds = units.Sum(b => b.Value.Frames) / 30f;
            GD.Print(FormattableString.Invariant($"studs {units.Key}: {units.Sum(b => b.Value.Back) / seconds:F2} vändningar i sekunden, {units.Sum(b => b.Value.Sums) / seconds:F0} pixlar/s ({seconds:F0} s i strid)"));
        }
        GD.Print($"spåren {world.Traces.Sum():x16} vid tick {State.TickCount}, summa {State.Hash():x16}");
        return true;
    }
}
