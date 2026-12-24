using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Determinism;
using Hallonkriget.Sim.Map;

namespace Hallonkriget.Sim.Campaign;

/// <summary>Läser kampanjen: data/campaign/kampanj.json, ett uppdrag per fil och kartorna i data/campaign/maps.</summary>
public static class MissionReader
{
    /// <summary>Fält som bara är text eller hör till kartbordet. De ingår inte i uppdragets kontrollsumma.</summary>
    private static readonly string[] Words = { "_kommentar", "name", "date", "before", "before_date", "task", "after", "about", "text", "say", "new", "new_units", "pin", "number" };

    public static CampaignDef Read(GameData data, Func<string, string> readFile)
    {
        using var doc = JsonDocument.Parse(readFile("campaign/kampanj.json"));
        var missions = new List<Mission>();
        foreach (var e in doc.RootElement.GetProperty("missions").EnumerateArray())
        {
            string id = e.GetString() ?? "";
            string json = readFile($"campaign/{id}.json");
            var mission = Parse(data, json, readFile, missions.Count + 1);
            if (mission.Id != id) throw new GameDataException($"campaign/{id}.json: id är {mission.Id}");
            missions.Add(mission);
        }
        var root = doc.RootElement;
        return new CampaignDef(missions, List(root, "epilogue", ParseDocument), List(root, "credits", ParseDocument), ParseTable(root.GetProperty("table")));
    }

    /// <summary>Varje steg i filen säger bara det som har ändrats: en pjäs på en ny plats, eller null när den tas bort.</summary>
    private static List<TablePiece[]> ParseTable(JsonElement steps)
    {
        var result = new List<TablePiece[]>();
        var now = new List<TablePiece>();
        foreach (var step in steps.EnumerateArray())
        {
            foreach (var p in step.EnumerateObject())
            {
                int i = now.FindIndex(piece => piece.Name == p.Name);
                if (p.Value.ValueKind == JsonValueKind.Null)
                {
                    if (i >= 0) now.RemoveAt(i);
                }
                else if (i >= 0) now[i] = new TablePiece(p.Name, Point(p.Value));
                else now.Add(new TablePiece(p.Name, Point(p.Value)));
            }
            result.Add(now.ToArray());
        }
        return result;
    }

    public static Mission Parse(GameData data, string json, Func<string, string> readFile, int number)
    {
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        string id = root.GetProperty("id").GetString() ?? "";
        try
        {
            string mapJson = readFile($"campaign/maps/{root.GetProperty("map").GetString()}.json");
            var h = new StateHasher();
            AddJson(ref h, root);
            using (var map = JsonDocument.Parse(mapJson)) AddJson(ref h, map.RootElement);

            var neighbour = root.TryGetProperty("neighbour", out var ne) ? ParseSide(data, ne, Faction.Storgarden) : null;
            var mission = new Mission
            {
                Id = id,
                Number = number,
                Name = Text(root, "name"),
                Date = Text(root, "date"),
                ClockStart = GameClock.At(Weekday(root), Int(root, "hour", GameClock.StartHour)),
                Before = Text(root, "before"),
                BeforeDate = root.TryGetProperty("before_date", out _) ? Text(root, "before_date") : Text(root, "date"),
                Order = Text(root, "task"),
                After = ParseDocument(root.GetProperty("after")),
                Pin = Point(root.GetProperty("pin")),
                Seed = root.GetProperty("seed").GetUInt64(),
                Map = MapDef.Parse(mapJson),
                Player = ParseSide(data, root.GetProperty("start"), Faction.Torpet),
                Neighbour = neighbour,
                Unlocked = Flags(data.Buildings.Count, Ids(root, "buildings", s => data.Building(s).Index)),
                Units = Flags(data.Units.Count, Ids(root, "units", s => data.Unit(s).Index)),
                Gravel = Flag(root, "gravel"),
                NewBuildings = Ids(root, "new", s => data.Building(s).Index),
                NewUnits = Ids(root, "new_units", s => data.Unit(s).Index),
                SoldOut = Ids(root, "sold_out", data.GoodIndex),
                TradeClosed = Flag(root, "trade_closed"),
                TimeLimit = Int(root, "minutes", 0) * 60 * GameState.TicksPerSecond,
                Goals = List(root, "goals", g => ParseGoal(data, g)),
                Events = List(root, "events", e => ParseEvent(data, e)),
                Fingerprint = h.Value,
            };
            Validate(data, mission);
            return mission;
        }
        catch (Exception e) when (e is KeyNotFoundException or InvalidOperationException or FormatException)
        {
            throw new GameDataException($"campaign/{id}.json: {e.Message}");
        }
    }

    private static void Validate(GameData data, Mission m)
    {
        void Check(bool ok, string what)
        {
            if (!ok) throw new GameDataException($"campaign/{m.Id}.json: {what}");
        }
        Check(m.Goals.Length > 0, "inga mål");
        Check(m.Seed > 0, "fröet får inte vara noll");
        bool home = m.Neighbour is { Kind: not NeighbourKind.Raiders };
        Check(m.Map.Starts.Length == (home ? 2 : 1), "kartan ska ha en startplats per gård");
        Check(m.Map.Territories.Length == 0 || m.Map.Territories.Length == m.Map.Starts.Length, "en tomt per gård");
        foreach (var e in m.Events) Check(e.Wave.Length == 0 || m.Neighbour is not null, "en våg behöver en granne");
        foreach (int b in m.NewBuildings) Check(m.Unlocked[b], $"{data.Buildings[b].Id} är nytt men inte upplåst");
        foreach (int u in m.NewUnits) Check(m.Units[u], $"{data.Units[u].Id} är ny men inte upplåst");
        bool ends = false;
        foreach (var g in m.Goals) ends |= g.Kind != GoalKind.Keep;
        Check(ends, "det räcker inte att bara behålla något");
    }

    private static MissionSide ParseSide(GameData data, JsonElement e, Faction faction) => new()
    {
        Faction = faction,
        Kind = Text(e, "kind") switch
        {
            "farm" => NeighbourKind.Farm,
            "computer" => NeighbourKind.Computer,
            "" or "raiders" => NeighbourKind.Raiders,
            var other => throw new FormatException($"okänd granne {other}"),
        },
        Difficulty = Text(e, "difficulty") switch
        {
            "easy" => Difficulty.Easy,
            "hard" => Difficulty.Hard,
            "" or "normal" => Difficulty.Normal,
            var other => throw new FormatException($"okänd svårighetsgrad {other}"),
        },
        Stock = Amounts(data, e, "stock"),
        People = People(data, e),
        Buildings = List(e, "buildings", b => new StartBuilding(data.Building(Text(b, "id")).Index, Point(b.GetProperty("at")),
            Amounts(data, b, "stock"), Amounts(data, b, "in"), Int(b, "recipe", -2))),
        Paths = List(e, "paths", p => p.EnumerateArray().Select(Point).ToArray()),
        Soldiers = List(e, "soldiers", s => new StartSoldiers(data.Unit(Text(s, "unit")).Index, Int(s, "count", 1), Point(s.GetProperty("at")), Int(s, "facing", 4))),
        Hero = Flag(e, "hero"),
        Fed = Flag(e, "fed"),
    };

    private static ProfessionAmount[] People(GameData data, JsonElement e)
    {
        var list = new List<ProfessionAmount>();
        if (e.TryGetProperty("people", out var people))
            foreach (var p in people.EnumerateObject()) list.Add(new ProfessionAmount(data.ProfessionIndex(p.Name), p.Value.GetInt32()));
        return list.ToArray();
    }

    /// <summary>Slaget är namnet på fältet: "make", "have" och så vidare. Se README.md.</summary>
    private static GoalDef ParseGoal(GameData data, JsonElement e)
    {
        string text = Text(e, "text");
        int count = Int(e, "count", 1);
        const int minute = 60 * GameState.TicksPerSecond;
        if (e.TryGetProperty("make", out var v)) return new GoalDef(GoalKind.Make, text, data.GoodIndex(v.GetString()!), count);
        if (e.TryGetProperty("have", out v)) return new GoalDef(GoalKind.Have, text, data.GoodIndex(v.GetString()!), count);
        if (e.TryGetProperty("build", out v)) return new GoalDef(GoalKind.Build, text, data.Building(v.GetString()!).Index, count);
        if (e.TryGetProperty("keep", out v)) return new GoalDef(GoalKind.Keep, text, data.Building(v.GetString()!).Index, Ticks: Int(e, "animals_seconds", 0) * GameState.TicksPerSecond);
        if (e.TryGetProperty("take", out v)) return new GoalDef(GoalKind.Take, text, data.Building(v.GetString()!).Index, count);
        if (e.TryGetProperty("equip", out v)) return new GoalDef(GoalKind.Equip, text, data.Unit(v.GetString()!).Index, count);
        if (e.TryGetProperty("repel", out v)) return new GoalDef(GoalKind.Repel, text, Count: v.GetInt32());
        if (e.TryGetProperty("endure_minutes", out v)) return new GoalDef(GoalKind.Endure, text, Ticks: v.GetInt32() * minute);
        if (e.TryGetProperty("clear", out v))
        {
            var r = e.GetProperty("rect");
            var terrain = GameData.ParseTerrain(v.GetString()!, "clear");
            return new GoalDef(GoalKind.Clear, text, (int)terrain, count,
                Area: new TerrainArea(terrain, r[0].GetInt32(), r[1].GetInt32(), r[2].GetInt32(), r[3].GetInt32()));
        }
        if (e.TryGetProperty("hold", out v))
            return new GoalDef(GoalKind.Hold, text, At: Point(v), Radius: Int(e, "radius", 5), Ticks: Int(e, "minutes", 1) * minute);
        throw new FormatException("okänt mål");
    }

    private static EventDef ParseEvent(GameData data, JsonElement e) => new(
        Int(e, "minute", 0) * 60 * GameState.TicksPerSecond + Int(e, "second", 0) * GameState.TicksPerSecond,
        e.TryGetProperty("when", out var w) ? ParseConditions(data, w) : Array.Empty<MissionCondition>(),
        Text(e, "say"),
        List(e, "wave", g => new WaveGroup(data.Unit(Text(g, "unit")).Index, Int(g, "count", 1), Point(g.GetProperty("at")),
            Ids(g, "targets", s => data.Building(s).Index), g.TryGetProperty("go_to", out var to) ? Point(to) : null)),
        Text(e, "trade") switch
        {
            "" => EventDef.TradeSame,
            "opens" => EventDef.TradeOpens,
            "closes" => EventDef.TradeCloses,
            var other => throw new FormatException($"trade ska vara opens eller closes, inte {other}"),
        });

    /// <summary>
    /// Villkoren i ett objekt, till exempel { "built": "logen", "made": { "agg": 12 } }. Alla ska gälla. Ett namn
    /// ensamt betyder minst en.
    /// </summary>
    public static MissionCondition[] ParseConditions(GameData data, JsonElement e)
    {
        var list = new List<MissionCondition>();
        foreach (var p in e.EnumerateObject())
        {
            Func<string, int>? find;
            var kind = p.Name switch
            {
                "built" => With(ConditionKind.Built, s => data.Building(s).Index),
                "placed" => With(ConditionKind.Placed, s => data.Building(s).Index),
                "staffed" => With(ConditionKind.Staffed, s => data.Building(s).Index),
                "made" => With(ConditionKind.Made, data.GoodIndex),
                "have" => With(ConditionKind.Have, data.GoodIndex),
                "trades" => With(ConditionKind.Trades, data.GoodIndex),
                "blocked" => With(ConditionKind.Blocked, data.GoodIndex),
                "profession" => With(ConditionKind.Profession, data.ProfessionIndex),
                "equipped" => With(ConditionKind.Equipped, s => data.Unit(s).Index),
                "paths" => With(ConditionKind.Paths, null),
                "traps" => With(ConditionKind.Traps, null),
                "gone" => With(ConditionKind.Gone, null),
                "goal" => With(ConditionKind.Goal, null),
                "minute" => With(ConditionKind.Minute, null),
                "gravel" => With(ConditionKind.Gravel, null),
                "thicket" => With(ConditionKind.Thicket, null),
                "crowded" => With(ConditionKind.Crowded, null),
                _ => throw new FormatException($"okänt villkor {p.Name}"),
            };
            if (find is null) list.Add(new MissionCondition(kind, -1, p.Value.GetInt32()));
            else if (p.Value.ValueKind == JsonValueKind.String) list.Add(new MissionCondition(kind, find(p.Value.GetString()!), 1));
            else foreach (var item in p.Value.EnumerateObject()) list.Add(new MissionCondition(kind, find(item.Name), item.Value.GetInt32()));

            ConditionKind With(ConditionKind k, Func<string, int>? lookup)
            {
                find = lookup;
                return k;
            }
        }
        return list.ToArray();
    }

    private static Document ParseDocument(JsonElement e) => new(Text(e, "kind"), Text(e, "title"), Text(e, "text"));

    // ---- Småsaker ----

    private static bool[] Flags(int length, int[] on)
    {
        var flags = new bool[length];
        foreach (int i in on) flags[i] = true;
        return flags;
    }

    private static T[] List<T>(JsonElement e, string name, Func<JsonElement, T> parse)
    {
        var list = new List<T>();
        if (e.TryGetProperty(name, out var items))
            foreach (var i in items.EnumerateArray()) list.Add(parse(i));
        return list.ToArray();
    }

    private static int[] Ids(JsonElement e, string name, Func<string, int> find) => List(e, name, i => find(i.GetString()!));

    private static GoodAmount[] Amounts(GameData data, JsonElement e, string name)
    {
        var list = new List<GoodAmount>();
        if (e.TryGetProperty(name, out var goods))
            foreach (var p in goods.EnumerateObject()) list.Add(new GoodAmount(data.GoodIndex(p.Name), p.Value.GetInt32()));
        return list.ToArray();
    }

    private static TilePoint Point(JsonElement e) => new(e[0].GetInt32(), e[1].GetInt32());
    private static int Int(JsonElement e, string name, int fallback) => e.TryGetProperty(name, out var v) ? v.GetInt32() : fallback;
    private static readonly string[] Weekdays = { "mandag", "tisdag", "onsdag", "torsdag", "fredag", "lordag", "sondag" };

    /// <summary>Uppdragets veckodag, 0 för måndag.</summary>
    private static int Weekday(JsonElement root)
    {
        string day = Text(root, "weekday");
        int i = day == "" ? 0 : Array.IndexOf(Weekdays, day);
        return i >= 0 ? i : throw new FormatException($"okänd veckodag {day}");
    }

    private static bool Flag(JsonElement e, string name) => e.TryGetProperty(name, out var v) && v.GetBoolean();

    /// <summary>En text, eller flera stycken i en lista.</summary>
    private static string Text(JsonElement e, string name)
    {
        if (!e.TryGetProperty(name, out var v)) return "";
        if (v.ValueKind == JsonValueKind.String) return v.GetString() ?? "";
        var parts = new List<string>();
        foreach (var p in v.EnumerateArray()) parts.Add(p.GetString() ?? "");
        return string.Join("\n\n", parts);
    }

    /// <summary>
    /// Allt i filen utom texterna. Summan räknas ur JSON och inte ur Mission, så att ett nytt fält aldrig kan glömmas.
    /// </summary>
    private static void AddJson(ref StateHasher h, JsonElement e)
    {
        h.Add((byte)e.ValueKind);
        switch (e.ValueKind)
        {
            case JsonValueKind.Object:
                foreach (var p in e.EnumerateObject())
                {
                    if (Array.IndexOf(Words, p.Name) >= 0) continue;
                    AddText(ref h, p.Name);
                    AddJson(ref h, p.Value);
                }
                break;
            case JsonValueKind.Array:
                h.Add(e.GetArrayLength());
                foreach (var i in e.EnumerateArray()) AddJson(ref h, i);
                break;
            case JsonValueKind.String:
                AddText(ref h, e.GetString()!);
                break;
            case JsonValueKind.Number:
                AddText(ref h, e.GetRawText());
                break;
        }
    }

    private static void AddText(ref StateHasher h, string s)
    {
        h.Add(s.Length);
        foreach (char c in s) h.Add((int)c);
    }
}
