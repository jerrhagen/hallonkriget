using System;
using System.Collections.Generic;
using System.Text.Json;
using Hallonkriget.Sim.Campaign;
using Hallonkriget.Sim.Data;

namespace Hallonkriget.Sim.Advice;

/// <summary>
/// Ett råd i ett uppdrag, från "uppdrag" i data/radgivare.json. Rådgivaren går igenom listan uppifrån och ger det
/// första rådet som är aktuellt: After gäller och Until gäller inte än. Ett råd utan Until sägs en gång.
/// </summary>
public sealed record Lesson(MissionCondition[] After, MissionCondition[] Until, string Text)
{
    /// <summary>Råden för uppdraget, eller inga om filen inte har några.</summary>
    public static Lesson[] Parse(string json, string mission, GameData data)
    {
        using var doc = JsonDocument.Parse(json);
        if (!doc.RootElement.TryGetProperty("uppdrag", out var all) || !all.TryGetProperty(mission, out var list)) return Array.Empty<Lesson>();
        var lessons = new List<Lesson>();
        foreach (var e in list.EnumerateArray())
        {
            MissionCondition[] Conditions(string name) =>
                e.TryGetProperty(name, out var c) ? MissionReader.ParseConditions(data, c) : Array.Empty<MissionCondition>();
            lessons.Add(new Lesson(Conditions("efter"), Conditions("tills"), e.GetProperty("text").GetString()!));
        }
        return lessons.ToArray();
    }
}
