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
/// Vem som låter hur. Rösterna är hummanden, grymtningar och visslingar, aldrig ord (art/ljud/voices.py). Var och en har samma röst
/// hela matchen: den räknas ur personens nummer, som namnet. Klarar sig utan Godot och provas i sim.tests/Audio.
/// </summary>
public static class Voices
{
    private static readonly string[] Torpet = { "torp_1", "torp_2", "torp_3" }, Men = { "stor_1", "stor_2" }, Women = { "stor_3", "stor_4" };

    /// <summary>Algot har den lägsta rösten och Holger den bredaste.</summary>
    private const string Algot = "torp_1", Holger = "stor_2";

    private static readonly string[] Moods = { "val", "svar", "mutter", "oj" };

    /// <summary>Så många klick i rad på samma person svarar hen vänligt på, om de kommer tätare än så här många sekunder.</summary>
    public const int Patience = 4;
    public const double Forgets = 6;

    public static IEnumerable<string> EffectNames => Torpet.Concat(Men).Concat(Women).SelectMany(v => Moods.Select(m => $"rost_{v}_{m}"));

    /// <summary>Ljudet, som det heter i SoundBank.</summary>
    public static string Sound(GameState state, Person p, VoiceMood mood) => $"rost_{Of(state, p)}_{Moods[(int)mood]}";

    public static string Of(GameState state, Person p)
    {
        bool torpet = state.Players[p.Owner].Faction == Faction.Torpet;
        if (p.Unit >= 0 && state.Data.Units[p.Unit].Hero) return torpet ? Algot : Holger;
        var voices = torpet ? Torpet : PersonNames.IsWoman(state, p) ? Women : Men;
        return voices[p.Id % voices.Length];
    }

    /// <summary>Två med samma röst är inte lika stora: tonen är lite högre eller lägre, och alltid densamma för samma person.</summary>
    public static float PitchOf(Person p) => 1 + (p.Id * 5 % 7 - 3) * 0.012f;

    /// <summary>Har hen något att klaga på? Hungrig, utan plats vid bordet, på väg hem för dagen, eller utan något att arbeta med.</summary>
    public static bool IsCross(GameState state, Person p)
    {
        if (p.Pause is PauseKind.FullTable or PauseKind.CatOnTable || p.Job == PersonJob.ToHome) return true;
        var unit = p.Unit >= 0 ? state.Data.Units[p.Unit] : null;
        // Husbonden äter hemma. Gränsen är en andel av fullt humör, som i kärnan.
        if (unit is not { Hero: true } && p.Mood * state.Data.Mood.Max <= state.Data.Mood.EatAt * state.MaxMood(p)) return true;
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
