using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Hallonkriget.Game.Ui;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Data;
using Snapshot = Hallonkriget.Sim.Replay.Snapshot;
using SimReplay = Hallonkriget.Sim.Replay.Replay;

namespace Hallonkriget.Game.Net;

/// <summary>
/// En sparad match att titta på. Den spelas upp ur reprisen, tick för tick, i den fart man vill. LocalPlayer är den vars ögon
/// man ser med: panelen, färgerna och berättaren är hens. Det går inte att ge kommandon.
///
/// Var femte minut i matchen sparas en ögonblicksbild (sim/Replay/Snapshot.cs) i minnet. Bakåt går det genom att räkna från den
/// närmaste (At). Det tar ett ögonblick, och ska ändå göras vid sidan av bildrutan.
///
/// Utan Godot, så att den provas av sim.tests.
/// </summary>
public sealed class ReplayMatch : IMatch
{
    public const double TickSeconds = 1.0 / GameState.TicksPerSecond;

    /// <summary>Farterna att välja på, utöver paus.</summary>
    public static readonly int[] Speeds = { 1, 2, 4, 8 };

    private const int MaxTicksPerFrame = 20;

    /// <summary>Så ofta sparas en bild att hoppa tillbaka till.</summary>
    public const int MarkEvery = 5 * 60 * GameState.TicksPerSecond;

    /// <summary>Det som finns i en bild: matchen, och alla gårdarnas minnen.</summary>
    private sealed record Moment(GameState State, MatchMemory[] Memories);

    /// <summary>Bilderna, i ordning efter tick. Delas av alla hopp i samma repris, också av den som visas medan en annan räknas fram.</summary>
    private readonly SortedList<int, byte[]> _marks;
    private readonly int _markEvery;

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

    /// <summary>Var det senaste hoppet började räkna.</summary>
    public int CountedFrom { get; private set; }

    public event Action? Ticked;

    /// <exception cref="InvalidDataException">Reprisen kommer från andra regler eller annan speldata.</exception>
    public ReplayMatch(GameData data, SimReplay replay, byte watching = 0, int markEvery = MarkEvery)
    {
        if (!replay.Fits(data)) throw new InvalidDataException("Reprisen kommer från en annan version av spelet");
        (Data, Replay) = (data, replay);
        State = GameState.NewMatch(replay.Setup(data));
        _memories = Follow(State);
        LocalPlayer = watching < State.Players.Count ? watching : (byte)0;
        SeesAll = State.Sight == SightRule.Seen;
        (_marks, _markEvery) = (new(), markEvery);
    }

    /// <summary>Samma repris från en av bilderna.</summary>
    private ReplayMatch(ReplayMatch from, Moment moment)
    {
        (Data, Replay, _marks, _markEvery) = (from.Data, from.Replay, from._marks, from._markEvery);
        (State, _memories) = (moment.State, moment.Memories);
        (LocalPlayer, SeesAll, Speed) = (from.LocalPlayer, from.SeesAll, from.Speed);
        int tick = State.TickCount;
        while (_next < Replay.Commands.Count && Replay.Commands[_next].Tick < tick) _next++;
        if (from.WrongAt >= 0 && from.WrongAt <= tick) WrongAt = from.WrongAt;
    }

    public static ReplayMatch Load(string path, GameData data) => new(data, SimReplay.FromBytes(File.ReadAllBytes(path)));

    /// <summary>Se matchen med någon annans ögon. Gränssnittet byggs om efteråt, för det är olika för lägren.</summary>
    /// <param name="viewer">Spelaren, eller -1 för att se allt i en match där var och en bara såg det den såg.</param>
    public void WatchAs(int viewer)
    {
        SeesAll = viewer < 0;
        if (viewer >= 0 && viewer < State.Players.Count) LocalPlayer = (byte)viewer;
    }

    /// <summary>Den som bara tittar på ser allt, tills den väljer någons ögon. Har bara betydelse där var och en ser sitt (SightRule.Seen).</summary>
    public bool SeesAll { get; private set; }

    public int Viewer => SeesAll ? -1 : LocalPlayer;

    /// <summary>
    /// Den här matchen vid ett annat tick. Framåt räknas en kopia vidare, och bakåt blir det en ny från närmaste bild. Den här rörs inte:
    /// hoppet räknas på en annan tråd (Spel.Prepare), och så länge ligger den kvar på skärmen och ljudet läser den varje bildruta.
    /// </summary>
    /// <param name="reached">Får veta hur långt räkningen har kommit, 0–1. Kommer från samma tråd som räknar.</param>
    public ReplayMatch At(int tick, Action<float>? reached = null)
    {
        tick = Math.Clamp(tick, 0, Length);
        if (tick == State.TickCount) return this;
        var match = tick > State.TickCount ? Copy() : Earlier(tick);
        int from = match.CountedFrom = match.State.TickCount;
        while (match.State.TickCount < tick)
        {
            match.Step();
            if (match.State.TickCount % 200 == 0) reached?.Invoke((match.State.TickCount - from) / (float)(tick - from));
        }
        match._accumulator = 0;
        return match;
    }

    /// <summary>Från början, med bilderna som redan finns.</summary>
    private ReplayMatch FromStart()
    {
        var state = GameState.NewMatch(Replay.Setup(Data));
        return new ReplayMatch(this, new Moment(state, Follow(state)));
    }

    /// <summary>Samma match vid samma tick, med ett eget tillstånd.</summary>
    private ReplayMatch Copy() => new(this, Snapshot.Read<Moment>(Snapshot.Write(new Moment(State, _memories), Data), Data));

    private static MatchMemory[] Follow(GameState state) => state.Players.Select(p => new MatchMemory(state, p.Id)).ToArray();

    private ReplayMatch Earlier(int tick)
    {
        byte[]? mark = null;
        lock (_marks)
            foreach (var (at, bytes) in _marks)
                if (at <= tick) mark = bytes;
        return mark is null ? FromStart() : new ReplayMatch(this, Snapshot.Read<Moment>(mark, Data));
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
        if (State.TickCount % _markEvery == 0) Mark();
    }

    private void Mark()
    {
        lock (_marks)
            if (!_marks.ContainsKey(State.TickCount)) _marks.Add(State.TickCount, Snapshot.Write(new Moment(State, _memories), Data));
    }

    public Func<byte[]> Pack() => Replay.ToBytes;
}
