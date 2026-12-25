using System;
using System.Collections.Generic;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Determinism;
using Hallonkriget.Sim.Map;

namespace Hallonkriget.Sim.Buildings;

public enum BuildingStage : byte
{
    /// <summary>Byggplats: väntar på material och hantlangarnas arbete.</summary>
    Construction,
    Done,

    /// <summary>
    /// Gärdsgård, staket eller vedtrave som har slagits sönder, eller ett rivet hus (Demolished).
    /// Rutan går att gå på igen.
    /// </summary>
    Ruined,

    /// <summary>Rivs: ingen arbetar där, och bärarna hämtar det som ligger kvar tills huset är borta.</summary>
    Demolishing,
}

/// <summary>Hur bråttom det är med ett recept i ett hus som turas om (GameState.NeedFor).</summary>
public enum RecipeNeed : byte
{
    /// <summary>Det finns redan nog på gården, och ingen väntar på varan.</summary>
    Enough,

    /// <summary>Varan behövs, men gården saknar något som ska i den.</summary>
    NoMaterial,

    /// <summary>Varan behövs, och allt som ska i den finns i huset eller någon annanstans på gården.</summary>
    Needed,
}

/// <summary>Så många beställningar av en enhet som väntar i logen.</summary>
public readonly record struct UnitOrder(int Unit, int Count);

/// <summary>Husets plats i kön hos bärarna.</summary>
public enum Priority : byte
{
    Low,
    Normal,
    High,
}

/// <summary>
/// En byggnad på kartan: byggplats eller färdig, med inlager, utlager och recept som pågår.
/// Förråd (stugan, boden) har i stället ett gemensamt lager för alla varor.
///
/// Byggnaden vet inget om bärare. Leveranssystemet frågar vad den behöver (InputSpace,
/// MaterialNeeded) och vad den har (OutputCount), och flyttar varorna med Put och Take.
/// </summary>
public sealed class Building
{
    /// <summary>Designdokumentet: inlager och utlager rymmer högst 5 av varje vara.</summary>
    public const int StockLimit = 5;

    public int Id { get; }
    public BuildingDef Def { get; }
    public byte Owner { get; }

    /// <summary>Övre vänstra rutan.</summary>
    public TilePoint Origin { get; }

    /// <summary>Dörren: rutan mitt under byggnaden. Dit går bärare och arbetare.</summary>
    public TilePoint Entrance { get; }

    public BuildingStage Stage { get; private set; }

    /// <summary>Byggarbete i tick, utfört av hantlangare.</summary>
    public int WorkDone { get; private set; }

    /// <summary>Ticket då det sista virket kom fram till bygget, eller -1. Hantlangarna tar hellre den som har väntat.</summary>
    public int TimberSince { get; internal set; } = -1;

    /// <summary>
    /// Markarbete i tick som är kvar innan bygget kan börja: hantlangarna jämnar marken under huset i GroundStages
    /// omgångar (GameState.Ground.cs). Noll när marken är jämn nog.
    /// </summary>
    public int GroundWork { get; private set; }

    /// <summary>Hur mycket markarbete bygget hade från början, i tick. Noll när marken var jämn nog. För vyn, som visar hur långt jämningen har kommit.</summary>
    public int GroundWorkTotal => GroundStageTicks * GameState.GroundStages;

    /// <summary>Höjden som marken under huset jämnas till, i steg.</summary>
    public int GroundLevel { get; private set; }

    /// <summary>Så många tick markarbete går det på en omgång.</summary>
    internal int GroundStageTicks { get; private set; }

    /// <summary>
    /// Hur långt varje hörn under och omkring huset ska flyttas, rad för rad med GameState.GroundReach hörn utanför
    /// fotavtrycket åt varje håll. Null när inget markarbete pågår.
    /// </summary>
    internal int[]? GroundPlan { get; private set; }

    /// <summary>Marken är ojämn: så här ska den flyttas, och så här mycket arbete krävs, i stages lika långa omgångar.</summary>
    internal void BeginGroundWork(int level, int[] plan, int stageTicks, int stages)
    {
        GroundLevel = level;
        GroundPlan = plan;
        GroundStageTicks = stageTicks;
        GroundWork = stageTicks * stages;
    }

    /// <summary>Ett tick markarbete. Svarar hur många omgångar som var kvar när en just blev klar, annars noll.</summary>
    internal int AddGroundWork()
    {
        if (Stage != BuildingStage.Construction || GroundWork <= 0) return 0;
        GroundWork--;
        return GroundWork % GroundStageTicks == 0 ? GroundWork / GroundStageTicks + 1 : 0;
    }

    /// <summary>
    /// Arbete som redan är gjort med spaden och räknas av från husets: så många tick går bygget dubbelt så fort.
    /// Jämningen är byggets första del och inget tillägg, så ett hus i en backe tar lika mycket arbete som ett på
    /// plan mark. Högst halva huset kan vara gjort med spaden.
    /// </summary>
    public int GroundCredit { get; private set; }

    /// <summary>Hantlangarna har jämnat färdigt: arbetet räknas av från husets.</summary>
    internal void GroundLevelled()
    {
        GroundCredit = IntMath.Min(GroundWorkTotal, Def.BuildTicks / 2);
        GroundDone();
    }

    /// <summary>Marken är jämnad, eller huset är borta: planen behövs inte mer.</summary>
    internal void GroundDone()
    {
        GroundWork = 0;
        GroundPlan = null;
    }

    /// <summary>Om byggnadens arbetare är på plats. Sätts av personerna (sim/People).</summary>
    public bool HasWorker { get; set; }

    /// <summary>Personen som har den här arbetsplatsen, även när hen är ute och äter. -1 när ingen.</summary>
    public int WorkerId { get; set; } = -1;

    /// <summary>Receptet spelaren valt, eller -1: turas om mellan de recept som går att göra.</summary>
    public int SelectedRecipe { get; private set; }

    /// <summary>Har någon valt receptet? Annars är det husets eget, det som det står på från början.</summary>
    public bool IsRecipeChosen { get; private set; }

    /// <summary>Lanthandeln väljer själv sitt byte (SelectedRecipe): det gården har minst av, betalat med det den har mest av.</summary>
    public bool TradesInTurn { get; private set; }

    /// <summary>I kommandot SelectRecipe: Lanthandeln ska turas om.</summary>
    public const int InTurn = -2;

    /// <summary>
    /// Recepten som ägaren har nytta av, ett svar per recept. Räknas ut av GameState (UsefulRecipes) ur lägret,
    /// uppdraget och husen på gården, så det står inte i kontrollsumman. Null: alla.
    /// </summary>
    internal bool[]? Useful { get; set; }

    /// <summary>Gör huset receptet: det valda, eller när det turas om de som ägaren har nytta av?</summary>
    public bool TakesTurn(int recipe) =>
        SelectedRecipe >= 0 ? recipe == SelectedRecipe : !Def.IsTrade && (Useful is null || Useful[recipe]);

    /// <summary>Receptet som pågår, eller -1.</summary>
    public int CurrentRecipe { get; private set; } = -1;

    public int CycleTicksLeft { get; private set; }

    /// <summary>Spelaren som har tagit byggnaden, eller 255. En tagen byggnad står tom tills fienden har gått.</summary>
    public byte TakenBy { get; internal set; } = Map.GameMap.NoOwner;

    /// <summary>Hur länge fienden har stått vid dörren utan motstånd, eller (för en tagen byggnad) hur länge den varit fri.</summary>
    public int CaptureTicks { get; internal set; }

    /// <summary>Spelaren som står vid dörren och håller på att ta byggnaden, eller 255.</summary>
    public byte CaptureBy { get; internal set; } = Map.GameMap.NoOwner;

    /// <summary>
    /// Så länge har en annans gäss eller höns stått vid dörren utan att någon försvarar. De tar inte huset, men när tiden
    /// det tar att ta ett är ute går arbetaren hem (GameState.Captures). SiegeBy är spelaren de hör till, eller 255.
    /// </summary>
    public int SiegeTicks { get; internal set; }
    public byte SiegeBy { get; internal set; } = Map.GameMap.NoOwner;

    /// <summary>
    /// Bärarna går till hus med hög prioritet först, med varor och med byggmaterial. Det spelaren har valt
    /// gäller. Annars är en byggplats vanlig, så att de byggs i den ordning de ställdes ut, och det färdiga
    /// huset det som står i datan (hög för logen och kafferepet).
    /// </summary>
    public Priority Priority =>
        _priority ?? (Def.HighPriority && Stage != BuildingStage.Construction ? Priority.High : Priority.Normal);

    private Priority? _priority;

    /// <summary>Spelaren har valt prioriteten. Annars är den husets egen, och en hög sådan går efter byggplatserna.</summary>
    public bool IsPriorityChosen => _priority is not null;

    /// <summary>
    /// Turen hos bärarna, den högsta först: 4 det spelaren har satt högt, 3 byggplatser, 2 hus som är höga från
    /// början, 1 andra hus och 0 det som är satt lågt. Bygget går före logens och kafferepets förråd om
    /// spelaren inte säger något annat; annars räcker bärarna inte till att gården växer. Betalningen för
    /// nästa i Lillstugans kö går ändå före byggplatserna, se FeeSpace. Köket som ingen har valt något för får sitt
    /// sist: annars gräddade det pannkakor av mjölet som bagarna väntade på, medan spelaren trodde att det kokade sylt.
    /// </summary>
    internal int Turn => _priority switch
    {
        Priority.High => HighestTurn,
        Priority.Low => 0,
        _ when Stage == BuildingStage.Construction => 3,
        null when Def.HighPriority => 2,
        null when Def.LastUntilChosen && !IsRecipeChosen => 0,
        _ => 1,
    };

    internal const int HighestTurn = 4;

    /// <summary>Ägaren har rivit huset. Det ligger kvar i listan som en ruin, men inget av det syns.</summary>
    public bool Demolished { get; private set; }

    /// <summary>Skada på gärdsgården, staketet, vedtraven eller hunden i kojan. Noll är helt.</summary>
    public int Damage { get; internal set; }

    /// <summary>Tick kvar till vedtraven eller hunden slår nästa gång.</summary>
    public int StrikeTimer { get; internal set; }

    /// <summary>Hunden har gett upp och kommer tillbaka det här ticket. Noll när den är hemma.</summary>
    public int AwayUntil { get; internal set; }

    public bool IsTaken => TakenBy != Map.GameMap.NoOwner;

    /// <summary>Varor på väg hit med bärare, per vara. Räknas av när de kommer fram.</summary>
    internal readonly int[] Incoming;

    /// <summary>Varor som en bärare är på väg att hämta härifrån, per vara.</summary>
    internal readonly int[] Outgoing;

    /// <summary>Lillstugans kö: yrken som ska utbildas, det första pågår eller väntar på betalning.</summary>
    public IReadOnlyList<ProfessionDef> TrainingQueue => _queue;

    /// <summary>Yrket som utbildas just nu, eller -1.</summary>
    public int Training { get; private set; } = -1;

    /// <summary>Hur många gånger receptet som pågår (eller nyss blev klart) görs på en gång. Mer än en bara på mjölkpallen.</summary>
    internal int Times { get; private set; } = 1;

    /// <summary>Hur mycket byggnaden har tagit från kartan. Skogshuggaren planterar efter det.</summary>
    internal int Gathered;

    /// <summary>Varor byggnaden tar emot utöver recepten. Logen: bara det ägarens läger har användning för.</summary>
    public IReadOnlyList<int> Accepts { get; }

    private readonly List<ProfessionDef> _queue = new();
    private readonly List<UnitOrder> _orders = new();
    private readonly bool[] _blocked;    // per vara: spelaren har spärrat den
    private readonly bool[] _lockChosen; // per vara: spelaren har själv valt om den är spärrad
    private readonly bool[] _held;       // per vara: ett förråd lämnar inte ut den
    private readonly int[] _delivered;   // material per rad i Def.Cost
    private readonly int[] _input;       // per vara
    private readonly int[] _output;      // per vara; för förråd är det hela lagret
    private int _nextAutoRecipe;

    internal Building(int id, BuildingDef def, byte owner, Faction faction, TilePoint origin, int goodCount)
    {
        Accepts = def.AcceptsFor(faction);
        Id = id;
        Def = def;
        Owner = owner;
        Origin = origin;
        Entrance = EntranceFor(def, origin);
        _delivered = new int[def.Cost.Length];
        _input = new int[goodCount];
        _output = new int[goodCount];
        Incoming = new int[goodCount];
        Outgoing = new int[goodCount];
        _blocked = new bool[goodCount];
        foreach (int g in def.Blocked) _blocked[g] = true;
        _held = new bool[goodCount];
        _lockChosen = new bool[goodCount];
        SelectedRecipe = def.DefaultRecipe;
    }

    /// <summary>Dörren. En gärdsgård har ingen: materialet lämnas på rutan.</summary>
    public static TilePoint EntranceFor(BuildingDef def, TilePoint origin) =>
        def.IsWall ? origin : new(origin.X + def.Width / 2, origin.Y + def.Height);

    public bool Covers(TilePoint p) =>
        p.X >= Origin.X && p.Y >= Origin.Y && p.X < Origin.X + Def.Width && p.Y < Origin.Y + Def.Height;

    /// <summary>Odlingsrutorna till höger om byggnaden, för åkern.</summary>
    public static IEnumerable<TilePoint> FieldTiles(BuildingDef def, TilePoint origin)
    {
        for (int y = origin.Y; y < origin.Y + def.FieldHeight; y++)
        for (int x = origin.X + def.Width; x < origin.X + def.Width + def.FieldWidth; x++)
            yield return new TilePoint(x, y);
    }

    // ---- Byggande ----

    /// <summary>Hur många av varan som ännu ska levereras till byggplatsen.</summary>
    public int MaterialNeeded(int good)
    {
        if (Stage != BuildingStage.Construction) return 0;
        for (int i = 0; i < Def.Cost.Length; i++)
            if (Def.Cost[i].Good == good) return Def.Cost[i].Count - _delivered[i];
        return 0;
    }

    public bool DeliverMaterial(int good)
    {
        if (MaterialNeeded(good) <= 0) return false;
        for (int i = 0; i < Def.Cost.Length; i++)
            if (Def.Cost[i].Good == good) _delivered[i]++;
        return true;
    }

    /// <summary>
    /// Hur långt bygget kan komma med det material som finns. Hantlangarna bygger medan materialet
    /// kommer, så halva materialet räcker till halva bygget.
    /// </summary>
    public int WorkAllowed
    {
        get
        {
            int total = 0, delivered = 0;
            for (int i = 0; i < Def.Cost.Length; i++)
            {
                total += Def.Cost[i].Count;
                delivered += _delivered[i];
            }
            return total == 0 ? Def.BuildTicks : (int)((long)Def.BuildTicks * delivered / total);
        }
    }

    /// <summary>Ett tick byggarbete. Returnerar true när huset blev färdigt.</summary>
    public bool AddWork()
    {
        if (Stage != BuildingStage.Construction || WorkDone >= WorkAllowed) return false;
        WorkDone++;
        // Det som redan är gjort med spaden: två tick i taget tills det är avräknat.
        if (GroundCredit > 0 && WorkDone < WorkAllowed)
        {
            WorkDone++;
            GroundCredit--;
        }
        if (WorkDone < Def.BuildTicks) return false;
        Stage = BuildingStage.Done;
        return true;
    }

    /// <summary>Slagen sönder: står kvar som en ruin.</summary>
    internal void Ruin() => Stage = BuildingStage.Ruined;

    /// <summary>
    /// Ägaren river. Det som pågår avbryts, kön i Lillstugan är borta, och allt i lagren läggs fram så att
    /// bärarna kan hämta det.
    /// </summary>
    internal void BeginDemolition(int ticks)
    {
        Stage = BuildingStage.Demolishing;
        CycleTicksLeft = ticks;
        CurrentRecipe = -1;
        Training = -1;
        _queue.Clear();
        CaptureTicks = SiegeTicks = 0;
        CaptureBy = SiegeBy = Map.GameMap.NoOwner;
        _orders.Clear();
        for (int g = 0; g < _input.Length; g++)
        {
            _output[g] += _input[g];
            _input[g] = 0;
        }
    }

    /// <summary>Ett tick rivning av ticks. WorkDone räknas ner som ett bygge baklänges. Svarar true när inget är kvar.</summary>
    internal bool AddDemolition(int ticks)
    {
        CycleTicksLeft--;
        WorkDone = (int)((long)Def.BuildTicks * IntMath.Max(0, CycleTicksLeft) / ticks);
        return CycleTicksLeft <= 0;
    }

    /// <summary>Riven: borta från kartan, och det som var kvar i lagren också.</summary>
    internal void Vanish()
    {
        Stage = BuildingStage.Ruined;
        Demolished = true;
        GroundDone();
        WorkDone = 0;
        CycleTicksLeft = 0;
        WorkerId = -1;
        HasWorker = false;
        _orders.Clear();
        Array.Clear(_input);
        Array.Clear(_output);
    }

    /// <summary>Tagen av fienden: allt i lagren hamnar på marken och är borta, och det som pågår avbryts.</summary>
    internal void Plunder(byte by)
    {
        TakenBy = by;
        CaptureBy = SiegeBy = Map.GameMap.NoOwner;
        CaptureTicks = SiegeTicks = 0;
        _orders.Clear();
        Array.Clear(_input);
        Array.Clear(_output);
        CurrentRecipe = -1;
        HasWorker = false;
        WorkerId = -1;
    }

    internal void CompleteAtOnce(GoodAmount[] stock)
    {
        Stage = BuildingStage.Done;
        WorkDone = Def.BuildTicks;
        foreach (var a in stock) _output[a.Good] += a.Count;
    }

    // ---- Lager ----

    public int StoredTotal
    {
        get
        {
            int sum = 0;
            foreach (int c in _output) sum += c;
            return sum;
        }
    }

    /// <summary>Hur många till av varan byggnaden kan ta emot just nu.</summary>
    public int InputSpace(int good)
    {
        if (Stage != BuildingStage.Done || IsTaken) return 0;
        if (Def.IsStorage) return Def.Storage - StoredTotal;
        if (!Uses(good)) return 0;
        if (Def.Table > 0) return IntMath.Min(Def.Table - InputTotal, Def.PerFood - _input[good]);
        if (Def.School is { } school) return SchoolSpace(school, good);
        return Def.StockLimit - _input[good];
    }

    /// <summary>Hur många till som kan begäras, med det som redan är på väg. Bordet delas av all mat, och varje sort har sin gräns.</summary>
    internal int RequestSpace(int good)
    {
        if (Def.Table == 0) return InputSpace(good) - Incoming[good];
        int incoming = 0;
        foreach (int c in Incoming) incoming += c;
        return IntMath.Min(Def.Table - InputTotal - incoming, InputSpace(good) - Incoming[good]);
    }

    public int InputTotal
    {
        get
        {
            int sum = 0;
            foreach (int c in _input) sum += c;
            return sum;
        }
    }

    /// <summary>Tar en vara ur inlagret, som när någon äter på kafferepet.</summary>
    public bool TakeInput(int good)
    {
        if (_input[good] <= 0) return false;
        _input[good]--;
        return true;
    }

    public bool IsBlocked(int good) => _blocked[good];

    /// <summary>Förrådet lämnar inte ut varan: den blir kvar där.</summary>
    public bool IsHeld(int good) => _held[good];

    internal void SetHeld(int good, bool held)
    {
        if (Def.IsStorage && good >= 0 && good < _held.Length) _held[good] = held;
    }

    internal void SetPriority(int priority)
    {
        if (priority is >= (int)Priority.Low and <= (int)Priority.High) _priority = (Priority)priority;
    }

    /// <summary>Hur många av varan som får hämtas härifrån. Den som river får ut allt.</summary>
    internal int CanGive(int good) =>
        Stage == BuildingStage.Demolishing || (Stage == BuildingStage.Done && !_held[good]) ? _output[good] : 0;

    /// <summary>Spärrar en vara så att byggnaden inte begär den, eller häver spärren. Ett förråd tar då inte emot den.</summary>
    public void SetBlocked(int good, bool blocked)
    {
        if (good >= 0 && good < _blocked.Length) _blocked[good] = blocked;
    }

    /// <summary>
    /// Spelaren spärrar eller öppnar själv. Då rör inget annat spärren sedan: annars släpper logen in ammunitionen av sig
    /// själv när den första som skjuter den kommer.
    /// </summary>
    internal void ChooseBlocked(int good, bool blocked)
    {
        if (good < 0 || good >= _blocked.Length) return;
        SetBlocked(good, blocked);
        _lockChosen[good] = true;
    }

    /// <summary>Har spelaren själv spärrat eller öppnat varan här?</summary>
    public bool IsLockChosen(int good) => _lockChosen[good];

    public int InputCount(int good) => _input[good];

    /// <summary>Vad byggnaden har färdigt att lämna ut. För förråd: hela lagret.</summary>
    public int OutputCount(int good) => _output[good];

    public bool PutInput(int good)
    {
        if (InputSpace(good) <= 0) return false;
        if (Def.IsStorage) _output[good]++;
        else _input[good]++;
        return true;
    }

    /// <summary>En bärare som inte blev av med sin vara någon annanstans får ställa den i förrådet också när det är fullt.</summary>
    internal bool PutOnTop(int good)
    {
        if (!Def.IsStorage || Stage != BuildingStage.Done || IsTaken) return false;
        _output[good]++;
        return true;
    }

    /// <summary>Det hantlangarna gör för hand läggs i förrådet också när det är fullt: någon väntar på det.</summary>
    internal void AddByHand(int good) => _output[good]++;

    public bool TakeOutput(int good)
    {
        if (_output[good] <= 0) return false;
        _output[good]--;
        return true;
    }

    /// <summary>
    /// Vill byggnaden ha varan? Den ska ingå i ett recept som får köras, stå på kafferepets bord, eller
    /// betala för utbildningen som står först i Lillstugans kö. Spärrade varor begärs inte.
    /// </summary>
    internal bool Uses(int good)
    {
        if (_blocked[good]) return false;
        if (Def.School is { } school) return SchoolUses(school, good);
        for (int i = 0; i < Accepts.Count; i++)
            if (Accepts[i] == good) return true;
        for (int r = 0; r < Def.Recipes.Length; r++)
        {
            if (!TakesTurn(r)) continue;
            foreach (var a in Def.Recipes[r].In)
                if (a.Good == good) return true;
        }
        return false;
    }

    /// <summary>Kan huset ta varan, spärrad eller inte och vad det än gör just nu? Verktyget i Lillstugan räknas för sig.</summary>
    internal bool CanTake(int good, Faction faction)
    {
        foreach (int g in Accepts) if (g == good) return true;
        foreach (var r in Def.Recipes)
        {
            if (!r.AllowedFor(faction)) continue;
            foreach (var a in r.In) if (a.Good == good) return true;
        }
        return Def.School is { } school && IsSchoolPayment(school, good);
    }

    // ---- Produktion ----

    public void SelectRecipe(int recipe)
    {
        if (recipe == InTurn && Def.IsTrade) TradesInTurn = true;
        if (recipe < -1 || recipe >= Def.Recipes.Length) return;
        TradesInTurn = false;
        SelectedRecipe = recipe;
        IsRecipeChosen = true;
    }

    /// <summary>Bytet handlaren kom fram till när hen turas om, eller -1.</summary>
    internal void TradeNext(int recipe)
    {
        if (TradesInTurn) SelectedRecipe = recipe;
    }

    /// <summary>
    /// Ett tick produktion. Returnerar receptet om en omgång blev klar.
    /// closed: söndag för lanthandeln. workBonus: arbetaren har druckit svagdricka och jobbar fortare.
    /// need: hur bråttom det är med ett recept, för hus som turas om. enough: om gården har nog av det (GameState.HasEnough).
    /// </summary>
    internal Recipe? UpdateProduction(int tick, bool closed = false, int workBonus = 0, Func<Building, int, RecipeNeed>? need = null,
        Func<Building, int, bool>? enough = null)
    {
        if (Stage != BuildingStage.Done || Def.Recipes.Length == 0 || Def.WorksOutside) return null;
        if (Def.IsTrade && SelectedRecipe < 0 && CurrentRecipe < 0) return null;

        if (CurrentRecipe >= 0)
        {
            CycleTicksLeft--;
            // Bonusen i procent: ett extra tick arbete på vart 100/procent:e tick.
            if (workBonus > 0 && HasWorker && tick % (100 / workBonus) == 0) CycleTicksLeft--;
            if (CycleTicksLeft > 0) return null;
            var finished = Def.Recipes[CurrentRecipe];
            foreach (var a in finished.Out) _output[a.Good] += a.Count * Times;
            CurrentRecipe = -1;
            return finished;
        }

        if (Def.Worker is not null && !HasWorker) return null;
        if (closed && Def.ClosedSundays) return null;
        if (Def.MorningTrades > 0 && !GameClock.IsDairyTime(tick)) return null;

        int next = NextRecipe(CanStart, need, enough);
        if (next < 0) return null;
        Times = Def.MorningTrades > 0 ? MorningTrades(Def.Recipes[next]) : 1;
        foreach (var a in Def.Recipes[next].In) _input[a.Good] -= a.Count * Times;
        CurrentRecipe = next;
        CycleTicksLeft = Def.Recipes[next].Ticks;
        _nextAutoRecipe = (next + 1) % Def.Recipes.Length;
        return null;
    }

    /// <summary>
    /// Receptet som ska göras härnäst, bland dem som kan börja nu (ready), eller -1. Det valda, om spelaren har
    /// valt. Annars i tur och ordning bland dem ägaren har nytta av, först det som behövs. Det som det redan finns
    /// nog av görs bara när inget av det som behövs är på väg: det sista järnet ska inte bli till något onödigt
    /// medan brädan till högaffeln bärs hit.
    /// </summary>
    private int NextRecipe(Func<Recipe, bool> ready, Func<Building, int, RecipeNeed>? need, Func<Building, int, bool>? enough = null)
    {
        if (SelectedRecipe >= 0) return ready(Def.Recipes[SelectedRecipe]) && enough?.Invoke(this, SelectedRecipe) != true ? SelectedRecipe : -1;
        int n = Def.Recipes.Length, spare = -1;
        Span<bool> now = stackalloc bool[n];
        bool any = false;
        for (int r = 0; r < n; r++) any |= now[r] = TakesTurn(r) && ready(Def.Recipes[r]);
        // Behovet är dyrt att räkna ut, och utan något att börja med spelar det ingen roll.
        if (!any) return -1;
        bool wait = false;
        for (int k = 0; k < n; k++)
        {
            int r = (_nextAutoRecipe + k) % n;
            if (!TakesTurn(r)) continue;
            if (enough?.Invoke(this, r) == true) continue;
            var how = need?.Invoke(this, r) ?? RecipeNeed.Needed;
            if (how == RecipeNeed.Enough)
            {
                if (now[r] && spare < 0) spare = r;
            }
            else if (now[r]) return r;
            else if (how == RecipeNeed.Needed && HasSpaceFor(Def.Recipes[r])) wait = true;
        }
        return wait ? -1 : spare;
    }

    // ---- Arbete ute på kartan (sim/People/GameState.Outdoor.cs) ----

    /// <summary>
    /// Receptet samlaren ska ut och göra härnäst: det valda, eller det som står på tur bland dem som har
    /// plats i utlagret och något att hämta (available). -1 när inget går.
    /// </summary>
    internal int NextOutdoorRecipe(Func<Recipe, bool> available, Func<Building, int, RecipeNeed>? need = null) =>
        Stage != BuildingStage.Done || CurrentRecipe >= 0 ? -1 : NextRecipe(r => CanStart(r) && available(r), need);

    /// <summary>
    /// Grödan som sås härnäst: den valda, eller varannan ruta av varje. Finns det nog av den ena sås bara den andra.
    /// </summary>
    internal int NextCrop(Func<Building, int, RecipeNeed> need)
    {
        if (SelectedRecipe >= 0) return SelectedRecipe;
        int n = Def.Recipes.Length, useful = -1;
        for (int k = 0; k < n; k++)
        {
            int r = (Gathered + k) % n;
            if (!TakesTurn(r)) continue;
            if (need(this, r) != RecipeNeed.Enough) return r;
            if (useful < 0) useful = r;
        }
        return useful;
    }

    /// <summary>Ligger det så mycket av varan i utlagret att nästa omgång inte får plats?</summary>
    internal bool IsHeldUpBy(int good)
    {
        for (int r = 0; r < Def.Recipes.Length; r++)
        {
            if (SelectedRecipe >= 0 && r != SelectedRecipe) continue;
            foreach (var a in Def.Recipes[r].Out)
                if (a.Good == good && _output[good] + a.Count > IntMath.Max(StockLimit, a.Count)) return true;
        }
        return false;
    }

    /// <summary>Kan en omgång till av receptet få plats i utlagret?</summary>
    internal bool HasRoomFor(int recipe) => CanStart(Def.Recipes[recipe]);

    /// <summary>Arbetaren går ut. Receptet står som pågående tills hen är hemma igen.</summary>
    internal void BeginOutdoor(int recipe)
    {
        CurrentRecipe = recipe;
        _nextAutoRecipe = (recipe + 1) % Def.Recipes.Length;
    }

    /// <summary>Arbetaren är hemma igen. Med något i händerna läggs receptets varor i utlagret.</summary>
    internal Recipe? FinishOutdoor(bool produced)
    {
        if (CurrentRecipe < 0) return null;
        var recipe = Def.Recipes[CurrentRecipe];
        CurrentRecipe = -1;
        if (!produced) return null;
        foreach (var a in recipe.Out) _output[a.Good] += a.Count;
        return recipe;
    }

    private bool CanStart(Recipe recipe)
    {
        foreach (var a in recipe.In)
            if (_input[a.Good] < a.Count) return false;
        return HasSpaceFor(recipe);
    }

    /// <summary>Så många byten räcker mjölken på pallen till, så länge kaffet får plats. Minst ett: receptet kan starta.</summary>
    private int MorningTrades(Recipe recipe)
    {
        int times = Def.MorningTrades;
        foreach (var a in recipe.In) times = IntMath.Min(times, _input[a.Good] / a.Count);
        foreach (var a in recipe.Out) times = IntMath.Min(times, Def.MorningTrades - _output[a.Good] / a.Count);
        return IntMath.Max(1, times);
    }

    private bool HasSpaceFor(Recipe recipe)
    {
        if (Def.MorningTrades > 0)
        {
            foreach (var a in recipe.Out)
                if (_output[a.Good] + a.Count > Def.MorningTrades * a.Count) return false;
            return true;
        }
        // Utlagret rymmer 5, men ett recept som ger fler (syfingerborgar ×10)
        // får alltid starta när utlagret är tomt nog.
        foreach (var a in recipe.Out)
            if (_output[a.Good] + a.Count > IntMath.Max(StockLimit, a.Count)) return false;
        return true;
    }

    // ---- Lillstugan ----

    /// <summary>Ställer ett yrke i kön. Returnerar false om kön är full.</summary>
    internal bool Enqueue(ProfessionDef profession)
    {
        if (Def.School is not { } school || Stage != BuildingStage.Done || _queue.Count >= school.QueueLimit) return false;
        _queue.Add(profession);
        return true;
    }

    /// <summary>Tar bort en plats i kön, räknad från 1, eller den sista med 0. Den som redan utbildas står kvar.</summary>
    internal void CancelTraining(int place)
    {
        int index = place == 0 ? _queue.Count - 1 : place - 1;
        if (index >= (Training >= 0 ? 1 : 0) && index < _queue.Count) _queue.RemoveAt(index);
    }

    /// <summary>Kaffe eller surrogat och verktyget för den som står näst på tur, så länge någon väntar.</summary>
    private bool SchoolUses(SchoolDef school, int good)
    {
        int waiting = Training >= 0 ? 1 : 0;
        if (_queue.Count <= waiting) return false;
        return _queue[waiting].Tool == good || IsSchoolPayment(school, good);
    }

    private static bool IsSchoolPayment(SchoolDef school, int good) => PaymentPerPerson(school, good) > 0;

    private static int PaymentPerPerson(SchoolDef school, int good)
    {
        foreach (var pay in school.Pay)
        foreach (var a in pay)
            if (a.Good == good) return a.Count;
        return 0;
    }

    /// <summary>
    /// Lillstugan begär bara det kön behöver: kaffe (eller surrogat) för dem som väntar och ett
    /// verktyg i taget, så att kaffet och verktygen inte samlas där i onödan.
    /// </summary>
    private int SchoolSpace(SchoolDef school, int good)
    {
        int waiting = _queue.Count - (Training >= 0 ? 1 : 0);
        int perPerson = PaymentPerPerson(school, good);
        int wanted = perPerson > 0 ? IntMath.Min(StockLimit, waiting * perPerson) : 1;
        return IntMath.Max(0, wanted - _input[good]);
    }

    /// <summary>
    /// Hur många till av varan som behövs för att nästa i kön ska kunna börja: en betalning och verktyget, med det
    /// som är på väg. Allt annat på gården väntar på handlaren och de första arbetarna, och det kostar bärarna två
    /// turer. Bara när spelaren inte har valt en prioritet.
    /// </summary>
    internal int FeeSpace(int good)
    {
        if (Def.School is not { } school || _priority is not null || !Uses(good)) return 0;
        int coming = _input[good] + Incoming[good];
        if (_queue[Training >= 0 ? 1 : 0].Tool == good) return IntMath.Max(0, 1 - coming);
        foreach (var pay in school.Pay)
        {
            bool paid = true;
            foreach (var a in pay) if (_input[a.Good] + Incoming[a.Good] < a.Count) paid = false;
            if (paid) return 0;
        }
        return IntMath.Max(0, PaymentPerPerson(school, good) - coming);
    }

    /// <summary>
    /// Ett tick i Lillstugan. Första i kön börjar när betalningen och verktyget finns och det finns
    /// plats för en till (room). unpaid: platsen i kön för den som får börja före alla andra utan att betala, eller -1.
    /// turn: platsen för den som betalar härnäst, längre bak än den första när hen väntar på ett verktyg som inte finns.
    /// Returnerar yrket när en ny person är klar.
    /// </summary>
    internal ProfessionDef? UpdateSchool(bool room, int unpaid = -1, int turn = 0)
    {
        if (Def.School is not { } school || Stage != BuildingStage.Done) return null;

        if (Training >= 0)
        {
            if (--CycleTicksLeft > 0) return null;
            var done = _queue[0];
            Training = -1;
            _queue.RemoveAt(0);
            return done;
        }

        if (_queue.Count == 0 || !room) return null;
        if (unpaid >= 0)
        {
            Begin(unpaid);
            return null;
        }
        var next = _queue[turn];
        if (next.Tool >= 0 && _input[next.Tool] < 1) return null;
        foreach (var pay in school.Pay)
        {
            bool enough = true;
            foreach (var a in pay)
                if (_input[a.Good] < a.Count) enough = false;
            if (!enough) continue;
            foreach (var a in pay) _input[a.Good] -= a.Count;
            if (next.Tool >= 0) _input[next.Tool]--;
            Begin(turn);
            return null;
        }
        return null;

        // Den som lärs upp står först. De andra behåller sin ordning.
        void Begin(int place)
        {
            var first = _queue[place];
            _queue.RemoveAt(place);
            _queue.Insert(0, first);
            Training = first.Index;
            CycleTicksLeft = school.Ticks;
        }
    }

    // ---- Logens kö ----

    /// <summary>Det som är beställt i logen och väntar på rekryter eller utrustning, det första först.</summary>
    public IReadOnlyList<UnitOrder> Orders => _orders;

    /// <summary>Enheten som senast fick rekryter ur kön, eller -1. Nästa rekryt går till den som står efter den.</summary>
    public int LastOrder { get; internal set; } = -1;

    /// <summary>Högst så många beställningar av samma enhet får vänta på en gång.</summary>
    public const int MostOrdered = 40;

    /// <summary>Lägger till eller tar bort beställningar av en enhet, högst most i kön. En ny enhet ställer sig sist.</summary>
    internal void ChangeOrder(int unit, int change, int most = MostOrdered)
    {
        change = IntMath.Clamp(change, -MostOrdered, MostOrdered);
        int i = _orders.FindIndex(o => o.Unit == unit);
        int count = IntMath.Min(most, (i < 0 ? 0 : _orders[i].Count) + change);
        if (count <= 0)
        {
            if (i >= 0) _orders.RemoveAt(i);
        }
        else if (i < 0) _orders.Add(new UnitOrder(unit, count));
        else _orders[i] = new UnitOrder(unit, count);
    }

    internal void AddToHash(ref StateHasher h)
    {
        h.Add(Id);
        h.Add(Def.Index);
        h.Add(Owner);
        h.Add(Origin.X);
        h.Add(Origin.Y);
        h.Add((byte)Stage);
        h.Add(WorkDone);
        h.Add(TimberSince);
        h.Add(GroundWork);
        h.Add(GroundLevel);
        h.Add(GroundStageTicks);
        h.Add(GroundCredit);
        if (GroundPlan is not null) h.AddSparse(GroundPlan);
        h.Add(HasWorker);
        h.Add(WorkerId);
        h.Add(Training);
        h.Add(_queue.Count);
        foreach (var q in _queue) h.Add(q.Index);
        h.Add(_orders.Count);
        foreach (var o in _orders)
        {
            h.Add(o.Unit);
            h.Add(o.Count);
        }
        h.AddSparse(_blocked);
        h.AddSparse(_held);
        h.AddSparse(_lockChosen);
        h.Add(_priority is { } chosen ? 1 + (int)chosen : 0);
        h.Add(Demolished);
        h.Add(CaptureBy);
        h.Add(SelectedRecipe);
        h.Add(IsRecipeChosen);
        h.Add(TradesInTurn);
        h.Add(LastOrder);
        h.Add(CurrentRecipe);
        h.Add(CycleTicksLeft);
        h.Add(_nextAutoRecipe);
        h.Add(Times);
        h.Add(Gathered);
        h.Add(TakenBy);
        h.Add(CaptureTicks);
        h.Add(SiegeTicks);
        h.Add(SiegeBy);
        h.Add(Damage);
        h.Add(StrikeTimer);
        h.Add(AwayUntil);
        foreach (int d in _delivered) h.Add(d);
        h.AddSparse(_input);
        h.AddSparse(_output);
        h.AddSparse(Incoming);
        h.AddSparse(Outgoing);
    }
}
