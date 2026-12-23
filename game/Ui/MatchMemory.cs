using System;
using System.Collections.Generic;
using System.Linq;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Events;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Game.Ui;

/// <summary>Ett hus som bytte ägare. By och Unit är den som tog det, Count hur många av dem som stod vid dörren.</summary>
public sealed record HouseTaken(int Tick, int Building, string Name, bool IsStorage, byte Owner, byte By, int Unit, int Count, TilePoint At);

/// <summary>Det som avgjorde det för en gård: ett förråd som togs, eller den sista soldaten som gick hem (House är då null).</summary>
public sealed record LastBlow(int Tick, byte Loser, HouseTaken? House, TilePoint At, string Place);

/// <summary>En strid som vårt folk var med i: alla slag nära varandra, tills det har varit lugnt en stund.</summary>
public sealed class Battle
{
    public required int Tick { get; init; }

    /// <summary>Var den började, som berättaren säger det.</summary>
    public required string Place { get; init; }

    /// <summary>Gården vi slogs mot, den första av dem om det var flera.</summary>
    public required byte Foe { get; init; }

    internal TilePoint At;
    internal int LastTick;

    /// <summary>De som slog eller blev slagna: personens id och enhet. Den som inte är soldat har -1.</summary>
    internal readonly Dictionary<int, int> OurPeople = new(), TheirPeople = new();

    public int Ours => OurPeople.Values.Count(u => u >= 0);
    public int Theirs => TheirPeople.Values.Count(u => u >= 0);

    /// <summary>De av dem som gav upp medan det pågick.</summary>
    public int OursHome { get; internal set; }
    public int TheirsHome { get; internal set; }

    /// <summary>Enheten som det var flest av, eller -1.</summary>
    public int OurUnit => Most(OurPeople);
    public int TheirUnit => Most(TheirPeople);

    private static int Most(Dictionary<int, int> people) => people.Values.Where(u => u >= 0).GroupBy(u => u)
        .OrderByDescending(g => g.Count()).ThenBy(g => g.Key).Select(g => g.Key).DefaultIfEmpty(-1).First();
}

/// <summary>
/// Det som hände under matchen, sett från en av gårdarna, så att dagboken och slutet kan berätta om det. Den läser
/// händelserna efter varje tick och ändrar ingenting. Matchen äger den (IMatch.Memory), och när ett sparat spel laddas
/// har den följt med i reprisen från början. Slutar lyssna när matchen har en vinnare.
///
/// Utan Godot, så att den provas av sim.tests (Diary).
/// </summary>
public sealed class MatchMemory
{
    /// <summary>Slag inom så många rutor och så lång tid från varandra hör till samma strid.</summary>
    private const int BattleReach = 12, BattleCalm = 30 * GameState.TicksPerSecond;

    private readonly byte _me;
    private readonly List<Battle> _battles = new();
    private readonly List<HouseTaken> _taken = new();
    private readonly Dictionary<int, int> _wentHome = new();
    private readonly Dictionary<int, string> _professions = new();
    private readonly HashSet<int> _fought = new();
    private readonly Dictionary<int, int> _built = new();
    private readonly LastBlow?[] _blows;

    public MatchMemory(GameState state, byte me)
    {
        _me = me;
        _blows = new LastBlow?[state.Players.Count];
    }

    public byte Me => _me;

    /// <summary>Det första huset vi byggde klart.</summary>
    public (int Tick, string Name)? FirstHouse { get; private set; }

    /// <summary>Vår första soldat, gubben oräknad.</summary>
    public (int Tick, int Unit)? FirstSoldier { get; private set; }

    /// <summary>Striderna vi var med i, i den ordning de började.</summary>
    public IReadOnlyList<Battle> Battles => _battles;

    /// <summary>Alla hus som togs, också mellan andra gårdar.</summary>
    public IReadOnlyList<HouseTaken> Taken => _taken;

    /// <summary>Det första av våra hus som vi tog tillbaka.</summary>
    public (int Tick, string Name)? FirstRetaken { get; private set; }

    /// <summary>Kafferaster som slutade med att någon av våra inte hade fått kaffe.</summary>
    public int DryBreaks { get; private set; }

    /// <summary>Så många av de andras som klev i våra råttfällor.</summary>
    public int Trapped { get; private set; }

    /// <summary>Den av oss som gick hem flest gånger: yrkets id och antalet, eller null när ingen gjorde det.</summary>
    public (string Profession, int Times)? MostOftenHome
    {
        get
        {
            if (_wentHome.Count == 0) return null;
            var (who, times) = _wentHome.OrderByDescending(p => p.Value).ThenBy(p => p.Key).First();
            return (_professions[who], times);
        }
    }

    /// <summary>När vi senast byggde klart ett hus av det slaget, eller -1.</summary>
    public int BuiltAt(int building) => _built.GetValueOrDefault(building, -1);

    /// <summary>Har någon av våra i enheten slagit eller skjutit?</summary>
    public bool HasFought(int unit) => _fought.Contains(unit);

    /// <summary>Det senaste som hände gården av det som gör att man förlorar.</summary>
    public LastBlow? BlowTo(int player) => player >= 0 && player < _blows.Length ? _blows[player] : null;

    /// <summary>Anropas efter varje tick.</summary>
    public void Update(GameState s)
    {
        if (IsOver) return;
        // Folket slås upp en gång, och bara när någon har slagits. Den som gav upp i ticket är inte längre soldat, och
        // djuren är borta: vad de var står i händelsen.
        Dictionary<int, Person>? people = null;
        Who? Find(int id)
        {
            if (id < 0) return null;
            foreach (var e in s.Events)
                if (e.Kind == GameEventKind.GaveUp && e.Person == id) return new Who(id, e.Player, e.Unit);
            return (people ??= s.People.ToDictionary(p => p.Id)).TryGetValue(id, out var p) ? new Who(id, p.Owner, p.Unit) : null;
        }

        bool dry = false;
        foreach (var e in s.Events)
        {
            switch (e.Kind)
            {
                case GameEventKind.Strike or GameEventKind.Shot or GameEventKind.HouseStrike:
                    // Ett skott som bommade är också ett skott, men ingen strid.
                    if (e.Player == _me && Find(e.Person) is { Unit: >= 0 } shooter) _fought.Add(shooter.Unit);
                    if (Find(e.Target) is { } struck) Hit(s, e, Find(e.Person), struck);
                    break;
                case GameEventKind.Trap when e.Player == _me && Find(e.Target)?.Owner != _me:
                    Trapped++;
                    break;
                case GameEventKind.GaveUp:
                    GaveUp(s, e);
                    break;
                case GameEventKind.NoCoffee when e.Player == _me && !dry:
                    // Alla som blev utan blir det i samma tick.
                    dry = true;
                    DryBreaks++;
                    break;
                case GameEventKind.Taken:
                    Take(s, e);
                    break;
                case GameEventKind.Retaken when e.Player == _me:
                    FirstRetaken ??= (s.TickCount, s.Buildings[e.Building].Def.Name);
                    break;
                case GameEventKind.Built when e.Player == _me && !s.Buildings[e.Building].Def.IsWall:
                    var def = s.Buildings[e.Building].Def;
                    FirstHouse ??= (s.TickCount, def.Name);
                    _built[def.Index] = s.TickCount;
                    break;
            }
        }
        if (FirstSoldier is null && s.TickCount % GameState.TicksPerSecond == 0)
            foreach (var p in s.People)
            {
                if (p.Owner != _me || p.Role != PersonRole.Soldier || p.Unit < 0 || s.Data.Units[p.Unit].Hero) continue;
                FirstSoldier = (s.TickCount, p.Unit);
                break;
            }
        if (s.Winner >= 0) OverAt = s.TickCount;
    }

    /// <summary>När matchen fick en vinnare, eller -1. Det som händer sedan hör inte till den.</summary>
    public int OverAt { get; private set; } = -1;

    public bool IsOver => OverAt >= 0;

    private readonly record struct Who(int Id, byte Owner, int Unit);

    private void Hit(GameState s, GameEvent e, Who? striker, Who struck)
    {
        if (e.Player == struck.Owner || e.Player != _me && struck.Owner != _me) return;
        var battle = _battles.FindLast(b => s.TickCount - b.LastTick <= BattleCalm && Apart(b.At, e.At) <= BattleReach);
        if (battle is null) _battles.Add(battle = new Battle { Tick = s.TickCount, Place = NarratorLines.PlaceOf(s, e.At, _me), Foe = struck.Owner == _me ? e.Player : struck.Owner });
        (battle.At, battle.LastTick) = (e.At, s.TickCount);
        (struck.Owner == _me ? battle.OurPeople : battle.TheirPeople)[struck.Id] = struck.Unit;
        // Vedtraven och hunden slår utan att vara någon.
        if (striker is { } who) (who.Owner == _me ? battle.OurPeople : battle.TheirPeople)[who.Id] = who.Unit;
    }

    private void GaveUp(GameState s, GameEvent e)
    {
        // Djuren kommer inte tillbaka och räknas inte.
        if (e.Player == _me && s.People.FirstOrDefault(p => p.Id == e.Person) is { } person)
        {
            _wentHome[person.Id] = _wentHome.GetValueOrDefault(person.Id) + 1;
            _professions[person.Id] = person.Profession;
        }
        if (e.Unit < 0) return;
        if (_battles.FindLast(b => s.TickCount - b.LastTick <= BattleCalm && (b.OurPeople.ContainsKey(e.Person) || b.TheirPeople.ContainsKey(e.Person))) is { } battle)
        {
            if (e.Player == _me) battle.OursHome++;
            else battle.TheirsHome++;
        }
        _blows[e.Player] = new LastBlow(s.TickCount, e.Player, null, e.At, NarratorLines.PlaceOf(s, e.At, _me));
    }

    private void Take(GameState s, GameEvent e)
    {
        var b = s.Buildings[e.Building];
        // De som står vid dörren räknas, och den största enheten av dem är den som får äran. Djuren var med men tar inga hus.
        var there = s.People.Where(p => p.Owner == e.Player && p.Role == PersonRole.Soldier && p.Job == PersonJob.Soldiering && p.Unit >= 0 && s.Data.Units[p.Unit].TakesHouses && Apart(p.Tile, b.Entrance) <= GameState.CaptureRadius)
            .GroupBy(p => p.Unit).OrderByDescending(g => g.Count()).ThenBy(g => g.Key).FirstOrDefault();
        var taken = new HouseTaken(s.TickCount, b.Id, b.Def.Name, b.Def.IsStorage, b.Owner, e.Player, there?.Key ?? -1, there?.Count() ?? 0, b.Entrance);
        _taken.Add(taken);
        if (b.Def.IsStorage) _blows[b.Owner] = new LastBlow(s.TickCount, b.Owner, taken, b.Entrance, NarratorLines.PlaceOf(s, b.Entrance, _me));
    }

    private static int Apart(TilePoint a, TilePoint b) => Math.Max(Math.Abs(a.X - b.X), Math.Abs(a.Y - b.Y));
}
