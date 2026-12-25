using System;
using System.Collections.Generic;
using Godot;
using Hallonkriget.Sim;

namespace Hallonkriget.Game.View;

/// <summary>
/// Vädrets ögonblick: åskan i det hårdaste regnet och regnbågen när det drar bort. Som allt annat väder följer de av matchens
/// frö och klockan, så en repris har samma blixt på samma ställe, och ingenting behöver sparas.
///
/// En blixt är ett enda mjukt sken över landskapet: det tilltar på en tiondel, klingar av på en knapp sekund och ger marken
/// skuggor från det håll det slog ner. Aldrig två tätt på varandra, hur fort matchen än går, och aldrig vitt. Mullret kommer
/// efter en stund som beror på hur långt bort det var (GameAudio.Thunder).
/// </summary>
public static class Storm
{
    /// <summary>En blixt: när den kommer, i timmar in på dagen, hur långt bort i kilometer, och från vilken sida, -1 till 1.</summary>
    public readonly record struct Bolt(float At, float Far, float Side);

    /// <summary>Så hårt måste dagens skur vara för att det ska åska: ungefär var tredje skur.</summary>
    private const float Hard = 0.88f;

    /// <summary>Timmar: en åskskur börjar mullra så här långt in i regnet, och mellan två blixtar går det minst och mest så här lång tid.</summary>
    private const float Begins = 0.35f, Shortest = 0.36f, Longest = 0.80f;

    /// <summary>Kilometer: rakt över gården, och så långt bort att det knappt syns.</summary>
    private const float Nearest = 0.6f, Farthest = 5;

    /// <summary>Regnbågen: timmar efter regnets slut, hur länge den syns, och hur lång tid den tar på sig att komma och gå.</summary>
    private const float BowFrom = -0.18f, BowStays = 1.25f, BowComes = 0.26f, BowGoes = 0.45f;

    /// <summary>Så ofta blir det en regnbåge när solen står rätt, i skurar av hundra.</summary>
    private const int Bows = 70;

    /// <summary>
    /// Sekunder på klockan på väggen: så länge klingar skenet av, och så länge är det minst till nästa. Mellanrummet räknas i riktig tid och
    /// inte i matchens, så att det inte blinkar när någon ser en repris åtta gånger så fort.
    /// </summary>
    private const double Rises = 0.11, Fades = 0.95, Apart = 5;

    // ---- Dagens åska och regnbåge ----

    private static ulong _seed;
    private static int _day = int.MinValue, _start;
    private static Bolt[] _bolts = Array.Empty<Bolt>();

    /// <summary>Dagens blixtar, i ordning. Tomt de flesta dagar.</summary>
    public static IReadOnlyList<Bolt> Of(ulong seed, int day, int start)
    {
        if ((seed, day, start) == (_seed, _day, _start)) return _bolts;
        (_seed, _day, _start) = (seed, day, start);
        return _bolts = Weather.Shower(seed, day, start) is { } shower && shower.Strength >= Hard ? Bolts(shower.From, shower.To, new Dice(seed, day, 7)) : Array.Empty<Bolt>();
    }

    /// <summary>Glömmer dagen, när den som granskar har bestämt en annan skur (Weather.Fixed).</summary>
    public static void Forget() => _day = int.MinValue;

    private static Bolt[] Bolts(float from, float to, Dice dice)
    {
        var bolts = new List<Bolt>();
        // Ovädret drar in från ett håll, är närmast en bit förbi mitten och går bort åt det andra.
        float side = dice.Next() < 0.5f ? -1 : 1, closest = Mathf.Lerp(from, to, dice.Range(0.45f, 0.65f)), span = (to - from) / 2;
        for (float at = from + Begins + dice.Range(0, 0.15f); at < to + 0.1f; at += dice.Range(Shortest, Longest))
        {
            float off = (at - closest) / span;
            bolts.Add(new Bolt(at, Mathf.Clamp(Nearest + Mathf.Abs(off) * 3.6f + dice.Range(0, 0.8f), Nearest, Farthest), Mathf.Clamp(-side * (0.35f - off) + dice.Range(-0.35f, 0.35f), -1, 1)));
        }
        return bolts.ToArray();
    }

    /// <summary>
    /// Regnbågen just nu, 0 till 1, och vilken sida solen står på: -1 är väster. Den syns bara när solen är lägre än den högsta
    /// regnbågen, alltså på morgonen och från halv fem på eftermiddagen, och inte varje gång.
    /// </summary>
    public static (float Strength, float Sun) Bow(ulong seed, double hours, int start)
    {
        int day = (int)Math.Floor(hours / 24);
        if (Weather.Shower(seed, day, start) is not var (_, to, _) || !new Dice(seed, day, 11).Chance(Bows) && Weather.Fixed is null) return default;
        float t = (float)(hours - day * 24.0) - to - BowFrom;
        if (t <= 0 || t >= BowStays) return default;
        var sun = Daylight.SunAt(to + 0.3f);
        // Tangenten för solens höjd: över 0,9 (42 grader) ligger bågen under horisonten, och under 0,1 är det skymning.
        float high = sun.Z / new Vector2(sun.X, sun.Y).Length();
        if (high > 0.9f || to + 0.3f is < 4.2f or > 20.6f) return default;
        return (Mathf.SmoothStep(0, BowComes, t) * (1 - Mathf.SmoothStep(BowStays - BowGoes, BowStays, t)), Mathf.Sign(sun.X));
    }

    /// <summary>Slump ur fröet och dagen, en egen följd för varje salt.</summary>
    private struct Dice
    {
        private ulong _state;

        public Dice(ulong seed, int day, int salt) => _state = seed ^ (ulong)(day * 64 + salt) * 0x9E3779B97F4A7C15;

        public float Next()
        {
            _state += 0x9E3779B97F4A7C15;
            ulong x = _state;
            x = (x ^ x >> 30) * 0xBF58476D1CE4E5B9;
            x = (x ^ x >> 27) * 0x94D049BB133111EB;
            return ((x ^ x >> 31) >> 40) / (float)(1 << 24);
        }

        public float Range(float a, float b) => Mathf.Lerp(a, b, Next());
        public bool Chance(int percent) => Next() * 100 < percent;
    }

    // ---- Blixten som syns ----

    private static double _seen = double.NaN, _age = 1e6;
    private static Bolt _bolt;

    /// <summary>Hur starkt blixten lyser just nu, 0 till 1.</summary>
    public static float Light { get; private set; }

    /// <summary>Den som granskar håller kvar blixten (--blixt=0.8).</summary>
    public static float? FixedLight { get; set; }

    /// <summary>Riktningen mot blixten, som Sun.Direction: från sidan och snett bakifrån, så att skuggorna faller mot betraktaren.</summary>
    public static Vector3 From => new Vector3(_bolt.Side * 0.85f + (_bolt.Side < 0 ? -0.15f : 0.15f), -0.45f, 0.62f).Normalized();

    /// <summary>Hur mycket mörkare åskmolnen gör det, 0 till 1.</summary>
    public static float Gloom { get; private set; }

    /// <summary>hours är matchens tid i timmar, som i Weather.At. Anropas i varje bildruta, också när matchen är pausad: skenet stannar aldrig.</summary>
    public static void Follow(ulong seed, double hours, int start, double delta)
    {
        int day = (int)Math.Floor(hours / 24);
        var bolts = Of(seed, day, start);
        float now = (float)(hours - day * 24.0), before = (float)(_seen - day * 24.0);
        _age += delta;
        // Ett hopp i tiden (en laddad match, en spolad repris) är inget oväder.
        if (now > before && now - before < 0.25f)
            foreach (var bolt in bolts)
                if (bolt.At > before && bolt.At <= now && _age > Apart)
                {
                    (_bolt, _age) = (bolt, 0);
                    Audio.GameAudio.Instance?.Thunder(bolt.Far / Farthest, bolt.Side);
                }
        _seen = hours;
        Gloom = 0;
        if (bolts.Count > 0 && Weather.Shower(seed, day, start) is var (from, to, _)) Gloom = Mathf.SmoothStep(from - 0.5f, from + 0.3f, now) * (1 - Mathf.SmoothStep(to - 0.5f, to + 0.2f, now));
        if (FixedLight is { } level) (Light, Gloom) = (level, 1);
        else Light = _age >= Rises + 4 * Fades ? 0 : Shape(_age) * Mathf.Lerp(1, 0.30f, _bolt.Far / Farthest);
    }

    /// <summary>Upp på en tiondel och sedan sakta ner, i ett enda svep.</summary>
    private static float Shape(double age) =>
        (float)(age < Rises ? Mathf.SmoothStep(0, 1, age / Rises) : Math.Exp(-(age - Rises) / Fades * 2.6) * (1 - Mathf.SmoothStep(3 * Fades, 4 * Fades, age - Rises)));

    /// <summary>Ingen match, eller dagsljus jämt: inget oväder.</summary>
    public static void Rest() => (Light, Gloom, _seen, _age) = (0, 0, double.NaN, 1e6);
}
