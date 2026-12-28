using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Godot;
using Hallonkriget.Game.Net;
using Hallonkriget.Game.View;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Data;

namespace Hallonkriget.Game.Ui;

/// <summary>
/// Repriserna i user://repriser/. En match sparas där av sig själv när den är avgjord, och en match mot andra också när man
/// lämnar den, och var femte minut medan den pågår (AutoSaves). De senaste ligger kvar; äldre tas bort. En fil går att skicka till en kompis med samma version av spelet.
/// </summary>
public static class ReplayFiles
{
    /// <summary>En ny fil, för en match som börjar nu.</summary>
    public static string Fresh => Path.Combine(Folder, $"{DateTime.Now:yyyyMMdd_HHmmss}.hkr");

    private const int Kept = 30, LeastTicks = 3 * 60 * GameState.TicksPerSecond;

    public static string Folder
    {
        get
        {
            var dir = ProjectSettings.GlobalizePath("user://repriser");
            Directory.CreateDirectory(dir);
            return dir;
        }
    }

    public static List<SaveFile> All(GameData data) => SaveFiles.In(Folder, data, Title, replay => replay.EndTick);

    /// <summary>Vilka som spelade, och på vilken karta.</summary>
    private static string Title(Sim.Replay.Replay replay)
    {
        string map = MapInfo.NameOf(replay.Map.Id);
        if (replay.Names.Count == 0) return $"{map}, {Catalog.Name(replay.Players[0].Faction)} mot datorn";
        // Lagen var för sig: "Aron och Kalle mot Lina och Majken". De som delade gård står som lagkamrater.
        var sides = replay.Players.Select((p, i) => (p.Team, Side: p.Team == 0 ? -1 - i : p.Team, People: Farms.PeopleOn(replay, i))).GroupBy(p => p.Side).Select(g => Farms.Listed(g.SelectMany(p => p.People).ToList()));
        return $"{string.Join(" mot ", sides)}, {map}";
    }

    /// <summary>Sparar matchen om den är lång nog att vara något att se. Svarar med filen, eller null.</summary>
    public static string? Keep(IMatch match, string path)
    {
        if (match is ReplayMatch || match.State.TickCount < LeastTicks || match.State.Mission is not null) return null;
        try
        {
            SaveFiles.Save(match, path);
            foreach (var old in Directory.GetFiles(Folder, "*.hkr").OrderByDescending(File.GetLastWriteTime).Skip(Kept)) File.Delete(old);
            return path;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            GD.PrintErr($"Reprisen gick inte att spara: {ex.Message}");
            return null;
        }
    }
}
