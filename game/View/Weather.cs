using System;
using Godot;
using Hallonkriget.Sim;

namespace Hallonkriget.Game.View;

/// <summary>
/// Vädret över gården. Det är sommar och oftast vackert: några moln som driver förbi, och ungefär varannan dag en skur
/// på en minut. Bara utseende: simuleringen vet inget om det, och ingen kan förlora på att det regnar.
///
/// Allt följer av matchens frö och klockan, så alla som spelar samma match har samma väder, och en laddad match
/// fortsätter i samma regn utan att något om det behöver sparas.
/// </summary>
public static class Weather
{
    /// <summary>
    /// Hur det är just nu: hur mycket moln (0–1), hur det regnar (0–1), hur blöt marken är (0–1) och hur nära regnet är (0–1).
    /// Near stiger innan de första dropparna och är 1 så länge det regnar. Den syns inte: det är den fåglarna känner av. Far är regnet
    /// över skogen, som hörs strax innan det når gården och en stund efter att det har dragit vidare.
    /// </summary>
    public readonly record struct Sky(float Clouds, float Rain, float Wet, float Near = 0, float Far = 0);

    /// <summary>Så ofta kommer en skur, i dagar av hundra.</summary>
    private const int RainyDays = 55;

    /// <summary>
    /// Timmar: molnen drar ihop sig innan, regnet tilltar och avtar, och marken torkar efteråt. Det tystnar under timmen innan och
    /// är tyst den sista biten.
    /// </summary>
    private const float Gathers = 1.1f, Swells = 0.35f, Clears = 0.9f, Dries = 4.4f, Hushes = 1.0f, Hushed = 0.35f, Comes = 0.45f, Leaves = 1.1f;

    /// <summary>Klart väder, med några vita moln.</summary>
    public static readonly Sky Fair = new(0.32f, 0, 0);

    /// <summary>Vädret så många timmar efter måndag klockan noll den första veckan. start är timmen då matchen började, räknad likadant.</summary>
    public static Sky At(ulong seed, double hours, int start)
    {
        int day = (int)Math.Floor(hours / 24);
        var sky = Fair with { Clouds = Mathf.Lerp(Cover(seed, day), Cover(seed, day + 1), (float)(hours / 24 - day)) };
        // Gårdagens skur kan ha torkat färdigt först efter midnatt.
        for (int d = Math.Max(start / 24, day - 1); d <= day; d++)
        {
            if (Shower(seed, d, start) is not var (from, to, strength)) continue;
            float t = (float)(hours - d * 24.0);
            float clouds = Mathf.SmoothStep(from - Gathers, from, t) * (1 - Mathf.SmoothStep(to, to + Clears, t));
            float rain = strength * Mathf.SmoothStep(from, from + Swells, t) * (1 - Mathf.SmoothStep(to - Swells, to, t));
            float wet = Mathf.SmoothStep(from, from + 3 * Swells, t) * (1 - Mathf.SmoothStep(to, to + Dries, t));
            float near = Mathf.SmoothStep(from - Hushes, from - Hushed, t) * (1 - Mathf.SmoothStep(to - Swells, to + Clears, t));
            float far = Mathf.SmoothStep(from - Comes, from, t) * (1 - Mathf.SmoothStep(to, to + Leaves, t));
            sky = new Sky(Mathf.Max(sky.Clouds, clouds), Mathf.Max(sky.Rain, rain), Mathf.Max(sky.Wet, wet), Mathf.Max(sky.Near, near), Mathf.Max(sky.Far, far));
        }
        return sky;
    }

    /// <summary>Den som granskar bestämmer skuren (--skur=16,2,1): när den börjar varje dag, hur många timmar den varar och hur mycket det regnar.</summary>
    public static (float From, float Length, float Strength)? Fixed { get; set; }

    /// <summary>Dagens skur: när den börjar och slutar, i timmar, och hur mycket det regnar. Null för en dag utan regn.</summary>
    public static (float From, float To, float Strength)? Shower(ulong seed, int day, int start)
    {
        if (Fixed is { } shower) return (shower.From, shower.From + shower.Length, shower.Strength);
        ulong r = Mix(seed ^ (ulong)(day + 1) * 0x9E3779B97F4A7C15);
        if (r % 100 >= RainyDays) return null;
        // Aldrig de första sex timmarna: den som börjar en match eller ett uppdrag ska få se gården i sol först.
        bool first = day == start / 24;
        float from = (first ? start % 24 + 6 : 9) + (r >> 8) % 1000 / 1000f * (first ? 7 : 10), length = 1.8f + (r >> 24) % 1000 / 1000f * 1.3f;
        return (from, from + length, 0.65f + (r >> 40) % 1000 / 1000f * 0.35f);
    }

    /// <summary>Hur mycket moln det är en vanlig stund den dagen.</summary>
    private static float Cover(ulong seed, int day) => 0.18f + 0.30f * (Mix(seed * 31 + (ulong)(day + 1000)) % 1000) / 1000f;

    private static ulong Mix(ulong x)
    {
        x = (x ^ x >> 30) * 0xBF58476D1CE4E5B9;
        x = (x ^ x >> 27) * 0x94D049BB133111EB;
        return x ^ x >> 31;
    }

    /// <summary>Timmar sedan måndag klockan noll den första veckan. part är hur långt in i ticket bilden är.</summary>
    public static double HoursOf(int clock, float part) => (clock + (double)part) * 7 * 24 / GameClock.WeekTicks;
}
