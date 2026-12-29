using System;
using System.Collections.Generic;
using System.Linq;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.Military;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Game;

/// <summary>
/// Scenerna till trailern, uppställda med provscenens verktyg på kartan grannarna, med hus, skog och gärdsgård runt om:
///
///     --visa=film_torpet      Torpet före kriget: stugan, brunnen, veden, hönsen, ett potatisland och ett dukat bord
///     --visa=film_omstallning samma gård på samma plats, och ett hus till på varje taktslag (--slag=0.566 är sekunderna mellan dem)
///     --visa=film_gransen     snåret mitt i gränsen, med Torpet på den ena sidan och Storgården på den andra
///     --visa=film_vinden      kvarnen och den mogna säden när det blåser
///     --visa=film_uppbad      Algot framför stugan och hela Torpet på planen (film_uppbad_grannen: Holger och Storgården)
///     --visa=film_skogen      första ledet i kedjan: skogshuggarna fäller var sin gran
///     --visa=film_logen       sista ledet: rekryterna går in i logen och kommer ut som soldater (film_logen_grannen)
///     --visa=film_stickstugan stickerskan på Storgården med mösstången full: i en match hämtas varje mössa så fort den är klar
///     --visa=film_monstring   krattorna och hönsen på led framför logen och hönshuset
///     --visa=film_grannen     Storgårdens suggor och gäss på vägen förbi sina egna hus
///     --visa=film_traktorn    traktorn och cykelkåren i en kurva, med spåren kvar i gräset
///     --visa=film_uppmarsch   Torpets kolonn på vägen genom skogen (film_uppmarsch_grannen: Storgårdens)
///     --visa=film_uppstallda  båda uppbåden i täta led, stilla, strax före slaget
///     --visa=film_storslaget  slaget om hallonsnåret, med alla slags förband på båda sidor
///     --visa=film_honsen      hönsen går till anfall på krönet
///     --visa=film_piskan      Ångpiskan kommer in i slaget
///     --visa=film_rasten      två led på var sin sida om snåret när klockan slår för kaffe
///     --visa=film_mangeln     Algot ställer upp vedmangeln framför smedjan
///     --visa=film_dansbanan   dansbanan i skymningen: en skärmytsling, och Algot byter Storgårdens vimpel mot Torpets
///     --visa=film_slaget_mangeln  leden möts från sidan, med vedmangeln bakom Torpets
///     --visa=film_slaget_pipan  slaget om hallonsnåret, med Holger som blåser i visselpipan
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
            case "film_torpet": Homestead(); return true;
            case "film_omstallning": Homestead(grows: true); return true;
            case "film_gransen": Evening(peace: true); return true;
            case "film_honsen": Charge("honschocktruppen"); return true;
            case "film_piskan": Charge("angpiskan"); return true;
            case "film_vinden": Windmill(); return true;
            case "film_monstring": Muster(); return true;
            case "film_uppbad": CallUp(0); return true;
            case "film_uppbad_grannen": CallUp(1); return true;
            case "film_skogen": Woodland(); return true;
            case "film_logen": Barn(0, "rafsbrigaden"); return true;
            case "film_logen_grannen": Barn(1, "hogaffelgardet"); return true;
            case "film_stickstugan": Knitting(); return true;
            case "film_grannen": Neighbour(); return true;
            case "film_traktorn": Wheels(); return true;
            case "film_uppmarsch": Column(0); return true;
            case "film_uppmarsch_grannen": Column(1); return true;
            case "film_uppstallda": GreatBattle(waits: true); return true;
            case "film_storslaget": GreatBattle(); return true;
            case "film_rasten": Truce(); return true;
            case "film_slutet": Evening(); return true;
            case "film_mangeln": Smithy(); return true;
            case "film_dansbanan": Dance(); return true;
            case "film_slaget_mangeln": MangleInBattle(); return true;
            case "film_slaget_pipan": GreatBattle(); WhistleInBattle(); return true;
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
        if (y >= 23) Grove((-7, -4), (-6, -5), (-8, -5), (-5, -6), (7, -4), (6, -5), (8, -5), (-9, 5), (-8, 6), (9, 5), (8, 6));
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
                if (State.Map.OccupantAt(p) != 0) continue;
                if (State.Map.TerrainAt(p) == Terrain.Forest) State.Map.SetTerrain(p, Terrain.Clearing);
                State.Map.SetPath(p, PathState.Trodden);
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
    /// Torpet där det ligger på kartan, med bara det som behövs: stugan, brunnen, veden, hönsen, en äng och ett dukat bord. grows är samma
    /// gård, samma plats och samma folk, och så reser sig allt det andra, ett hus på varje taktslag (GrowFarm).
    /// </summary>
    private void Homestead(bool grows = false)
    {
        Middle = new(0, 0);
        Ground(Terrain.Clearing, 6, 17, 30, 34);
        for (int x = 5; x <= 31; x++) if (x % 7 != 3) Grove((x, 17), (x, 18), (x, 19 - x % 2));
        for (int y = 20; y <= 32; y++) if (y % 4 != 1) Grove((5, y), (6 - y % 2, y));
        Grove((8, 23), (7, 24), (10, 22), (9, 21), (14, 22), (15, 23), (15, 21), (17, 22), (19, 22), (20, 23), (21, 24), (8, 31), (10, 32), (13, 32), (21, 31), (23, 32));
        Ground(Terrain.Meadow, 18, 23, 20, 25);
        House(0, "vedboden", At(9, 25), staffed: true);
        House(0, "brunnen", At(16, 25), staffed: true);
        var table = House(0, "kafferepet", At(17, 28));
        // Kaffe och bröd, inte hela skafferiet.
        for (int g = 0; g < Data.Goods.Count; g++)
            while (Data.Goods[g].Id is not ("kaffe" or "knackebrod" or "pannkakor") && table.TakeInput(g)) { }
        Fence(0, "gardsgard", 7, 21, 31, 14, 15);
        Trail((9, 26), (12, 27), (17, 27), (21, 27));
        Trail((16, 26), (16, 27));
        // Tre bärare räcker till gården som den är. De andra kommer när det blir krig.
        foreach (var p in State.People.Where(p => p.Owner == 0 && !State.Buildings.Any(b => b.WorkerId == p.Id)).OrderBy(p => p.Role != PersonRole.Carrier).Skip(3).ToList()) Call(State, "RemovePerson", p);
        for (int i = 0; i < 4; i++)
        {
            Call(State, "SpawnPerson", (byte)0, PersonRole.Laborer, At(16 + i, 30));
            Set(State.People[^1], nameof(Person.Mood), 28);
        }
        if (!grows) return;
        (string, int, int)[] order =
        {
            ("sagboden", 15, 22), ("snickarboden", 8, 22), ("ladugarden", 18, 23), ("bagarstugan", 20, 28), ("stickstugan", 9, 28), ("smedjan", 18, 20),
            ("kvarnen", 11, 20), ("logen", 22, 24), ("koket", 23, 28), ("uppfinnarverkstan", 21, 21), ("lillstugan", 8, 30), ("skogshuggarkojan", 15, 19), ("boden", 24, 21), ("farhagen", 25, 27),
        };
        foreach (var house in order) _growing.Enqueue(house);
    }

    // Husen som ska resa sig, och de som gör det nu
    private readonly Queue<(string Id, int X, int Y)> _growing = new();
    private readonly List<(Building House, double From)> _rising = new();
    private float _beat = 0.566f;
    private int _grown;

    /// <summary>
    /// Omställningen till krigsekonomi i den fart som musiken har: ett hus börjar på varje taktslag och står färdigt ett och ett halvt senare, med alla
    /// spelets egna steg i bygget, och med var och ett kommer folk till det.
    /// </summary>
    private void GrowFarm()
    {
        double now = Filmning.Clock;
        if (_growing.Count > 0 && now >= _grown * _beat)
        {
            var (id, x, y) = _growing.Dequeue();
            _grown++;
            var def = Data.Building(id);
            // Det som växte där är redan fällt: det blev huset.
            Ground(Terrain.Clearing, x, y, x + def.Width - 1, y + def.Height);
            Call(State, "AddBuilding", (byte)0, def, At(x, y));
            var b = State.Buildings[^1];
            Trail((b.Entrance.X, b.Entrance.Y), (b.Entrance.X, b.Entrance.Y < 27 ? 27 : 30));
            foreach (var c in b.Def.Cost)
                for (int i = 0; i < c.Count; i++) b.DeliverMaterial(c.Good);
            Call(State, "LevelAtOnce", b);
            _rising.Add((b, now));
            Call(State, "SpawnPerson", (byte)0, _grown % 3 == 0 ? PersonRole.Laborer : PersonRole.Carrier, At(12, 27));
            if (_grown == 9) March(Squad(0, "rafsbrigaden", 16, At(29, 27), West, 2), -14, 27);
        }
        for (int i = _rising.Count - 1; i >= 0; i--)
        {
            var (b, from) = _rising[i];
            int goal = (int)(b.Def.BuildTicks * Math.Min(1, (now - from) / (1.5 * _beat)));
            while (b.WorkDone < goal && !b.AddWork()) { }
            if (b.Stage != BuildingStage.Done) continue;
            _rising.RemoveAt(i);
            Furnish(b);
        }
    }

    /// <summary>Kvarnen vid en mogen åker, med stigen emellan: där syns det när det blåser.</summary>
    private void Windmill()
    {
        Stage(20, 26, 14, 8);
        Grove((-9, -5), (-8, -6), (-6, -6), (-1, -6), (0, -5), (2, -6), (4, -5), (5, -6), (7, -5), (9, -6), (10, -5), (-10, 4), (-9, 5));
        House(0, "kvarnen", At(-5, -3), staffed: true);
        Ripe(-1, -3, 9, 1);
        Ground(Terrain.Meadow, -9, 3, 9, 6);
        Trail((-10, 2), (10, 2));
        Trail((-4, -1), (-4, 2));
        for (int i = 0; i < 3; i++) Walk(0, At(-9 + 4 * i, 2), At(12 + 4 * i, 2));
    }

    /// <summary>
    /// Stilla led på gårdsplanen, framför husen de kom ifrån: krattorna framför logen och hönsen framför hönshuset.
    /// Hönshuset står så långt bak att kameran kan gå nära hönsen utan att husets nederkant sticker in i bilden.
    /// </summary>
    private void Muster()
    {
        Stage(29, 25, 13, 7);
        Grove((-13, -5), (-9, -3), (-8, -4), (-7, -3), (-6, -4), (-6, -3), (-5, -4), (-4, -3), (-3, -4), (0, -4), (3, -4), (4, -3), (5, -4), (6, -3), (7, -3), (7, -4), (8, -4), (9, -3), (12, -4));
        House(0, "logen", At(-12, -3));
        House(0, "smedjan", At(-2, -2), staffed: true);
        House(0, "honshuset", At(1, -3), staffed: true);
        House(0, "vedboden", At(9, -1), staffed: true);
        Trail((-13, 1), (13, 1));
        Fence(0, "gardsgard", -9, 9, 3, 2, 3);
        Decorate(Squad(0, "rafsbrigaden", 12, At(-10, 1), South, 6), 2, 7);
        Squad(0, "honschocktruppen", 10, At(2, 1), South, 5);
    }

    /// <summary>Hela gården har kallats till planen framför huset, och Algot (eller Holger) står på trappan med bössan. Så börjar upprustningen.</summary>
    private void CallUp(byte owner)
    {
        Stage(owner == 0 ? 22 : 72, 25, 13, 7);
        Grove((-10, -5), (-9, -6), (-7, -6), (-6, -5), (6, -6), (7, -5), (9, -6), (10, -5));
        House(owner, owner == 0 ? "stugan" : "mangardsbyggnaden", At(-2, -4));
        House(owner, "vedboden", At(-6, -2), staffed: true);
        House(owner, owner == 0 ? "brunnen" : "smedjan", At(4, -3), staffed: owner == 1);
        Fence(owner, "gardsgard", -8, 8, 4, -1, 0, 1);
        Trail((0, 2), (0, 5));
        Squad(owner, "gubben", 1, At(0, -1), South, 1);
        for (int i = 0; i < 36; i++)
        {
            var p = (Person)Call(State, "SpawnPerson", owner, i % 4 == 1 ? PersonRole.Laborer : PersonRole.Carrier, At(i % 6 - 3, i / 6 % 2))!;
            Set(p, nameof(Person.Facing), North);
            Set(p, nameof(Person.Mood), 95);
        }
    }

    /// <summary>Första ledet i kedjan: tre skogshuggare på Torpet, var sin gran i kanten av en röjning, och skogen bakom.</summary>
    private void Woodland()
    {
        Stage(20, 26, 13, 7);
        for (int x = -12; x <= 12; x++) Grove((x, -5), (x, -4), (x, -3));
        for (int i = 0; i < 3; i++) House(0, "skogshuggarkojan", At(-5 + 4 * i, 4), staffed: true); // så långt ner att röken inte når bilden
        Grove((-4, -1), (-2, 0), (0, -1), (2, 0), (4, -1), (5, 0));
        Trail((-9, 5), (9, 5));
    }

    /// <summary>
    /// Logen, sista ledet i kedjan: folk går in som de är, en i taget, och kommer ut som soldater med det gården har gjort åt dem. De som
    /// redan är klara står uppställda bredvid.
    /// </summary>
    private void Barn(byte owner, string unit)
    {
        Stage(owner == 0 ? 20 : 74, 26, 14, 7);
        Grove((-9, -5), (-8, -6), (-6, -6), (-5, -5), (5, -6), (6, -5), (8, -6), (9, -5));
        var barn = House(owner, "logen", At(-1, -3));
        // Bara det de ska ha på sig ligger framme, annars står där kor och traktorer också.
        var gear = Data.Units.First(u => u.Id == unit).Gear.Select(a => Data.Goods[a.Good].Id).Append("stickad_mossa").ToHashSet();
        for (int g = 0; g < Data.Goods.Count; g++)
            while (!gear.Contains(Data.Goods[g].Id) && barn.TakeInput(g)) { }
        House(owner, "snickarboden", At(-5, -2), staffed: true);
        House(owner, "stickstugan", At(4, -1), staffed: true);
        Trail((-12, 1), (0, 1));
        Trail((0, 0), (0, 1));
        for (int i = 0; i < 9; i++) Call(State, "SpawnPerson", owner, PersonRole.Recruit, At(-2 - i, 1));
        Call(State, "OrderUnits", owner, barn.Id, Data.Units.First(u => u.Id == unit).Index, 12);
        Decorate(Squad(owner, unit, 12, At(4, 1), South, 4), 1);
    }

    /// <summary>Stickerskan mitt i dagens arbete, mellan skogen och vägen, med det hon redan har gjort på tork utanför.</summary>
    private void Knitting()
    {
        Stage(74, 26, 9, 6);
        Grove((2, -1), (3, -2), (2, -3), (3, 0), (4, -1), (1, -4), (-1, -4), (-5, -3), (-6, -2), (4, 2));
        var house = House(1, "stickstugan", At(0, -1), staffed: true);
        Trail((-9, 1), (0, 1));
        Trail((0, 0), (0, 1));
        var done = (int[])typeof(Building).GetField("_output", Any)!.GetValue(house)!;
        done[Enumerable.Range(0, Data.Goods.Count).First(g => Data.Goods[g].Id == "stickad_mossa")] = Building.StockLimit - 1;
    }

    /// <summary>
    /// Suggorna i en lång rad på vägen förbi grannens små uthus, och gässen efter. De går på en rad och husen är låga, så att kameran kan gå
    /// nära och ändå få med taken. Ladugården och maskinhallen är för höga för det och står utanför bilden.
    /// </summary>
    private void Neighbour()
    {
        Stage(70, 24, 16, 7);
        Grove((-15, -5), (-14, -5), (-13, -6), (-7, -6), (-6, -6), (-2, -6), (-1, -6), (3, -6), (4, -6), (8, -6), (-15, 4), (-14, 5), (-6, 4), (-5, 4), (4, 4), (5, 5));
        House(1, "ladugarden", At(-12, -5), staffed: true);
        House(1, "brunnen", At(-7, -3), staffed: true);
        House(1, "vedboden", At(-4, -3), staffed: true);
        House(1, "grisstian", At(0, -4), staffed: true);
        House(1, "gashagen", At(5, -4), staffed: true);
        House(1, "maskinhallen", At(9, -5), staffed: true);
        Trail((-16, -2), (15, -2));
        Trail((-16, -1), (15, -1));
        Fence(1, "gardsgard", -14, 9, 1, -6, -5);
        var pigs = Squad(1, "flaskkavalleriet", 8, At(4, -2), West, 1);
        var geese = Squad(1, "gasskvadronen", 8, At(12, -2), West, 2);
        March(pigs, -15, -2);
        March(geese, -11, -2);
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

    /// <summary>Gårdens hela uppbåd på väg till snåret i en lång kolonn på vägen genom skogen: Torpet kommer från väster och Storgården från öster.</summary>
    private void Column(byte owner)
    {
        Stage(owner == 0 ? 26 : 69, 26, 20, 4);
        int way = owner == 0 ? 1 : -1, facing = owner == 0 ? East : West;
        for (int x = -20; x <= 20; x++)
        {
            Grove((x, -4), (x, -3), (x, 4));
            if (x % 3 != 0) Grove((x, 3));
        }
        Trail((-20, 0), (20, 0));
        Trail((-20, 1), (20, 1));
        int at = 8;
        void Next(string unit, int count, int length)
        {
            March(Squad(owner, unit, count, At(way * at, 0), facing, 2), way * 26, 0);
            at -= length;
        }
        if (owner == 0)
        {
            Next("rafsbrigaden", 16, 8);
            Next("angpiskan", 1, 2);
            Next("hogaffelgardet", 12, 6);
            Next("vedkatapulten", 1, 2);
            Next("honschocktruppen", 20, 6);
        }
        else
        {
            Next("rafsbrigaden", 16, 8);
            Next("traktorn", 1, 2);
            Next("flaskkavalleriet", 10, 5);
            Next("hoskrindan", 1, 3);
            Next("cykelkaren", 10, 6);
        }
    }

    /// <summary>
    /// Slaget om hallonsnåret: båda gårdarnas hela uppbåd, fler än en vanlig match hinner få ihop. De kommer från var sitt håll upp på
    /// krönet, springer de sista rutorna och möts mitt i bilden, med snåret ovanför. Alla förband är spelets egna, och simuleringen slåss.
    /// </summary>
    private void GreatBattle(bool waits = false)
    {
        Middle = new(35, 21);
        Ground(Terrain.Clearing, -15, -9, 10, 9);
        // Den som ser en fiende (sex rutor bort) anfaller, så de som ska vänta står längre isär.
        // Då står grupperna också tätare i sidled, så att leden fyller bilden.
        int front = waits ? 5 : 3;
        int Beside(int x) => waits ? x * 3 / 5 : x;
        Group Us(string unit, int count, int x, int row, int columns) => Squad(0, unit, count, At(Beside(x), front + row), North, columns);
        Group Them(string unit, int count, int x, int row, int columns) => Squad(1, unit, count, At(Beside(x), -front - row), South, columns);
        var pairs = new List<(Group, Group)>
        {
            (Us("rafsbrigaden", 20, -11, 0, 5), Them("rafsbrigaden", 20, -11, 0, 5)),
            (Us("hogaffelgardet", 20, -6, 0, 5), Them("flaskkavalleriet", 15, -6, 0, 5)),
            (Us("rafsbrigaden", 20, -1, 0, 5), Them("rafsbrigaden", 20, -1, 0, 5)),
            (Us("angpiskan", 1, 2, -1, 1), Them("rafsbrigaden", 15, 4, 0, 5)),
            (Us("rafsbrigaden", 15, 4, 0, 5), Them("traktorn", 1, 5, -1, 1)),
            (Us("gasskvadronen", 12, 9, 0, 4), Them("gasskvadronen", 12, 9, 0, 4)),
            (Us("rosa", 1, -8, -1, 1), Them("rafsbrigaden", 15, -11, 4, 5)),
            (Us("honschocktruppen", 20, -6, 4, 5), Them("flaskkavalleriet", 10, -6, 4, 5)),
            (Us("rafsbrigaden", 20, -1, 4, 5), Them("hogaffelgardet", 20, -1, 4, 5)),
            (Us("rafsbrigaden", 15, 4, 4, 5), Them("cykelkaren", 10, 4, 4, 5)),
            (Us("rafsbrigaden", 15, -11, 4, 5), Them("traktorn", 1, -9, -1, 1)),
        };
        Squad(0, "vedkatapulten", 1, At(2, 6), North, 1);
        Squad(0, "vedkatapulten", 1, At(-9, 8), North, 1);
        Squad(0, "slangbellepojkarna", 15, At(-6, 8), North, 5);
        Squad(0, "gubben", 1, At(7, 5), North, 1);
        Squad(1, "hoskrindan", 1, At(7, -6), South, 1);
        Squad(1, "hoskrindan", 1, At(-9, -8), South, 1);
        Squad(1, "slangbellepojkarna", 15, At(-6, -8), South, 5);
        Squad(1, "gubben", 1, At(2, -7), South, 1);
        if (waits) return;
        foreach (var (ours, theirs) in pairs)
        {
            Attack(ours, theirs);
            Attack(theirs, ours);
            _storms.Add(ours);
            _storms.Add(theirs);
        }
    }

    /// <summary>
    /// Ett förband för sig, så nära att man ser vad det är: det kommer från vänster över krönet och går rakt på Storgårdens led, medan resten av
    /// slaget pågår bakom.
    /// </summary>
    private void Charge(string unit)
    {
        Middle = new(35, 26);
        Ground(Terrain.Clearing, -15, -9, 12, 9);
        var pairs = new List<(Group, Group)>();
        void Meet(string ours, int count, int columns, string theirs, int number, int depth, int row)
        {
            var line = Squad(1, theirs, number, At(-1, row), West, depth);
            pairs.Add((Squad(0, ours, count, At(unit == "angpiskan" ? -6 : -8, row), East, columns), line));
            // De väntar in dem, så att man ser vad det är som kommer.
            Set(line, nameof(Group.StillUntil), 60);
        }
        if (unit == "honschocktruppen")
            for (int row = -1; row <= 3; row += 2) Meet(unit, 10, 2, "rafsbrigaden", 8, 2, row);
        else Meet(unit, 1, 1, "rafsbrigaden", 16, 4, 1);
        for (int i = 0; i < 3; i++) pairs.Add((Squad(0, "rafsbrigaden", 10, At(6 * i - 6, -6), North, 5), Squad(1, "rafsbrigaden", 10, At(6 * i - 6, -8), South, 5)));
        foreach (var (ours, theirs) in pairs)
        {
            Attack(ours, theirs);
            Attack(theirs, ours);
            _storms.Add(ours);
            _storms.Add(theirs);
        }
    }

    /// <summary>
    /// Två led står öga mot öga vid snåret. Så slår klockan, alla sätter sig och kaffet kommer ut. Soldater med en fiende inom synhåll
    /// (sex rutor) sätter sig inte, så det är sju rutor mellan leden, och kameran tar ett i taget.
    /// </summary>
    private void Truce()
    {
        Ridge(47, 19);
        Grove((7, -2), (8, -2), (8, -1), (9, -2), (9, -1), (9, 0), (10, -1), (10, 0), (11, 1));
        Squad(0, "rafsbrigaden", 8, At(-2, 1), East, 2);
        Squad(1, "rafsbrigaden", 8, At(5, 0), West, 3);
        // Den som kommer med kaffet serverar på två rutors håll, och går sedan till sin plats: den är mitt bland dem, så att man ser pannan.
        foreach (var (owner, x, y, toX, toY) in new[] { ((byte)0, -10, 2, -4, 1), ((byte)1, 12, 3, 7, -1) })
        {
            var server = Squad(owner, "kaffedrangen", 1, At(x, y), owner == 0 ? East : West, 1);
            Set(State.People.First(q => q.Id == server.Members[0]), nameof(Person.TrayCoffee), 20);
            March(server, toX, toY);
        }
        Set(State, nameof(GameState.TickCount), Data.Combat.BreakEveryTicks - 40);
    }

    /// <summary>
    /// Kvällen efter. Torpet och Storgården har ställts alldeles intill snåret, så att båda får plats i en bild: rök ur skorstenarna,
    /// ljus i fönstren, Algot och Holger på var sin sida. Klockan i matchen är den då Sixten och Major ser på varandra vid snåret.
    /// </summary>
    private void Evening(bool peace = false)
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
        if (peace) return;
        Squad(0, "gubben", 1, At(-4, 2), East, 1);
        Squad(1, "gubben", 1, At(5, 2), West, 1);
        Set(State, nameof(GameState.TickCount), 4000);
    }
}
