using System;
using System.Collections.Generic;
using System.Linq;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Advice;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Game.Ui;

/// <summary>
/// Vad en person är, gör just nu och var hen hör hemma, i ord. Läser bara tillståndet. Används av personens sida
/// (PersonPage) och raden vid musen. Klarar sig utan Godot och provas i sim.tests/Diary.
/// </summary>
public static class PersonTexts
{
    /// <summary>Varor som heter något i ental: "en räfsa" och "räfsor". De andra heter samma sak hur många de än är.</summary>
    private static readonly Dictionary<string, (string One, string Many)> Countable = new()
    {
        ["hona"] = ("en höna", "hönor"), ["gas"] = ("en gås", "gäss"), ["gris"] = ("en gris", "grisar"), ["sugga"] = ("en sugga", "suggor"),
        ["rafsa"] = ("en räfsa", "räfsor"), ["hogaffel"] = ("en högaffel", "högafflar"), ["tralans"] = ("en trälans", "trälansar"),
        ["slangbella"] = ("en slangbella", "slangbellor"), ["kastrullock"] = ("ett kastrullock", "kastrullock"), ["stickad_mossa"] = ("en mössa", "mössor"),
        ["verktyg"] = ("ett verktyg", "verktyg"), ["abborre"] = ("en abborre", "abborrar"), ["vedkatapult"] = ("en vedkatapult", "vedkatapulter"), ["traktor"] = ("en traktor", "traktorer"),
        ["ko"] = ("en ko", "kor"), ["hast"] = ("en häst", "hästar"), ["skrinda"] = ("en skrinda", "skrindor"), ["angpiska"] = ("en ångpiska", "ångpiskor"), ["cykel"] = ("en cykel", "cyklar"),
    };

    /// <summary>Hus som man inte är i.</summary>
    private static readonly Dictionary<string, string> Prepositions = new()
    {
        ["akern"] = "på", ["angen"] = "på", ["brunnen"] = "vid", ["kafferepet"] = "på", ["vedtraven"] = "bakom", ["hundkojan"] = "vid", ["mjolkpallen"] = "vid", ["mangardsbyggnaden"] = "i",
    };

    /// <summary>Det samlaren gör ute på sin ruta.</summary>
    private static readonly Dictionary<string, (string Out, string Work)> Outdoors = new()
    {
        ["skogshuggare"] = ("Går ut i skogen.", "Fäller och planterar träd."),
        ["stenrojare"] = ("Går ut till stenbacken.", "Röjer sten."),
        ["skrotsamlare"] = ("Går till skrothögen.", "Letar i skrothögen."),
        ["bonde"] = ("Går ut på åkern.", "Arbetar på åkern."),
        ["slatterkarl"] = ("Går ut på ängen.", "Slår hö."),
        ["fiskare"] = ("Går till sjön.", "Fiskar."),
        ["barplockare"] = ("Går ut och plockar.", "Plockar i hinken."),
        ["vattenbarare"] = ("Går efter vatten.", "Hämtar vatten."),
    };

    /// <summary>"i köket", "på åkern".</summary>
    public static string In(BuildingDef house) => $"{Prepositions.GetValueOrDefault(house.Id, "i")} {NarratorLines.Small(house.Name)}";

    /// <summary>"4 abborrar", "1 räfsa", "1 bräda", "3 kaffe".</summary>
    public static string Amount(GoodDef good, int count) =>
        good.Id == "brador" && count == 1 ? "1 bräda" : $"{count} {(!Countable.TryGetValue(good.Id, out var name) ? good.Name.ToLowerInvariant() : count == 1 ? name.One[(name.One.IndexOf(' ') + 1)..] : name.Many)}";

    /// <summary>"brädor", "en räfsa", "räfsor".</summary>
    public static string Goods(GameData data, int good, int count) => Countable.TryGetValue(data.Goods[good].Id, out var form)
        ? count == 1 ? form.One : form.Many
        : NarratorLines.Small(data.Goods[good].Name);

    /// <summary>Yrket: "Bärare", "Kokerska", eller enheten för en soldat.</summary>
    public static string Trade(GameState state, Person p)
    {
        if (p.Unit < 0)
            return p.Role switch
            {
                PersonRole.Carrier => state.Players[p.Owner].Faction == Faction.Torpet ? "Bärare" : "Dräng",
                PersonRole.Laborer => "Hantlangare",
                PersonRole.Recruit => "Rekryt",
                _ => state.Data.Professions.FirstOrDefault(j => j.Id == p.Profession)?.Name ?? "",
            };
        var unit = state.Data.Units[p.Unit];
        return unit.Hero ? $"Husbonde på {(state.Players[p.Owner].Faction == Faction.Torpet ? "Torpet" : "Storgården")}" : unit.NameIn(state.Players[p.Owner].Faction);
    }

    /// <summary>Varför någon beter sig konstigt just nu, eller null när hen inte gör det.</summary>
    public static string? Odd(GameState state, Person p) => p.Pause switch
    {
        PauseKind.Pipe => $"Röker en pipa. Klar om {p.PauseTicks / 10 + 1} sekunder. Han står i vägen.",
        PauseKind.Treat when p.Unit >= 0 && state.Data.Units[p.Unit].Id == "rosa" => "Rosa äter hö. Hötappen på metspöet är inte lika intressant längre.",
        PauseKind.Treat => "Suggan äter potatis. Det går inte att resonera med henne.",
        PauseKind.Nap => "Sover på stående fot. På för dåligt humör för att vara vaken.",
        PauseKind.FullTable => "Väntar på en plats vid bordet.",
        PauseKind.CatOnTable => "Väntar. Det sitter en katt på bordet.",
        _ when state.IsInChurch(p) => "Kyrktid. Slår ingen förrän klockorna har tystnat.",
        _ when state.IsHappy(p) => "Bär pannkakor. Går långsamt och är lycklig.",
        _ when p.Job == PersonJob.Scared => "Blev skrämd och springer.",
        _ => null,
    };

    /// <summary>Vad hen gör just nu och vart hen är på väg. En soldats besked är gruppens och kommer från GroupStatus.</summary>
    public static string Doing(GameState state, Person p)
    {
        if (Odd(state, p) is { } odd) return odd;
        string House(int id) => id >= 0 && id < state.Buildings.Count ? NarratorLines.Small(state.Buildings[id].Def.Name) : "huset";
        switch (p.Job)
        {
            case PersonJob.ToPickup when DeliveryOf(state, p) is { } d:
                return $"Går till {House(d.From)} efter {Goods(state.Data, d.Good, d.Count)}, som ska till {Goal(state, d.To)}.";
            case PersonJob.ToDropoff when DeliveryOf(state, p) is { } d:
                return $"Bär {Goods(state.Data, d.Good, d.Count)} {(d.From >= 0 ? $"från {House(d.From)} " : "")}till {Goal(state, d.To)}.";
            case PersonJob.ToPickup or PersonJob.ToDropoff:
                return "Är ute och bär.";
            case PersonJob.ToDropped:
                return "Hämtar något som ligger på marken.";
            case PersonJob.ToSite:
                return $"På väg för att bygga {House(p.Target)}.";
            case PersonJob.Building:
                return $"Bygger {House(p.Target)}.";
            case PersonJob.ToPathTile:
                return "Går och trampar upp en stig.";
            case PersonJob.Treading:
                return "Trampar upp en stig.";
            case PersonJob.ToGravel:
                return "Går och grusar en stig.";
            case PersonJob.LayingGravel:
                return "Grusar en stig.";
            case PersonJob.ToTrap:
                return "Går och gillrar en råttfälla.";
            case PersonJob.ToRepair or PersonJob.Repairing when p.Target >= 0 && p.Target < state.Buildings.Count && state.Buildings[p.Target].Def.IsStorage:
                return p.Job == PersonJob.ToRepair ? $"Går till {House(p.Target)} för att såga och hugga för hand." : "Gör byggmaterial för hand. Det går långsamt.";
            case PersonJob.ToRepair:
                return $"Går och lagar {House(p.Target)}.";
            case PersonJob.Repairing:
                return $"Lagar {House(p.Target)}.";
            case PersonJob.ToWorkplace:
                return $"På väg till {House(p.Target)}.";
            case PersonJob.AtWork:
                return Workplace(state, p) is { } work ? work.CurrentRecipe >= 0 ? $"Arbetar {In(work.Def)}." : $"Väntar {In(work.Def)} på att få något att göra." : "Arbetar.";
            case PersonJob.ToField:
                return Outdoors.TryGetValue(p.Profession, out var trip) ? trip.Out : "Går ut och arbetar.";
            case PersonJob.Gathering:
                return Outdoors.TryGetValue(p.Profession, out var task) ? task.Work : "Arbetar ute.";
            case PersonJob.FromField:
                return p.Carrying >= 0 ? $"Går hem med {Goods(state.Data, p.Carrying, Math.Max(1, p.CarryingCount))}." : "Går hem igen.";
            case PersonJob.ToEat:
                return "Går till kafferepet för att äta.";
            case PersonJob.Eating:
                return "Sitter vid kafferepet och äter.";
            case PersonJob.ToHome:
                string rest = $"Har gett upp. Går hem och vilar i {WentHome.Minutes(state.Data.Mood.RestTicks)}, och";
                return p.Unit >= 0 && state.Data.Units[p.Unit].Hero ? "Går hem." : p.Role == PersonRole.Recruit ? $"{rest} kan sedan rustas i Logen." : $"{rest} sedan är det arbete igen.";
            case PersonJob.Resting:
                string left = WentHome.Minutes(p.Timer);
                return p.Unit >= 0 ? $"Vilar hemma. Tillbaka om {left}." : p.Role == PersonRole.Recruit ? $"Vilar hemma. Kan rustas i Logen om {left}." : $"Vilar hemma. Arbetar igen om {left}.";
            case PersonJob.InBarracks:
                return "Väntar i logen på sin utrustning.";
            case PersonJob.Soldiering:
                return "Är i fält.";
        }
        return p.Role switch
        {
            PersonRole.Carrier => "Ledig. Väntar på något att bära.",
            PersonRole.Laborer => "Ledig. Väntar på något att bygga.",
            PersonRole.Recruit => state.Buildings.Any(b => b.Owner == p.Owner && b.Def.Barracks && b.Stage == BuildingStage.Done && !b.IsTaken) ? "Ska till logen." : "Väntar på att det finns en loge.",
            PersonRole.Soldier => "Är i fält.",
            _ => Workplace(state, p) is { } own ? $"Ska till {NarratorLines.Small(own.Def.Name)}." : "Har inget hus att arbeta i.",
        };
    }

    private static string Goal(GameState state, int to)
    {
        // Sten till en stig som ska grusas har inget hus som mål.
        if (to < 0 || to >= state.Buildings.Count) return "stigen som ska grusas";
        var b = state.Buildings[to];
        string name = NarratorLines.Small(b.Def.Name);
        return b.Stage == BuildingStage.Construction ? $"bygget av {name}" : name;
    }

    private static Sim.Economy.Delivery? DeliveryOf(GameState state, Person p) => state.Deliveries.FirstOrDefault(d => d.Carrier == p.Id);

    /// <summary>Huset hen arbetar i, eller null för den som inte har något.</summary>
    public static Building? Workplace(GameState state, Person p) =>
        p.Role == PersonRole.Worker ? state.Buildings.FirstOrDefault(b => b.WorkerId == p.Id && b.Stage != BuildingStage.Ruined && !b.Demolished) : null;

    /// <summary>Vad som händer när humöret tar slut. Det är inte samma sak för den som arbetar, en soldat och ett djur (GameState.GiveUp).</summary>
    public static string AtZero(UnitDef? unit) => unit is null ? "Den som når noll ger upp, går hem och vilar. Yrket finns kvar."
        : unit.Hero ? "Vid noll går husbonden hem och vilar."
        : unit.Recruits > 0 ? "Den som når noll ger upp, går hem och är sedan rekryt igen." : "Ett djur som når noll går hem och kommer inte ut igen.";

    /// <summary>
    /// Den som huset väntar på: arbetaren därifrån har gett upp och vilar, eller ska just gå hem och göra det. Efter att någon har haft
    /// huset är platsen ledig så länge, och då är det den första med yrket som inte har något annat hus. Annars null.
    /// </summary>
    public static Person? Awaited(GameState state, Building house)
    {
        static bool Rests(Person p) => p.Job is PersonJob.ToHome or PersonJob.Resting;
        if (house.WorkerId >= 0) return house.HasWorker ? null : state.People.FirstOrDefault(p => p.Id == house.WorkerId && Rests(p));
        if (house.Def.Worker is not { } trade || house.Stage != BuildingStage.Done || house.IsTaken) return null;
        int before = state.Buildings.Count(b => b.Owner == house.Owner && b.Id < house.Id && b.Def.Worker == trade && b.WorkerId < 0 && b.Stage == BuildingStage.Done && !b.IsTaken);
        return state.People.Where(p => p.Owner == house.Owner && p.Role == PersonRole.Worker && p.Profession == trade && Rests(p) && Workplace(state, p) is null).ElementAtOrDefault(before);
    }

    /// <summary>
    /// Huset hen sover i. Reglerna räknar bara sängarna, så här fylls husen i tur och ordning: den som kom först har den
    /// första sängen. Husbonden bor i sitt eget hus. Null för djuren, och för den som inte har fått någon säng.
    /// </summary>
    public static Building? Home(GameState state, Person p)
    {
        var unit = p.Unit >= 0 ? state.Data.Units[p.Unit] : null;
        var houses = state.Buildings.Where(b => b.Owner == p.Owner && b.Stage == BuildingStage.Done && !b.IsTaken && b.Def.Beds > 0).ToList();
        if (unit is { Hero: true }) return houses.FirstOrDefault(b => !b.Def.Buildable);
        if (!SleepsInBed(state, p)) return null;
        int before = state.People.Count(q => q.Owner == p.Owner && q.Id < p.Id && SleepsInBed(state, q));
        foreach (var b in houses)
        {
            if (before < b.Def.Beds) return b;
            before -= b.Def.Beds;
        }
        return null;
    }

    /// <summary>Folk sover i sängar. Fåglarna och husbonden räknas inte in i befolkningen.</summary>
    public static bool SleepsInBed(GameState state, Person p) => p.Unit < 0 || state.Data.Units[p.Unit] is { Recruits: > 0, Hero: false };

    /// <summary>Minuterna tills hen blir hungrig, eller 0 när hen är det. Null för den som aldrig blir det.</summary>
    public static int? MinutesToHunger(GameState state, Person p)
    {
        if (p.Unit >= 0 || p.Job == PersonJob.Resting) return null;
        var rules = state.Data.Mood;
        int left = p.Mood - state.MaxMood(p) * rules.EatAt / rules.Max;
        return left <= 0 ? 0 : 1 + left * rules.TicksPerPoint / (60 * GameState.TicksPerSecond);
    }
}
