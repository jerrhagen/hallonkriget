using System.Collections.Generic;
using System.Linq;
using Hallonkriget.Game.Ui;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Game.Audio;

/// <summary>Vad någon svarar på.</summary>
public enum VoiceMood
{
    /// <summary>Någon klickade på hen: "mm?"</summary>
    Picked,

    /// <summary>En order: "mhm."</summary>
    Ordered,

    /// <summary>Något fattas, eller någon har klickat för många gånger.</summary>
    Grumbling,

    /// <summary>Räfsans skaft på näsan: "oj". Det svarar ingen med, det hörs när det syns (GameAudio.Cry).</summary>
    Startled,
}

/// <summary>
/// Vem som låter hur. Rösterna är hummanden, grymtningar och visslingar, aldrig ord (art/ljud/voices.py). Rösten hör till slaget och inte
/// till personen: alla bärare på en gård låter som bärare, så att man hör vad man klickade på. Varje slag av soldat har sin egen, och
/// bäraren, hantlangaren och rekryten också. De andra yrkena delar på tre: de grova, de lätta och kvinnorna. Klarar sig utan Godot och
/// provas i sim.tests/Audio.
/// </summary>
public static class Voices
{
    private const string Algot = "algot", Holger = "holger";

    /// <summary>Slagen på Torpet och på Storgården, som i WAYS och WHO i art/ljud/voices.py. Cykelkåren finns bara på Storgården.</summary>
    private static readonly string[] Working = { "barare", "hantlangare", "rekryt", "grov", "latt", "kvinna" },
        Fighting = { "rafs", "gaffel", "slang", "kaffe", "ved", "maskin" };

    /// <summary>De tunga yrkena, som är ritade breda och bastanta. De andra karlarna har den lättare rösten.</summary>
    private static readonly HashSet<string> Heavy = new()
    {
        "skogshuggare", "vedhuggare", "stenrojare", "slaktare", "smed", "garvare", "bryggare", "fiskare", "skrotsamlare", "grisskotare", "maskinist",
    };

    private static readonly string[] Moods = { "val", "svar", "mutter", "oj" };

    /// <summary>Så många klick i rad på samma person svarar hen vänligt på, om de kommer tätare än så här många sekunder.</summary>
    public const int Patience = 4;
    public const double Forgets = 6;

    /// <summary>Alla röster. Den som bara arbetar får aldrig en order, och har inget svar på den.</summary>
    public static IEnumerable<string> EffectNames
    {
        get
        {
            foreach (var camp in new[] { "torp", "stor" })
            foreach (var kind in Working)
            foreach (var mood in Moods)
                if (mood != "svar") yield return $"rost_{camp}_{kind}_{mood}";
            foreach (var voice in Fighting.Select(k => $"torp_{k}").Concat(Fighting.Append("cykel").Select(k => $"stor_{k}")).Append(Algot).Append(Holger))
            foreach (var mood in Moods) yield return $"rost_{voice}_{mood}";
        }
    }

    /// <summary>Ljudet, som det heter i SoundBank.</summary>
    public static string Sound(GameState state, Person p, VoiceMood mood)
    {
        if (mood == VoiceMood.Ordered && p.Unit < 0) mood = VoiceMood.Picked;
        return $"rost_{Of(state, p)}_{Moods[(int)mood]}";
    }

    public static string Of(GameState state, Person p)
    {
        bool torpet = state.Players[p.Owner].Faction == Faction.Torpet;
        var unit = p.Unit >= 0 ? state.Data.Units[p.Unit] : null;
        if (unit is { Hero: true }) return torpet ? Algot : Holger;
        return $"{(torpet ? "torp" : "stor")}_{(unit is null ? Worker(p) : Soldier(unit.Id))}";
    }

    private static string Worker(Person p) => p.Role switch
    {
        PersonRole.Laborer => "hantlangare",
        PersonRole.Recruit => "rekryt",
        // Den som sitter i vedtraven kastar ved, som de vid katapulten.
        PersonRole.Worker when p.Profession == "vedkastare" => "ved",
        PersonRole.Worker when PersonNames.WearsSkirt(p.Profession) => "kvinna",
        PersonRole.Worker => Heavy.Contains(p.Profession) ? "grov" : "latt",
        _ => "barare",
    };

    /// <summary>Djuren och hästen har egna läten (GameAudio.BodyOf) och kommer aldrig hit för att svara, men ryttaren kan ropa oj.</summary>
    private static string Soldier(string unit) => unit switch
    {
        "hogaffelgardet" => "gaffel",
        "slangbellepojkarna" => "slang",
        "kaffedrangen" => "kaffe",
        "vedkatapulten" => "ved",
        "traktorn" or "angpiskan" => "maskin",
        "cykelkaren" => "cykel",
        _ => "rafs",
    };

    /// <summary>Har hen något att klaga på? Hungrig, utan plats vid bordet, på väg hem för dagen, eller utan något att arbeta med.</summary>
    public static bool IsCross(GameState state, Person p)
    {
        if (p.Pause is PauseKind.FullTable or PauseKind.CatOnTable || p.Job == PersonJob.ToHome) return true;
        var unit = p.Unit >= 0 ? state.Data.Units[p.Unit] : null;
        // Husbonden och hans gäng äter hemma. Gränsen är en andel av fullt humör, som i kärnan.
        if (unit is not { Household: true } && p.Mood * state.Data.Mood.Max <= state.Data.Mood.EatAt * state.MaxMood(p)) return true;
        return p.Job == PersonJob.AtWork && PersonTexts.Workplace(state, p) is { } house && HasRunOut(house);
    }

    /// <summary>Står huset still för att det fattas något till allt det gör?</summary>
    public static bool HasRunOut(Building b)
    {
        if (b.Stage != BuildingStage.Done || b.IsTaken || b.WorkerId < 0 || b.CurrentRecipe >= 0) return false;
        bool any = false;
        foreach (var r in b.Def.Recipes)
        {
            bool lacks = false;
            foreach (var a in r.In) lacks |= b.InputCount(a.Good) < a.Count;
            if (!lacks) return false;
            any = true;
        }
        return any;
    }
}
