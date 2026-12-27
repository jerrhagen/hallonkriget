using System.Globalization;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Ai;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Events;
using Hallonkriget.Sim.Map;

/// <summary>
/// Vad datorns gubbar gör i en match med platser: hur ofta de är vid en plats när den betalar, hur ofta de jagas hem och vad de
/// använder. Skrivs ut av dator och nyborjare med --med-platser.
/// </summary>
public sealed class HeroNotes
{
    public int Taken, FromEnemy, Paid, There, Fled, Rested, GaveUp, Minutes;

    /// <summary>Sekunder med varje slags ärende, med vakt vid en plats, uppe i tornet, och platser som gården höll, lagda ihop.</summary>
    public readonly int[] Doing = new int[Enum.GetValues<HeroErrand>().Length];
    public int Guarding, InTower, Held;

    /// <summary>Hur ofta varje slags plats (data/platser.json) betalade gården, och hur ofta gubben var där då.</summary>
    public readonly SortedDictionary<string, (int Paid, int There)> ByPlace = new(StringComparer.Ordinal);

    /// <summary>Hur ofta varje egenskap och varje sak i fickan användes, och hur många den tog på tillsammans.</summary>
    public int[] Used = Array.Empty<int>(), Reached = Array.Empty<int>(), Pocket = Array.Empty<int>(), PocketReached = Array.Empty<int>();
    /// <summary>Vedslungans kast, och hur många som träffade någon.</summary>
    public int Throws, Hits;
    private HeroErrand _last;

    /// <summary>Efter varje tick, för gårdarna i matchen.</summary>
    public static void Listen(GameState s, HeroNotes[] notes)
    {
        if (s.Places.Count == 0) return;
        int paidAt = -1;
        foreach (var e in s.Events)
        {
            if (e.Player >= notes.Length) continue;
            var n = notes[e.Player];
            switch (e.Kind)
            {
                case GameEventKind.PlaceTaken:
                    n.Taken++;
                    if (e.Target >= 0) n.FromEnemy++;
                    break;
                // En plats som ger både varor och humör säger till två gånger.
                case GameEventKind.PlacePaid when e.Place != paidAt:
                    paidAt = e.Place;
                    n.Paid++;
                    bool there = s.HeroOf(e.Player) is { } hero && Math.Max(Math.Abs(hero.Tile.X - e.At.X), Math.Abs(hero.Tile.Y - e.At.Y)) <= s.Data.Places!.TakeRadius;
                    if (there) n.There++;
                    string kind = s.Places[e.Place].Def.Name;
                    var (paid, was) = n.ByPlace.GetValueOrDefault(kind);
                    n.ByPlace[kind] = (paid + 1, was + (there ? 1 : 0));
                    break;
                case GameEventKind.GaveUp when e.Unit >= 0 && s.Data.Units[e.Unit].Hero:
                    n.GaveUp++;
                    break;
                case GameEventKind.AbilityUsed:
                    Count(ref n.Used, ref n.Reached, s.Data.Heroes.Abilities.Length, e);
                    break;
                case GameEventKind.SlingThrew:
                    n.Throws++;
                    if (e.Target >= 0) n.Hits++;
                    break;
                case GameEventKind.PocketUsed:
                    Count(ref n.Pocket, ref n.PocketReached, s.Data.Heroes.Pocket.Length, e);
                    break;
            }
        }
        if (s.TickCount % GameState.TicksPerSecond != 0) return;
        foreach (var p in s.Players)
        {
            if (p.Id >= notes.Length || p.Defeated) continue;
            var n = notes[p.Id];
            if (s.TickCount % (60 * GameState.TicksPerSecond) == 0) n.Minutes++;
            foreach (var place in s.Places) if (place.Flag == p.Id) n.Held++;
            if (s.HeroOf(p.Id) is { } hero && s.TowerOf(hero) is not null) n.InTower++;
            if (s.Computer(p.Id)?.Hero is not { } state) continue;
            n.Doing[(int)state.Errand]++;
            if (state.Errand != n._last && state.Errand == HeroErrand.Flee) n.Fled++;
            if (state.Errand != n._last && state.Errand == HeroErrand.Rest) n.Rested++;
            n._last = state.Errand;
            if (state.Guards > 0) n.Guarding++;
        }
    }

    private static void Count(ref int[] used, ref int[] reached, int length, GameEvent e)
    {
        if (used.Length == 0) (used, reached) = (new int[length], new int[length]);
        used[e.Trick]++;
        reached[e.Trick] += e.Count;
    }

    private static string One(double n) => n.ToString("0.0", CultureInfo.InvariantCulture);

    /// <summary>En rad i taget om gubbarna på en sida: namnet är lägret och svårigheten.</summary>
    public static void Report(GameData data, string name, IReadOnlyList<HeroNotes> notes)
    {
        if (notes.Count == 0 || notes.All(n => n.Doing.Sum() == 0 && n.Taken == 0)) return;
        double Mean(Func<HeroNotes, int> what) => notes.Average(what);
        double Share(HeroErrand what) => 100.0 * notes.Sum(n => n.Doing[(int)what]) / Math.Max(1, notes.Sum(n => n.Doing.Sum()));
        int paid = notes.Sum(n => n.Paid);
        Console.WriteLine($"  Gubben, {name}: tog {One(Mean(n => n.Taken))} platser per match, {One(Mean(n => n.FromEnemy))} av dem grannens, och höll {One(notes.Average(n => n.Held / 60.0 / Math.Max(1, n.Minutes)))} i snitt. " +
            $"Platserna betalade {One(Mean(n => n.Paid))} gånger, och han var där i {Tournament.Percent(notes.Sum(n => n.There), paid)}.");
        foreach (string kind in notes.SelectMany(n => n.ByPlace.Keys).Distinct().Order(StringComparer.Ordinal))
        {
            int times = notes.Sum(n => n.ByPlace.GetValueOrDefault(kind).Paid);
            Console.WriteLine($"    {kind} betalade {One((double)times / notes.Count)} gånger per match, och han var där i {Tournament.Percent(notes.Sum(n => n.ByPlace.GetValueOrDefault(kind).There), times)}");
        }
        Console.WriteLine($"    Gav upp {One(Mean(n => n.GaveUp))} gånger, flydde {One(Mean(n => n.Fled))} och gick hem för att vila {One(Mean(n => n.Rested))}. " +
            $"Tiden: platserna {Share(HeroErrand.Visit):F0} %, med armén {Share(HeroErrand.Army):F0}, i tornet {Share(HeroErrand.Tower):F0}, försvaret {Share(HeroErrand.Defend):F0}, vila {Share(HeroErrand.Rest):F0}, flykt {Share(HeroErrand.Flee):F0}, mot en förföljare {Share(HeroErrand.Fight):F0}, annars hemma {Share(HeroErrand.None):F0}. " +
            $"Vakt vid en plats {One(Mean(n => n.Guarding) / 60)} minuter, uppe i tornet {One(Mean(n => n.InTower) / 60)}.");
        void Tricks(HeroTrick[] tricks, Func<HeroNotes, int[]> used, Func<HeroNotes, int[]> reached)
        {
            foreach (var t in tricks)
            {
                int times = notes.Sum(n => used(n).ElementAtOrDefault(t.Index));
                if (times > 0) Console.WriteLine($"    {t.Name}: {One((double)times / notes.Count)} gånger per match, och tog på {One((double)notes.Sum(n => reached(n).ElementAtOrDefault(t.Index)) / times)} varje gång");
            }
        }
        Tricks(data.Heroes.Abilities, n => n.Used, n => n.Reached);
        if (notes.Sum(n => n.Throws) is > 0 and var throws) Console.WriteLine($"    Slungan kastade {One(Mean(n => n.Throws))} gånger per match och träffade i {Tournament.Percent(notes.Sum(n => n.Hits), throws)}");
        Tricks(data.Heroes.Pocket, n => n.Pocket, n => n.PocketReached);
    }
}
