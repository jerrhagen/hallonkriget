using System;
using System.Collections.Generic;
using System.Text.Json;
using Hallonkriget.Sim.Campaign;
using Hallonkriget.Sim.Data;

namespace Hallonkriget.Sim.Advice;

/// <summary>
/// Ett råd i ett uppdrag, från "uppdrag" i data/radgivare.json. Rådgivaren går igenom listan uppifrån och ger det
/// första rådet som är aktuellt: After gäller och Until gäller inte än. Ett råd utan Until sägs en gång.
/// PathTo är ett hus som ska få en stig: rådet är följt när dess dörr hänger ihop med ett förråd.
/// </summary>
public sealed record Lesson(MissionCondition[] After, MissionCondition[] Until, string Text, int PathTo = -1)
{
    /// <summary>Sägs rådet bara en gång, i stället för tills det är följt?</summary>
    public bool Once => Until.Length == 0 && PathTo < 0;

    public bool IsFollowed(GameState s, byte player) => !Once && s.MeetsAll(player, Until) && (PathTo < 0 || Roads.Reaches(s, player, PathTo));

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
            int path = e.TryGetProperty("stig_till", out var house) ? data.Building(house.GetString()!).Index : -1;
            lessons.Add(new Lesson(Conditions("efter"), Conditions("tills"), e.GetProperty("text").GetString()!, path));
        }
        return lessons.ToArray();
    }
}
