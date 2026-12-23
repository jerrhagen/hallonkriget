using System;

namespace Hallonkriget.Sim.Replay;

/// <summary>
/// Spelets version, tre tal som 0.9.0. Den står på ett ställe, config/version i game/project.godot, och
/// Directory.Build.props lägger in den i programmet när det byggs.
///
/// Versionen är det spelaren ser. Vad som går att spela upp avgörs av Replay.RulesVersion och speldatans kontrollsumma, så en
/// sparfil från en äldre version går att öppna så länge reglerna är desamma. I multiplayer måste alla ha samma version.
/// </summary>
public static class GameVersion
{
    public static string Current { get; } = typeof(GameVersion).Assembly.GetName().Version!.ToString(3);

    /// <summary>
    /// Läser "0.9.0" eller "v0.9.0". Null om det är något annat: texten kan komma från nätet eller en trasig fil, så bara det
    /// som är en version får visas.
    /// </summary>
    public static string? Clean(string text) => Parse(text)?.ToString(3);

    /// <summary>Är version nyare än than? Nej om någon av dem inte är en version.</summary>
    public static bool IsNewer(string version, string than) => Parse(version) is { } a && Parse(than) is { } b && a > b;

    private static Version? Parse(string text)
    {
        if (text.StartsWith('v')) text = text[1..];
        // Version godtar också två och fyra tal, och mellanslag runt dem.
        foreach (char c in text) if (c is not ('.' or (>= '0' and <= '9'))) return null;
        return Version.TryParse(text, out var v) && v.Build >= 0 && v.Revision < 0 ? v : null;
    }
}
