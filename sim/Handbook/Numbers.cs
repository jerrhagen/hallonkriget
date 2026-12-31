using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.Json;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Map;

namespace Hallonkriget.Sim.Handbook;

/// <summary>
/// Talen i handbokens texter. En text säger var talet står och inte vad det är, så att den stämmer också när datan har ändrats:
///
///     {units.rafsbrigaden.attack}          talet i data/units.json, med siffror
///     {ord:units.rules.sight}              med bokstäver: sex. {Ord:...} med stor bokstav först
///     {en:...}                             som ord, men en i stället för ett
///     {ordning:units.gubben.hit_one_in}    tredje
///     {minuter:food.mood.rest_seconds}     sekunder som minuter. Går att sätta ihop: {ord:minuter:...}
///     {halvminuter:regel.slagfalt_svar}    sekunder som minuter med bokstäver, på en halv när: två och en halv
///     {regel.stig_folk}, {antal.kartor}    tal som står i koden, se <see cref="Rule"/>
///     {byggtid.boden}, {sangar.boden}      sekunder att bygga och sängar, också när datan inte säger något om dem
///     {slag.rafsbrigaden.hogaffelgardet}   så många slag tar det för den första att få den andra att ge upp
///     {=1889}                              ett tal som inte finns i spelet
///
/// Först på en rad i ett avsnitt: {finns:gubbarna.skolklockan} tar bort raden så länge det den handlar om är avstängt i datan
/// ("off": true), se <see cref="InPlay"/>.
///
/// Vägen in i en fil är nycklarna i ordning. I en lista letar den efter den som har id:t (eller good, eller buy), och ett
/// tal är platsen i listan. Överst i filen räcker id:t: units.rafsbrigaden, buildings.boden.
/// </summary>
public sealed class Numbers
{
    /// <summary>Filerna som texterna får hämta tal ur.</summary>
    public static readonly string[] Files = { "goods", "buildings", "food", "trade", "units", "professions", "humor", "snabbstart", "start", "snaret", "sikt", "platser", "gubbarna" };

    private static readonly string[] Words =
    {
        "noll", "ett", "två", "tre", "fyra", "fem", "sex", "sju", "åtta", "nio", "tio", "elva", "tolv", "tretton", "fjorton",
        "femton", "sexton", "sjutton", "arton", "nitton", "tjugo",
    };

    private static readonly string[] Ordinals =
    {
        "", "första", "andra", "tredje", "fjärde", "femte", "sjätte", "sjunde", "åttonde", "nionde", "tionde", "elfte", "tolfte",
    };

    private readonly List<(string Name, JsonElement Root)> _files = new();
    private readonly GameData _data;
    private readonly int _maps;

    public Numbers(GameData data, Func<string, string> readFile, int maps)
    {
        _data = data;
        _maps = maps;
        foreach (string name in Files)
        {
            using var doc = JsonDocument.Parse(readFile(name + ".json"));
            _files.Add((name, doc.RootElement.Clone()));
        }
    }

    /// <summary>
    /// Texten med talen på plats. mark får vägen och talet och svarar med det som ska stå där: handboken märker upp varje tal så
    /// att det går att kontrollera. Kastar GameDataException när en väg inte leder till ett tal.
    /// </summary>
    public string Fill(string text, Func<string, string, string>? mark = null)
    {
        if (!text.Contains('{')) return text;
        var sb = new StringBuilder(text.Length);
        int at = 0;
        while (at < text.Length)
        {
            int open = text.IndexOf('{', at);
            if (open < 0) { sb.Append(text, at, text.Length - at); break; }
            int close = text.IndexOf('}', open);
            if (close < 0) throw new GameDataException($"handboken: klammern stängs inte i \"{text}\"");
            sb.Append(text, at, open - at);
            string inside = text.Substring(open + 1, close - open - 1);
            string value = Resolve(inside);
            sb.Append(mark is null || inside.StartsWith('=') ? value : mark(inside, value));
            at = close + 1;
        }
        return sb.ToString();
    }

    /// <summary>
    /// Raden utan sitt villkor, eller null när allt den handlar om är avstängt: "{finns:gubbarna.smallare}- En påse smällare". Med komma
    /// mellan flera räcker det att en av dem finns. Då kan texten skrivas innan regeln är byggd, och kommer fram av sig själv.
    /// </summary>
    public string? InPlay(string line)
    {
        const string start = "{finns:";
        if (!line.StartsWith(start, StringComparison.Ordinal)) return line;
        int close = line.IndexOf('}');
        if (close < 0) throw new GameDataException($"handboken: klammern stängs inte i \"{line}\"");
        bool any = false;
        foreach (string path in line[start.Length..close].Split(','))
        {
            if (At(path) is not { ValueKind: JsonValueKind.Object } thing) throw new GameDataException($"handboken: {path} finns inte i datan");
            any |= !(thing.TryGetProperty("off", out var off) && off.ValueKind == JsonValueKind.True);
        }
        return any ? line[(close + 1)..] : null;
    }

    /// <summary>Det som står mellan klamrarna: format åtskilda med kolon och sist vägen.</summary>
    public string Resolve(string expression)
    {
        int colon = expression.LastIndexOf(':');
        string path = colon < 0 ? expression : expression[(colon + 1)..];
        if (path.StartsWith('=') && colon < 0) return path[1..];
        int value = Lookup(path);
        string result = Digits(value);
        for (int end = colon; end >= 0;)
        {
            int start = expression.LastIndexOf(':', end > 0 ? end - 1 : 0);
            if (start == end) start = -1;
            string format = expression.Substring(start + 1, end - start - 1);
            end = start;
            switch (format)
            {
                case "minuter":
                    if (value % 60 != 0) throw new GameDataException($"handboken: {path} är {value} sekunder, inte hela minuter");
                    value /= 60;
                    result = Digits(value);
                    break;
                case "halvminuter":
                    if (value % 30 != 0) throw new GameDataException($"handboken: {path} är {value} sekunder, inte hela halvminuter");
                    result = HalfMinutes(value);
                    break;
                case "ord": result = Word(value); break;
                case "Ord": result = Capital(Word(value)); break;
                case "en": result = value == 1 ? "en" : Word(value); break;
                case "ordning": result = value > 0 && value < Ordinals.Length ? Ordinals[value] : $"{Digits(value)}:e"; break;
                default: throw new GameDataException($"handboken: okänt format {format} i {{{expression}}}");
            }
        }
        return result;
    }

    /// <summary>Talet med bokstäver till och med tjugo, och de jämna tiotalen. Annars siffror.</summary>
    public static string Word(int n) => n switch
    {
        >= 0 and <= 20 => Words[n],
        30 => "trettio",
        40 => "fyrtio",
        50 => "femtio",
        60 => "sextio",
        100 => "hundra",
        _ => Digits(n),
    };

    /// <summary>Sekunder som minuter, på en halv när: tre, två och en halv.</summary>
    public static string HalfMinutes(int seconds) => seconds % 60 == 0 ? Word(seconds / 60) : $"{Word(seconds / 60)} och en halv";

    private static string Capital(string s) => char.ToUpper(s[0], CultureInfo.InvariantCulture) + s[1..];

    private static string Digits(int n) => n.ToString(CultureInfo.InvariantCulture);

    /// <summary>Talet på en väg, till exempel buildings.boden.cost.brador.</summary>
    public int Lookup(string path) => Find(path) ?? throw new GameDataException($"handboken: {path} leder inte till ett heltal");

    /// <summary>Som Lookup, men null när vägen inte leder till ett heltal.</summary>
    public int? Find(string path)
    {
        var keys = path.Split('.');
        if (keys[0] is "regel" or "antal")
            return Rule(path);
        // Byggtiden står bara i datan när huset har en egen, och slagen räknas ut.
        if (keys[0] == "byggtid" && keys.Length == 2) return _data.Building(keys[1]).BuildTicks / GameState.TicksPerSecond;
        if (keys[0] == "sangar" && keys.Length == 2) return _data.Building(keys[1]).Beds;
        if (keys[0] == "slag" && keys.Length == 3) return Links.StrikesToBeat(_data.Unit(keys[1]), _data.Unit(keys[2]));
        return At(path) is { ValueKind: JsonValueKind.Number } at && at.TryGetInt32(out int n) ? n : null;
    }

    /// <summary>Det som ligger på vägen, eller null.</summary>
    private JsonElement? At(string path)
    {
        var keys = path.Split('.');
        foreach (var (name, root) in _files)
        {
            if (name != keys[0]) continue;
            var at = root;
            for (int i = 1; i < keys.Length; i++)
            {
                if (Step(at, keys[i], top: i == 1) is not { } next) return null;
                at = next;
            }
            return at;
        }
        return null;
    }

    private static JsonElement? Step(JsonElement at, string key, bool top)
    {
        if (at.ValueKind == JsonValueKind.Array)
        {
            if (int.TryParse(key, NumberStyles.None, CultureInfo.InvariantCulture, out int index)) return index < at.GetArrayLength() ? at[index] : null;
            foreach (var e in at.EnumerateArray())
                if (e.ValueKind == JsonValueKind.Object && (Is(e, "id", key) || Is(e, "good", key) || Is(e, "buy", key))) return e;
            return null;
        }
        if (at.ValueKind != JsonValueKind.Object) return null;
        if (at.TryGetProperty(key, out var value)) return value;
        if (!top) return null;
        foreach (var p in at.EnumerateObject())
            if (p.Value.ValueKind == JsonValueKind.Array && Step(p.Value, key, top: false) is { } found) return found;
        return null;
    }

    private static bool Is(JsonElement e, string property, string value) =>
        e.TryGetProperty(property, out var p) && p.ValueKind == JsonValueKind.String && p.GetString() == value;

    /// <summary>De tal som står i koden och inte i datan, och sådant som räknas ut.</summary>
    private int? Rule(string path) => path switch
    {
        "regel.stig_sekunder" => GameState.TreadTicks / GameState.TicksPerSecond,
        "regel.stig_folk" => GameState.PeoplePerPathTile,
        "regel.jamning_hogst" => GameState.MaxGroundTicks / GameState.TicksPerSecond,
        "regel.inlager" => Building.StockLimit,
        "regel.sang" => UsualBeds(),
        "regel.riv_sekunder" => GameState.DemolishTicks / GameState.TicksPerSecond,
        "regel.fallor" => GameState.MaxTraps,
        "regel.falla_skada" => GameState.TrapDamage,
        "regel.forsvar" => GameState.CaptureRadius,
        "regel.mejeribilen" => GameClock.DairyHour,
        "regel.start_klockan" => GameClock.StartHour,
        "regel.granar" => GameMap.TreesPerTile,
        "regel.vecka_minuter" => GameClock.WeekTicks / (60 * GameState.TicksPerSecond),
        "regel.slag_trott" => Links.StrikesToBeat(_data.Unit("rafsbrigaden"), _data.Unit("rafsbrigaden"), _data.Combat.SoldierEatAt),
        "regel.forsta_hungriga" => FirstHungryMinute(),
        "regel.dragspelet_fortare" => (Find("gubbarna.dragspelet.speed_percent") ?? 100) - 100,
        "regel.slagfalt_latt" => GameState.BattleWaitTicks(Difficulty.Easy) / GameState.TicksPerSecond,
        "regel.slagfalt_normal" => GameState.BattleWaitTicks(Difficulty.Normal) / GameState.TicksPerSecond,
        "regel.slagfalt_svar" => GameState.BattleWaitTicks(Difficulty.Hard) / GameState.TicksPerSecond,
        "regel.slagfalt_svar_nara" => GameState.HardWaitWhenClose / GameState.TicksPerSecond,
        "regel.slagfalt_ork" => _data.Battlefield.MoodPercent % 100 == 0 ? _data.Battlefield.MoodPercent / 100
            : throw new GameDataException($"handboken: mood_percent i slagfalt.json är {_data.Battlefield.MoodPercent}, inte hela gånger"),
        "antal.hus" => CountHouses(),
        "antal.varor" => _data.Goods.Count,
        "antal.yrken" => _data.Professions.Count,
        "antal.kartor" => _maps,
        "antal.uppdrag" => _data.Campaign.Missions.Count,
        _ => null,
    };

    /// <summary>Minuten då den hungrigaste i startfolket går för att äta. Var och en börjar lite hungrigare än den före.</summary>
    private int FirstHungryMinute()
    {
        int people = 0;
        foreach (var b in _data.Buildings)
        {
            int n = 0;
            foreach (var p in b.StartPeople) n += p.Count;
            if (n > people) people = n;
        }
        int points = _data.Mood.Max - _data.Mood.StartSpread * (people - 1) - _data.Mood.EatAt;
        int minute = 60 * GameState.TicksPerSecond;
        return (points * _data.Mood.TicksPerPoint + minute / 2) / minute;
    }

    /// <summary>Så många sängar som de flesta hus har.</summary>
    private int UsualBeds()
    {
        int best = 0, most = 0;
        foreach (var b in _data.Buildings)
        {
            int same = 0;
            foreach (var other in _data.Buildings) if (other.Beds == b.Beds) same++;
            if (same > most) (most, best) = (same, b.Beds);
        }
        return best;
    }

    /// <summary>Husen, utan gärdsgård och staket, och med stugan och mangårdsbyggnaden som ett.</summary>
    private int CountHouses()
    {
        int n = 0, homes = 0;
        foreach (var b in _data.Buildings)
            if (b.IsWall) continue;
            else if (b.Buildable) n++;
            else homes = 1;
        return n + homes;
    }
}
