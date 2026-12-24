using Hallonkriget.Sim;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Replay;

namespace Hallonkriget.Net;

/// <summary>
/// En spelares simulering i en match i låsteg. Den här klassen vet inget om nätet: den får in allas
/// kommandon steg för steg, säger när nästa tick får köras och vem som saknas, och jämför kontrollsummor.
///
/// Ett steg är 2 tick. Det spelaren gör medan steg N pågår körs i steg N+2. När steg N är kört är
/// spelarens lista för N+2 färdig och ska till alla andra, även när den är tom. Ett steg är komplett när
/// alla människors listor finns. Datorspelarna räknas ut av simuleringen och skickar ingenting.
/// </summary>
public sealed class Lockstep
{
    public const int TicksPerStep = 2;

    /// <summary>Så många steg efter att det gavs körs ett kommando.</summary>
    public const int Delay = 2;

    /// <summary>
    /// Det sista steget en match kan nå: två dygn i ett sträck. Listor för senare steg tas inte emot, så att ett stegnummer
    /// som inte kan stämma aldrig får listan över steg att växa dit.
    /// </summary>
    public const int LastStep = 48 * 3600 * GameState.TicksPerSecond / TicksPerStep;

    /// <summary>Så ofta jämförs kontrollsummor, i tick.</summary>
    public const int ChecksumInterval = 10;

    private const int NeverLeaves = int.MaxValue;
    private static readonly Command[] NoCommands = Array.Empty<Command>();

    /// <summary>_steps[steg][spelare]: listorna som har kommit. De sparas hela matchen, för den som återansluter.</summary>
    private readonly List<Command[]?[]> _steps = new();

    /// <summary>Sista steget där spelarens lista behövs: det där datorn tar över. -1 för en datorspelare.</summary>
    private readonly int[] _lastStep;

    private readonly List<(CommandType Type, int A, int B, int C)> _pending = new();
    private readonly List<Command> _tickCommands = new();
    private readonly List<ulong> _hashes = new();
    private readonly List<Checksum> _earlyChecksums = new();

    public GameState State { get; }
    public GameData Data { get; }
    public Replay Replay { get; }
    public byte LocalPlayer { get; }
    public int PlayerCount => _lastStep.Length;

    /// <summary>Steget som körs nu, eller härnäst.</summary>
    public int NextStep => State.TickCount / TicksPerStep;

    /// <summary>Första tick där någons kontrollsumma skiljde sig från vår, eller -1.</summary>
    public int DesyncTick { get; private set; } = -1;

    /// <summary>Spelaren vars summa skiljde sig där.</summary>
    public int DesyncPlayer { get; private set; } = -1;

    /// <summary>Vår egen lista för ett steg är färdig och ska skickas.</summary>
    public event Action<StepBatch>? BatchReady;

    /// <summary>Vår kontrollsumma är uträknad och ska skickas.</summary>
    public event Action<Checksum>? ChecksumReady;

    /// <summary>Efter varje tick.</summary>
    public event Action? Ticked;

    /// <summary>Datorn har tagit över spelarens gård.</summary>
    public event Action<int>? TakenOver;

    /// <summary>Matchen enligt uppsättningen i en tom repris, sedd av en av spelarna.</summary>
    public Lockstep(GameData data, Replay setup, byte localPlayer)
    {
        if (setup.DataFingerprint != data.Fingerprint) throw new ArgumentException("Matchen har annan speldata");
        if (setup.Rules != Replay.RulesVersion) throw new ArgumentException("Matchen har andra regler");
        if (localPlayer >= setup.Players.Count) throw new ArgumentException("Spelaren finns inte i matchen");
        Data = data;
        LocalPlayer = localPlayer;
        State = GameState.NewMatch(setup.Setup(data));
        Replay = new Replay(setup.Seed, setup.Map, setup.Players, data.Fingerprint) { Interval = ChecksumInterval, Start = setup.Start, Victory = setup.Victory };
        _lastStep = setup.Players.Select(p => p.IsComputer ? -1 : NeverLeaves).ToArray();
        // Inget kan ha getts för de första stegen, så de är tomma för alla.
        for (int step = 0; step < Delay; step++)
            for (int p = 0; p < PlayerCount; p++)
                if (Needed(p, step)) Slot(step)[p] = NoCommands;
    }

    /// <summary>Ett kommando från spelaren här.</summary>
    public void Submit(CommandType type, int a, int b, int c) => _pending.Add((type, a, b, c));

    /// <summary>Behövs spelarens lista för att köra steget?</summary>
    public bool Needed(int player, int step) => step <= _lastStep[player];

    public bool HasBatch(int player, int step) => step < _steps.Count && _steps[step][player] is not null;

    /// <summary>Spelar en människa fortfarande gården, så vitt vi vet?</summary>
    public bool IsHuman(int player) => _lastStep[player] == NeverLeaves;

    /// <summary>
    /// Lägger in en spelares lista för ett steg. Den första som kommer gäller; svaret är false om den
    /// redan fanns eller inte behövs. En lista där datorn tar över gör spelarens senare listor ogiltiga.
    /// </summary>
    public bool AddBatch(int player, int step, Command[] commands)
    {
        if (player < 0 || player >= PlayerCount || step < NextStep || step > LastStep || !Needed(player, step) || HasBatch(player, step)) return false;
        Slot(step)[player] = commands.Length == 0 ? NoCommands : commands;
        if (commands.Any(c => c.Type == CommandType.ComputerTakeover))
        {
            _lastStep[player] = step;
            for (int later = step + 1; later < _steps.Count; later++) _steps[later][player] = null;
        }
        return true;
    }

    /// <summary>Första steget, från och med nästa, där spelarens lista saknas. Bara för en människa.</summary>
    public int FirstMissing(int player)
    {
        int step = NextStep;
        while (HasBatch(player, step)) step++;
        return step;
    }

    /// <summary>Får nästa tick köras? Det andra ticket i ett steg får det alltid.</summary>
    public bool CanTick
    {
        get
        {
            if (State.TickCount % TicksPerStep != 0) return true;
            for (int p = 0; p < PlayerCount; p++)
                if (Needed(p, NextStep) && !HasBatch(p, NextStep)) return false;
            return true;
        }
    }

    /// <summary>Spelarna vars listor saknas för nästa steg: de vi väntar på.</summary>
    public List<int> Missing()
    {
        var missing = new List<int>();
        if (CanTick) return missing;
        for (int p = 0; p < PlayerCount; p++)
            if (Needed(p, NextStep) && !HasBatch(p, NextStep)) missing.Add(p);
        return missing;
    }

    /// <summary>
    /// Hur många steg framåt alla andras listor redan finns, högst most. I vanlig takt är det som mest 4;
    /// mer betyder att de andra är längre fram och att vi ska räkna ikapp.
    /// </summary>
    public int StepsBehind(int most)
    {
        bool others = false;
        for (int p = 0; p < PlayerCount; p++) others |= p != LocalPlayer && IsHuman(p);
        if (!others) return 0;
        for (int n = 0; n < most; n++)
            for (int p = 0; p < PlayerCount; p++)
                if (p != LocalPlayer && Needed(p, NextStep + n) && !HasBatch(p, NextStep + n)) return n;
        return most;
    }

    /// <summary>Kör ett tick om alla kommandon finns.</summary>
    public bool TryTick()
    {
        if (!CanTick) return false;
        int tick = State.TickCount, step = NextStep;
        bool first = tick % TicksPerStep == 0;
        _tickCommands.Clear();
        if (first)
            for (int p = 0; p < PlayerCount; p++)
                if (Needed(p, step)) _tickCommands.AddRange(_steps[step][p]!);

        Replay.Record(tick, _tickCommands);
        State.Tick(_tickCommands);
        Replay.AfterTick(State);

        if (first)
            for (int p = 0; p < PlayerCount; p++)
                if (_lastStep[p] == step) TakenOver?.Invoke(p);
        if (!first) SealBatch(step + Delay);
        if (State.TickCount % ChecksumInterval == 0) CompareOwnChecksum();
        Ticked?.Invoke();
        return true;
    }

    /// <summary>
    /// Gör spelarens lista för steget färdig. Finns den redan (den som startat om spelet får sina egna
    /// gamla listor av värden) väntar det nya till nästa steg.
    /// </summary>
    private void SealBatch(int step)
    {
        if (!Needed(LocalPlayer, step) || HasBatch(LocalPlayer, step)) return;
        var commands = NoCommands;
        if (_pending.Count > 0)
        {
            commands = _pending.Select(c => new Command(step * TicksPerStep, LocalPlayer, c.Type, c.A, c.B, c.C)).ToArray();
            _pending.Clear();
        }
        AddBatch(LocalPlayer, step, commands);
        BatchReady?.Invoke(new StepBatch(LocalPlayer, step, commands));
    }

    // ---- För den som återansluter ----

    /// <summary>Alla listor från och med ett steg, i lagom stora bitar.</summary>
    public IEnumerable<History> HistoryFrom(int step, int stepsPerPart = 500)
    {
        for (int from = Math.Max(0, step); from < _steps.Count; from += stepsPerPart)
            yield return new History(from, PlayerCount, _steps.GetRange(from, Math.Min(stepsPerPart, _steps.Count - from)));
    }

    public void AddHistory(History history)
    {
        if (history.Players != PlayerCount) throw new InvalidDataException("Historien är från en annan match");
        for (int i = 0; i < history.Steps.Count; i++)
            for (int p = 0; p < PlayerCount; p++)
                if (history.Steps[i][p] is { } commands) AddBatch(p, history.FirstStep + i, commands);
    }

    /// <summary>Våra egna listor från och med ett steg, för en värd som inte hann få dem.</summary>
    public IEnumerable<StepBatch> OwnBatchesFrom(int step)
    {
        for (int s = Math.Max(0, step); s < _steps.Count; s++)
            if (_steps[s][LocalPlayer] is { } commands) yield return new StepBatch(LocalPlayer, s, commands);
    }

    // ---- Kontrollsummor ----

    /// <summary>En annan spelares kontrollsumma. Har vi inte kommit dit än sparas den tills vidare.</summary>
    public void AddChecksum(Checksum c)
    {
        if (c.Player >= PlayerCount || c.Player == LocalPlayer || c.Tick <= 0 || c.Tick % ChecksumInterval != 0) return;
        if (c.Tick / ChecksumInterval <= _hashes.Count) Compare(c);
        else if (_earlyChecksums.Count < 10_000) _earlyChecksums.Add(c);
    }

    /// <summary>
    /// Glömmer summorna som väntar på att vi ska komma dit. En värd som dog kan ha kört ett steg med en lista som ingen
    /// annan fick, och dess summa gäller då en match som inte finns längre.
    /// </summary>
    public void ForgetEarlyChecksums() => _earlyChecksums.Clear();

    private void CompareOwnChecksum()
    {
        _hashes.Add(State.Hash());
        ChecksumReady?.Invoke(new Checksum(LocalPlayer, State.TickCount, _hashes[^1]));
        for (int i = _earlyChecksums.Count - 1; i >= 0; i--)
        {
            if (_earlyChecksums[i].Tick != State.TickCount) continue;
            Compare(_earlyChecksums[i]);
            _earlyChecksums.RemoveAt(i);
        }
    }

    private void Compare(Checksum c)
    {
        if (_hashes[c.Tick / ChecksumInterval - 1] == c.Hash) return;
        if (DesyncTick >= 0 && DesyncTick <= c.Tick) return;
        DesyncTick = c.Tick;
        DesyncPlayer = c.Player;
    }

    private Command[]?[] Slot(int step)
    {
        while (_steps.Count <= step) _steps.Add(new Command[]?[PlayerCount]);
        return _steps[step];
    }
}
