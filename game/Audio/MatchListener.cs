using System;
using System.Collections.Generic;
using System.IO;
using Godot;
using Hallonkriget.Game.Net;
using Hallonkriget.Game.View;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Advice;
using Hallonkriget.Sim.Buildings;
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
/// Läser GameState efter varje tick och märker vad som har hänt sedan förra: ett bygge blev klart, ett
/// slag föll, någon gav upp, söndagen eller rasten började. Ändrar aldrig matchen.
/// </summary>
public sealed class MatchListener
{
    private readonly record struct Seen(int StrikeTimer, PersonJob Job, int Unit, TilePoint Tile, int Tick);

    /// <summary>Så många slag inom FightWindow räknas som en strid, och så länge efter det sista varar den.</summary>
    private const int FightStrikes = 3;
    private const int FightWindow = 8 * GameState.TicksPerSecond;
    private const int FightLasts = 15 * GameState.TicksPerSecond;

    private readonly LocalMatch _match;
    private readonly Advisor _advisor;
    private readonly Dictionary<int, Seen> _people = new();
    private readonly List<int> _gone = new();
    private readonly List<BuildingStage> _stages = new();
    private readonly List<int> _buildingStrikes = new();
    private readonly Queue<int> _strikes = new();
    private bool _sunday, _break, _fighting;
    private int _lastStrike;

    public LocalMatch Match => _match;

    /// <summary>Något hände på en plats. Det sista säger om det är spelarens eget.</summary>
    public event Action<SoundSource, bool>? Happened;

    /// <summary>Något hände som gäller spelaren och inte hör till en plats.</summary>
    public event Action<string>? Announced;

    public MusicMode Mode { get; private set; }

    public MatchListener(LocalMatch match)
    {
        _match = match;
        var faction = match.State.Players[match.LocalPlayer].Faction;
        var lines = AdvisorLines.Parse(File.ReadAllText(Path.Combine(GameFiles.DataDir, "radgivare.json")), faction);
        // En egen rådgivare som bara läser. Den säger samma sak i samma tick som den i hörnet.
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
        bool army = WatchPeople(s, silent);

        bool sunday = GameClock.IsSunday(s.TickCount), coffee = s.IsCoffeeBreak;
        if (!silent && sunday && !_sunday) Announced?.Invoke("kyrkklocka");
        if (!silent && coffee && !_break && HasCoffeeDrinkers(s)) Announced?.Invoke("kaffepanna");
        (_sunday, _break) = (sunday, coffee);
        if (_advisor.Update(s) is { Warning: not null } && !silent) Announced?.Invoke("varning");

        while (_strikes.Count > 0 && s.TickCount - _strikes.Peek() > FightWindow) _strikes.Dequeue();
        if (_strikes.Count >= FightStrikes) _fighting = true;
        else if (_fighting && s.TickCount - _lastStrike > FightLasts) _fighting = false;
        Mode = _fighting ? MusicMode.Battle : army ? MusicMode.Mobilising : MusicMode.Farm;
    }

    private void WatchBuildings(GameState s, bool silent)
    {
        for (int i = 0; i < s.Buildings.Count; i++)
        {
            var b = s.Buildings[i];
            bool own = b.Owner == _match.LocalPlayer;
            if (i >= _stages.Count)
            {
                _stages.Add(b.Stage);
                _buildingStrikes.Add(b.StrikeTimer);
                if (!silent && own) Announced?.Invoke("placera");
                continue;
            }
            if (_stages[i] != b.Stage)
            {
                _stages[i] = b.Stage;
                // Gärdsgården byggs ruta för ruta: bara hammaren hörs.
                if (b.Stage == BuildingStage.Done) Emit(silent, b.Def.IsWall ? "hammare" : "klart", Center(b), SoundKind.Event, own);
                if (b.Stage == BuildingStage.Ruined) Emit(silent, "vedtra", Center(b), SoundKind.Combat, own);
            }
            // Vedtraven och hunden i kojan slår själva.
            if (b.StrikeTimer > _buildingStrikes[i])
            {
                Emit(silent, b.Def.Id == "hundkojan" ? "hund" : "vedtra", Center(b), SoundKind.Combat, own);
                if (own) CountStrike(s.TickCount);
            }
            _buildingStrikes[i] = b.StrikeTimer;
        }
    }

    /// <summary>Slagen, och de som ger upp. Svarar om spelaren har en armé (gubben räknas inte).</summary>
    private bool WatchPeople(GameState s, bool silent)
    {
        bool army = false;
        int tick = s.TickCount;
        foreach (var p in s.People)
        {
            bool own = p.Owner == _match.LocalPlayer;
            bool soldier = p.Role == PersonRole.Soldier && p.Unit >= 0;
            if (own && soldier && !s.Data.Units[p.Unit].Hero) army = true;
            if (_people.TryGetValue(p.Id, out var before))
            {
                if (soldier && p.StrikeTimer > before.StrikeTimer)
                {
                    Emit(silent, StrikeSound(s.Data.Units[p.Unit].Id, p.FoeBuilding >= 0), WorldView.TileCenter(p.Tile), SoundKind.Combat, own);
                    if (own || AimsAtLocal(s, p)) CountStrike(tick);
                }
                if (p.Job == PersonJob.ToHome && before.Job != PersonJob.ToHome)
                    Emit(silent, "suck", WorldView.TileCenter(p.Tile), SoundKind.Event, own);
            }
            _people[p.Id] = new Seen(p.StrikeTimer, p.Job, soldier ? p.Unit : -1, p.Tile, tick);
        }

        // Djuren som ger upp går hem till sitt hus och försvinner ur listan.
        _gone.Clear();
        foreach (var (id, seen) in _people)
            if (seen.Tick != tick) _gone.Add(id);
        foreach (int id in _gone)
        {
            var seen = _people[id];
            _people.Remove(id);
            if (seen.Unit < 0 || s.Data.Units[seen.Unit].Recruits > 0) continue;
            Emit(silent, s.Data.Units[seen.Unit].Timid ? "hona" : "gas", WorldView.TileCenter(seen.Tile), SoundKind.Combat, false);
        }
        return army;
    }

    private static string StrikeSound(string unit, bool building) => unit switch
    {
        "slangbellepojkarna" => "slangbella",
        "vedkatapulten" => "vedtra",
        "gubben" => "salthagel",
        "honschocktruppen" => "hona",
        "gasskvadronen" => "gas",
        _ => building ? "vedtra" : "traff",
    };

    private bool AimsAtLocal(GameState s, Person p)
    {
        if (p.FoeBuilding >= 0) return s.Buildings[p.FoeBuilding].Owner == _match.LocalPlayer;
        if (p.Foe < 0) return false;
        foreach (var q in s.People)
            if (q.Id == p.Foe) return q.Owner == _match.LocalPlayer;
        return false;
    }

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
            if (p.Inside || p.StepProgress < p.StepTotal && p.Role != PersonRole.Soldier) continue;
            var at = WorldView.TileCenter(p.Tile);
            if (p.Job is PersonJob.Building or PersonJob.Repairing) into.Add(new SoundSource("hammare", at, SoundKind.Work));
            else if (p.Job == PersonJob.Gathering && GatherSound(s, p) is { } work) into.Add(new SoundSource(work, at, SoundKind.Work));
            else if (p.Role == PersonRole.Soldier && p.Unit >= 0 && s.Data.Units[p.Unit] is var u && u.Recruits == 0 && !u.Hero)
                into.Add(u.Timid ? new SoundSource("hona", at, SoundKind.Animal)
                    : p.Foe >= 0 ? new SoundSource("vas", at, SoundKind.Combat) : new SoundSource("gas", at, SoundKind.Animal));
        }
    }

    /// <summary>Traktorerna i fält som har bensin.</summary>
    public void CollectTractors(List<Vector2> into)
    {
        var s = _match.State;
        foreach (var p in s.People)
            if (p.Unit >= 0 && p.Role == PersonRole.Soldier && p.Fuel > 0 && s.Data.Units[p.Unit].Fuel is not null)
                into.Add(WorldView.TileCenter(p.Tile));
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
