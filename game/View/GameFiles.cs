using System;
using System.Collections.Generic;
using System.IO;
using Godot;
using Hallonkriget.Sim.Ai;
using Hallonkriget.Sim.Campaign;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Map;

namespace Hallonkriget.Game.View;

/// <summary>
/// Speldatan i data/ och sparfilerna. Från editorn ligger data/ bredvid game/. I ett exporterat spel
/// ligger den inpackad i programmet (tools/exportera.py kopierar in den som res://data före exporten)
/// och packas upp till användarmappen vid start, så att resten av koden kan läsa vanliga filer.
/// </summary>
public static class GameFiles
{
    private static string? _dataDir;

    public static string DataDir => _dataDir ??= FindData();

    private static string FindData()
    {
        string beside = Path.Combine(ProjectSettings.GlobalizePath("res://"), "..", "data");
        if (File.Exists(Path.Combine(beside, "goods.json"))) return Path.GetFullPath(beside);

        if (Godot.FileAccess.FileExists("res://data/goods.json"))
        {
            string target = ProjectSettings.GlobalizePath("user://speldata");
            Unpack("res://data", target);
            return target;
        }

        // Äldre byggen: data/ bredvid programfilen.
        string byExe = Path.Combine(Path.GetDirectoryName(OS.GetExecutablePath()) ?? ".", "data");
        if (File.Exists(Path.Combine(byExe, "goods.json"))) return Path.GetFullPath(byExe);
        throw new DirectoryNotFoundException("Hittar inte speldatan (data/goods.json)");
    }

    /// <summary>
    /// Kopierar en mapp ur programmets paket till en vanlig mapp på disken. Bara det som skiljer sig skrivs: efter en
    /// uppdatering det som är nytt, annars ingenting, så att två spel som är igång samtidigt inte rycker undan filerna för varandra.
    /// </summary>
    private static void Unpack(string from, string to)
    {
        Directory.CreateDirectory(to);
        using var dir = DirAccess.Open(from);
        if (dir is null) return;
        var kept = new HashSet<string>();
        foreach (string name in dir.GetFiles())
        {
            // Godot kan lägga .import och .remap bredvid; bara speldatans egna filer ska med.
            if (!name.EndsWith(".json")) continue;
            string file = Path.Combine(to, name);
            byte[] bytes = Godot.FileAccess.GetFileAsBytes($"{from}/{name}");
            kept.Add(name);
            if (!File.Exists(file) || !bytes.AsSpan().SequenceEqual(File.ReadAllBytes(file))) File.WriteAllBytes(file, bytes);
        }
        foreach (string sub in dir.GetDirectories())
        {
            kept.Add(sub);
            Unpack($"{from}/{sub}", Path.Combine(to, sub));
        }
        // Det som en äldre version hade men inte den här.
        foreach (string old in Directory.GetFiles(to)) if (!kept.Contains(Path.GetFileName(old))) File.Delete(old);
        foreach (string old in Directory.GetDirectories(to)) if (!kept.Contains(Path.GetFileName(old))) Directory.Delete(old, recursive: true);
    }

    /// <summary>everything: också det som är avstängt i filerna, för provscenerna.</summary>
    public static GameData LoadData(bool everything = false) => GameData.FromFiles(ReadText, everything);

    /// <summary>En av filerna i data/.</summary>
    public static string ReadText(string name) => File.ReadAllText(Path.Combine(DataDir, name));

    public static MapDef LoadMap(string id) => MapDef.Parse(File.ReadAllText(Path.Combine(DataDir, "maps", id + ".json")));

    public static BuildOrder LoadBuildOrder(string id, GameData data) =>
        BuildOrder.Parse(File.ReadAllText(Path.Combine(DataDir, "ai", id + ".json")), data);

    public static MissionPlan LoadMissionPlan(string id, GameData data) =>
        MissionPlan.Parse(File.ReadAllText(Path.Combine(DataDir, "ai", "uppdrag", id + ".json")), data);

    /// <summary>Sparfilerna ligger i användarens Godot-mapp, user://spara/.</summary>
    public static string SaveDir
    {
        get
        {
            var dir = ProjectSettings.GlobalizePath("user://spara");
            Directory.CreateDirectory(dir);
            return dir;
        }
    }
}
