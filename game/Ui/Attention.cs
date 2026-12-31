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

    /// <summary>
    /// Berättaren säger vad som hände. Rådgivaren säger vad man kan göra åt det först så många sekunder senare, och bara om ingen order har
    /// getts under tiden. Annars sade de samma sak två gånger med några sekunders mellanrum.
    /// </summary>
    public const double Patience = 15;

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

    /// <summary>Det som kriget handlar om. Under ett anfall ligger ett larm framme i minuter, och de här raderna väntar tills det är över.</summary>
    private static readonly HashSet<string> LastingLines = new() { "slag_slut", "forlorat_forrad", "tagit_forrad", "forlorat_hus" };

    /// <summary>Väntar raden på sin tur hur länge som helst? Annars är den gammal efter en stund (Stale).</summary>
    public static bool Keeps(string line) => LastingLines.Contains(line);

    /// <summary>
    /// Ljudet när ett larm kommer upp. Vällingklockan hör till dörren och ringer i samma stund som någon börjar ta huset (MatchListener). Den
    /// hörs högst var trettionde sekund, så ringde den för annat också vore den tyst just då. Strax efter klockan hörs inte varningen.
    /// </summary>
    public const string AlarmSound = "varning";

    public static Weight Of(string line) => AlarmLines.Contains(line) ? Weight.Alarm : SmallLines.Contains(line) ? Weight.SmallTalk : Weight.News;

    /// <summary>Rådgivarens varningar. De om striden handlar om samma sak som ett larm, utom de om logen och om grannens sylt.</summary>
    public static Weight Of(WarningKind kind) => kind is WarningKind.HouseFalls or WarningKind.ThicketFalls or WarningKind.ArmyComes or WarningKind.ArmyTakes or WarningKind.ArmyToThicket
        ? Weight.Alarm : Weight.News;

    /// <summary>
    /// Handlar varningen om striden? De andra, som utrustningen i logen, väntar medan någon av våra slåss: då är det striden som ska synas.
    /// </summary>
    public static bool IsAboutFight(WarningKind kind) => Of(kind) == Weight.Alarm || kind == WarningKind.ThicketJam;

    // ---- Vad raderna handlar om ----

    /// <summary>Snåret och striden: där har rådgivaren något att säga om vad man gör.</summary>
    public const string Thicket = "snaret", Battle = "slaget";

    /// <summary>Det rådgivaren har sagt om snåret sist: att de står där. Rådet och hur striden gick säger det var för sig.</summary>
    public const string TheirThicket = "snaret_de";

    /// <summary>Det som rådgivaren också berättar om första gången det händer (FirstTimes), och vad det heter där.</summary>
    private static readonly Dictionary<string, string> Firsts = new()
    {
        ["hund_skramde"] = "tappat", ["hund_verkade"] = "tappat", ["stulet"] = "stulet", ["ho"] = "ho", ["vart_bord"] = "bordet", ["gast"] = "gast", ["bortjagad"] = "bortjagad", ["kyrktid"] = "kyrktid",
    };

    /// <summary>Händelsen bakom en av berättarens rader, eller null när ingen annan talar om den.</summary>
    public static string? TopicOf(string line) => line == "slag_slut" ? Battle : line.StartsWith("snaret_", StringComparison.Ordinal) ? Thicket : Firsts.GetValueOrDefault(line);

    private readonly Dictionary<(string, Voice), double> _topics = new();

    /// <summary>Raden syns nu, och det här var vad den handlade om.</summary>
    public void Tells(Voice voice, string? topic)
    {
        if (topic is not null) _topics[(topic, voice)] = _clock;
    }

    /// <summary>Så många sekunder sedan rösten berättade om det.</summary>
    public double Since(Voice voice, string topic) => _topics.TryGetValue((topic, voice), out double at) ? _clock - at : double.PositiveInfinity;

    // ---- Vem som får tala nu ----

    private readonly double[] _until = new double[2];
    private readonly Dictionary<string, (double At, int Size)> _told = new();
    private double _clock, _trouble = double.NegativeInfinity, _small = double.NegativeInfinity, _alarm = double.NegativeInfinity;

    /// <summary>Syns ett larm just nu?</summary>
    public bool AlarmShown { get; private set; }

    /// <summary>
    /// En bildruta. alarm: ett larm syns. trouble: någon slåss, eller ett läge som är värt ett larm pågår, också sedan spelaren har varit
    /// där. I paus (running är falskt) hinner man läsa, men det blir inte lugnare av det.
    /// </summary>
    public void Update(double seconds, bool alarm, bool trouble, bool running = true)
    {
        _clock += seconds;
        AlarmShown = alarm;
        if (!running) (_trouble, _small, _alarm) = (_trouble + seconds, _small + seconds, _alarm + seconds);
        if (alarm || trouble) _trouble = _clock;
        if (alarm) _alarm = _clock;
    }

    /// <summary>
    /// Ska rådgivarens varning höras, eller bara synas? Larmet har samma ljud, och det ska betyda titta på den röda raden. Därför är han tyst
    /// när han förklarar ett larm som redan har ljudit, och när en röd rad nyss har synts och han talar om något annat, som logen.
    /// </summary>
    public bool IsHeard(WarningKind kind) => _clock - _alarm > (Of(kind) == Weight.Alarm ? Patience + Stale : Calm);

    /// <summary>Får rösten säga något av det slaget nu? Ett larm får det alltid. En rad av den andra rösten får först läsas färdigt.</summary>
    public bool May(Voice voice, Weight weight)
    {
        if (weight == Weight.Alarm) return true;
        if (AlarmShown || _until[1 - (int)voice] > _clock) return false;
        return weight == Weight.News || _clock - _trouble >= Calm && _clock - _small >= Between;
    }

    /// <summary>Rösten säger något som tar så många sekunder att läsa.</summary>
    public void Speaks(Voice voice, Weight weight, double seconds)
    {
        _until[(int)voice] = _clock + seconds;
        if (weight == Weight.SmallTalk) _small = _clock;
    }

    /// <summary>Är raden som rösten sade sist fortfarande ny?</summary>
    public bool IsSpeaking(Voice voice) => _until[(int)voice] > _clock;

    /// <summary>Raden är bortklickad, eller undanskjuten av ett larm.</summary>
    public void Stops(Voice voice) => _until[(int)voice] = _clock;

    /// <summary>
    /// Är det här något nytt, eller samma sak som nyss? size är hur stort det var: är det mer än dubbelt så stort som det som nyss
    /// berättades är det värt en ny rad.
    /// Svaret ja räknas som att det blir sagt.
    /// </summary>
    public bool IsNew(string topic, int size = 0, double after = Again)
    {
        if (_told.TryGetValue(topic, out var last) && _clock - last.At < after && size < 2 * last.Size + 2) return false;
        _told[topic] = (_clock, size);
        return true;
    }
}
