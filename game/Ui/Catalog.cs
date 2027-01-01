using System.Collections.Generic;
using System.Linq;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Game.Ui;

/// <summary>
/// Vad saker heter, vad husen gör och i vilken ordning de står i panelen. Bara presentation:
/// kostnader, recept och regler läses alltid ur speldatan.
/// </summary>
public static class Catalog
{
    /// <summary>
    /// Byggflikens grupper, i den ordning man behöver dem. Raderna är fem rutor breda, så en grupp är helst fem eller tio hus.
    /// De två sista är små och delar rad.
    /// </summary>
    public static readonly (string Name, string[] Houses)[] BuildingGroups =
    {
        ("Grunden", new[] { "skogshuggarkojan", "sagboden", "vedboden", "stenrojarboden", "brunnen", "boden", "lillstugan", "kafferepet", "lanthandeln", "rosteriet", "mjolkpallen" }),
        ("Mat och foder", new[] { "akern", "angen", "kvarnen", "bagarstugan", "koket", "fiskeboden", "barplockarstugan", "slakteriet", "bryggstugan" }),
        ("Djur", new[] { "honshuset", "ladugarden", "farhagen", "grisstian", "gashagen" }),
        ("Hantverk", new[] { "skrotboden", "smedjan", "snickarboden", "garveriet", "stickstugan" }),
        ("Armé", new[] { "logen", "uppfinnarverkstan", "maskinhallen" }),
        ("Försvar", new[] { "vedtraven", "hundkojan" }),
    };

    /// <summary>Murarna står bland verktygen, för de läggs ut som en stig.</summary>
    public static readonly string[] Walls = { "gardsgard", "staket" };

    /// <summary>Varorna som alltid står i Förrådet, också när de är slut.</summary>
    public static readonly string[] Basics = { "timmer", "brador", "ved", "sten", "verktyg", "kaffe" };

    /// <summary>Vad avsnitten i Förrådet heter.</summary>
    public static readonly string[] GoodGroupNames = { "Material", "Skörd", "Djur", "Mat och dryck", "Redskap" };

    /// <summary>Förrådets avsnitt. Högst två rader om fem var i båda lägren.</summary>
    public static readonly string[][] GoodGroups =
    {
        new[] { "timmer", "brador", "ved", "sten", "skrot", "jarn", "lader", "verktyg" },
        new[] { "sad", "potatis", "ho", "mjol", "hallon", "kart", "vatten" },
        new[] { "agg", "mjolk", "ull", "skinn", "hona", "gas", "gris", "sugga", "ko", "hast" },
        new[] { "knackebrod", "abborre", "pannkakor", "korv", "sylt", "saft", "svagdricka", "kaffe", "surrogatkaffe" },
        new[] { "rafsa", "hogaffel", "kastrullock", "stickad_mossa", "slangbella", "syfingerborgar", "vedkatapult", "angpiska",
            "tralans", "traktor", "bensin", "skrinda", "cykel" },
    };

    private static readonly Dictionary<string, string> Lines = new()
    {
        ["stugan"] = "Här bor Algot. Rymmer det första förrådet.",
        ["mangardsbyggnaden"] = "Här bor Holger. Rymmer det första förrådet.",
        ["boden"] = "Förråd för allt, och sängar på loftet.",
        ["lillstugan"] = "Lär upp nytt folk mot kaffe och verktyg.",
        ["kafferepet"] = "Här äter alla. Maten bärs hit och ställs på bordet.",
        ["lanthandeln"] = "Byter det gården gör mot kaffe och verktyg. Stängt på söndagar.",
        ["rosteriet"] = "Rostar säd till surrogatkaffe.",
        ["mjolkpallen"] = "Mejeribilen hämtar mjölken klockan åtta varje morgon utom på söndagen, och betalar med kaffe.",
        ["skogshuggarkojan"] = "Fäller träd i närheten och planterar nya.",
        ["sagboden"] = "Sågar timmer till brädor.",
        ["vedboden"] = "Klyver timmer till ved.",
        ["stenrojarboden"] = "Röjer sten ur marken i närheten.",
        ["skrotboden"] = "Hämtar skrot från skrothögarna.",
        ["angen"] = "Slår hö på ängen.",
        ["brunnen"] = "Ger vatten.",
        ["fiskeboden"] = "Fiskar abborre.",
        ["gashagen"] = "Föder upp gäss på säd.",
        ["farhagen"] = "Får på hö ger ull.",
        ["kvarnen"] = "Mal säd till mjöl.",
        ["bagarstugan"] = "Bakar knäckebröd av mjöl, vatten och ved.",
        ["slakteriet"] = "Grisen blir korv och skinn.",
        ["smedjan"] = "Smälter skrot till järn och smider av det.",
        ["stickstugan"] = "Stickar mössor av ull.",
        ["garveriet"] = "Garvar skinn till läder.",
        ["logen"] = "Rekryter får sin utrustning här och blir soldater.",
        ["vedtraven"] = "En vedkastare bakom traven kastar ved på fiender.",
        ["hundkojan"] = "Hunden vaktar kojan och äter korv.",
        ["gardsgard"] = "Stänger vägen för de flesta. Håller länge.",
        ["staket"] = "Stänger vägen en stund.",
    };

    public static string Name(Faction faction) => faction == Faction.Torpet ? "Torpet" : "Storgården";

    /// <summary>Raden om hur matchen börjar, i Nytt spel.</summary>
    public static string Describe(MatchStart start) => start == MatchStart.Quick
        ? "Alla får en gård som redan går runt. En match tar ungefär fyrtio minuter."
        : "Från en stuga och två hus. En match tar ungefär en timme.";

    /// <summary>I stället för raderna om starten och snåret, när kartan är ett slagfält.</summary>
    public const string OnTheField = "Den sista som har någon kvar på fältet. Arméerna står uppställda från början, och ingen kan skaffa fler soldater.";

    /// <summary>Samma sak i lobbyn, på en rad.</summary>
    public const string OnTheFieldShort = "Arméerna står uppställda från början. Den sista som har någon kvar på fältet vinner.";

    /// <summary>Raden om datorn på ett slagfält. På Stora slaget står den svåra en halv minut till.</summary>
    public static string OnField(Difficulty difficulty, MapDef map)
    {
        int seconds = GameState.BattleWaitTicks(difficulty, map) / GameState.TicksPerSecond;
        return $"Grannen går till anfall efter ungefär {Hallonkriget.Sim.Handbook.Numbers.HalfMinutes(seconds)} {(seconds % 60 == 0 ? "minuter" : "minut")}.";
    }

    /// <summary>Förbanden som bara det ena lägret har, i raden om arméerna. Den som är ensam skrivs med antalet om de är flera.</summary>
    private static readonly (string Unit, string One, string Several)[] OwnTroops =
    {
        ("honschocktruppen", "chockhöns", "chockhöns"), ("vedkatapulten", "en vedkatapult", "vedkatapulter"), ("angpiskan", "en ångpiska", "ångpiskor"), ("rosa", "en sadlad ko", "sadlade kor"),
        ("flaskkavalleriet", "fläskkavalleri", "fläskkavalleri"), ("cykelkaren", "en cykelkår", "cykelkårer"), ("hoskrindan", "en höskrinda", "höskrindor"), ("traktorn", "en traktor", "traktorer"),
    };

    /// <summary>Vad som skiljer lägrens arméer på ett slagfält, ur kartans fil.</summary>
    public static string OnField(Faction faction, MapDef map)
    {
        var troops = map.Troops.Where(t => t.Start == 0 && t.Faction == faction).ToList();
        var words = OwnTroops.Select(o => (o.One, o.Several, Groups: troops.Count(t => t.Unit == o.Unit))).Where(o => o.Groups > 0)
            .Select(o => o.Groups == 1 || o.One == o.Several ? o.One : $"{NarratorLines.Word(o.Groups)} {o.Several}").ToList();
        return words.Count == 0 ? "" : $"Har {(words.Count == 1 ? words[0] : string.Join(", ", words.SkipLast(1)) + " och " + words[^1])}.";
    }

    /// <summary>Raden om hur matchen går att vinna.</summary>
    public static string Describe(GameData data, VictoryRule victory) => victory == VictoryRule.StoresOnly
        ? "Ta alla grannens förråd."
        : $"Ta grannens förråd, eller {Hold(data)}.";

    public static string Name(SightRule sight) => sight == SightRule.Seen ? "Bara det man ser" : "Allt syns";

    /// <summary>Raden om vad som syns.</summary>
    public static string Describe(SightRule sight) => sight == SightRule.Seen
        ? "Grannens folk och nya hus syns först när någon av oss ser dem."
        : "Hela kartan syns hela tiden.";

    public static string Name(PlaceRule places) => places == PlaceRule.Places ? "Med platser" : "Utan";

    /// <summary>Raden om platserna på kartan. Gängen följer samma val (GameState.HasGang), så de står här också.</summary>
    public static string Describe(PlaceRule places) => places == PlaceRule.Places
        ? "Algot och Holger tar platser på kartan och har sitt gäng med sig från start. De flesta platser ger gården något varje dag."
        : "Det finns inget att ta ute på kartan, och ingen har något gäng.";

    /// <summary>Samma sak i lobbyn, där den ska få plats bredvid raden om sikten.</summary>
    public static string Short(PlaceRule places) => places == PlaceRule.Places ? "Platser att ta, och ett gäng var från start." : "";

    /// <summary>Algot eller Holger.</summary>
    public static string HeroName(GameData data, Faction faction) => data.Units.First(u => u.Hero).NameIn(faction);

    /// <summary>Vad en plats ger, och när: "Ger 3 kaffe klockan 9, men inte på söndagen." shortly: utan raden om fickan, vid musen.</summary>
    public static string Describe(GameData data, PlaceDef place, Faction faction, bool shortly = false)
    {
        string hero = HeroName(data, faction);
        if (place.IsTower) return $"Den som håller det ser långt. Uppe i tornet skjuter {hero} längre.";
        string gives = place.Gift.Length > 0 ? string.Join(" och ", place.Gift.Select(g => PersonTexts.Amount(data.Goods[g.Good], g.Count))) : "alla på gården bättre humör";
        string line = $"Ger {gives} klockan {place.Hour}{(place.ClosedSundays ? ", men inte på söndagen" : "")}.";
        return place.Pocket < 0 || shortly ? line : $"{line} Står {hero} där då blir det något i fickan också.";
    }

    /// <summary>"koka tio burkar sylt och håll snåret i tio minuter".</summary>
    private static string Hold(GameData data) => data.Thicket is { } r ? $"koka {NarratorLines.Word(r.Jars)} burkar sylt och håll snåret i {NarratorLines.Word(r.HoldTicks / (60 * GameState.TicksPerSecond))} minuter" : "";

    /// <summary>Vad som skiljer lägren: bara det som finns i spelet.</summary>
    public static string Describe(Faction faction) => faction == Faction.Torpet
        ? "Börjar med höns, och gör eget kaffe av säd. Har vedkatapult och en sadlad ko."
        : "Börjar med kor, och får kaffe för mjölken. Har fläskkavalleri och traktor.";

    public static string Describe(BuildingDef def) => Lines.GetValueOrDefault(def.Id, "");

    /// <summary>Husen som gör flera saker: början på raden, och vad varje vara heter i den.</summary>
    private static readonly Dictionary<string, (string Start, (string Good, string Name)[] Makes)> ManyThings = new()
    {
        ["akern"] = ("Odlar ", new[] { ("sad", "säd"), ("potatis", "potatis") }),
        ["barplockarstugan"] = ("Plockar ", new[] { ("hallon", "hallon i snåret"), ("kart", "kart under plommonträden") }),
        ["honshuset"] = ("Säd blir ", new[] { ("agg", "ägg"), ("hona", "höns") }),
        ["grisstian"] = ("Föder upp ", new[] { ("gris", "grisar"), ("sugga", "suggor att rida på") }),
        ["koket"] = ("Gör ", new[] { ("pannkakor", "pannkakor"), ("sylt", "sylt av hallon, till pannkakor och bröd") }),
        ["bryggstugan"] = ("Brygger ", new[] { ("svagdricka", "svagdricka av säd, som får folk att arbeta fortare"), ("saft", "saft av hallon, som får dem att gå fortare") }),
        ["ladugarden"] = ("Hö och vatten blir ", new[] { ("mjolk", "mjölk"), ("ko", "en ko att rida på"), ("hast", "en häst till skrindan") }),
        ["uppfinnarverkstan"] = ("Bygger ", new[] { ("vedkatapult", "vedkatapulter"), ("angpiska", "ångpiskor") }),
        ["maskinhallen"] = ("Bygger ", new[] { ("traktor", "traktorer"), ("skrinda", "skrindor") }),
        ["snickarboden"] = ("Gör ", new[] { ("verktyg", "verktyg"), ("rafsa", "räfsor"), ("tralans", "trälansar"), ("slangbella", "slangbellor") }),
    };

    /// <summary>Vad huset gör, utan det som gården inte har nytta av: Torpet gör inga trälansar.</summary>
    public static string Describe(GameData data, BuildingDef def, System.Func<int, bool> isUseful)
    {
        if (!ManyThings.TryGetValue(def.Id, out var line)) return Describe(def);
        var names = line.Makes.Where(m => isUseful(data.GoodIndex(m.Good))).Select(m => m.Name).ToList();
        return names.Count == 0 ? "" : line.Start + (names.Count == 1 ? names[0] : string.Join(", ", names.SkipLast(1)) + " och " + names[^1]) + ".";
    }

    /// <summary>Vad platsen måste ha, eller en tom rad.</summary>
    public static string Needs(BuildingDef def)
    {
        if (def.NextTo is { } next) return $"Ska stå intill {TerrainName(next)}.";
        if (def.Gather is { } g) return $"Behöver {TerrainName(g.Terrain)} inom {g.Radius} rutor.";
        // Receptens egna råvaror, som bärplockarens: räckvidden är densamma, så platserna räknas upp.
        var gathers = def.Recipes.Where(r => r.Gather is not null).Select(r => r.Gather!).ToList();
        if (gathers.Count == 0) return "";
        return $"Behöver {string.Join(" eller ", gathers.Select(x => TerrainName(x.Terrain)))} inom {gathers.Max(x => x.Radius)} rutor.";
    }

    /// <summary>Huset står där det inte finns något att hämta, eller är ställt på en vara som växer någon annanstans.</summary>
    public static string NoneNear(GatherDef g) => $"Behöver {TerrainName(g.Terrain)} inom {g.Radius} rutor";

    /// <summary>Marken går inte att bygga på.</summary>
    public static string InTheWay(Terrain t) => t switch
    {
        Terrain.Stony => "Marken är för stenig. En stenröjare kan röja den.",
        Terrain.Forest => "Skogen står i vägen.",
        Terrain.Meadow => "Det går inte att bygga på ängen.",
        Terrain.Bog => "Myren bär inget hus.",
        Terrain.Water => "Det går inte att bygga i vattnet.",
        Terrain.ScrapHeap => "Skrothögen ligger i vägen.",
        Terrain.RaspberryThicket => "Hallonsnåret är i vägen.",
        Terrain.PlumTree => "Plommonträden står i vägen.",
        Terrain.Road => "Landsvägen ska vara fri.",
        Terrain.Cliff => "Här är berget för brant.",
        _ => "Åkern är i vägen.",
    };

    /// <summary>Var något hamnar som inte står på gläntan.</summary>
    public static string Where(Terrain t) => t switch
    {
        Terrain.Stony => "på den steniga marken",
        Terrain.Forest => "i skogen",
        Terrain.Meadow => "på ängen",
        Terrain.Bog => "på myren",
        Terrain.ScrapHeap => "i skrothögen",
        Terrain.RaspberryThicket => "i hallonsnåret",
        Terrain.PlumTree => "bland plommonträden",
        _ => "på åkern",
    };

    private static string TerrainName(Terrain t) => t switch
    {
        Terrain.Clearing => "glänta",
        Terrain.Stony => "stenig mark",
        Terrain.Forest => "granskog",
        Terrain.Meadow => "äng",
        Terrain.Bog => "myr",
        Terrain.Water => "vatten",
        Terrain.ScrapHeap => "en skrothög",
        Terrain.RaspberryThicket => "hallonsnår",
        Terrain.PlumTree => "plommonträd",
        Terrain.Road => "landsvägen",
        Terrain.Cliff => "en brant",
        _ => "åker",
    };

    /// <summary>Vad enheten heter på gården: samma räfsa är Räfsbrigaden på Storgården och Krattkompaniet på Torpet.</summary>
    public static string UnitName(UnitDef unit, Faction faction) => unit.NameIn(faction);

    /// <summary>Vad enheten är bra på, och vad den ska akta sig för. Texten står i data/units.json, en per gård.</summary>
    public static string Describe(UnitDef unit, Faction faction) => unit.LookOf(faction).Line +
        (unit.Gang ? " Tar inga hus, och hindrar ingen från att ta ett." : unit.Household ? " Tar inga av grannens hus." : unit.TakesHouses || unit.Fixed is not null ? "" : " Skrämmer ut folk, men kan inte ta hus.");

    /// <summary>Hur stark enheten är. Mood är humöret i den här matchen (<see cref="GameState.OnField"/>), utan det är det gårdens.</summary>
    public static string Strength(UnitDef u, int? mood = null) => u.Server ? "" :
        $"Anfall {u.Attack}, försvar {u.Defence}, humör {mood ?? u.Mood}." + (u.IsRanged ? $" Räckvidd {u.Range} rutor." : "");

    /// <summary>"Bagaren", "Kokerskan", "Smeden".</summary>
    public static string Definite(string name) => name + (name[^1] is 'a' or 'e' ? "n" : "en");

    /// <summary>Husen i en rad som lägret kan bygga.</summary>
    public static IEnumerable<BuildingDef> Buildable(GameData data, string[] row, Faction faction) =>
        row.Select(data.Building).Where(d => d.Buildable && d.AllowedFor(faction));

    /// <summary>
    /// Yrkena under samma rubriker som husen i byggfliken, så att man letar på samma ställe i båda. De tre utan egen syssla i
    /// ett hus står allra först: bäraren, hantlangaren och rekryten är de man lär upp flest av.
    /// </summary>
    public static List<(string Name, List<ProfessionDef> Professions)> ProfessionGroups(GameData data, Faction faction)
    {
        var groups = new List<(string Name, List<ProfessionDef> Professions)>();
        foreach (var (name, houses) in BuildingGroups)
        {
            var list = new List<ProfessionDef>();
            if (groups.Count == 0) list.AddRange(data.Professions.Where(p => p.Role != PersonRole.Worker));
            foreach (var def in Buildable(data, houses, faction))
                if (def.Worker is { } w && data.Professions[data.ProfessionIndex(w)] is var p && !list.Contains(p) && !groups.Any(g => g.Professions.Contains(p))) list.Add(p);
            if (list.Count > 0) groups.Add((name, list));
        }
        return groups;
    }

    /// <summary>Kan varan komma till den här gården? Det andra lägrets maskiner och bensin visas inte.</summary>
    public static bool IsUseful(GameData data, int good, Faction faction)
    {
        bool made = data.Buildings.Any(b => b.AllowedFor(faction) &&
            b.Recipes.Any(r => AllowedFor(r, faction) && r.Out.Any(a => a.Good == good)));
        bool wanted = data.Buildings.Any(b => b.AllowedFor(faction) &&
            (UsesGood(data, b, good, faction) || b.Cost.Any(c => c.Good == good)));
        return made && wanted;
    }

    /// <summary>Tar huset emot varan: i ett recept, på bordet, i logen eller som betalning för utbildning?</summary>
    public static bool UsesGood(GameData data, BuildingDef def, int good, Faction faction) =>
        def.AcceptsFor(faction).Contains(good) || def.Recipes.Any(r => AllowedFor(r, faction) && r.In.Any(a => a.Good == good)) || SchoolGoods(data, def).Contains(good);

    /// <summary>Kaffet, surrogatet och verktyget som Lillstugan tar emot.</summary>
    private static IEnumerable<int> SchoolGoods(GameData data, BuildingDef def) => def.School is not { } school
        ? Enumerable.Empty<int>()
        : school.Pay.SelectMany(p => p).Select(a => a.Good).Concat(data.Professions.Where(p => p.Tool >= 0).Select(p => p.Tool)).Distinct();

    /// <summary>Varorna ett färdigt hus har plats för i inlagret, i varornas ordning.</summary>
    public static List<int> Inputs(GameData data, Building b, Faction faction)
    {
        var list = new List<int>();
        for (int g = 0; g < data.Goods.Count; g++)
            if (UsesGood(data, b.Def, g, faction)) list.Add(g);
        return list;
    }

    public static bool AllowedFor(Recipe r, Faction faction) => r.Faction switch
    {
        FactionRule.Torpet => faction == Faction.Torpet,
        FactionRule.Storgarden => faction == Faction.Storgarden,
        _ => true,
    };

    /// <summary>"Tisdag 14:10", av GameState.Clock.</summary>
    public static string Clock(int clock)
    {
        string[] days = { "Måndag", "Tisdag", "Onsdag", "Torsdag", "Fredag", "Lördag", "Söndag" };
        int minutes = GameClock.MinuteOfDay(clock);
        return $"{days[GameClock.Weekday(clock)]} {minutes / 60:00}:{minutes % 60:00}";
    }

    /// <summary>"tis 14:10".</summary>
    public static string ShortClock(int clock)
    {
        var parts = Clock(clock).Split(' ');
        return $"{parts[0][..3].ToLowerInvariant()} {parts[1]}";
    }
}
