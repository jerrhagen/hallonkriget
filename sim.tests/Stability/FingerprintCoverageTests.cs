using System.Collections.Concurrent;
using System.Text.Json.Nodes;
using Hallonkriget.Sim.Campaign;
using Hallonkriget.Sim.Data;
using Xunit.Abstractions;

namespace Hallonkriget.Sim.Tests.Stability;

/// <summary>
/// Speldatans kontrollsumma täcker hela speldatan. Två datorer i ett nätspel jämför GameData.Fingerprint innan de börjar, och
/// en sparfil laddas bara med den speldata den sparades med. Ett tal i en datafil som styr spelet men inte står i summan
/// ger två spel som går isär utan att någon har fått veta varför. Här ändras varje tal, varje ja eller nej och varje lista i
/// datafilerna, ett i taget. Då ska datan antingen vägras eller få en annan kontrollsumma.
/// </summary>
[Collection(HeavyTests.Name)]
public class FingerprintCoverageTests(ITestOutputHelper output)
{
    private static readonly string[] Files =
    {
        "goods.json", "buildings.json", "food.json", "professions.json", "trade.json", "units.json", "ai/dator.json", "snabbstart.json", "start.json", "snaret.json", "humor.json", "gubbarna.json",
    };

    /// <summary>Det som inte styr spelet, och varför. Nyckeln är filen och vägen i den, med [] för platsen i en lista.</summary>
    private static readonly Dictionary<string, string> NotRules = new()
    {
        ["professions.json: professions[].many"] = "yrkets namn när de är flera",
    };

    private static GameData Parse(Func<string, string> read) => GameData.Parse(read(Files[0]), read(Files[1]), read(Files[2]), read(Files[3]), read(Files[4]), read(Files[5]),
        read(Files[6]), read(Files[7]), read(Files[8]), read(Files[9]), read(Files[10]), heroesJson: read(Files[11]));

    [Fact]
    public void EveryNumberInTheDataChangesTheFingerprint()
    {
        var texts = Files.ToDictionary(f => f, f => TestData.Read(f));
        Assert.Equal(TestData.Game.Fingerprint, Parse(f => texts[f]).Fingerprint);
        // Gänget finns bara i en match med platser, och dess tal prövas i EveryNumberAboutTheGang.
        texts["units.json"] = Units(u => u["gang"] is null);
        Check(Files, texts, read => Parse(read).Fingerprint, NotRules);
    }

    /// <summary>units.json med bara de enheter som which svarar ja på.</summary>
    private static string Units(Func<JsonNode, bool> which)
    {
        var root = JsonNode.Parse(TestData.Read("units.json"))!;
        var units = root["units"]!.AsArray();
        for (int i = units.Count - 1; i >= 0; i--)
            if (!which(units[i]!)) units.RemoveAt(i);
        // Namnen på gårdarna är inte regler, och de får inte nämna en enhet som inte finns.
        root.AsObject().Remove("camps");
        return root.ToJsonString();
    }

    /// <summary>Gängets tal står i summan för en match med platser, och bara där: utan platser är matchen densamma vad som än står där.</summary>
    [Fact]
    public void EveryNumberAboutTheGangChangesThePlacesFingerprint()
    {
        var other = Files.ToDictionary(f => f, f => TestData.Read(f));
        var files = new[] { "gang.json" };
        var whole = JsonNode.Parse(other["units.json"])!;
        int at = whole["units"]!.AsArray().Count - 1;
        var texts = new Dictionary<string, string> { [files[0]] = whole["units"]![at]!.ToJsonString() };
        GameData With(string gang)
        {
            var root = JsonNode.Parse(other["units.json"])!;
            root["units"]![at] = JsonNode.Parse(gang);
            string units = root.ToJsonString();
            string Read(string f) => f == "units.json" ? units : other[f];
            return GameData.Parse(Read(Files[0]), Read(Files[1]), Read(Files[2]), Read(Files[3]), Read(Files[4]), units, Read(Files[6]), Read(Files[7]), Read(Files[8]), Read(Files[9]), Read(Files[10]),
                heroesJson: Read(Files[11]), placesJson: TestData.Read("platser.json"));
        }
        ulong plain = TestData.Game.Fingerprint;
        Check(files, texts, read =>
        {
            var data = With(read(files[0]));
            if (data.Units[^1].Gang) Assert.Equal(plain, data.Fingerprint);
            return data.FingerprintFor(null, SightRule.All, PlaceRule.Places);
        }, new Dictionary<string, string>());
    }

    /// <summary>
    /// Platsernas tal står i summan för en match med platser. Allt läses, också det som är avstängt, så att en plats som nämner en
    /// avstängd sak i fickan prövas mot de andra. Gubbarnas egna tal prövas i EveryNumberInTheData.
    /// </summary>
    [Fact]
    public void EveryNumberAboutThePlacesChangesTheirFingerprint()
    {
        var files = new[] { "platser.json" };
        var texts = files.ToDictionary(f => f, f => TestData.Read(f));
        ulong Print(Func<string, string> read) => GameData.Parse(TestData.Read("goods.json"), TestData.Read("buildings.json"), null, TestData.Read("professions.json"), heroesJson: TestData.Read("gubbarna.json"), placesJson: read("platser.json"), everything: true)
            .FingerprintFor(null, SightRule.All, PlaceRule.Places);
        Check(files, texts, Print, new Dictionary<string, string>());
    }

    /// <summary>Slagfältets tal står i summan för en match på ett slagfält, och bara där: alla andra matcher har samma summor som förut.</summary>
    [Fact]
    public void EveryNumberAboutTheBattlefieldChangesItsFingerprint()
    {
        var texts = new Dictionary<string, string> { ["slagfalt.json"] = TestData.Read("slagfalt.json") };
        GameData With(string text) => GameData.Parse(TestData.Read("goods.json"), TestData.Read("buildings.json"), null, TestData.Read("professions.json"), battlefieldJson: text);
        Check(new[] { "slagfalt.json" }, texts, read => With(read("slagfalt.json")).FingerprintFor(null, battlefield: true), new Dictionary<string, string>());
        var other = With("""{ "mood_percent": 200, "easy_mood_percent": 50 }""");
        Assert.Equal(With(texts["slagfalt.json"]).FingerprintFor(null, SightRule.Seen, PlaceRule.Places), other.FingerprintFor(null, SightRule.Seen, PlaceRule.Places));
    }

    /// <summary>Det i ett uppdrag som inte styr matchen: det som står på kartbordet och i breven.</summary>
    private static readonly Dictionary<string, string> NotMissionRules = new()
    {
        ["uppdrag: before"] = "brevet före uppdraget",
        ["uppdrag: before[]"] = "brevet före uppdraget",
        ["uppdrag: after.text"] = "brevet efter uppdraget",
        ["uppdrag: after.text[]"] = "brevet efter uppdraget",
        ["uppdrag: events[].say"] = "berättarens rad när något händer",
        ["uppdrag: goals[].text"] = "målets rad på lappen",
        ["uppdrag: new"] = "det som visas som nytt på kartbordet; vad som får byggas står i buildings",
        ["uppdrag: new[]"] = "det som visas som nytt på kartbordet; vad som får byggas står i buildings",
        ["uppdrag: new_units"] = "det som visas som nytt på kartbordet; vad som får rustas står i units",
        ["uppdrag: new_units[]"] = "det som visas som nytt på kartbordet; vad som får rustas står i units",
        ["uppdrag: pin[]"] = "nålens plats på kartbordet",
    };

    /// <summary>Samma sak för kampanjens uppdrag: uppdragets fil och dess karta står i uppdragets egen kontrollsumma.</summary>
    [Fact]
    public void EveryNumberInAMissionChangesItsFingerprint()
    {
        var game = TestData.Game;
        var notRules = new Dictionary<string, string>();
        foreach (var mission in game.Campaign.Missions)
        {
            string file = $"campaign/{mission.Id}.json";
            string map = "campaign/maps/" + JsonNode.Parse(TestData.Read(file))!["map"]!.GetValue<string>() + ".json";
            var files = new[] { file, map };
            var texts = files.ToDictionary(f => f, f => TestData.Read(f));
            // Bara det här uppdraget läses om för varje ändring: hela kampanjen vore samma prov tio gånger så långsamt.
            Check(files, texts, read => MissionReader.Parse(game, read(file), f => texts.ContainsKey(f) ? read(f) : TestData.Read(f), mission.Number).Fingerprint, NotMissionRules, notRules);
        }
        var stale = NotMissionRules.Keys.Where(k => !notRules.ContainsKey(k)).Order().ToList();
        Assert.True(stale.Count == 0, "NotMissionRules nämner sådant som inte finns längre eller som står i kontrollsumman:\n" + string.Join("\n", stale));
    }

    /// <summary>
    /// Ändrar varje ställe i filerna och kräver att print ger ett annat tal eller att datan vägras. used: de undantag som behövdes, för den
    /// som prövar flera uppsättningar filer mot samma lista.
    /// </summary>
    private void Check(string[] files, Dictionary<string, string> texts, Func<Func<string, string>, ulong> print, Dictionary<string, string> allowed, Dictionary<string, string>? used = null)
    {
        ulong real = print(f => texts[f]);
        string Short(string key) => used is null ? key : key[(key.LastIndexOf('/') + 1)..] is var name && key.Contains("/maps/") ? "karta" + name[name.IndexOf(':')..] : "uppdrag" + name[name.IndexOf(':')..];
        var jobs = new List<(string File, string[] Path, string Key)>();
        foreach (string file in files) Leaves(JsonNode.Parse(texts[file])!, new List<string>(), file, jobs);
        // En text byts mot en annan som står på samma slags ställe: ett annat läger, en annan vara, en annan terräng.
        var words = new Dictionary<string, SortedSet<string>>();
        foreach (var job in jobs)
            if (At(JsonNode.Parse(texts[job.File])!, job.Path).At is JsonValue v && v.TryGetValue(out string? word))
                (words.TryGetValue(job.Key, out var set) ? set : words[job.Key] = new SortedSet<string>(StringComparer.Ordinal)).Add(word);
        jobs.RemoveAll(j => words.TryGetValue(j.Key, out var set) && set.Count < 2);

        var missed = new ConcurrentDictionary<string, string>();
        var tried = new ConcurrentDictionary<string, int>();
        int refused = 0;
        Parallel.ForEach(jobs, job =>
        {
            // Två ändringar: ett steg, och en stor. Ett tal som räknas om till en annan enhet kan bli samma tal av ett enda steg.
            bool changed = false, accepted = false;
            string what = "";
            foreach (int step in new[] { 0, 1 })
            {
                var root = JsonNode.Parse(texts[job.File])!;
                what = Change(root, job.Path, step, words.GetValueOrDefault(job.Key));
                string text = root.ToJsonString();
                try
                {
                    ulong changedPrint = print(f => f == job.File ? text : texts[f]);
                    accepted = true;
                    changed |= changedPrint != real;
                }
                catch (Exception e) when (e is GameDataException or KeyNotFoundException or InvalidOperationException or FormatException or IndexOutOfRangeException or ArgumentException or NullReferenceException)
                {
                    Interlocked.Increment(ref refused);
                }
            }
            tried.AddOrUpdate(Short(job.Key), 1, (_, n) => n + 1);
            if (accepted && !changed) missed.TryAdd(Short(job.Key), what);
        });

        var forgotten = missed.Where(m => !allowed.ContainsKey(m.Key)).OrderBy(m => m.Key).Select(m => $"{m.Key}: {m.Value}").ToList();
        foreach (string f in forgotten) output.WriteLine($"Inte i kontrollsumman ({files[0]}): {f}");
        output.WriteLine($"{files[0]}: {jobs.Count} ställen, {tried.Count} olika, {refused} ändringar vägrades");
        Assert.True(forgotten.Count == 0, $"Speldata i {string.Join(" och ", files)} som går att ändra utan att kontrollsumman ändras. Lägg den i kontrollsumman, eller i listan över undantag med skälet:\n" + string.Join("\n", forgotten));
        if (used is not null)
        {
            foreach (var m in missed) used.TryAdd(m.Key, m.Value);
            return;
        }
        var needless = allowed.Keys.Where(k => tried.ContainsKey(k) && !missed.ContainsKey(k)).Order().ToList();
        var stale = allowed.Keys.Where(k => !tried.ContainsKey(k)).Order().ToList();
        Assert.True(needless.Count == 0, "Undantagen nämner sådant som står i kontrollsumman:\n" + string.Join("\n", needless));
        Assert.True(stale.Count == 0, "Undantagen nämner sådant som inte finns längre:\n" + string.Join("\n", stale));
    }

    /// <summary>Alla tal, ja eller nej och listor i filen. Namn och kommentarer är för den som läser.</summary>
    private static void Leaves(JsonNode node, List<string> path, string file, List<(string, string[], string)> jobs)
    {
        void Add() => jobs.Add((file, path.ToArray(), file + ": " + string.Join(".", path.Select(p => int.TryParse(p, out _) ? "[]" : p)).Replace(".[]", "[]")));
        switch (node)
        {
            case JsonObject o:
                // Det som är avstängt ("off": true) finns inte i spelet än, så bara själva avstängningen prövas.
                bool off = o["off"] is JsonValue flag && flag.TryGetValue(out bool isOff) && isOff;
                foreach (var (key, child) in o.ToList())
                {
                    if (child is null || key.StartsWith('_') || key == "name" || (off && key != "off")) continue;
                    // Vad enheterna heter och hur de ser ut på var gård (UnitLook): reglerna läser det aldrig.
                    if (file == "units.json" && path.Count == 0 && key == "camps") continue;
                    path.Add(key);
                    Leaves(child, path, file, jobs);
                    path.RemoveAt(path.Count - 1);
                }
                break;
            case JsonArray a:
                if (a.Count > 1) Add();
                for (int i = 0; i < a.Count; i++)
                {
                    if (a[i] is null) continue;
                    path.Add(i.ToString());
                    Leaves(a[i]!, path, file, jobs);
                    path.RemoveAt(path.Count - 1);
                }
                break;
            case JsonValue v when v.TryGetValue(out bool _) || v.TryGetValue(out int _) || v.TryGetValue(out string? _):
                Add();
                break;
        }
    }

    private static (JsonNode Parent, JsonNode At) At(JsonNode root, string[] path)
    {
        JsonNode at = root, parent = root;
        foreach (string p in path) (parent, at) = (at, at is JsonArray list ? list[int.Parse(p)]! : at[p]!);
        return (parent, at);
    }

    /// <summary>
    /// Ändrar det som står på vägen: ett tal ett steg eller mycket, ett ja till nej, en text till nästa av dem som står på sådana
    /// ställen, och en lista blir av med sitt sista eller första.
    /// </summary>
    private static string Change(JsonNode root, string[] path, int step, SortedSet<string>? words)
    {
        var (parent, at) = At(root, path);
        string last = path[^1];
        void Set(JsonNode value)
        {
            if (parent is JsonArray list) list[int.Parse(last)] = value;
            else parent[last] = value;
        }
        switch (at)
        {
            case JsonArray a:
                // Det sista eller det första som är med i spelet: det avstängda finns ändå inte.
                var on = Enumerable.Range(0, a.Count).Where(i => !(a[i] is JsonObject o && o["off"] is JsonValue f && f.TryGetValue(out bool isOff) && isOff)).ToList();
                if (on.Count == 0) on.Add(0);
                a.RemoveAt(step == 0 ? on[^1] : on[0]);
                return step == 0 ? "utan det sista i listan" : "utan det första i listan";
            case JsonValue v when v.TryGetValue(out bool flag):
                Set(JsonValue.Create(!flag));
                return $"{flag} blev {!flag}";
            case JsonValue v when v.TryGetValue(out string? word):
                var others = words!.Where(w => w != word).ToList();
                string other = others[step == 0 ? 0 : others.Count - 1];
                Set(JsonValue.Create(other));
                return $"{word} blev {other}";
            default:
                int n = at.GetValue<int>(), changed = step == 0 ? n + 1 : n * 2 + 3;
                Set(JsonValue.Create(changed));
                return $"{n} blev {changed}";
        }
    }
}
