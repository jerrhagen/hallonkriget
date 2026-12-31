using System.Globalization;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Events;
using Hallonkriget.Sim.People;

/// <summary>
/// När kriget börjar och hur det går till: den första soldaten, det första slaget mellan två gårdars folk, det första förlorade huset, och
/// hur många strider det blir och hur länge var och en varar. Skrivs ut av dator och nyborjare.
/// En strid är slag och skott med mindre än tjugo sekunder emellan, var på kartan de än är. Gubbarnas skott räknas för sig: de är ute
/// ensamma långt före soldaterna i en match med platser.
/// </summary>
public sealed class WarNotes
{
    /// <summary>Så länge efter det senaste slaget är striden slut.</summary>
    private const int Pause = 20 * GameState.TicksPerSecond;

    /// <summary>Den som är ute före den här minuten är tidig, och det är dit den låtsade nybörjaren ska få vara i fred.</summary>
    private const int Early = 20;

    /// <summary>En strid: från det första slaget till det sista, i tick, och hur många som gick hem under tiden, per spelare.</summary>
    public sealed record Fight(int From, int To, int[] WentHome);

    /// <summary>
    /// Ett möte vid en plats: slag och skott inom Nearby rutor från den, också gubbarnas. Hur många olika som var med, hur många av dem
    /// som inte var gubbar, och hur många som gick hem.
    /// </summary>
    public sealed record Meeting(int From, int To, int People, int Others, int WentHome);

    private const int Nearby = 10;
    public readonly List<Meeting> Meetings = new();
    private readonly HashSet<int> _there = new(), _others = new();
    private int _metFrom = -1, _metLast = -1, _metHome;

    /// <summary>Vimplarna som hissades före minut Early, och så många av dem som tog ner grannens.</summary>
    public int Flags, FlagsTurned;

    /// <summary>Tick, eller -1 när det aldrig hände. FirstSoldier är den första som rustas i en loge: vakten från start räknas inte. LostHouse är per spelare.</summary>
    public int FirstSoldier = -1, FirstStrike = -1, FirstHero = -1;
    public readonly int[] LostHouse;
    public readonly List<Fight> Fights = new();
    private int _from = -1, _last = -1;
    private int[] _home;

    /// <summary>Humöret i procent hos dem som har stått i hallonsnåret utan att slåss, efter varje hel minut där.</summary>
    public readonly SortedDictionary<int, (int Sum, int Count)> MoodAtThicket = new();
    private readonly Dictionary<int, int> _standing = new();

    public WarNotes(int players) => (LostHouse, _home) = (Enumerable.Repeat(-1, players).ToArray(), new int[players]);

    /// <summary>Efter varje tick.</summary>
    public void Listen(GameState s)
    {
        foreach (var e in s.Events)
        {
            if (e.Kind == GameEventKind.Taken && s.Buildings[e.Building].Owner is var owner && LostHouse[owner] < 0) LostHouse[owner] = s.TickCount;
            if (e.Kind == GameEventKind.GaveUp && _from >= 0 && e.Unit >= 0 && !s.Data.Units[e.Unit].Hero) _home[e.Player]++;
            if (e.Kind == GameEventKind.GaveUp && _metFrom >= 0 && e.Unit >= 0) _metHome++;
            if (e.Kind == GameEventKind.PlaceTaken && s.TickCount < Early * 60 * GameState.TicksPerSecond) (Flags, FlagsTurned) = (Flags + 1, FlagsTurned + (e.Target >= 0 ? 1 : 0));
            if (e.Kind is not (GameEventKind.Strike or GameEventKind.Shot) || e.Target < 0 || e.Person < 0) continue;
            MeetAt(s, e);
            if (IsHero(s, e.Person) || IsHero(s, e.Target))
            {
                if (FirstHero < 0) FirstHero = s.TickCount;
                continue;
            }
            if (FirstStrike < 0) FirstStrike = s.TickCount;
            if (_from < 0) (_from, _home) = (s.TickCount, new int[_home.Length]);
            _last = s.TickCount;
        }
        if (_from >= 0 && s.TickCount - _last > Pause) EndFight();
        if (_metFrom >= 0 && s.TickCount - _metLast > Pause) EndMeeting();
        if (s.TickCount % GameState.TicksPerSecond != 0) return;
        if (FirstSoldier < 0 && s.Players.Any(p => s.Data.Units.Any(u => !u.Server && p.Equipped[u.Index] > 0))) FirstSoldier = s.TickCount;
        if (!s.HasThicketVictory) return;
        foreach (var p in s.People)
        {
            if (p.Role != PersonRole.Soldier || p.Unit < 0 || !s.Data.Units[p.Unit].TakesHouses || s.Data.Units[p.Unit].Recruits == 0) continue;
            if (!s.IsAtThicket(p.Tile) || p.CombatTicks > 0 || p.Job != PersonJob.Soldiering)
            {
                _standing.Remove(p.Id);
                continue;
            }
            int seconds = _standing[p.Id] = _standing.GetValueOrDefault(p.Id) + 1;
            if (seconds % 60 != 1 || seconds > 601) continue;
            var (sum, count) = MoodAtThicket.GetValueOrDefault(seconds / 60);
            MoodAtThicket[seconds / 60] = (sum + p.Mood * 100 / s.Data.Units[p.Unit].Mood, count + 1);
        }
    }

    private void MeetAt(GameState s, GameEvent e)
    {
        if (s.Places.Count == 0 || s.People.FirstOrDefault(p => p.Id == e.Person) is not { } at || !s.Places.Any(p => Math.Max(Math.Abs(p.Tile.X - at.Tile.X), Math.Abs(p.Tile.Y - at.Tile.Y)) <= Nearby)) return;
        if (_metFrom < 0)
        {
            (_metFrom, _metHome) = (s.TickCount, 0);
            _there.Clear();
            _others.Clear();
        }
        _metLast = s.TickCount;
        foreach (int id in new[] { e.Person, e.Target })
        {
            _there.Add(id);
            if (!IsHero(s, id)) _others.Add(id);
        }
    }

    /// <summary>När matchen är slut: den strid och det möte som pågick räknas också.</summary>
    public void End()
    {
        EndFight();
        EndMeeting();
    }

    private void EndMeeting()
    {
        if (_metFrom >= 0) Meetings.Add(new Meeting(_metFrom, _metLast, _there.Count, _others.Count, _metHome));
        _metFrom = -1;
    }

    private void EndFight()
    {
        if (_from >= 0) Fights.Add(new Fight(_from, _last, _home));
        _from = -1;
    }

    private static bool IsHero(GameState s, int person) => s.People.FirstOrDefault(p => p.Id == person) is { Unit: >= 0 } p && s.Data.Units[p.Unit].Hero;

    private static string One(double n) => n.ToString("0.0", CultureInfo.InvariantCulture);

    /// <summary>Hälften före, den tidigaste tiondelen, och i hur många av matcherna det hände.</summary>
    private static string When(IReadOnlyList<int> ticks)
    {
        var those = ticks.Where(t => t >= 0).Order().ToList();
        if (those.Count == 0) return "aldrig";
        string Clock(int t) => $"{t / 600}:{t / 10 % 60:00}";
        return $"{Clock(those[those.Count / 2])} (en tiondel före {Clock(those[those.Count / 10])}{(those.Count < ticks.Count ? $", i {Tournament.Percent(those.Count, ticks.Count)}" : "")})";
    }

    /// <summary>Raderna för alla matcher. player är den vars första förlorade hus räknas, eller null för den första av alla.</summary>
    public static void Report(IReadOnlyList<WarNotes> notes, Func<int, int>? player = null)
    {
        int n = notes.Count;
        int minute = 60 * GameState.TicksPerSecond;
        var lost = notes.Select((w, i) => player is null ? w.LostHouse.Where(t => t >= 0).DefaultIfEmpty(-1).Min() : w.LostHouse[player(i)]).ToList();
        Console.WriteLine($"Kriget: första soldaten ur en loge {When(notes.Select(w => w.FirstSoldier).ToList())}. Första slaget {When(notes.Select(w => w.FirstStrike).ToList())}, " +
            $"före minut 15 i {Tournament.Percent(notes.Count(w => w.FirstStrike >= 0 && w.FirstStrike < 15 * minute), n)}. Första förlorade huset {When(lost)}, " +
            $"före minut {Early} i {Tournament.Percent(lost.Count(t => t >= 0 && t < Early * minute), n)}.");
        if (notes.Any(w => w.FirstHero >= 0)) Console.WriteLine($"  En gubbe var med i sin första strid {When(notes.Select(w => w.FirstHero).ToList())}.");
        if (notes.Any(w => w.Flags > 0))
        {
            var early = notes.SelectMany(w => w.Meetings.Where(m => m.From < Early * minute)).ToList();
            Console.WriteLine($"  Platserna före minut {Early}: {One(notes.Average(w => w.Flags))} vimplar hissade per match, {One(notes.Average(w => w.FlagsTurned))} av dem i stället för grannens. " +
                $"Första mötet vid en plats {When(notes.Select(w => w.Meetings.Count > 0 ? w.Meetings[0].From : -1).ToList())}, före minut 10 i {Tournament.Percent(notes.Count(w => w.Meetings.Any(m => m.From < 10 * minute)), n)}. " +
                $"{One((double)early.Count / n)} möten per match" + (early.Count == 0 ? "." : $": {early.Average(m => (m.To - m.From) / 10.0):F0} s, {One(early.Average(m => m.People))} med (utom gubbarna {One(early.Average(m => m.Others))}), {One(early.Average(m => m.WentHome))} går hem."));
        }
        var spans = new[] { (0, 15), (15, 30), (30, 45), (45, 120) };
        Console.WriteLine("  Strider per match: " + string.Join(", ", spans.Select(x =>
        {
            var those = notes.SelectMany(w => w.Fights).Where(f => f.From >= x.Item1 * minute && f.From < x.Item2 * minute).ToList();
            return $"minut {x.Item1}–{x.Item2} {One((double)those.Count / n)}" + (those.Count == 0 ? "" : $" ({those.Average(f => (f.To - f.From) / 10.0):F0} s, {One(those.Average(f => f.WentHome.Sum()))} går hem)");
        })) + ".");
        var first = notes.Select((w, i) => (w.Fights, Me: player?.Invoke(i) ?? -1)).Where(x => x.Me >= 0 && x.Fights.Count > 0).Select(x => (Ours: x.Fights[0].WentHome[x.Me], Theirs: x.Fights[0].WentHome.Sum() - x.Fights[0].WentHome[x.Me])).ToList();
        if (first.Count > 0) Console.WriteLine($"  I den första striden gick {One(first.Average(f => f.Ours))} av våra hem och {One(first.Average(f => f.Theirs))} av grannens. Fler av våra än av grannens: {Tournament.Percent(first.Count(f => f.Ours > f.Theirs), first.Count)}.");
        var mood = Enumerable.Range(0, 7).Select(m => (Minute: m, Now: notes.Aggregate((Sum: 0L, Count: 0), (a, w) => w.MoodAtThicket.TryGetValue(m, out var v) ? (a.Sum + v.Sum, a.Count + v.Count) : a))).Where(x => x.Now.Count >= 5);
        if (mood.Any()) Console.WriteLine("  Humöret hos dem som står i snåret utan att slåss, minut för minut: " + string.Join(", ", mood.Select(x => $"{x.Now.Sum / x.Now.Count} %")) + ".");
    }
}
