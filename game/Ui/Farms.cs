using System;
using System.Collections.Generic;
using System.Linq;
using Hallonkriget.Sim.Map;
using SimReplay = Hallonkriget.Sim.Replay.Replay;

namespace Hallonkriget.Game.Ui;

/// <summary>
/// Vad gårdarna kallas. Mot andra (och i en repris av en sådan match) har var och en ett namn: "Kalle", "Kalles". Mot datorn
/// är de andra grannen, som i resten av spelet. Delar flera en gård heter den som dem alla: "Aron och Lina".
/// </summary>
public static class Farms
{
    /// <summary>De som sitter på gården, var för sig. Ingen i en match mot datorn.</summary>
    public static IReadOnlyList<string> PeopleOn(SimReplay replay, int farm) =>
        farm >= 0 && farm < replay.Names.Count ? replay.Names[farm].Split(SimReplay.NameBreak) : Array.Empty<string>();

    /// <summary>Gårdens namn, eller null i en match mot datorn.</summary>
    public static string? NameOf(this Hud hud, int player) => PeopleOn(hud.Match.Replay, player) is { Count: > 0 } people ? Together(people) : null;

    /// <summary>Namnet på en gård: "Aron och Lina". Är de fler än tre står bara den första, för namnet ska rymmas där det annars står ett, och gå att böja: "Aron och de andras".</summary>
    public static string Together(IReadOnlyList<string> people) => people.Count <= 3 ? Listed(people) : $"{people[0]} och de andra";

    /// <summary>"Kalle". När ingen har något namn "Grannen", eller "Lagkamraten" om datorn spelar en gård i vårt lag.</summary>
    public static string Called(this Hud hud, int player) => hud.NameOf(player) ?? (hud.IsMate(player) ? "Lagkamraten" : "Grannen");

    private static bool IsMate(this Hud hud, int player) => player != hud.Me && hud.IsOurSide((byte)player);

    /// <summary>"Kalles", "Grannens" eller "Lagkamratens".</summary>
    public static string Whose(this Hud hud, int player) => Genitive(hud.Called(player));

    /// <summary>Samma sak mitt i en mening: "Kalles", "grannens".</summary>
    public static string WhoseSmall(this Hud hud, int player) => hud.NameOf(player) is { } name ? Genitive(name) : hud.IsMate(player) ? "lagkamratens" : "grannens";

    /// <summary>Den som heter Lars, Max eller Franz får inget s till.</summary>
    public static string Genitive(string name) => name.Length > 0 && char.ToLowerInvariant(name[^1]) is 's' or 'x' or 'z' or 'ß' ? name : name + "s";

    /// <summary>Är vi eller en lagkamrat den som håller platsen?</summary>
    public static bool IsOurSide(this Hud hud, byte player) => player != GameMap.NoOwner && !hud.State.AreEnemies(hud.Me, player);

    /// <summary>Kalle, Lina och Majken.</summary>
    public static string Listed(IReadOnlyList<string> names) => names.Count < 2 ? string.Concat(names) : $"{string.Join(", ", names.Take(names.Count - 1))} och {names[^1]}";
}
