using Hallonkriget.Sim;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Replay;

namespace Hallonkriget.Net;

/// <summary>
/// En spelares simulering i en match i låsteg. Den här klassen vet inget om nätet: den får in allas
/// kommandon steg för steg, säger när nästa tick får köras och vem som saknas, och jämför kontrollsummor.
///
/// Ett steg är ett tick. Var och en gör sina listor färdiga en stund i förväg (SealThrough), så att de hinner
/// fram till de andra innan steget ska köras. Hur lång stunden är bestämmer sessionen, och den får vara olika hos olika
/// spelare: det enda som måste vara lika är listorna. En lista skickas även när den är tom. Ett steg är komplett när
/// alla människors listor finns. Datorspelarna räknas ut av simuleringen och skickar ingenting.
///
/// En människa kan bytas mot datorn mitt i matchen och komma tillbaka. Båda sakerna är kommandon i listorna, så alla
/// vet från vilket steg spelarens listor inte behövs, och från vilket de behövs igen.
/// </summary>
public sealed class Lockstep
{
    /// <summary>De första stegen är tomma för alla: ingen kan ha hunnit få dem.</summary>
    public const int HeadStart = 5;

    /// <summary>Så många steg efter HumanReturns behövs spelarens listor igen. De ska hinna fram innan dess.</summary>
    public const int ReturnLead = 20;

    /// <summary>Ingen får skicka listor för steg längre fram än så.</summary>
    public const int MaxStepsAhead = 64;

    /// <summary>
    /// Det sista steget en match kan nå: två dygn i ett sträck. Listor för senare steg tas inte emot, så att ett stegnummer
    /// som inte kan stämma aldrig får listan över steg att växa dit.
    /// </summary>
    public const int LastStep = 48 * 3600 * GameState.TicksPerSecond;

    /// <summary>Så ofta jämförs kontrollsummor, i tick.</summary>
    public const int ChecksumInterval = 10;

    private const int Forever = int.MaxValue;
    private static readonly Command[] NoCommands = Array.Empty<Command>();

    /// <summary>_steps[steg][spelare]: listorna som har kommit. De sparas hela matchen, för den som återansluter.</summary>
    private readonly List<Command[]?[]> _steps = new();

    /// <summary>
    /// Bytena mellan människa och dator, per spelare och i ordning. Listorna kan komma i vilken ordning som helst, så
    /// spannen räknas om från början när ett byte blir känt.
    /// </summary>
    private readonly List<(int Step, bool Returns)>[] _changes;

    /// <summary>Stegen där spelarens lista behövs: från och med From till och med To.</summary>
    private readonly List<(int From, int To)>[] _spans;

    private readonly bool[] _isComputer;
    private readonly int[] _newest;
    private readonly List<(CommandType Type, int A, int B, int C)> _pending = new();
    private readonly List<Command> _tickCommands = new();
    private readonly List<ulong> _hashes = new();
    private readonly List<Checksum> _earlyChecksums = new();
    private int _sealed = HeadStart - 1;

    public GameState State { get; }
    public GameData Data { get; }
    public Replay Replay { get; }
    public byte LocalPlayer { get; }
    public int PlayerCount => _spans.Length;

    /// <summary>Steget som ska köras härnäst.</summary>
    public int NextStep => State.TickCount;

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

    /// <summary>Spelaren har fått tillbaka sin gård av datorn.</summary>
    public event Action<int>? Returned;

    /// <summary>Matchen enligt uppsättningen i en tom repris, sedd av en av spelarna.</summary>
    public Lockstep(GameData data, Replay setup, byte localPlayer)
    {
        if (setup.DataFingerprint != data.FingerprintFor(null, setup.Sight, setup.Places)) throw new ArgumentException("Matchen har annan speldata");
        if (setup.Rules != Replay.RulesVersion) throw new ArgumentException("Matchen har andra regler");
        if (localPlayer >= setup.Players.Count) throw new ArgumentException("Spelaren finns inte i matchen");
        Data = data;
        LocalPlayer = localPlayer;
        State = GameState.NewMatch(setup.Setup(data));
        Replay = new Replay(setup.Seed, setup.Map, setup.Players, setup.DataFingerprint)
        {
            Interval = ChecksumInterval, Start = setup.Start, Victory = setup.Victory, Sight = setup.Sight, Places = setup.Places, Names = setup.Names, Colors = setup.Colors,
        };
        int players = setup.Players.Count;
        _changes = new List<(int, bool)>[players];
        _spans = new List<(int, int)>[players];
        _isComputer = new bool[players];
        _newest = new int[players];
        for (int p = 0; p < players; p++)
        {
            _changes[p] = new List<(int, bool)>();
            _spans[p] = new List<(int, int)>();
            if (!(_isComputer[p] = setup.Players[p].IsComputer)) _spans[p].Add((0, Forever));
            for (int step = 0; step < HeadStart && !_isComputer[p]; step++) AddBatch(p, step, NoCommands);
        }
    }

    // ---- Listorna ----

    /// <summary>Ett kommando från spelaren här.</summary>
    public void Submit(CommandType type, int a, int b, int c) => _pending.Add((type, a, b, c));

    /// <summary>Glömmer det som inte har kommit med i någon lista.</summary>
    public void ForgetPending() => _pending.Clear();

    /// <summary>Behövs spelarens lista för att köra steget?</summary>
    public bool Needed(int player, int step)
    {
        foreach (var (from, to) in _spans[player])
            if (step >= from && step <= to) return true;
        return false;
    }

    public bool HasBatch(int player, int step) => step < _steps.Count && _steps[step][player] is not null;

    /// <summary>Sköter en människa gården, eller ska hen göra det snart, så vitt vi vet?</summary>
    public bool IsHuman(int player) => _spans[player].Count > 0 && _spans[player][^1].To == Forever;

    /// <summary>Var spelaren människa när matchen började? Då kan hen få tillbaka gården.</summary>
    public bool StartedAsHuman(int player) => !Replay.Players[player].IsComputer;

    /// <summary>Steget där datorn senast tog över, eller -1.</summary>
    public int LastTakeover(int player)
    {
        for (int i = _changes[player].Count - 1; i >= 0; i--)
            if (!_changes[player][i].Returns) return _changes[player][i].Step;
        return -1;
    }

    /// <summary>Styr spelaren här sin gård just nu?</summary>
    public bool InControl => IsHuman(LocalPlayer) && NextStep >= _spans[LocalPlayer][^1].From;

    /// <summary>Tog datorn över spelarens gård i steget?</summary>
    public bool HasTakeover(int player, int step) => _changes[player].Exists(c => c.Step == step && !c.Returns);

    /// <summary>Lägger in en spelares lista för ett steg. Den första som kommer gäller; svaret är false om den redan fanns.</summary>
    public bool AddBatch(int player, int step, Command[] commands)
    {
        if (player < 0 || player >= PlayerCount || step < NextStep || step > LastStep || HasBatch(player, step)) return false;
        while (_steps.Count <= step) _steps.Add(new Command[]?[PlayerCount]);
        _steps[step][player] = commands.Length == 0 ? NoCommands : commands;
        _newest[player] = Math.Max(_newest[player], step);
        foreach (var c in commands)
        {
            if (c.Type == CommandType.ComputerTakeover) Change(player, step, returns: false);
            else if (c.Type == CommandType.HumanReturns && c.A >= 0 && c.A < PlayerCount && StartedAsHuman(c.A)) Change(c.A, step, returns: true);
        }
        return true;
    }

    private void Change(int player, int step, bool returns)
    {
        var changes = _changes[player];
        int at = changes.Count;
        while (at > 0 && changes[at - 1].Step > step) at--;
        changes.Insert(at, (step, returns));
        var spans = _spans[player];
        spans.Clear();
        spans.Add((0, Forever));
        foreach (var (when, back) in changes)
        {
            bool human = spans[^1].To == Forever;
            if (human && !back) spans[^1] = (spans[^1].From, when);
            else if (!human && back) spans.Add((when + ReturnLead, Forever));
        }
    }

    /// <summary>Första steget, från och med nästa, där spelarens lista behövs och saknas. Bara för en människa.</summary>
    public int FirstMissing(int player)
    {
        int step = NextStep;
        if (!IsHuman(player)) return step;
        while (!Needed(player, step) || HasBatch(player, step)) step++;
        return step;
    }

    /// <summary>Får nästa tick köras?</summary>
    public bool CanTick => IsComplete(NextStep);

    /// <summary>Finns alla listor som behövs för steget?</summary>
    public bool IsComplete(int step)
    {
        for (int p = 0; p < PlayerCount; p++)
            if (Needed(p, step) && !HasBatch(p, step)) return false;
        return true;
    }

    /// <summary>Spelarna vars listor saknas för nästa steg: de vi väntar på.</summary>
    public List<int> Missing()
    {
        var missing = new List<int>();
        for (int p = 0; p < PlayerCount; p++)
            if (Needed(p, NextStep) && !HasBatch(p, NextStep)) missing.Add(p);
        return missing;
    }

    /// <summary>
    /// Hur många steg framåt alla andras listor redan finns, högst most. I vanlig takt är det ungefär så många som
    /// försprånget; många fler betyder att de andra är längre fram och att vi ska räkna ikapp.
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

    // ---- Våra egna listor ----

    /// <summary>
    /// Gör våra listor färdiga till och med steget. Det som väntar kommer med i den första. En lista som redan finns får
    /// stå: den som har startat om spelet får sina egna gamla listor av värden.
    /// </summary>
    public void SealThrough(int step)
    {
        for (int s = Math.Max(_sealed + 1, NextStep); s <= step; s++)
        {
            _sealed = s;
            if (!Needed(LocalPlayer, s) || HasBatch(LocalPlayer, s)) continue;
            var commands = NoCommands;
            if (_pending.Count > 0)
            {
                commands = _pending.Select(c => new Command(s, LocalPlayer, c.Type, c.A, c.B, c.C)).ToArray();
                _pending.Clear();
            }
            AddBatch(LocalPlayer, s, commands);
            BatchReady?.Invoke(new StepBatch(LocalPlayer, s, commands));
        }
    }

    /// <summary>Våra listor före steget finns redan hos värden och kommer därifrån. Vi gör inga nya för dem.</summary>
    public void SealFrom(int step) => _sealed = Math.Max(_sealed, step - 1);

    /// <summary>Tick där ett kommando som ges nu körs.</summary>
    public int NextCommandTick
    {
        get
        {
            int step = Math.Max(_sealed + 1, NextStep);
            while (IsHuman(LocalPlayer) && (!Needed(LocalPlayer, step) || HasBatch(LocalPlayer, step))) step++;
            return step;
        }
    }

    /// <summary>
    /// Spelarens senaste listor, högst most, för paketen som skickas utan kvittens. Null för den som inte har några på gång.
    /// </summary>
    public RecentLists? Recent(int player, int most)
    {
        int last = _newest[player], first = Math.Max(0, last - most + 1);
        if (!IsHuman(player) || last < NextStep - most) return null;
        return new RecentLists((byte)player, first, Enumerable.Range(first, last - first + 1).Select(s => _steps[s][player]).ToArray());
    }

    // ---- Tick ----

    /// <summary>Kör ett tick om alla kommandon finns.</summary>
    public bool TryTick()
    {
        if (!CanTick) return false;
        int step = NextStep;
        _tickCommands.Clear();
        for (int p = 0; p < PlayerCount; p++)
            if (Needed(p, step)) _tickCommands.AddRange(_steps[step][p]!);

        Replay.Record(step, _tickCommands);
        State.Tick(_tickCommands);
        Replay.AfterTick(State);

        for (int p = 0; p < PlayerCount; p++)
        {
            if (State.Players[p].IsComputer == _isComputer[p]) continue;
            _isComputer[p] = !_isComputer[p];
            (_isComputer[p] ? TakenOver : Returned)?.Invoke(p);
        }
        if (State.TickCount % ChecksumInterval == 0) CompareOwnChecksum();
        Ticked?.Invoke();
        return true;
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
            if (_steps[s][LocalPlayer] is { } commands && Needed(LocalPlayer, s)) yield return new StepBatch(LocalPlayer, s, commands);
    }

    // ---- Kontrollsummor ----

    /// <summary>En annan spelares kontrollsumma. Har vi inte kommit dit än sparas den tills vidare.</summary>
    public void AddChecksum(Checksum c)
    {
        if (c.Player >= PlayerCount || c.Player == LocalPlayer || c.Tick <= 0 || c.Tick % ChecksumInterval != 0) return;
        if (c.Tick / ChecksumInterval <= _hashes.Count) Compare(c);
        else if (_earlyChecksums.Count < 10_000) _earlyChecksums.Add(c);
    }

    /// <summary>Stämmer summan med vår? Null när vi inte har räknat dit.</summary>
    public bool? Agrees(Checksum c) =>
        c.Tick <= 0 || c.Tick % ChecksumInterval != 0 || c.Tick / ChecksumInterval > _hashes.Count ? null : _hashes[c.Tick / ChecksumInterval - 1] == c.Hash;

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
        // Datorn tog över gården medan summan var på väg. Då har spelaren kört egna listor som inte gäller, och börjar om.
        if (!Needed(c.Player, c.Tick)) return;
        if (DesyncTick >= 0 && DesyncTick <= c.Tick) return;
        DesyncTick = c.Tick;
        DesyncPlayer = c.Player;
    }
}
