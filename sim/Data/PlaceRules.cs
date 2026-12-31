using System;
using System.Collections.Generic;
using System.Text.Json;
using Hallonkriget.Sim.Determinism;

namespace Hallonkriget.Sim.Data;

/// <summary>Ett slags plats, från data/platser.json. Index är platsen i PlaceRules.Kinds. Tider i tick, avstånd i rutor.</summary>
public sealed record PlaceDef(int Index, string Id, string Name)
{
    /// <summary>Klockslaget då platsen betalar, eller -1 för den som aldrig gör det.</summary>
    public int Hour { get; init; } = -1;

    public bool ClosedSundays { get; init; }

    /// <summary>Varorna som gården får i sitt förråd.</summary>
    public GoodAmount[] Gift { get; init; } = Array.Empty<GoodAmount>();

    /// <summary>Humöret som alla på gården får.</summary>
    public int Mood { get; init; }

    /// <summary>Saken i HeroRules.Pocket som gubben får om han står där när platsen betalar, eller -1.</summary>
    public int Pocket { get; init; } = -1;

    /// <summary>Så långt ser vimpeln när valet Sikt är Bara det man ser.</summary>
    public int Sight { get; init; }

    /// <summary>Så långt skjuter gubben uppifrån tornet, eller 0 när platsen inte är något torn.</summary>
    public int TowerRange { get; init; }

    /// <summary>Så ofta får gubben ett nytt skott där uppe.</summary>
    public int TowerReloadTicks { get; init; }

    public bool IsTower => TowerRange > 0;

    /// <summary>Betalar platsen just på det här ticket? Klockan är GameState.Clock.</summary>
    public bool PaysAt(int clock) => Hour >= 0 && clock > 0 && GameClock.Hour(clock) == Hour && GameClock.Hour(clock - 1) != Hour && !(ClosedSundays && GameClock.IsSunday(clock));
}

/// <summary>Reglerna för platserna, från data/platser.json. De används i sim/Places.</summary>
public sealed record PlaceRules(int TakeTicks, int TakeRadius, int ClearRadius, int Room, PlaceDef[] Kinds)
{
    /// <summary>Så många är gubbens gäng på varje gård (enheten med gang i units.json). Noll: inget gäng.</summary>
    public int Gang { get; init; }

    /// <summary>Den i gänget som har vilat färdigt före den här ticken går ut igen. Från och med den stannar den hemma (GameState.GangReturns).</summary>
    public int GangReturnTicks { get; init; }

    /// <summary>Slaget med det här id:t, som i places i kartans fil, eller null.</summary>
    public PlaceDef? Find(string id)
    {
        foreach (var k in Kinds) if (k.Id == id) return k;
        return null;
    }

    internal static PlaceRules Parse(string json, Func<JsonElement, string, string, GoodAmount[]> amounts, HeroRules heroes)
    {
        const string where = "platser.json";
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        var kinds = new List<PlaceDef>();
        foreach (var e in root.GetProperty("places").EnumerateArray())
        {
            string id = e.GetProperty("id").GetString() ?? "", at = $"{where}: {id}";
            int Int(string name, int otherwise) => e.TryGetProperty(name, out var v) ? v.GetInt32() : otherwise;
            bool tower = e.TryGetProperty("tower", out var t);
            var k = new PlaceDef(kinds.Count, id, e.GetProperty("name").GetString() ?? "")
            {
                Hour = Int("hour", -1), ClosedSundays = e.TryGetProperty("closed_sundays", out var cs) && cs.GetBoolean(),
                Gift = amounts(e, "gift", at), Mood = Int("mood", 0), Sight = e.GetProperty("sight").GetInt32(),
                Pocket = e.TryGetProperty("pocket", out var p) ? heroes.PocketIndex(p.GetString() ?? "", at) : -1,
                TowerRange = tower ? t.GetProperty("range").GetInt32() : 0, TowerReloadTicks = tower ? t.GetProperty("reload_seconds").GetInt32() * GameState.TicksPerSecond : 0,
            };
            if (kinds.Exists(x => x.Id == id)) throw new GameDataException($"{at} står två gånger");
            if (k.Hour is < -1 or > 23 || k.Mood is < 0 or > 100) throw new GameDataException($"{at}: hour ska vara 0 till 23 och mood högst 100");
            if (k.Hour < 0 && (k.Gift.Length > 0 || k.Mood > 0 || k.ClosedSundays || e.TryGetProperty("pocket", out _))) throw new GameDataException($"{at} betalar något men har inget klockslag");
            if (k.Sight is < 1 or > SightRules.Farthest) throw new GameDataException($"{at} ser mellan 1 och {SightRules.Farthest} rutor");
            if (tower && (k.TowerRange is < 1 or > 40 || k.TowerReloadTicks is < 1 or > 6000)) throw new GameDataException($"{at}: tornets tal är orimliga");
            kinds.Add(k);
        }
        int Rule(string name, int most) => root.GetProperty(name).GetInt32() is var n && n >= 0 && n <= most ? n : throw new GameDataException($"{where}: {name} ska vara 0 till {most}");
        var rules = new PlaceRules(Rule("take_seconds", 600) * GameState.TicksPerSecond, Rule("take_radius", 10), Rule("clear_radius", 40), Rule("room", 5), kinds.ToArray())
        {
            Gang = Rule("gang", 10),
            GangReturnTicks = Rule("gang_returns_minutes", 24 * 60) * 60 * GameState.TicksPerSecond,
        };
        return rules.TakeTicks > 0 ? rules : throw new GameDataException($"{where}: take_seconds ska vara minst 1");
    }

    internal void AddToHash(ref StateHasher h)
    {
        h.Add(TakeTicks);
        h.Add(TakeRadius);
        h.Add(ClearRadius);
        h.Add(Room);
        h.Add(Gang);
        h.Add(GangReturnTicks);
        h.Add(Kinds.Length);
        foreach (var k in Kinds)
        {
            h.Add(k.Hour);
            h.Add(k.ClosedSundays);
            h.Add(k.Mood);
            h.Add(k.Pocket);
            h.Add(k.Sight);
            h.Add(k.TowerRange);
            h.Add(k.TowerReloadTicks);
            h.Add(k.Gift.Length);
            foreach (var g in k.Gift)
            {
                h.Add(g.Good);
                h.Add(g.Count);
            }
        }
    }
}
