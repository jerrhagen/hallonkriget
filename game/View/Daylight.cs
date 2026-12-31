using System;
using System.Collections.Generic;
using System.Globalization;
using Godot;
using Hallonkriget.Game.Net;

namespace Hallonkriget.Game.View;

/// <summary>
/// Dygnets ljus: läser spelets klocka och vädret och bestämmer varifrån ljuset kommer, vilken färg det har på marken, på
/// husen och träden, på folket och i skuggan, hur mycket dis det är och hur mörkt. Ett dygn är åtta och en halv minut.
///
/// Färgerna är inte en hinna över bilden. Marken får två laveringar som flyter i varandra, skuggorna en egen, och det
/// som spelaren måste se (folk, vimplar, det som flyger) håller sig nära sin egen färg hela dygnet. Markeringar och
/// gränssnitt rörs inte alls. Det är natt var åttonde minut, och då ska det gå lika bra att spela.
///
/// Värdena går till alla skuggare genom de globala talen i dygn.gdshaderinc, till det som ritas utan egen skuggare genom
/// en CanvasModulate (WorldView), och till marken genom Sun.
/// </summary>
public static class Daylight
{
    /// <summary>
    /// Ljuset en viss timme. Ground och Ground2 är de två laveringarna på marken, Things det som står på den och People folket.
    /// Lit och Shaded är sol- och skuggsidan på en kulle, och Shaded också slagskuggan. Direct är hur skarpt solen lyser, Mist är dis
    /// och Dark hur mörkt det är.
    /// </summary>
    private sealed record Look(float Hour, Color Ground, Color Ground2, Color Things, Color People, Color Lit, Color Shaded, Color Sky, float Direct, float Mist, float Dark);

    private static Color C(float r, float g, float b) => new(r, g, b);

    /// <summary>Dagen som den är målad: det som allt annat jämförs med.</summary>
    private static readonly Look Plain = new(13, C(1, 1, 1), C(1, 1, 1), C(1, 1, 1), C(1, 1, 1), C(1.20f, 1.17f, 0.99f), C(0.66f, 0.72f, 0.86f), C(0.86f, 0.93f, 0.95f), 1, 0, 0);

    /// <summary>Dygnet. Mellan två rader blandas de. Solen går upp strax före fyra och ner strax före nio.</summary>
    private static readonly Look[] Day =
    {
        new( 0.0f, C(0.77f, 0.88f, 1.08f), C(0.82f, 0.98f, 1.07f), C(0.80f, 0.89f, 1.02f), C(1.07f, 1.11f, 1.16f), C(1.07f, 1.10f, 1.09f), C(0.76f, 0.81f, 0.95f), C(0.68f, 0.82f, 0.95f), 0.42f, 0.10f, 1),
        new( 1.6f, C(0.78f, 0.89f, 1.08f), C(0.83f, 0.98f, 1.06f), C(0.81f, 0.89f, 1.02f), C(1.07f, 1.11f, 1.16f), C(1.07f, 1.10f, 1.09f), C(0.76f, 0.81f, 0.95f), C(0.73f, 0.85f, 0.95f), 0.38f, 0.30f, 1),
        new( 2.8f, C(0.86f, 0.92f, 1.06f), C(0.97f, 0.93f, 1.00f), C(0.87f, 0.90f, 1.01f), C(1.07f, 1.08f, 1.11f), C(1.09f, 1.07f, 1.05f), C(0.76f, 0.79f, 0.93f), C(0.92f, 0.88f, 0.91f), 0.30f, 0.65f, 0.62f),
        new( 4.0f, C(0.94f, 0.95f, 1.02f), C(1.05f, 0.95f, 0.92f), C(0.97f, 0.94f, 0.97f), C(1.04f, 1.03f, 1.03f), C(1.14f, 1.05f, 0.95f), C(0.72f, 0.75f, 0.92f), C(0.99f, 0.91f, 0.87f), 0.55f, 1.00f, 0.18f),
        new( 5.4f, C(1.01f, 0.98f, 0.93f), C(0.94f, 0.97f, 1.00f), C(1.02f, 0.98f, 0.93f), C(1.01f, 0.99f, 0.96f), C(1.17f, 1.10f, 0.94f), C(0.66f, 0.72f, 0.90f), C(0.97f, 0.95f, 0.90f), 0.95f, 0.95f, 0),
        new( 7.5f, C(1.02f, 1.00f, 0.96f), C(0.97f, 0.99f, 1.00f), C(1.02f, 1.00f, 0.96f), C(1.01f, 1.00f, 0.98f), C(1.18f, 1.13f, 0.96f), C(0.66f, 0.72f, 0.88f), C(0.94f, 0.95f, 0.92f), 1, 0.38f, 0),
        new(10.0f, C(1.01f, 1.01f, 0.99f), C(0.98f, 1.00f, 1.00f), C(1.01f, 1.01f, 0.99f), C(1, 1, 1), C(1.20f, 1.17f, 0.99f), C(0.66f, 0.72f, 0.86f), C(0.86f, 0.93f, 0.95f), 1, 0, 0),
        new(14.0f, C(1.01f, 1.00f, 0.98f), C(0.99f, 1.00f, 0.99f), C(1.01f, 1.00f, 0.98f), C(1, 1, 1), C(1.20f, 1.16f, 0.98f), C(0.66f, 0.72f, 0.86f), C(0.86f, 0.93f, 0.95f), 1, 0, 0),
        new(17.0f, C(1.05f, 1.01f, 0.94f), C(1.03f, 1.00f, 0.96f), C(1.05f, 1.01f, 0.94f), C(1.04f, 1.02f, 0.98f), C(1.19f, 1.12f, 0.93f), C(0.68f, 0.72f, 0.87f), C(0.95f, 0.93f, 0.86f), 1, 0, 0),
        new(19.3f, C(1.12f, 1.02f, 0.87f), C(1.07f, 0.98f, 0.94f), C(1.12f, 1.00f, 0.86f), C(1.13f, 1.05f, 0.97f), C(1.18f, 1.06f, 0.86f), C(0.73f, 0.72f, 0.88f), C(1.04f, 0.91f, 0.75f), 0.95f, 0.06f, 0.05f),
        new(20.5f, C(1.16f, 1.02f, 0.94f), C(1.06f, 0.98f, 1.08f), C(1.08f, 0.94f, 0.89f), C(1.18f, 1.10f, 1.06f), C(1.15f, 1.00f, 0.87f), C(0.77f, 0.76f, 0.92f), C(1.05f, 0.86f, 0.80f), 0.75f, 0.18f, 0.32f),
        new(21.6f, C(1.00f, 0.99f, 1.13f), C(0.93f, 0.99f, 1.16f), C(0.92f, 0.90f, 1.01f), C(1.14f, 1.13f, 1.16f), C(1.08f, 1.03f, 1.01f), C(0.79f, 0.80f, 0.95f), C(0.91f, 0.84f, 0.92f), 0.42f, 0.22f, 0.75f),
        new(22.8f, C(0.79f, 0.87f, 1.08f), C(0.81f, 0.96f, 1.08f), C(0.81f, 0.89f, 1.02f), C(1.07f, 1.11f, 1.16f), C(1.07f, 1.09f, 1.07f), C(0.77f, 0.81f, 0.95f), C(0.70f, 0.80f, 0.95f), 0.40f, 0.12f, 1),
    };

    /// <summary>Lampljuset på marken: det som en fotogenlykta gör med en blå natt.</summary>
    private static readonly Color Lamplight = C(1.20f, 0.99f, 0.72f);

    // ---- Vad klockan är ----

    /// <summary>Timmen på dygnet, 0 till 24.</summary>
    public static float Hour { get; private set; } = Plain.Hour;

    /// <summary>Timmar sedan den första måndagen, för den som ska skilja en kväll från nästa.</summary>
    public static double Total { get; private set; }

    /// <summary>Hur mörkt det är, 0 till 1.</summary>
    public static float Darkness { get; private set; }

    public static Weather.Sky Sky { get; private set; }

    /// <summary>Hur det regnar, 0 till 1.</summary>
    public static float Rain => Sky.Rain;

    /// <summary>Hur mycket dis det ligger över marken, 0 till 1.</summary>
    public static float Mist { get; private set; }

    /// <summary>Färgen på allt som ritas utan egen skuggare (WorldView lägger den i en CanvasModulate).</summary>
    public static Color Things { get; private set; } = Colors.White;

    /// <summary>
    /// Spelaren har valt samma dagsljus hela dygnet (Settings). Då står solen där husen är målade för den, och det
    /// varken regnar eller drar moln. Skuggorna finns kvar.
    /// </summary>
    public static bool Still { get; set; }

    /// <summary>
    /// Är det dag jämt? Så är det också på ett slagfält, vad spelaren än har valt: slaget börjar sent på dygnet och blir annars
    /// avgjort mitt i natten. Där går vädret som vanligt, med regn och moln. Klockan och reglerna är desamma.
    /// </summary>
    public static bool StaysDay => Still || _field;

    private static bool _field;

    /// <summary>Den som granskar låser timmen (--timme=21.5) och regnet (--regn=1).</summary>
    public static float? FixedHour { get; set; }
    public static float? FixedRain { get; set; }

    /// <summary>Hela marken i ett molns skugga (1) eller inget moln någonstans (0), för den som mäter (--molnskugga=1, tools/siktkant.py).</summary>
    public static float? FixedCloud { get; private set; }

    /// <summary>
    /// Så många gånger fortare dygnet går än matchen (--dygnsfart=5). Folket arbetar i sin vanliga takt medan ljuset, vädret och
    /// bakgrundsljudet hinner runt på ett par minuter: för en film, eller för att höra ett helt dygn. Med --timme=2 börjar det då.
    /// </summary>
    public static float Pace { get; set; } = 1;

    private static double? _pacedFrom;
    private static double _pacedStart;

    private static double Paced(double hours)
    {
        if (_pacedFrom is null)
        {
            (_pacedFrom, _pacedStart) = (hours, FixedHour is { } first ? Math.Floor(hours / 24) * 24 + first : hours);
            FixedHour = null;
        }
        return _pacedStart + (hours - _pacedFrom.Value) * Pace;
    }

    /// <summary>
    /// --timme=21.5 låser klockan för ljuset, --timme=dag ger samma ljus jämt, --regn=0 till 1 bestämmer vädret och --dygnsfart=5 låter dygnet gå
    /// fortare. --skur=16,2,1 låter det regna från klockan fyra varje dag, i två timmar och så hårt det går: då åskar det, och regnbågen
    /// kommer om solen står rätt. --blixt=0.8 håller kvar en blixt.
    /// </summary>
    public static void Read(IReadOnlyDictionary<string, string> args)
    {
        if (args.TryGetValue("timme", out var hour))
        {
            if (hour == "dag") Still = true;
            else FixedHour = Number(hour);
        }
        Ornaments.Read(args);
        if (args.TryGetValue("regn", out var rain)) FixedRain = Number(rain);
        if (args.TryGetValue("molnskugga", out var cloud)) FixedCloud = Number(cloud);
        if (args.TryGetValue("dygnsfart", out var pace)) Pace = Number(pace);
        if (args.TryGetValue("skur", out var shower) && Array.ConvertAll(shower.Split(','), Number) is [var from, var length, var strength])
        {
            Weather.Fixed = (from, length, strength);
            Storm.Forget();
        }
        if (args.TryGetValue("blixt", out var bolt)) Storm.FixedLight = Number(bolt);
        Wind.Read(args);
        Smoke.Read(args);

        static float Number(string s) => float.Parse(s, CultureInfo.InvariantCulture);
    }

    private static ShaderMaterial? _people, _wild, _ground, _slopes;

    /// <summary>Det folk, djur, vimplar och det som flyger ritas med. Alla delar det, så att en armé ritas i ett svep.</summary>
    public static ShaderMaterial PeopleMaterial => _people is not null && GodotObject.IsInstanceValid(_people) ? _people : _people = new ShaderMaterial { Shader = Pictures.Shader("folk") };

    /// <summary>De vilda djuren: de lyses mer som landskapet än som folket.</summary>
    public static ShaderMaterial WildMaterial => _wild is not null && GodotObject.IsInstanceValid(_wild) ? _wild : _wild = new ShaderMaterial { Shader = Pictures.Shader("vilt") };

    /// <summary>Det som ligger på marken på en tomt och är gjort av HouseStand.Laid: samma skuggor och lampsken som gräset intill.</summary>
    public static ShaderMaterial OnGround => _ground is not null && GodotObject.IsInstanceValid(_ground) ? _ground : _ground = new ShaderMaterial { Shader = Pictures.Shader("tomt") };

    /// <summary>Tuschstrecken i backarna (SlopeMarks), som ritas av en nod över hela kartan.</summary>
    public static ShaderMaterial OnSlopes => _slopes is not null && GodotObject.IsInstanceValid(_slopes) ? _slopes : _slopes = new ShaderMaterial { Shader = Pictures.Shader("backe") };

    /// <summary>Markeringar och skyltar på kartan, som ska se likadana ut hela dygnet: utan ljus och utan nattens ton.</summary>
    public static readonly CanvasItemMaterial Untouched = new() { LightMode = CanvasItemMaterial.LightModeEnum.Unshaded };

    // ---- Varje bildruta ----

    private static double _shown = double.NaN;
    private static bool _shownStill;
    private static float _shownBolt;

    /// <summary>Regnbågen just nu (Storm.Bow).</summary>
    public static (float Strength, float Sun) Bow { get; private set; }

    /// <summary>Matchen som syns. Utan match (menyns bild) är det dag, och det är det också om vädret går sönder (Ornaments).</summary>
    public static void Follow(IMatch? match, double delta = 0)
    {
        const string name = "vadret";
        if (match is not null) Ornaments.Let(name, match, delta, static (m, d) => Shine(m, d));
        if (match is null || Ornaments.IsBroken(name)) Shine(null, delta);
    }

    private static void Shine(IMatch? match, double delta)
    {
        // Den som har låst timmen eller filmar ett dygn ser det också på ett slagfält.
        _field = match is { State.IsBattlefield: true } && FixedHour is null && Pace == 1;
        if (match is null)
        {
            Storm.Rest();
            Bow = default;
            Show(Plain, Sun.Standing, default, 0);
            _shown = double.NaN;
            return;
        }
        double hours = Weather.HoursOf(match.State.Clock, Mathf.Clamp(match.Alpha, 0, 1));
        if (Pace != 1) hours = Paced(hours);
        int start = (int)Weather.HoursOf(match.State.ClockStart, 0.5f);
        if (Still || (FixedHour ?? FixedRain) is not null && Storm.FixedLight is null) Storm.Rest();
        else Storm.Follow(match.Replay.Seed, hours, start, delta);
        // En tiondels sekund är en halv minut på dygnet. Oftare än så syns det inte, utom när det blixtrar.
        if (Math.Abs(hours - _shown) < 0.004 && _shownStill == Still && _shownBolt == Storm.Light && FixedHour is null && FixedRain is null) return;
        (_shown, _shownStill, _shownBolt) = (hours, Still, Storm.Light);
        Bow = StaysDay || (FixedHour ?? FixedRain) is not null ? default : Storm.Bow(match.Replay.Seed, hours, start);
        if (Still)
        {
            Show(Plain, Sun.Standing, default, 0);
            return;
        }
        var sky = FixedHour is null ? Weather.At(match.Replay.Seed, hours, start) : Weather.Fair;
        if (FixedRain is { } rain) sky = new Weather.Sky(rain > 0 ? 1 : Weather.Fair.Clouds, rain, rain, rain, rain);
        if (_field) Show(Plain, Sun.Standing, sky, hours);
        else Show(LookAt(FixedHour ?? (float)(hours % 24)), SunAt(FixedHour ?? (float)(hours % 24)), sky, hours);
    }

    /// <summary>Raden för en timme, mellan de två som ligger på var sin sida.</summary>
    private static Look LookAt(float hour)
    {
        int next = Array.FindIndex(Day, l => l.Hour > hour);
        var (a, b) = next < 0 ? (Day[^1], Day[0]) : (Day[next - 1], Day[next]);
        float t = (hour - a.Hour) / ((next < 0 ? 24 : b.Hour) - a.Hour);
        t = Mathf.Lerp(t, t * t * (3 - 2 * t), 0.5f);
        Color M(Color p, Color q) => p.Lerp(q, t);
        float F(float p, float q) => Mathf.Lerp(p, q, t);
        return new Look(hour, M(a.Ground, b.Ground), M(a.Ground2, b.Ground2), M(a.Things, b.Things), M(a.People, b.People), M(a.Lit, b.Lit), M(a.Shaded, b.Shaded), M(a.Sky, b.Sky),
            F(a.Direct, b.Direct), F(a.Mist, b.Mist), F(a.Dark, b.Dark));
    }

    /// <summary>
    /// Riktningen mot solen över Småland i slutet av juni: upp i nordost strax före fyra, i söder halv ett, ner i nordväst strax
    /// före nio. På natten går den under horisonten i norr, och det är därifrån det ljusnar: riktningen fortsätter runt, men
    /// ljuset är högt och svagt.
    /// </summary>
    internal static Vector3 SunAt(float hour)
    {
        const float latitude = 57 * Mathf.Pi / 180, declination = 22 * Mathf.Pi / 180;
        float h = (hour - 12.3f) * 15 * Mathf.Pi / 180;
        float up = Mathf.Sin(latitude) * Mathf.Sin(declination) + Mathf.Cos(latitude) * Mathf.Cos(declination) * Mathf.Cos(h);
        // Öster är höger och söder är nedåt på kartan
        float east = -Mathf.Cos(declination) * Mathf.Sin(h), south = Mathf.Sin(latitude) * Mathf.Cos(declination) * Mathf.Cos(h) - Mathf.Cos(latitude) * Mathf.Sin(declination);
        var flat = new Vector2(east, south).Normalized();
        // Under horisonten lyser himlen och inte solen: högre upp ju längre ner solen är.
        float height = up > 0.10f ? up : 0.10f + (0.10f - up) * 2.2f;
        return new Vector3(flat.X, flat.Y, height / Mathf.Sqrt(Mathf.Max(0.05f, 1 - height * height)));
    }

    private static void Show(Look look, Vector3 sun, Weather.Sky sky, double hours)
    {
        (Hour, Total, Darkness, Sky) = (look.Hour, hours, look.Dark, sky);
        // Under ett tätt molntäcke finns inga slagskuggor och ingen kvällssol: allt drar åt ett svalt grått, lite mörkare.
        float grey = Mathf.SmoothStep(0.45f, 1, sky.Clouds);
        // Åskmolnen är tyngre än ett vanligt regn.
        float heavy = 1 - 0.11f * Storm.Gloom, bolt = Storm.Light;
        var dull = new Color(0.86f * heavy, 0.91f * heavy, 0.95f * heavy);
        Color Under(Color c, float how) => c.Lerp(new Color(Mathf.Min(c.R, c.B * 1.02f) * dull.R, c.G * dull.G, Mathf.Max(c.B, c.R * 0.94f) * dull.B), grey * how);
        Things = Lightning(Under(look.Things, 0.8f), 0.55f);
        var people = Lightning(Under(look.People, 0.35f), 0.30f);
        float direct = look.Direct * (1 - 0.86f * grey);
        // Blixten ger ett ögonblick skarpa skuggor, från det håll den kom. Under molnen fanns det nästan inga, så bytet av håll syns inte.
        if (bolt > 0.02f) (sun, direct) = (Storm.From, Mathf.Max(0.86f * direct, 0.80f * Mathf.Min(1, bolt * 1.3f)));
        Sun.Set(sun, look.Lit.Lerp(new Color(1.07f, 1.07f, 1.05f), grey), look.Shaded.Lerp(new Color(0.80f, 0.84f, 0.90f), grey).Lerp(new Color(0.60f, 0.65f, 0.80f), bolt), 1 - 0.35f * look.Dark);
        RenderingServer.GlobalShaderParameterSet("dag_blixt", bolt);
        Set("dag_mark", Lightning(Under(look.Ground, 1), 0.60f), look.Dark * (1 - 0.45f * bolt));
        Set("dag_mark2", Lightning(Under(look.Ground2, 1), 0.50f), sky.Rain);
        Set("dag_sak", Things, sky.Wet);
        Set("dag_folk", people, Mathf.Max(look.Dark, 0.65f * (1 - Mathf.SmoothStep(0.15f, 0.8f, sun.Z))));
        RenderingServer.GlobalShaderParameterSet("dag_sol", new Vector4(Sun.Direction.X, Sun.Direction.Y, Sun.Direction.Z, direct));
        Set("dag_skugga", Sun.Shaded, sky.Clouds);
        Mist = Mathf.Max(look.Mist * (1 - 0.5f * grey), 0.35f * sky.Rain);
        Set("dag_himmel", Lightning(Under(look.Sky, 1), 0.85f), Mist);
        Set("dag_lampa", Lamplight, look.Dark);

        // Skenet är svalt och blekt, och drar bara färgen en bit åt sitt håll: det är pappret som lyser igenom, och aldrig en vit ruta.
        Color Lightning(Color c, float how) => c.Lerp(new Color(Mathf.Max(c.R, 1.05f), Mathf.Max(c.G, 1.11f), Mathf.Max(c.B, 1.25f)), bolt * how);

        static void Set(string name, Color c, float a) => RenderingServer.GlobalShaderParameterSet(name, new Vector4(c.R, c.G, c.B, a));
    }
}
