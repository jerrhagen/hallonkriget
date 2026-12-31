using System.Text.Json;
using Hallonkriget.Sim.Determinism;

namespace Hallonkriget.Sim.Data;

/// <summary>
/// Det som är annorlunda på ett slagfält (sim/Battlefield), från data/slagfalt.json. MoodPercent är hur mycket humör alla har mot hemma
/// på gården, i procent, och de som skjuter har lika mycket fler skott. EasyMoodPercent är hur mycket av humöret datorns folk har från
/// början på lätt.
/// </summary>
public sealed record BattlefieldRules(int MoodPercent, int EasyMoodPercent)
{
    /// <summary>Utan filen är det som på gården.</summary>
    public static readonly BattlefieldRules None = new(100, 100);

    internal static BattlefieldRules Parse(string json)
    {
        using var doc = JsonDocument.Parse(json);
        var rules = new BattlefieldRules(doc.RootElement.GetProperty("mood_percent").GetInt32(), doc.RootElement.GetProperty("easy_mood_percent").GetInt32());
        if (rules.MoodPercent is < 100 or > 1000) throw new GameDataException("slagfalt.json: mood_percent ska vara 100 till 1000");
        if (rules.EasyMoodPercent is < 10 or > 100) throw new GameDataException("slagfalt.json: easy_mood_percent ska vara 10 till 100");
        return rules;
    }

    internal void AddToHash(ref StateHasher h)
    {
        h.Add(MoodPercent);
        h.Add(EasyMoodPercent);
    }
}
