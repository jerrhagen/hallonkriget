using System;
using System.Collections.Generic;
using System.Text.Json;
using Hallonkriget.Sim.Determinism;
using Hallonkriget.Sim.Map;

namespace Hallonkriget.Sim.Data;

/// <summary>
/// Sixten och Major i reglerna. Tider i tick, avstånd i rutor, farten i samma enhet som Person.Speed. FirstTick och EveryTicks
/// är datorns, ett värde per svårighetsgrad.
/// </summary>
public sealed record ScoutRules(int Speed, int FleeSpeed, int WaitTicks, int AwayTicks, int SoldierRadius, int DogRadius, int MeetRadius, int HomeRadius,
    int LandRadius, int ChaseTicks, int TheftTicks, int TheftEveryTicks, int FearRadius, int HenScare, int Bite, int CallRadius, int TableTicks, int TableOneIn)
{
    /// <summary>Det katten helst tar, i ordning. Finns inget av det tar han något annat.</summary>
    public int[] Likes { get; init; } = Array.Empty<int>();
    public int[] FirstTick { get; init; } = Array.Empty<int>();
    public int[] EveryTicks { get; init; } = Array.Empty<int>();
}

/// <summary>Bäraren som blir skrämd: hur långt hen springer, hur fort, och hur länge hen sedan är lugn. FetchRadius: så långt bort hämtas det hen tappade.</summary>
public sealed record FrightRules(int RunTiles, int SpeedPercent, int CalmTicks, int FetchRadius);

/// <summary>Drängens pipa: hur ofta och hur länge, hur många personers plats han tar, och hur länge de bakom väntar.</summary>
public sealed record PipeRules(int EveryTicks, int Ticks, int Room, int WaitTicks, int LateTicks);

/// <summary>Ett djur som inte går förbi sin godsak: suggan och potatisen, Rosa och höet. Unit är enhetens nummer.</summary>
public sealed record TreatRules(int Good, int Unit, int Radius, int Ticks, int FullTicks, int Mood);

/// <summary>Hönan som somnar på stående fot.</summary>
public sealed record NapRules(int BelowPercent, int Ticks, int Mood, int AgainTicks);

/// <summary>
/// De komiska detaljerna som också är regler, från data/humor.json. Reglerna används i sim/Humor och sim/Scouts.
/// </summary>
public sealed record HumorRules(ScoutRules Scouts, FrightRules Fright, PipeRules Pipe, int HappyGood, int HappySlowerPercent, TreatRules[] Treats, NapRules Nap,
    int ChurchFrom, int ChurchTo, int GuestRadius, int GuestStillTicks)
{
    internal static HumorRules Parse(string json, Func<string, string, int> good, IReadOnlyList<UnitDef> units)
    {
        const string where = "humor.json";
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        int Good(JsonElement e) => good(e.GetString() ?? "", where);
        static int Int(JsonElement e, string name) => e.GetProperty(name).GetInt32();
        static int Ticks(JsonElement e, string name) => Int(e, name) * GameState.TicksPerSecond;
        int[] Each(JsonElement list, int unit)
        {
            var result = new int[list.GetArrayLength()];
            if (result.Length != Enum.GetValues<Difficulty>().Length) throw new GameDataException($"{where}: computer ska ha ett värde per svårighetsgrad");
            for (int i = 0; i < result.Length; i++) result[i] = list[i].GetInt32() * unit;
            return result;
        }
        // Tiondels rutor per sekund på gräs, som enheternas fart.
        static int Speed(JsonElement e, string name) => Int(e, name) * TerrainRules.StepCost(Terrain.Clearing, MoveClass.Foot) * Pathfinder.Straight / GameState.TicksPerSecond;

        var s = root.GetProperty("scouts");
        var likes = new List<int>();
        foreach (var g in s.GetProperty("likes").EnumerateArray()) likes.Add(Good(g));
        var computer = s.GetProperty("computer");
        var scouts = new ScoutRules(Speed(s, "speed"), Speed(s, "flee_speed"), Ticks(s, "wait_seconds"), Ticks(s, "away_seconds"), Int(s, "soldier_radius"),
            Int(s, "dog_radius"), Int(s, "meet_radius"), Int(s, "home_radius"), Int(s, "land_radius"), Ticks(s, "chase_seconds"), Ticks(s, "theft_seconds"),
            Ticks(s, "theft_every_seconds"), Int(s, "fear_radius"), Int(s, "hen_scare"), Int(s, "bite"), Int(s, "call_radius"), Ticks(s, "table_seconds"), Int(computer, "table_one_in"))
        {
            Likes = likes.ToArray(),
            FirstTick = Each(computer.GetProperty("first_minute"), 60 * GameState.TicksPerSecond),
            EveryTicks = Each(computer.GetProperty("every_seconds"), GameState.TicksPerSecond),
        };

        var f = root.GetProperty("fright");
        var pipe = root.GetProperty("pipe");
        var happy = root.GetProperty("happy");
        var nap = root.GetProperty("nap");
        var church = root.GetProperty("church");
        var guest = root.GetProperty("guest");
        var treats = new List<TreatRules>();
        foreach (var t in root.GetProperty("treats").EnumerateArray())
        {
            string eater = t.GetProperty("unit").GetString() ?? "";
            int unit = -1;
            foreach (var u in units) if (u.Id == eater) unit = u.Index;
            if (unit < 0 || treats.Exists(x => x.Unit == unit)) throw new GameDataException($"{where}: treats: {eater} finns inte, eller står två gånger");
            treats.Add(new TreatRules(Good(t.GetProperty("good")), unit, Int(t, "radius"), Ticks(t, "seconds"), Ticks(t, "full_seconds"), Int(t, "mood")));
        }

        var rules = new HumorRules(scouts,
            new FrightRules(Int(f, "run_tiles"), Int(f, "speed_percent"), Ticks(f, "calm_seconds"), Int(f, "fetch_radius")),
            new PipeRules(Ticks(pipe, "every_seconds"), Ticks(pipe, "seconds"), Int(pipe, "room"), Ticks(pipe, "wait_seconds"), Ticks(pipe, "late_seconds")),
            Good(happy.GetProperty("good")), Int(happy, "slower_percent"),
            treats.ToArray(),
            new NapRules(Int(nap, "below_percent"), Ticks(nap, "seconds"), Int(nap, "mood"), Ticks(nap, "again_seconds")),
            Int(church, "from_hour"), Int(church, "to_hour"), Int(guest, "radius"), Ticks(guest, "still_seconds"));
        if (scouts.Speed < 1 || scouts.FleeSpeed < 1 || scouts.TableOneIn < 1 || rules.Fright.SpeedPercent < 1 || rules.Pipe.EveryTicks <= rules.Pipe.Ticks || rules.Pipe.Room < 1
            || rules.HappySlowerPercent is < 0 or > 90 || rules.ChurchFrom < 0 || rules.ChurchTo > 24 || rules.ChurchTo < rules.ChurchFrom)
            throw new GameDataException($"{where}: siffrorna går inte ihop");
        return rules;
    }

    /// <summary>Det djuret inte går förbi, eller null.</summary>
    public TreatRules? TreatFor(int unit)
    {
        foreach (var t in Treats) if (t.Unit == unit) return t;
        return null;
    }

    internal void AddToHash(ref StateHasher h)
    {
        var s = Scouts;
        foreach (int n in new[] { s.Speed, s.FleeSpeed, s.WaitTicks, s.AwayTicks, s.SoldierRadius, s.DogRadius, s.MeetRadius, s.HomeRadius, s.LandRadius, s.ChaseTicks, s.TheftTicks,
                     s.TheftEveryTicks, s.FearRadius, s.HenScare, s.Bite, s.CallRadius, s.TableTicks, s.TableOneIn, s.Likes.Length }) h.Add(n);
        foreach (int g in s.Likes) h.Add(g);
        foreach (int n in s.FirstTick) h.Add(n);
        foreach (int n in s.EveryTicks) h.Add(n);
        foreach (int n in new[] { Fright.RunTiles, Fright.SpeedPercent, Fright.CalmTicks, Fright.FetchRadius, Pipe.EveryTicks, Pipe.Ticks, Pipe.Room, Pipe.WaitTicks, Pipe.LateTicks,
                     HappyGood, HappySlowerPercent, Treats.Length,
                     Nap.BelowPercent, Nap.Ticks, Nap.Mood, Nap.AgainTicks, ChurchFrom, ChurchTo, GuestRadius, GuestStillTicks }) h.Add(n);
        foreach (var t in Treats)
            foreach (int n in new[] { t.Good, t.Unit, t.Radius, t.Ticks, t.FullTicks, t.Mood }) h.Add(n);
    }
}
