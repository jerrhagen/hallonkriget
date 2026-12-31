using System;
using System.Collections.Generic;
using System.Linq;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Data;

namespace Hallonkriget.Game.Ui;

/// <summary>
/// En rad som dagboken kan skriva. Tick är när det hände, eller null för det som gäller hela matchen. Write skriver den på en sida där
/// något kan stå redan, och Text är raden som den ser ut ensam.
/// </summary>
public sealed record DiaryLine(int Weight, int? Tick, bool IsWar, Func<DiaryWriter.Page, string> Write, string Text);

/// <summary>
/// Skriver dagboken efter en match, i Sixtens eller Majors röst (data/dagboken.json), av det som MatchMemory minns.
/// En rad finns bara om det den säger har hänt. De tyngsta väljs, högst tre om kriget så att gården får vara med,
/// och skrivs i den ordning det hände. Det raden före har sagt sägs inte igen: dagen, platsen och vilka det var (Page).
///
/// Utan Godot, så att den provas av sim.tests (Diary).
/// </summary>
public sealed class DiaryWriter
{
    public const int MostLines = 5, MostWar = 3;

    /// <summary>Så många ska en strid vara för att få en egen rad, och för att kallas det stora slaget: på båda sidor ihop, och på den minsta av dem.</summary>
    private const int SmallFight = 6, BigBattle = 16, BigSide = 5;

    /// <summary>Så länge ska ett hus ha stått klart innan det går att säga att det aldrig användes.</summary>
    private const int UnusedTicks = 6 * 60 * GameState.TicksPerSecond;

    /// <summary>Så länge ska kriget ha varat innan det är värt att nämna att ingen loge byggdes, och så många är ovanligt många hönshus och klick.</summary>
    public const int LongWar = 45 * 60 * GameState.TicksPerSecond;
    private const int ManyHenHouses = 10, ManyPokes = 100;

    private static readonly string[] Days = { "måndag", "tisdag", "onsdag", "torsdag", "fredag", "lördag", "söndag" };
    private static readonly string[] Weeks = { "", "andra ", "tredje ", "fjärde ", "femte ", "sjätte " };

    private readonly GameState _state;
    private readonly MatchMemory _memory;
    private readonly NarratorLines _voice, _narrator;
    private readonly int _winner;
    private readonly bool _human;
    private readonly Battle? _biggest;

    /// <summary>Väljer mellan rader som säger samma sak. Hur länge matchen varade är slump nog, och samma match ger samma dagbok.</summary>
    private readonly int _pick;

    /// <summary>Olika för olika rader, så att det inte alltid är samma som följs åt.</summary>
    private int Pick(string key) => (_pick >> key.Length % 4) + key.Length;
    private readonly Player _me;

    /// <summary>Vann vi, eller laget vi var med i?</summary>
    private bool Won => _winner >= 0 && !_state.AreEnemies(_winner, _me.Id);

    /// <param name="winner">Vinnaren, eller -1 när bara den egna gården är ute.</param>
    /// <param name="human">Spelades det mot andra människor?</param>
    public DiaryWriter(GameState state, MatchMemory memory, string voices, NarratorLines narrator, int winner, bool human)
    {
        (_state, _memory, _narrator, _winner, _human) = (state, memory, narrator, winner, human);
        _me = state.Players[memory.Me];
        _pick = (memory.OverAt >= 0 ? memory.OverAt : state.TickCount) / GameState.TicksPerSecond;
        _voice = NarratorLines.Parse(voices, _me.Faction == Faction.Torpet ? "sixten" : "major");
        // Den som gick ensam är något att berätta om bara när ingenting större hände.
        _biggest = memory.Battles.Where(b => b.Ours > 0 && b.Theirs > 0 && b.Ours + b.Theirs >= SmallFight)
            .OrderBy(b => Math.Min(b.Ours, b.Theirs) == 1).ThenByDescending(b => b.Ours + b.Theirs).ThenBy(b => b.Tick).FirstOrDefault();
    }

    public string Title => _voice.Say("titel", 0);

    /// <summary>Hur det gick, med egna ord mot datorn, mot människor, med många gårdar och för den som är ute.</summary>
    public string Verdict
    {
        get
        {
            if (_winner < 0) return _voice.Say("ute", 0);
            string how = Won ? "vinst" : "forlust";
            return _voice.Say(how + (_state.Players.Count > 2 ? "_flera" : _human ? "_manniska" : ""), Pick(how));
        }
    }

    public string Length()
    {
        int over = _memory.OverAt >= 0 ? _memory.OverAt : _state.TickCount;
        int tick = _winner < 0 && _me.Defeated ? _me.DefeatedAt : over, minutes = tick / (60 * GameState.TicksPerSecond);
        return _voice.Say(_winner < 0 ? "langd_ute" : "langd", 0, ("langd", LengthOf(tick)), ("minuter", minutes == 1 ? "en minut" : $"{minutes} minuter"));
    }

    /// <summary>Hur länge det varade i spelets dagar: "en vecka och tre dagar".</summary>
    public static string LengthOf(int tick)
    {
        int days = Math.Max(1, GameClock.Day(tick)), weeks = days / 7;
        days %= 7;
        string w = weeks == 0 ? "" : weeks == 1 ? "en vecka" : $"{NarratorLines.Word(weeks)} veckor";
        string d = days == 0 ? "" : days == 1 ? "en dag" : $"{NarratorLines.Word(days)} dagar";
        return w != "" && d != "" ? $"{w} och {d}" : w + d;
    }

    /// <summary>Vem som åt flest pannkakor, eller "" när ingen åt några eller det inte finns någon att jämföra med.</summary>
    public string Moral()
    {
        int cakes = _state.Data.GoodIndex("pannkakor"), ours = _me.Eaten[cakes];
        int theirs = _state.Players.Where(p => p.Id != _me.Id).Select(p => p.Eaten[cakes]).DefaultIfEmpty(-1).Max();
        if (theirs < 0 || ours == 0 && theirs == 0) return "";
        return _voice.Say(ours > theirs ? "moral_vi" : ours < theirs ? Won ? "moral_de_vinst" : "moral_de" : "moral_lika", 0);
    }

    /// <summary>Raderna som ska stå på sidan, i den ordning det hände. rows räknar hur många rader en text tar av de room som finns.</summary>
    public List<string> Choose(Func<string, int> rows, int room)
    {
        var chosen = new List<DiaryLine>();
        foreach (var line in Everything().OrderByDescending(l => l.Weight))
        {
            if (chosen.Count == MostLines || line.IsWar && chosen.Count(l => l.IsWar) == MostWar) continue;
            // Vad en rad behöver säga beror på dem som står före den, så hela sidan skrivs och mäts.
            chosen.Add(line);
            if (Written(chosen).Sum(rows) > room) chosen.RemoveAt(chosen.Count - 1);
        }
        return Written(chosen);
    }

    private List<string> Written(List<DiaryLine> lines)
    {
        var page = NewPage();
        return lines.OrderBy(l => l.Tick ?? int.MaxValue).ThenByDescending(l => l.Weight).Select(l => l.Write(page)).ToList();
    }

    private Page NewPage() => new(_voice, _state.Clock, _state.ClockStart);

    /// <summary>Allt som går att säga om matchen, sant och utan urval.</summary>
    public List<DiaryLine> Everything()
    {
        var all = new List<DiaryLine>();
        void Add(int weight, int? tick, bool war, Func<Page, string> write)
        {
            if (write(NewPage()) is { Length: > 0 } text) all.Add(new DiaryLine(weight, tick, war, write, text));
        }
        Houses(Add);
        Battles(Add);
        Farm((weight, tick, war, text) => Add(weight, tick, war, _ => text), Add);
        return all;
    }

    // ---- Kriget ----

    private void Houses(Action<int, int?, bool, Func<Page, string>> add)
    {
        var ours = _memory.Taken.Where(t => t.By == _me.Id && t.Owner != _me.Id).ToList();
        var theirs = _memory.Taken.Where(t => t.Owner == _me.Id).ToList();

        // Vid hallonsnåret togs inget sista hus.
        if (_state.WonAtThicket)
        {
            int over = _memory.OverAt >= 0 ? _memory.OverAt : _state.TickCount;
            add(100, over, true, p => _voice.Say(Won ? "snaret_vi" : "snaret_de", over / GameState.TicksPerSecond, When(p, over)));
        }

        // Det som avgjorde det. Med fler än två gårdar är det bara vårt eget fall som säkert är vårt.
        int loser = !Won ? _me.Id : _state.Players.Count == 2 ? 1 - _me.Id : -1;
        var blow = loser >= 0 && _state.Players[loser].Defeated ? _memory.BlowTo(loser) : null;
        string side = loser == _me.Id ? "de" : "vi";
        if (blow is { House: { } last }) add(100, last.Tick, true, p => Capture(p, "sista_" + side, last));
        // Var det gubben som stod ensam säger raden om striden det redan.
        else if (blow is not null && !IsLastStand(_biggest)) add(96, blow.Tick, true, p => _voice.Say("sista_man_" + side, 0, When(p, blow.Tick), ("vem", _narrator.Units(_state, blow.Unit, 1, blow.Loser))));

        void First(List<HouseTaken> list, string key, int weight)
        {
            if (list.Count == 0) return;
            if (list[0] != blow?.House) add(weight, list[0].Tick, true, p => Capture(p, key, list[0]));
        }
        First(ours, "vi_tog", Won ? 92 : 94);
        First(theirs, "de_tog", Won ? 86 : 88);
        if (_memory.FirstRetaken is { } back) add(74, back.Tick, true, p => _voice.Say("ater", 0, ("hus", NarratorLines.Small(back.Name)), When(p, back.Tick)));

        // Samma hus kan ha tagits flera gånger, men är fortfarande ett hus.
        int Different(List<HouseTaken> list) => list.Select(t => t.Building).Distinct().Count();
        if (Different(ours) > 3) add(62, null, true, _ => _voice.Count("manga_vi", Different(ours)));
        if (Different(theirs) > 3) add(60, null, true, _ => _voice.Count("manga_de", Different(theirs)));
        if (_memory.Battles.Count == 0) add(90, null, true, _ => _voice.Say(ours.Count + theirs.Count == 0 ? "ingen_strid" : "inget_motstand", 0));
    }

    private string Capture(Page page, string key, HouseTaken t) => _voice.Say(key, t.Tick / GameState.TicksPerSecond, ("hus", NarratorLines.Small(t.Name)),
        ("vilka", page.HasNamed(t.By, t.Unit) ? t.By == _me.Id ? "vi" : "de" : _narrator.Units(_state, t.Unit, t.Count, t.By)), When(page, t.Tick));

    private void Battles(Action<int, int?, bool, Func<Page, string>> add)
    {
        if (_biggest is { } big) add(IsLastStand(big) ? 100 : 98, big.Tick, true, p => Fight(p, big));
        if (_memory.Battles.FirstOrDefault() is not { } first || first == _biggest) return;
        if (first.Ours == 0 && first.OurPeople.Count > 0) add(76, first.Tick, true, p => _voice.Say("jagade", 0, When(p, first.Tick), Where(p, first)));
        if (first.Ours == 0 || first.Theirs == 0) return;
        string we = NarratorLines.UnitName(_state, first.OurUnit, _me.Id), they = NarratorLines.UnitName(_state, first.TheirUnit, first.Foe);
        add(80, first.Tick, true, p => _voice.Say(we == they ? "forsta_samma" : "forsta", 0, When(p, first.Tick), Where(p, first), ("vi", we), ("de", they)));
    }

    /// <summary>Den största striden: det stora slaget, ett bråk, eller den som stod ensam mot många. Den som är ensam nämns, och räknas inte en gång till.</summary>
    private string Fight(Page page, Battle b)
    {
        bool lone = b.Ours == 1 && GoesHome(b.OurUnit), loneFoe = !lone && b.Theirs == 1;
        string key = lone ? "ensam_vi" : loneFoe ? "ensam_de" : Math.Min(b.Ours, b.Theirs) >= BigSide && b.Ours + b.Theirs >= BigBattle ? "storsta" : "mindre";
        var after = new List<string>();
        void Say(string line) => after.Add(_voice.Say(line, 0, Homeward(b)));
        // Tog matchen slut mitt i striden vet ingen vem som hade hållit platsen.
        string held = b.EndedAt < 0 ? "" : BattleReport.Holder(b);
        if (lone)
        {
            if (b.TheirsHome > 0) Say("ensam_hem.nog_de");
            if (b.OursHome > 0) Say(IsLastStand(b) ? "ensam_hem.vi_sista" : "ensam_hem.vi");
            else Say(held == "vi" ? "ensam_platsen.vi" : "storsta_platsen." + held);
        }
        else if (loneFoe)
        {
            if (b.OursHome > 0) Say("ensam_hem.nog_vi");
            Say(b.TheirsHome > 0 ? "ensam_hem.de" : "storsta_platsen." + held);
        }
        else
        {
            // Den som håller platsen kan ha gått hem, ätit och kommit tillbaka.
            bool allOfUs = b.OursHome >= b.Ours && b.End is not (BattleEnd.Ours or BattleEnd.Both), allOfThem = b.TheirsHome >= b.Theirs && b.End is not (BattleEnd.Theirs or BattleEnd.Both);
            if (b.OursHome + b.TheirsHome > 0) Say("storsta_hem." + (allOfUs ? allOfThem ? "alla" : "alla_vi" : allOfThem ? "alla_de" : "nagra"));
            Say("storsta_platsen." + held);
        }
        return _voice.Say(key, b.Tick / GameState.TicksPerSecond, When(page, b.Tick), Where(page, b),
            ("vi", lone ? _narrator.Units(_state, b.OurUnit, 1, _me.Id) : InWords(b.Ours)), ("de", loneFoe ? _narrator.Units(_state, b.TheirUnit, 1, b.Foe) : InWords(b.Theirs)),
            ("vi_siffror", b.Ours.ToString()), ("de_siffror", b.Theirs.ToString()), ("hem", string.Join(" ", after.Where(t => t != "")))).TrimEnd();
    }

    private static (string, string)[] Homeward(Battle b) => new[]
    {
        ("hem_vi", b.OursHome == 0 ? "ingen" : InWords(b.OursHome)), ("hem_de", b.TheirsHome == 0 ? "ingen" : InWords(b.TheirsHome)),
        ("hem_vi_siffror", b.OursHome == 0 ? "ingen" : b.OursHome.ToString()), ("hem_de_siffror", b.TheirsHome == 0 ? "ingen" : b.TheirsHome.ToString()),
    };

    /// <summary>Djuren springer sin väg och kommer inte tillbaka. De andra går hem.</summary>
    private bool GoesHome(int unit) => unit >= 0 && _state.Data.Units[unit] is { } u && (u.Household || u.Recruits > 0);

    /// <summary>Stod en ensam av oss kvar till sist, och var det i den striden allt tog slut?</summary>
    private bool IsLastStand(Battle? b) => b is { Ours: 1, OursHome: > 0 } && GoesHome(b.OurUnit) && !Won && _me.Defeated
        && _memory.BlowTo(_me.Id) is { House: null } blow && blow.Tick >= b.Tick && (b.EndedAt < 0 || blow.Tick <= b.EndedAt);

    private static readonly string[] Tens = { "tjugo", "trettio", "fyrtio", "femtio", "sextio", "sjuttio", "åttio", "nittio" };

    /// <summary>"tjugotvå": i en mening där den andra siffran är arton ska båda vara ord.</summary>
    private static string InWords(int n) => n is <= 20 or >= 100 ? NarratorLines.Word(n) : Tens[n / 10 - 2] + (n % 10 == 0 ? "" : n % 10 == 1 ? "en" : NarratorLines.Word(n % 10));

    // ---- Gården ----

    private void Farm(Action<int, int?, bool, string> add, Action<int, int?, bool, Func<Page, string>> addAt)
    {
        var data = _state.Data;
        if (_memory.ElkAt is { } elk) addAt(78, elk, false, p => _voice.Say("alg", 0, When(p, elk)));
        // På ett slagfält finns ingen gård att skriva om. Då står det hur många de var från början.
        if (_state.IsBattlefield)
        {
            var (ours, theirs) = (LinedUp(p => !_state.AreEnemies(p.Id, _me.Id)), LinedUp(p => _state.AreEnemies(p.Id, _me.Id)));
            addAt(90, 0, false, p => _voice.Say("uppstallning", 0, When(p, 0), ("vi", InWords(ours)), ("de", InWords(theirs)), ("vi_siffror", ours.ToString()), ("de_siffror", theirs.ToString())));
            return;
        }
        // Det som nästan alltid finns att säga turas om, så att två matcher inte får samma sida.
        int Turn(int line) => (_pick / 3 + line * 5) % 13;
        if (_memory.DryBreaks > 0) add(62 + Math.Min(8, 2 * _memory.DryBreaks), null, false, _voice.Count("utan_kaffe", _memory.DryBreaks, Pick("kaffe")));
        if (_memory.Trapped > 0) add(63, null, false, _voice.Count("fallor", _memory.Trapped, Pick("fallor")));
        if (Unused() is { } unused) add(46 + Turn(0), null, false, unused);
        if (_memory.MostOftenHome is { Times: >= 2 } sleepy && data.Professions.FirstOrDefault(p => p.Id == sleepy.Profession) is { } profession)
            add(40 + 4 * Math.Min(5, sleepy.Times), null, false, _voice.Count("hem_ofta", sleepy.Times, Pick("hem"), ("yrke", NarratorLines.Small(profession.Name))));
        // Avgjordes det i snåret har sidan redan handlat om hallonen.
        if (_me.Produced[data.GoodIndex("hallon")] is > 0 and var berries) add(_state.WonAtThicket ? 30 : 46 + Turn(1), null, false, _voice.Count("hallon", berries, Pick("hallon")));

        // Det udda (docs/gomt.md).
        int Standing(Func<BuildingDef, bool> kind) => _state.Buildings.Count(b => b.Owner == _me.Id && b.Stage == BuildingStage.Done && !b.Demolished && kind(b.Def));
        if (_memory.Pokes >= ManyPokes) add(84, null, false, _voice.Count("klickad", _memory.Pokes));
        if (Standing(d => d.Id == "honshuset") is >= ManyHenHouses and var hens) add(82, null, false, _voice.Count("honshus", hens));
        if (_state.Mission is null && _state.TickCount >= LongWar && Standing(d => d.Barracks) == 0 && data.Buildings.All(d => !d.Barracks || _memory.BuiltAt(d.Index) < 0)) add(66, null, false, _voice.Say("ingen_loge", 0));

        // Kaffet dricks, och räknas för sig.
        var most = data.Foods.Where(f => data.Goods[f.Good].Id is not ("kaffe" or "surrogatkaffe")).OrderByDescending(f => _me.Eaten[f.Good]).FirstOrDefault();
        if (most is not null && _me.Eaten[most.Good] >= 5) add(42 + Turn(2), null, false, _voice.Count("mest_atet", _me.Eaten[most.Good], Pick("mest_atet"), ("mat", NarratorLines.Small(data.Goods[most.Good].Name))));
        if (_memory.FirstSoldier is { } soldier) addAt(30, soldier.Tick, false, p => _voice.Say("forsta_soldaten", 0, When(p, soldier.Tick)));
        if (_memory.FirstHouse is null) add(52, null, false, _voice.Say("inget_byggt", 0));
        if (_memory.FirstHouse is { } house) addAt(28, house.Tick, false, p => _voice.Say("forsta_huset", 0, ("hus", NarratorLines.Small(house.Name)), When(p, house.Tick)));
    }

    /// <summary>Så många som stod uppställda på slagfältet: de som är kvar och de som har gått hem.</summary>
    private int LinedUp(Func<Player, bool> whose) => _state.Players.Where(whose).Sum(p => p.SoldiersLost + _state.FightersLeft(p.Id));

    /// <summary>Det dyraste vi skaffade och aldrig använde: en enhet som aldrig slog, eller ett hus där inget gjordes.</summary>
    private string? Unused()
    {
        var data = _state.Data;
        // En maskin är värd mer än ett hus: den är gjord av det husen gör.
        var machine = data.Units.Where(u => _me.Equipped[u.Index] > 0 && u.GroupMax == 1 && !u.Hero && !_memory.HasFought(u.Index)).MaxBy(u => u.Attack);
        if (machine is not null) return _voice.Say("oanvand_enhet", 0, ("enhet", NarratorLines.UnitName(machine, _me.Faction)));

        bool IsIdle(BuildingDef b) => !b.IsTrade && b.Recipes.Length > 0 && b.Recipes.All(r => r.Out.Length > 0 && r.Out.All(a => _me.Produced[a.Good] == 0)) &&
            _memory.BuiltAt(b.Index) is >= 0 and var at && _state.TickCount - at >= UnusedTicks;
        var house = data.Buildings.Where(IsIdle).MaxBy(b => b.Cost.Sum(c => c.Count));
        return house is null ? null : _voice.Say("oanvant_hus", Pick("oanvant"), ("hus", NarratorLines.Small(house.Name)));
    }

    // ---- Sidan ----

    private (string, string) When(Page page, int tick) => ("nar", page.When(_state.ClockAt(tick)));

    private static (string, string) Where(Page page, Battle b) => ("plats", page.Where(b.Place));

    /// <summary>
    /// Det som sidan redan har sagt när nästa rad skrivs. Överst står dagen då den skrevs, så det som hände då säger bara när på dagen.
    /// Sixten går efter ljuset ("på förmiddagen", "en stund senare") och Major efter klockan ("14.30"). Hur var och en säger det står i
    /// data/dagboken.json: nar första gången en dag nämns, nar_samma sedan, och nar_sedan när det hände strax efter raden före.
    /// </summary>
    public sealed class Page
    {
        private readonly NarratorLines _voice;
        private readonly int _today, _firstDay;
        private readonly HashSet<string> _places = new();
        private readonly HashSet<(byte, int)> _named = new();
        private int _day, _minute, _later;
        private string _part = "";

        /// <param name="now">Klockan när sidan skrivs.</param>
        /// <param name="start">Klockan när matchen började.</param>
        public Page(NarratorLines voice, int now, int start) => (_voice, _today, _day, _firstDay) = (voice, GameClock.Day(now), GameClock.Day(now), GameClock.Day(start));

        /// <summary>Har raderna före redan sagt vilka de är?</summary>
        public bool HasNamed(byte owner, int unit) => !_named.Add((owner, unit));

        public string Where(string place) => _places.Add(place) ? place : _voice.Say("plats_samma", 0);

        public string When(int clock)
        {
            int day = GameClock.Day(clock), minute = GameClock.MinuteOfDay(clock), apart = minute - _minute;
            string part = PartOf(minute), said = "";
            bool sameDay = day == _day;
            if (sameDay && part == _part && apart >= 0)
                said = apart < 90 ? _voice.Say("nar_sedan.stund", _later++) : _voice.Say("nar_sedan.timmar", 0, ("antal", NarratorLines.Word((apart + 30) / 60)));
            if (said == "")
            {
                // "Andra måndagen" är den andra sedan matchen började, vilken veckodag den än började på.
                string name = Days[GameClock.Weekday(clock)], week = Weeks[Math.Min((day - _firstDay) / 7, Weeks.Length - 1)];
                string key = sameDay ? "nar_samma" : "nar";
                var fill = new[] { ("dag", name), ("dagen", name + "en"), ("dagen_i_ordning", week == "" ? name : $"{week}{name}en"), ("siffror", $"{minute / 60:00}.{minute % 60:00}") };
                said = _voice.Say($"{key}.{part}", 0, fill);
                if (said == "") said = _voice.Say(key, 0, fill);
                if (!sameDay && (_today - day) / 7 is > 0 and var ago) said = _voice.Count("nar_forut", ago, ("nar", said));
            }
            (_day, _minute, _part) = (day, minute, part);
            return said;
        }

        /// <summary>Dygnets delar, som ljuset är.</summary>
        private static string PartOf(int minute) => (minute / 60) switch
        {
            < 5 => "natt", < 9 => "morgon", < 12 => "formiddag", < 14 => "mitt", < 18 => "eftermiddag", < 22 => "kvall", _ => "sent",
        };
    }
}
