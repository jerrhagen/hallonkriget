using System.Text.Json;
using System.Text.RegularExpressions;
using Hallonkriget.Sim.Handbook;
using Xunit.Abstractions;

namespace Hallonkriget.Sim.Tests.Handbook;

/// <summary>
/// Det tryckta häftet, docs/handbok/hallonkriget-handbok.html, mot filerna i data/. Varje tal i häftet är märkt med data-tal och
/// vägen till talet, och varje pil i kedjorna med data-kedja. Testerna läser json-filerna själva och går inte genom sim/Handbook,
/// så ett fel där syns också.
///
/// Häftet bär en stämpel av innehållet det byggdes med. Har datan ändrats sedan dess är siffrorna gamla utan att något är fel i
/// koden. Då säger testerna till och gör inget mer, för den som ändrar en siffra i data/ ska inte behöva kunna sätta ett häfte.
/// tools/exportera.py säger också till, så att ett gammalt häfte inte följer med spelet.
/// </summary>
public class BookletTests
{
    private readonly ITestOutputHelper _out;

    public BookletTests(ITestOutputHelper output) => _out = output;

    private static readonly string Html = File.ReadAllText(Path.Combine(ArchitectureTests.RepoRoot(), "docs", "handbok", "hallonkriget-handbok.html"));

    private static readonly Dictionary<string, JsonElement> Files = new[] { "buildings", "units", "food", "trade", "humor", "professions", "goods", "snabbstart", "start", "snaret", "sikt", "platser", "gubbarna" }
        .ToDictionary(f => f, f => JsonDocument.Parse(TestData.Read(f + ".json")).RootElement);

    private static readonly string[] Words =
        "noll ett två tre fyra fem sex sju åtta nio tio elva tolv tretton fjorton femton sexton sjutton arton nitton tjugo".Split(' ');
    private static readonly string[] Orders =
        "nollte första andra tredje fjärde femte sjätte sjunde åttonde nionde tionde elfte tolfte".Split(' ');

    [Fact]
    public void EveryNumberInTheBookletIsTheOneInTheData()
    {
        if (IsOld()) return;
        var wrong = new List<string>();
        int checkedHere = 0;
        foreach (Match m in Regex.Matches(Html, "data-tal=\"([^\"]+)\">([^<]*)<"))
        {
            string[] forms = m.Groups[1].Value.Split(':');
            string text = m.Groups[2].Value.ToLowerInvariant();
            if (Expected(forms[^1]) is not { } expected) continue;   // en regel som står i koden, se Numbers.Rule
            checkedHere++;
            if (forms.Contains("minuter")) expected /= 60;
            string right = forms[0] switch
            {
                "ord" or "Ord" => Words[expected],
                "en" => expected == 1 ? "en" : Words[expected],
                "ordning" => Orders[expected],
                _ => expected.ToString(),
            };
            if (text != right) wrong.Add($"{m.Groups[1].Value}: \"{text}\" i häftet, {right} i data/");
        }
        Assert.True(wrong.Count == 0, "Fel siffror i häftet:\n" + string.Join("\n", wrong));
        Assert.True(checkedHere > 450, $"Bara {checkedHere} tal gick att jämföra. Har märkningen ändrats i art/handbok/hafte.py?");
        _out.WriteLine($"{checkedHere} tal jämförda.");
    }

    [Fact]
    public void TheBookletHasTheNamesAndStoriesOfBothArmies()
    {
        if (IsOld()) return;
        var off = Files["units"].GetProperty("units").EnumerateArray().Where(IsOff).Select(u => u.GetProperty("id").GetString()).ToHashSet();
        string text = System.Net.WebUtility.HtmlDecode(Html);
        var missing = new List<string>();
        int looked = 0;
        foreach (var camp in Files["units"].GetProperty("camps").EnumerateObject())
            foreach (var unit in camp.Value.EnumerateObject())
                foreach (string field in new[] { "name", "story" })
                {
                    if (!unit.Value.TryGetProperty(field, out var value)) continue;
                    looked++;
                    // Ett kort namn som Rosa kan stå i filen av andra skäl. Berättelsen gör det inte.
                    if (field == "name" && off.Contains(unit.Name)) continue;
                    if (text.Contains(value.GetString()!) == off.Contains(unit.Name)) missing.Add($"{camp.Name}, {unit.Name}: {value.GetString()}");
                }
        Assert.True(missing.Count == 0, "Fattas i häftet, eller står där fast enheten är avstängd:\n" + string.Join("\n", missing));
        Assert.True(looked > 20);
    }

    [Fact]
    public void EveryArrowInTheChainsIsARecipe()
    {
        if (IsOld()) return;
        var wrong = new List<string>();
        var arrows = Regex.Matches(Html, "data-kedja=\"(\\w+)\\.(\\w+)&gt;(\\w+)\\.(\\w+):(\\d+)\"");
        foreach (Match m in arrows)
        {
            string from = m.Groups[1].Value, good = m.Groups[2].Value, to = m.Groups[3].Value, made = m.Groups[4].Value;
            int count = int.Parse(m.Groups[5].Value);
            if (!Recipes(from).Any(r => r.Out.ContainsKey(good))) wrong.Add($"{from} gör inte {good}");
            if (to == "enhet")
            {
                var unit = Id(Files["units"].GetProperty("units"), made)!.Value;
                bool wears = unit.TryGetProperty("gear", out var gear) && gear.TryGetProperty(good, out var n) && n.GetInt32() == count;
                bool shoots = unit.TryGetProperty("ammo", out var ammo) && ammo.GetProperty("good").GetString() == good;
                if (!wears && !shoots) wrong.Add($"{made} behöver inte {count} {good}");
            }
            else if (!Recipes(to).Any(r => r.Out.ContainsKey(made) && r.In.GetValueOrDefault(good) == count)) wrong.Add($"{to} gör inte {made} av {count} {good}");
        }
        Assert.True(wrong.Count == 0, "Fel i häftets kedjor:\n" + string.Join("\n", wrong));
        Assert.True(arrows.Count > 60, $"Bara {arrows.Count} pilar hittades.");
        _out.WriteLine($"{arrows.Count} pilar jämförda.");
    }

    /// <summary>Ett nytt avsnitt i data/handboken.json syns av sig självt i Gårdsboken, men i häftet behöver det en sida i art/handbok/hafte.py.</summary>
    [Fact]
    public void EveryChapterAndGestureIsInTheBooklet()
    {
        if (IsOld()) return;
        static string Plain(string text) => Regex.Replace(System.Net.WebUtility.HtmlDecode(Regex.Replace(text, "<[^>]*>", "")), @"\s+", " ");
        string text = Plain(Html[Html.IndexOf("<body>", StringComparison.Ordinal)..]);
        // En sida kan klara sig utan underrubrikerna, och punkterna om hur jämna kartorna är står i en tabell.
        var missing = BookTests.Book.Chapters.SelectMany(c => c.Lines.Append(c.Title).Append(c.Lead)).Where(l => !l.StartsWith("# ") && !l.Contains("med snabbstart"))
            .Select(l => l.StartsWith("- ") ? l[2..] : l)
            .Concat(BookTests.Book.Gestures.Concat(BookTests.Book.Keys).SelectMany(g => g.Lines).SelectMany(l => new[] { l.Key, l.Text })).Where(l => !text.Contains(Plain(l))).ToList();
        Assert.True(missing.Count == 0, "Står inte i häftet:\n" + string.Join("\n", missing));
    }

    /// <summary>Häftet trycks fyra sidor på varje ark. Annars blir det tomma sidor i slutet.</summary>
    [Fact]
    public void TheBookletFillsItsSheets() => Assert.Equal(0, Regex.Matches(Html, "<section class=\"sida").Count % 4);

    /// <summary>Allt som går in i och kommer ut ur ett hus står i häftet, och allt det kostar.</summary>
    [Fact]
    public void EveryRecipeAndCostIsInTheBooklet()
    {
        if (IsOld()) return;
        var marked = Regex.Matches(Html, "data-tal=\"([^\"]+)\"").Select(m => m.Groups[1].Value).ToHashSet();
        var missing = new List<string>();
        void Need(string path) { if (!marked.Contains(path)) missing.Add(path); }
        foreach (var b in InPlay(Files["buildings"].GetProperty("buildings")))
        {
            string id = b.GetProperty("id").GetString()!;
            if (b.TryGetProperty("cost", out var cost)) foreach (var c in cost.EnumerateObject()) Need($"buildings.{id}.cost.{c.Name}");
            if (!b.TryGetProperty("recipes", out var recipes)) continue;
            for (int i = 0; i < recipes.GetArrayLength(); i++)
                foreach (string side in IsOff(recipes[i]) ? Array.Empty<string>() : new[] { "in", "out" })
                    if (recipes[i].TryGetProperty(side, out var goods)) foreach (var g in goods.EnumerateObject()) Need($"buildings.{id}.recipes.{i}.{side}.{g.Name}");
        }
        foreach (var u in InPlay(Files["units"].GetProperty("units")))
            if (u.TryGetProperty("gear", out var gear)) foreach (var g in gear.EnumerateObject()) Need($"units.{u.GetProperty("id").GetString()}.gear.{g.Name}");
        foreach (var o in InPlay(Files["trade"].GetProperty("offers")))
            for (int i = 0; i < o.GetProperty("pay").GetArrayLength(); i++)
                foreach (var g in o.GetProperty("pay")[i].EnumerateObject()) Need($"trade.{o.GetProperty("buy").GetString()}.pay.{i}.{g.Name}");
        Assert.True(missing.Count == 0, "Står inte i häftet: " + string.Join(", ", missing));
    }

    /// <summary>Det som är avstängt i datan ("off": true) finns inte i spelet, och ska inte stå i häftet.</summary>
    private static bool IsOff(JsonElement e) => e.TryGetProperty("off", out var off) && off.GetBoolean();
    private static IEnumerable<JsonElement> InPlay(JsonElement list) => list.EnumerateArray().Where(e => !IsOff(e));

    private bool IsOld()
    {
        string now = BookJson.Stamp(BookJson.Write(TestData.Game, TestData.Read));
        string then = Regex.Match(Html[..2000], "<meta name=\"stampel\" content=\"(\\w+)\">").Groups[1].Value;
        Assert.NotEqual("", then);
        if (now == then) return false;
        _out.WriteLine("Häftet i docs/handbok är byggt av äldre data. Kör python tools/handbok.py.");
        return true;
    }

    /// <summary>Talet på vägen, läst direkt ur json-filen, eller null när det är en regel i koden.</summary>
    private static int? Expected(string path)
    {
        string[] k = path.Split('.');
        if (k[0] is "regel" or "antal") return null;
        if (k[0] == "slag") return Strikes(k[1], k[2]);
        if (k[0] == "sangar") return Id(Files["buildings"].GetProperty("buildings"), k[1])!.Value.TryGetProperty("beds", out var beds) ? beds.GetInt32() : 1;
        if (k[0] == "byggtid")
        {
            var b = Id(Files["buildings"].GetProperty("buildings"), k[1])!.Value;
            if (b.TryGetProperty("build_seconds", out var s)) return s.GetInt32();
            return b.GetProperty("size")[0].GetInt32() switch { 1 => 60, 2 => 90, _ => 120 };
        }
        var at = Files[k[0]];
        for (int i = 1; i < k.Length; i++)
        {
            if (at.ValueKind == JsonValueKind.Array) at = int.TryParse(k[i], out int n) ? at[n] : Id(at, k[i])!.Value;
            else if (at.TryGetProperty(k[i], out var next)) at = next;
            else if (i == 1 && at.EnumerateObject().Where(p => p.Value.ValueKind == JsonValueKind.Array && p.Value.EnumerateArray().All(e => e.ValueKind == JsonValueKind.Object))
                .Select(p => Id(p.Value, k[i])).FirstOrDefault(e => e is not null) is { } item) at = item;
            else throw new Xunit.Sdk.XunitException($"{path} finns inte i data/");
        }
        return at.GetInt32();
    }

    private static JsonElement? Id(JsonElement list, string id)
    {
        foreach (var e in list.EnumerateArray())
            foreach (string key in new[] { "id", "good", "buy" })
                if (e.TryGetProperty(key, out var v) && v.ValueKind == JsonValueKind.String && v.GetString() == id) return e;
        return null;
    }

    /// <summary>Anfall minus försvar, minst ett, tills humöret är slut. Salthagelbössan räcker med en träff, utom mot den andra gubben.</summary>
    private static int Strikes(string attacker, string defender)
    {
        var a = Id(Files["units"].GetProperty("units"), attacker)!.Value;
        var d = Id(Files["units"].GetProperty("units"), defender)!.Value;
        bool gun = a.TryGetProperty("hit_one_in", out _);
        if (gun && !d.TryGetProperty("hero", out _)) return 1;
        int per = gun ? a.GetProperty("hero_hit").GetInt32() : Math.Max(1, a.GetProperty("attack").GetInt32() - d.GetProperty("defence").GetInt32());
        return (d.GetProperty("mood").GetInt32() + per - 1) / per;
    }

    private sealed record Made(Dictionary<string, int> In, Dictionary<string, int> Out);

    /// <summary>Det huset gör enligt buildings.json, och lanthandelns byten enligt trade.json.</summary>
    private static IEnumerable<Made> Recipes(string house)
    {
        static Dictionary<string, int> Goods(JsonElement e) => e.EnumerateObject().ToDictionary(p => p.Name, p => p.Value.GetInt32());
        if (house == "lanthandeln")
        {
            foreach (var o in Files["trade"].GetProperty("offers").EnumerateArray())
                foreach (var pay in o.GetProperty("pay").EnumerateArray()) yield return new Made(Goods(pay), new() { [o.GetProperty("buy").GetString()!] = 1 });
            yield break;
        }
        foreach (var r in Id(Files["buildings"].GetProperty("buildings"), house)!.Value.GetProperty("recipes").EnumerateArray())
            yield return new Made(r.TryGetProperty("in", out var i) ? Goods(i) : new(), Goods(r.GetProperty("out")));
    }
}
