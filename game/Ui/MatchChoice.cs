using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Hallonkriget.Game.Net;
using Hallonkriget.Game.View;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Map;
using SimReplay = Hallonkriget.Sim.Replay.Replay;

namespace Hallonkriget.Game.Ui;

/// <summary>Det man väljer på sidan Nytt spel: karta, läger, svårighetsgrad och frö.</summary>
public sealed record MatchChoice(string Map, Faction Faction, Difficulty Difficulty, ulong Seed)
{
    public LocalMatch Start(GameData data) => new(data, GameFiles.LoadMap(Map), Seed, Faction, Difficulty);

    /// <summary>Samma karta, läger och svårighetsgrad som i en match, med ett nytt frö.</summary>
    public static MatchChoice Again(SimReplay replay) => new(replay.Map.Id, replay.Players[0].Faction,
        replay.Players.Count > 1 ? replay.Players[1].Difficulty : Difficulty.Normal, RandomSeed());

    public static ulong RandomSeed() => (ulong)Random.Shared.Next(1, 10000);
}

/// <summary>En karta i data/maps med det namn den visas med.</summary>
public sealed record MapInfo(string Name, MapDef Map)
{
    /// <summary>Kartorna med två startplatser, i bokstavsordning. En karta som inte går att läsa hoppas över.</summary>
    public static List<MapInfo> ForTwo()
    {
        var list = new List<MapInfo>();
        foreach (var path in Directory.GetFiles(Path.Combine(GameFiles.DataDir, "maps"), "*.json").OrderBy(p => p, StringComparer.Ordinal))
        {
            try
            {
                string json = File.ReadAllText(path);
                var map = MapDef.Parse(json);
                if (map.Starts.Length == 2) list.Add(new MapInfo(NameOf(json, map.Id), map));
            }
            catch (Exception ex) when (ex is GameDataException or JsonException or KeyNotFoundException)
            {
                Godot.GD.PrintErr($"Kartan {path} går inte att läsa: {ex.Message}");
            }
        }
        return list;
    }

    /// <summary>"name" i kartfilen, annars id:t med stor bokstav.</summary>
    private static string NameOf(string json, string id)
    {
        using var doc = JsonDocument.Parse(json);
        return doc.RootElement.TryGetProperty("name", out var name) && name.GetString() is { Length: > 0 } text ? text : Pretty(id);
    }

    public static string Pretty(string id) => id.Length == 0 ? "" : char.ToUpperInvariant(id[0]) + id[1..].Replace('_', ' ');
}
