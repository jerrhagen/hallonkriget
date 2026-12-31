using System;
using System.Collections.Generic;
using System.Text.Json;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Map;

namespace Hallonkriget.Sim.Handbook;

/// <summary>Ett avsnitt. En rad i Lines som börjar med # är en rubrik, en som börjar med - är en punkt och resten är stycken.</summary>
public sealed record Chapter(string Id, string Title, string Lead, string[] Lines);

/// <summary>Texten om ett hus: vad det gör, och det som är bra att veta när det ska byggas.</summary>
public sealed record HouseText(string Text, string Advice);

/// <summary>Texten om en enhet: vad den är, vad den är bra på och vad den ska akta sig för.</summary>
public sealed record UnitText(string Text, string Strong, string Weak);

/// <summary>
/// En rubrik med text: en person, en del av skärmen, ett steg eller ett råd. Id kan vara tomt. Places är det som bara gäller när
/// platserna är med, och tomt för de flesta.
/// </summary>
public sealed record Entry(string Id, string Title, string Text, string Role = "", string Places = "")
{
    /// <summary>Texten som den ska stå i en match med eller utan platser. Det tryckta häftet har allt.</summary>
    public string Read(bool withPlaces) => withPlaces && Places.Length > 0 ? $"{Text} {Places}" : Text;
}

/// <summary>En rad om en tangent, ett klick eller ett grepp.</summary>
public sealed record KeyLine(string Key, string Text);

public sealed record KeyGroup(string Title, KeyLine[] Lines);

/// <summary>Hus eller varor som hör ihop. Items är deras nummer i datan.</summary>
public sealed record Group(string Title, int[] Items);

/// <summary>
/// Handboken: texterna i data/handboken.json med talen ur speldatan på plats, vilka hus som gör och tar varje vara, och
/// kedjorna. Gårdsboken i spelet och det tryckta häftet (tools/handbok.py) läser båda den här, så att de säger samma sak.
///
/// En text som saknas blir tom och ett hus utan text går ändå att slå upp, så att den som lägger till ett hus inte får ett spel
/// som inte startar. Testerna i sim.tests/Handbook kräver att allt finns.
/// </summary>
public sealed class Book
{
    public GameData Data { get; }
    public string Title { get; private init; } = "";
    public string Subtitle { get; private init; } = "";
    public string Year { get; private init; } = "";
    public IReadOnlyList<string> Colophon { get; private init; } = Array.Empty<string>();
    public IReadOnlyList<Chapter> Chapters { get; private init; } = Array.Empty<Chapter>();

    /// <summary>De fyra huvudpersonerna.</summary>
    public IReadOnlyList<Entry> People { get; private init; } = Array.Empty<Entry>();

    /// <summary>Delarna av skärmen.</summary>
    public IReadOnlyList<Entry> Screen { get; private init; } = Array.Empty<Entry>();

    /// <summary>De första tio minuterna, i ordning.</summary>
    public IReadOnlyList<Entry> Steps { get; private init; } = Array.Empty<Entry>();

    /// <summary>Sixtens råd.</summary>
    public IReadOnlyList<Entry> Advice { get; private init; } = Array.Empty<Entry>();
    public IReadOnlyList<KeyGroup> Keys { get; private init; } = Array.Empty<KeyGroup>();

    /// <summary>Detsamma för den som spelar med fingrarna, på en platta eller en telefon.</summary>
    public IReadOnlyList<KeyGroup> Gestures { get; private init; } = Array.Empty<KeyGroup>();

    /// <summary>Skirmishkartornas id, i ordning.</summary>
    public IReadOnlyList<string> Maps { get; private init; } = Array.Empty<string>();

    /// <summary>Kedjorna som är uppritade i häftet.</summary>
    public IReadOnlyList<Chain> Chains { get; private init; } = Array.Empty<Chain>();

    /// <summary>Husen och varorna i bokens ordning, med en rubrik för varje grupp.</summary>
    public IReadOnlyList<Group> HouseGroups { get; private init; } = Array.Empty<Group>();
    public IReadOnlyList<Group> GoodGroups { get; private init; } = Array.Empty<Group>();

    // Efter numret i datan.
    private readonly HouseText[] _houses;
    private readonly UnitText[] _units;
    private readonly string[] _goods, _folk;

    /// <summary>Byten som en kedja räknar med när inget annat är sagt: varan som köps och varan den betalas med.</summary>
    private readonly int[] _pay;

    private Book(GameData data, HouseText[] houses, UnitText[] units, string[] goods, string[] folk, int[] pay) =>
        (Data, _houses, _units, _goods, _folk, _pay) = (data, houses, units, goods, folk, pay);

    public HouseText For(BuildingDef def) => _houses[def.Index];
    public UnitText For(UnitDef unit) => _units[unit.Index];
    public string For(GoodDef good) => _goods[good.Index];
    public string For(ProfessionDef profession) => _folk[profession.Index];

    /// <summary>Enhetens fart som den står i data/units.json: tiondels rutor i sekunden på gräs. Simuleringen räknar i en annan enhet.</summary>
    public static int Speed(UnitDef unit) =>
        unit.Speed * GameState.TicksPerSecond / (TerrainRules.StepCost(Terrain.Clearing, MoveClass.Foot) * Pathfinder.Straight);

    public Chapter? Chapter(string id)
    {
        foreach (var c in Chapters) if (c.Id == id) return c;
        return null;
    }

    /// <summary>Hela kedjan bakom en vara i ett läger, eller null när varan inte går att få där.</summary>
    public Chain? ChainFor(int good, Faction faction) => ChainBuilder.ForGood(Data, good, faction, _pay);

    /// <summary>Hela kedjan bakom en enhets utrustning och skott, eller null när den inte behöver något.</summary>
    public Chain? ChainFor(UnitDef unit, Faction faction) => ChainBuilder.ForUnit(Data, unit, faction, _pay);

    /// <summary>
    /// Läser data/handboken.json med readFile("handboken.json"), och talen ur de andra filerna. mark får vägen till varje tal och
    /// talet, och svarar med det som ska stå i texten; utan den står bara talet.
    /// </summary>
    public static Book Read(GameData data, Func<string, string> readFile, Func<string, string, string>? mark = null)
    {
        using var doc = JsonDocument.Parse(readFile("handboken.json"));
        var root = doc.RootElement;
        var maps = Strings(root, "kartor");
        var numbers = new Numbers(data, readFile, maps.Length);
        string Text(JsonElement e, string key) => e.TryGetProperty(key, out var v) && v.GetString() is { } s ? numbers.Fill(s, mark) : "";
        string[] Lines(JsonElement e, string key)
        {
            var lines = new List<string>();
            foreach (string s in Strings(e, key)) if (numbers.InPlay(s) is { } line) lines.Add(numbers.Fill(line, mark));
            return lines.ToArray();
        }

        var houses = new HouseText[data.Buildings.Count];
        foreach (var b in data.Buildings)
            houses[b.Index] = Under(root, "hus", b.Id) is { } e ? new HouseText(Text(e, "text"), Text(e, "rad")) : new HouseText("", "");
        var units = new UnitText[data.Units.Count];
        foreach (var u in data.Units)
            units[u.Index] = Under(root, "enheter", u.Id) is { } e ? new UnitText(Text(e, "text"), Text(e, "bra"), Text(e, "akta")) : new UnitText("", "", "");
        var goods = new string[data.Goods.Count];
        foreach (var g in data.Goods) goods[g.Index] = numbers.Fill(Under(root, "varor", g.Id)?.GetString() ?? "", mark);
        var folk = new string[data.Professions.Count];
        foreach (var p in data.Professions) folk[p.Index] = numbers.Fill(Under(root, "folk", p.Id)?.GetString() ?? "", mark);

        var cover = root.GetProperty("haftet");
        var chapters = new List<Chapter>();
        foreach (var e in root.GetProperty("avsnitt").EnumerateArray())
            chapters.Add(new Chapter(Text(e, "id"), Text(e, "titel"), Text(e, "ingress"), Lines(e, "text")));

        List<Entry> Entries(string key, string id, string title)
        {
            var list = new List<Entry>();
            foreach (var e in root.GetProperty(key).EnumerateArray()) list.Add(new Entry(Text(e, id), Text(e, title), Text(e, "text"), key == "personer" ? Text(e, "titel") : "", Text(e, "platser")));
            return list;
        }

        List<KeyGroup> Keys(string key)
        {
            var groups = new List<KeyGroup>();
            foreach (var e in root.GetProperty(key).EnumerateArray())
            {
                var lines = new List<KeyLine>();
                foreach (var l in e.GetProperty("rader").EnumerateArray()) lines.Add(new KeyLine(l[0].GetString() ?? "", l[1].GetString() ?? ""));
                groups.Add(new KeyGroup(Text(e, "titel"), lines.ToArray()));
            }
            return groups;
        }

        int[] Pay(JsonElement e)
        {
            var pay = new int[data.Goods.Count];
            Array.Fill(pay, -1);
            if (e.TryGetProperty("byt", out var trades))
                foreach (var t in trades.EnumerateObject()) pay[data.GoodIndex(t.Name)] = data.GoodIndex(t.Value.GetString() ?? "");
            return pay;
        }

        var chains = new List<Chain>();
        foreach (var e in root.GetProperty("kedjor").EnumerateArray())
        {
            string id = Text(e, "id");
            var unit = e.TryGetProperty("enhet", out var un) ? data.Unit(un.GetString() ?? "") : null;
            var faction = e.TryGetProperty("lager", out var fa) ? fa.GetString() == "storgarden" ? Faction.Storgarden : Faction.Torpet
                : unit?.Faction == FactionRule.Storgarden ? Faction.Storgarden : Faction.Torpet;
            var pay = Pay(e);
            var chain = unit is not null ? ChainBuilder.ForUnit(data, unit, faction, pay)
                : ChainBuilder.ForGood(data, data.GoodIndex(e.GetProperty("vara").GetString() ?? ""), faction, pay);
            if (chain is null) throw new GameDataException($"handboken: kedjan {id} har ingen början");
            chains.Add(chain with { Id = id, Title = Text(e, "titel"), Text = Text(e, "text") });
        }

        return new Book(data, houses, units, goods, folk, Pay(root))
        {
            Title = Text(cover, "titel"),
            Subtitle = Text(cover, "under"),
            Year = Text(cover, "ar"),
            Colophon = Lines(cover, "kolofon"),
            Chapters = chapters,
            People = Entries("personer", "id", "namn"),
            Screen = Entries("skarmen", "id", "titel"),
            Steps = Entries("steg", "id", "titel"),
            Advice = Entries("rad", "id", "rubrik"),
            Keys = Keys("tangenter"),
            Gestures = Keys("grepp"),
            Maps = maps,
            Chains = chains,
            HouseGroups = Groups(root, "husgrupper", "hus", data.Buildings.Count, id => data.Building(id).Index),
            GoodGroups = Groups(root, "varugrupper", "varor", data.Goods.Count, data.GoodIndex),
        };
    }

    /// <summary>Det som inte står i någon grupp hamnar i den sista, så att ett nytt hus syns i boken också innan den är ändrad.</summary>
    private static List<Group> Groups(JsonElement root, string part, string key, int all, Func<string, int> index)
    {
        var groups = new List<Group>();
        var placed = new bool[all];
        foreach (var e in root.GetProperty(part).EnumerateArray())
        {
            int[] items = Array.ConvertAll(Strings(e, key), id => index(id));
            foreach (int i in items) placed[i] = true;
            groups.Add(new Group(e.GetProperty("titel").GetString() ?? "", items));
        }
        var rest = new List<int>();
        for (int i = 0; i < all; i++) if (!placed[i]) rest.Add(i);
        if (rest.Count > 0 && groups.Count > 0) groups[^1] = groups[^1] with { Items = [.. groups[^1].Items, .. rest] };
        return groups;
    }

    private static JsonElement? Under(JsonElement root, string part, string id) =>
        root.TryGetProperty(part, out var p) && p.TryGetProperty(id, out var e) ? e : null;

    private static string[] Strings(JsonElement e, string key)
    {
        if (!e.TryGetProperty(key, out var list)) return Array.Empty<string>();
        var all = new string[list.GetArrayLength()];
        for (int i = 0; i < all.Length; i++) all[i] = list[i].GetString() ?? "";
        return all;
    }
}
