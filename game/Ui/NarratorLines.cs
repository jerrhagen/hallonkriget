using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Hallonkriget.Game.View;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Map;

namespace Hallonkriget.Game.Ui;

/// <summary>Berättarens texter i data/berattaren.json. Hur raderna skrivs står överst i filen.</summary>
public sealed class NarratorLines
{
    private static readonly string[] Words =
    {
        "noll", "en", "två", "tre", "fyra", "fem", "sex", "sju", "åtta", "nio", "tio", "elva", "tolv", "tretton", "fjorton", "femton",
        "sexton", "sjutton", "arton", "nitton", "tjugo",
    };

    private readonly Dictionary<string, string[]> _lines = new();

    public static NarratorLines Load()
    {
        var result = new NarratorLines();
        using var doc = JsonDocument.Parse(File.ReadAllText(Path.Combine(GameFiles.DataDir, "berattaren.json")));
        foreach (var p in doc.RootElement.EnumerateObject())
        {
            if (p.Value.ValueKind == JsonValueKind.Array) result._lines[p.Name] = p.Value.EnumerateArray().Select(v => v.GetString()!).ToArray();
            if (p.Value.ValueKind == JsonValueKind.Object)
                foreach (var form in p.Value.EnumerateObject()) result._lines[$"{p.Name}.{form.Name}"] = new[] { form.Value.GetString()! };
        }
        return result;
    }

    /// <summary>En rad med luckorna ifyllda. pick väljer mellan flera, så att samma händelse ger samma rad.</summary>
    public string Say(string key, int pick, params (string Name, string Value)[] fill)
    {
        if (!_lines.TryGetValue(key, out var lines) || lines.Length == 0) return "";
        string text = lines[Math.Abs(pick) % lines.Length];
        foreach (var (name, value) in fill)
            text = text.Replace($"{{{name}}}", value).Replace($"{{{Capital(name)}}}", Capital(value));
        return text;
    }

    /// <summary>En rad som räknar något, i rätt form.</summary>
    public string Count(string key, int n, params (string, string)[] fill) =>
        Say($"{key}.{(n == 0 ? "noll" : n == 1 ? "en" : "flera")}", 0, fill.Append(("antal", Word(n))).ToArray());

    public static string Word(int n) => n >= 0 && n < Words.Length ? Words[n] : n.ToString();

    public static string Capital(string text) => text.Length == 0 ? "" : char.ToUpper(text[0]) + text[1..];

    public static string Small(string text) => text.Length == 0 ? "" : char.ToLower(text[0]) + text[1..];

    /// <summary>
    /// Var på kartan det hände, som man skulle säga det: vid ett hus, annars vid något i terrängen, annars på
    /// någons mark.
    /// </summary>
    public static string PlaceOf(GameState state, TilePoint at, byte me)
    {
        Building? house = null;
        int nearest = 6;
        foreach (var b in state.Buildings)
        {
            if (b.Stage == BuildingStage.Ruined || b.Def.IsWall) continue;
            int d = Math.Max(Math.Abs(b.Entrance.X - at.X), Math.Abs(b.Entrance.Y - at.Y));
            if (d < nearest) (nearest, house) = (d, b);
        }
        if (house is not null) return house.Owner == me ? $"vid {Small(house.Def.Name)}" : $"på grannens gård, vid {Small(house.Def.Name)}";

        string? place = null;
        int best = 6;
        for (int y = at.Y - 5; y <= at.Y + 5; y++)
        for (int x = at.X - 5; x <= at.X + 5; x++)
        {
            var p = new TilePoint(x, y);
            int d = Math.Max(Math.Abs(x - at.X), Math.Abs(y - at.Y));
            if (d >= best || !state.Map.Inside(p) || NameOf(state.Map.TerrainAt(p)) is not { } name) continue;
            (best, place) = (d, name);
        }
        if (place is not null) return place;
        byte owner = state.Map.OwnerAt(at);
        return owner == me ? "på vår mark" : owner == GameMap.NoOwner ? "i ingenmansland" : "på grannens mark";
    }

    private static string? NameOf(Terrain t) => t switch
    {
        Terrain.RaspberryThicket => "vid hallonsnåret",
        Terrain.PlumTree => "under plommonträden",
        Terrain.Water => "vid sjön",
        Terrain.Bog => "vid myren",
        Terrain.Road => "på landsvägen",
        Terrain.ScrapHeap => "vid skrothögen",
        Terrain.Meadow => "på ängen",
        Terrain.Stony => "i stenbacken",
        Terrain.Forest => "i skogsbrynet",
        _ => null,
    };
}
