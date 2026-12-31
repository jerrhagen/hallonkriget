using System;
using System.Collections.Generic;
using System.Text.Json;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Determinism;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Sim.Advice;

/// <summary>Det Sixten eller Major varnar för. Ordningen är viktigast först.</summary>
public enum WarningKind : byte
{
    // Striden går före allt annat, och medan den pågår sägs inget annat.
    HouseFalls,
    ThicketFalls,
    ThicketJam,
    ArmyComes,
    ArmyTakes,
    ArmyToThicket,
    RecruitsReady,
    RecruitsWithoutGear,
    GearWithoutRecruits,

    GuardTired,
    ShutInHouse,
    ShutInPeople,
    ShutInFarm,
    NoTable,
    EmptyTable,
    Starving,
    GaveUp,
    LowCoffeeSaturday,
    NoWorker,
    NoCarriers,
    CarriersBusy,
    StorageFull,
    NoBeds,
    SchoolWaits,
    TradeWaits,
    HandWork,
    NoTrader,
    SiteWaits,
    HouseWaits,
}

/// <summary>En pratbubbla. Warning är null för pratet.</summary>
public sealed record Remark(int Tick, string Text, WarningKind? Warning);

/// <summary>Replikerna i data/radgivare.json för en av rådgivarna.</summary>
public sealed class AdvisorLines
{
    public static readonly string[] WarningIds =
    {
        "hus_faller", "snaret_faller", "snaret_utan_sylt", "anfall_pa_vag", "anfall_mot_hus", "anfall_mot_snaret", "loge_redo", "loge_utan_utrustning", "loge_utan_rekryter",
        "vakten_trott", "instangt_hus", "instangt_folk", "instangd_gard",
        "inget_kafferep", "inget_pa_bordet", "svalt", "gav_upp", "lite_kaffe_lordag",
        "ingen_arbetare", "inga_barare", "bararna_hinner_inte", "forradet_fullt", "inga_sangar", "skolan_vantar", "handeln_vantar", "for_hand", "ingen_handlare", "bygget_vantar", "huset_vantar",
    };

    /// <summary>Raderna om vad ett bygge hänger på, en per ShortageKind i den ordningen.</summary>
    public static readonly string[] ShortageIds = { "racker_inte", "delas", "slut_i_marken", "sparrat", "ligger_kvar", "ingen_hamtar", "hinner_inte" };

    /// <summary>Raderna om den trötta vakten: när någon kan ta över, och när ingen kan det.</summary>
    public static readonly string[] GuardIds = { "avlosning", "ingen_annan" };

    /// <summary>Om dem som gav upp av hunger: början, och vad det betyder för dem som arbetar, för soldaterna, när det var båda delarna, och för djuren.</summary>
    public static readonly string[] GaveUpIds = { "borjan", "arbetare", "soldater", "bada", "djur" };

    /// <summary>Varför ett hus står stilla, en per StandstillKind i den ordningen.</summary>
    public static readonly string[] StandstillIds = { "racker_inte", "delas", "slut_i_marken", "sparrat", "ligger_kvar", "ingen_hamtar", "inget_hus", "annat_valt", "ingen_dar" };

    public string Name { get; }
    public IReadOnlyList<string[]> Warnings { get; }
    public IReadOnlyList<string> Chatter { get; }
    public string Quiet { get; }

    /// <summary>Vad bygget hänger på, per ShortageKind. Det är de raderna som sägs, och Warnings har alla i en följd.</summary>
    public IReadOnlyList<string[]> Shortages { get; }

    /// <summary>Den trötta vakten i snåret, i samma ordning som GuardIds. Också de står i en följd i Warnings.</summary>
    public IReadOnlyList<string[]> Guards { get; }

    /// <summary>De som gav upp, i samma ordning som GaveUpIds. Raderna hör ihop två och två: samma nummer i början och i det som följer.</summary>
    public IReadOnlyList<string[]> GaveUp { get; }

    /// <summary>"en ur Räfsbrigaden" och "{antal} ur Räfsbrigaden" för varje enhet på gården, efter dess id.</summary>
    public IReadOnlyList<CompanyWords> Companies { get; }

    /// <summary>Om huset som står stilla: början, orsaken per StandstillKind, ledet emellan när det är ett annat hus som i sin tur väntar, och staplarna.</summary>
    public IReadOnlyList<string> Stops { get; }
    public IReadOnlyList<string> StopCauses { get; }
    public string StopLink { get; }

    /// <summary>I stället för "annat_valt" när huset som väntar gör varan själv.</summary>
    public string StopItsOwn { get; }
    public string StopPriority { get; }

    /// <summary>"Bygg en till", för köken och för handeln, där det inte brådskar.</summary>
    public string StopAnother { get; }
    public string StopAnotherForTrade { get; }

    private AdvisorLines(string name, string[][] warnings, string[][] shortages, string[][] guards, string[][] gaveUp, List<CompanyWords> companies, string[] chatter, string quiet, JsonElement stops)
    {
        Guards = guards;
        GaveUp = gaveUp;
        Companies = companies;
        Stops = Strings(stops.GetProperty("borjan"));
        StopCauses = Array.ConvertAll(StandstillIds, id => stops.GetProperty(id).GetString()!);
        StopLink = stops.GetProperty("led").GetString()!;
        StopItsOwn = stops.GetProperty("gor_det_sjalv").GetString()!;
        StopPriority = stops.GetProperty("staplarna").GetString()!;
        StopAnother = stops.GetProperty("en_till").GetString()!;
        StopAnotherForTrade = stops.GetProperty("en_till_handel").GetString()!;
        Name = name;
        Warnings = warnings;
        Shortages = shortages;
        Chatter = chatter;
        Quiet = quiet;
    }

    /// <summary>Läser rådgivaren för fraktionen: Sixten för Torpet, Major för Storgården.</summary>
    public static AdvisorLines Parse(string json, Faction faction)
    {
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement.GetProperty(faction == Faction.Torpet ? "sixten" : "major");
        var warnings = new string[WarningIds.Length][];
        var w = root.GetProperty("varningar");
        var shortages = new string[ShortageIds.Length][];
        for (int i = 0; i < ShortageIds.Length; i++) shortages[i] = Strings(w.GetProperty(WarningIds[(int)WarningKind.SiteWaits]).GetProperty(ShortageIds[i]));
        var guards = Array.ConvertAll(GuardIds, id => Strings(w.GetProperty(WarningIds[(int)WarningKind.GuardTired]).GetProperty(id)));
        var gaveUp = Array.ConvertAll(GaveUpIds, id => Strings(w.GetProperty(WarningIds[(int)WarningKind.GaveUp]).GetProperty(id)));
        var companies = new List<CompanyWords>();
        foreach (var c in root.GetProperty("forbanden").EnumerateObject()) companies.Add(new CompanyWords(c.Name, Strings(c.Value)[0], Strings(c.Value)[1]));
        for (int i = 0; i < WarningIds.Length; i++)
        {
            if (i == (int)WarningKind.SiteWaits)
            {
                warnings[i] = Array.ConvertAll(shortages, l => l[0]);
                continue;
            }
            if (i == (int)WarningKind.GuardTired)
            {
                warnings[i] = Array.ConvertAll(guards, l => l[0]);
                continue;
            }
            if (i is (int)WarningKind.HouseWaits or (int)WarningKind.GaveUp)
            {
                warnings[i] = Strings(w.GetProperty(WarningIds[i]).GetProperty("borjan"));
                continue;
            }
            if (!w.TryGetProperty(WarningIds[i], out var list) || list.GetArrayLength() == 0)
                throw new FormatException($"radgivare.json: {WarningIds[i]} saknas");
            warnings[i] = Strings(list);
        }
        return new AdvisorLines(root.GetProperty("namn").GetString()!, warnings, shortages, guards, gaveUp, companies, Strings(root.GetProperty("prat")), root.GetProperty("tyst").GetString()!, w.GetProperty(WarningIds[(int)WarningKind.HouseWaits]));
    }

    private static string[] Strings(JsonElement list)
    {
        var result = new string[list.GetArrayLength()];
        int i = 0;
        foreach (var e in list.EnumerateArray()) result[i++] = e.GetString()!;
        return result;
    }
}

/// <summary>
/// Sixten (eller Major) i hörnet. Tittar på tillståndet och säger något var tredje minut eller när
/// något händer. Varningarna är alltid rätt och går inte att slå av; pratet går att slå av.
///
/// Samma sak sägs högst två gånger, både råd och varningar. Ett råd som ingen har följt är kvar i Current, så att
/// gränssnittet kan ringa in det, och ett klick på rådgivaren säger det igen. Under en strid, och när en är på väg, talar
/// han bara om den: vad som hotas, och vilka rekryter och vilken utrustning som står i logen.
///
/// Rådgivaren är inte en del av GameState och påverkar inte matchen. Den läser bara, och är
/// deterministisk så att den kan testas: samma tillstånd i samma ordning ger samma repliker.
/// </summary>
public sealed class Advisor
{
    /// <summary>En pratbubbla var tredje minut.</summary>
    public const int BubbleInterval = 3 * 60 * GameState.TicksPerSecond;

    /// <summary>Hur länge ett läge ska ha hållit i sig innan det är värt en varning.</summary>
    public const int Grace = 20 * GameState.TicksPerSecond;

    /// <summary>Så länge ska handlaren ha väntat på betalningen. Kortare än så är det vanlig väntan mellan två lass, som för ett hus som står stilla.</summary>
    public const int TradePatience = StandstillWatch.Patience;

    /// <summary>Så länge har ett bygge hängt på samma hus innan rådgivaren säger det. Kortare än så är det vanlig väntan.</summary>
    public const int SitePatience = 45 * GameState.TicksPerSecond;

    /// <summary>Varningar kollas inte varje tick.</summary>
    public const int CheckInterval = GameState.TicksPerSecond;

    /// <summary>Så länge väntar nästa råd, så att det förra hinner läsas, längre när det förra bara sägs en gång, och så lång tid går det innan ett råd sägs för andra gången.</summary>
    public const int LessonPause = 12 * GameState.TicksPerSecond, OncePause = 20 * GameState.TicksPerSecond, LessonRepeat = 90 * GameState.TicksPerSecond;

    /// <summary>Så många gånger sägs ett råd eller en varning. Den som inte vill dra en stig ska få höra resten, och inte höra det igen.</summary>
    public const int MostTimes = 2;

    /// <summary>Så länge står ett råd kvar i bubblan när det har sagts för sista gången.</summary>
    public const int LastWord = 30 * GameState.TicksPerSecond;

    /// <summary>Så länge ligger en text framme på telefonen: så lång tid som det tar att läsa den, mellan 6 och 14 sekunder.</summary>
    public static int ReadingTicks(string text) => IntMath.Clamp(4 * GameState.TicksPerSecond + text.Length * 7 * GameState.TicksPerSecond / 100, 6 * GameState.TicksPerSecond, 14 * GameState.TicksPerSecond);

    /// <summary>Så länge ska kartan ha varit fri från text på telefonen innan nästa råd kommer (HoldsBack).</summary>
    public const int PhoneBreath = 10 * GameState.TicksPerSecond;

    /// <summary>Så länge efter det sista slaget handlar allt fortfarande om striden.</summary>
    public const int WarMemory = 15 * GameState.TicksPerSecond;

    /// <summary>Så lång tid går det innan samma sak om striden sägs för andra gången.</summary>
    public const int WarRepeat = 45 * GameState.TicksPerSecond;

    /// <summary>Så länge får ett varsel stå kvar innan han talar om logen. Det är varslet man behöver hinna läsa.</summary>
    public const int NewsPause = 15 * GameState.TicksPerSecond;

    /// <summary>
    /// Så länge är det tyst om dem som ger upp sedan han har sagt det en gång. De som går under tiden kommer i nästa rad, allihop på en gång: finns
    /// det ingen mat går det hem en var tjugofjärde sekund, och det blev fjorton rader i följd om samma sak.
    /// </summary>
    public const int GaveUpPause = 60 * GameState.TicksPerSecond;

    /// <summary>Så lång tid har en granne kvar vid hallonsnåret när han säger till.</summary>
    public const int ThicketLate = 4 * 60 * GameState.TicksPerSecond;

    /// <summary>Faller hus på hus räcker det med ett i taget: han hinner inte läsa upp hela gården.</summary>
    public const int HousePause = 20 * GameState.TicksPerSecond;

    /// <summary>Humöret där en person räknas som nära att ge upp.</summary>
    public const int StarvingMood = 10;

    /// <summary>Så länge efter en strid är ett lågt humör inte hungern.</summary>
    public const int FightMemory = 60 * GameState.TicksPerSecond;

    private readonly AdvisorLines _lines;
    private readonly byte _player;
    private readonly int[] _since = new int[WarningCount];   // ticket läget började, eller -1
    private readonly bool[] _said = new bool[WarningCount];  // varnat för det här läget redan
    private readonly int[] _subject = new int[WarningCount]; // byggnaden varningen gällde
    private readonly int[] _spoken = new int[WarningCount], _spokenOf = new int[WarningCount]; // när varningen sades senast, och om vilket hus
    private readonly int[] _lineIndex = new int[WarningCount];
    private readonly int[] _times = new int[WarningCount], _lastOn = new int[WarningCount]; // hur många gånger läget är sagt, och när det gällde senast
    private readonly Lookout _lookout;
    private readonly ShortageWatch _chain = new();
    private Shortage? _shortage; // det som bygget hänger på, när SiteWaits gäller
    private readonly StandstillWatch _still = new();
    private Standstill? _standstill; // huset som står stilla, när HouseWaits gäller
    private bool _tradeWaits;
    private TiredGuard? _guard; // vakten i snåret, när GuardTired gäller
    private int _payment = -1; // det handlaren skulle betala med, när TradeWaits gäller
    private Warning? _news; // varslet som är på väg att sägas
    private int _newsTick, _newsSaid = -NewsPause;
    private bool _war;
    private int _lastWar = -WarMemory;
    private int _chatterIndex;
    private int _lastBubble, _beforeInterrupt;
    private readonly WentHome _home; // de som har gett upp sedan han sade något om det senast
    private int _lastFight = -1;
    private int _lastCheck = -CheckInterval;

    private static readonly int WarningCount = Enum.GetValues<WarningKind>().Length;

    /// <summary>Uppdragets råd. De hör till pratet och tystnar med det.</summary>
    public IReadOnlyList<Lesson> Lessons { get; init; } = Array.Empty<Lesson>();
    private readonly List<int> _taught = new(); // råd som är sagda, och följda om det gick att följa dem
    private readonly List<int> _told = new(), _saidAt = new(); // hur många gånger ett råd har gällt, och när det senast sades
    private int _lesson = -1, _lessonSaid, _currentIndex = -1, _now;

    /// <summary>Rådet som väntar på att bli följt, eller null.</summary>
    public Lesson? Current { get; private set; }

    /// <summary>
    /// Det av Current som spelaren har något att göra åt, eller null. Gränssnittet har det i bubblan och pekar ut det som det handlar om.
    /// Soldater som redan är beställda är det inget att göra åt (Lesson.IsOnItsWay).
    /// </summary>
    public Lesson? Pointed => _onItsWay ? null : Current;
    private bool _onItsWay;

    /// <summary>Det som förklaras första gången det händer. Hör till pratet.</summary>
    public FirstTimes? Firsts { get; init; }

    /// <summary>Rådet i Current är sagt för sista gången och har stått en stund. Ringen är kvar, men bubblan kan vikas undan.</summary>
    public bool HasSaidEnough => Current is not null && Told(_currentIndex) >= TimesFor(Current) && _now - _lessonSaid >= LastWord;

    /// <summary>Pågår en strid på gården, eller är en på väg hit? Då sägs inget annat.</summary>
    public bool IsWar => _war;

    /// <summary>Pratet kan slås av. Varningarna kommer ändå.</summary>
    public bool Chatter { get; set; } = true;

    /// <summary>Råden och pratet väntar så länge det här är satt. Det gör telefonen, där det förra ska ha varit borta en stund. Varningarna kommer ändå.</summary>
    public bool HoldsBack { get; set; }

    public string Name => _lines.Name;

    /// <summary>Det han säger till den som frågar innan han har sagt något.</summary>
    public string Quiet => _lines.Quiet;

    public Advisor(AdvisorLines lines, byte player)
    {
        _lines = lines;
        _player = player;
        _lookout = new Lookout(player);
        _home = new WentHome(player);
        Array.Fill(_since, -1);
        Array.Fill(_subject, -1);
    }

    /// <summary>Är det en av raderna som bara är prat, och inte ett råd eller en varning?</summary>
    public bool IsChatter(string text)
    {
        foreach (var line in _lines.Chatter) if (line == text) return true;
        return false;
    }

    /// <summary>Gränssnittet har låtit honom säga något annat (hur striden gick). Råden och pratet väntar som om han hade sagt det själv.</summary>
    public void Interrupt(int tick) => (_beforeInterrupt, _lastBubble) = (_lastBubble, tick);

    /// <summary>Det andra blev aldrig sagt. Då räknas tystnaden från det som hördes sist: annars började de tre minuterna om för en rad som ingen fick.</summary>
    public void Withdraw(int tick)
    {
        if (_lastBubble == tick) _lastBubble = _beforeInterrupt;
    }

    /// <summary>Huset som varningen gäller, eller -1.</summary>
    public int SubjectOf(WarningKind kind) => kind == WarningKind.HouseWaits ? Standstill?.Look.Id ?? -1 : _subject[(int)kind];

    /// <summary>Det som ett bygge hänger på när varningen om det gäller, annars null.</summary>
    public Shortage? Shortage => Active.Contains(WarningKind.SiteWaits) ? _shortage : null;

    /// <summary>Vakten i snåret och vem som kan ta över, när varningen om det gäller, annars null.</summary>
    public TiredGuard? Guard => Active.Contains(WarningKind.GuardTired) ? _guard : null;

    /// <summary>Huset som står stilla och varför, när varningen om det gäller, annars null.</summary>
    public Standstill? Standstill => Active.Contains(WarningKind.HouseWaits) ? _standstill : null;

    /// <summary>Lägena som gäller just nu, viktigast först, oavsett om de har varnats för.</summary>
    public List<WarningKind> Active { get; } = new();

    /// <summary>Anropas efter varje tick, för händelserna finns bara då. Returnerar en ny replik eller null.</summary>
    public Remark? Update(GameState s)
    {
        int tick = s.TickCount;
        Firsts?.Read(s);
        _home.Read(s);
        // Den som är ute kan inte göra något åt det som är fel. Det gäller också den som bara lyssnar efter varningar (ljudet).
        if (_player < s.Players.Count && s.Players[_player].Defeated)
        {
            Active.Clear();
            return null;
        }
        if (tick - _lastCheck < CheckInterval) return null;
        _lastCheck = _now = tick;

        if (Current is { } given && (!Chatter || given.IsFollowed(s, _player) || given.IsPast(s, _player))) Current = null;
        _onItsWay = Current?.IsOnItsWay(s, _player) == true;

        var found = new (bool On, int Count, int Subject, int Extra)[WarningCount];
        Check(s, found);
        CheckWar(s, found);
        // Striden först. Det andra får vänta tills den är över, och börjar då om från början.
        if (_war)
            for (int k = (int)WarningKind.GearWithoutRecruits + 1; k < WarningCount; k++) found[k] = default;

        Active.Clear();
        Remark? fresh = null;
        for (int k = 0; k < WarningCount; k++)
        {
            var kind = (WarningKind)k;
            if (!found[k].On || (_subject[k] >= 0 && found[k].Subject != _subject[k]))
            {
                _since[k] = -1;
                _said[k] = false;
                _subject[k] = -1;
            }
            if (!found[k].On) continue;
            // Det var så länge sedan att det är något nytt, eller så är det ett annat hus.
            if (tick - _lastOn[k] > BubbleInterval || _spokenOf[k] != found[k].Subject) _times[k] = 0;
            _lastOn[k] = tick;
            if (_since[k] < 0)
            {
                _since[k] = tick;
                _subject[k] = found[k].Subject;
            }
            bool instant = kind is WarningKind.GaveUp or <= WarningKind.GearWithoutRecruits;
            // Huset som står stilla har redan stått en stund (StandstillWatch).
            if (!instant && kind != WarningKind.HouseWaits && tick - _since[k] < (kind == WarningKind.TradeWaits ? TradePatience : Grace)) continue;
            Active.Add(kind);
            // Ett läge som kommer och går är inte nytt varje gång.
            bool again = kind > WarningKind.GearWithoutRecruits && !instant && _spoken[k] > 0 && _spokenOf[k] == found[k].Subject && tick - _spoken[k] < BubbleInterval;
            // Under striden får samma sak sägas en gång till om inget har hänt.
            if (kind <= WarningKind.GearWithoutRecruits && !IsNews(kind)) _said[k] = _spoken[k] > 0 && tick - _spoken[k] < (_spokenOf[k] == found[k].Subject ? WarRepeat : HousePause);
            bool waits = kind is WarningKind.RecruitsReady or WarningKind.RecruitsWithoutGear or WarningKind.GearWithoutRecruits && tick - _newsSaid < NewsPause;
            // Att ett hus står brådskar inte: det som nyss sades får läsas först.
            waits |= kind is WarningKind.HouseWaits or WarningKind.TradeWaits && ((_lastBubble > 0 && tick - _lastBubble < LessonPause) || (_spoken[k] > 0 && tick - _spoken[k] < LessonRepeat));
            if (!_said[k] && fresh is null && !again && !waits && IsWorthSaying(kind))
            {
                _said[k] = true;
                fresh = Say(s, kind, found[k].Count, found[k].Subject, found[k].Extra);
            }
        }
        if (fresh is not null)
        {
            _lastBubble = tick;
            return fresh;
        }
        if (_war) return null;

        if (Chatter && !HoldsBack && (_lastBubble == 0 || tick - _lastBubble >= LessonPause) && Firsts?.Next() is { } first)
        {
            _lastBubble = tick;
            return new Remark(tick, first, null);
        }
        if (Chatter && Teach(s) is { } advice) return advice;

        if (tick - _lastBubble < BubbleInterval) return null;
        // Var tredje minut: det viktigaste som fortfarande gäller, annars prat om det är på.
        foreach (var kind in Active)
        {
            if (kind == WarningKind.GaveUp || !IsWorthSaying(kind)) continue;
            int k = (int)kind;
            _lastBubble = tick;
            return Say(s, kind, found[k].Count, found[k].Subject, found[k].Extra);
        }
        if (HoldsBack) return null;
        _lastBubble = tick;
        if (!Chatter || _lines.Chatter.Count == 0) return null;
        var text = _lines.Chatter[_chatterIndex++ % _lines.Chatter.Count];
        return new Remark(tick, text, null);
    }

    private static bool IsNews(WarningKind kind) => kind is WarningKind.ArmyComes or WarningKind.ArmyTakes or WarningKind.ArmyToThicket;

    /// <summary>Samma läge sägs högst två gånger, tills det har varit borta en stund. Den som ger upp är en ny varje gång, och en armé som kommer också.</summary>
    private bool IsWorthSaying(WarningKind kind) => kind == WarningKind.HouseWaits ? _still.MaySay(_standstill!.Lacks, _now) : kind == WarningKind.GaveUp || IsNews(kind) || _times[(int)kind] < MostTimes;

    /// <summary>Rådet som är på tur, när det är nytt eller har väntat länge nog på att bli gjort. Det sägs två gånger och sedan inte mer.</summary>
    private Remark? Teach(GameState s)
    {
        int tick = s.TickCount, next = -1, waiting = -1;
        for (int i = 0; i < Lessons.Count && next < 0; i++)
        {
            var l = Lessons[i];
            // Det som en gång är gjort behöver inte sägas igen, som när fällorna har slagit igen. Det gäller också den som
            // gjorde det innan rådgivaren hann säga något.
            if (!l.Once && !_taught.Contains(i) && (Told(i) > 0 || l.IsDue(s, _player)) && l.IsFollowed(s, _player)) _taught.Add(i);
            bool done = _taught.Contains(i) || (!l.Once && l.IsFollowed(s, _player));
            if (done || !l.IsDue(s, _player)) continue;
            if (waiting < 0) waiting = i;
            // Det som nyss sades får stå färdigt innan nästa tar vid.
            if (Told(i) < TimesFor(l) || (i == _lesson && tick - _lessonSaid < (l.TakePlace >= 0 || l.NextPlace ? OncePause : LessonRepeat))) next = i;
        }
        if (next < 0)
        {
            // Allt är sagt. Det första som inte är gjort är fortfarande inringat.
            if (waiting >= 0 && tick - _lessonSaid >= LastWord) (Current, _currentIndex) = (Lessons[waiting], waiting);
            return null;
        }
        // Också ett råd som sägs om väntar på det som nyss sades: en varning ska hinna läsas.
        bool fresh = next != _lesson;
        if (fresh ? _lastBubble > 0 && tick - _lastBubble < (_lesson >= 0 && Lessons[_lesson].Once && _lastBubble == _lessonSaid ? OncePause : LessonPause) : tick - _lessonSaid < LessonRepeat || tick - _lastBubble < LessonPause) return null;
        // Något annat som sägs emellan gör inte rådet nytt. Det gäller igen och räknas, men han säger det inte en gång till. Väntade det på
        // sin tur i stället kom nästa råd senare, och den låtsade nybörjaren förlorade oftare (docs/beslut.md, F49).
        bool heard = next < _saidAt.Count && tick - _saidAt[next] < LessonRepeat;
        if (HoldsBack && !heard) return null;
        (_lesson, _lessonSaid, _lastBubble) = (next, tick, tick);
        while (_told.Count <= next)
        {
            _told.Add(0);
            _saidAt.Add(-LessonRepeat);
        }
        _told[next]++;
        if (Lessons[next].Once) _taught.Add(next);
        else (Current, _currentIndex) = (Lessons[next], next);
        // Det som är beställt behöver ingen höra om. Han tiger då i stället för att gå vidare: när nästa råd kom tidigare i stället gick
        // virket till annat än räfsor, och den låtsade nybörjaren förlorade oftare (docs/beslut.md, Sjunde speltestet).
        _onItsWay = Lessons[next].IsOnItsWay(s, _player);
        if (_onItsWay || heard) return null;
        _saidAt[next] = tick;
        return new Remark(tick, Lessons[next].Text, null);
    }

    /// <summary>En plats går det att klara sig utan. Rådet om den sägs en gång och håller inte upp bygget.</summary>
    private static int TimesFor(Lesson lesson) => lesson.TakePlace >= 0 || lesson.NextPlace ? 1 : MostTimes;

    private int Told(int lesson) => lesson >= 0 && lesson < _told.Count ? _told[lesson] : 0;

    private static readonly string[] Words =
        { "inget", "en", "två", "tre", "fyra", "fem", "sex", "sju", "åtta", "nio", "tio", "elva", "tolv", "tretton", "fjorton", "femton", "sexton", "sjutton", "arton", "nitton", "tjugo" };

    internal static string Word(int n) => n >= 0 && n < Words.Length ? Words[n] : n.ToString();

    private Remark Say(GameState s, WarningKind kind, int count, int subject, int extra)
    {
        (_spoken[(int)kind], _spokenOf[(int)kind]) = (s.TickCount, subject);
        _times[(int)kind]++;
        if (kind == WarningKind.HouseWaits) return SayStandstill(s, _standstill!);
        if (kind == WarningKind.GaveUp) return SayWentHome(s);
        var options = kind switch
        {
            WarningKind.SiteWaits => _lines.Shortages[(int)_shortage!.Kind],
            WarningKind.GuardTired => _lines.Guards[_guard!.Rested > 0 ? 0 : 1],
            _ => _lines.Warnings[(int)kind],
        };
        // Små tal skrivs ut: "7 gav upp" är en tabell och inget en katt säger.
        string many = Word(count);
        var text = options[_lineIndex[(int)kind]++ % options.Length].Replace("{antal}", many)
            .Replace("{rekryter}", count == 1 ? "en rekryt" : $"{many} rekryter").Replace("{folk}", count == 1 ? "En av oss" : $"{many} av oss")
            .Replace("{man}", $"{many} man")
            .Replace("{burkar}", count == 1 ? "en burk" : $"{many} burkar")
            .Replace("{minuter}", count == 1 ? "en minut" : $"{many} minuter")
            .Replace("{utrustning}", extra >= 0 && extra < Words.Length ? Words[extra] : extra.ToString());
        if (_news is { Army: var army })
        {
            string force = Force(s, army);
            text = text.Replace("{vilka}", force).Replace("{Vilka}", char.ToUpperInvariant(force[0]) + force[1..]).Replace("{tid}", When(army.Seconds));
        }
        text = char.ToUpperInvariant(text[0]) + text[1..];
        if (subject >= 0) text = text.Replace("{byggnad}", s.Buildings[subject].Def.Name);
        if (extra >= 0 && kind == WarningKind.NoWorker)
            text = text.Replace("{yrke}", s.Data.Professions[extra].Name.ToLowerInvariant());
        if (extra >= 0 && kind is WarningKind.SchoolWaits or WarningKind.TradeWaits or WarningKind.NoTrader)
            text = text.Replace("{vara}", s.Data.Goods[extra].Name.ToLowerInvariant());
        if (kind == WarningKind.TradeWaits) text = text.Replace("{ravara}", s.Data.Goods[_payment].Name.ToLowerInvariant());
        if (extra >= 0 && kind == WarningKind.HandWork)
            text = text.Replace("{vara}", s.Data.Goods[extra].Name.ToLowerInvariant()).Replace("{hus}", MissingMaker(s, extra)!.Name);
        if (kind == WarningKind.SiteWaits)
            text = text.Replace("{vara}", s.Data.Goods[_shortage!.Good].Name.ToLowerInvariant()).Replace("{material}", s.Data.Goods[_shortage.Material].Name.ToLowerInvariant())
                .Replace("{kalla}", _shortage.Source?.Def.Name).Replace("{annat}", _shortage.Other?.Def.Name)
                .Replace("{yrke}", _shortage.House.Def.Worker is { } worker ? s.Data.Professions[s.Data.ProfessionIndex(worker)].Name.ToLowerInvariant() : null);
        if (IsNews(kind)) (_news, _newsSaid) = (null, s.TickCount);
        return new Remark(s.TickCount, text, kind);
    }

    /// <summary>"Bagaren och två bärare gav upp och gick hem, för magen var tom. Efter tre minuter i sängen är allt som vanligt igen."</summary>
    private Remark SayWentHome(GameState s)
    {
        int line = _lineIndex[(int)WarningKind.GaveUp]++, soldiers = _home.Soldiers(s.Data);
        string Line(int id) => _lines.GaveUp[id][line % _lines.GaveUp[id].Length];
        string text = Line(0);
        if (_home.AnyWorkers || soldiers > 0) text += " " + Line(soldiers == 0 ? 1 : _home.AnyWorkers ? 3 : 2);
        if (_home.AnyAnimals(s.Data)) text += " " + Line(4);
        string names = _home.Names(s, _lines.Companies);
        text = text.Replace("{vilka}", names).Replace("{Vilka}", char.ToUpperInvariant(names[0]) + names[1..])
            .Replace("{vila}", WentHome.Minutes(s.Data.Mood.RestTicks)).Replace("{rekryter}", soldiers == 1 ? "en rekryt" : $"{Word(soldiers)} rekryter");
        _home.Clear();
        return new Remark(s.TickCount, text, WarningKind.GaveUp);
    }

    /// <summary>"Bagarstugan står still utan ved. Vedboden väntar i sin tur på timmer. Skogshuggarkojan hinner inte med. Bygg en till."</summary>
    private Remark SayStandstill(GameState s, Standstill why)
    {
        _still.Said(why, s.TickCount);
        string Named(int good) => s.Data.Goods[good].Name.ToLowerInvariant();
        string text = _lines.Stops[_lineIndex[(int)WarningKind.HouseWaits]++ % _lines.Stops.Count];
        if (why.Stops != why.House) text += " " + _lines.StopLink;
        text += " " + (why.IsItsOwn ? _lines.StopItsOwn : _lines.StopCauses[(int)why.Kind]);
        if (why.WantsAnother) text += " " + (why.IsWorthBuildingFor ? _lines.StopAnother : _lines.StopAnotherForTrade);
        if (why.HelpsToPrioritize) text += " " + _lines.StopPriority;
        text = text.Replace("{hus}", why.House.Def.Name).Replace("{vara}", Named(why.Good)).Replace("{byggnad}", why.Stops.Def.Name).Replace("{ravara}", Named(why.Lacks))
            .Replace("{kalla}", why.Source?.Name).Replace("{en}", why.Source?.Name.EndsWith("et", StringComparison.Ordinal) == true ? "ett" : "en") // determinism-ok: texten är inte tillstånd
            .Replace("{plats}", why.At?.Def.Name).Replace("{annat}", why.Other?.Def.Name)
            .Replace("{yrke}", why.Source?.Worker is { } worker ? s.Data.Professions[s.Data.ProfessionIndex(worker)].Name.ToLowerInvariant() : null);
        return new Remark(s.TickCount, text, WarningKind.HouseWaits);
    }

    /// <summary>
    /// Är orsaken något att säga? Inte när ett råd snart ber om huset, när en annan varning redan säger det, eller när det inte går att göra.
    /// </summary>
    private bool IsWorthSaying(GameState s, Standstill why, bool school, bool busy)
    {
        // Medan ett råd i ett uppdrag väntar vet det bättre vad som ska göras härnäst.
        if (s.Mission is not null && Current is not null) return false;
        if (_shortage is { } shortage && shortage.Good == why.Lacks) return false;
        // Väntar eleverna på handeln säger TradeWaits det, och vad som hjälper.
        if (_tradeWaits && why.House.Def.IsTrade) return false;
        return why.Kind switch
        {
            StandstillKind.NotFetched => school && !busy && (_spoken[(int)WarningKind.CarriersBusy] == 0 || _now - _spoken[(int)WarningKind.CarriersBusy] >= BubbleInterval),
            // Finns ingen alls med yrket säger NoWorker det. Här är det den andra vedboden som ingen har tänkt på.
            StandstillKind.Unstaffed => school && HasProfession(s, why.Source!.Worker!),
            _ => !why.WantsHouse || (why.Source is { Buildable: true } source && s.IsUnlocked(_player, source) && !IsAdvised(s, source)),
        };
    }

    /// <summary>Ber något av råden om huset, och är det inte sagt färdigt än?</summary>
    private bool IsAdvised(GameState s, Data.BuildingDef house)
    {
        for (int i = 0; i < Lessons.Count; i++)
        {
            if (_taught.Contains(i) || Told(i) >= MostTimes) continue;
            foreach (var c in Lessons[i].Until)
                if (c.Kind == Campaign.ConditionKind.Placed && c.Index == house.Index && !s.Meets(_player, c)) return true;
        }
        return false;
    }

    /// <summary>"tjugo man och tio gäss".</summary>
    public static string Force(GameState s, Approach army)
    {
        string Number(int n) => n < Words.Length ? Words[n] : n.ToString();
        bool geese = false, other = false;
        foreach (int id in army.Groups)
        {
            var u = s.Data.Units[s.Groups[id].Unit];
            if (u.TakesHouses) continue;
            if (u.Timid) other = true;
            else geese = true;
        }
        string animals = army.Animals == 1 ? geese ? "en gås" : "en höna" : $"{Number(army.Animals)} {(geese && other ? "fåglar" : geese ? "gäss" : "höns")}";
        string men = $"{Number(army.Men)} man";
        return army.Animals == 0 ? men : army.Men == 0 ? animals : $"{men} och {animals}";
    }

    /// <summary>"om en minut", i hela stycken så att raden inte ändrar sig varje sekund.</summary>
    public static string When(int seconds) => seconds switch { <= 15 => "strax", <= 40 => "om en halv minut", <= 80 => "om en minut", _ => "om ett par minuter" };

    /// <summary>Samma rad om en armé, med tiden som den är nu. Den som har väntat en stund ska inte säga hur långt borta de var då.</summary>
    public static string Retimed(string text, int seconds)
    {
        foreach (int s in new[] { 100, 60, 30, 0 })
            if (text.Contains(When(s))) return text.Replace(When(s), When(seconds));
        return text;
    }

    /// <summary>
    /// Det som gäller striden: en armé på väg, husen som någon håller på att ta, och vad som väntar i logen. Rekryterna och
    /// räfsorna står där inne och syns inte, och ingen annan säger till när det är bråttom.
    /// </summary>
    private void CheckWar(GameState s, (bool On, int Count, int Subject, int Extra)[] found)
    {
        var coming = Lookout.Approaching(s, _player);
        if (_lookout.Update(s, coming) is { } fresh) (_news, _newsTick) = (fresh, s.TickCount);
        // Hann något annat före får varslet vänta en stund, men inte bli gammalt.
        else if (_news is not null && s.TickCount - _newsTick > LessonPause) _news = null;
        if (_news is { } news)
        {
            var kind = news.Army.House >= 0 ? WarningKind.ArmyTakes : news.Army.ToThicket ? WarningKind.ArmyToThicket : WarningKind.ArmyComes;
            found[(int)kind] = (true, news.Army.Count, news.Army.House, -1);
            // Varje varsel är nytt.
            _since[(int)kind] = -1;
            _said[(int)kind] = false;
        }
        Building? falls = null;
        foreach (var b in s.Buildings)
        {
            if (b.Owner != _player || b.IsTaken) continue;
            bool lost = b.CaptureTicks >= DoorTicks || (b.SiegeTicks >= DoorTicks && s.CanLoseToAnimals(b));
            if (lost && (falls is null || (b.Def.IsStorage && !falls.Def.IsStorage))) falls = b;
        }
        if (falls is not null) found[(int)WarningKind.HouseFalls] = (true, 1, falls.Id, -1);
        // Grannen håller snåret och har snart vunnit. Det gäller hela matchen, så det går före det mesta.
        // När tiden är ute hänger det på sylten, och då finns inga minuter kvar att räkna (ThicketWatch säger det).
        if (s.HasThicketVictory && s.ThicketHolder != Map.GameMap.NoOwner && s.AreEnemies(s.ThicketHolder, _player) && s.ThicketTicksLeft(s.ThicketHolder) is var left && left <= ThicketLate)
        {
            // Fattas det sylt är ingenting avgjort när tiden är ute, och då är det burkarna som räknas och inte minuterna.
            if (s.Data.Thicket!.Jars - s.JarsMade(s.ThicketHolder) is > 0 and var jars) found[(int)WarningKind.ThicketJam] = (true, jars, -1, -1);
            else if (left > 0) found[(int)WarningKind.ThicketFalls] = (true, (left + 60 * GameState.TicksPerSecond - 1) / (60 * GameState.TicksPerSecond), -1, -1);
        }
        // De som går till snåret i ett uppdrag är inte här än. Råden får fortsätta medan de går.
        if (coming.Exists(a => !a.ToThicket) || falls is not null || IsFighting(s)) _lastWar = s.TickCount;
        _war = s.TickCount - _lastWar < WarMemory;
        if (!_war) return;

        foreach (var b in s.Buildings)
        {
            if (b.Owner != _player || !b.Def.Barracks || b.Stage != BuildingStage.Done || b.IsTaken) continue;
            int recruits = s.RecruitsIn(b).Count, gear = 0, armed = 0;
            // Två enheter kan dela på en vara (den stickade mössan): det som har räknats till den ena finns inte kvar till den andra.
            var stock = new int[s.Data.Goods.Count];
            for (int g = 0; g < stock.Length; g++) stock[g] = b.InputCount(g);
            foreach (var u in s.Data.Units)
            {
                if (u.Recruits != 1 || u.Server || u.Gear.Length == 0 || !u.AllowedFor(s.Players[_player].Faction) || !s.IsUnlocked(_player, u)) continue;
                int sets = int.MaxValue;
                foreach (var a in u.Gear) sets = IntMath.Min(sets, stock[a.Good] / a.Count);
                foreach (var a in u.Gear) stock[a.Good] -= sets * a.Count;
                gear += sets;
                // En slangbella utan en enda kart är inget att utbilda en rekryt för.
                if (u.Ammo is null || stock[u.Ammo.Good] > 0) armed += sets;
            }
            // Den som redan har beställt något och väntar på det ska inte få höra "beställ". I uppdrag 6 var rekryterna tingade av tre
            // dörrvakter som väntade på lock, och den som följde rådet gav bort dem till räfsorna.
            int free = recruits;
            foreach (var order in b.Orders) free -= order.Count * s.Data.Units[order.Unit].Recruits;
            if (recruits >= 2 && free < 2) continue;
            // En ensam rekryt är inget att avbryta en strid för.
            if (recruits >= 2 && gear > 0) found[(int)WarningKind.RecruitsReady] = (true, recruits, b.Id, gear);
            else if (recruits >= 2) found[(int)WarningKind.RecruitsWithoutGear] = (true, recruits, b.Id, 0);
            // Är sängarna slut finns det ingen att utbilda. Det säger NoBeds.
            else if (armed >= 2 && recruits == 0 && s.Population(_player) < s.Beds(_player) && !AreRecruitsComing(s)) found[(int)WarningKind.GearWithoutRecruits] = (true, 0, b.Id, armed);
            else continue;
            break;
        }
    }

    /// <summary>Lärs någon rekryt upp, är på väg eller sover ut efter förra striden? Då är logen inte tom länge till, och det finns inget att göra åt det.</summary>
    private bool AreRecruitsComing(GameState s)
    {
        foreach (var p in s.People) if (p.Owner == _player && p.Role == PersonRole.Recruit) return true;
        foreach (var b in s.Buildings)
        {
            if (b.Owner != _player || b.IsTaken) continue;
            foreach (var q in b.TrainingQueue) if (q.Role == PersonRole.Recruit) return true;
        }
        return false;
    }

    /// <summary>Den som bara går förbi en dörr räknas inte. Så länge ska någon ha stått där.</summary>
    public const int DoorTicks = 6 * GameState.TicksPerSecond;

    /// <summary>
    /// Väntar råden om gården medan den här slåss? Det gör de för soldaterna ur logen och för gubben. Gubbens gäng slåss från första stund,
    /// tidigt och länge, och just då behöver den som är ny råden om gården.
    /// </summary>
    public static bool HoldsAdvice(UnitDef unit) => !unit.Gang;

    /// <summary>Slåss någon av våra som räknas (HoldsAdvice)? Den som är slagen räknas en stund efteråt av kärnan.</summary>
    private bool IsFighting(GameState s)
    {
        foreach (var p in s.People) if (p.Owner == _player && p.Role == PersonRole.Soldier && p.CombatTicks > 0 && p.Foe >= 0 && (p.Unit < 0 || HoldsAdvice(s.Data.Units[p.Unit]))) return true;
        return false;
    }

    /// <summary>Så många hus med fullt utlager, medan ingen bärare är ledig, innan rådgivaren säger att bärarna inte hinner.</summary>
    public const int BusyWhenFull = 3;

    /// <summary>
    /// Hus där något ligger och väntar på att bli hämtat tills utlagret är fullt eller nästan fullt. Att alla bärare har
    /// något att göra är som det ska vara; först när varorna blir liggande behövs det fler.
    /// </summary>
    private int FullOutputs(GameState s)
    {
        int full = 0;
        foreach (var b in s.Buildings)
        {
            if (b.Owner != _player || b.Stage != BuildingStage.Done || b.Def.IsStorage || b.IsTaken) continue;
            foreach (var r in b.Def.Recipes)
            {
                bool waiting = false;
                foreach (var a in r.Out)
                    if (b.OutputCount(a.Good) >= Building.StockLimit - 1) waiting = true;
                if (!waiting) continue;
                full++;
                break;
            }
        }
        return full;
    }

    private void Check(GameState s, (bool On, int Count, int Subject, int Extra)[] found)
    {
        var data = s.Data;
        var player = s.Players[_player];

        // Maten.
        int hungry = 0, starving = 0, carriers = 0, idleCarriers = 0;
        foreach (var p in s.People)
        {
            if (p.Owner != _player) continue;
            if (p.Role == PersonRole.Carrier)
            {
                carriers++;
                if (p.Job == PersonJob.Idle) idleCarriers++;
            }
            if (p.Job is PersonJob.Resting or PersonJob.ToHome) continue;
            // Gubben och djuren äter aldrig vid bordet, så deras humör säger inget om maten. Gränserna är andelar av fullt humör,
            // som i kärnan: en gås med 30 av 40 är inte hungrig.
            if (p.Unit >= 0 && data.Units[p.Unit] is { Hero: true } or { Recruits: 0 }) continue;
            int most = s.MaxMood(p);
            if (p.Mood * data.Mood.Max <= data.Mood.EatAt * most) hungry++;
            if (p.Mood * data.Mood.Max <= StarvingMood * most) starving++;
        }
        bool anyTable = false, anyFood = false;
        int coffee = 0, kaffe = Has(s, "kaffe");
        foreach (var b in s.Buildings)
        {
            if (b.Owner != _player || b.Stage != BuildingStage.Done) continue;
            if (b.Def.Table > 0)
            {
                anyTable = true;
                foreach (var f in data.Foods)
                    if (f.IsMeal && b.InputCount(f.Good) > 0) anyFood = true;
            }
            // Det som står färdigt i Lanthandeln är också vårt.
            if (kaffe >= 0 && !b.IsTaken) coffee += b.OutputCount(kaffe);
        }
        if (hungry > 0 && !anyTable) found[(int)WarningKind.NoTable] = (true, hungry, -1, -1);
        if (hungry > 0 && anyTable && !anyFood) found[(int)WarningKind.EmptyTable] = (true, hungry, -1, -1);
        if (starving > 0) found[(int)WarningKind.Starving] = (true, starving, -1, -1);

        // Den som har slagits har lågt humör en stund utan att vara hungrig.
        if (IsAttacked(s)) _lastFight = s.TickCount;
        if (HasJustFought(s)) found[(int)WarningKind.Starving] = default;

        // Någon gav upp sedan sist. Räknas som ett nytt läge varje gång. När fienden är på gården är det inte hungern.
        if (HasJustFought(s)) _home.Clear();
        if (_home.Count > 0 && (_spoken[(int)WarningKind.GaveUp] == 0 || s.TickCount - _spoken[(int)WarningKind.GaveUp] >= GaveUpPause))
        {
            _since[(int)WarningKind.GaveUp] = -1;
            _said[(int)WarningKind.GaveUp] = false;
            found[(int)WarningKind.GaveUp] = (true, _home.Count, -1, -1);
        }

        // Lördag och lite kaffe: lanthandeln är stängd i morgon. I ett uppdrag utan lanthandel finns inget att köpa.
        if (kaffe >= 0 && GameClock.Weekday(s.Clock) == 5 && coffee <= 2 && CanShop(s))
            found[(int)WarningKind.LowCoffeeSaturday] = (true, coffee, -1, -1);

        // En färdig byggnad som saknar arbetare, och ingen med yrket finns. Innan Lillstugan står går det inte att göra något åt
        // det, och då är det hon som ska byggas. Det säger råden.
        bool school = false;
        foreach (var b in s.Buildings) school |= b.Owner == _player && b.Def.School is not null && b.Stage == BuildingStage.Done;
        bool more = CanBuild(s, d => d.School is not null);
        foreach (var b in s.Buildings)
        {
            if (more && !school) break;
            if (b.Owner != _player || b.Stage != BuildingStage.Done || b.Def.Worker is null || b.HasWorker) continue;
            int profession = data.ProfessionIndex(b.Def.Worker);
            if (HasProfession(s, b.Def.Worker)) continue;
            found[(int)WarningKind.NoWorker] = (true, 1, b.Id, profession);
            break;
        }

        // Bärarna. I ett uppdrag utan Lillstuga går det inte att få fler, och då är det inget att säga.
        if (more && carriers == 0) found[(int)WarningKind.NoCarriers] = (true, 0, -1, -1);
        // Medan ett råd i ett uppdrag väntar vet det bättre vad som ska göras härnäst.
        else if (more && school && Current is null && idleCarriers == 0 && FullOutputs(s) >= BusyWhenFull) found[(int)WarningKind.CarriersBusy] = (true, carriers, -1, -1);

        // Förråden och sängarna. Ett fullt förråd gör inget så länge det finns plats i ett annat.
        int full = -1;
        bool room = false;
        foreach (var b in s.Buildings)
        {
            if (b.Owner != _player || b.Stage != BuildingStage.Done || !b.Def.IsStorage) continue;
            if (b.StoredTotal < b.Def.Storage) room = true;
            else if (full < 0) full = b.Id;
        }
        if (full >= 0 && !room && CanBuild(s, d => d.IsStorage)) found[(int)WarningKind.StorageFull] = (true, 1, full, -1);
        // Sängarna spelar roll först när någon står i kö i Lillstugan.
        bool queued = false;
        foreach (var b in s.Buildings)
            if (b.Owner == _player && b.TrainingQueue.Count > 0) queued = true;
        if (queued && s.Population(_player) >= s.Beds(_player)) found[(int)WarningKind.NoBeds] = (true, 0, -1, -1);
        // Är Lanthandeln stängd i uppdraget hjälper ingen handlare. Då finns ett råd om vad som gäller i stället.
        else if (s.Mission is not { TradeClosed: true } && WaitingSchool(s, IsComing) is { School: >= 0 } waits) found[(int)(s.HasTrader(_player) ? WarningKind.SchoolWaits : WarningKind.NoTrader)] = (true, 1, waits.School, waits.Good);
        // Bytet är valt, men handlaren har inget att betala med.
        else if (s.Mission is not { TradeClosed: true } && WaitingSchool(s, (now, good) => Unpaid(now, good) is null) is { School: >= 0, Good: var bought } && Unpaid(s, bought) is { } unpaid)
            (found[(int)WarningKind.TradeWaits], _payment) = ((true, 1, unpaid.Taker.Id, bought), unpaid.Pay);

        // Vakten i snåret håller på att bli trött. Datorn byter av sin, och här säger ingen annan det.
        _guard = TiredGuard.Of(s, _player);
        if (_guard is { } guard) found[(int)WarningKind.GuardTired] = (true, guard.Rested, -1, -1);

        // Det som är instängt av hus och murar. Det går att bygga så, och då ska det sägas.
        var shut = s.ShutIn(_player);
        if (shut.Kind == EnclosureKind.House) found[(int)WarningKind.ShutInHouse] = (true, 1, shut.Building, -1);
        if (shut.Kind == EnclosureKind.People) found[(int)WarningKind.ShutInPeople] = (true, shut.People, -1, -1);
        if (shut.Kind == EnclosureKind.Farm) found[(int)WarningKind.ShutInFarm] = (true, 1, -1, -1);

        // Hantlangarna gör materialet för hand, och huset som skulle göra det är inte ens påtänkt.
        if (s.MissingMaterial(_player) is >= 0 and var material && MissingMaker(s, material) is not null)
            found[(int)WarningKind.HandWork] = (true, 1, -1, material);

        // Ett bygge som väntar fast alla hus i kedjan finns. Då är det något längre bak som står still.
        _shortage = _chain.Update(s, _player, SitePatience);
        // Hinner bärarna inte med behövs det fler, och de kommer ur Lillstugan. Säger CarriersBusy det redan räcker det.
        if (_shortage is { Kind: ShortageKind.NotFetched } && (!more || !school || found[(int)WarningKind.CarriersBusy].On)) _shortage = null;
        // Ett hus till behöver en arbetare till, och hen kommer också därifrån. Innan dess kostar huset bara brädor.
        if (_shortage is { Kind: ShortageKind.Overloaded } && !school) _shortage = null;
        if (_shortage is { } shortage) found[(int)WarningKind.SiteWaits] = (true, 1, shortage.House.Id, -1);

        // Ett hus som står stilla för att en vara är slut. Det räknas per vara: två kök utan ved är samma fel.
        bool busy = found[(int)WarningKind.CarriersBusy].On;
        _tradeWaits = found[(int)WarningKind.TradeWaits].On;
        _standstill = _still.Update(s, _player, why => IsWorthSaying(s, why, more && school, busy));
        if (_standstill is { } still) found[(int)WarningKind.HouseWaits] = (true, 1, still.Lacks, -1);
    }

    /// <summary>Huset som gör varan och som gården varken har eller har ställt ut, eller det som gör råvaran till den. Null om alla är på väg.</summary>
    private Data.BuildingDef? MissingMaker(GameState s, int good, int depth = 3)
    {
        if (depth == 0) return null;
        foreach (var d in s.Data.Buildings)
        {
            if (!d.Buildable || d.IsTrade || !d.AllowedFor(s.Players[_player].Faction) || !s.IsUnlocked(_player, d)) continue;
            foreach (var r in d.Recipes)
            {
                bool makes = false;
                foreach (var a in r.Out) if (a.Good == good) makes = true;
                if (!makes) continue;
                bool mine = false;
                foreach (var b in s.Buildings) if (b.Owner == _player && b.Def == d && b.Stage != BuildingStage.Ruined) mine = true;
                if (!mine) return d;
                foreach (var a in r.In)
                    if (MissingMaker(s, a.Good, depth - 1) is { } maker) return maker;
            }
        }
        return null;
    }

    /// <summary>
    /// Lillstugan har någon i kön men saknar kaffe eller verktyg, förråden är tomma på det, och ingen handlar med det.
    /// Den som köper det ena och glömmer det andra står annars still utan att förstå varför.
    /// </summary>
    private (int School, int Good) WaitingSchool(GameState s, Func<GameState, int, bool> isComing)
    {
        foreach (var b in s.Buildings)
        {
            if (b.Owner != _player || b.Stage != BuildingStage.Done || b.Def.School is not { } school) continue;
            // De som inget saknar går före den som väntar på ett verktyg. Hen behöver det ändå.
            for (int i = b.Training >= 0 ? 1 : 0; i < b.TrainingQueue.Count; i++)
                if (b.TrainingQueue[i].Tool is >= 0 and var tool && b.InputCount(tool) == 0 && !isComing(s, tool)) return (b.Id, tool);
            if (b.Training >= 0 || b.TrainingQueue.Count == 0) continue;
            bool paid = false;
            foreach (var pay in school.Pay)
            {
                bool all = true;
                foreach (var a in pay) if (b.InputCount(a.Good) < a.Count && !isComing(s, a.Good)) all = false;
                if (all) paid = true;
            }
            if (!paid) return (b.Id, school.Pay[0][0].Good);
        }
        return (-1, -1);
    }

    /// <summary>Finns varan i ett förråd eller färdig i ett hus, eller är den vald i Lanthandeln?</summary>
    private bool IsComing(GameState s, int good)
    {
        foreach (var b in s.Buildings)
        {
            if (b.Owner != _player || b.Stage != BuildingStage.Done || b.IsTaken) continue;
            if (b.OutputCount(good) > 0) return true;
            if (b.Def.IsTrade && b.WorkerId >= 0 && s.Buys(b, good)) return true;
        }
        return false;
    }

    /// <summary>
    /// Varan ska köpas, men det handlaren betalar med är slut så när som på det han lämnar åt de andra husen. Taker är ett av dem: spärras
    /// det där en stund räcker det till handeln. Hellre ett som inte lagar mat. Null när varan finns eller när bytet går.
    /// </summary>
    private (int Pay, Building Taker)? Unpaid(GameState s, int good)
    {
        (int Pay, Building Taker)? found = null;
        foreach (var shop in s.Buildings)
        {
            if (shop.Owner != _player || shop.Stage != BuildingStage.Done || shop.IsTaken) continue;
            if (shop.OutputCount(good) > 0) return null;
            if (!shop.Def.IsTrade || shop.WorkerId < 0 || !s.Buys(shop, good)) continue;
            if (shop.Def.ClosedSundays && GameClock.IsSunday(s.Clock)) return null;
            for (int i = 0; i < shop.Def.Recipes.Length; i++)
            {
                var r = shop.Def.Recipes[i];
                if (r.Out[0].Good != good || !r.AllowedFor(s.Players[_player].Faction) || !s.IsSold(_player, r) || (!shop.TradesInTurn && i != shop.SelectedRecipe)) continue;
                if (shop.CurrentRecipe == i || s.TimesPaid(shop, i) > 0) return null;
                foreach (var b in s.Buildings)
                    if (!shop.IsBlocked(r.In[0].Good) && s.LeavesFor(shop, b, r.In[0].Good) && (found is null || (MakesFood(s, found.Value.Taker) && !MakesFood(s, b)))) found = (r.In[0].Good, b);
            }
        }
        return found;
    }

    private static bool MakesFood(GameState s, Building b)
    {
        foreach (var r in b.Def.Recipes)
            foreach (var f in s.Data.Foods)
                if (f.IsMeal && r.Out[0].Good == f.Good) return true;
        return false;
    }

    /// <summary>Finns ett sådant hus på gården, eller går det att bygga ett?</summary>
    private bool CanBuild(GameState s, Func<Data.BuildingDef, bool> wanted)
    {
        foreach (var b in s.Buildings)
            if (b.Owner == _player && b.Def.Buildable && wanted(b.Def)) return true;
        foreach (var d in s.Data.Buildings)
            if (d.Buildable && wanted(d) && d.AllowedFor(s.Players[_player].Faction) && s.IsUnlocked(_player, d)) return true;
        return false;
    }

    private bool HasJustFought(GameState s) => _lastFight >= 0 && s.TickCount - _lastFight < FightMemory;

    /// <summary>Slåss någon med oss just nu, var som helst? Två grannar som slåss med varandra räknas inte.</summary>
    private bool IsAttacked(GameState s)
    {
        foreach (var p in s.People)
        {
            if (p.Role != PersonRole.Soldier || (p.Foe < 0 && p.CombatTicks == 0)) continue;
            if (p.Owner == _player) return true;
            if (p.Foe < 0) continue;
            foreach (var q in s.People)
                if (q.Id == p.Foe && q.Owner == _player) return true;
        }
        return false;
    }

    /// <summary>Går det att handla? Inte i ett uppdrag där lanthandeln är låst eller stängd.</summary>
    private bool CanShop(GameState s)
    {
        if (s.Mission is not { } mission) return true;
        if (mission.TradeClosed) return false;
        foreach (var d in s.Data.Buildings)
            if (d.IsTrade && s.IsUnlocked(_player, d)) return true;
        return false;
    }

    private bool HasProfession(GameState s, string profession)
    {
        foreach (var p in s.People)
            if (p.Owner == _player && p.Profession == profession) return true;
        // En i utbildning räknas också.
        foreach (var b in s.Buildings)
        {
            if (b.Owner != _player) continue;
            foreach (var q in b.TrainingQueue)
                if (q.Id == profession) return true;
        }
        return false;
    }

    private static int Has(GameState s, string good)
    {
        foreach (var g in s.Data.Goods) if (g.Id == good) return g.Index;
        return -1;
    }
}
