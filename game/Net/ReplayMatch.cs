using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Hallonkriget.Game.Ui;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Data;
using SimReplay = Hallonkriget.Sim.Replay.Replay;

namespace Hallonkriget.Game.Net;

/// <summary>
/// En sparad match att titta på. Den spelas upp ur reprisen, tick för tick, i den fart man vill. LocalPlayer är den vars ögon
/// man ser med: panelen, färgerna och berättaren är hens. Det går inte att ge kommandon.
///
/// Bakåt går det bara genom att räkna om från början (At). Det tar några sekunder och ska göras vid sidan av bildrutan.
///
/// Utan Godot, så att den provas av sim.tests.
/// </summary>
public sealed class ReplayMatch : IMatch
{
    public const double TickSeconds = 1.0 / GameState.TicksPerSecond;

    /// <summary>Farterna att välja på, utöver paus.</summary>
    public static readonly int[] Speeds = { 1, 2, 4, 8 };

    private const int MaxTicksPerFrame = 20;

    private readonly List<Command> _tickCommands = new();
    private readonly MatchMemory[] _memories;
    private int _next, _check;
    private double _accumulator;

    public GameState State { get; }
    public GameData Data { get; }
    public SimReplay Replay { get; }
    public byte LocalPlayer { get; private set; }
    public bool IsNetwork => false;
    public string? Notice => null;
    public int Speed { get; set; } = 1;
    public float Alpha => AtEnd ? 0 : (float)(_accumulator / TickSeconds);

    /// <summary>Det som har hänt gården man ser med. Alla gårdarnas minnen följer med, så att man kan byta.</summary>
    public MatchMemory Memory => _memories[LocalPlayer];

    /// <summary>Hela matchen, i tick.</summary>
    public int Length => Replay.EndTick;

    public bool AtEnd => State.TickCount >= Length;

    /// <summary>Första ticket där kontrollsumman inte stämde, eller -1. Då är det inte längre den matchen som visas.</summary>
    public int WrongAt { get; private set; } = -1;

    public event Action? Ticked;

    /// <exception cref="InvalidDataException">Reprisen kommer från andra regler eller annan speldata.</exception>
    public ReplayMatch(GameData data, SimReplay replay, byte watching = 0)
    {
        if (!replay.Fits(data)) throw new InvalidDataException("Reprisen kommer från en annan version av spelet");
        (Data, Replay) = (data, replay);
        State = GameState.NewMatch(replay.Setup(data));
        _memories = State.Players.Select(p => new MatchMemory(State, p.Id)).ToArray();
        LocalPlayer = watching < State.Players.Count ? watching : (byte)0;
    }

    public static ReplayMatch Load(string path, GameData data) => new(data, SimReplay.FromBytes(File.ReadAllBytes(path)));

    /// <summary>Se matchen med någon annans ögon. Gränssnittet byggs om efteråt, för det är olika för lägren.</summary>
    public void WatchAs(byte player)
    {
        if (player < State.Players.Count) LocalPlayer = player;
    }

    /// <summary>Den här matchen vid ett annat tick. Framåt räknas den vidare, och bakåt blir det en ny från början.</summary>
    /// <param name="reached">Får veta hur långt räkningen har kommit, 0–1. Kommer från samma tråd som räknar.</param>
    public ReplayMatch At(int tick, Action<float>? reached = null)
    {
        tick = Math.Clamp(tick, 0, Length);
        var match = tick >= State.TickCount ? this : new ReplayMatch(Data, Replay, LocalPlayer) { Speed = Speed };
        int from = match.State.TickCount;
        while (match.State.TickCount < tick)
        {
            match.Step();
            if (match.State.TickCount % 200 == 0) reached?.Invoke((match.State.TickCount - from) / (float)(tick - from));
        }
        match._accumulator = 0;
        return match;
    }

    /// <summary>Här finns ingen att lyda.</summary>
    public void Submit(CommandType type, int a = 0, int b = 0, int c = 0) { }

    public void Update(double delta)
    {
        if (Speed == 0 || AtEnd) return;
        _accumulator += delta * Speed;
        int ticks = 0;
        while (_accumulator >= TickSeconds && ticks < MaxTicksPerFrame && !AtEnd)
        {
            Step();
            Ticked?.Invoke();
            _accumulator -= TickSeconds;
            ticks++;
        }
        if (ticks == MaxTicksPerFrame) _accumulator = 0;
        if (AtEnd) Speed = 0;
    }

    private void Step()
    {
        _tickCommands.Clear();
        var commands = Replay.Commands;
        while (_next < commands.Count && commands[_next].Tick == State.TickCount) _tickCommands.Add(commands[_next++]);
        State.Tick(_tickCommands);
        foreach (var memory in _memories) memory.Update(State);
        var sums = Replay.Checksums;
        while (_check < sums.Count && sums[_check].Tick < State.TickCount) _check++;
        if (WrongAt < 0 && _check < sums.Count && sums[_check].Tick == State.TickCount && sums[_check].Hash != State.Hash()) WrongAt = State.TickCount;
    }

    public void Save(string path) => File.WriteAllBytes(path, Replay.ToBytes());
}
