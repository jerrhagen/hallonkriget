using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Godot;
using Hallonkriget.Sim.Campaign;
using Hallonkriget.Sim.Data;

namespace Hallonkriget.Game.Ui;

/// <summary>
/// Vilka uppdrag som är klarade, i user://kampanj.json, med den bästa tiden. Uppdragen låses upp i ordning: det
/// första som inte är klarat, och alla före det.
/// </summary>
public static class CampaignProgress
{
    private static Dictionary<string, int>? _done; // uppdragets id och ticket det klarades på

    /// <summary>Uppdragen är klarade på låtsas, för en skärmbild. Då sparas ingenting.</summary>
    public static bool IsPretending { get; private set; }

    private static string File => ProjectSettings.GlobalizePath("user://kampanj.json");

    private static Dictionary<string, int> Done => _done ??= Read();

    public static bool IsDone(Mission m) => Done.ContainsKey(m.Id);

    public static bool IsOpen(GameData data, Mission m) => IsDone(m) || m == Next(data);

    /// <summary>Uppdraget som står på tur, eller null när alla är klarade.</summary>
    public static Mission? Next(GameData data) => data.Campaign.Missions.FirstOrDefault(m => !IsDone(m));

    public static void Complete(Mission m, int tick)
    {
        if (Done.TryGetValue(m.Id, out int best) && best <= tick) return;
        Done[m.Id] = tick;
        if (IsPretending) return;
        try
        {
            string half = File + ".ny";
            System.IO.File.WriteAllText(half, JsonSerializer.Serialize(Done));
            System.IO.File.Move(half, File, overwrite: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            GD.PrintErr($"Kunde inte spara kampanjen: {ex.Message}");
        }
    }

    /// <summary>För skärmbilder: de första uppdragen är klarade. Sparas inte.</summary>
    public static void Pretend(GameData data, int count)
    {
        IsPretending = true;
        _done = data.Campaign.Missions.Take(count).ToDictionary(m => m.Id, _ => 600);
    }

    private static Dictionary<string, int> Read()
    {
        if (!System.IO.File.Exists(File)) return new Dictionary<string, int>();
        try
        {
            return JsonSerializer.Deserialize<Dictionary<string, int>>(System.IO.File.ReadAllText(File)) ?? new Dictionary<string, int>();
        }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException)
        {
            GD.PrintErr($"Kampanjen i {File} går inte att läsa: {ex.Message}");
            return new Dictionary<string, int>();
        }
    }
}
