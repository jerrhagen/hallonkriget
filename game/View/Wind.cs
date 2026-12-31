using System;
using System.Collections.Generic;
using System.Globalization;
using Godot;
using Hallonkriget.Game.Net;

namespace Hallonkriget.Game.View;

/// <summary>
/// Vinden över gården: en enda, och allt som rör sig frågar den. Den har ett håll och en styrka som ändras långsamt med matchens
/// frö och klocka, som vädret (Weather), så alla i samma match har samma vind och inget behöver sparas. Det blåser mest på
/// eftermiddagen, kvällarna är stilla, och under timmen före en skur tar den i. Bara utseende; simuleringen vet inget om den.
///
/// Styrkan är inte lika överallt: byar driver över kartan med vinden (Gust). De är topparna i ett mönster av fyra vågor som skuggarna
/// räknar likadant i Shaders/vind.gdshaderinc, och ovanpå dem går en kortare krusning genom säd och gräs. Ändras den ena filen ska
/// den andra ändras likadant. Däremellan blåser det jämnt: hur byigt det är går upp och ner (Gusting), så att en by är något som
/// händer och inte något som pågår. I C# frågar man At (hur mycket) och Push (hur mycket och åt vilket håll i bild), i en skuggare
/// vind(), bolja() för byn för sig, gung() för det som svajar, stra() för det som böjer sig i vågor och trad() för träden.
/// </summary>
public static class Wind
{
    // ---- Hur det blåser just nu ----

    /// <summary>Speltiden vinden har blåst, för det som fladdrar. Står still när spelet är pausat.</summary>
    public static float Time { get; private set; }

    /// <summary>Hur mycket det blåser: nära 0 en stilla kväll, omkring 0,6 på eftermiddagen och 1 strax före regnet.</summary>
    public static float Strength { get; private set; } = MenuStrength;

    /// <summary>Dit det blåser, på kartan.</summary>
    public static Vector2 Heading { get; private set; } = Vector2.Right.Rotated(Usual);

    /// <summary>Hur långt molnen har drivit, i rutor (LightMap).</summary>
    public static Vector2 Drifted { get; private set; }

    /// <summary>I menyn är det en förmiddag med lite vind från vänster.</summary>
    private const float MenuStrength = 0.5f, Usual = 0.34f;

    /// <summary>Så långt går vinden på en sekund när det är stilla, och så mycket längre i full vind, i punkter på kartan.</summary>
    private const float Slowest = 90, Faster = 330;

    /// <summary>Styrkan efter klockan en vanlig dag. Ljudet följer den (GameAudio.Dygnet).</summary>
    private static readonly (float Hour, float Strength)[] Day =
        { (0, 0.06f), (4.5f, 0.06f), (8, 0.36f), (11, 0.50f), (13.5f, 0.64f), (17, 0.62f), (19, 0.36f), (20.5f, 0.14f), (22, 0.07f), (24, 0.06f) };

    /// <summary>Den som granskar bestämmer styrkan och hållet i grader, 0 åt höger och 90 nedåt (--vind=0.8 eller --vind=0.8,180).</summary>
    private static float? _fixedStrength, _fixedHeading;

    /// <summary>--vindtid=66: vinden har redan blåst så många sekunder när det börjar, så att en film börjar strax före en by.</summary>
    private static float? _already;

    public static void Read(IReadOnlyDictionary<string, string> args)
    {
        if (args.TryGetValue("levande-trad", out var lively)) LivelyTrees = lively != "nej";
        if (args.TryGetValue("vindtid", out var since)) _already = float.Parse(since, CultureInfo.InvariantCulture);
        if (!args.TryGetValue("vind", out var wind)) return;
        var n = Array.ConvertAll(wind.Split(','), s => float.Parse(s, CultureInfo.InvariantCulture));
        _fixedStrength = n[0];
        if (n.Length > 1) _fixedHeading = Mathf.DegToRad(n[1]);
    }

    /// <summary>Läser matchens klocka och väder. Utan match blåser det som i menyn.</summary>
    public static void Follow(IMatch? match)
    {
        (float strength, float heading) = (MenuStrength, Usual);
        if (match is not null)
        {
            ulong seed = _seed = match.Replay.Seed;
            double hours = Daylight.Total;
            float hour = Daylight.Hour;
            if (Daylight.StaysDay)
            {
                // Alltid dag: vinden går från förmiddag till eftermiddag, som ljudet, men det blir aldrig en stilla natt.
                hours = Weather.HoursOf(match.State.Clock, 0);
                hour = Mathf.Clamp((float)(hours % 24), 8, 17);
            }
            strength = StrengthAt(seed, hours, hour, Daylight.Sky);
            heading = HeadingAt(seed, hours);
        }
        Strength = _fixedStrength ?? strength;
        Heading = Vector2.Right.Rotated(_fixedHeading ?? heading);
        if (_already is not { } blown || match is null) return;
        _already = null;
        Blow(blown);
    }

    private static float StrengthAt(ulong seed, double hours, float hour, Weather.Sky sky)
    {
        float usual = Day[^1].Strength;
        for (int i = 1; i < Day.Length; i++)
            if (hour <= Day[i].Hour)
            {
                usual = Mathf.Lerp(Day[i - 1].Strength, Day[i].Strength, (hour - Day[i - 1].Hour) / (Day[i].Hour - Day[i - 1].Hour));
                break;
            }
        // En dag blåser det mer än en annan, och den mojnar och tar i under dagen.
        usual *= Mathf.Lerp(0.72f, 1.25f, Drifting(seed, hours / 24 - 0.1, 71)) * Mathf.Lerp(0.82f, 1.18f, Drifting(seed, hours / 2.5, 72));
        // Den tar i när molnen drar ihop sig, i takt med att fåglarna tystnar, och lägger sig lite när regnet har kommit.
        return Mathf.Lerp(usual, Mathf.Max(usual, 1 - 0.22f * sky.Rain), sky.Near);
    }

    /// <summary>
    /// Oftast blåser det från vänster, var tredje dag från höger, och aldrig rakt mot eller från den som tittar. Den vänder på
    /// natten, när den är för svag för att det ska synas.
    /// </summary>
    private static float HeadingAt(ulong seed, double hours)
    {
        double days = (hours - 22) / 24;
        int night = (int)Math.Floor(days);
        float from = Side(night - 1), turned = Mathf.SmoothStep(0, 0.27f, (float)(days - night));
        return Mathf.LerpAngle(from, Side(night), turned) + 0.22f * (2 * Drifting(seed, hours / 3, 73) - 1);

        float Side(int day)
        {
            float slant = Mathf.Lerp(-0.25f, 0.55f, Roll(seed, day, 74));
            return Roll(seed, day, 75) < 0.66f ? slant : Mathf.Pi - slant;
        }
    }

    /// <summary>Ett tal mellan 0 och 1 som glider från ett slumpat värde till nästa. Efter around värden börjar det om.</summary>
    private static float Drifting(ulong seed, double t, int salt, int around = int.MaxValue)
    {
        int i = (int)Math.Floor(t);
        return Mathf.Lerp(Roll(seed, i % around, salt), Roll(seed, (i + 1) % around, salt), Mathf.SmoothStep(0, 1, (float)(t - i)));
    }

    private static float Roll(ulong seed, int i, int salt) => new TileRandom((int)(seed ^ seed >> 32) + i, i, salt).Next();

    // ---- Byarna ----

    /// <summary>
    /// Vågorna som byarna är gjorda av: så mycket vrider sig var och en per punkt på kartan, och så mycket väger den. De längsta är
    /// tjugo rutor och de kortaste sju. Samma tal står i vind.gdshaderinc.
    /// </summary>
    private static readonly (Vector2 Turn, float Weight)[] Waves =
        { (new(0.0021f, 0.0008f), 0.32f), (new(0.0015f, -0.0021f), 0.28f), (new(-0.0037f, 0.0024f), 0.22f), (new(0.0050f, 0.0036f), 0.18f) };

    /// <summary>Mitten som krusningen räknas från, så att den inte rusar i kartans hörn när vinden vrider, och hur långt det är mellan två vågor (genom 2π).</summary>
    private static readonly Vector2 Middle = new(6000, 4000);
    private const float Ripple = 40;

    /// <summary>Så många sekunder är det mellan två slumpade tal för hur byigt det är. Ska gå jämnt upp i timmen, där klockan börjar om.</summary>
    private const int Breath = 12;

    private static readonly float[] Phases = new float[4];
    private static ulong _seed;

    /// <summary>
    /// Hur byigt det är just nu, som ett tal som läggs till vågorna: vid 0,1 är en femtedel av kartan i en by, vid -0,7 ingen. En vanlig
    /// eftermiddag kommer det en eller ett par i minuten, före regnet nästan jämt, och en stilla kväll inga alls.
    /// </summary>
    private static float Gusting()
    {
        float calm = 0.75f * (1 - Strength);
        return Mathf.Lerp(-0.75f, 0.10f, Mathf.SmoothStep(calm, calm + 0.5f, Drifting(_seed, Time / Breath, 76, 3600 / Breath)));
    }

    /// <summary>Löven och grenarna rör sig var för sig (Settings.LivelyTrees). Annars gungar trädet bara i ett stycke, och det kostar inget.</summary>
    public static bool LivelyTrees { get; set; } = true;
    private static float _ripple, _sent = 1, _gusting = -0.4f;

    /// <summary>Byarna och krusningen driver vidare med vinden.</summary>
    private static void Blow(float seconds)
    {
        Time = (Time + seconds) % 3600;
        var step = Heading * ((Slowest + Faster * Strength) * seconds);
        for (int i = 0; i < Waves.Length; i++) Phases[i] = Mathf.PosMod(Phases[i] + step.Dot(Waves[i].Turn), Mathf.Tau);
        _ripple = Mathf.PosMod(_ripple + step.Length() / Ripple, Mathf.Tau);
        // Molnen går högt och jämnt, också när det är stilla nere på gården.
        Drifted = (Drifted + Heading * ((0.25f + 0.45f * Strength) * seconds)).PosMod(64 * 23);
    }

    public static void Advance(float seconds)
    {
        Blow(seconds);
        // Att byta ett globalt tal kostar en halv millisekund. Trettio gånger i sekunden räcker för det som gungar.
        if ((_sent += seconds) < 1 / 31f) return;
        _sent = 0;
        _gusting = Gusting();
        RenderingServer.GlobalShaderParameterSet("vind_tid", Time);
        RenderingServer.GlobalShaderParameterSet("vind_by", new Vector4(_gusting, LivelyTrees ? 1 : 0, 0, 0));
        RenderingServer.GlobalShaderParameterSet("vind_nu", new Vector4(Heading.X, Heading.Y, Strength, _ripple));
        RenderingServer.GlobalShaderParameterSet("vind_fas", new Vector4(Phases[0], Phases[1], Phases[2], Phases[3]));
    }

    /// <summary>Byn i en punkt på kartan: 0 i lä och 1 mitt i den. by() i skuggarna.</summary>
    private static float Gust(Vector2 p)
    {
        float sum = 0;
        for (int i = 0; i < Waves.Length; i++) sum += Waves[i].Weight * Mathf.Sin(p.Dot(Waves[i].Turn) - Phases[i]);
        return Mathf.SmoothStep(0.10f, 0.75f, sum + _gusting);
    }

    /// <summary>Vindens styrka i en punkt på kartan: nära 0 en stilla kväll, ungefär 1 mitt i en by före regnet. vind() i skuggarna.</summary>
    public static float At(Vector2 p) => Strength * (0.50f + 0.65f * Gust(p));

    /// <summary>Vinden så som den syns från sidan: At, över noll åt höger i bild och under noll åt vänster.</summary>
    public static float Push(Vector2 p) => At(p) * Heading.X;

    /// <summary>
    /// Åt vilket håll i bild det blåser, 1 åt höger och -1 åt vänster. Den går genom noll bara de nätter vinden vänder, så att en
    /// vimpel svänger runt sin stång i stället för att hoppa.
    /// </summary>
    public static float Side => Mathf.Clamp(Heading.X * 6, -1, 1);

    // ---- Materialen för det som växer ----

    private static readonly Dictionary<string, ShaderMaterial> Plants = new();

    /// <summary>
    /// Materialet för något som står på sin fot. Alla granar delar ett, så att de går att rita i ett svep. Det som inte rör
    /// sig, som stenar och stubbar, får ett eget, så att de lyses som träden.
    /// </summary>
    public static ShaderMaterial PlantMaterial(string sprite)
    {
        (float Bends, float Pace, float Leaves) h =
            sprite.Contains("_stubbe") ? default
            : IsTree(sprite) ? (0.15f, 1.35f, 1)
            : sprite.StartsWith("torrtall") ? (0.026f, 1.5f, 0)
            : sprite.StartsWith("plommon") || sprite.StartsWith("hallon") ? (0.12f, 1.6f, 1.3f)
            : sprite.StartsWith("aker_sad") ? (0.36f, 2.6f, 0)
            : sprite.StartsWith("aker_vaxande") ? (0.30f, 2.6f, 0)
            : sprite.StartsWith("aker_potatis") ? (0.09f, 2.6f, 0)
            : sprite.StartsWith("vass") ? (0.19f, 1.9f, 0)
            : sprite.StartsWith("hogt_gras") || sprite.StartsWith("hundkex") || sprite.StartsWith("lupin") ? (0.21f, 2.5f, 0)
            : default;
        // Den mogna säden är blankast. Det gröna glänser mindre, och det som har blad i stället för strån inte alls.
        float shine = sprite.StartsWith("aker_sad") && !sprite.StartsWith("aker_sadd") ? 0.36f : h.Bends >= 0.2f ? 0.18f : 0;
        string key = $"{h.Bends}|{h.Pace}|{h.Leaves}|{shine}";
        if (Plants.TryGetValue(key, out var known) && GodotObject.IsInstanceValid(known)) return known;
        var material = new ShaderMaterial { Shader = Pictures.Shader(h.Leaves > 0 ? "vaxt_lov" : sprite.StartsWith("vass") ? "vass" : "vaxt") };
        material.SetShaderParameter("bojer", h.Bends);
        material.SetShaderParameter("takt", h.Pace);
        if (h.Leaves > 0) material.SetShaderParameter("lov", h.Leaves);
        if (shine > 0) material.SetShaderParameter("glans", shine);
        return Plants[key] = material;
    }

    /// <summary>Allt som står i skogen och på backarna har granens material: då ritas en blandskog i samma svep som en granskog.</summary>
    private static bool IsTree(string sprite) =>
        sprite.StartsWith("gran_") || sprite.StartsWith("bjork_") || sprite.StartsWith("asp_") || sprite.StartsWith("ronn_") || sprite.StartsWith("tall_")
        || sprite.StartsWith("buske_") || sprite.StartsWith("en_") || sprite.StartsWith("ek_");

    /// <summary>De har styva grenar och gungar mindre än löven (trad.gdshaderinc).</summary>
    public static bool IsConifer(string sprite) => IsTree(sprite) && !sprite.Contains("_stubbe") && (sprite.StartsWith("gran_") || sprite.StartsWith("tall_") || sprite.StartsWith("en_"));

    /// <summary>Hur mycket trädet böjer sig, för skuggan (skuggbild): under noll för ett barrträd.</summary>
    public static float BendOf(Sprite2D plant)
    {
        if (plant.Material is not ShaderMaterial material || material.GetShaderParameter("bojer") is not { VariantType: Variant.Type.Float } bends) return 0;
        const float stiff = 0.62f; // STYV
        return plant is TintedSprite { Tone.A: > 1 } ? -stiff * bends.AsSingle() : bends.AsSingle();
    }

    /// <summary>Är det något som inte växer: en sten, en stubbe, en skrothög?</summary>
    public static bool IsStill(Material? material) => material is null || material == (_still ??= PlantMaterial("block"));

    private static ShaderMaterial? _still;

    /// <summary>Är det vass?</summary>
    public static bool IsReed(Material? material) => material is not null && material == (_reed ??= PlantMaterial("vass"));

    private static ShaderMaterial? _reed;

    /// <summary>Samma växt, men så att bara tuschen kan bli kvar (Undergrowth).</summary>
    public static ShaderMaterial Sketched(ShaderMaterial plant, bool conifer)
    {
        if (Sketches.TryGetValue((plant, conifer), out var known) && GodotObject.IsInstanceValid(known)) return known;
        var material = new ShaderMaterial { Shader = Pictures.Shader("vaxt_skiss") };
        foreach (string name in new[] { "bojer", "takt", "lov", "glans" })
            if (plant.GetShaderParameter(name) is { VariantType: not Variant.Type.Nil } value) material.SetShaderParameter(name, value);
        if (conifer) material.SetShaderParameter("barrtrad", 1);
        return Sketches[(plant, conifer)] = material;
    }

    private static readonly Dictionary<(ShaderMaterial, bool), ShaderMaterial> Sketches = new();

    /// <summary>Hur mycket överkanten på det som ligger i markens bitar rör sig, 0 till 1.</summary>
    public static float GroundBend(string sprite) =>
        sprite.StartsWith("hogt_gras") || sprite.StartsWith("starr") || sprite.StartsWith("angsull") ? 0.42f
        : sprite.StartsWith("tuva") || sprite.StartsWith("prastkrage") || sprite.StartsWith("blaklocka") || sprite.StartsWith("smorblomma") || sprite.StartsWith("vallmo") || sprite.StartsWith("klover") ? 0.22f
        : sprite.StartsWith("algort") || sprite.StartsWith("mjolkort") ? 0.34f
        : sprite.StartsWith("braken") ? 0.20f : 0;
}
