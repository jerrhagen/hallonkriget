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

/// <summary>Det som avgjorde det för en gård: ett förråd som togs, eller den sista soldaten som gick hem (House är då null, och Unit den soldatens enhet).</summary>
public sealed record LastBlow(int Tick, byte Loser, HouseTaken? House, TilePoint At, string Place, int Unit = -1);

/// <summary>Vilka som stod kvar när striden var över.</summary>
public enum BattleEnd { Neither, Ours, Theirs, Both }

/// <summary>En strid som vårt folk var med i: alla slag nära varandra, tills det har varit lugnt en stund.</summary>
public sealed class Battle
{
    public required int Tick { get; init; }

    /// <summary>Var den började, som berättaren säger det.</summary>
    public required string Place { get; init; }

    /// <summary>Gården vi slogs mot, den första av dem om det var flera.</summary>
    public required byte Foe { get; init; }

    /// <summary>Där det sista slaget föll.</summary>
    public TilePoint At { get; internal set; }

    /// <summary>Ticket då den var över, eller -1.</summary>
    public int EndedAt { get; internal set; } = -1;

    public BattleEnd End { get; internal set; }

    /// <summary>De av våra som gick hem och kan rustas igen: var och ens enhet, i den ordning de gick. Djuren är borta.</summary>
    public List<int> MenHome { get; } = new();

    /// <summary>Hur många av OursHome som var gubben. Han sover hemma och kommer ut igen, som varken djuren eller rekryterna.</summary>
    public int HeroesHome { get; internal set; }

    /// <summary>Hur många av OursHome som var ur hans gäng. De vilar hemma och går sedan tillbaka till de andra.</summary>
    public int GangHome { get; internal set; }

    /// <summary>Var den blossade upp igen efter att utgången hade berättats. Dagboken minns var den började.</summary>
    internal string? Again;

    /// <summary>Är utgången berättad, och hur många hade gått hem då?</summary>
    internal bool IsTold;
    internal (int Ours, int Theirs, int OurMen, int OurHeroes, int OurGang) Told;

    /// <summary>
    /// Strider som pågick bredvid varandra, som en: den störstas plats, allas folk, och det sista slagets utgång. Det som redan är berättat
    /// räknas inte en gång till.
    /// </summary>
    internal static Battle Together(List<Battle> all)
    {
        Battle biggest = all.MaxBy(b => b.Ours + b.Theirs)!, last = all.MaxBy(b => b.LastTick)!;
        var one = new Battle { Tick = all.Min(b => b.Tick), Place = biggest.Again ?? biggest.Place, Foe = biggest.Foe, At = biggest.At, LastTick = last.LastTick, EndedAt = last.EndedAt, End = last.End };
        foreach (var b in all)
        {
            foreach (var (id, unit) in b.OurPeople) one.OurPeople[id] = unit;
            foreach (var (id, unit) in b.TheirPeople) one.TheirPeople[id] = unit;
            one.OursHome += b.OursHome - b.Told.Ours;
            one.TheirsHome += b.TheirsHome - b.Told.Theirs;
            one.HeroesHome += b.HeroesHome - b.Told.OurHeroes;
            one.GangHome += b.GangHome - b.Told.OurGang;
            one.MenHome.AddRange(b.MenHome.Skip(b.Told.OurMen));
        }
        return one;
    }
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

    /// <summary>Står bara den ena sidan kvar är det över så här fort. Så nära platsen räknas man som kvar.</summary>
    private const int ClearCalm = 6 * GameState.TicksPerSecond, HoldReach = 9;

    /// <summary>Strider så här nära varandra är samma drabbning när det ska sägas hur det gick.</summary>
    private const int SameFight = 28;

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

    /// <summary>Det som tog slut i det här ticket. Flera strider bredvid varandra är en, och den kommer när alla har tystnat.</summary>
    public IReadOnlyList<Battle> JustEnded => _justEnded;
    private readonly List<Battle> _justEnded = new();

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

    /// <summary>
    /// Första gången grannen stod ensam i hallonsnåret: när, hur många han var där och hur många vi hade sammanlagt. Bara de som kan
    /// hålla snåret räknas, inte djuren, gubben eller den som bär kaffet.
    /// </summary>
    public (int Tick, int Theirs, int Ours)? TheyTookThicket { get; private set; }

    /// <summary>Har vi stått ensamma där någon gång, och så länge att bara sylten fattades?</summary>
    public bool HeldThicket { get; private set; }
    public bool HadTheTime { get; private set; }
    private int _heldWithoutJam;

    /// <summary>Så många gånger spelaren har klickat på den egna Sixten eller Major. Räknas av vyn (Secrets), och finns inte i reprisen.</summary>
    public int Pokes { get; set; }

    /// <summary>När spelaren såg älgen gå förbi. Också från vyn.</summary>
    public int? ElkAt { get; set; }

    /// <summary>När vi senast byggde klart ett hus av det slaget, eller -1.</summary>
    public int BuiltAt(int building) => _built.GetValueOrDefault(building, -1);

    /// <summary>Har någon av våra i enheten slagit eller skjutit?</summary>
    public bool HasFought(int unit) => _fought.Contains(unit);

    /// <summary>Det senaste som hände gården av det som gör att man förlorar.</summary>
    public LastBlow? BlowTo(int player) => player >= 0 && player < _blows.Length ? _blows[player] : null;

    /// <summary>Anropas efter varje tick.</summary>
    public void Update(GameState s)
    {
        _justEnded.Clear();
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
                if (p.Owner != _me || p.Role != PersonRole.Soldier || p.Unit < 0 || s.Data.Units[p.Unit].Household) continue;
                FirstSoldier = (s.TickCount, p.Unit);
                break;
            }
        if (s.TickCount % GameState.TicksPerSecond == 0) WatchThicket(s);
        if (s.TickCount % GameState.TicksPerSecond == 0 && _battles.Exists(b => !b.IsTold))
        {
            foreach (var b in _battles)
                if (b.EndedAt < 0) Conclude(s, b);
            Gather();
        }
        // Ett uppdrag slutar på sina mål. Grannens förråd kan vara tagna långt innan dess, och det som händer sedan hör till uppdraget.
        if (s.Mission is { } mission ? mission.Outcome != Sim.Campaign.MissionOutcome.Ongoing : s.Winner >= 0) OverAt = s.TickCount;
    }

    private void WatchThicket(GameState s)
    {
        if (s.ThicketHolder == Sim.Map.GameMap.NoOwner) return;
        if (!s.AreEnemies(s.ThicketHolder, _me))
        {
            HeldThicket = true;
            // Före den första burken går inte klockan, men den som har stått där lika länge har ändå bara sylten att skylla på.
            if (!s.HasStartedJam(_me)) _heldWithoutJam += GameState.TicksPerSecond;
            HadTheTime |= s.ThicketTicksLeft(_me) == 0 || _heldWithoutJam >= s.Data.Thicket!.HoldTicks;
        }
        else if (TheyTookThicket is null)
        {
            int Holding(Func<Person, bool> who) => s.People.Count(p => p.Role == PersonRole.Soldier && p.Unit >= 0 && s.Data.Units[p.Unit] is { Recruits: > 0, Hero: false, Server: false } && who(p));
            TheyTookThicket = (s.TickCount, Holding(p => p.Owner == s.ThicketHolder && s.IsAtThicket(p.Tile)), Holding(p => p.Owner == _me));
        }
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
        // Slagen som följer på varandra är en strid, men den kan flytta sig. I sjunde speltestet stod slaget om logen "vid bärplockarstugan",
        // för det var där grannen hade gått förbi strax innan.
        if (battle.IsTold) battle.Again = NarratorLines.PlaceOf(s, e.At, _me);
        (battle.At, battle.LastTick, battle.EndedAt, battle.IsTold) = (e.At, s.TickCount, -1, false);
        (struck.Owner == _me ? battle.OurPeople : battle.TheirPeople)[struck.Id] = struck.Unit;
        // Vedtraven och hunden slår utan att vara någon.
        if (striker is { } who) (who.Owner == _me ? battle.OurPeople : battle.TheirPeople)[who.Id] = who.Unit;
    }

    /// <summary>Är striden över, och vem höll platsen?</summary>
    private void Conclude(GameState s, Battle b)
    {
        int calm = s.TickCount - b.LastTick;
        if (calm < ClearCalm) return;
        bool ours = false, theirs = false;
        foreach (var p in s.People)
        {
            if (p.Role != PersonRole.Soldier || p.Job != PersonJob.Soldiering || p.Unit < 0 || s.Data.Units[p.Unit].Server || Apart(p.Tile, b.At) > HoldReach) continue;
            // En lagkamrat som håller platsen håller den åt oss båda.
            if (!s.AreEnemies(p.Owner, _me)) ours = true;
            else theirs = true;
        }
        if (ours && theirs && calm < BattleCalm) return;
        b.EndedAt = s.TickCount;
        b.End = ours ? theirs ? BattleEnd.Both : BattleEnd.Ours : theirs ? BattleEnd.Theirs : BattleEnd.Neither;
    }

    /// <summary>Lägger ihop striderna som har tagit slut bredvid varandra, om ingen i närheten pågår.</summary>
    private void Gather()
    {
        var seen = new HashSet<Battle>();
        foreach (var first in _battles)
        {
            if (first.IsTold || !seen.Add(first)) continue;
            var all = new List<Battle> { first };
            for (int i = 0; i < all.Count; i++)
                foreach (var b in _battles)
                    if (!b.IsTold && Apart(b.At, all[i].At) <= SameFight && seen.Add(b)) all.Add(b);
            if (all.Exists(b => b.EndedAt < 0)) continue;
            var one = Battle.Together(all);
            // Bärare som blir jagade efteråt gör ingen ny strid. I sjunde speltestet hette det "det har tystnat vid hallonsnåret, ingen gick
            // hem" tre gånger om, och Major sade "oavgjort", medan grannen gick från hus till hus.
            if (!all.TrueForAll(b => b.Again is not null) || one.OursHome + one.TheirsHome > 0) _justEnded.Add(one);
            foreach (var b in all) (b.IsTold, b.Told) = (true, (b.OursHome, b.TheirsHome, b.MenHome.Count, b.HeroesHome, b.GangHome));
        }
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
            if (e.Player == _me)
            {
                battle.OursHome++;
                if (s.Data.Units[e.Unit].Hero) battle.HeroesHome++;
                else if (s.Data.Units[e.Unit].Gang) battle.GangHome++;
                else if (s.Data.Units[e.Unit].Recruits > 0) battle.MenHome.Add(e.Unit);
            }
            else battle.TheirsHome++;
        }
        _blows[e.Player] = new LastBlow(s.TickCount, e.Player, null, e.At, NarratorLines.PlaceOf(s, e.At, _me), e.Unit);
    }

    private void Take(GameState s, GameEvent e)
    {
        var b = s.Buildings[e.Building];
        // De som står vid dörren räknas, och den största enheten av dem är den som får äran. Djuren och gubben var med men tar inga hus.
        var there = s.People.Where(p => p.Owner == e.Player && p.Role == PersonRole.Soldier && p.Job == PersonJob.Soldiering && p.Unit >= 0 && s.Data.Units[p.Unit] is { TakesHouses: true, Hero: false } && Apart(p.Tile, b.Entrance) <= GameState.CaptureRadius)
            .GroupBy(p => p.Unit).OrderByDescending(g => g.Count()).ThenBy(g => g.Key).FirstOrDefault();
        var taken = new HouseTaken(s.TickCount, b.Id, b.Def.Name, b.Def.IsStorage, b.Owner, e.Player, there?.Key ?? -1, there?.Count() ?? 0, b.Entrance);
        _taken.Add(taken);
        if (b.Def.IsStorage) _blows[b.Owner] = new LastBlow(s.TickCount, b.Owner, taken, b.Entrance, NarratorLines.PlaceOf(s, b.Entrance, _me));
    }

    private static int Apart(TilePoint a, TilePoint b) => Math.Max(Math.Abs(a.X - b.X), Math.Abs(a.Y - b.Y));
}
