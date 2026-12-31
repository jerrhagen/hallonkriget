using System;
using System.Collections.Generic;
using System.IO;
using Godot;
using Hallonkriget.Game.Net;
using Hallonkriget.Game.View;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Advice;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Events;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Game.Audio;

/// <summary>Vad ett ljud hör till. Striden går före arbetet när det är trångt.</summary>
public enum SoundKind
{
    Work,
    Animal,
    Combat,
    Event,
}

/// <summary>Något som låter just nu på en plats, som en såg eller en ko. Hur ofta det hörs avgör GameAudio.</summary>
/// <param name="Person">Den som gör det, om ljudet ska följa hens rörelse (GameAudio.Strokes.cs), annars -1.</param>
/// <param name="Motion">Rörelsen i så fall.</param>
public readonly record struct SoundSource(string Name, Vector2 Position, SoundKind Kind, int Person = -1, string? Motion = null);

/// <summary>
/// Läser händelserna i GameState efter varje tick: ett bygge blev klart, ett slag föll, någon gav upp. Kyrktiden
/// och rasten syns på klockan. Ändrar aldrig matchen.
/// </summary>
public sealed class MatchListener
{
    /// <summary>Så många slag inom FightWindow räknas som en strid, och så länge efter det sista varar den.</summary>
    private const int FightStrikes = 3;
    private const int FightWindow = 8 * GameState.TicksPerSecond;
    private const int FightLasts = 15 * GameState.TicksPerSecond;

    /// <summary>Då gal tuppen, om spelaren har ett hönshus.</summary>
    private const int CockcrowHour = 5;

    private readonly IMatch _match;
    private readonly Advisor _advisor;
    private readonly List<BuildingStage> _stages = new();

    /// <summary>Husen där någon har börjat arbeta. En tomt där inget är gjort städas undan utan ett ljud.</summary>
    private readonly List<bool> _begun = new();
    private readonly Queue<int> _strikes = new();
    private readonly HashSet<int> _inside = new();
    private bool _church, _break, _fighting;
    private int _hour = -1;
    private int _lastStrike;

    /// <summary>Snårets klocka: vad varje gård hade i förra ticket, vems som går, och när den senast rörde sig.</summary>
    private readonly int[] _held;
    private int _holder = -1, _heldAt;

    public IMatch Match => _match;

    /// <summary>Något hände på en plats. Det sista säger om det är spelarens eget.</summary>
    public event Action<SoundSource, bool>? Happened;

    /// <summary>Något hände som gäller spelaren och inte hör till en plats.</summary>
    public event Action<string>? Announced;

    /// <summary>En av de egna har fått slut på det hen arbetar med. Platsen är huset.</summary>
    public event Action<Person, Vector2>? RanOut;

    public MusicMode Mode { get; private set; }

    public MatchListener(IMatch match)
    {
        _match = match;
        var faction = match.State.Players[match.LocalPlayer].Faction;
        var lines = AdvisorLines.Parse(File.ReadAllText(Path.Combine(GameFiles.DataDir, "radgivare.json")), faction);
        // En egen rådgivare som bara läser. Den säger samma sak i samma tick som den i hörnet.
        _held = new int[match.State.Players.Count];
        _advisor = new Advisor(lines, match.LocalPlayer) { Chatter = false };
        Observe(silent: true);
        match.Ticked += OnTick;
    }

    public void Detach() => _match.Ticked -= OnTick;

    private void OnTick() => Observe(silent: false);

    private void Observe(bool silent)
    {
        var s = _match.State;
        WatchBuildings(s, silent);
        WatchDoors(s, silent);
        if (!silent) HearEvents(s);
        WatchThicket(s, silent);
        WatchShortages(s, silent);
        bool army = HasArmy(s);

        bool church = s.IsChurchTime, coffee = s.IsCoffeeBreak;
        if (!silent && church && !_church) Announced?.Invoke("kyrkklocka");
        if (!silent && coffee && !_break && HasCoffeeDrinkers(s)) Announced?.Invoke("kaffepanna");
        (_church, _break) = (church, coffee);
        // Tuppen gal i gryningen, också när dygnet går fortare än matchen i en film.
        int hour = View.Daylight.Pace == 1 ? GameClock.Hour(s.Clock) : (int)View.Daylight.Hour;
        if (!silent && hour != _hour && hour == CockcrowHour && HasHens(s)) Announced?.Invoke("tupp");
        _hour = hour;
        if (_advisor.Update(s) is { Warning: not null } && !silent) Announced?.Invoke("varning");

        while (_strikes.Count > 0 && s.TickCount - _strikes.Peek() > FightWindow) _strikes.Dequeue();
        if (_strikes.Count >= FightStrikes) _fighting = true;
        else if (_fighting && s.TickCount - _lastStrike > FightLasts) _fighting = false;
        Mode = _fighting ? MusicMode.Battle : army ? MusicMode.Mobilising : MusicMode.Farm;
    }

    /// <summary>Husen som ställs ut och det som slås i bitar: sådant som syns på gården men inte är en händelse.</summary>
    private void WatchBuildings(GameState s, bool silent)
    {
        for (int i = 0; i < s.Buildings.Count; i++)
        {
            var b = s.Buildings[i];
            bool own = b.Owner == _match.LocalPlayer;
            if (i >= _stages.Count)
            {
                _stages.Add(b.Stage);
                _begun.Add(IsBegun(b));
                if (!silent && own) Announced?.Invoke("placera");
                continue;
            }
            // Det som är rivet minns inte hur långt det hade kommit, så då gäller det som var i förra ticket
            if (!b.Demolished) _begun[i] = IsBegun(b);
            if (_stages[i] == b.Stage) continue;
            _stages[i] = b.Stage;
            // Raset hörs när det syns (BuildingView.BeginCollapse). Muren som slås i bitar har bara sina bitar.
            if (b.Stage == BuildingStage.Ruined && !b.Demolished) Emit(silent, b.Def.IsWall ? "vedtra" : "brak", Center(b), SoundKind.Combat, own);
        }
    }

    private static bool IsBegun(Building b) => b.Stage != BuildingStage.Construction || b.WorkDone > 0 || b.GroundWork < b.GroundWorkTotal;

    /// <summary>Så länge efter att snårets klocka stannade räknas den som avbruten, och börjar den igen slår den ett nytt slag.</summary>
    private const int ClockForgets = 4 * GameState.TicksPerSecond;

    /// <summary>Den sista minuten tickar klockan, vems den än är.</summary>
    private const int LastMinute = 60 * GameState.TicksPerSecond;

    /// <summary>
    /// Hallonsnårets klocka: ett ljust slag när ens egen (eller lagets) börjar gå, två mörka när grannens gör det, och ett tickande den
    /// sista minuten. Den räknas som i gång när tiden faktiskt går framåt, inte när någon bara står där.
    /// </summary>
    private void WatchThicket(GameState s, bool silent)
    {
        if (!s.HasThicketVictory) return;
        int moved = -1;
        for (int i = 0; i < _held.Length; i++)
        {
            int now = s.Players[i].ThicketTicks;
            if (now > _held[i] && (moved < 0 || i == s.ThicketHolder)) moved = i;
            _held[i] = now;
        }
        if (moved < 0)
        {
            if (s.TickCount - _heldAt > ClockForgets) _holder = -1;
            return;
        }
        bool started = moved != _holder;
        (_holder, _heldAt) = (moved, s.TickCount);
        if (silent) return;
        bool ours = !s.AreEnemies(moved, _match.LocalPlayer);
        if (started) Announced?.Invoke(ours ? "snarklocka" : "snarklocka_granne");
        else if (s.ThicketTicksLeft(moved) <= LastMinute) Announced?.Invoke("tick");
    }

    /// <summary>Den som får vänta kortare än så här hinner inte klaga.</summary>
    private const int Patience = 4 * GameState.TicksPerSecond;

    private readonly Dictionary<int, int> _waits = new();

    /// <summary>Ett hus där det som behövs tog slut medan någon arbetade.</summary>
    private void WatchShortages(GameState s, bool silent)
    {
        foreach (var b in s.Buildings)
        {
            if (b.Owner != _match.LocalPlayer) continue;
            if (!Voices.HasRunOut(b)) _waits.Remove(b.Id);
            else if (!_waits.TryGetValue(b.Id, out int since)) _waits[b.Id] = silent ? s.TickCount - Patience - 1 : s.TickCount;
            else if (s.TickCount - since == Patience && Find(s, b.WorkerId) is { Job: PersonJob.AtWork } p) RanOut?.Invoke(p, Center(b));
        }
    }

    /// <summary>Den som går in i ett hus eller ut ur det går genom en dörr.</summary>
    private void WatchDoors(GameState s, bool silent)
    {
        foreach (var p in s.People)
            if (p.Inside ? _inside.Add(p.Id) : _inside.Remove(p.Id))
                Emit(silent, "dorr", WorldView.TileCenter(p.Tile), SoundKind.Work, p.Owner == _match.LocalPlayer);
    }

    private bool HasHens(GameState s)
    {
        foreach (var b in s.Buildings)
            if (b.Owner == _match.LocalPlayer && b.Stage == BuildingStage.Done && b.Def.Id == "honshuset") return true;
        return false;
    }

    private void HearEvents(GameState s)
    {
        foreach (var e in s.Events)
        {
            bool own = e.Player == _match.LocalPlayer;
            switch (e.Kind)
            {
                case GameEventKind.Built:
                    // Gärdsgården byggs ruta för ruta: bara hammaren hörs.
                    Hear(s.Buildings[e.Building].Def.IsWall ? "hammare" : "klart", Center(s.Buildings[e.Building]), SoundKind.Event, own);
                    break;
                // De sista bitarna läggs på högen.
                case GameEventKind.Demolished when e.Building < _begun.Count && _begun[e.Building]:
                    Hear("vedtra", Center(s.Buildings[e.Building]), SoundKind.Event, own);
                    break;
                // Någon står vid dörren till ett hus som är vårt: det enda ljudet som betyder skynda dig.
                case GameEventKind.CaptureStarted when s.Buildings[e.Building].Owner == _match.LocalPlayer && !own:
                    Announced?.Invoke("vallingklocka");
                    break;
                case GameEventKind.Taken or GameEventKind.Retaken:
                    Hear("port", Center(s.Buildings[e.Building]), SoundKind.Event, own || s.Buildings[e.Building].Owner == _match.LocalPlayer);
                    break;
                case GameEventKind.Strike or GameEventKind.Shot:
                    if (own || AimsAtLocal(s, e)) CountStrike(s.TickCount);
                    break;
                // Vedtraven och hunden i kojan slår själva. Det hörs när det syns (BuildingView).
                case GameEventKind.HouseStrike:
                    if (own || AimsAtLocal(s, e)) CountStrike(s.TickCount);
                    break;
                case GameEventKind.GaveUp when e.Unit >= 0 && s.Data.Units[e.Unit] is { Recruits: 0, Household: false } animal:
                    Hear(animal.Timid ? "hona" : "gas", WorldView.TileCenter(e.At), SoundKind.Combat, own);
                    break;
                case GameEventKind.Barked or GameEventKind.Bit or GameEventKind.DogJoined:
                    Hear("hund", WorldView.TileCenter(e.At), SoundKind.Event, own);
                    break;
                case GameEventKind.ScoutSent when own:
                    Announced?.Invoke(s.ScoutOf(e.Player) is { IsCat: true } ? "jama" : "hund");
                    break;
                case GameEventKind.BroughtHome or GameEventKind.CatOnTable:
                    Hear("jama", WorldView.TileCenter(e.At), SoundKind.Event, own);
                    break;
                case GameEventKind.ChasedOff:
                    if (e.Building >= 0 || (e.Target >= 0 && !(s.ScoutOf(e.Target)?.IsCat ?? true))) Hear("hund", WorldView.TileCenter(e.At), SoundKind.Event, own);
                    if (s.ScoutOf(e.Player) is { IsCat: true }) Hear("kattilska", WorldView.TileCenter(e.At), SoundKind.Event, own);
                    break;
                // Skrämd: det hen bar hamnar i backen. En suck är det bara när någon ger upp.
                case GameEventKind.Frightened when e.Good >= 0:
                    Hear("vedtra", WorldView.TileCenter(e.At), SoundKind.Event, own);
                    break;
                case GameEventKind.AteTreat:
                    Hear(s.Data.Units[e.Unit].Id == "rosa" ? "ko" : "gris", WorldView.TileCenter(e.At), SoundKind.Event, own);
                    break;
                case GameEventKind.ChurchBegan when own:
                    Announced?.Invoke("kyrkklocka");
                    break;
                case GameEventKind.GaveUp or GameEventKind.NoCoffee:
                    Hear("suck", WorldView.TileCenter(e.At), SoundKind.Event, own);
                    break;
            }
        }
    }

    private void Hear(string name, Vector2 at, SoundKind kind, bool own) => Emit(false, name, at, kind, own);

    private static Person? Find(GameState s, int id)
    {
        foreach (var p in s.People)
            if (p.Id == id) return p;
        return null;
    }

    /// <summary>Har spelaren en armé? Gubben och hans gäng räknas inte.</summary>
    private bool HasArmy(GameState s)
    {
        foreach (var p in s.People)
            if (p.Owner == _match.LocalPlayer && p.Role == PersonRole.Soldier && p.Unit >= 0 && !s.Data.Units[p.Unit].Household) return true;
        return false;
    }

    private bool AimsAtLocal(GameState s, GameEvent e) =>
        (e.Kind != GameEventKind.HouseStrike && e.Building >= 0 && s.Buildings[e.Building].Owner == _match.LocalPlayer)
        || (e.Target >= 0 && Find(s, e.Target)?.Owner == _match.LocalPlayer);

    private void CountStrike(int tick)
    {
        _strikes.Enqueue(tick);
        _lastStrike = tick;
    }

    private bool HasCoffeeDrinkers(GameState s)
    {
        foreach (var p in s.People)
        {
            if (p.Owner != _match.LocalPlayer || p.Role != PersonRole.Soldier || p.Unit < 0) continue;
            var u = s.Data.Units[p.Unit];
            if (u.Recruits > 0 && !u.Hero && !u.Server) return true;
        }
        return false;
    }

    private void Emit(bool silent, string name, Vector2 position, SoundKind kind, bool own)
    {
        if (!silent) Happened?.Invoke(new SoundSource(name, position, kind), own);
    }

    public static Vector2 Center(Building b) =>
        new Vector2(b.Origin.X + b.Def.Width / 2f, b.Origin.Y + b.Def.Height / 2f) * WorldView.Tile;

    // ---- Det som låter just nu ----

    /// <summary>Alla som arbetar och alla djur, för att GameAudio ska välja bland dem som hörs.</summary>
    public void CollectSources(List<SoundSource> into)
    {
        var s = _match.State;
        foreach (var b in s.Buildings)
        {
            if (b.Stage != BuildingStage.Done || b.IsTaken) continue;
            // Den som syns utanför huset hörs i takt med det hen gör: smeden slår på städet och trampar sedan bälgen. Då är husets eget
            // slag tyst. Syns ingen låter det ur huset, i sin egen takt.
            var house = b.CurrentRecipe >= 0 && b.HasWorker ? GameAudio.World?.HouseOf(b.Id) : null;
            string? motion = house?.WorkerMotion;
            if (motion is not null && GameAudio.StrokeAt(b.Def.Id, motion) is { } stroke)
                into.Add(new SoundSource(stroke, house!.WorkerAt, SoundKind.Work, b.WorkerId, motion));
            if (BuildingSound(b) is not { } sound || motion is not null && IsByHand(sound.Name)) continue;
            into.Add(new SoundSource(sound.Name, Center(b), sound.Kind));
        }
        foreach (var p in s.People)
        {
            if (!p.Inside && p.IsMoving && (s.Map.PathAt(p.Tile) == PathState.Gravel || s.Map.TerrainAt(p.Tile) == Terrain.Road))
                into.Add(new SoundSource("steg", WorldView.TileCenter(p.Tile), SoundKind.Work));
            if (p.Inside || p.StepProgress < p.StepTotal && p.Role != PersonRole.Soldier) continue;
            var at = WorldView.TileCenter(p.Tile);
            if (p.Role == PersonRole.Soldier && p.Unit >= 0 && GameAudio.World?.ViewOf(p.Id)?.Afoot != true && MachineSound(s.Data.Units[p.Unit].Id, p) is { } own) into.Add(own with { Position = at });
            if (p.Job is PersonJob.Building or PersonJob.Repairing or PersonJob.LayingGravel or PersonJob.Eating or PersonJob.Gathering || p.Role == PersonRole.Soldier && (s.IsCoffeeBreak || p.Unit >= 0 && s.Data.Units[p.Unit].Hero))
            {
                if (Seen(s, p) is { } motion) into.Add(new SoundSource(GameAudio.StrokeOf(motion)!, at, SoundKind.Work, p.Id, motion));
            }
            else if (p.Role == PersonRole.Soldier && p.Unit >= 0 && s.Data.Units[p.Unit] is var u && u.Recruits == 0 && !u.Household)
                into.Add(u.Timid ? new SoundSource("hona", at, SoundKind.Animal)
                    : p.Foe >= 0 ? new SoundSource("vas", at, SoundKind.Combat) : new SoundSource("gas", at, SoundKind.Animal));
        }
    }

    /// <summary>
    /// Rörelsen personen syns göra, om den hörs. På ett bygge går hantlangarna mellan spaden, sågen och hammaren, och i skogen både fäller
    /// och planterar de: simuleringen vet bara att de arbetar.
    /// </summary>
    private static string? Seen(GameState s, Person p)
    {
        if (GameAudio.World?.ViewOf(p.Id) is not { Visible: true } view || GameAudio.StrokeOf(view.Motion) is null) return null;
        // Den som plockar bär är tyst. Sten på en mur, eller i grunden till ett hus, är det inte.
        if (view.Motion == "plocka" && !(p.Job == PersonJob.Building && p.Target >= 0 && LaysStone(s.Buildings[p.Target]))) return null;
        return view.Motion;
    }

    private static bool LaysStone(Building b) => b.Def.IsWall || b.WorkDone * GroundPart < b.Def.BuildTicks;

    /// <summary>Den första sjättedelen av bygget är grunden.</summary>
    private const int GroundPart = 6;

    /// <summary>Kon som någon rider på, suggorna, hästen och prästens cyklar. Det som har en motor eller hjul låter hela tiden (CollectEngines).</summary>
    private static SoundSource? MachineSound(string unit, Person p) => unit switch
    {
        "rosa" => new SoundSource("ko", Vector2.Zero, SoundKind.Animal),
        "flaskkavalleriet" => new SoundSource("gris", Vector2.Zero, SoundKind.Animal),
        "hoskrindan" => new SoundSource("frusta", Vector2.Zero, SoundKind.Animal),
        "cykelkaren" => new SoundSource("cykelklocka", Vector2.Zero, SoundKind.Work),
        _ => null,
    };

    /// <summary>Det i fält som låter hela tiden: traktorn, ångpiskan med eld i pannan och höskrindan när den rullar.</summary>
    public void CollectEngines(Action<string, Vector2> add)
    {
        var s = _match.State;
        foreach (var p in s.People)
        {
            if (p.Unit < 0 || p.Role != PersonRole.Soldier) continue;
            string? engine = s.Data.Units[p.Unit].Id switch
            {
                "traktorn" when p.Fuel > 0 => "traktor",
                "angpiskan" when p.Fuel > 0 => "angmaskin",
                "hoskrindan" when p.IsMoving => "skrinda",
                _ => null,
            };
            // Där ekipaget syns: det rullar mjukt genom rutorna (Wagon)
            if (engine is not null) add(engine, GameAudio.World?.ViewOf(p.Id)?.Position ?? WorldView.TileCenter(p.Tile));
        }
    }

    /// <summary>Det som någon gör med händerna, och inte det som går av sig självt som kvarnen, eller djuren.</summary>
    private static bool IsByHand(string sound) => sound is "sag" or "yxa" or "stad" or "hammare" or "plask";

    private static (string Name, SoundKind Kind)? BuildingSound(Building b)
    {
        bool working = b.CurrentRecipe >= 0 && b.HasWorker;
        return b.Def.Id switch
        {
            "honshuset" when b.HasWorker => ("hona", SoundKind.Animal),
            "gashagen" when b.HasWorker => ("gas", SoundKind.Animal),
            "grisstian" when b.HasWorker => ("gris", SoundKind.Animal),
            "ladugarden" when b.HasWorker => ("ko", SoundKind.Animal),
            "farhagen" when b.HasWorker => ("far", SoundKind.Animal),
            "hundkojan" when b.AwayUntil == 0 => ("hund", SoundKind.Animal),
            "sagboden" when working => ("sag", SoundKind.Work),
            "vedboden" when working => ("yxa", SoundKind.Work),
            "brunnen" when working => ("plask", SoundKind.Work),
            "kvarnen" when working => ("kvarn", SoundKind.Work),
            "smedjan" when working => ("stad", SoundKind.Work),
            "snickarboden" or "uppfinnarverkstan" or "maskinhallen" when working => ("hammare", SoundKind.Work),
            "stickstugan" when working => ("stickor", SoundKind.Work),
            "rosteriet" when working => ("kaffepanna", SoundKind.Work),
            _ => null,
        };
    }
}
