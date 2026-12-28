using System;
using System.Collections.Generic;
using System.IO;
using Hallonkriget.Game.Ui;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Advice;
using Hallonkriget.Sim.Ai;
using Hallonkriget.Sim.Campaign;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Map;
using SimReplay = Hallonkriget.Sim.Replay.Replay;

namespace Hallonkriget.Game.Net;

/// <summary>
/// En match på den här datorn. Gränssnittet ändrar aldrig spelet direkt: ett klick blir ett
/// kommando i kön, och kommandona körs i nästa tick. I enspelarläge är "nätverket" bara den här
/// kön. Allt som körs spelas in i en repris, som också är sparfilen.
/// </summary>
public sealed class LocalMatch : IMatch
{
    public const double TickSeconds = 1.0 / GameState.TicksPerSecond;

    /// <summary>Högst så många tick per bildruta, så att en långsam dator inte hamnar i en spiral.</summary>
    private const int MaxTicksPerFrame = 20;

    public GameState State { get; private set; }
    public GameData Data { get; }
    public SimReplay Replay { get; private set; }
    public byte LocalPlayer { get; }
    public bool IsNetwork => false;
    public string? Notice => null;

    /// <summary>0 är paus, 1 normal och 2 dubbel hastighet.</summary>
    public int Speed { get; set; } = 1;

    /// <summary>Hur långt mot nästa tick vi har kommit, 0–1. Vyn ritar mittemellan.</summary>
    public float Alpha => (float)(_accumulator / TickSeconds);

    /// <summary>Efter varje tick, så att vyn kan spara läget att rita från.</summary>
    public event Action? Ticked;

    /// <summary>En datorspelare som spelar en byggordning åt någon, till exempel i en visning.</summary>
    public BuildOrderPlayer? Autopilot { get; set; }

    /// <summary>En låtsad nybörjare som gör det Sixten säger, för den som mäter hur en första match blir (TextPressure).</summary>
    public AdvicePlayer? Newcomer { get; set; }

    /// <summary>Likadant i ett uppdrag, med dess spelplan.</summary>
    public MissionPlanPlayer? MissionPilot { get; set; }

    /// <summary>
    /// Rådgivaren som har följt matchen från början, så att den minns vad den har sagt. Null i en ny match tills
    /// AdvisorCorner har satt den. Den följer med i sparfilen.
    /// </summary>
    public Advisor? Advisor { get; set; }

    public MatchMemory Memory { get; }

    private readonly List<Command> _pending = new();
    private readonly List<Command> _tickCommands = new();
    private double _accumulator;

    /// <summary>
    /// En ny match mot så många grannar som sägs, högst så många som kartan rymmer. De spelas av datorn med
    /// den svårighetsgrad som anges.
    /// </summary>
    public LocalMatch(GameData data, MapDef map, ulong seed, Faction faction, Difficulty opponent = Difficulty.Normal, int neighbours = 1, MatchStart start = MatchStart.Normal, VictoryRule victory = VictoryRule.ThicketOrStores, SightRule sight = SightRule.All, PlaceRule places = PlaceRule.None)
    {
        Data = data;
        LocalPlayer = 0;
        var setup = MatchSetup.OnMap(seed, map, data, Players(map, faction, opponent, neighbours, computer: false)) with { Start = start, Victory = victory, Sight = sight, Places = places };
        State = GameState.NewMatch(setup);
        Replay = SimReplay.For(setup);
        Memory = new MatchMemory(State, LocalPlayer);
    }

    /// <summary>Ett uppdrag i kampanjen.</summary>
    public LocalMatch(GameData data, Mission mission)
    {
        Data = data;
        var setup = MatchSetup.ForMission(mission, data);
        State = GameState.NewMatch(setup);
        Replay = SimReplay.For(setup);
        Memory = new MatchMemory(State, LocalPlayer);
    }

    private LocalMatch(GameData data, SimReplay replay, GameState state, MatchMemory? memory)
    {
        Data = data;
        Replay = replay;
        State = state;
        LocalPlayer = 0;
        Memory = memory ?? new MatchMemory(state, LocalPlayer);
    }

    /// <summary>Spelaren först och sedan grannarna. Lägren turas om runt kartan, så att den närmaste har det andra.</summary>
    public static PlayerSetup[] Players(MapDef map, Faction faction, Difficulty opponent, int neighbours, bool computer)
    {
        var other = faction == Faction.Torpet ? Faction.Storgarden : Faction.Torpet;
        var players = new PlayerSetup[1 + Math.Clamp(neighbours, 0, map.Starts.Length - 1)];
        for (int i = 0; i < players.Length; i++) players[i] = new PlayerSetup(i % 2 == 0 ? faction : other, i > 0 || computer, null, opponent);
        if (!computer) players[0] = new PlayerSetup(faction, false);
        return players;
    }

    /// <summary>Ett kommando från spelaren. Det körs i nästa tick.</summary>
    public void Submit(CommandType type, int a = 0, int b = 0, int c = 0) =>
        _pending.Add(new Command(0, LocalPlayer, type, a, b, c));

    /// <summary>Kör de tick som hunnit gå sedan förra bildrutan.</summary>
    public void Update(double delta)
    {
        if (Speed == 0) return;
        _accumulator += delta * Speed;
        int ticks = 0;
        while (_accumulator >= TickSeconds && ticks < MaxTicksPerFrame)
        {
            Step();
            _accumulator -= TickSeconds;
            ticks++;
        }
        if (ticks == MaxTicksPerFrame) _accumulator = 0;
    }

    /// <summary>Ett tick, med de kommandon som väntar.</summary>
    public void Step()
    {
        _tickCommands.Clear();
        foreach (var c in _pending) _tickCommands.Add(c with { Tick = State.TickCount });
        _pending.Clear();
        if (Autopilot is not null) _tickCommands.AddRange(Autopilot.Next(State));
        if (Newcomer is not null) _tickCommands.AddRange(Newcomer.Next(State));
        if (MissionPilot is not null) _tickCommands.AddRange(MissionPilot.Next(State));
        Replay.Record(State.TickCount, _tickCommands);
        State.Tick(_tickCommands);
        Replay.AfterTick(State);
        Memory.Update(State);
        Ticked?.Invoke();
    }

    /// <summary>Spolar fram utan att rita, till exempel för en skärmbild.</summary>
    public void FastForward(int ticks)
    {
        for (int i = 0; i < ticks && State.Mission is not { Outcome: not MissionOutcome.Ongoing }; i++) Step();
    }

    /// <summary>Utan rådgivare, i en visning, sparas bara reprisen: han går inte att börja om mitt i.</summary>
    public Func<byte[]> Pack() => SaveFile.Take(Replay, Advisor is { } a ? new SaveFile.Moment(State, Memory, a) : null);

    /// <summary>Läser en sparfil: ögonblicksbilden om den går att använda, annars spelas matchen upp till där den sparades.</summary>
    public static LocalMatch Load(string path, GameData data) => Read(File.ReadAllBytes(path), data);

    /// <summary>Som Load, med det som skulle ha stått i filen.</summary>
    public static LocalMatch Read(byte[] file, GameData data)
    {
        var (replay, moment) = SaveFile.Read(file, data);
        if (moment is not null)
        {
            moment.Advisor.Chatter = Settings.Chatter; // kan ha ändrats sedan dess
            return new LocalMatch(data, replay, moment.State, moment.Memory) { Advisor = moment.Advisor };
        }
        Advisor? advisor = null;
        MatchMemory? memory = null;
        var state = replay.Play(data, afterTick: s =>
        {
            advisor ??= AdvisorCorner.AdvisorFor(s, 0);
            if (!s.Players[0].Defeated) advisor.Update(s);
            memory ??= new MatchMemory(s, 0);
            memory.Update(s);
        });
        return new LocalMatch(data, replay, state, memory) { Advisor = advisor };
    }
}
