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
///
/// En plats är en människa vid bordet, och en gård är en spelare i simuleringen. Flera kan dela gård, och då har var och en
/// sin egen plats med egna listor. Allt här inne går efter platserna: vems lista som saknas, vem som är borta, vems summa som
/// skiljer sig. Först när ett steg körs blir platsernas kommandon gårdens (Collect), så simuleringen och reprisen vet inte att de
/// är flera. Utan delade gårdar är platsens nummer gårdens nummer.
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

    /// <summary>Så många platser finns det som mest, vid bordet i lobbyn och i matchen.</summary>
    public const int MaxSeats = 8;

    /// <summary>Så ofta jämförs kontrollsummor, i tick.</summary>
    public const int ChecksumInterval = 10;

    private const int Forever = int.MaxValue;
    private static readonly Command[] NoCommands = Array.Empty<Command>();

    /// <summary>Platsens gård. De första platserna har var sin, i ordning, och den som delar har sin plats efter dem.</summary>
    private readonly byte[] _farms;

    /// <summary>_steps[steg][plats]: listorna som har kommit. De sparas hela matchen, för den som återansluter.</summary>
    private readonly List<Command[]?[]> _steps = new();

    /// <summary>
    /// Bytena mellan människa och dator, per plats och i ordning. Listorna kan komma i vilken ordning som helst, så
    /// spannen räknas om från början när ett byte blir känt.
    /// </summary>
    private readonly List<(int Step, bool Returns)>[] _changes;

    /// <summary>Stegen där spelarens lista behövs: från och med From till och med To.</summary>
    private readonly List<(int From, int To)>[] _spans;

    /// <summary>Platserna som är tomma just nu.</summary>
    private readonly bool[] _away;
    private readonly int[] _newest;
    private readonly List<(CommandType Type, int A, int B, int C)> _pending = new();
    private readonly List<Command> _tickCommands = new();
    private readonly List<(int Seat, Command Order)> _mateOrders = new();
    private bool _someoneMoved;
    private readonly List<ulong> _hashes = new();
    private readonly List<Checksum> _earlyChecksums = new();
    private int _sealed = HeadStart - 1;

    public GameState State { get; }
    public GameData Data { get; }
    public Replay Replay { get; }

    /// <summary>Platsen här, och gården den styr.</summary>
    public byte LocalSeat { get; }
    public byte LocalPlayer => _farms[LocalSeat];

    /// <summary>Så många platser finns, datorspelarnas också.</summary>
    public int SeatCount => _farms.Length;

    /// <summary>Platsernas gårdar.</summary>
    public IReadOnlyList<byte> Farms => _farms;

    public int FarmOf(int seat) => _farms[seat];

    /// <summary>De andra som delar gård med platsen, också de som är borta.</summary>
    public List<int> MatesOf(int seat) => Enumerable.Range(0, SeatCount).Where(s => s != seat && _farms[s] == _farms[seat]).ToList();

    /// <summary>Steget som ska köras härnäst.</summary>
    public int NextStep => State.TickCount;

    /// <summary>Första tick där någons kontrollsumma skiljde sig från vår, eller -1.</summary>
    public int DesyncTick { get; private set; } = -1;

    /// <summary>Platsen vars summa skiljde sig där.</summary>
    public int DesyncPlayer { get; private set; } = -1;

    /// <summary>Vår egen lista för ett steg är färdig och ska skickas.</summary>
    public event Action<StepBatch>? BatchReady;

    /// <summary>Vår kontrollsumma är uträknad och ska skickas.</summary>
    public event Action<Checksum>? ChecksumReady;

    /// <summary>Efter varje tick.</summary>
    public event Action? Ticked;

    /// <summary>Platsen är tom. Är ingen annan kvar på gården sköter datorn den.</summary>
    public event Action<int>? TakenOver;

    /// <summary>Den som sitter på platsen är tillbaka på sin gård.</summary>
    public event Action<int>? Returned;

    /// <summary>Någon som delar gård med oss gav en order, och den har just utförts. Platsen, och ordern som gårdens.</summary>
    public event Action<int, Command>? MateOrdered;

    /// <summary>
    /// Matchen enligt uppsättningen i en tom repris, sedd från en av platserna. farms är platsernas gårdar, och behövs bara när
    /// några delar.
    /// </summary>
    public Lockstep(GameData data, Replay setup, byte localSeat, IReadOnlyList<byte>? farms = null)
    {
        if (setup.DataFingerprint != data.FingerprintFor(null, setup.Sight, setup.Places, setup.Map.IsBattlefield)) throw new ArgumentException("Matchen har annan speldata");
        if (setup.Rules != Replay.RulesVersion) throw new ArgumentException("Matchen har andra regler");
        int players = setup.Players.Count;
        _farms = farms?.ToArray() ?? Enumerable.Range(0, players).Select(p => (byte)p).ToArray();
        CheckSeats(setup);
        if (localSeat >= SeatCount) throw new ArgumentException("Spelaren finns inte i matchen");
        Data = data;
        LocalSeat = localSeat;
        State = GameState.NewMatch(setup.Setup(data));
        Replay = new Replay(setup.Seed, setup.Map, setup.Players, setup.DataFingerprint)
        {
            Interval = ChecksumInterval, Start = setup.Start, Victory = setup.Victory, Sight = setup.Sight, Places = setup.Places, Names = setup.Names, Colors = setup.Colors,
        };
        _changes = new List<(int, bool)>[SeatCount];
        _spans = new List<(int, int)>[SeatCount];
        _away = new bool[SeatCount];
        _newest = new int[SeatCount];
        for (int p = 0; p < SeatCount; p++)
        {
            _changes[p] = new List<(int, bool)>();
            _spans[p] = new List<(int, int)>();
            if (!StartedAsHuman(p)) continue;
            _spans[p].Add((0, Forever));
            for (int step = 0; step < HeadStart; step++) AddBatch(p, step, NoCommands);
        }
    }

    private void CheckSeats(Replay setup)
    {
        int players = setup.Players.Count;
        if (SeatCount < players || SeatCount > MaxSeats) throw new ArgumentException("Fel antal platser i matchen");
        for (int seat = 0; seat < SeatCount; seat++)
            if (seat < players ? _farms[seat] != seat : _farms[seat] >= players || setup.Players[_farms[seat]].IsComputer) throw new ArgumentException("Platserna hör inte till matchens gårdar");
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

    /// <summary>Sitter en människa på platsen, eller är en på väg tillbaka dit, så vitt vi vet?</summary>
    public bool IsHuman(int player) => _spans[player].Count > 0 && _spans[player][^1].To == Forever;

    /// <summary>Var det en människas plats när matchen började? Då går den att få tillbaka.</summary>
    public bool StartedAsHuman(int player) => !Replay.Players[_farms[player]].IsComputer;

    /// <summary>Steget där platsen senast blev tom, eller -1.</summary>
    public int LastTakeover(int player)
    {
        for (int i = _changes[player].Count - 1; i >= 0; i--)
            if (!_changes[player][i].Returns) return _changes[player][i].Step;
        return -1;
    }

    /// <summary>Styr spelaren här sin gård just nu?</summary>
    public bool InControl => IsHuman(LocalSeat) && NextStep >= _spans[LocalSeat][^1].From;

    /// <summary>Blev platsen tom i steget?</summary>
    public bool HasTakeover(int player, int step) => _changes[player].Exists(c => c.Step == step && !c.Returns);

    /// <summary>Lägger in en spelares lista för ett steg. Den första som kommer gäller; svaret är false om den redan fanns.</summary>
    public bool AddBatch(int player, int step, Command[] commands)
    {
        if (player < 0 || player >= SeatCount || step < NextStep || step > LastStep || HasBatch(player, step)) return false;
        while (_steps.Count <= step) _steps.Add(new Command[]?[SeatCount]);
        _steps[step][player] = commands.Length == 0 ? NoCommands : commands;
        _newest[player] = Math.Max(_newest[player], step);
        foreach (var c in commands)
        {
            if (c.Type == CommandType.ComputerTakeover) Change(player, step, returns: false);
            else if (c.Type == CommandType.HumanReturns && c.A >= 0 && c.A < SeatCount && StartedAsHuman(c.A)) Change(c.A, step, returns: true);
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
        for (int p = 0; p < SeatCount; p++)
            if (Needed(p, step) && !HasBatch(p, step)) return false;
        return true;
    }

    /// <summary>Spelarna vars listor saknas för nästa steg: de vi väntar på.</summary>
    public List<int> Missing()
    {
        var missing = new List<int>();
        for (int p = 0; p < SeatCount; p++)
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
        for (int p = 0; p < SeatCount; p++) others |= p != LocalSeat && IsHuman(p);
        if (!others) return 0;
        for (int n = 0; n < most; n++)
            for (int p = 0; p < SeatCount; p++)
                if (p != LocalSeat && Needed(p, NextStep + n) && !HasBatch(p, NextStep + n)) return n;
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
            if (!Needed(LocalSeat, s) || HasBatch(LocalSeat, s)) continue;
            var commands = NoCommands;
            if (_pending.Count > 0)
            {
                commands = _pending.Select(c => new Command(s, LocalSeat, c.Type, c.A, c.B, c.C)).ToArray();
                _pending.Clear();
            }
            AddBatch(LocalSeat, s, commands);
            BatchReady?.Invoke(new StepBatch(LocalSeat, s, commands));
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
            while (IsHuman(LocalSeat) && (!Needed(LocalSeat, step) || HasBatch(LocalSeat, step))) step++;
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
        _mateOrders.Clear();
        _someoneMoved = false;
        for (int p = 0; p < SeatCount; p++)
            if (Needed(p, step))
                foreach (var command in _steps[step][p]!) Collect(p, command);

        Replay.Record(step, _tickCommands);
        State.Tick(_tickCommands);
        Replay.AfterTick(State);

        for (int p = 0; p < SeatCount && _someoneMoved; p++)
        {
            if (!StartedAsHuman(p) || Sits(p, step) != _away[p]) continue;
            _away[p] = !_away[p];
            (_away[p] ? TakenOver : Returned)?.Invoke(p);
        }
        foreach (var (seat, order) in _mateOrders) MateOrdered?.Invoke(seat, order);
        if (State.TickCount % ChecksumInterval == 0) CompareOwnChecksum();
        Ticked?.Invoke();
        return true;
    }

    /// <summary>
    /// Platsens kommando blir gårdens. Simuleringen får veta att datorn tar över först när den sista går från gården, och att en
    /// människa är tillbaka bara när gården var tom. Går en och kommer en annan i samma steg har gården aldrig varit det.
    /// </summary>
    private void Collect(int seat, Command c)
    {
        byte farm = _farms[seat];
        switch (c.Type)
        {
            case CommandType.ComputerTakeover:
                _someoneMoved = true;
                if (!AnyoneOn(farm, c.Tick) && !IsCollected(c.Type, farm)) _tickCommands.Add(c with { Player = farm });
                break;
            case CommandType.HumanReturns:
                _someoneMoved = true;
                if (c.A < 0 || c.A >= SeatCount || !StartedAsHuman(c.A) || AnyoneOn(_farms[c.A], c.Tick - 1)) break;
                if (!_tickCommands.Exists(o => o.Type == c.Type && o.A == _farms[c.A])) _tickCommands.Add(c with { Player = farm, A = _farms[c.A] });
                break;
            default:
                _tickCommands.Add(c with { Player = farm });
                if (farm == LocalPlayer && seat != LocalSeat) _mateOrders.Add((seat, _tickCommands[^1]));
                break;
        }
    }

    private bool IsCollected(CommandType type, byte farm) => _tickCommands.Exists(o => o.Type == type && o.Player == farm);

    private bool AnyoneOn(int farm, int step)
    {
        for (int seat = 0; seat < SeatCount; seat++)
            if (_farms[seat] == farm && Sits(seat, step)) return true;
        return false;
    }

    /// <summary>Sitter det en människa på platsen när steget har körts? Alla byten till och med ett steg är kända när det körs.</summary>
    private bool Sits(int seat, int step)
    {
        bool sits = StartedAsHuman(seat);
        foreach (var (when, returns) in _changes[seat])
            if (when <= step) sits = returns;
        return sits;
    }

    // ---- För den som återansluter ----

    /// <summary>Alla listor från och med ett steg, i lagom stora bitar.</summary>
    public IEnumerable<History> HistoryFrom(int step, int stepsPerPart = 500)
    {
        for (int from = Math.Max(0, step); from < _steps.Count; from += stepsPerPart)
            yield return new History(from, SeatCount, _steps.GetRange(from, Math.Min(stepsPerPart, _steps.Count - from)));
    }

    public void AddHistory(History history)
    {
        if (history.Players != SeatCount) throw new InvalidDataException("Historien är från en annan match");
        for (int i = 0; i < history.Steps.Count; i++)
            for (int p = 0; p < SeatCount; p++)
                if (history.Steps[i][p] is { } commands) AddBatch(p, history.FirstStep + i, commands);
    }

    /// <summary>Våra egna listor från och med ett steg, för en värd som inte hann få dem.</summary>
    public IEnumerable<StepBatch> OwnBatchesFrom(int step)
    {
        for (int s = Math.Max(0, step); s < _steps.Count; s++)
            if (_steps[s][LocalSeat] is { } commands && Needed(LocalSeat, s)) yield return new StepBatch(LocalSeat, s, commands);
    }

    // ---- Kontrollsummor ----

    /// <summary>En annan plats kontrollsumma. Har vi inte kommit dit än sparas den tills vidare.</summary>
    public void AddChecksum(Checksum c)
    {
        if (c.Player >= SeatCount || c.Player == LocalSeat || c.Tick <= 0 || c.Tick % ChecksumInterval != 0) return;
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
        ChecksumReady?.Invoke(new Checksum(LocalSeat, State.TickCount, _hashes[^1]));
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
