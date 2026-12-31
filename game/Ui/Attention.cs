using System;
using System.Collections.Generic;
using Hallonkriget.Sim.Advice;

namespace Hallonkriget.Game.Ui;

/// <summary>Hur bråttom det är med något som spelaren får veta. Det högre går alltid före det lägre.</summary>
public enum Weight
{
    /// <summary>Stämning: katten, hunden, potatisen och det Sixten har sett från taket. Bara när det är lugnt.</summary>
    SmallTalk,

    /// <summary>Något spelaren har nytta av men som kan vänta. En rad åt gången, och aldrig medan ett larm syns.</summary>
    News,

    /// <summary>Något går förlorat nu om ingen gör något. Syns i sin egen ram (AlarmBar) tills det är över eller spelaren har varit där.</summary>
    Alarm,
}

/// <summary>Den som talar. En egen rad får alltid ta platsen från den förra av samma röst.</summary>
public enum Voice { Narrator, Advisor }

/// <summary>
/// Ordningen för allt spelaren får veta under en match: vilket slag varje rad är, vem som får tala när, och hur länge det ska ha varit
/// lugnt innan någon pratar strunt. Den enda regeln, på ett ställe: berättaren (Narrator), rådgivaren (AdvisorCorner) och larmen
/// (AlarmBar) frågar här och bestämmer ingenting själva. Det som inte får plats står i loggen.
///
/// En ny rad i data/berattaren.json är ett besked om den inte står i listorna nedan. Utan Godot, så att den provas av sim.tests (Advice).
/// </summary>
public sealed class Attention
{
    /// <summary>Så länge efter ett larm eller en strid är det tyst om det som bara är trevligt, i sekunder.</summary>
    public const double Calm = 30;

    /// <summary>Högst en sådan rad på så många sekunder, vem som än säger den.</summary>
    public const double Between = 90;

    /// <summary>Så länge får ett besked vänta på sin tur. Sedan är det gammalt och står bara i loggen.</summary>
    public const double Stale = 40;

    /// <summary>Samma sak sägs högst en gång på så många sekunder. De andra står i loggen.</summary>
    public const double Again = 60;

    // ---- Vilket slag varje rad är ----

    /// <summary>Berättarens rader om det som AlarmBar visar. De står i loggen, och sägs bara där det inte finns några larm: i en repris.</summary>
    private static readonly HashSet<string> AlarmLines = new()
    {
        "hus_hotat", "djur_vid_huset", "anfall_pa_vag", "anfall_pa_vag_falt", "anfall_pa_vag_djur", "anfall_mot_hus", "snaret_tid_grannen",
    };

    /// <summary>Det som är roligt att se men inte ändrar vad någon behöver göra. Sylten avgör snåret, så de raderna är besked.</summary>
    private static readonly HashSet<string> SmallLines = new()
    {
        "katt_hem", "katt_hittat", "katt_tom", "katt_bord", "vart_bord", "stulet", "hund_skramde", "hund_verkade", "bortjagad", "bortjagad_andra",
        "potatis", "ho", "gast", "gast_hos_oss",
    };

    public static Weight Of(string line) => AlarmLines.Contains(line) ? Weight.Alarm : SmallLines.Contains(line) ? Weight.SmallTalk : Weight.News;

    /// <summary>Rådgivarens varningar. De om striden handlar om samma sak som ett larm, utom de om logen och om grannens sylt.</summary>
    public static Weight Of(WarningKind kind) => kind is WarningKind.HouseFalls or WarningKind.ThicketFalls or WarningKind.ArmyComes or WarningKind.ArmyTakes or WarningKind.ArmyToThicket
        ? Weight.Alarm : Weight.News;
}
