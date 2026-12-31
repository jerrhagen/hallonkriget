using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Military;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Game.Ui;

/// <summary>
/// Vad en grupp gör, eller varför den inte gör det man bad om: raden, ikonen i listan och om det ska synas på
/// kartan också. Används av arméfliken, raden vid musen och skylten ovanför gruppens flagga.
/// </summary>
public sealed record GroupStatus(GroupStatus.Kind What, string Text, string Icon)
{
    /// <summary>Det spelaren helst vill veta först. När flera grupper är valda är det den första av dem som sägs.</summary>
    public enum Kind { OutOfFuel, OutOfShots, NoCoffeeCame, WaitsForCoffee, Hungry, Fights, WaitsForFood, Eats, Rests, Takes, Attacks, Moves, Stands }

    /// <summary>Under så här många procent av sitt humör är en stillastående grupp nära att ge upp.</summary>
    public const int HungryBelow = 35;

    public Color Color => What <= Kind.Fights ? Style.Red : Style.Faded;

    /// <summary>Står gruppen still, eller är den på väg att göra det, av ett skäl som inte syns på den? Då får den en skylt på kartan.</summary>
    public bool HasSign => What is <= Kind.Hungry or Kind.WaitsForFood or Kind.Eats || GivesUp;

    /// <summary>Slåss gruppen med så lite humör kvar att den snart går hem? Den går inte att mata då, och skylten är en annan.</summary>
    public bool GivesUp { get; private init; }

    /// <summary>Handlar raden om att gruppen inte går, fast den får order om det (Locks)?</summary>
    public bool IsLocked { get; private init; }

    /// <summary>Ska raden i listan synas lika tydligt som skylten på kartan? Skålen ensam säger bara att det handlar om mat, som hos dem som äter.</summary>
    public bool IsUrgent => What == Kind.Hungry || GivesUp;

    /// <summary>
    /// Har gruppen så lite humör kvar att den snart går hem? Algot, Holger och deras gäng äter hemma och räknas bara på ett slagfält, där ingen kan äta.
    /// </summary>
    public static bool IsTired(Hud hud, Group g) => !g.IsEmpty && (hud.IsField || !hud.Data.Units[g.Unit].Household) && hud.MoodPercent(Members(hud, g)) < HungryBelow;

    /// <summary>Hur en främmande grupp mår, som raden vid musen säger det: orden följer stapelns färger, och räknas på dem som syns.</summary>
    public static string MoodWord(Hud hud, Group g, IReadOnlyList<Person> seen)
    {
        int mood = hud.MoodPercent(seen);
        if (mood < HungryBelow && (hud.IsField || !hud.Data.Units[g.Unit].Hero)) return "Ger snart upp.";
        return mood > 60 ? "På gott humör." : "Humöret har sjunkit.";
    }

    /// <summary>Det korta ordet över en trött grupp som får order att anfalla. Resten står på sidan om den.</summary>
    public static string TiredWord(Hud hud) => hud.IsField ? "Trötta" : "Trötta och hungriga";

    public static IEnumerable<Person> Members(Hud hud, Group g) => hud.State.People.Where(p => p.Group == g.Id);

    public static GroupStatus Of(Hud hud, Group g) => Of(hud, new[] { g });

    /// <summary>För flera grupper: det de gör om det är samma, annars det viktigaste, med namnet på dem det gäller.</summary>
    public static GroupStatus Of(Hud hud, IReadOnlyList<Group> groups)
    {
        var each = groups.Select(g => (Group: g, Status: One(hud, g))).OrderBy(x => x.Status.What).ThenByDescending(x => x.Status.GivesUp).ThenByDescending(x => x.Status.IsLocked).ToList();
        var first = each[0];
        if (each.All(x => x.Status.What == first.Status.What && x.Status.GivesUp == first.Status.GivesUp && x.Status.IsLocked == first.Status.IsLocked))
            return first.Status.What == Kind.WaitsForCoffee ? Coffee(hud, groups.SelectMany(g => Members(hud, g)).ToList(), Then(hud, groups)) : first.Status;
        // Med namnet framför får bara det första av två besked plats.
        string text = first.Status.GivesUp ? "Ger snart upp." : first.Status.What is Kind.OutOfShots or Kind.NoCoffeeCame or Kind.Hungry ? first.Status.Text.Split(". ")[0] + "." : first.Status.Text;
        return first.Status with { Text = $"{Catalog.UnitName(hud.Data.Units[first.Group.Unit], hud.Faction)}: {NarratorLines.Small(text)}" };
    }

    private static GroupStatus One(Hud hud, Group g)
    {
        var unit = hud.Data.Units[g.Unit];
        var members = Members(hud, g).ToList();
        string coffee = Icons.Good(hud.Data, hud.Data.GoodIndex("kaffe")), food = Icons.Symbol("mata"), attack = Icons.Symbol("anfall");
        bool tired = IsTired(hud, g);
        if (members.Any(p => p.StormTicks > 0)) return new(Kind.Fights, "Stormar.", Icons.Symbol("storma"));
        if (members.Any(p => p.RetreatTicks > 0)) return new(Kind.Fights, "Reträtt.", Icons.Symbol("retratt"));
        // Den som skjuter och får order att gå slutar på en gång, och är inte i strid medan den går.
        bool walksOff = unit.IsRanged && g is { AtOnce: true, Order: GroupOrder.Move } && members.All(p => p.Foe < 0);
        if (members.Any(p => p.CombatTicks > 0) && !walksOff)
        {
            if (tired) return new(Kind.Fights, "I strid. De ger snart upp.", Icons.Symbol("varning")) { GivesUp = true };
            if (members.Count(p => p.WindedTicks > 0) * 2 > members.Count) return new(Kind.Fights, "I strid. Andfådda.", attack);
            string locked = hud.Locks.Of(g).Word;
            return locked == "" ? new(Kind.Fights, "I strid.", attack) : new(Kind.Fights, locked + ".", attack) { IsLocked = true };
        }
        if (g.StillUntil > hud.State.TickCount)
        {
            string then = Then(hud, new[] { g });
            if (members.Any(hud.State.IsInChurch)) return new(Kind.Rests, "Kyrktid. Slår ingen förrän klockorna har tystnat.", Icons.Symbol("varning"));
            // Den som blev bjuden av grannen står kvar kortare än den som blev utan.
            int since = hud.State.TickCount - hud.State.TickCount % hud.Data.Combat.BreakEveryTicks;
            if (!hud.State.IsCoffeeBreak && g.StillUntil < since + 2 * hud.Data.Combat.BreakTicks) return new(Kind.Rests, "Tackar grannen för kaffet. " + (then == "" ? "Det tar en stund." : then.Trim()), coffee);
            // Kaffet är det för sent att göra något åt, men hungern går att mätta medan de står här.
            if (!hud.State.IsCoffeeBreak && tired) return Tired(then);
            if (!hud.State.IsCoffeeBreak) return new(Kind.NoCoffeeCame, "Inget kaffe kom. " + (then == "" ? "Står still en stund." : then.Trim()), coffee);
            return members.Any(p => p.CoffeeDue) ? Coffee(hud, members, then) : new(Kind.Rests, "Rast. Alla har druckit." + then, coffee);
        }
        if (unit.Fuel is { } tank && members.All(p => p.Fuel <= 0)) return new(Kind.OutOfFuel, $"Slut på {hud.Data.Goods[tank.Good].Name.ToLowerInvariant()}.", Icons.Good(hud.Data, tank.Good));
        if (hud.IsField && unit.IsRanged && members.All(p => p.Shots == 0)) return new(Kind.OutOfShots, $"Slut på skott. {(unit.Hero ? "Slår med käppen." : "Slår för hand.")}", unit.Ammo is { } used ? Icons.Good(hud.Data, used.Good) : Icons.Symbol("patron"));
        if (unit.IsRanged && members.All(p => p.Shots == 0))
            return new(Kind.OutOfShots, unit.Hero ? HeroWithoutShots(hud.State, members[0]) : IsAmmoLocked(hud, unit) ? $"Slut på skott. Spärrat i logen: {hud.Data.Goods[unit.Ammo!.Good].Name.ToLowerInvariant()}." : IsAmmoGone(hud, unit) ? $"Slut på skott. Saknas i logen: {hud.Data.Goods[unit.Ammo!.Good].Name.ToLowerInvariant()}." : "Slut på skott. Hämtar i logen.", unit.Ammo is { } ammo ? Icons.Good(hud.Data, ammo.Good) : Icons.Symbol("patron"));
        if (members.Any(p => p.Job is PersonJob.ToEat or PersonJob.Eating))
            return members.All(p => p.Job is PersonJob.ToEat or PersonJob.Eating) ? new(Kind.Eats, members.All(p => p.Job == PersonJob.Eating) ? "Sitter och äter." : "Går och äter.", food) : new(Kind.Eats, "En del äter.", food);
        if (members.Any(p => p.MealDue)) return new(Kind.WaitsForFood, "Väntar på maten.", food);
        if (tired) return Tired("");
        // Gänget går inte att mata. Där hemma mår de bra igen av sig själva.
        if (unit.Gang && hud.Waiting.Order(g) == GroupOrder.Idle && hud.MoodPercent(members) < HungryBelow)
            return new(Kind.Rests, members.Any(hud.State.IsAtHome) ? "Vilar vid stugan." : "Trötta. Vid stugan vilar de upp sig.", Icons.Symbol("halt"));
        // Det man vill veta om den som bär kaffet är hur mycket det är kvar.
        if (unit.Server && hud.Waiting.Order(g) == GroupOrder.Idle)
        {
            int cups = members.Sum(p => p.TrayCups), surrogate = members.Sum(p => p.TraySurrogate);
            // Är allt surrogat ska det synas innan rasten börjar.
            string of = surrogate == cups ? " surrogat" : "";
            string carries = cups switch { 0 => "Inget kaffe på brickan.", 1 => $"En kopp{of} på brickan.", _ => $"{NarratorLines.Capital(NarratorLines.Word(cups))} koppar{of} på brickan." };
            return new(Kind.Stands, carries, cups > 0 ? coffee : Icons.Symbol("halt"));
        }
        return hud.Waiting.Order(g) switch
        {
            GroupOrder.Move => new(Kind.Moves, unit.Hero ? "Går dit han blev skickad." : "Går dit den blev skickad.", Icons.Symbol("ga")),
            GroupOrder.AttackGroup => new(Kind.Attacks, "Anfaller.", attack),
            GroupOrder.AttackBuilding => new(Kind.Takes, Taking(hud, g), attack),
            _ => new(Kind.Stands, "Står still.", Icons.Symbol("halt")),
        };

        GroupStatus Tired(string then) => hud.IsField ? new(Kind.Hungry, "Trötta. De ger snart upp." + then, Icons.Symbol("varning")) : new(Kind.Hungry, "Trötta och hungriga. Mata dem." + then, food);
    }

    /// <summary>Vad den gör som har skjutit slut på ett slagfält, där det inte finns något att hämta.</summary>
    public static string OutOnTheField(UnitDef unit) =>
        unit.Hero ? "Den som har skjutit slut slår med käppen." : unit.Melee > 0 ? "Den som har skjutit slut slår för hand." : "Den som har skjutit slut går av planen.";

    /// <summary>Algot eller Holger utan skott: hemma och uppe i tornet fylls de på, och annars slår han med käppen.</summary>
    private static string HeroWithoutShots(GameState state, Person hero) =>
        state.TowerOf(hero) is not null ? "Slut på skott. Laddar i tornet."
        : state.IsAtHome(hero) ? "Slut på skott. Laddar hemma."
        : "Slut på skott. Slår med käppen, och laddar hemma.";

    /// <summary>Har spelaren spärrat ammunitionen i sina logar, så att inget finns att skjuta med?</summary>
    public static bool IsAmmoLocked(Hud hud, UnitDef unit)
    {
        var lofts = hud.MyBuildings.Where(b => b.Def.Barracks && b.Stage == BuildingStage.Done && !b.IsTaken).ToList();
        return unit.Ammo is { } ammo && lofts.Count > 0 && lofts.All(b => b.InputCount(ammo.Good) == 0 && hud.Waiting.IsBlocked(b, ammo.Good) && !hud.Waiting.OpensByItself(b, ammo.Good));
    }

    /// <summary>Finns det ingen ammunition i någon loge står de där och väntar, och det kan ta en hel match om ingen gör ny.</summary>
    private static bool IsAmmoGone(Hud hud, UnitDef unit) =>
        unit.Ammo is { } ammo && hud.MyBuildings.Where(b => b.Def.Barracks && b.Stage == BuildingStage.Done && !b.IsTaken).All(b => b.InputCount(ammo.Good) == 0);

    /// <summary>
    /// En order under rasten gäller först när den är slut. Utan ett ord om det såg det ut som om gruppen inte lydde (sjätte speltestet).
    /// </summary>
    private static string Then(Hud hud, IEnumerable<Group> groups) => groups.All(g => hud.Waiting.Order(g) != GroupOrder.Idle) ? " Går sedan." : "";

    private static GroupStatus Coffee(Hud hud, List<Person> members, string then)
    {
        int waiting = members.Count(p => p.CoffeeDue);
        return new(Kind.WaitsForCoffee, (waiting == members.Count ? "Rast. Väntar på kaffe." : $"Rast. {waiting} väntar på kaffe.") + then, Icons.Good(hud.Data, hud.Data.GoodIndex("kaffe")));
    }

    /// <summary>Hur det går med huset: på väg, eller hur länge det är kvar.</summary>
    private static string Taking(Hud hud, Group g)
    {
        // En order i paus har inte nått gruppen än.
        if (g.Order != GroupOrder.AttackBuilding || g.Target < 0) return "Tar ett hus.";
        var b = hud.State.Buildings[g.Target];
        string name = NarratorLines.Small(b.Def.Name);
        if (hud.Data.Units[g.Unit].Hero) return $"Går till {name}. Tar inga hus.";
        if (!hud.Data.Units[g.Unit].TakesHouses && b.SiegeBy == hud.Me) return "Skrämmer folket. Tar inga hus.";
        return SecondsLeft(hud, b) is { } left && b.CaptureBy == hud.Me ? $"Tar {name}. {NarratorLines.Capital(Seconds(left))} kvar." : $"På väg till {name}.";
    }

    public static string Seconds(int n) => n == 1 ? "en sekund" : $"{n} sekunder";

    /// <summary>Hur många sekunder det är kvar tills den som står vid dörren har tagit huset, eller null när ingen gör det.</summary>
    public static int? SecondsLeft(Hud hud, Hallonkriget.Sim.Buildings.Building b) =>
        Alarms.Danger(hud, b) is { } danger ? Math.Max(1, (danger.Limit - danger.Ticks) / GameState.TicksPerSecond) : null;
}
