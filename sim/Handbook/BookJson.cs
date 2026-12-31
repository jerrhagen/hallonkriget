using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Determinism;
using Hallonkriget.Sim.Map;

namespace Hallonkriget.Sim.Handbook;

/// <summary>
/// Hela handboken som JSON: det som tools/handbok.py sätter häftet av (sim.cli -- handbok). Allt som följer av reglerna är redan
/// uträknat här, så skriptet behöver bara rita. Stamp är en kontrollsumma över innehållet. Den står i det färdiga häftet och
/// säger om speldatan har ändrats sedan det byggdes.
/// </summary>
public static class BookJson
{
    /// <summary>Tecknet för varje terräng i kartornas rader, i terrängens ordning.</summary>
    private const string TerrainSigns = ".sgämv#hp=ob";

    /// <summary>Ett tal i en text skrivs som vägen och talet mellan de här tecknen, så att häftet kan märka upp det.</summary>
    public const char MarkStart = '\u0001', MarkMiddle = '\u0002', MarkEnd = '\u0003';

    public static string Mark(string path, string value) => $"{MarkStart}{path}{MarkMiddle}{value}{MarkEnd}";

    public static string Stamp(string json)
    {
        var h = new StateHasher();
        foreach (char c in json) h.Add((int)c);
        return h.Value.ToString("x16");
    }

    /// <summary>Läser boken med uppmärkta tal och skriver den som JSON. readFile är som i GameData.FromFiles.</summary>
    public static string Write(GameData data, Func<string, string> readFile)
    {
        var book = Book.Read(data, readFile, Mark);
        var numbers = new Numbers(data, readFile, book.Maps.Count);
        using var stream = new MemoryStream();
        using (var w = new Utf8JsonWriter(stream, new JsonWriterOptions { Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping }))
        {
            w.WriteStartObject();
            w.WriteString("title", book.Title);
            w.WriteString("subtitle", book.Subtitle);
            w.WriteString("year", book.Year);
            Strings(w, "colophon", book.Colophon);
            List(w, "chapters", book.Chapters, c =>
            {
                w.WriteString("id", c.Id);
                w.WriteString("title", c.Title);
                w.WriteString("lead", c.Lead);
                Strings(w, "lines", c.Lines);
            });
            Entries(w, "people", book.People);
            Entries(w, "screen", book.Screen);
            Entries(w, "steps", book.Steps);
            Entries(w, "advice", book.Advice);
            foreach (var (name, groups) in new[] { ("keys", book.Keys), ("gestures", book.Gestures) })
                List(w, name, groups, g =>
                {
                    w.WriteString("title", g.Title);
                    List(w, "lines", g.Lines, l => { w.WriteString("key", l.Key); w.WriteString("text", l.Text); });
                });
            List(w, "house_groups", book.HouseGroups, g =>
            {
                w.WriteString("title", g.Title);
                Strings(w, "items", Array.ConvertAll(g.Items, i => data.Buildings[i].Id));
            });
            List(w, "good_groups", book.GoodGroups, g =>
            {
                w.WriteString("title", g.Title);
                Strings(w, "items", Array.ConvertAll(g.Items, i => data.Goods[i].Id));
            });
            List(w, "food", data.Foods, f =>
            {
                w.WriteString("good", data.Goods[f.Good].Id);
                w.WriteNumber("mood", f.Mood);
                w.WriteString("bonus", f.Bonus.ToString().ToLowerInvariant());
            });
            List(w, "houses", data.Buildings, b =>
            {
                w.WriteString("id", b.Id);
                w.WriteString("name", b.Name);
                w.WriteString("text", book.For(b).Text);
                w.WriteString("advice", book.For(b).Advice);
                w.WriteString("faction", Side(b.Faction));
                w.WriteNumber("width", b.Width);
                w.WriteNumber("height", b.Height);
                w.WriteBoolean("buildable", b.Buildable);
                w.WriteBoolean("wall", b.IsWall);
                w.WriteBoolean("trade", b.IsTrade);
                w.WriteString("worker", b.Worker is { } p ? data.Professions[data.ProfessionIndex(p)].Name : "");
                w.WriteNumber("beds", b.Beds);
                w.WriteString("next_to", b.NextTo is { } n ? Name(n) : "");
                Strings(w, "gathers", Gathers(b));
                Amounts(w, "cost", data, b.Cost);
                List(w, "recipes", b.Recipes, r => Recipe(w, data, r));
            });
            List(w, "goods", data.Goods, g =>
            {
                w.WriteString("id", g.Id);
                w.WriteString("name", g.Name);
                w.WriteString("text", book.For(g));
                w.WriteString("faction", Side(Links.Owner(data, g.Index)));
                List(w, "from", Links.Sources(data, g.Index, null), s =>
                {
                    w.WriteString("house", s.House.Id);
                    Recipe(w, data, s.Recipe);
                });
                List(w, "to", Links.Uses(data, g.Index, null), u =>
                {
                    w.WriteString("kind", u.Kind.ToString().ToLowerInvariant());
                    w.WriteString("house", u.House?.Id ?? "");
                    w.WriteString("unit", u.Unit?.Id ?? "");
                    w.WriteNumber("count", u.Count);
                    if (u.Recipe is { } r) { w.WritePropertyName("recipe"); w.WriteStartObject(); Recipe(w, data, r); w.WriteEndObject(); }
                });
            });
            List(w, "folk", data.Professions, p =>
            {
                w.WriteString("id", p.Id);
                w.WriteString("name", p.Name);
                w.WriteString("text", book.For(p));
                w.WriteString("house", Links.Workplace(data, p)?.Id ?? "");
                w.WriteString("faction", Side(Links.Workplace(data, p)?.Faction ?? FactionRule.Both));
                w.WriteBoolean("tool", p.Tool >= 0);
            });
            List(w, "units", data.Units, u =>
            {
                w.WriteString("id", u.Id);
                w.WriteString("name", u.Name);
                w.WriteStartArray("names");
                foreach (var (camp, name) in Links.Names(u))
                {
                    w.WriteStartObject();
                    w.WriteString("faction", camp switch { Faction.Torpet => "torpet", Faction.Storgarden => "storgarden", _ => "" });
                    w.WriteString("name", name);
                    var look = u.LookOf(camp ?? Faction.Torpet);
                    w.WriteString("figure", look.Figure);
                    w.WriteString("story", look.Story);
                    w.WriteEndObject();
                }
                w.WriteEndArray();
                w.WriteString("text", book.For(u).Text);
                w.WriteString("strong", book.For(u).Strong);
                w.WriteString("weak", book.For(u).Weak);
                w.WriteString("faction", Side(u.Faction));
                w.WriteNumber("attack", u.Attack);
                w.WriteNumber("range", u.Range);
                w.WriteNumber("recruits", u.Recruits);
                w.WriteNumber("squad", u.Squad);
                w.WriteBoolean("fixed", u.Fixed is not null);
                w.WriteBoolean("hero", u.Hero);
                w.WriteBoolean("gang", u.Gang);
                w.WriteBoolean("server", u.Server);
                Amounts(w, "gear", data, u.Gear);
                w.WriteString("ammo", u.Ammo is { } a ? data.Goods[a.Good].Id : "");
                w.WriteString("fuel", u.Fuel is { } f ? data.Goods[f.Good].Id : "");
            });
            List(w, "army", Links.Army(data, null), g =>
            {
                w.WriteString("title", g.Title);
                w.WriteString("faction", g.Camp switch { Faction.Torpet => "torpet", Faction.Storgarden => "storgarden", _ => "" });
                Strings(w, "items", Array.ConvertAll(g.Units, u => u.Id));
            });
            List(w, "chains", book.Chains, c =>
            {
                w.WriteString("id", c.Id);
                w.WriteString("title", c.Title);
                w.WriteString("text", c.Text);
                w.WriteString("faction", c.Faction == Faction.Torpet ? "torpet" : "storgarden");
                w.WriteString("good", c.Good >= 0 ? data.Goods[c.Good].Id : "");
                w.WriteString("unit", c.Unit?.Id ?? "");
                w.WriteNumber("layers", c.Layers);
                w.WriteNumber("rows", c.Rows);
                List(w, "nodes", c.Nodes, n =>
                {
                    w.WriteString("house", n.House.Id);
                    w.WriteString("good", n.Good >= 0 ? data.Goods[n.Good].Id : "");
                    w.WriteNumber("recipe", RecipeIndex(n.House, n.Recipe));
                    w.WriteNumber("count", n.Good >= 0 ? Links.Amount(n.Recipe.Out, n.Good) : 0);
                    w.WriteNumber("layer", n.Layer);
                    w.WriteNumber("row", n.Row);
                });
                List(w, "edges", c.Edges, e =>
                {
                    w.WriteNumber("from", e.From);
                    w.WriteNumber("to", e.To);
                    w.WriteString("good", data.Goods[e.Good].Id);
                    w.WriteNumber("count", e.Count);
                    w.WriteStartArray("rows");
                    foreach (int r in e.Rows) w.WriteNumberValue(r);
                    w.WriteEndArray();
                });
            });
            List(w, "maps", book.Maps, id =>
            {
                var map = MapDef.Parse(readFile($"maps/{id}.json"));
                w.WriteString("id", id);
                w.WriteString("name", map.Name);
                w.WriteString("about", map.About);
                w.WriteNumber("width", map.Width);
                w.WriteNumber("height", map.Height);
                List(w, "starts", map.Starts, s => { w.WriteNumber("x", s.X); w.WriteNumber("y", s.Y); });
                if (map.Thicket is { } t)
                {
                    w.WriteStartObject("thicket");
                    foreach (var (name, n) in new[] { ("x0", t.X0), ("y0", t.Y0), ("x1", t.X1), ("y1", t.Y1) }) w.WriteNumber(name, n);
                    w.WriteEndObject();
                }
                // På ett slagfält ritas arméerna i stället för husen. Vartannat läger, som när en match börjar.
                if (map.IsBattlefield) List(w, "armies", map.Troops.Where(t => (int)t.Faction == t.Start % 2).ToList(), t =>
                {
                    foreach (var (name, n) in new[] { ("start", t.Start), ("x", t.At.X), ("y", t.At.Y), ("count", t.Count), ("columns", t.Columns), ("facing", t.Facing) }) w.WriteNumber(name, n);
                });
                if (map.IsBattlefield) List(w, "muster", map.Troops.Where(t => t.Start == 0).GroupBy(t => (t.Faction, t.Unit)).ToList(), g =>
                {
                    w.WriteString("faction", g.Key.Faction == Faction.Torpet ? "torpet" : "storgarden");
                    w.WriteString("unit", g.Key.Unit);
                    w.WriteNumber("count", g.Sum(t => t.Count));
                });
                if (map.Places.Length > 0) List(w, "places", map.Places, p => { w.WriteString("place", p.Kind); w.WriteNumber("x", p.At.X); w.WriteNumber("y", p.At.Y); });
                Strings(w, "rows", Rows(map));
                if (map.Heights.Length > 0) Strings(w, "heights", Heights(map));
            });
            List(w, "missions", data.Campaign.Missions, m =>
            {
                w.WriteNumber("number", m.Number);
                w.WriteString("name", m.Name);
                w.WriteString("date", m.Date);
                List(w, "goals", m.Goals, g => w.WriteString("text", g.Text));
            });
            w.WriteStartObject("numbers");
            foreach (string path in Paths(data))
                if (numbers.Find(path) is { } n) w.WriteNumber(path, n);
            w.WriteEndObject();
            w.WriteEndObject();
        }
        return Encoding.UTF8.GetString(stream.ToArray());
    }

    /// <summary>Vägarna till talen i häftets tabeller. Ett tal som inte står i datan (en räckvidd som är noll) hoppas över.</summary>
    private static List<string> Paths(GameData data)
    {
        var paths = new List<string>();
        foreach (var u in data.Units)
        {
            foreach (string key in new[] { "attack", "defence", "mood", "speed", "range", "storm", "recruits", "squad" }) paths.Add($"units.{u.Id}.{key}");
            foreach (var d in data.Units)
                if (u.Attack > 0) paths.Add($"slag.{u.Id}.{d.Id}");
        }
        foreach (var b in data.Buildings)
        {
            paths.Add($"byggtid.{b.Id}");
            foreach (string g in Gathers(b)) paths.Add(g.Split('|')[1]);
        }
        return paths;
    }

    /// <summary>Kartan som text, en rad per rad, med ett tecken per ruta.</summary>
    private static string[] Rows(MapDef map)
    {
        var rows = new char[map.Height][];
        for (int y = 0; y < map.Height; y++)
        {
            rows[y] = new char[map.Width];
            Array.Fill(rows[y], TerrainSigns[(int)Terrain.Clearing]);
        }
        foreach (var a in map.Areas)
            for (int y = a.Y0; y <= a.Y1 && y < map.Height; y++)
            for (int x = a.X0; x <= a.X1 && x < map.Width; x++) rows[y][x] = TerrainSigns[(int)a.Terrain];
        return Array.ConvertAll(rows, r => new string(r));
    }

    /// <summary>
    /// Kartans höjder som text, en rad per rad av hörn och ett tecken per hörn: '0' och uppåt, ett tecken för var fjärde
    /// steg. Det räcker för skuggningen på en tryckt karta.
    /// </summary>
    private static string[] Heights(MapDef map)
    {
        var rows = new string[map.Height + 1];
        for (int y = 0; y <= map.Height; y++)
        {
            var row = new char[map.Width + 1];
            for (int x = 0; x <= map.Width; x++) row[x] = (char)('0' + map.Heights[y * (map.Width + 1) + x] / 4);
            rows[y] = new string(row);
        }
        return rows;
    }

    /// <summary>Terrängen med ett ord, som det står i husens tabell.</summary>
    public static string Name(Terrain t) => t switch
    {
        Terrain.Clearing => "glänta",
        Terrain.Stony => "stenig mark",
        Terrain.Forest => "granskog",
        Terrain.Meadow => "äng",
        Terrain.Bog => "myr",
        Terrain.Water => "vatten",
        Terrain.ScrapHeap => "skrothög",
        Terrain.RaspberryThicket => "hallonsnår",
        Terrain.PlumTree => "plommonträd",
        Terrain.Road => "landsvägen",
        Terrain.Cliff => "berg",
        _ => "åker",
    };

    /// <summary>Terrängen huset hämtar från och vägen till hur långt det räcker: "granskog|buildings.boden.gathers.radius".</summary>
    private static string[] Gathers(BuildingDef b)
    {
        if (b.Gather is { } g) return new[] { $"{Name(g.Terrain)}|buildings.{b.Id}.gathers.radius" };
        var list = new List<string>();
        for (int i = 0; i < b.Recipes.Length; i++)
            if (b.Recipes[i].Gather is { } r) list.Add($"{Name(r.Terrain)}|buildings.{b.Id}.recipes.{i}.gathers.radius");
        return list.ToArray();
    }

    private static int RecipeIndex(BuildingDef house, Recipe recipe)
    {
        for (int i = 0; i < house.Recipes.Length; i++) if (ReferenceEquals(house.Recipes[i], recipe)) return i;
        return -1;
    }

    private static void Recipe(Utf8JsonWriter w, GameData data, Recipe r)
    {
        Amounts(w, "in", data, r.In);
        Amounts(w, "out", data, r.Out);
        w.WriteNumber("seconds", r.Ticks / GameState.TicksPerSecond);
        w.WriteString("side", Side(r.Faction));
    }

    private static string Side(FactionRule rule) => rule switch { FactionRule.Torpet => "torpet", FactionRule.Storgarden => "storgarden", _ => "both" };

    private static void Amounts(Utf8JsonWriter w, string name, GameData data, GoodAmount[] amounts) =>
        List(w, name, amounts, a => { w.WriteString("good", data.Goods[a.Good].Id); w.WriteNumber("count", a.Count); });

    private static void Entries(Utf8JsonWriter w, string name, IReadOnlyList<Entry> entries) => List(w, name, entries, e =>
    {
        w.WriteString("id", e.Id);
        w.WriteString("title", e.Title);
        w.WriteString("role", e.Role);
        w.WriteString("text", e.Read(withPlaces: true));
    });

    private static void Strings(Utf8JsonWriter w, string name, IReadOnlyList<string> values)
    {
        w.WriteStartArray(name);
        foreach (string v in values) w.WriteStringValue(v);
        w.WriteEndArray();
    }

    private static void List<T>(Utf8JsonWriter w, string name, IReadOnlyList<T> items, Action<T> write)
    {
        w.WriteStartArray(name);
        foreach (var item in items)
        {
            w.WriteStartObject();
            write(item);
            w.WriteEndObject();
        }
        w.WriteEndArray();
    }
}
