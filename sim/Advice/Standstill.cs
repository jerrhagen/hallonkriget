using System.Collections.Generic;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Determinism;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Sim.Advice;

/// <summary>Varför varan inte kommer till ett hus som står stilla.</summary>
public enum StandstillKind : byte
{
    /// <summary>Huset som gör varan gör vad det kan, och det räcker inte.</summary>
    TooSlow,
    /// <summary>Det gör vad det kan, och ett annat hus tar av samma.</summary>
    Shared,
    /// <summary>Den som ska hämta varan hittar ingen där huset står.</summary>
    NothingLeft,
    /// <summary>Råvaran är spärrad längre bak i kedjan.</summary>
    Locked,
    /// <summary>Varan ligger i ett förråd som inte lämnar ut den.</summary>
    HeldBack,
    /// <summary>Varan ligger färdig, och alla bärare är upptagna med annat.</summary>
    NotFetched,
    /// <summary>Inget hus på gården gör varan.</summary>
    NoMaker,
    /// <summary>Ett hus kan göra varan men är ställt på något annat (åkern på säd när grisarna vill ha potatis).</summary>
    NotChosen,
    /// <summary>Huset som gör varan har ingen som arbetar där, och ingen är på väg.</summary>
    Unstaffed,
    /// <summary>Huset som ska göra varan byggs, eller väntar på sin arbetare. Då är det bara att vänta, och rådgivaren tiger.</summary>
    OnItsWay,
}

/// <summary>
/// Ett hus som står stilla: House saknar Good. Orsaken ligger hos Stops, som saknar Lacks: det är House själv, eller huset längre bak
/// i kedjan som i sin tur väntar (bagaren på veden, vedboden på timret). Source är huset som gör det, At är platsen att titta på och
/// Other det som tar av samma.
/// </summary>
public sealed record Standstill(StandstillKind Kind, Building House, int Good, Building Stops, int Lacks, BuildingDef? Source = null, Building? At = null, Building? Other = null)
{
    /// <summary>Så många led bakåt följs varan: brödet, mjölet, säden.</summary>
    private const int MostLinks = 2;

    /// <summary>Färre än så här på gården, och det märks att huset står.</summary>
    private const int Few = 2;

    /// <summary>
    /// Kan huset som väntar göra varan själv, bara det får turas om? Smeden som är ställd på högafflar gör inget järn till dem.
    /// </summary>
    public bool IsItsOwn => Kind == StandstillKind.NotChosen && At == Stops;

    /// <summary>Hjälper det bara att bygga? Då är det inget att säga om huset inte får byggas.</summary>
    public bool WantsHouse => WantsAnother || Kind is StandstillKind.NothingLeft or StandstillKind.NoMaker;

    /// <summary>Behövs det ett hus till av slaget, utöver det som redan gör varan?</summary>
    public bool WantsAnother => Kind is StandstillKind.TooSlow or StandstillKind.Shared;

    /// <summary>
    /// Är det värt brädorna nu? Handeln får bara det som blir över, och ett hus till för dess skull kostade den låtsade nybörjaren
    /// fler matcher än veden gav (docs/beslut.md, Hus som står stilla).
    /// </summary>
    public bool IsWorthBuildingFor => !House.Def.IsTrade;

    /// <summary>Huset att titta på och klicka på: där något ska ändras, eller huset i kedjan som väntar.</summary>
    public Building Look => Kind is StandstillKind.NotChosen or StandstillKind.HeldBack or StandstillKind.Unstaffed ? At! : Stops;

    /// <summary>Hjälper det att bära dit varan först? Handlaren tar bara det som blir över, vilken prioritet han än har.</summary>
    public bool HelpsToPrioritize => ((Kind == StandstillKind.Shared && !Stops.Def.IsTrade) || Kind == StandstillKind.NotFetched) && !(Stops.IsPriorityChosen && Stops.Priority == Priority.High);

    /// <summary>
    /// Varför huset står stilla just nu, eller null när det arbetar, när varan är på väg eller när det inte är någon vara det väntar på.
    /// missed: bara om gården har ont om det som huset gör.
    /// </summary>
    public static Standstill? Of(GameState s, Building house, bool missed = false) =>
        Missing(s, house, missed) is >= 0 and var good ? Cause(s, house, good, house, good, 0) : null;

    /// <summary>Varan huset väntar på, eller -1. Det som är slut går före det som ligger i förrådet och ska bäras dit.</summary>
    public static int Missing(GameState s, Building b, bool missed = false)
    {
        if (b.Stage != BuildingStage.Done || b.IsTaken || b.Def.Worker is null || b.WorkerId < 0 || b.CurrentRecipe >= 0) return -1;
        if ((b.Def.IsTrade && s.Mission is { TradeClosed: true }) || (b.Def.ClosedSundays && GameClock.IsSunday(s.Clock))) return -1;
        int missing = -1;
        for (int i = 0; i < b.Def.Recipes.Length; i++)
        {
            var r = b.Def.Recipes[i];
            // Handlaren som turas om tar vilken betalning som helst. Har han ingen är det veden han kunde ha haft.
            if (b.TradesInTurn ? !IsTurn(s, b, r) : !b.TakesTurn(i)) continue;
            if (s.HasEnough(b, i) || !HasRoom(b, r)) continue;
            int lacks = -1;
            bool locked = false;
            foreach (var a in r.In)
            {
                if (b.InputCount(a.Good) + b.Incoming[a.Good] >= a.Count) continue;
                locked |= b.IsBlocked(a.Good);
                if (lacks < 0 || (s.Offered(b.Owner, lacks, b) > 0 && s.Offered(b.Owner, a.Good, b) == 0)) lacks = a.Good;
            }
            // Ett recept går, eller får strax det som fattas: då står huset inte stilla.
            if (lacks < 0 || (b.Def.IsTrade && s.TimesPaid(b, i) > 0)) return -1;
            // Den som har spärrat varan i huset har bestämt det själv.
            if (locked || (missed && (!IsMissed(s, b.Owner, r.Out[0].Good) || IsNoUseYet(s, b, r.Out[0].Good)))) continue;
            if (missing < 0 || (b.TradesInTurn && s.Data.Trade.LeaveOf(lacks) > s.Data.Trade.LeaveOf(missing))) missing = lacks;
        }
        return missing;
    }

    private static bool IsTurn(GameState s, Building shop, Recipe r) =>
        System.Array.IndexOf(s.Data.Trade.Turns, r.Out[0].Good) >= 0 && r.AllowedFor(s.Players[shop.Owner].Faction) && s.IsSold(shop.Owner, r);

    /// <summary>
    /// Är det någon annans sak att säga till? Det som huset gör går till ett annat hus med någon i, och står det också säger det till och
    /// orsaken är densamma. Brädor och sten går till byggena, och dem följer Shortage.
    /// </summary>
    public static bool IsSpokenFor(GameState s, Building b)
    {
        foreach (var r in b.Def.Recipes)
        {
            int good = r.Out[0].Good;
            foreach (var d in s.Data.Buildings) if (System.Array.Exists(d.Cost, c => c.Good == good)) return true;
            foreach (var u in s.Buildings)
                if (u.Owner == b.Owner && u != b && u.Stage == BuildingStage.Done && !u.IsTaken && u.WorkerId >= 0 && u.Uses(good)) return true;
        }
        return false;
    }

    /// <summary>Har huset det som behövs, både arbetaren och råvaran till nästa omgång? Bara då går det att säga att det inte hinner med.</summary>
    public static bool IsFed(Building b)
    {
        if (b.Stage != BuildingStage.Done || b.IsTaken || b.WorkerId < 0) return false;
        for (int i = 0; i < b.Def.Recipes.Length; i++)
            if (b.TakesTurn(i) && Starved(b, b.Def.Recipes[i]) < 0) return true;
        return false;
    }

    private static bool HasRoom(Building b, Recipe r)
    {
        foreach (var a in r.Out)
            if (b.OutputCount(a.Good) + a.Count > IntMath.Max(b.Def.StockLimit, a.Count)) return false;
        return true;
    }

    /// <summary>Är det ont om varan? Sylten räknas inte i burkar på hyllan utan i dem som fattas vid snåret.</summary>
    private static bool IsMissed(GameState s, byte owner, int good)
    {
        if (s.HasThicketVictory && s.Data.Thicket is { } thicket && good == s.Data.GoodIndex("sylt")) return s.JarsMade(owner) < thicket.Jars;
        return s.OnHand(owner, good) <= Few;
    }

    /// <summary>
    /// Är varan bara till en enhet som också ska ha något som gården varken har eller gör? Då är den inget att sakna, om huset gör annat
    /// också: Ladugården med mjölken full stod "stilla utan säd" för en häst, och ingen hade byggt Maskinhallen som gör skrindan.
    /// </summary>
    private static bool IsNoUseYet(GameState s, Building house, int good)
    {
        int turns = 0;
        for (int i = 0; i < house.Def.Recipes.Length; i++) if (house.TakesTurn(i)) turns++;
        if (turns < 2) return false;
        foreach (var b in s.Buildings) if (b.Owner == house.Owner && !b.Def.Barracks && b.Uses(good)) return false;
        bool gear = false;
        foreach (var u in s.Data.Units)
        {
            if (u.Household || !u.AllowedFor(s.Players[house.Owner].Faction) || !s.IsUnlocked(house.Owner, u)) continue;
            if (u.Ammo?.Good == good || u.Fuel?.Good == good) return false;
            if (!System.Array.Exists(u.Gear, a => a.Good == good)) continue;
            gear = true;
            if (System.Array.TrueForAll(u.Gear, a => a.Good == good || s.OnHand(house.Owner, a.Good) > 0 || IsMade(s, house.Owner, a.Good))) return false;
        }
        return gear;
    }

    private static bool IsMade(GameState s, byte owner, int good)
    {
        foreach (var b in s.Buildings)
            if (b.Owner == owner && !b.IsTaken && System.Array.Exists(b.Def.Recipes, r => System.Array.Exists(r.Out, a => a.Good == good))) return true;
        return false;
    }

    private static Standstill? Cause(GameState s, Building house, int good, Building stops, int lacks, int links)
    {
        byte owner = house.Owner;
        Standstill Found(StandstillKind kind, BuildingDef? source = null, Building? at = null, Building? other = null) => new(kind, house, good, stops, lacks, source, at, other);

        if (Shortage.Lies(s, owner, lacks) is { } lies)
        {
            if (lies.IsHeld(lacks)) return Found(StandstillKind.HeldBack, at: lies);
            // Det sista handlaren lämnar åt de andra är inget han väntar på. Är någon bärare ledig hämtas det strax.
            if (s.Offered(owner, lacks, stops) > s.LeftForOthers(stops, lacks))
                return Shortage.HasIdleCarrier(s, owner) ? null : Found(StandstillKind.NotFetched, at: lies);
        }

        Building? works = null, waits = null, dry = null, other = null, empty = null;
        int waitsFor = -1;
        bool makesItself = false;
        foreach (var b in s.Buildings)
        {
            if (b.Owner != owner || b.IsTaken || b.Def.IsTrade || Making(s, b, lacks) is not { } recipe) continue;
            if (b == stops)
            {
                makesItself = true;
                continue;
            }
            // En till är redan på väg. Då är det den som ska hinna komma igång.
            if (b.Stage == BuildingStage.Construction) return Found(StandstillKind.OnItsWay, b.Def, b);
            if (b.Stage != BuildingStage.Done) continue;
            if (!b.TakesTurn(System.Array.IndexOf(b.Def.Recipes, recipe))) other ??= b;
            else if (b.Def.Worker is { } worker && b.WorkerId < 0)
            {
                if (IsWorkerComing(s, owner, worker)) return Found(StandstillKind.OnItsWay, b.Def, b);
                empty ??= b;
            }
            else if (Shortage.IsDry(s, b, recipe)) dry ??= b;
            else if (Starved(b, recipe) is >= 0 and var raw)
            {
                if (waits is null) (waits, waitsFor) = (b, raw);
            }
            else works ??= b;
        }
        if (empty is not null) return Found(StandstillKind.Unstaffed, empty.Def, empty);
        if (works is not null)
            return Sharer(s, stops, lacks) is { } sharer ? Found(StandstillKind.Shared, works.Def, works, sharer) : Found(StandstillKind.TooSlow, works.Def, works);
        if (waits is not null)
        {
            if (waits.IsBlocked(waitsFor)) return new(StandstillKind.Locked, house, good, waits, waitsFor, At: waits);
            return links < MostLinks ? Cause(s, house, good, waits, waitsFor, links + 1) : null;
        }
        // Snåret växer igen, och står grannen där är det dit man ska. Det säger de andra råden.
        if (dry is not null) return IsAtThicket(dry) ? null : Found(StandstillKind.NothingLeft, dry.Def, dry);
        if (other is not null) return Found(StandstillKind.NotChosen, other.Def, other);
        // Huset gör varan själv. Turas det redan om fattas något till den, och det har ägaren spärrat eller så är det på väg.
        if (makesItself) return stops.TakesTurn(System.Array.IndexOf(stops.Def.Recipes, Making(s, stops, lacks)!)) ? null : Found(StandstillKind.NotChosen, stops.Def, stops);
        foreach (var d in s.Data.Buildings)
            if (d.Buildable && !d.IsTrade && d.AllowedFor(s.Players[owner].Faction) && Making(s, owner, d, lacks) is not null) return Found(StandstillKind.NoMaker, d);
        return null;
    }

    private static Recipe? Making(GameState s, Building b, int good)
    {
        // Receptet som det är ställt på, hellre än ett annat som ger samma vara.
        for (int i = 0; i < b.Def.Recipes.Length; i++)
            if (b.TakesTurn(i) && System.Array.Exists(b.Def.Recipes[i].Out, a => a.Good == good)) return b.Def.Recipes[i];
        return Making(s, b.Owner, b.Def, good);
    }

    private static Recipe? Making(GameState s, byte owner, BuildingDef d, int good)
    {
        foreach (var r in d.Recipes)
            if (r.AllowedFor(s.Players[owner].Faction) && System.Array.Exists(r.Out, a => a.Good == good)) return r;
        return null;
    }

    /// <summary>Råvaran som huset inte har till nästa omgång, eller -1. Den som gör det sista nu står snart lika stilla.</summary>
    private static int Starved(Building b, Recipe r)
    {
        foreach (var a in r.In)
            if (b.InputCount(a.Good) + b.Incoming[a.Good] < a.Count) return a.Good;
        return -1;
    }

    /// <summary>Ett annat slags hus som tar av samma vara. Handlaren först: det han köper kan vänta, men inte maten.</summary>
    private static Building? Sharer(GameState s, Building stops, int good)
    {
        Building? found = null;
        foreach (var b in s.Buildings)
        {
            if (b.Owner != stops.Owner || b.Def == stops.Def || b.Stage != BuildingStage.Done || b.IsTaken || b.Def.IsStorage || b.WorkerId < 0 || !b.Uses(good)) continue;
            if (b.Def.IsTrade) return b;
            found ??= b;
        }
        return found;
    }

    /// <summary>Står någon med yrket i Lillstugans kö, eller är någon på väg till ett hus?</summary>
    private static bool IsWorkerComing(GameState s, byte owner, string profession)
    {
        int free = 0;
        foreach (var p in s.People) if (p.Owner == owner && p.Profession == profession) free++;
        foreach (var b in s.Buildings)
        {
            if (b.Owner != owner) continue;
            if (b.Def.Worker == profession && b.WorkerId >= 0) free--;
            foreach (var q in b.TrainingQueue) if (q.Id == profession) return true;
        }
        return free > 0;
    }

    private static bool IsAtThicket(Building b) => System.Array.Exists(b.Def.Recipes, r => r.Gather?.Terrain == Terrain.RaspberryThicket);
}

/// <summary>
/// Husen som har stått stilla länge, och vilket av dem som är värt att säga något om. Saknar tre hus samma ved är det ett fel och inte
/// tre: det räknas per vara, och sägs högst två gånger tills varan har funnits en stund.
/// </summary>
public sealed class StandstillWatch
{
    /// <summary>Så länge har huset stått innan det är något att säga om. Kortare än så är det vanlig väntan mellan två lass.</summary>
    public const int Patience = 80 * GameState.TicksPerSecond;

    /// <summary>Så länge, och högst dubbelt så länge, ska det ha gått igen innan rådet inte gäller. Ett enda vedträ då och då är inte att det går.</summary>
    public const int Forgotten = 15 * GameState.TicksPerSecond;

    /// <summary>Så länge ska huset som gör varan ha haft allt det behöver innan det är det som inte hinner med. Den första skörden tar tid.</summary>
    public const int Settled = 120 * GameState.TicksPerSecond;

    private readonly List<int> _waited = new(); // per hus: hur länge det har stått, minus hur länge det har gått sedan dess
    private int _last = -1;
    private readonly List<int> _fed = new(); // per hus: sedan när det har haft både arbetare och råvara, eller -1
    private readonly List<Standstill?> _why = new(); // per hus: orsaken, som den var senast den gick att se
    private readonly List<int> _told = new(), _toldAt = new(), _lacked = new(); // per vara: hur många gånger, när, och när den fattades senast

    /// <summary>
    /// Det viktigaste av det som är värt att säga (worth), eller null. Det som redan är sagt kommer sist, men är kvar så länge det gäller.
    /// Anropas varje gång rådgivaren tittar.
    /// </summary>
    public Standstill? Update(GameState s, byte player, System.Func<Standstill, bool> worth)
    {
        int tick = s.TickCount;
        int passed = _last < 0 ? 0 : tick - _last;
        _last = tick;
        Fill(_waited, s.Buildings.Count, 0);
        Fill(_fed, s.Buildings.Count, -1);
        while (_why.Count < s.Buildings.Count) _why.Add(null);
        Fill(_told, s.Data.Goods.Count, 0);
        Fill(_toldAt, s.Data.Goods.Count, 0);
        Fill(_lacked, s.Data.Goods.Count, 0);
        foreach (var b in s.Buildings)
            if (b.Owner == player && b.Def.Recipes.Length > 0) _fed[b.Id] = !Standstill.IsFed(b) ? -1 : _fed[b.Id] < 0 ? tick : _fed[b.Id];
        Standstill? best = null;
        int rank = -1, longest = 0;
        foreach (var b in s.Buildings)
        {
            if (b.Owner != player || b.Def.Recipes.Length == 0) continue;
            if (Standstill.Missing(s, b, missed: true) < 0)
            {
                // Räkningen går bakåt lika fort. Den som får ett vedträ i taget står mer än den arbetar, och det ska också märkas.
                _waited[b.Id] -= passed;
                if (_waited[b.Id] <= 0) (_waited[b.Id], _why[b.Id]) = (0, null);
                // Det som nyss sades gäller medan ett enda lass bärs dit. Annars försvann ringen kring huset innan man hann läsa.
                if (best is null && _why[b.Id] is { } told && IsToldJustNow(told.Lacks, tick) && _waited[b.Id] >= Patience - Forgotten) best = told;
                continue;
            }
            _waited[b.Id] = IntMath.Min(_waited[b.Id] + passed, Patience + Forgotten);
            // Ett vedträ som bärs förbi är inte att veden är tillbaka: då gäller orsaken från nyss.
            if (Standstill.Of(s, b, missed: true) is { } now && (now.Kind is not (StandstillKind.TooSlow or StandstillKind.Shared) || tick - _fed[now.At!.Id] >= Settled)) _why[b.Id] = now;
            if (_why[b.Id] is not { Kind: not StandstillKind.OnItsWay } why || _waited[b.Id] < (IsToldJustNow(why.Lacks, tick) ? Patience - Forgotten : Patience)) continue;
            if (Standstill.IsSpokenFor(s, b) || !worth(why)) continue;
            if (tick - _lacked[why.Lacks] > Advisor.BubbleInterval) _told[why.Lacks] = 0;
            _lacked[why.Lacks] = tick;
            int important = Rank(s, b) + (MaySay(why.Lacks, tick) ? 10 : 0);
            if (important < rank || (important == rank && _waited[b.Id] <= longest)) continue;
            (best, rank, longest) = (why, important, _waited[b.Id]);
        }
        return best;
    }

    private bool IsToldJustNow(int good, int tick) => _told[good] > 0 && tick - _toldAt[good] < Advisor.BubbleInterval;

    /// <summary>Högst två gånger om samma vara, med en stund emellan.</summary>
    public bool MaySay(int good, int tick) => _told[good] == 0 || (_told[good] < Advisor.MostTimes && tick - _toldAt[good] >= Advisor.BubbleInterval);

    /// <summary>Det är sagt.</summary>
    public void Said(Standstill what, int tick)
    {
        _told[what.Lacks]++;
        _toldAt[what.Lacks] = tick;
    }

    /// <summary>Maten före handeln, och handeln före resten.</summary>
    private static int Rank(GameState s, Building b)
    {
        foreach (var r in b.Def.Recipes)
            foreach (var f in s.Data.Foods)
                if (!b.Def.IsTrade && r.Out[0].Good == f.Good) return 2;
        return b.Def.IsTrade ? 1 : 0;
    }

    private static void Fill(List<int> list, int count, int value)
    {
        while (list.Count < count) list.Add(value);
    }
}
