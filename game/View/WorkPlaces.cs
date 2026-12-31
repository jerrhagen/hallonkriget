using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Hallonkriget.Game.View;

/// <summary>
/// Ett arbetsställe vid ett hus: vad någon gör där, åt vilket håll och med vad. Alla punkter är i husets mått, i 1×-pixlar från nedre
/// vänstra hörnet och uppåt, som i husmatt.json. Var fötterna ska stå räknas ut av figuren (Workman): en pyssling och en människa når
/// olika långt.
/// </summary>
public sealed record Bench(string Motion, int Way, float Ground)
{
    /// <summary>Hen står mitt för det här, när inget redskap eller slag bestämmer det.</summary>
    public float X { get; init; }

    /// <summary>Husets del som händerna håller i (HousePart). Den går i takt med rörelsen, och bara då.</summary>
    public string? Part { get; init; }

    /// <summary>Skaftet, från den ena änden till den andra, där delen sitter när den är stilla. Handen tar där den når bäst.</summary>
    public (Vector2 A, Vector2 B) Shaft { get; init; }
    public bool BothHands { get; init; }

    /// <summary>Handtaget går runt fästet, som en vev.</summary>
    public bool Round { get; init; }

    /// <summary>Där slaget tar: städet, kubben, ugnens mynning. Head är hur långt in på verktyget från dess yttersta ände.</summary>
    public Vector2? Hit { get; init; }
    public float Head { get; init; } = 10;

    /// <summary>Den bortre handen håller stilla i det här: tången, skinnet, fåret.</summary>
    public Vector2? Steady { get; init; }

    /// <summary>Vad hen har i händerna: null är yrkets eget verktyg, "" ingenting.</summary>
    public string? Tool { get; init; }
    public string? Other { get; init; }

    /// <summary>Något på arbetsstället, ur LifeArt, och var det står på marken eller på en bänk så högt upp.</summary>
    public string? Thing { get; init; }
    public Vector2 ThingAt { get; init; }
    public float ThingUp { get; init; }

    /// <summary>Källan i huset som sprutar när slaget tar, i stället för på egen hand (HouseLife.Emit).</summary>
    public string? Spray { get; init; }

    /// <summary>Hen skjuter på något som matas fram så långt under hela omgången, och går efter.</summary>
    public float Feeds { get; init; }

    /// <summary>Ett av gårdens djur står här medan hen sköter om det, vänt åt det hållet.</summary>
    public (Vector2 At, int Way)? Animal { get; init; }

    /// <summary>Det hen arbetar vid sitter på huset: ugnen, ässjan, bänken i porten. I en backe följer hen med huset upp.</summary>
    public bool OnHouse { get; init; }

    /// <summary>Något står i vägen mellan det här stället och de andra: vägen går om den här punkten, både dit och därifrån.</summary>
    public Vector2? Around { get; init; }

    /// <summary>Hen står bakom det hen arbetar vid, som brunnskaret.</summary>
    public bool Behind { get; init; }

    /// <summary>
    /// Hen ritas framför allt som står längre bort än så här på marken, fast fötterna är där de är. Smeden står vid städets ände, och utan
    /// det här låg järnet och tången över hammaren just när slaget tog.
    /// </summary>
    public float? Over { get; init; }

    /// <summary>
    /// Händerna går hand över hand på delen, som drar i dem uppåt eller nedåt, och är aldrig lägre än så här över marken: brunnens stång.
    /// Höll hen på samma ställe hela varvet följde armarna med ner bakom karet.
    /// </summary>
    public float? HandOverHand { get; init; }

    /// <summary>Så många pixlar längre bort än vanligt står hen, för en människa. En pyssling lite mindre.</summary>
    public float Away { get; init; }

    /// <summary>Så mycket närmare oss än den angivna marken står hen, så att händerna och saxen är framför djuret.</summary>
    public float Nearer { get; init; }

    /// <summary>Så mycket närmare i sidled står en pyssling, som har kortare armar.</summary>
    public float Shorter { get; init; }

    /// <summary>Så mycket närmare det hen vevar på står en människa, för att nå runt hela varvet.</summary>
    public float Closer { get; init; }

    /// <summary>Så mycket högre står en pyssling än hen måste för att nå, så att skaftet inte går över ansiktet.</summary>
    public float Higher { get; init; }

    /// <summary>Degen hämtas där och brödet läggs där: pallen vid ugnen. Se Workman.Baking.cs.</summary>
    public (Vector2 Dough, Vector2 Bread)? Bakes { get; init; }

    /// <summary>Delen går med fötterna: händerna har sitt eget. Och det här drar den runt, i samma takt.</summary>
    public string? Drives { get; init; }

    /// <summary>Lådan att stå på får inte plats här.</summary>
    public bool NoCrate { get; init; }
}

/// <summary>Var arbetet görs vid varje hus, och var varorna ligger så att de inte skymmer det.</summary>
public static class WorkPlaces
{
    private static Vector2 P(float x, float up) => new(x, -up);

    private static readonly Dictionary<string, Bench[]> All = new()
    {
        ["smedjan"] = new[]
        {
            new Bench("hamra", -1, 18) { Over = 10, Hit = P(88, 70), Tool = "hammare", Head = 7, Steady = P(105, 66), Thing = "glodjarn", ThingAt = P(86, 12), ThingUp = 52, Spray = "gnistor" },
            new Bench("pumpa", 1, 56) { OnHouse = true, Part = "balg", Shaft = (P(118, 93), P(128, 91)), BothHands = true, Tool = "" },
            new Bench("veva_rost", -1, 16) { Over = 12, Part = "slipsten", Shaft = (P(226, 33.2f), P(226, 33.2f)), Round = true, Tool = "", Higher = 6, Closer = 7, Steady = P(233, 52.5f), Thing = "slipyxa", ThingAt = P(219.5f, 12.5f), ThingUp = 35 },
        },
        ["sagboden"] = new[] { new Bench("skjuta", 1, 60) { OnHouse = true, Part = "stock", Shaft = (P(8, 98), P(12, 100)), BothHands = true, Tool = "", Feeds = 84, NoCrate = true } },
        ["vedboden"] = new[] { new Bench("klyva", -1, 14) { Hit = P(42, 30), Thing = "klabb", ThingAt = P(42, 9), ThingUp = 18, Spray = "flis" } },
        ["snickarboden"] = new[]
        {
            new Bench("hyvla", 1, 56) { OnHouse = true, Part = "hyvel", Shaft = (P(133, 96), P(140, 95)), BothHands = true, Tool = "" },
            new Bench("saga", -1, 20) { Part = "fogsvans", Shaft = (P(238, 52), P(241, 54)), Tool = "" },
        },
        ["bagarstugan"] = new[] { new Bench("gradda", -1, 42) { OnHouse = true, Hit = P(49, 84), Head = 16, Tool = "grissla_0", Bakes = (P(50, 56), P(63, 58)) } },
        ["koket"] = new[] { new Bench("rora", -1, 32) { Part = "slev", Shaft = (P(68.5f, 54), P(73, 60.5f)), Tool = "" } },
        ["bryggstugan"] = new[] { new Bench("rora_tungt", -1, 30) { Part = "paddel", Shaft = (P(112.4f, 57.5f), P(117.8f, 67.5f)), BothHands = true, Higher = 8, Tool = "" } },
        ["garveriet"] = new[]
        {
            new Bench("rora_tungt", 1, 46) { Part = "paddel", Shaft = (P(218, 72), P(212, 90)), BothHands = true, Higher = 16, Tool = "" },
            new Bench("skaka", -1, 28) { X = 148 },
        },
        ["slakteriet"] = new[]
        {
            new Bench("hacka", 1, 60) { OnHouse = true, Hit = P(169, 95), Head = 6, Thing = "kottbit", ThingAt = P(171, 60), ThingUp = 29 },
            new Bench("elda", 1, 34) { Hit = P(226, 41), Tool = "eldraka", Head = 3, ThingAt = P(226, 38), NoCrate = true },
        },
        ["kvarnen"] = new[]
        {
            new Bench("mata", -1, 54) { OnHouse = true, X = 207, Tool = "sadhink", Thing = "sadkar", ThingAt = P(186, 50) },
            new Bench("knyta", -1, 54) { OnHouse = true, X = 207, Shorter = 5, Tool = "", Thing = "mjolsack", ThingAt = P(189, 53) },
        },
        ["brunnen"] = new[] { new Bench("hissa", 1, 66) { OnHouse = true, Part = "hink", Shaft = (P(82, 165), P(78, 104)), HandOverHand = 94, Tool = "", Behind = true, Higher = 3 } },
        ["rosteriet"] = new[] { new Bench("veva_rost", -1, 22) { Part = "vev", Shaft = (P(54.7f, 34.7f), P(54.7f, 34.7f)), Round = true, Tool = "", Away = -1 } },
        ["ladugarden"] = new[] { new Bench("mjolka", -1, 28) { X = 214, Tool = "", Thing = "mjolkhink", ThingAt = P(196, 27), Animal = (P(182, 36), -1), NoCrate = true } },
        ["grisstian"] = new[] { new Bench("mata", -1, 57) { X = 138 } },
        ["gashagen"] = new[] { new Bench("sa", -1, 62) { X = 182, Tool = "", Other = "skoppa" } },
        ["farhagen"] = new[] { new Bench("klippa", -1, 77) { X = 182, Nearer = 9, Shorter = 11, Tool = "farsax", Animal = (P(150, 78), -1), NoCrate = true } },
        ["honshuset"] = new[] { new Bench("sa", -1, 16) { X = 174, Tool = "", Other = "skoppa" } },
        ["uppfinnarverkstan"] = new[]
        {
            new Bench("skruva", 1, 60) { OnHouse = true, X = 121 },
            new Bench("trampa", 1, 14) { X = 44.6f, Part = "tramphjul", Drives = "slipsten", Tool = "", NoCrate = true, Around = P(18, 60) },       // längs väggen: ställningen är målad i husets bild, så den skymmer ingen
        },
        ["maskinhallen"] = new[]
        {
            new Bench("hamra", 1, 92) { OnHouse = true, Hit = P(136, 120), Tool = "hammare", Head = 7, Spray = "svets" },
            new Bench("skruva", 1, 92) { OnHouse = true, X = 186, Tool = "skiftnyckel" },
        },
    };

    /// <summary>Arbetsställena vid huset, eller inga: då står hen vid dörren med sitt eget (BuildingView.WorkPlace).</summary>
    public static Bench[] At(string house) => All.GetValueOrDefault(house) ?? Array.Empty<Bench>();

    /// <summary>Delar på huset som bara rör sig i någons händer.</summary>
    public static HashSet<string> InHands(string house) => At(house).SelectMany(b => new[] { b.Part, b.Drives }).OfType<string>().ToHashSet();

    /// <summary>Delen matas fram under hela omgången i stället för att gå fram och tillbaka: stocken i sågen.</summary>
    public static bool IsFed(string part) => part == "stock";

    /// <summary>
    /// De saker på tomten som står närmare oss än den som arbetar och skulle ligga under hen: brödställningen, staketet, lådan med korv.
    /// De ritas en gång till, sorterade bland folket (Doorway.InFront).
    /// </summary>
    public static IEnumerable<int> Before(string house, HouseArt art)
    {
        foreach (var b in At(house))
        {
            float x = b.Hit is { } hit ? hit.X - b.Way * 26 : b.Part is not null && b.X == 0 ? (b.Shaft.A.X + b.Shaft.B.X) / 2 - b.Way * 16 : b.X;
            var body = new Rect2(x - 20, -b.Ground - 70, 40, 70);
            for (int i = 0; i < art.Look.Bits.Length; i++)
            {
                var bit = art.Look.Bits[i];
                if (bit.IsHouse || bit.Feet.Length == 0 || bit.Reach is not { Size.X: > 0 } reach) continue;
                float foot = bit.Feet.Average(f => f.Y);
                if (foot > -b.Ground + 2 && reach.Intersects(body)) yield return i;
            }
        }
    }

    /// <summary>Fläckarna där djuren ska hålla sig borta: där någon står, och en bit framför.</summary>
    public static Rect2[] Clear(string house) => At(house).Where(b => b.X != 0 || b is { Hit: not null, OnHouse: false })
        .Select(b => b.Animal is { } a ? new Rect2(Mathf.Min(b.X, a.At.X) - 46, a.At.Y - 20, Mathf.Abs(b.X - a.At.X) + 92, 400)
            : new Rect2((b.X != 0 ? b.X : b.Hit!.Value.X - b.Way * 34) - 34, -b.Ground - 7, 68, b.X != 0 ? 24 : 38)).ToArray();

    // ---- Högarna ----

    private static readonly Dictionary<string, (Vector2[] In, Vector2[] Out)> Heaps = new()
    {
        ["smedjan"] = (new[] { P(150, 5), P(184, 7), P(150, 30), P(28, 4), P(184, 32) }, new[] { P(236, 4), P(206, 3), P(238, 48), P(212, 50) }),
        ["vedboden"] = (new[] { P(14, 6), P(12, 30) }, new[] { P(104, 4), P(106, 30) }),
        ["snickarboden"] = (new[] { P(56, 5), P(20, 5), P(94, 6), P(150, 28), P(120, 6) }, new[] { P(176, 5), P(148, 5), P(210, 4), P(180, 26) }),
        ["koket"] = (new[] { P(28, 5), P(150, 6), P(20, 36), P(176, 8), P(152, 32) }, new[] { P(236, 5), P(208, 6), P(240, 28), P(190, 30) }),
        ["bagarstugan"] = (new[] { P(34, 4), P(180, 8), P(14, 6), P(184, 34), P(206, 6) }, new[] { P(236, 5), P(114, 4), P(150, 4), P(240, 28) }),
        ["bryggstugan"] = (new[] { P(38, 5), P(66, 6), P(62, 30), P(18, 32), P(154, 6) }, new[] { P(236, 5), P(200, 5), P(186, 32), P(176, 6) }),
        ["garveriet"] = (new[] { P(38, 8), P(70, 34), P(14, 6), P(64, 6), P(160, 6) }, new[] { P(196, 6), P(236, 4), P(176, 28), P(204, 26) }),
        ["slakteriet"] = (new[] { P(56, 5), P(150, 8), P(26, 5), P(150, 34), P(86, 5) }, new[] { P(236, 5), P(200, 6), P(206, 30), P(180, 8) }),
        ["uppfinnarverkstan"] = (new[] { P(100, 6), P(166, 5), P(130, 30), P(162, 31), P(14, 4) }, new[] { P(236, 5), P(240, 31), P(196, 4), P(214, 52) }),
        ["stickstugan"] = (new[] { P(24, 4), P(22, 28), P(66, 30) }, new[] { P(122, 7), P(116, 30) }),
        ["brunnen"] = (new[] { P(24, 4), P(20, 28) }, new[] { P(104, 4), P(60, 4) }),
        ["rosteriet"] = (new[] { P(20, 3), P(116, 30) }, new[] { P(100, 4), P(66, 3) }),
        ["honshuset"] = (new[] { P(30, 6), P(34, 32) }, new[] { P(236, 5), P(206, 4) }),      // inte framför äggkorgen
        ["ladugarden"] = (new[] { P(60, 8), P(26, 10), P(96, 10), P(24, 40), P(130, 6) }, new[] { P(262, 8), P(326, 6), P(236, 6), P(362, 6), P(290, 6) }),
    };

    /// <summary>Var varorna ligger vid just det här huset, eller null när de vanliga platserna duger.</summary>
    public static Vector2[]? Heap(string house, bool output) => Heaps.TryGetValue(house, out var h) ? output ? h.Out : h.In : null;
}
