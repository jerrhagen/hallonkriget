using System;
using System.Collections.Generic;
using System.Text.Json;
using Hallonkriget.Sim.Campaign;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Sim.Advice;

/// <summary>
/// Ett råd i ett uppdrag, från "uppdrag" i data/radgivare.json. Rådgivaren går igenom listan uppifrån och ger det
/// första rådet som är aktuellt: After gäller och Until gäller inte än. Ett råd utan Until sägs en gång.
/// PathTo är ett hus som ska få en stig: rådet är följt när dess dörr hänger ihop med ett förråd. Recruits är så många
/// som ska ha kallats in: soldaterna räknas, rekryterna och de som står i kö i Lillstugan. Choose är en vara som ett hus
/// ska ställas på: rådet är följt redan när den är vald, inte först när den är gjord.
/// </summary>
public sealed record Lesson(MissionCondition[] After, MissionCondition[] Until, string Text, int PathTo = -1, int Recruits = 0, int Choose = -1)
{
    /// <summary>Sägs rådet bara en gång, i stället för tills det är följt?</summary>
    public bool Once => Until.Length == 0 && PathTo < 0 && Recruits == 0;

    public bool IsFollowed(GameState s, byte player) => !Once && (s.MeetsAll(player, Until) || IsChosen(s, player)) && (PathTo < 0 || Roads.Reaches(s, player, PathTo)) && CalledUp(s, player) >= Recruits;

    private bool IsChosen(GameState s, byte player)
    {
        if (Choose < 0) return false;
        foreach (var b in s.Buildings)
        {
            if (b.Owner != player || b.SelectedRecipe < 0) continue;
            foreach (var a in b.Def.Recipes[b.SelectedRecipe].Out) if (a.Good == Choose) return true;
        }
        return false;
    }

    private static int CalledUp(GameState s, byte player)
    {
        int n = 0;
        for (int u = 0; u < s.Data.Units.Count; u++) n += s.Players[player].Equipped[u] * s.Data.Units[u].Recruits;
        foreach (var p in s.People) if (p.Owner == player && p.Role == PersonRole.Recruit) n++;
        foreach (var b in s.Buildings)
        {
            if (b.Owner != player) continue;
            foreach (var q in b.TrainingQueue) if (q.Role == PersonRole.Recruit) n++;
        }
        return n;
    }

    /// <summary>Råden för uppdraget, eller inga om filen inte har några.</summary>
    public static Lesson[] Parse(string json, string mission, GameData data)
    {
        using var doc = JsonDocument.Parse(json);
        if (!doc.RootElement.TryGetProperty("uppdrag", out var all) || !all.TryGetProperty(mission, out var list)) return Array.Empty<Lesson>();
        return Read(list, data);
    }

    /// <summary>Råden i en vanlig match, från "match": fram till de första bröden och de första soldaterna.</summary>
    public static Lesson[] ParseMatch(string json, Faction faction, GameData data)
    {
        using var doc = JsonDocument.Parse(json);
        return Read(doc.RootElement.GetProperty("match").GetProperty(faction == Faction.Torpet ? "sixten" : "major"), data);
    }

    private static Lesson[] Read(JsonElement list, GameData data)
    {
        var lessons = new List<Lesson>();
        foreach (var e in list.EnumerateArray())
        {
            MissionCondition[] Conditions(string name) =>
                e.TryGetProperty(name, out var c) ? MissionReader.ParseConditions(data, c) : Array.Empty<MissionCondition>();
            int path = e.TryGetProperty("stig_till", out var house) ? data.Building(house.GetString()!).Index : -1;
            int choose = e.TryGetProperty("valt", out var good) ? data.GoodIndex(good.GetString()!) : -1;
            lessons.Add(new Lesson(Conditions("efter"), Conditions("tills"), e.GetProperty("text").GetString()!, path, e.TryGetProperty("rekryter", out var men) ? men.GetInt32() : 0, choose));
        }
        return lessons.ToArray();
    }
}
