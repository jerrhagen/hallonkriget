using System;
using System.Collections.Generic;
using System.Linq;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Game.Ui;

/// <summary>Hur det står till med en vara, det värsta först.</summary>
public enum GoodState : byte
{
    /// <summary>Förråden är tomma, och varan har gått åt eller väntas på.</summary>
    Gone,
    /// <summary>Den räcker i mindre än tio minuter till, om det fortsätter så här.</summary>
    Ending,
    /// <summary>Den blir liggande: ett hus har stått med fullt utlager av den en tredjedel av tiden, fast det finns plats i förråden.</summary>
    Heaping,
    /// <summary>Förråden har så mycket av den som de tar emot, och därför står huset som gör den med fullt. Det är inget att göra åt.</summary>
    Plenty,
    Fine,
}

/// <summary>Varför det som husen gör blir liggande, om det gör det.</summary>
public enum StoreNote : byte
{
    /// <summary>Förråden har plats, och det mesta blir hämtat.</summary>
    Room,
    /// <summary>Förråden är fulla, på några varor när.</summary>
    Full,
    /// <summary>Förråden har plats, men bärarna hinner inte hämta det som är klart.</summary>
    Carriers,
}

/// <summary>
/// En vara i gårdens räkenskaper: hur mycket som har kommit in (gjort, köpt eller fått), hur mycket som har gått åt, vad som ligger i
/// förråden nu, när den tar slut (Minutes) om det fortsätter så här, och huset som har stått längst med fullt av den (FullIn).
/// </summary>
public sealed record GoodFlow(int Good, int In, int Out, int Stored, GoodState State, int Minutes = 0, Building? FullIn = null);

/// <summary>
/// Gårdens räkenskaper, för sidan Hela gården (FarmPage): vad som har gjorts och gått åt av varje vara, och hur folk, soldater och förråd har
/// ändrats under matchen. En gång i sekunden räknas allt gården har, i husen och i folkets händer. Det som har gjorts vet simuleringen
/// (Player.Produced), och skillnaden mellan det och det som finns kvar har gått åt: till andra varor, byggen, mat, utrustning och betalning.
/// Följer ett hus eller dess varor med till grannen är det inget som har gått åt.
///
/// Räkningen är gränssnittets egen, som Bottlenecks: den börjar tom i en ny match, efter en laddning och där man hoppar till i en repris, och
/// simuleringen vet inget om den. Utan Godot, så att den provas av sim.tests (Diary).
/// </summary>
public sealed class FarmBooks
{
    /// <summary>Sekunder mellan punkterna i kurvorna.</summary>
    public const int Step = 10;

    /// <summary>Kortare än så säger räkningen inget om när en vara tar slut.</summary>
    private const int Least = 120;

    /// <summary>En punkt i kurvorna: folket (samma tal som i raden överst), soldaterna och djuren i fält, och varorna i förråden.</summary>
    public sealed record Point(int Second, int People, int Soldiers, int[] Stored);

    private readonly List<Point> _points = new();
    private int[][] _in = Array.Empty<int[]>(), _out = Array.Empty<int[]>(); // per sekund i fönstret och vara
    private int[] _allIn = Array.Empty<int>(), _allOut = Array.Empty<int>(), _had = Array.Empty<int>(), _made = Array.Empty<int>(), _has = Array.Empty<int>();
    private readonly (int Idle, int All)[] _carriers = new (int, int)[Bottlenecks.Window]; // per sekund: bärarna som inte hade något att göra, och alla
    private readonly List<bool> _lost = new(); // husen som var tagna förra gången
    private int _last = -1, _first = -1, _player = -1;

    /// <summary>Kurvornas punkter för hela matchen, eller de senaste tio minuterna.</summary>
    public IReadOnlyList<Point> Curve(bool whole) => whole ? _points : _points.Where(p => p.Second >= _last - Bottlenecks.Window).ToList();

    /// <summary>Hur mycket som ligger i gårdens förråd, och hur mycket de rymmer.</summary>
    public static (int Stored, int Room) Room(GameState s, byte player)
    {
        int stored = 0, room = 0;
        foreach (var b in s.Buildings)
            if (b.Owner == player && b.Def.IsStorage && b.Stage == BuildingStage.Done && !b.IsTaken) (stored, room) = (stored + b.StoredTotal, room + b.Def.Storage);
        return (stored, room);
    }

    /// <summary>Är förråden fulla, på några varor när? Någon hämtar alltid något, och då ska bladet inte byta besked fram och tillbaka.</summary>
    public static bool AreFull((int Stored, int Room) stores) => stores.Room > 0 && stores.Room - stores.Stored <= stores.Room / 25;

    /// <summary>Ett förråd tar bara emot överskott av en vara upp till en gräns (GameState.SurplusShareDivisor). Har alla nått den?</summary>
    public static bool HasEnough(GameState s, byte player, int good)
    {
        bool any = false;
        foreach (var b in s.Buildings)
        {
            if (b.Owner != player || !b.Def.IsStorage || b.Stage != BuildingStage.Done || b.IsTaken) continue;
            any = true;
            if (!AreFull((b.StoredTotal, b.Def.Storage)) && b.OutputCount(good) < Math.Min(GameState.SurplusMax, b.Def.Storage / GameState.SurplusShareDivisor)) return false;
        }
        return any;
    }

    /// <summary>
    /// Raden överst på bladet: är det förråden eller bärarna som gör att något blir liggande? Bärarna är det när ett hus har haft fullt i en
    /// tredjedel av de senaste tio minuterna och har det nu, och i snitt färre än en av tio bärare har varit ledig. Mellan två lass står var och
    /// en still en kort stund, också när de är för få.
    /// </summary>
    public StoreNote Note(GameState s, byte player, Bottlenecks stops)
    {
        if (AreFull(Room(s, player))) return StoreNote.Full;
        int counted = Math.Min(Bottlenecks.Window, _last - _first);
        if (counted < Least || player != _player || _carriers.Sum(c => c.Idle) * 10 >= _carriers.Sum(c => c.All)) return StoreNote.Room;
        bool lies = stops.Shares(s, player, whole: false).Any(h => h.Full * 3 >= counted && h.Why is { Now: true, Why.Kind: IdleKind.Full } why && !HasEnough(s, player, why.Why.Good));
        return lies ? StoreNote.Carriers : StoreNote.Room;
    }

    /// <summary>Kurvornas punkter, den äldsta först.</summary>
    public IReadOnlyList<Point> Points => _points;

    public void Clear()
    {
        _points.Clear();
        _lost.Clear();
        _last = _first = _player = -1;
    }

    /// <summary>Anropas efter varje tick. Gör något en gång i sekunden.</summary>
    public void Update(GameState s, byte player)
    {
        int now = s.TickCount / GameState.TicksPerSecond;
        if (now == _last && player == _player) return;
        if (now < _last || player != _player) Clear();
        bool starts = _last < 0;
        if (starts) Start(s, player, now);
        for (int t = starts ? now : Math.Max(_last + 1, now - Bottlenecks.Window + 1); t <= now; t++)
        {
            Array.Clear(_in[t % Bottlenecks.Window]);
            Array.Clear(_out[t % Bottlenecks.Window]);
            _carriers[t % Bottlenecks.Window] = default;
        }
        Array.Clear(_has);
        Count(s, player, _has);
        var produced = s.Players[player].Produced;
        // När ett hus byter ägare följer varorna i det med. Då börjar räkningen om från det som finns, och det gör den efter ett hopp i tiden.
        bool passes = !HasNewOwner(s, player) && !starts && now - _last < Step;
        for (int g = 0; g < _has.Length; g++)
        {
            int made = produced[g] - _made[g], rest = _has[g] - _had[g] - made;
            if (passes)
            {
                Add(_in, _allIn, now, g, made + Math.Max(0, rest));
                Add(_out, _allOut, now, g, Math.Max(0, -rest));
            }
            (_made[g], _had[g]) = (produced[g], _has[g]);
        }
        foreach (var p in s.People)
        {
            if (p.Owner != player || p.Role != PersonRole.Carrier) continue;
            ref var carriers = ref _carriers[now % Bottlenecks.Window];
            carriers.All++;
            if (p.Job == PersonJob.Idle) carriers.Idle++;
        }
        _last = now;
        // Den sista punkten är alltid den här sekunden, så att kurvan slutar på samma tal som varorna. Var tionde sekund får den ligga kvar.
        var point = Take(s, player, now);
        if (_points.Count > 1 && now - _points[^2].Second <= Step) _points[^1] = point;
        else _points.Add(point);
    }

    private static void Add(int[][] recent, int[] all, int now, int good, int count)
    {
        recent[now % Bottlenecks.Window][good] += count;
        all[good] += count;
    }

    private void Start(GameState s, byte player, int now)
    {
        int goods = s.Data.Goods.Count;
        (_player, _first) = (player, now);
        int[][] Seconds() => Enumerable.Range(0, Bottlenecks.Window).Select(_ => new int[goods]).ToArray();
        if (_has.Length != goods) (_in, _out) = (Seconds(), Seconds());
        foreach (var second in _in.Concat(_out)) Array.Clear(second);
        (_allIn, _allOut, _had, _made, _has) = (new int[goods], new int[goods], new int[goods], new int[goods], new int[goods]);
    }

    private bool HasNewOwner(GameState s, byte player)
    {
        bool changed = false;
        for (int i = 0; i < s.Buildings.Count; i++)
        {
            bool lost = s.Buildings[i].IsTaken;
            if (i >= _lost.Count) _lost.Add(lost);
            else if (_lost[i] != lost)
            {
                _lost[i] = lost;
                changed |= s.Buildings[i].Owner == player;
            }
        }
        return changed;
    }

    /// <summary>Allt gården har: i husen, i folkets händer och på brickorna, och det katten eller hunden bär. Det som har burits till ett bygge har gått åt.</summary>
    private static void Count(GameState s, byte player, int[] has)
    {
        foreach (var b in s.Buildings)
        {
            if (b.Owner != player || b.IsTaken || b.Stage != BuildingStage.Done) continue;
            for (int g = 0; g < has.Length; g++) has[g] += b.InputCount(g) + b.OutputCount(g);
        }
        int coffee = s.Data.GoodIndex("kaffe"), surrogate = s.Data.GoodIndex("surrogatkaffe");
        foreach (var p in s.People)
        {
            if (p.Owner != player) continue;
            if (p.Carrying >= 0) has[p.Carrying] += p.CarryingCount;
            has[coffee] += p.TrayCoffee;
            has[surrogate] += p.TraySurrogate;
            if (p.TrayFoodGood >= 0) has[p.TrayFoodGood] += p.TrayFood;
        }
        if (s.ScoutOf(player) is { Carrying: >= 0 } scout) has[scout.Carrying]++;
    }

    private static Point Take(GameState s, byte player, int now)
    {
        var stored = new int[s.Data.Goods.Count];
        foreach (var b in s.Buildings)
            if (b.Owner == player && b.Def.IsStorage && b.Stage == BuildingStage.Done && !b.IsTaken)
                for (int g = 0; g < stored.Length; g++) stored[g] += b.OutputCount(g);
        int soldiers = 0;
        foreach (var p in s.People)
            if (p.Owner == player && p.Role == PersonRole.Soldier) soldiers++;
        return new(now, s.Population(player), soldiers, stored);
    }

    /// <summary>
    /// Varorna som gården har, gör eller använder: först de som är slut, tar slut eller inte får plats, sedan resten i order, som är
    /// varornas ordning på sidan. whole är hela matchen, annars de senaste tio minuterna. Hur det står till gäller alltid de senaste tio.
    /// </summary>
    public List<GoodFlow> Flows(GameState s, byte player, bool whole, Bottlenecks stops, IReadOnlyList<int> order)
    {
        var flows = new List<GoodFlow>();
        if (_last < 0 || player != _player) return flows;
        var stored = Take(s, player, _last).Stored;
        int[] recentIn = Sum(_in), recentOut = Sum(_out);
        int counted = Math.Min(Bottlenecks.Window, _last - _first);
        // Är förråden fulla blir allt liggande, och det är en sak att säga och inte en för varje vara.
        bool hasRoom = !AreFull(Room(s, player));
        foreach (int g in order)
        {
            int spare = recentOut[g] - recentIn[g];
            int minutes = spare > 0 && counted >= Least ? (int)((long)stored[g] * counted / spare / 60) : int.MaxValue;
            bool wanted = stops.Longest(s, IdleKind.Goods, g).Seconds >= Bottlenecks.Least;
            var (fullIn, full) = stops.Longest(s, IdleKind.Full, g);
            var state = stored[g] == 0 && (wanted || spare > 0) ? GoodState.Gone
                : stored[g] > 0 && minutes < 10 ? GoodState.Ending
                : !hasRoom || full < Math.Max(Bottlenecks.Least, counted / 3) ? GoodState.Fine
                : HasEnough(s, player, g) ? GoodState.Plenty : GoodState.Heaping;
            var flow = new GoodFlow(g, whole ? _allIn[g] : recentIn[g], whole ? _allOut[g] : recentOut[g], stored[g], state, state == GoodState.Ending ? Math.Max(1, minutes) : 0, state == GoodState.Heaping ? fullIn : null);
            if (flow.In > 0 || flow.Out > 0 || flow.Stored > 0 || full > 0 || state != GoodState.Fine) flows.Add(flow);
        }
        return flows.OrderBy(f => f.State).ToList(); // OrderBy behåller ordningen bland de lika.
    }

    private static int[] Sum(int[][] seconds)
    {
        var sum = new int[seconds[0].Length];
        foreach (var second in seconds)
            for (int g = 0; g < sum.Length; g++) sum[g] += second[g];
        return sum;
    }
}
