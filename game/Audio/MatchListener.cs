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
public readonly record struct SoundSource(string Name, Vector2 Position, SoundKind Kind);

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
        bool army = HasArmy(s);

        bool church = s.IsChurchTime, coffee = s.IsCoffeeBreak;
        if (!silent && church && !_church) Announced?.Invoke("kyrkklocka");
        if (!silent && coffee && !_break && HasCoffeeDrinkers(s)) Announced?.Invoke("kaffepanna");
        (_church, _break) = (church, coffee);
        int hour = GameClock.Hour(s.Clock);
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
                if (!silent && own) Announced?.Invoke("placera");
                continue;
            }
            if (_stages[i] == b.Stage) continue;
            _stages[i] = b.Stage;
            // Raset hörs när det syns (BuildingView.BeginCollapse). Muren som slås i bitar har bara sina bitar.
            if (b.Stage == BuildingStage.Ruined && !b.Demolished) Emit(silent, b.Def.IsWall ? "vedtra" : "brak", Center(b), SoundKind.Combat, own);
        }
    }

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
        int shooter = -1;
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
                case GameEventKind.Demolished:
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
                    // Ett vedlass som träffar flera är ett skott.
                    if (e.Kind == GameEventKind.Shot && e.Person == shooter) break;
                    shooter = e.Kind == GameEventKind.Shot ? e.Person : -1;
                    if (Find(s, e.Person) is { Unit: >= 0 } p)
                        if (LaunchSound(s.Data.Units[p.Unit].Id) is { } launch) Hear(launch, WorldView.TileCenter(p.Tile), SoundKind.Combat, own);
                    break;
                // Vedtraven och hunden i kojan slår själva. Det hörs när det syns (BuildingView).
                case GameEventKind.HouseStrike:
                    if (own || AimsAtLocal(s, e)) CountStrike(s.TickCount);
                    break;
                case GameEventKind.GaveUp when e.Unit >= 0 && s.Data.Units[e.Unit] is { Recruits: 0, Hero: false } animal:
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

    /// <summary>Har spelaren en armé? Gubben räknas inte.</summary>
    private bool HasArmy(GameState s)
    {
        foreach (var p in s.People)
            if (p.Owner == _match.LocalPlayer && p.Role == PersonRole.Soldier && p.Unit >= 0 && !s.Data.Units[p.Unit].Hero) return true;
        return false;
    }

    /// <summary>Det som hörs när någon slår till eller skjuter. Träffen hörs när den syns (PersonView.Struck, WorldView.MissileLanded).</summary>
    private static string? LaunchSound(string unit) => unit switch
    {
        "slangbellepojkarna" or "hoskrindan" => "slangbella",
        "vedkatapulten" => "katapult",
        "gubben" => "salthagel",
        "honschocktruppen" => "hona",
        "gasskvadronen" => "gas",
        _ => null,
    };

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
            if (BuildingSound(b) is not { } sound) continue;
            into.Add(new SoundSource(sound.Name, Center(b), sound.Kind));
        }
        foreach (var p in s.People)
        {
            if (!p.Inside && p.IsMoving && (s.Map.PathAt(p.Tile) == PathState.Gravel || s.Map.TerrainAt(p.Tile) == Terrain.Road))
                into.Add(new SoundSource("steg", WorldView.TileCenter(p.Tile), SoundKind.Work));
            if (p.Inside || p.StepProgress < p.StepTotal && p.Role != PersonRole.Soldier) continue;
            var at = WorldView.TileCenter(p.Tile);
            if (p.Role == PersonRole.Soldier && p.Unit >= 0 && MachineSound(s.Data.Units[p.Unit].Id, p) is { } own) into.Add(own with { Position = at });
            if (p.Job is PersonJob.Building or PersonJob.Repairing or PersonJob.Treading or PersonJob.LayingGravel or PersonJob.Eating || p.Role == PersonRole.Soldier && s.IsCoffeeBreak)
            {
                if (SeenSound(s, p) is { } seen) into.Add(new SoundSource(seen, at, SoundKind.Work));
            }
            else if (p.Job == PersonJob.Gathering && GatherSound(s, p) is { } work) into.Add(new SoundSource(work, at, SoundKind.Work));
            else if (p.Role == PersonRole.Soldier && p.Unit >= 0 && s.Data.Units[p.Unit] is var u && u.Recruits == 0 && !u.Hero)
                into.Add(u.Timid ? new SoundSource("hona", at, SoundKind.Animal)
                    : p.Foe >= 0 ? new SoundSource("vas", at, SoundKind.Combat) : new SoundSource("gas", at, SoundKind.Animal));
        }
    }

    /// <summary>
    /// Det personen syns göra, ur bilden: på ett bygge går hantlangarna mellan spaden, sågen och hammaren, och simuleringen vet bara att
    /// de bygger. Den som rastar sitter med en kopp.
    /// </summary>
    private static string? SeenSound(GameState s, Person p)
    {
        if (GameAudio.World?.ViewOf(p.Id) is not { Visible: true } view) return null;
        if (p.Job == PersonJob.Eating) return "koppar";
        return view.Motion switch
        {
            "hamra" => "hammare",
            "kapa" => "sag",
            "grava" or "kratta" => "spade",
            // Sten på en mur, eller i grunden till ett hus.
            "plocka" when p.Job == PersonJob.Building && p.Target >= 0 && LaysStone(s.Buildings[p.Target]) => "sten",
            "fika" => "koppar",
            _ => null,
        };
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
            if (engine is not null) add(engine, WorldView.TileCenter(p.Tile));
        }
    }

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

    private static string? GatherSound(GameState s, Person p) => p.Profession switch
    {
        "skogshuggare" => "yxa",
        "stenrojare" => "sten",
        "slatterkarl" => "lie",
        "fiskare" => "plask",
        // Bonden skördar med lie. Att så hörs inte.
        "bonde" when s.Map.CropAt(p.TargetTile) == CropStage.Ripe => "lie",
        _ => null,
    };
}
