using System.Text.Json;
using Hallonkriget.Sim.Determinism;

namespace Hallonkriget.Sim.Data;

/// <summary>
/// Vad som krävs för att vinna vid hallonsnåret, från data/snaret.json: burkarna sylt, tiden i tick, och hur fort den egna
/// klockan går bakåt medan någon annan håller snåret, i procent.
/// </summary>
public sealed record ThicketRules(int Jars, int JarsToStart, int HoldTicks, int UnwindPercent)
{
    internal static ThicketRules Parse(string json)
    {
        using var doc = JsonDocument.Parse(json);
        int Int(string name) => doc.RootElement.GetProperty(name).GetInt32();
        var rules = new ThicketRules(Int("jars"), Int("jars_to_start"), Int("hold_minutes") * 60 * GameState.TicksPerSecond, Int("unwind_percent"));
        if (rules.Jars < 0 || rules.JarsToStart < 0 || rules.JarsToStart > rules.Jars || rules.HoldTicks < 1 || rules.UnwindPercent is < 0 or > 1000 || rules.UnwindPercent % GameState.TicksPerSecond != 0) throw new GameDataException("snaret.json: reglerna går inte ihop");
        return rules;
    }

    internal void AddToHash(ref StateHasher h)
    {
        h.Add(Jars);
        h.Add(JarsToStart);
        h.Add(HoldTicks);
        h.Add(UnwindPercent);
    }
}
