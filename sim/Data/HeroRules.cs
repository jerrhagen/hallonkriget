using System;
using System.Collections.Generic;
using System.Text.Json;
using Hallonkriget.Sim.Determinism;

namespace Hallonkriget.Sim.Data;

/// <summary>Vilken regel en egenskap eller en sak i fickan följer. Talen till den står i data/gubbarna.json.</summary>
public enum TrickKind : byte
{
    /// <summary>Fienderna omkring ställer upp på led.</summary>
    LineUp,

    /// <summary>Gubben bygger en vedslunga där han står.</summary>
    Sling,

    /// <summary>Det egna folket omkring stormar, utan att bli andfått.</summary>
    Charge,

    /// <summary>Det egna folket omkring får humör.</summary>
    Cheer,

    /// <summary>Gubben får själv humör.</summary>
    Eat,

    /// <summary>Djuren omkring blir skrämda, och den som stormar stannar.</summary>
    Scare,

    /// <summary>Det egna folket omkring går fortare.</summary>
    Hurry,
}

/// <summary>
/// En egenskap, eller en sak i fickan. Index är platsen i HeroRules.Abilities eller HeroRules.Pocket. Faction är lägret vars
/// gubbe har egenskapen, eller null för det i fickan. Tider i tick, avstånd i rutor.
/// </summary>
public sealed record HeroTrick(int Index, string Id, string Name, Faction? Faction, TrickKind Kind)
{
    public int Radius { get; init; }
    public int Ticks { get; init; }
    public int CooldownTicks { get; init; }
    public int Mood { get; init; }
    public int SpeedPercent { get; init; } = 100;

    /// <summary>Vedslungans kast eller hundarnas bett, som anfallet hos en enhet.</summary>
    public int Attack { get; init; }

    /// <summary>Så ofta kastar vedslungan.</summary>
    public int EveryTicks { get; init; }

    /// <summary>Så långt bort hör Major och hundarna i kojorna visselpipan.</summary>
    public int Hear { get; init; }

    /// <summary>Varorna den kostar, ur förrådet när den används, eller hemma vid stugan om FillAtHome.</summary>
    public GoodAmount[] Cost { get; init; } = Array.Empty<GoodAmount>();

    /// <summary>Den är tom när den har använts, och fylls på när gubben kommer hem.</summary>
    public bool FillAtHome { get; init; }

    /// <summary>I Player.AbilityReadyAt: egenskapen är tom och ska fyllas på hemma.</summary>
    public const int Empty = int.MaxValue;

    internal void AddToHash(ref StateHasher h)
    {
        // Numret och inte namnet: det enda reglerna vet om den.
        h.Add(Faction is { } side ? (int)side : -1);
        h.Add((byte)Kind);
        h.Add(Radius);
        h.Add(Ticks);
        h.Add(CooldownTicks);
        h.Add(Mood);
        h.Add(SpeedPercent);
        h.Add(Attack);
        h.Add(EveryTicks);
        h.Add(Hear);
        h.Add(Cost.Length);
        foreach (var c in Cost)
        {
            h.Add(c.Good);
            h.Add(c.Count);
        }
        h.Add(FillAtHome);
    }
}

/// <summary>
/// Det Algot och Holger kan göra, från data/gubbarna.json. HomeRadius: så nära stugans dörr är de hemma, och
/// HomeTicks: så länge tar det från inget till fullt humör där. När han går hem sur tappar de egna inom LeavesRadius
/// så mycket humör som LeavesMood säger, och fienderna får lika mycket. Reglerna används i
/// sim/Military/GameState.Hero.cs och GameState.Tricks.cs.
/// </summary>
public sealed record HeroRules(HeroTrick[] Abilities, HeroTrick[] Pocket, int HomeRadius, int HomeTicks, int LeavesRadius, int LeavesMood)
{
    public static readonly HeroRules None = new(Array.Empty<HeroTrick>(), Array.Empty<HeroTrick>(), 0, 0, 0, 0);

    /// <summary>Farten för den som går i takt till dragspelet, i procent.</summary>
    public int HurryPercent { get; private init; } = 100;

    /// <summary>Id på det som är avstängt i filen, så att en plats får nämna det innan regeln är byggd.</summary>
    private string[] _off = Array.Empty<string>();

    /// <summary>Saken i fickan med det här id:t, eller -1 när den är avstängd.</summary>
    internal int PocketIndex(string id, string where)
    {
        foreach (var t in Pocket) if (t.Id == id) return t.Index;
        return Array.IndexOf(_off, id) >= 0 ? -1 : throw new GameDataException($"{where}: {id} finns inte i gubbarna.json");
    }

    internal static HeroRules Parse(string json, Func<JsonElement, string, string, GoodAmount[]> amounts, bool everything)
    {
        const string where = "gubbarna.json";
        using var doc = JsonDocument.Parse(json);
        var off = new List<string>();
        HeroTrick[] Read(string list, bool ability)
        {
            var all = new List<HeroTrick>();
            foreach (var e in doc.RootElement.GetProperty(list).EnumerateArray())
            {
                string id = e.GetProperty("id").GetString() ?? "", at = $"{where}: {id}";
                int Int(string name, int otherwise = 0) => e.TryGetProperty(name, out var v) ? v.GetInt32() : otherwise;
                if (!everything && e.TryGetProperty("off", out var o) && o.GetBoolean())
                {
                    off.Add(id);
                    continue;
                }
                var t = new HeroTrick(all.Count, id, e.GetProperty("name").GetString() ?? "", ability ? Side(e.GetProperty("faction").GetString(), at) : null, Kind(e.GetProperty("kind").GetString(), at))
                {
                    Radius = Int("radius"), Ticks = Int("seconds") * GameState.TicksPerSecond, CooldownTicks = Int("cooldown_seconds") * GameState.TicksPerSecond,
                    Mood = Int("mood"), SpeedPercent = Int("speed_percent", 100), Attack = Int("attack"), EveryTicks = Int("every_seconds") * GameState.TicksPerSecond, Hear = Int("hear"), Cost = amounts(e, "cost", at),
                    FillAtHome = e.TryGetProperty("fill_at_home", out var f) && f.GetBoolean(),
                };
                if (all.Exists(x => x.Id == id)) throw new GameDataException($"{at} står två gånger");
                if (t.Radius is < 0 or > 40 || t.Ticks is < 0 or > 6000 || t.CooldownTicks is < 0 or > 36000 || t.Mood is < 0 or > 1000 || t.SpeedPercent is < 50 or > 300
                    || t.Attack is < 0 or > 100 || t.Hear is < 0 or > 200 || t.EveryTicks < 0 || (t.Kind == TrickKind.Sling && (t.EveryTicks == 0 || t.Ticks == 0))) throw new GameDataException($"{at}: ett tal är orimligt");
                all.Add(t);
            }
            return all.ToArray();
        }
        int home = doc.RootElement.GetProperty("home_radius").GetInt32();
        if (home is < 0 or > 20) throw new GameDataException($"{where}: home_radius ska vara 0 till 20");
        int rest = doc.RootElement.GetProperty("home_seconds").GetInt32();
        if (rest is < 1 or > 600) throw new GameDataException($"{where}: home_seconds ska vara 1 till 600");
        int near = doc.RootElement.GetProperty("leaves_radius").GetInt32(), mood = doc.RootElement.GetProperty("leaves_mood").GetInt32();
        if (near is < 0 or > 20 || mood is < 0 or > 100) throw new GameDataException($"{where}: leaves_radius ska vara 0 till 20 och leaves_mood 0 till 100");
        HeroTrick[] abilities = Read("abilities", true), pocket = Read("pocket", false);
        int hurry = 100;
        foreach (var t in pocket) if (t.Kind == TrickKind.Hurry) hurry = t.SpeedPercent;
        return new HeroRules(abilities, pocket, home, rest * GameState.TicksPerSecond, near, mood) { _off = off.ToArray(), HurryPercent = hurry };
    }

    private static Faction Side(string? name, string at) => name switch
    {
        "torpet" => Sim.Faction.Torpet,
        "storgarden" => Sim.Faction.Storgarden,
        _ => throw new GameDataException($"{at}: okänt läger {name}"),
    };

    private static TrickKind Kind(string? name, string at) => name switch
    {
        "line_up" => TrickKind.LineUp,
        "sling" => TrickKind.Sling,
        "charge" => TrickKind.Charge,
        "cheer" => TrickKind.Cheer,
        "eat" => TrickKind.Eat,
        "scare" => TrickKind.Scare,
        "hurry" => TrickKind.Hurry,
        _ => throw new GameDataException($"{at}: okänd regel {name}"),
    };

    internal void AddToHash(ref StateHasher h)
    {
        h.Add(HomeRadius);
        h.Add(HomeTicks);
        h.Add(LeavesRadius);
        h.Add(LeavesMood);
        h.Add(Abilities.Length);
        foreach (var t in Abilities) t.AddToHash(ref h);
        h.Add(Pocket.Length);
        foreach (var t in Pocket) t.AddToHash(ref h);
    }
}
