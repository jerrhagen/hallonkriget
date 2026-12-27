using System;
using System.Text.Json;
using Hallonkriget.Sim.Replay;

namespace Hallonkriget.Game.Ui;

/// <summary>
/// Det spelet säger när två versioner möts: i lobbyn, i listan över sparade spel och när det finns en nyare. Klarar sig
/// utan Godot och provas i sim.tests/Release.
/// </summary>
public static class VersionTexts
{
    /// <summary>Till gästen som fick nej av värden. host är värdens version, eller tom om den inte sade någon.</summary>
    public static string ForGuest(string host, string own) =>
        host.Length == 0 ? $"Värden har en annan version av spelet än du ({own}). Alla måste ha samma."
        // Samma nummer men gjorda vid olika tillfällen. Händer den som bygger spelet själv.
        : host == own ? $"Ni har båda version {own}, men spelen är gjorda vid olika tillfällen. Hämta det på nytt, båda två."
        : GameVersion.IsNewer(host, own) ? $"Värden har version {host} och du har {own}. Hämta den nya, så kan ni spela ihop."
        : $"Värden har version {host} och du har {own}. Värden behöver hämta den nya.";

    /// <summary>Till värden, om en gäst som fick nej. Ryms på två rader bredvid knapparna; gästen får veta resten.</summary>
    public static string ForHost(string guest, string own) =>
        guest.Length == 0 ? "Någon med en annan version försökte ansluta."
        : guest == own ? $"Någon med ett annat {own} försökte ansluta. Hämta spelet på nytt, båda två."
        : $"Någon med {guest} försökte ansluta. Du har {own}.";

    /// <summary>
    /// Varför en sparfil inte går att öppna, eller null om den gör det. file är filens början, fits om reglerna och
    /// speldatan stämmer. Versionen avgör inte: en fil från en äldre version går att öppna så länge reglerna är desamma.
    /// </summary>
    public static string? SaveProblem(ReplayHeader file, bool fits, string own)
    {
        if (fits) return null;
        if (GameVersion.IsNewer(file.Version, own) || file.Format > Replay.FormatVersion || file.Rules > Replay.RulesVersion)
            return $"Sparad i {Named(file.Version, "en nyare version")}. Hämta den för att öppna spelet.";
        if (file.Version == own) return "Sparad med andra regler. Går inte att öppna.";
        return $"Sparad i {Named(file.Version, "en äldre version")}. Går inte att öppna i {own}.";
    }

    private static string Named(string version, string otherwise) => version.Length > 0 ? $"version {version}" : otherwise;

    /// <summary>
    /// Den senaste utgåvans version ur GitHubs svar (releases/latest), om den är nyare än den egna. Null annars, och null när
    /// svaret är något annat än väntat: då är det ingenting att visa. Med file räknas bara en utgåva där en fil slutar så.
    /// </summary>
    public static string? NewerIn(string answer, string own, string file = "")
    {
        try
        {
            using var json = JsonDocument.Parse(answer);
            if (json.RootElement.ValueKind != JsonValueKind.Object || !json.RootElement.TryGetProperty("tag_name", out var tag) || tag.ValueKind != JsonValueKind.String) return null;
            string? version = GameVersion.Clean(tag.GetString()!);
            return version is not null && GameVersion.IsNewer(version, own) && (file.Length == 0 || Has(json.RootElement, file)) ? version : null;
        }
        catch (Exception e) when (e is JsonException or InvalidOperationException)
        {
            return null;
        }
    }

    private static bool Has(JsonElement release, string file)
    {
        if (!release.TryGetProperty("assets", out var files) || files.ValueKind != JsonValueKind.Array) return false;
        foreach (var one in files.EnumerateArray())
            if (one.ValueKind == JsonValueKind.Object && one.TryGetProperty("name", out var name) && name.ValueKind == JsonValueKind.String
                && name.GetString()!.EndsWith(file, StringComparison.Ordinal)) return true;
        return false;
    }
}
