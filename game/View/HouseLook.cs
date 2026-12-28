using System;
using System.Linq;
using System.Text.Json;
using Godot;

namespace Hallonkriget.Game.View;

/// <summary>
/// En bit av ett hus bild (art/kit/bitar.py): ett hus med egen grund, eller en sak som står på marken för sig, som en vedtrave,
/// ett staket eller en kärra. Marken på tomten är en egen bild (_mark) och har bara sin plats i listan.
/// En vara som är målad på biten är en bild för sig (Goods), så att den bara syns när varan finns.
/// Alla mått är i världspixlar. Sheet är var biten ligger i arket och At dess övre vänstra hörn på tomten, räknat från
/// fotavtryckets nedre vänstra hörn med y nedåt, som överallt i HouseArt.
/// </summary>
/// <param name="House">Vilket i ordningen av tomtens hus det är, från noll, eller -1 för det som inte är ett hus.</param>
/// <param name="Walls">Husets fot mot marken, framifrån från vänster till höger och sedan gaveln bakåt. Side är gaveln, som ligger i skugga.</param>
/// <param name="Feet">En eller två punkter där saken står på marken.</param>
/// <param name="Time">När saken ställs dit i slutet av bygget, 0 till 1.</param>
/// <param name="Leans">Byggs som ett hus men har ingen grund: ett långbord följer marken i sidled.</param>
/// <param name="Step">Där trappan vid dörren slutar, och halva dess bredd.</param>
/// <param name="Open">Öppningen i ett öppet skjul, från vänster till höger längs framväggen. Där ska man kunna gå in.</param>
public sealed record HouseBit(int House, Rect2 Sheet, Vector2 At, (Vector2 From, Vector2 To, bool Side)[] Walls, Vector2[] Feet, float Time, bool Leans, float Plinth, (Vector2 At, float Half)? Step, (float From, float To)? Open, Rect2 TimeSheet, Vector2 TimeAt, bool Climbs)
{
    /// <summary>Hela biten är en vara: högen med timmer, kärven mot väggen. Null för det som alltid är där.</summary>
    public Ware? Ware { get; init; }

    /// <summary>Varorna som är målade på biten, i den ordning de ligger: bröden på stången, burkarna på hyllan.</summary>
    public HouseBit[] Goods { get; init; } = Array.Empty<HouseBit>();

    /// <summary>Vad biten heter i ritningen (c.hus i art/platser), eller null.</summary>
    public string? Name { get; init; }

    /// <summary>Framkanten där biten sorteras bland folket, när den har en egen: golvet på dansbanan ligger bakom alla som står på det.</summary>
    public float? Front { get; init; }

    /// <summary>Ett golv i det fria, så högt över marken. Det tar emot slagskuggor, som marken. Noll för allt annat.</summary>
    public float Deck { get; init; }

    public bool IsHouse => House >= 0;
    public bool IsGround => Sheet.Size == Vector2.Zero;
    public Rect2 Place => new(At, Sheet.Size);

    /// <summary>Biten med sina varor. En hög med bara varor har ingen egen bild, så Place är tom.</summary>
    public Rect2 Reach => Goods.Aggregate(IsGround && Goods.Length > 0 ? Goods[0].Place : Place, (all, g) => all.Merge(g.Place));
}

/// <summary>
/// En vara i husets bild, som bara syns när den finns (Sheet.vara i art/kit/sheet.py). Side är "in" eller "ut" för husets lager,
/// "forrad" för stugans och bodens, och Count hur många som ska finnas för att just den här ska vara framme. "arbete" är det som huset
/// håller på att göra, som den halva traktorn i maskinhallen.
/// </summary>
public sealed record Ware(string Good, string Side, int Count)
{
    internal static Ware? Read(JsonElement e) => e.TryGetProperty("vara", out var w) ? Of(w) : null;

    internal static Ware Of(JsonElement e) => new(e[0].GetString()!, e[1].GetString()!, e[2].GetInt32());
}

/// <summary>Bitarna i en bild av ett hus: det färdiga huset i ett av sina utseenden, eller stommen.</summary>
public sealed class HouseLook
{
    /// <summary>Hela bilden som bitarna klipptes ur, i världspixlar. Underkanten är fotavtryckets underkant.</summary>
    public Vector2 Size { get; private init; }

    /// <summary>Var bilden av marken ligger på tomten.</summary>
    public Rect2 Ground { get; private init; }

    public HouseBit[] Bits { get; private init; } = Array.Empty<HouseBit>();

    /// <summary>Husdelarna är en enda sak och står på samma höjd: dansbanan med sina räcken, tornets ben.</summary>
    public bool Together { get; private init; }

    /// <summary>Det som bara en plats har: var vimpelstången står, där den som hissar håller i linan, hur högt golvet i tornet är, och hur högt över marken stångens fot är.</summary>
    public (Vector2 Pole, Vector2 Line, float Floor, float PoleUp)? Marks { get; private init; }

    internal static HouseLook? Read(JsonElement e)
    {
        if (!e.TryGetProperty("bitar", out var bits)) return null;
        int house = 0;
        var all = bits.EnumerateArray().Select(b => Bit(b, b.GetProperty("slag").GetString() == "hus" ? house++ : -1)).ToArray();
        if (e.TryGetProperty("varor", out var goods))
            foreach (var on in goods.EnumerateArray().GroupBy(v => v.GetProperty("bit").GetInt32()))
                all[on.Key] = all[on.Key] with { Goods = on.Select(v => all[on.Key] with { Sheet = Box(v.GetProperty("ark")), At = HouseArt.Spot(v.GetProperty("vid")), Ware = Ware.Read(v) }).ToArray() };
        return new HouseLook
        {
            Size = new Vector2(e.GetProperty("ark")[0].GetSingle(), e.GetProperty("ark")[1].GetSingle()),
            Ground = e.TryGetProperty("mark", out var m) ? new Rect2(HouseArt.Spot(m), m[2].GetSingle(), m[3].GetSingle()) : default,
            Bits = all, Together = e.TryGetProperty("ihop", out _),
            Marks = e.TryGetProperty("stang", out var p) ? (HouseArt.Spot(p), HouseArt.Spot(e.GetProperty("lina")), e.TryGetProperty("golv", out var g) ? g.GetSingle() : 0, e.TryGetProperty("stang_upp", out var su) ? su.GetSingle() : 0) : null,
        };
    }

    /// <summary>Vilket av tomtens hus en bit hör till. Det första, när biten inte är ett hus.</summary>
    public int HouseOf(int bit) => bit >= 0 && bit < Bits.Length ? Mathf.Max(0, Bits[bit].House) : 0;

    private static Rect2 Box(JsonElement b) => new(b[0].GetSingle(), b[1].GetSingle(), b[2].GetSingle(), b[3].GetSingle());

    private static HouseBit Bit(JsonElement e, int house)
    {
        var walls = Array.Empty<(Vector2, Vector2, bool)>();
        var feet = Array.Empty<Vector2>();
        if (e.TryGetProperty("fot", out var f))
        {
            if (house < 0) feet = f.EnumerateArray().Select(HouseArt.Spot).ToArray();
            else walls = f.EnumerateArray().Select(w => (HouseArt.Spot(w), new Vector2(w[2].GetSingle(), -w[3].GetSingle()), w[4].GetInt32() == 1)).ToArray();
        }
        return new HouseBit(house, e.TryGetProperty("ark", out var a) ? Box(a) : default, e.TryGetProperty("vid", out var v) ? HouseArt.Spot(v) : default, walls, feet,
            e.TryGetProperty("tid", out var t) ? t.GetSingle() : 0, e.TryGetProperty("lutar", out _), e.TryGetProperty("sockel", out var p) ? p.GetSingle() : 0, e.TryGetProperty("steg", out var s) ? (HouseArt.Spot(s), s[2].GetSingle()) : null,
            e.TryGetProperty("oppen", out var o) ? (o[0].GetSingle(), o[1].GetSingle()) : null,
            e.TryGetProperty("tidark", out var ta) ? Box(ta) : default, e.TryGetProperty("tidvid", out var tv) ? HouseArt.Spot(tv) : default, e.TryGetProperty("mot", out _)) { Ware = Ware.Read(e), Name = e.TryGetProperty("namn", out var called) ? called.GetString() : null, Front = e.TryGetProperty("fram", out var fr) ? -fr.GetSingle() : null, Deck = e.TryGetProperty("dack", out var deck) ? deck.GetSingle() : 0 };
    }
}
