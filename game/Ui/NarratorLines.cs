using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Events;
using Hallonkriget.Sim.Map;

namespace Hallonkriget.Game.Ui;

/// <summary>
/// Berättarens texter i data/berattaren.json, och dagbokens i data/dagboken.json. Hur raderna skrivs står överst i filerna.
/// </summary>
public sealed class NarratorLines
{
    private static readonly string[] Words =
    {
        "noll", "en", "två", "tre", "fyra", "fem", "sex", "sju", "åtta", "nio", "tio", "elva", "tolv", "tretton", "fjorton", "femton",
        "sexton", "sjutton", "arton", "nitton", "tjugo",
    };

    private readonly Dictionary<string, string[]> _lines = new();

    /// <summary>Texterna i en fil, eller i en av rösterna i data/dagboken.json.</summary>
    public static NarratorLines Parse(string json, string? voice = null)
    {
        var result = new NarratorLines();
        using var doc = JsonDocument.Parse(json);
        void Read(JsonElement e, string prefix)
        {
            foreach (var p in e.EnumerateObject())
                if (p.Value.ValueKind is JsonValueKind.Array or JsonValueKind.String) result._lines[prefix + p.Name] = Texts(p.Value);
                else if (p.Value.ValueKind == JsonValueKind.Object) Read(p.Value, $"{prefix}{p.Name}.");
        }
        Read(voice is null ? doc.RootElement : doc.RootElement.GetProperty(voice), "");
        return result;
    }

    private static string[] Texts(JsonElement e) => e.ValueKind == JsonValueKind.Array ? e.EnumerateArray().Select(v => v.GetString()!).ToArray() : new[] { e.GetString()! };

    /// <summary>En rad med luckorna ifyllda. pick väljer mellan flera, så att samma händelse ger samma rad.</summary>
    public string Say(string key, int pick, params (string Name, string Value)[] fill)
    {
        if (!_lines.TryGetValue(key, out var lines) || lines.Length == 0) return "";
        string text = lines[Math.Abs(pick) % lines.Length];
        foreach (var (name, value) in fill)
            text = text.Replace($"{{{name}}}", value).Replace($"{{{Capital(name)}}}", Capital(value));
        return text;
    }

    /// <summary>En rad som räknar något, i rätt form.</summary>
    public string Count(string key, int n, params (string, string)[] fill) => Count(key, n, 0, fill);

    public string Count(string key, int n, int pick, params (string, string)[] fill) =>
        Say($"{key}.{(n == 0 ? "noll" : n == 1 ? "en" : "flera")}", pick, fill.Append(("antal", Word(n))).ToArray());

    /// <summary>"tio gäss", "en man med räfsa", eller Algot och Holger vid namn.</summary>
    public string Units(GameState state, int unit, int count, byte owner) =>
        unit < 0 ? Say("enhet_okand", 0) : state.Data.Units[unit].Hero ? UnitName(state, unit, owner) : Units(state.Data.Units[unit], state.Players[owner].Faction, Math.Max(1, count));

    /// <summary>"fyra pysslingar med kratta" på Torpet, "fyra man med räfsa" på Storgården.</summary>
    public string Units(UnitDef unit, Faction faction, int count)
    {
        string key = $"enhet_{unit.Id}", own = $"{key}_{(faction == Faction.Torpet ? "torpet" : "storgarden")}";
        return Count(_lines.ContainsKey(own + ".en") ? own : key, count);
    }

    /// <summary>"räfsbrigaden", men Holger, Rosa och Grållen: enhetens namn mitt i en mening.</summary>
    public static string UnitName(GameState state, int unit, byte owner) => unit < 0 ? "" : UnitName(state.Data.Units[unit], state.Players[owner].Faction);

    public static string UnitName(UnitDef unit, Faction faction) => unit.LookOf(faction) is var look && look.Proper ? look.Name : Small(look.Name);

    /// <summary>Den som bär ut kaffet på gården, i de två former som raderna behöver: "kaffepigan" och "en kaffepiga".</summary>
    public (string, string)[] ServerOf(GameState state, byte owner)
    {
        if (state.Data.Units.FirstOrDefault(u => u.Server) is not { } server) return Array.Empty<(string, string)>();
        return new[] { ("kaffebararen", UnitName(state, server.Index, owner)), ("en_kaffebarare", Units(server, state.Players[owner].Faction, 1)) };
    }

    /// <summary>
    /// Raden om en plats som bytte vimpel, eller om det gubben fick i fickan: dess namn, det som ska fyllas i och om den bara ska stå i
    /// loggen. Null när händelsen inte är något för den här gården. Vems vimpel som hänger var vet alla, men vad en annan gubbe har i
    /// fickan är hans hemlighet.
    /// </summary>
    public static (string Key, bool Quiet, (string, string)[] Fill)? PlaceNews(GameState state, GameEvent e, byte me)
    {
        if (e.Kind is not (GameEventKind.PlaceTaken or GameEventKind.PocketFilled)) return null;
        bool mine = e.Player == me;
        var fill = new[] { ("plats", state.Places[e.Place].Def.Name), ("gubben", state.Data.Units.First(u => u.Hero).NameIn(state.Players[e.Player].Faction)) };
        if (e.Kind == GameEventKind.PocketFilled) return mine ? ($"ficka_{state.Data.Heroes.Pocket[e.Trick].Id}", false, fill) : null;
        if (mine) return (e.Target < 0 ? "plats_tagen" : "plats_tagen_fran", false, fill);
        if (!state.AreEnemies(e.Player, me)) return null;
        bool ours = e.Target >= 0 && !state.AreEnemies((byte)e.Target, me);
        return (ours ? "plats_forlorad" : "plats_grannen", !ours, fill);
    }

    public static string Word(int n) => n >= 0 && n < Words.Length ? Words[n] : n.ToString();

    public static string Capital(string text) => text.Length == 0 ? "" : char.ToUpper(text[0]) + text[1..];

    public static string Small(string text) => text is "" or "Lanthandeln" or "Lillstugan" ? text : char.ToLower(text[0]) + text[1..];

    /// <summary>
    /// Var på kartan det hände, som man skulle säga det: i hallonsnåret, annars vid ett hus, annars vid något i terrängen, annars på
    /// någons mark. Snåret går före husen: när grannen ställde en bärplockarstuga vid kanten hette varje slag om hallonen
    /// "på grannens gård, vid bärplockarstugan".
    /// </summary>
    public static string PlaceOf(GameState state, TilePoint at, byte me)
    {
        if (state.HasThicketVictory && state.IsAtThicket(at)) return "vid hallonsnåret";
        Building? house = null;
        int nearest = 6;
        foreach (var b in state.Buildings)
        {
            if (b.Stage == BuildingStage.Ruined || b.Def.IsWall) continue;
            int d = Math.Max(Math.Abs(b.Entrance.X - at.X), Math.Abs(b.Entrance.Y - at.Y));
            if (d < nearest) (nearest, house) = (d, b);
        }
        if (house is not null) return house.Owner == me ? $"vid {Small(house.Def.Name)}" : $"på grannens gård, vid {Small(house.Def.Name)}";

        string? place = null;
        int best = 6;
        for (int y = at.Y - 5; y <= at.Y + 5; y++)
        for (int x = at.X - 5; x <= at.X + 5; x++)
        {
            var p = new TilePoint(x, y);
            int d = Math.Max(Math.Abs(x - at.X), Math.Abs(y - at.Y));
            if (d >= best || !state.Map.Inside(p) || NameOf(state.Map.TerrainAt(p)) is not { } name) continue;
            (best, place) = (d, name);
        }
        if (place is not null) return place;
        byte owner = state.Map.OwnerAt(at);
        return owner == me ? "på vår mark" : owner == GameMap.NoOwner ? "i ingenmansland" : "på grannens mark";
    }

    private static readonly string[] Quarters = { "norr", "nordost", "öster", "sydost", "söder", "sydväst", "väster", "nordväst" };

    /// <summary>Väderstrecket till platsen, sett från gårdens stuga, eller från arméns mitt på ett slagfält.</summary>
    public static string QuarterOf(GameState state, TilePoint at, byte me)
    {
        if (state.IsBattlefield)
        {
            var army = state.People.Where(p => p.Owner == me && p.Group >= 0).ToList();
            if (army.Count > 0) return Quarters[Hallonkriget.Sim.Military.Group.DirectionTo(new TilePoint((int)army.Average(p => p.Tile.X), (int)army.Average(p => p.Tile.Y)), at, 2)];
        }
        foreach (var b in state.Buildings)
            if (b.Owner == me && b.Def.StartPeople.Length > 0) return Quarters[Hallonkriget.Sim.Military.Group.DirectionTo(b.Entrance, at, 2)];
        return Quarters[2];
    }

    private static string? NameOf(Terrain t) => t switch
    {
        Terrain.RaspberryThicket => "vid hallonsnåret",
        Terrain.PlumTree => "under plommonträden",
        Terrain.Water => "vid sjön",
        Terrain.Bog => "vid myren",
        Terrain.Road => "på landsvägen",
        Terrain.ScrapHeap => "vid skrothögen",
        Terrain.Meadow => "på ängen",
        Terrain.Stony => "i stenbacken",
        Terrain.Forest => "i skogsbrynet",
        _ => null,
    };
}
