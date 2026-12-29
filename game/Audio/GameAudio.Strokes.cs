using System;
using System.Collections.Generic;
using Godot;

namespace Hallonkriget.Game.Audio;

/// <summary>
/// Arbetet hörs i takt med figuren: yxan i samma bildruta som den tar i stammen, spaden när bladet går i jorden. Dockan säger till en
/// gång per varv (Klippdocka.Beat), och här avgörs vems slag som hörs. Nära hörs varje slag av de två som syns bäst. Längre ut
/// turas de om: några slag från en, en paus, och sedan någon annan, så att tio yxor inte låter som tio.
/// </summary>
public partial class GameAudio
{
    /// <summary>Ljudet till en rörelse, bildrutan där det ska börja, hur många slag som hörs i följd och hur lång pausen är sedan, på håll.</summary>
    private readonly record struct Stroke(string Sound, int Frame, int Least, int Most, double RestMin, double RestMax)
    {
        /// <summary>Hur ljust det låter mot inspelningen: slaktarens yxa är lättare än vedhuggarens.</summary>
        public float Pitch { get; init; } = 1;
    }

    /// <summary>
    /// Bildrutorna är räknade ur art/people/rorelser.py och arbete.py. Ett ljud som tar i samma ögonblick som det börjar ligger på slaget. Lien, spaden,
    /// krattan och stenen har en rörelse i ljudet, och börjar så mycket före att den stämmer.
    /// </summary>
    private static readonly Dictionary<string, Stroke> Strokes = new()
    {
        ["falla"] = new("yxa", 10, 2, 3, 1.5, 3.5), ["hugga"] = new("yxa", 9, 2, 3, 1.5, 3.5),
        ["hamra"] = new("hammarslag", 6, 2, 5, 1.2, 3), ["saga"] = new("sagdrag", 0, 3, 5, 1.5, 4), ["kapa"] = new("sagdrag", 0, 3, 5, 1.5, 4),
        ["grava"] = new("spade", 3, 1, 3, 1.5, 3), ["kratta"] = new("kratta", 6, 2, 4, 2, 5), ["bryta"] = new("hacka", 31, 1, 2, 2, 4),
        ["meja"] = new("lie", 3, 2, 4, 1.5, 3), ["skorda"] = new("lie", 3, 2, 4, 1.5, 3), ["plocka"] = new("sten", 5, 1, 2, 2, 5),
        // Något av järn slår i magneten
        ["magnet"] = new("cykelstod", 22, 1, 1, 2, 4) { Pitch = 1.25f },
        ["fika"] = new("koppar", 21, 1, 1, 2, 6),
        // Arbetet vid husens redskap (WorkPlaces). Hyveln, stocken, bälgen och hinken hörs medan de går åt det håll där något händer.
        ["klyva"] = new("yxa", 25, 2, 3, 1.5, 3.5), ["hacka"] = new("yxa", 6, 2, 4, 1.5, 3.5) { Pitch = 1.3f },
        ["hyvla"] = new("hyvel", 1, 2, 4, 2, 4), ["skjuta"] = new("klinga", 6, 2, 3, 2, 4), ["pumpa"] = new("balg", 1, 2, 3, 2, 5),
        ["veva_rost"] = new("slip", 1, 2, 4, 2, 5), ["klippa"] = new("klipp", 1, 1, 2, 2, 5), ["mjolka"] = new("mjolk", 2, 4, 8, 2, 5),
        ["hissa"] = new("plask", 22, 1, 2, 3, 6),
        // Brödspaden och paddeln hörs hela varvet: in och ut, fram och tillbaka
        ["gradda"] = new("grissla", 8, 1, 2, 3, 6), ["rora_tungt"] = new("paddel", 18, 2, 3, 2, 5), ["rora"] = new("slev", 5, 2, 4, 2, 5),
        ["skruva"] = new("skruva", 1, 1, 3, 2, 5), ["skaka"] = new("skinn", 3, 1, 1, 2, 5),
        ["trampa"] = new("trampa", 0, 3, 5, 2, 5), ["elda"] = new("eldraka", 7, 1, 2, 3, 6),
        // Algot och Holger vid en plats: två tag i linan på ett varv
        ["hissa_vimpel"] = new("lina", 2, 2, 4, 1, 2),
    };

    /// <summary>Samma rörelse låter olika vid olika hus: smedens hammare är på städet, och rosteriet låter av sig självt.</summary>
    private static readonly Dictionary<(string House, string Motion), string?> ByHouse = new()
    {
        [("smedjan", "hamra")] = "stad", [("rosteriet", "veva_rost")] = null,
    };

    /// <summary>Ljudet till det någon syns göra vid huset, eller null när det är tyst.</summary>
    public static string? StrokeAt(string house, string motion) => ByHouse.TryGetValue((house, motion), out var own) ? own : StrokeOf(motion);

    /// <summary>Den som låter just nu: hur många slag som är kvar, och när vi ger upp för att hen har slutat.</summary>
    private sealed class Run
    {
        public int Person, Left;
        public string Sound = "", Motion = "";
        public double Until, RestMin, RestMax;
    }

    /// <summary>Från den zoomen är man så nära att varje slag ska höras.</summary>
    private const float Near = 0.8f;

    /// <summary>De här är lika långa som rörelsen och går precis så fort som den som arbetar.</summary>
    private static readonly HashSet<string> InStep = new() { "sagdrag", "hyvel", "klipp", "klinga", "grissla", "paddel", "trampa", "eldraka", "lina" };

    /// <summary>Det längsta varvet är bagarens, knappt fem sekunder. Hörs inget på så här länge har hen slutat.</summary>
    private const double Forgotten = 6;

    /// <summary>I dubbel fart slår de tätare än så här, och då hörs vartannat.</summary>
    private const double StrokeGap = 0.3;

    private readonly List<Run> _runs = new();
    private double _lastStroke;

    /// <summary>Bildrutan i rörelsen där den hörs, eller -1 för en tyst.</summary>
    public static int BeatOf(string motion) => Strokes.TryGetValue(motion, out var s) ? s.Frame : -1;

    /// <summary>Ljudet till det som syns, eller null.</summary>
    public static string? StrokeOf(string? motion) => motion is not null && Strokes.TryGetValue(motion, out var s) ? s.Sound : null;

    /// <summary>Någons arbete nådde bildrutan där det hörs. tempo är hur mycket fortare än vanligt just den figuren rör sig.</summary>
    public static void Beat(int person, string motion, Vector2 at, float tempo) => Instance?.OnBeat(person, motion, at, tempo);

    /// <summary>Kan en till av det slaget få höras, och är det i så fall inte någon som redan gör det?</summary>
    private bool MayRun(SoundSource source)
    {
        int same = 0;
        foreach (var r in _runs)
        {
            if (r.Person == source.Person) return false;
            if (r.Sound == source.Name) same++;
        }
        return same < (Visible().Zoom >= Near ? 2 : 1);
    }

    private void StartRun(SoundSource source)
    {
        var s = Strokes[source.Motion!];
        _runs.Add(new Run
        {
            Person = source.Person, Sound = source.Name, Motion = source.Motion!, Left = _random.Next(s.Least, s.Most + 1), Until = _clock + Forgotten,
            RestMin = s.RestMin, RestMax = s.RestMax,
        });
    }

    private void OnBeat(int person, string motion, Vector2 at, float tempo)
    {
        int i = _runs.FindIndex(r => r.Person == person);
        if (i < 0) return;
        var run = _runs[i];
        if (run.Motion != motion)
        {
            // Hen har lagt ifrån sig spaden och tagit hammaren.
            EndRun(i);
            return;
        }
        run.Until = _clock + Forgotten;
        float gain = GainAt(at);
        if (gain > Inaudible)
        {
            if (_clock - _lastStroke < StrokeGap && _listener is { Match.Speed: > 1 }) return;
            if (PlayAt(new SoundSource(run.Sound, at, SoundKind.Work), gain, InStep.Contains(run.Sound) ? tempo : Strokes[run.Motion].Pitch)) _lastStroke = _clock;
        }
        else run.Left = 1;
        if (--run.Left <= 0) EndRun(i);
    }

    private void EndRun(int i)
    {
        var run = _runs[i];
        _runs.RemoveAt(i);
        // Nära tar de inga pauser: ett slag som syns men inte hörs är ett fel.
        double rest = Visible().Zoom >= Near ? 0 : run.RestMin + _random.NextDouble() * (run.RestMax - run.RestMin);
        _next[run.Sound] = _clock + rest * Calm;
    }

    private void ForgetRuns()
    {
        for (int i = _runs.Count - 1; i >= 0; i--)
            if (_runs[i].Until < _clock) EndRun(i);
    }

    /// <summary>Ju fler slags ljud som finns i bilden, desto glesare kommer vart och ett.</summary>
    private double Calm => 1 + 0.18 * Math.Max(0, _audible.Count - 2);
}
