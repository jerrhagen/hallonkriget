using System.Collections.Generic;
using System.Linq;
using Hallonkriget.Sim.Map;

namespace Hallonkriget.Game.Ui;

/// <summary>
/// Vad gårdarna kallas. Mot andra (och i en repris av en sådan match) har var och en ett namn: "Kalle", "Kalles". Mot datorn
/// är de andra grannen, som i resten av spelet.
/// </summary>
public static class Farms
{
    /// <summary>Spelarens namn, eller null i en match mot datorn.</summary>
    public static string? NameOf(this Hud hud, int player) => hud.Match.Replay.Names is var names && player >= 0 && player < names.Count ? names[player] : null;

    /// <summary>"Kalle", eller "Grannen" när ingen har något namn.</summary>
    public static string Called(this Hud hud, int player) => hud.NameOf(player) ?? "Grannen";

    /// <summary>"Kalles", eller "Grannens".</summary>
    public static string Whose(this Hud hud, int player) => Genitive(hud.Called(player));

    /// <summary>Samma sak mitt i en mening: "Kalles", "grannens".</summary>
    public static string WhoseSmall(this Hud hud, int player) => hud.NameOf(player) is { } name ? Genitive(name) : "grannens";

    /// <summary>Den som heter Lars, Max eller Franz får inget s till.</summary>
    public static string Genitive(string name) => name.Length > 0 && char.ToLowerInvariant(name[^1]) is 's' or 'x' or 'z' or 'ß' ? name : name + "s";

    /// <summary>Är vi eller en lagkamrat den som håller platsen?</summary>
    public static bool IsOurSide(this Hud hud, byte player) => player != GameMap.NoOwner && !hud.State.AreEnemies(hud.Me, player);

    /// <summary>Kalle, Lina och Majken.</summary>
    public static string Listed(IReadOnlyList<string> names) => names.Count < 2 ? string.Concat(names) : $"{string.Join(", ", names.Take(names.Count - 1))} och {names[^1]}";
}
