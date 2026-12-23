using System;
using System.Linq;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.Military;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Game;

/// <summary>
/// Scenerna till trailern, uppställda med provscenens verktyg och med en gård runt om:
///
///     --visa=film_monstring   Torpets armé på led framför logen
///     --visa=film_grannen     Storgårdens traktor, suggor och gäss på väg åt väster
///     --visa=film_slaget      båda arméerna på gärdet mellan gårdarna
///     --visa=film_rasten      två arméer på väg mot varandra när klockan slår för kaffe
///     --visa=film_muren       katapulten mot en gärdsgård
///
/// Slagen spelas av simuleringen, så de blir annorlunda när reglerna ändras. Det är meningen: filmen ska visa spelet.
/// </summary>
public partial class Stridsprov
{
    private bool FilmScene(string name)
    {
        switch (name)
        {
            case "film_monstring": Muster(); return true;
            case "film_grannen": Neighbour(); return true;
            case "film_slaget": Battle(); return true;
            case "film_rasten": Truce(); return true;
            case "film_muren": Wall(); return true;
            default: return false;
        }
    }

    // ---- Kulissen ----

    /// <summary>En röjd äng med skog bakom, så att bilden har en överkant.</summary>
    private void Glade(int forestTo = -6)
    {
        Clear(18, 12);
        for (int y = -12; y <= forestTo; y++)
        for (int x = -18; x <= 18; x++)
        {
            // Skogsbrynet går i vågor.
            int edge = forestTo - (Math.Abs(x * 7 + 3) % 5 < 2 ? 1 : 0);
            if (y <= edge && State.Map.OccupantAt(At(x, y)) == 0) State.Map.SetTerrain(At(x, y), Terrain.Forest);
        }
    }

    private void Ground(Terrain terrain, int x0, int y0, int x1, int y1)
    {
        for (int y = y0; y <= y1; y++)
        for (int x = x0; x <= x1; x++)
            if (State.Map.OccupantAt(At(x, y)) == 0) State.Map.SetTerrain(At(x, y), terrain);
    }

    /// <summary>Upptrampad stig mellan hörnen, runt det som står i vägen.</summary>
    private void Trail(params (int X, int Y)[] corners)
    {
        for (int i = 0; i + 1 < corners.Length; i++)
        {
            var (a, b) = (corners[i], corners[i + 1]);
            int steps = Math.Max(Math.Abs(b.X - a.X), Math.Abs(b.Y - a.Y));
            for (int s = 0; s <= steps; s++)
            {
                var p = At(a.X + (b.X - a.X) * s / Math.Max(steps, 1), a.Y + (b.Y - a.Y) * s / Math.Max(steps, 1));
                if (State.Map.OccupantAt(p) == 0) State.Map.SetPath(p, PathState.Trodden);
            }
        }
    }

    /// <summary>Torpets hus i bildens vänstra kant och Storgårdens i den högra, med gärdet emellan.</summary>
    private void TwoFarms()
    {
        Glade();
        Ground(Terrain.RaspberryThicket, -1, -5, 1, -4);
        House(0, "stugan", At(-12, -5));
        House(0, "logen", At(-8, -5));
        House(0, "vedboden", At(-4, -4), staffed: true);
        House(0, "honshuset", At(-11, 2), staffed: true);
        House(1, "mangardsbyggnaden", At(9, -5));
        House(1, "boden", At(6, -4));
        House(1, "vedtraven", At(4, -4), staffed: true);
        House(1, "ladugarden", At(10, 1), staffed: true);
        foreach (int y in new[] { 3, 4, 5, 6 }) House(1, "gardsgard", At(7, y));
        Trail((-14, -2), (-3, -2));
        Trail((-6, -2), (-6, 5));
        Trail((5, -2), (14, -2));
    }

    /// <summary>Den lyder order mot en plats, i stället för att bara stå uppställd.</summary>
    private void March(Group group, int dx, int dy) => Call(State, "MoveGroup", group.Owner, group.Id, At(dx, dy));

    private void Decorate(Group group, params int[] who)
    {
        foreach (int i in who.Where(i => i < group.Members.Count)) Set(State.People.First(p => p.Id == group.Members[i]), nameof(Person.Medal), true);
    }

    // ---- Scenerna ----

    /// <summary>Stilla led på gårdsplanen. Kameran går längs dem.</summary>
    private void Muster()
    {
        Glade(-5);
        House(0, "stugan", At(-9, -5));
        House(0, "logen", At(-4, -5));
        House(0, "smedjan", At(1, -4), staffed: true);
        House(0, "kvarnen", At(5, -4), staffed: true);
        House(0, "honshuset", At(9, -4), staffed: true);
        Trail((-14, -2), (14, -2));
        Trail((-3, -2), (-3, 6));
        Decorate(Squad(0, "rafsbrigaden", 12, At(-6, 1), South, 6), 2, 7);
        Squad(0, "honschocktruppen", 10, At(1, 1), South, 5);
        Decorate(Squad(0, "slangbellepojkarna", 8, At(6, 1), South, 4), 1);
        Squad(0, "vedkatapulten", 1, At(10, 1), South, 1);
        Squad(0, "gubben", 1, At(-2, 0), South, 1);
    }

    private void Neighbour()
    {
        Glade(-5);
        House(1, "mangardsbyggnaden", At(3, -5));
        House(1, "maskinhallen", At(8, -5), staffed: true);
        House(1, "grisstian", At(-1, -4), staffed: true);
        House(1, "boden", At(-5, -4));
        Trail((-14, -2), (14, -2));
        var pigs = Squad(1, "flaskkavalleriet", 5, At(5, 0), West, 3);
        var tractor = Squad(1, "traktorn", 1, At(8, 2), West, 1);
        var geese = Squad(1, "gasskvadronen", 8, At(9, 0), West, 4);
        var rakes = Squad(1, "rafsbrigaden", 10, At(12, 1), West, 5);
        March(pigs, -11, 0);
        March(tractor, -8, 2);
        March(geese, -9, 0);
        March(rakes, -6, 1);
    }

    private void Battle()
    {
        TwoFarms();
        var forks = Squad(0, "hogaffelgardet", 8, At(-3, -1), East, 4);
        var rakes = Squad(0, "rafsbrigaden", 12, At(-3, 2), East, 6);
        var hens = Squad(0, "honschocktruppen", 10, At(-4, 5), East, 5);
        var slings = Squad(0, "slangbellepojkarna", 8, At(-6, 1), East, 8);
        Squad(0, "gubben", 1, At(-5, -2), East, 1);
        var guard = Squad(1, "hogaffelgardet", 8, At(4, 0), West, 4);
        var drangar = Squad(1, "rafsbrigaden", 12, At(5, 3), West, 6);
        var geese = Squad(1, "gasskvadronen", 6, At(5, 6), West, 6);
        var pigs = Squad(1, "flaskkavalleriet", 3, At(8, 1), West, 3);
        Squad(1, "gubben", 1, At(6, -2), West, 1);
        Decorate(rakes, 1, 5);
        Decorate(guard, 2);
        Attack(forks, guard);
        Attack(guard, forks);
        Attack(rakes, drangar);
        Attack(drangar, rakes);
        Attack(hens, geese);
        Attack(geese, hens);
        Attack(slings, pigs);
        Attack(pigs, rakes);
    }

    /// <summary>Tre rutor före varandra slår klockan tio. Båda sidor sätter sig, och kaffet kommer ut.</summary>
    private void Truce()
    {
        TwoFarms();
        var ours = new[] { Squad(0, "rafsbrigaden", 9, At(-5, 0), East, 5), Squad(0, "hogaffelgardet", 6, At(-5, 4), East, 3) };
        var theirs = new[] { Squad(1, "rafsbrigaden", 9, At(6, 0), West, 5), Squad(1, "hogaffelgardet", 6, At(6, 4), West, 3) };
        Attack(ours[0], theirs[0]);
        Attack(theirs[0], ours[0]);
        Attack(ours[1], theirs[1]);
        Attack(theirs[1], ours[1]);
        foreach (var (owner, x, y) in new[] { ((byte)0, -6, -1), ((byte)0, -7, 3), ((byte)1, 7, -1), ((byte)1, 8, 2) })
        {
            var server = Squad(owner, "kaffedrangen", 1, At(x, y), owner == 0 ? East : West, 1);
            Set(State.People.First(q => q.Id == server.Members[0]), nameof(Person.TrayCoffee), 10);
        }
        Set(State, nameof(GameState.TickCount), Data.Combat.BreakEveryTicks - 50);
    }

    private void Wall()
    {
        TwoFarms();
        // Den mur som byggdes först blir träffad först, så den mitt i bilden kommer först i listan.
        foreach (int y in new[] { 0, -1, 1, 2 }) House(1, "gardsgard", At(5, y));
        Squad(0, "vedkatapulten", 1, At(-2, 0), East, 1);
        Squad(0, "rafsbrigaden", 9, At(-4, 3), East, 3);
        Squad(1, "hogaffelgardet", 8, At(8, 0), West, 8);
    }
}
