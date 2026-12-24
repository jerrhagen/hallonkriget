using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;

namespace Hallonkriget.Game.View;

/// <summary>Texterna i data/gomt.json. Hur de skrivs står överst i filen. Utan Godot, så att de provas av sim.tests (Gomt).</summary>
public sealed class SecretTexts
{
    /// <summary>Raden vid musen: nyckel -> vad det heter och hur det är med det.</summary>
    public IReadOnlyDictionary<string, (string Name, string Text)> Hints { get; }

    /// <summary>Det Sixten och Major svarar när man klickar på dem, i omgångar.</summary>
    public string[][] Cat { get; }
    public string[][] Dog { get; }

    public string[] Radio { get; }
    public string[] Adverts { get; }

    private readonly Dictionary<string, string[]> _lines = new();

    private SecretTexts(JsonElement root)
    {
        Hints = root.GetProperty("vid").EnumerateObject().ToDictionary(p => p.Name, p => (p.Value[0].GetString()!, p.Value[1].GetString()!));
        Cat = Rounds(root.GetProperty("sixten"));
        Dog = Rounds(root.GetProperty("major"));
        Radio = Texts(root.GetProperty("radio"));
        Adverts = Texts(root.GetProperty("annonser"));
        foreach (var p in root.EnumerateObject())
            if (p.Value.ValueKind == JsonValueKind.String) _lines[p.Name] = new[] { p.Value.GetString()! };
            else if (p.Value.ValueKind == JsonValueKind.Array && p.Value[0].ValueKind == JsonValueKind.String) _lines[p.Name] = Texts(p.Value);
        foreach (var p in root.GetProperty("loggen").EnumerateObject()) _lines[$"loggen.{p.Name}"] = new[] { p.Value.GetString()! };
    }

    public static SecretTexts Parse(string json)
    {
        using var doc = JsonDocument.Parse(json);
        return new SecretTexts(doc.RootElement);
    }

    /// <summary>Den pick:e raden med nyckeln, runt runt.</summary>
    public string Say(string key, int pick = 0) => _lines[key] is var all ? all[Math.Abs(pick) % all.Length] : "";

    private static string[] Texts(JsonElement e) => e.EnumerateArray().Select(v => v.GetString()!).ToArray();
    private static string[][] Rounds(JsonElement e) => e.EnumerateArray().Select(Texts).ToArray();
}
