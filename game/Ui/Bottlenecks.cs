using System;
using System.Collections.Generic;
using System.Linq;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Data;

namespace Hallonkriget.Game.Ui;

/// <summary>Ett hus som har stått still: vad det mest berodde på, hur många sekunder sammanlagt, och om det står så just nu.</summary>
public sealed record Bottleneck(Building House, Idleness Why, int Seconds, bool Now);

/// <summary>
/// Vad ett hus tid har gått till, i sekunder. Why är det som mest har stoppat det, och Seconds där hur länge, eller null när inget har gjort det.
/// </summary>
public sealed record HouseShare(Building House, int Work, int Short, int Full, int Vacant, int Away, Bottleneck? Why)
{
    public int All => Work + Short + Full + Vacant + Away;

    /// <summary>Delen av tiden som huset har arbetat, 0–1.</summary>
    public float Working => Work / (float)All;
}

/// <summary>
/// De egna husen som har stått still mest de senaste tio minuterna, för bladet i förrådsfliken (StockPage). En gång i sekunden frågas
/// varje hus varför det inte arbetar (Idleness), och svaren sparas i tio minuter. Räkningen är gränssnittets egen: den börjar tom i en ny
/// match, efter en laddning och där man hoppar till i en repris, och simuleringen vet inget om den. Utan Godot, så att den provas av
/// sim.tests (Diary).
///
/// Samma frågor ger också vad varje hus tid har gått till, de senaste tio minuterna och hela matchen, för sidan Hela gården (FarmPage).
/// </summary>
public sealed class Bottlenecks
{
    /// <summary>Så många sekunder bakåt räknas.</summary>
    public const int Window = 600;

    /// <summary>Kortare än så är vanlig väntan mellan två lass.</summary>
    public const int Least = 60;

    /// <summary>Så många hus visas.</summary>
    public const int Most = 5;

    private readonly List<ushort[]> _seconds = new(); // per hus: orsaken i varje sekund, eller 0
    private readonly List<byte[]> _times = new(); // per hus: HouseTime i varje sekund
    private readonly List<int[]> _allTimes = new(); // per hus och HouseTime: sekunder i hela matchen
    private readonly List<Dictionary<ushort, int>> _allReasons = new(); // per hus: sekunder i hela matchen för varje orsak
    private int _last = -1, _first = -1;
    private (int At, byte Player, List<Bottleneck> Houses) _worst = (-1, 0, new());

    /// <summary>Så många sekunder har räknats, högst hela tiden som visas.</summary>
    public int Counted => _last < 0 ? 0 : Math.Min(Window, _last - _first);

    /// <summary>Sekunderna sedan räkningen började.</summary>
    public int Whole => _last < 0 ? 0 : _last - _first;

    public void Clear()
    {
        _seconds.Clear();
        _times.Clear();
        _allTimes.Clear();
        _allReasons.Clear();
        _last = _first = -1;
        _worst = (-1, 0, new());
    }

    /// <summary>Anropas efter varje tick. Gör något en gång i sekunden.</summary>
    public void Update(GameState s, byte player)
    {
        int now = s.TickCount / GameState.TicksPerSecond;
        if (now == _last) return;
        if (now < _last) Clear();
        // Mot andra kan några tick köras på en gång. Om sekunderna som hoppades över vet vi ingenting.
        for (int t = _last < 0 ? now : Math.Max(_last + 1, now - Window + 1); t <= now; t++)
        {
            foreach (var house in _seconds) house[t % Window] = 0;
            foreach (var house in _times) house[t % Window] = 0;
        }
        _last = now;
        if (_first < 0) _first = now;
        while (_seconds.Count < s.Buildings.Count)
        {
            _seconds.Add(new ushort[Window]);
            _times.Add(new byte[Window]);
            _allTimes.Add(new int[Enum.GetValues<HouseTime>().Length]);
            _allReasons.Add(new());
        }
        foreach (var b in s.Buildings)
        {
            if (b.Owner != player) continue;
            var why = Idleness.Of(s, b);
            var time = Idleness.Time(s, b, why);
            _times[b.Id][now % Window] = (byte)time;
            _allTimes[b.Id][(int)time]++;
            if (!why.IsStop) continue;
            ushort code = _seconds[b.Id][now % Window] = Code(why);
            _allReasons[b.Id][code] = _allReasons[b.Id].GetValueOrDefault(code) + 1;
        }
    }

    /// <summary>
    /// Alla egna hus som gör varor och vad deras tid har gått till, det som har arbetat minst först. whole är hela matchen, annars de senaste
    /// tio minuterna. taken tar med husen som någon annan har tagit, för den som tittar tillbaka på en match som är slut.
    /// </summary>
    public List<HouseShare> Shares(GameState s, byte player, bool whole, bool taken = false)
    {
        var found = new List<HouseShare>();
        foreach (var b in s.Buildings)
        {
            if (b.Owner != player || b.Stage != BuildingStage.Done || (b.IsTaken && !taken) || b.Id >= _times.Count) continue;
            var time = _allTimes[b.Id];
            if (!whole)
            {
                time = new int[time.Length];
                foreach (byte t in _times[b.Id]) time[t]++;
            }
            int Of(HouseTime t) => time[(int)t];
            var reasons = whole ? _allReasons[b.Id] : _seconds[b.Id].Where(c => c != 0).GroupBy(c => c).ToDictionary(g => g.Key, g => g.Count());
            Bottleneck? most = null;
            if (reasons.Count > 0)
            {
                var (code, seconds) = reasons.OrderByDescending(r => r.Value).ThenBy(r => r.Key).First();
                most = new(b, Why(code), seconds, _seconds[b.Id][_last % Window] == code);
            }
            var share = new HouseShare(b, Of(HouseTime.Work), Of(HouseTime.Short), Of(HouseTime.Full), Of(HouseTime.Vacant), Of(HouseTime.Away), most);
            if (share.All > 0) found.Add(share);
        }
        return found.OrderBy(f => f.Working).ThenBy(f => f.House.Id).ToList();
    }

    /// <summary>Huset som har stått längst av den orsaken och för den varan de senaste tio minuterna, och i hur många sekunder.</summary>
    public (Building? House, int Seconds) Longest(GameState s, IdleKind kind, int good)
    {
        ushort code = Code(new(kind, good));
        (Building? House, int Seconds) most = (null, 0);
        for (int id = 0; id < _seconds.Count; id++)
            if (_seconds[id].Count(c => c == code) is var n && n > most.Seconds) most = (s.Buildings[id], n);
        return most;
    }

    /// <summary>Husen som har stått still mest, det värsta först. Räknas om en gång i sekunden, hur ofta någon än frågar.</summary>
    public List<Bottleneck> Worst(GameState s, byte player)
    {
        if (_last < 0) return new();
        if (_worst.At == _last && _worst.Player == player) return _worst.Houses;
        var found = new List<Bottleneck>();
        foreach (var b in s.Buildings)
        {
            if (b.Owner != player || b.Stage != BuildingStage.Done || b.IsTaken || b.Id >= _seconds.Count) continue;
            var reasons = _seconds[b.Id].Where(c => c != 0).GroupBy(c => c).Select(g => (Code: g.Key, Seconds: g.Count())).OrderByDescending(g => g.Seconds).ThenBy(g => g.Code).ToList();
            int all = reasons.Sum(r => r.Seconds);
            if (all >= Least) found.Add(new Bottleneck(b, Why(reasons[0].Code), all, _seconds[b.Id][_last % Window] == reasons[0].Code));
        }
        _worst = (_last, player, found.OrderByDescending(f => f.Seconds).ThenBy(f => f.House.Id).Take(Most).ToList());
        return _worst.Houses;
    }

    private static ushort Code(Idleness why) => (ushort)((int)why.Kind << 8 | why.Good + 1);
    private static Idleness Why(ushort code) => new((IdleKind)(code >> 8), (code & 255) - 1);

    /// <summary>"Bagarstugan väntar på mjöl", och när det har gått över "Bagarstugan väntade på mjöl".</summary>
    public static string Text(GameData data, Bottleneck stop) => $"{stop.House.Def.Name} {Reason(data, stop)}";

    /// <summary>"väntar på mjöl".</summary>
    public static string Reason(GameData data, Bottleneck stop)
    {
        var (house, why, now) = (stop.House.Def, stop.Why, stop.Now);
        string good = why.Good >= 0 ? PersonTexts.Goods(data, why.Good, 2) : "";
        return why.Kind switch
        {
            IdleKind.Vacant => $"{(now ? "saknar" : "saknade")} {data.Professions[data.ProfessionIndex(house.Worker!)].Name.ToLowerInvariant()}",
            IdleKind.Full => $"{(now ? "har" : "hade")} fullt med {good}",
            IdleKind.Goods => $"{(now ? "väntar" : "väntade")} på {good}",
            IdleKind.Locked => $"{(now ? "har" : "hade")} spärrat {good}",
            IdleKind.NoPay => $"{(now ? "har" : "hade")} inget att betala med",
            IdleKind.Bare => $"{(now ? "hittar" : "hittade")} inget i närheten",
            IdleKind.Thicket => $"{(now ? "kommer" : "kom")} inte åt snåret",
            _ => throw new ArgumentOutOfRangeException(nameof(stop), why.Kind, "inget som stoppar ett hus"),
        };
    }

    /// <summary>"6 min".</summary>
    public static string Minutes(int seconds) => $"{Math.Max(1, (seconds + 30) / 60)} min";
}
