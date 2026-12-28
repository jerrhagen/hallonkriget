using System.Collections.Generic;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Sim.Handbook;

/// <summary>Ett hus och receptet där varan görs, eller köps.</summary>
public sealed record Source(BuildingDef House, Recipe Recipe);

public enum UseKind : byte
{
    /// <summary>Går in i ett recept i House, eller betalar i lanthandeln.</summary>
    Recipe,

    /// <summary>Äts på kafferepet.</summary>
    Food,

    /// <summary>Kaffet till en elev i Lillstugan.</summary>
    Lesson,

    /// <summary>Verktyget till en elev i Lillstugan.</summary>
    Tool,

    /// <summary>Unit bär den.</summary>
    Gear,

    /// <summary>Unit skjuter den.</summary>
    Ammo,

    /// <summary>Unit går på den.</summary>
    Fuel,

    /// <summary>Hunden i Unit äter den.</summary>
    Fed,

    /// <summary>Hus byggs av den.</summary>
    Building,

    /// <summary>Stigar grusas med den.</summary>
    Gravel,

    /// <summary>Soldaterna dricker den på rasten.</summary>
    Break,
}

/// <summary>Något varan går till. House är huset den bärs till när det är ett bestämt.</summary>
public sealed record Use(UseKind Kind, BuildingDef? House, UnitDef? Unit, Recipe? Recipe, int Count);

/// <summary>Enheter som hör ihop. Camp är gården som är ensam om dem, eller null när båda har dem.</summary>
public sealed record UnitGroup(string Title, Faction? Camp, UnitDef[] Units);

/// <summary>
/// Var varje vara kommer ifrån och vart den går, räknat ur recepten, maten, Lillstugan, logen och byggkostnaderna. Inget läger
/// (null) betyder båda gårdarna.
/// </summary>
public static class Links
{
    /// <summary>
    /// Vad enheten heter, och på vilken gård. Samma enhet är Krattkompaniet på Torpet och Räfsbrigaden på Storgården. Heter den
    /// likadant på båda, eller hör den till en, är det ett namn; gården är null när det gäller båda.
    /// </summary>
    public static IReadOnlyList<(Faction? Camp, string Name)> Names(UnitDef unit) => unit.Faction switch
    {
        FactionRule.Torpet => new (Faction?, string)[] { (Faction.Torpet, unit.NameIn(Faction.Torpet)) },
        FactionRule.Storgarden => new (Faction?, string)[] { (Faction.Storgarden, unit.NameIn(Faction.Storgarden)) },
        _ when unit.NameIn(Faction.Torpet) == unit.NameIn(Faction.Storgarden) => new (Faction?, string)[] { (null, unit.NameIn(Faction.Torpet)) },
        _ => new (Faction?, string)[] { (Faction.Torpet, unit.NameIn(Faction.Torpet)), (Faction.Storgarden, unit.NameIn(Faction.Storgarden)) },
    };

    /// <summary>Gårdarna där något finns, med den egna först.</summary>
    public static IReadOnlyList<Faction> Camps(FactionRule rule, Faction? own) => rule switch
    {
        FactionRule.Torpet => new[] { Faction.Torpet },
        FactionRule.Storgarden => new[] { Faction.Storgarden },
        _ => own == Faction.Storgarden ? new[] { Faction.Storgarden, Faction.Torpet } : new[] { Faction.Torpet, Faction.Storgarden },
    };

    /// <summary>
    /// Armén efter gård: det som båda har, det som bara den egna har, det som bara grannen har, och sist det som vaktar och
    /// byggs som ett hus. Utan egen gård kommer Torpet först.
    /// </summary>
    public static IReadOnlyList<UnitGroup> Army(GameData data, Faction? own)
    {
        var groups = new List<UnitGroup>();
        void Add(string title, Faction? camp, FactionRule? rule)
        {
            var units = new List<UnitDef>();
            foreach (var u in data.Units)
                if (rule is null ? u.Fixed is not null : u.Fixed is null && u.Faction == rule) units.Add(u);
            if (units.Count > 0) groups.Add(new UnitGroup(title, camp, units.ToArray()));
        }
        Add("Båda gårdarna", null, FactionRule.Both);
        foreach (var camp in Camps(FactionRule.Both, own))
            if (camp == Faction.Torpet) Add("Bara på Torpet", camp, FactionRule.Torpet);
            else Add("Bara på Storgården", camp, FactionRule.Storgarden);
        Add("Vaktar gården", null, null);
        return groups;
    }

    /// <summary>Gården som är ensam om varan: den enda som både kan få tag i den och har nytta av den. Annars båda.</summary>
    public static FactionRule Owner(GameData data, int good)
    {
        bool Has(Faction f) => IsUseful(data, good, f) && Sources(data, good, f).Count > 0;
        return (Has(Faction.Torpet), Has(Faction.Storgarden)) switch
        {
            (true, false) => FactionRule.Torpet,
            (false, true) => FactionRule.Storgarden,
            _ => FactionRule.Both,
        };
    }

    public static bool Allowed(FactionRule rule, Faction? faction) => faction switch
    {
        null => true,
        Faction.Torpet => rule != FactionRule.Storgarden,
        _ => rule != FactionRule.Torpet,
    };

    /// <summary>Det trälansar är för Torpet: går att göra, men ingen har användning för den.</summary>
    public static bool IsUseful(GameData data, int good, Faction? faction) => Uses(data, good, faction).Count > 0;

    public static List<Source> Sources(GameData data, int good, Faction? faction)
    {
        var list = new List<Source>();
        foreach (var b in data.Buildings)
        {
            if (!Allowed(b.Faction, faction)) continue;
            foreach (var r in b.Recipes)
                if (Allowed(r.Faction, faction) && Amount(r.Out, good) > 0) list.Add(new Source(b, r));
        }
        return list;
    }

    public static List<Use> Uses(GameData data, int good, Faction? faction)
    {
        var list = new List<Use>();
        BuildingDef? table = null, school = null, barracks = null;
        foreach (var b in data.Buildings)
        {
            if (b.Table > 0) table = b;
            if (b.School is not null) school = b;
            if (b.Barracks) barracks = b;
        }

        if (data.Food(good) is not null) list.Add(new Use(UseKind.Food, table, null, null, 1));
        foreach (var b in data.Buildings)
        {
            if (!Allowed(b.Faction, faction)) continue;
            foreach (var r in b.Recipes)
            {
                if (!Allowed(r.Faction, faction) || Amount(r.In, good) is not (> 0 and var count)) continue;
                // Smedjans trälansar: receptet finns i båda lägren men varan är till ingen nytta i det ena.
                if (!OutputIsUseful(data, r, faction)) continue;
                list.Add(new Use(UseKind.Recipe, b, null, r, count));
            }
        }
        if (school?.School is { } s)
        {
            foreach (var pay in s.Pay)
                if (Amount(pay, good) is > 0 and var count) list.Add(new Use(UseKind.Lesson, school, null, null, count));
            foreach (var p in data.Professions)
                if (p.Tool == good) { list.Add(new Use(UseKind.Tool, school, null, null, 1)); break; }
        }
        bool coffee = false;
        foreach (var u in data.Units)
        {
            if (!Allowed(u.Faction, faction)) continue;
            if (Amount(u.Gear, good) is > 0 and var count) list.Add(new Use(UseKind.Gear, barracks, u, null, count));
            if (u.Ammo is { } a && a.Good == good) list.Add(new Use(UseKind.Ammo, Fixed(data, u) ?? barracks, u, null, 1));
            if (u.Fuel is { } f && f.Good == good) list.Add(new Use(UseKind.Fuel, barracks, u, null, 1));
            if (u.Eats == good) list.Add(new Use(UseKind.Fed, Fixed(data, u), u, null, 1));
            coffee |= u.Server;
        }
        if (coffee && school?.School is { } lessons)
            foreach (var pay in lessons.Pay)
                if (Amount(pay, good) > 0) list.Add(new Use(UseKind.Break, null, null, null, 1));
        foreach (var b in data.Buildings)
            if (b.Buildable && Allowed(b.Faction, faction) && Amount(b.Cost, good) > 0) { list.Add(new Use(UseKind.Building, null, null, null, 0)); break; }
        if (data.Gravel is { } g && g.Stone.Good == good) list.Add(new Use(UseKind.Gravel, null, null, null, g.Stone.Count));
        return list;
    }

    /// <summary>Varorna huset kan göra som lägret har nytta av, i receptens ordning.</summary>
    public static List<Recipe> Recipes(GameData data, BuildingDef house, Faction? faction)
    {
        var list = new List<Recipe>();
        foreach (var r in house.Recipes)
            if (Allowed(r.Faction, faction) && OutputIsUseful(data, r, faction)) list.Add(r);
        return list;
    }

    private static bool OutputIsUseful(GameData data, Recipe r, Faction? faction)
    {
        foreach (var a in r.Out) if (IsUseful(data, a.Good, faction)) return true;
        return false;
    }

    /// <summary>Huset som arbetaren arbetar i, eller null för bäraren, hantlangaren och rekryten.</summary>
    public static BuildingDef? Workplace(GameData data, ProfessionDef profession)
    {
        if (profession.Role != PersonRole.Worker) return null;
        foreach (var b in data.Buildings) if (b.Worker == profession.Id) return b;
        return null;
    }

    /// <summary>Slagen som behövs för att den andra ska ge upp, framifrån och utan medalj. Noll när den aldrig slår. moodPercent är humöret som är kvar.</summary>
    public static int StrikesToBeat(UnitDef attacker, UnitDef defender, int moodPercent = 100)
    {
        // Salthagelbössan tar allt med en träff, utom från den andra gubben (GameState.Combat).
        if (attacker.HitOneIn > 0 && !defender.Hero) return 1;
        if (attacker.Attack <= 0) return 0;
        int damage = attacker.HitOneIn > 0 ? attacker.HeroHit : attacker.Attack > defender.Defence ? attacker.Attack - defender.Defence : 1;
        return (defender.Mood * moodPercent / 100 + damage - 1) / damage;
    }

    private static BuildingDef? Fixed(GameData data, UnitDef unit) => unit.Fixed is { } id ? data.Building(id) : null;

    internal static int Amount(GoodAmount[] amounts, int good)
    {
        int n = 0;
        foreach (var a in amounts) if (a.Good == good) n += a.Count;
        return n;
    }
}
