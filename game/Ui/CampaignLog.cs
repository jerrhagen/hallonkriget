using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using Godot;
using Hallonkriget.Sim.Campaign;

namespace Hallonkriget.Game.Ui;

/// <summary>
/// Hur uppdragen gick senast de klarades, i user://tidningen.json: det tidningen skriver sina annonser efter. Vilka
/// som är klarade står i CampaignProgress, som är äldre och inte får bero på den här filen. Ett uppdrag som klarades
/// innan tidningen fanns har inget resultat, och då håller den sig till sina egna annonser.
/// </summary>
public static class CampaignLog
{
    private static Dictionary<string, MissionResult>? _results;

    private static string File => ProjectSettings.GlobalizePath("user://tidningen.json");

    private static Dictionary<string, MissionResult> Results => _results ??= Read();

    public static MissionResult? ResultOf(Mission m) => Results.GetValueOrDefault(m.Id);

    public static void Write(Mission m, MissionResult result)
    {
        Results[m.Id] = result;
        if (CampaignProgress.IsPretending) return;
        try
        {
            string half = File + ".ny";
            System.IO.File.WriteAllText(half, JsonSerializer.Serialize(Results));
            System.IO.File.Move(half, File, overwrite: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            GD.PrintErr($"Kunde inte spara tidningen: {ex.Message}");
        }
    }

    /// <summary>För skärmbilder: så här gick det. Sparas inte.</summary>
    public static void Pretend(string mission, MissionResult result) => Results[mission] = result;

    private static Dictionary<string, MissionResult> Read()
    {
        if (!System.IO.File.Exists(File)) return new Dictionary<string, MissionResult>();
        try
        {
            var read = JsonSerializer.Deserialize<Dictionary<string, MissionResult>>(System.IO.File.ReadAllText(File)) ?? new Dictionary<string, MissionResult>();
            // En fil som någon har varit inne i och ändrat ska inte stoppa kampanjen.
            foreach (var (id, r) in new Dictionary<string, MissionResult>(read)) if (r?.Took is null || r.Lost is null) read.Remove(id);
            return read;
        }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException)
        {
            GD.PrintErr($"Tidningen i {File} går inte att läsa: {ex.Message}");
            return new Dictionary<string, MissionResult>();
        }
    }
}
