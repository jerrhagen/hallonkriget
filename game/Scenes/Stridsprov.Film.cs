using System;
using System.Linq;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.Military;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Game;

/// <summary>
/// Scenerna till trailern, uppställda med provscenens verktyg på kartan grannarna, med hus, skog och gärdsgård runt om:
///
///     --visa=film_monstring   Torpets armé på led framför husväggarna, och Algot som går längs den
///     --visa=film_grannen     Storgårdens suggor, gäss och uppbåd på vägen förbi sina egna hus
///     --visa=film_traktorn    traktorn och cykelkåren i en kurva, med spåren kvar i gräset
///     --visa=film_slaget      båda arméerna på krönet vid hallonsnåret
///     --visa=film_narstrid    ett litet slag på samma ställe, för närbilden, och några som bara skulle förbi
///     --visa=film_rasten      två arméer på var sin sida om gränsmuren när klockan slår för kaffe
///     --visa=film_slutet      kvällen efter: Algot och Holger, Sixten och Major, och lamporna i båda husen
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
            case "film_traktorn": Wheels(); return true;
            case "film_slaget": Battle(); return true;
            case "film_narstrid": Scuffle(); return true;
            case "film_rasten": Truce(); return true;
            case "film_slutet": Evening(); return true;
            default: return false;
        }
    }

    // ---- Kulissen ----

    /// <summary>Scenen läggs på ett eget ställe på kartan, och allt som växer på den ytan röjs.</summary>
    private void Stage(int x, int y, int halfWidth, int halfHeight)
    {
        Middle = new(x, y);
        Clear(halfWidth, halfHeight);
    }

    /// <summary>
    /// Krönet mitt emellan gårdarna. Hallonsnåret står kvar i bildens överkant och gränsmuren går rakt igenom, så det är bara
    /// det som skulle stå i vägen på själva krönet som röjs.
    /// </summary>
    private void Ridge(int x, int y = 25)
    {
        Middle = new(47, 25);
        Ground(Terrain.Clearing, -14, -2, 15, 8);
        Grove((-7, -4), (-6, -5), (-8, -5), (-5, -6), (7, -4), (6, -5), (8, -5), (-9, 5), (-8, 6), (9, 5), (8, 6));
        Middle = new(x, y);
    }

    /// <summary>Några träd för sig, mer som en dunge än som en skog.</summary>
    private void Grove(params (int X, int Y)[] trees)
    {
        foreach (var (x, y) in trees)
            if (State.Map.Inside(At(x, y)) && State.Map.OccupantAt(At(x, y)) == 0) State.Map.SetTerrain(At(x, y), Terrain.Forest);
    }

    private void Fence(byte owner, string kind, int x0, int x1, int y, params int[] gaps)
    {
        for (int x = x0; x <= x1; x++)
            if (!gaps.Contains(x)) House(owner, kind, At(x, y));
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

    /// <summary>Den lyder order mot en plats, i stället för att bara stå uppställd.</summary>
    private void March(Group group, int dx, int dy) => Call(State, "MoveGroup", group.Owner, group.Id, At(dx, dy));

    private void Decorate(Group group, params int[] who)
    {
        foreach (int i in who.Where(i => i < group.Members.Count)) Set(State.People.First(p => p.Id == group.Members[i]), nameof(Person.Medal), true);
    }

    // ---- Scenerna ----

    /// <summary>
    /// Stilla led på gårdsplanen, bredvid husen de kom ifrån: krattorna vid logen och hönsen vid hönshuset. Husen står lika
    /// långt ner som leden, så att båda får plats ovanför skylten. Kameran går från huset och längs ledet.
    /// </summary>
    private void Muster()
    {
        Stage(29, 25, 13, 7);
        Grove((-13, -5), (-9, -3), (-8, -4), (-7, -3), (-6, -4), (-6, -3), (-5, -4), (-4, -3), (-3, -4), (0, -4), (3, -4), (4, -3), (5, -4), (6, -3), (7, -3), (7, -4), (8, -4), (9, -3), (12, -4));
        House(0, "logen", At(-12, -3));
        House(0, "smedjan", At(-2, -2), staffed: true);
        House(0, "honshuset", At(1, -2), staffed: true);
        House(0, "vedboden", At(10, -1), staffed: true);
        Trail((-13, 1), (13, 1));
        Fence(0, "gardsgard", -9, 9, 3, 2, 3);
        Decorate(Squad(0, "rafsbrigaden", 12, At(-6, -1), South, 6), 2, 7);
        Squad(0, "honschocktruppen", 10, At(6, -1), South, 5);
    }

    /// <summary>Allt kommer på vägen förbi grannens uthus, i en lång rad mellan husväggarna och gärdsgården.</summary>
    private void Neighbour()
    {
        Stage(70, 24, 16, 7);
        Grove((-15, -5), (-14, -5), (-13, -6), (-10, -5), (-9, -6), (-3, -6), (-2, -6), (3, -6), (4, -6), (8, -6), (-15, 4), (-14, 5), (-6, 4), (-5, 4), (4, 4), (5, 5));
        House(1, "boden", At(-12, -4));
        House(1, "vedboden", At(-9, -3), staffed: true);
        House(1, "grisstian", At(-7, -4), staffed: true);
        House(1, "ladugarden", At(-4, -5), staffed: true);
        House(1, "maskinhallen", At(0, -5), staffed: true);
        House(1, "smedjan", At(4, -4), staffed: true);
        House(1, "gashagen", At(7, -4), staffed: true);
        Trail((-16, -2), (12, -2));
        Trail((-16, -1), (12, -1));
        Fence(1, "gardsgard", -14, 9, 1, -6, -5);
        var pigs = Squad(1, "flaskkavalleriet", 5, At(1, -2), West, 2);
        var geese = Squad(1, "gasskvadronen", 8, At(5, -2), West, 2);
        var rakes = Squad(1, "rafsbrigaden", 10, At(10, -2), West, 2);
        March(pigs, -15, -2);
        March(geese, -11, -2);
        March(rakes, -6, -2);
    }

    /// <summary>Traktorn först och cyklarna efter, förbi maskinhallen och runt hörnet ner på ängen.</summary>
    private void Wheels()
    {
        Stage(68, 24, 13, 8);
        Ground(Terrain.Meadow, -8, 0, 9, 7);
        Grove((-11, -5), (-10, -6), (-7, -5), (-6, -6), (0, -6), (1, -6), (9, -5), (10, -6), (-11, 4), (-10, 5), (10, 5), (9, 6));
        House(1, "maskinhallen", At(2, -4), staffed: true);
        House(1, "ladugarden", At(-2, -4), staffed: true);
        House(1, "boden", At(-5, -3));
        House(1, "vedboden", At(6, -2), staffed: true);
        Fence(1, "gardsgard", -9, -4, 0);
        (int, int)[] bend = { (3, 0), (0, 1), (-1, 3), (-5, 5), (-11, 5) };
        Round(1, "traktorn", 1, 1, (6, 0), bend);
        Round(1, "cykelkaren", 6, 3, (11, 0), bend);
    }

    /// <summary>Torpet håller krönet nedanför snåret, och Storgården kommer över gränsmuren. Suggorna stormar, och hönsen tar gässen.</summary>
    private void Battle()
    {
        Ridge(44);
        var forks = Squad(0, "hogaffelgardet", 6, At(-2, 0), East, 3);
        var rakes = Squad(0, "rafsbrigaden", 14, At(-2, 3), East, 5);
        var hens = Squad(0, "honschocktruppen", 8, At(-3, 6), East, 4);
        Squad(0, "slangbellepojkarna", 6, At(-6, 2), East, 6);
        Squad(0, "gubben", 1, At(-6, -1), East, 1);
        var catapult = Squad(0, "vedkatapulten", 1, At(-7, 5), East, 1);
        var guard = Squad(1, "hogaffelgardet", 6, At(3, 0), West, 3);
        var pigs = Squad(1, "flaskkavalleriet", 5, At(6, 3), West, 5);
        var drangar = Squad(1, "rafsbrigaden", 14, At(5, 2), West, 4);
        var geese = Squad(1, "gasskvadronen", 8, At(4, 6), West, 4);
        Squad(1, "slangbellepojkarna", 5, At(9, 1), West, 5);
        Squad(1, "gubben", 1, At(7, -1), West, 1);
        Decorate(rakes, 1, 5);
        Decorate(guard, 2);
        Attack(forks, guard);
        Attack(guard, forks);
        Attack(rakes, drangar);
        Attack(drangar, rakes);
        Attack(hens, geese);
        Attack(geese, hens);
        Attack(pigs, rakes);
        Attack(catapult, drangar);
        _storms.Add(pigs);
    }

    /// <summary>
    /// Sexton mot sexton nedanför snåret, för kameran som står mitt i. De möts uppifrån och nerifrån, så att paren hamnar bredvid
    /// varandra och fyller bilden, och så att man ser folket framifrån och bakifrån. Två från gårdarna skulle bara förbi.
    /// </summary>
    private void Scuffle()
    {
        Ridge(42);
        Group[] Side(byte owner, int y, int facing) => new[]
        {
            Squad(owner, "rafsbrigaden", 10, At(-1, y), facing, 5), Squad(owner, "hogaffelgardet", 4, At(3, y), facing, 3),
            Squad(owner, "slangbellepojkarna", 2, At(0, 3 * y), facing, 2),
        };
        Meet(Side(0, 2, North).ToList(), Side(1, -1, South).ToList());
        Bystander(0, -5, 1, "barare");
        Bystander(1, 6, 0, "barare");
    }

    /// <summary>
    /// Två led går upp till gränsmuren och ställer sig öga mot öga. Så slår klockan, alla sätter sig och kaffet kommer ut. Soldater med en
    /// fiende inom synhåll (sex rutor) sätter sig inte, så det är sju rutor mellan leden, och där står snåret.
    /// </summary>
    private void Truce()
    {
        Ridge(47, 23);
        // Den som ser en fiende sätter sig inte, så leden stannar tio rutor från varandra.
        March(Squad(0, "hogaffelgardet", 4, At(-8, 1), East, 4), -6, 1);
        March(Squad(0, "rafsbrigaden", 8, At(-9, 1), East, 4), -7, 1);
        March(Squad(1, "hogaffelgardet", 4, At(9, 1), West, 4), 7, 1);
        March(Squad(1, "rafsbrigaden", 8, At(10, 1), West, 4), 8, 1);
        foreach (var (owner, x, y) in new[] { ((byte)0, -11, 0), ((byte)0, -11, 2), ((byte)1, 12, 0), ((byte)1, 12, 2) })
        {
            var server = Squad(owner, "kaffedrangen", 1, At(x, y), owner == 0 ? East : West, 1);
            Set(State.People.First(q => q.Id == server.Members[0]), nameof(Person.TrayCoffee), 10);
        }
        Set(State, nameof(GameState.TickCount), Data.Combat.BreakEveryTicks - 40);
    }

    /// <summary>
    /// Kvällen efter. Torpet och Storgården har ställts alldeles intill snåret, så att båda får plats i en bild: rök ur skorstenarna,
    /// ljus i fönstren, Algot och Holger på var sin sida. Klockan i matchen är den då Sixten och Major ser på varandra vid snåret.
    /// </summary>
    private void Evening()
    {
        Middle = new(47, 22);
        Ground(Terrain.Clearing, -10, 1, 11, 7);
        Ground(Terrain.Meadow, -3, 3, 5, 7);
        Grove((-9, -4), (-8, -5), (-6, -5), (-9, -2), (10, -4), (9, -5), (7, -5), (10, -2), (-9, 5), (-8, 6), (10, 5), (9, 6));
        House(0, "stugan", At(-7, -2));
        House(0, "vedboden", At(-9, 0), staffed: true);
        House(0, "brunnen", At(-6, 3));
        House(1, "mangardsbyggnaden", At(6, -2));
        House(1, "vedboden", At(10, 0), staffed: true);
        House(1, "brunnen", At(7, 3));
        Fence(0, "gardsgard", -8, -4, 5);
        Fence(1, "gardsgard", 5, 9, 5);
        Trail((-6, 1), (-6, 2), (-2, 2));
        Trail((7, 1), (7, 2), (3, 2));
        Squad(0, "gubben", 1, At(-4, 2), East, 1);
        Squad(1, "gubben", 1, At(5, 2), West, 1);
        Set(State, nameof(GameState.TickCount), 4000);
    }
}
