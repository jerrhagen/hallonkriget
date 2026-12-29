using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Hallonkriget.Sim;
using SimReplay = Hallonkriget.Sim.Replay.Replay;

namespace Hallonkriget.Game.Ui;

/// <summary>
/// Matcherna som är vunna, i en liten fil bland sparfilerna. Den som går ut mitt i ett uppdrag, fortsätter det och vinner har kvar filen som
/// skrevs på vägen ut, och då ska menyn inte erbjuda den med Fortsätt. Ingen fil tas bort: de står kvar under Ladda, för den som vill gå tillbaka.
/// En förlorad match räknas inte hit. Där är det förra sparet just det man vill ha.
///
/// Klarar sig utan Godot och provas i sim.tests/Release.
/// </summary>
public static class WonMatches
{
    public const string FileName = "vunna.txt";

    /// <summary>Så många segrar är det plats för. De äldsta faller bort.</summary>
    public const int Kept = 100;

    /// <summary>Matchen är vunnen nu.</summary>
    public static void Note(string folder, SimReplay match, DateTime now)
    {
        try
        {
            string path = Path.Combine(folder, FileName), name = NameOf(match);
            var lines = Read(path).Where(l => l.Match != name).Append((Match: name, Won: now)).TakeLast(Kept);
            AutoSaves.WriteSafely(path, System.Text.Encoding.UTF8.GetBytes(string.Concat(lines.Select(l => $"{l.Match}\t{l.Won.ToUniversalTime().Ticks.ToString(CultureInfo.InvariantCulture)}\n"))));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Då erbjuder menyn en vunnen match. Det gör ingen skada.
        }
    }

    /// <summary>Är sparfilen från en match som är vunnen sedan dess? Den som börjar om uppdraget och går ut igen har en nyare fil, och den räknas inte.</summary>
    public static bool Includes(string folder, SimReplay save, DateTime saved)
    {
        string name = NameOf(save);
        return Read(Path.Combine(folder, FileName)).Any(l => l.Match == name && saved.ToUniversalTime() <= l.Won);
    }

    /// <summary>Uppdraget eller kartan, fröet och gårdarna: det som är detsamma i alla sparfiler från en match.</summary>
    private static string NameOf(SimReplay r) => string.Create(CultureInfo.InvariantCulture,
        $"{r.MissionId}|{r.Map.Id}|{r.Seed}|{r.Start}|{r.Victory}{(r.Sight == SightRule.Seen ? ",sikt" : "")}{(r.Places == PlaceRule.Places ? ",platser" : "")}|{string.Join(",", r.Players.Select(p => $"{p.Faction}{(p.IsComputer ? p.Difficulty.ToString() : "")}{p.Team}"))}");

    private static List<(string Match, DateTime Won)> Read(string path)
    {
        var list = new List<(string, DateTime)>();
        if (!File.Exists(path)) return list;
        try
        {
            foreach (var line in File.ReadAllLines(path))
                if (line.Split('\t') is [var match, var at] && long.TryParse(at, NumberStyles.None, CultureInfo.InvariantCulture, out long ticks) && ticks <= DateTime.MaxValue.Ticks)
                    list.Add((match, new DateTime(ticks, DateTimeKind.Utc)));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
        }
        return list;
    }
}
