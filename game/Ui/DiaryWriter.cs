using System;
using System.Collections.Generic;
using System.Linq;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Data;

namespace Hallonkriget.Game.Ui;

/// <summary>En rad som dagboken kan skriva. Tick är när det hände, eller null för det som gäller hela matchen.</summary>
public sealed record DiaryLine(int Weight, int? Tick, bool IsWar, string Text);

/// <summary>
/// Skriver dagboken efter en match, i Sixtens eller Majors röst (data/dagboken.json), av det som MatchMemory minns.
/// En rad finns bara om det den säger har hänt. De tyngsta väljs, högst tre om kriget så att gården får vara med,
/// och skrivs i den ordning det hände.
///
/// Utan Godot, så att den provas av sim.tests (Diary).
/// </summary>
public sealed class DiaryWriter
{
    public const int MostLines = 5, MostWar = 3;

    /// <summary>Så stor ska en strid vara för att kallas det stora slaget.</summary>
    private const int BigBattle = 6;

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
            int more = rows(line.Text);
            if (chosen.Count == MostLines || more > room || line.IsWar && chosen.Count(l => l.IsWar) == MostWar) continue;
            chosen.Add(line);
            room -= more;
        }
        return chosen.OrderBy(l => l.Tick ?? int.MaxValue).ThenByDescending(l => l.Weight).Select(l => l.Text).ToList();
    }

    /// <summary>Allt som går att säga om matchen, sant och utan urval.</summary>
    public List<DiaryLine> Everything()
    {
        var all = new List<DiaryLine>();
        void Add(int weight, int? tick, bool war, string text)
        {
            if (text != "") all.Add(new DiaryLine(weight, tick, war, text));
        }
        Houses(Add);
        Battles(Add);
        Farm(Add);
        return all;
    }

    // ---- Kriget ----

    private void Houses(Action<int, int?, bool, string> add)
    {
        var ours = _memory.Taken.Where(t => t.By == _me.Id && t.Owner != _me.Id).ToList();
        var theirs = _memory.Taken.Where(t => t.Owner == _me.Id).ToList();

        // Vid hallonsnåret togs inget sista hus.
        if (_state.WonAtThicket)
        {
            int over = _memory.OverAt >= 0 ? _memory.OverAt : _state.TickCount;
            add(100, over, true, _voice.Say(Won ? "snaret_vi" : "snaret_de", over / GameState.TicksPerSecond, When(over)));
        }

        // Det som avgjorde det. Med fler än två gårdar är det bara vårt eget fall som säkert är vårt.
        int loser = !Won ? _me.Id : _state.Players.Count == 2 ? 1 - _me.Id : -1;
        var blow = loser >= 0 && _state.Players[loser].Defeated ? _memory.BlowTo(loser) : null;
        string side = loser == _me.Id ? "de" : "vi";
        if (blow is { House: { } last }) add(100, last.Tick, true, Capture("sista_" + side, last));
        else if (blow is not null) add(96, blow.Tick, true, _voice.Say("sista_man_" + side, 0, When(blow.Tick)));

        void First(List<HouseTaken> list, string key, int weight)
        {
            if (list.Count == 0) return;
            if (list[0] != blow?.House) add(weight, list[0].Tick, true, Capture(key, list[0]));
        }
        First(ours, "vi_tog", Won ? 92 : 94);
        First(theirs, "de_tog", Won ? 86 : 88);
        if (_memory.FirstRetaken is { } back) add(74, back.Tick, true, _voice.Say("ater", 0, ("hus", NarratorLines.Small(back.Name)), When(back.Tick)));

        // Samma hus kan ha tagits flera gånger, men är fortfarande ett hus.
        int Different(List<HouseTaken> list) => list.Select(t => t.Building).Distinct().Count();
        if (Different(ours) > 3) add(62, null, true, _voice.Count("manga_vi", Different(ours)));
        if (Different(theirs) > 3) add(60, null, true, _voice.Count("manga_de", Different(theirs)));
        if (_memory.Battles.Count == 0) add(90, null, true, _voice.Say(ours.Count + theirs.Count == 0 ? "ingen_strid" : "inget_motstand", 0));
    }

    private string Capture(string key, HouseTaken t) => _voice.Say(key, t.Tick / GameState.TicksPerSecond, ("hus", NarratorLines.Small(t.Name)),
        ("vilka", _narrator.Units(_state, t.Unit, t.Count, t.By)), When(t.Tick));

    private void Battles(Action<int, int?, bool, string> add)
    {
        var biggest = _memory.Battles.Where(b => b.Ours > 0 && b.Theirs > 0).OrderByDescending(b => b.Ours + b.Theirs).ThenBy(b => b.Tick).FirstOrDefault();
        if (biggest is not null && biggest.Ours + biggest.Theirs >= BigBattle)
        {
            string home = biggest.OursHome + biggest.TheirsHome == 0 ? "" : _voice.Say("storsta_hem", 0, ("hem_vi", BattleReport.Few(biggest.OursHome)), ("hem_de", BattleReport.Few(biggest.TheirsHome)));
            // Tog matchen slut mitt i striden vet ingen vem som hade hållit platsen.
            if (biggest.EndedAt >= 0) home = $"{home} {_voice.Say("storsta_platsen." + BattleReport.Holder(biggest), 0)}".Trim();
            add(98, biggest.Tick, true, _voice.Say("storsta", biggest.Tick / GameState.TicksPerSecond, When(biggest.Tick), ("plats", biggest.Place), ("vi", NarratorLines.Word(biggest.Ours)), ("de", NarratorLines.Word(biggest.Theirs)),
                ("hem", home)).TrimEnd());
        }
        else biggest = null;

        if (_memory.Battles.FirstOrDefault() is not { } first || first == biggest) return;
        if (first.Ours == 0 && first.OurPeople.Count > 0) add(76, first.Tick, true, _voice.Say("jagade", 0, When(first.Tick), ("plats", first.Place)));
        if (first.Ours == 0 || first.Theirs == 0) return;
        string we = NarratorLines.UnitName(_state, first.OurUnit, _me.Id), they = NarratorLines.UnitName(_state, first.TheirUnit, first.Foe);
        add(80, first.Tick, true, _voice.Say(we == they ? "forsta_samma" : "forsta", 0, When(first.Tick), ("plats", first.Place), ("vi", we), ("de", they)));
    }

    // ---- Gården ----

    private void Farm(Action<int, int?, bool, string> add)
    {
        var data = _state.Data;
        // Det som nästan alltid finns att säga turas om, så att två matcher inte får samma sida.
        int Turn(int line) => (_pick / 3 + line * 5) % 13;
        if (_memory.DryBreaks > 0) add(62 + Math.Min(8, 2 * _memory.DryBreaks), null, false, _voice.Count("utan_kaffe", _memory.DryBreaks, Pick("kaffe")));
        if (_memory.Trapped > 0) add(63, null, false, _voice.Count("fallor", _memory.Trapped, Pick("fallor")));
        if (Unused() is { } unused) add(46 + Turn(0), null, false, unused);
        if (_memory.MostOftenHome is { Times: >= 2 } sleepy && data.Professions.FirstOrDefault(p => p.Id == sleepy.Profession) is { } profession)
            add(40 + 4 * Math.Min(5, sleepy.Times), null, false, _voice.Count("hem_ofta", sleepy.Times, Pick("hem"), ("yrke", NarratorLines.Small(profession.Name))));
        if (_me.Produced[data.GoodIndex("hallon")] is > 0 and var berries) add(46 + Turn(1), null, false, _voice.Count("hallon", berries, Pick("hallon")));

        // Det udda (docs/gomt.md).
        int Standing(Func<BuildingDef, bool> kind) => _state.Buildings.Count(b => b.Owner == _me.Id && b.Stage == BuildingStage.Done && !b.Demolished && kind(b.Def));
        if (_memory.Pokes >= ManyPokes) add(84, null, false, _voice.Count("klickad", _memory.Pokes));
        if (Standing(d => d.Id == "honshuset") is >= ManyHenHouses and var hens) add(82, null, false, _voice.Count("honshus", hens));
        if (_memory.ElkAt is { } elk) add(78, elk, false, _voice.Say("alg", 0, When(elk)));
        if (_state.Mission is null && _state.TickCount >= LongWar && Standing(d => d.Barracks) == 0 && data.Buildings.All(d => !d.Barracks || _memory.BuiltAt(d.Index) < 0)) add(66, null, false, _voice.Say("ingen_loge", 0));

        // Kaffet dricks, och räknas för sig.
        var most = data.Foods.Where(f => data.Goods[f.Good].Id is not ("kaffe" or "surrogatkaffe")).OrderByDescending(f => _me.Eaten[f.Good]).FirstOrDefault();
        if (most is not null && _me.Eaten[most.Good] >= 5) add(42 + Turn(2), null, false, _voice.Count("mest_atet", _me.Eaten[most.Good], Pick("mest_atet"), ("mat", NarratorLines.Small(data.Goods[most.Good].Name))));
        if (_memory.FirstSoldier is { } soldier) add(30, soldier.Tick, false, _voice.Say("forsta_soldaten", 0, When(soldier.Tick)));
        if (_memory.FirstHouse is null) add(52, null, false, _voice.Say("inget_byggt", 0));
        if (_memory.FirstHouse is { } house) add(28, house.Tick, false, _voice.Say("forsta_huset", 0, ("hus", NarratorLines.Small(house.Name)), When(house.Tick)));
    }

    /// <summary>Det dyraste vi skaffade och aldrig använde: en enhet som aldrig slog, eller ett hus där inget gjordes.</summary>
    private string? Unused()
    {
        var data = _state.Data;
        // En maskin är värd mer än ett hus: den är gjord av det husen gör.
        var machine = data.Units.Where(u => _me.Equipped[u.Index] > 0 && u.GroupMax == 1 && !u.Hero && !_memory.HasFought(u.Index)).MaxBy(u => u.Attack);
        if (machine is not null) return _voice.Say("oanvand_enhet", 0, ("enhet", NarratorLines.Small(machine.NameIn(_me.Faction))));

        bool IsIdle(BuildingDef b) => !b.IsTrade && b.Recipes.Length > 0 && b.Recipes.All(r => r.Out.Length > 0 && r.Out.All(a => _me.Produced[a.Good] == 0)) &&
            _memory.BuiltAt(b.Index) is >= 0 and var at && _state.TickCount - at >= UnusedTicks;
        var house = data.Buildings.Where(IsIdle).MaxBy(b => b.Cost.Sum(c => c.Count));
        return house is null ? null : _voice.Say("oanvant_hus", Pick("oanvant"), ("hus", NarratorLines.Small(house.Name)));
    }

    // ---- Klockan ----

    private (string, string) When(int tick) => ("nar", WhenText(tick));

    private string WhenText(int tick)
    {
        // "Andra måndagen" är den andra sedan matchen började, vilken veckodag den än började på.
        int clock = _state.ClockAt(tick), days = GameClock.Day(clock) - GameClock.Day(_state.ClockStart);
        string week = Weeks[Math.Min(days / 7, Weeks.Length - 1)], day = Days[GameClock.Weekday(clock)];
        int minutes = GameClock.MinuteOfDay(clock);
        return _voice.Say("nar", 0, ("dagen", $"{week}{day}en"), ("dag", week == "" ? day : $"{week}{day}en"), ("ord", InWords(minutes)), ("siffror", $"{minutes / 60:00}.{minutes % 60:00}"));
    }

    /// <summary>Som man säger det, på närmaste kvart: "halv tre", "kvart över två".</summary>
    public static string InWords(int minutes)
    {
        int quarter = (minutes + 7) / 15, hour = quarter / 4;
        string Hour(int h) => h % 12 == 1 ? "ett" : NarratorLines.Word((h + 11) % 12 + 1);
        return (quarter % 4) switch
        {
            0 => Hour(hour),
            1 => $"kvart över {Hour(hour)}",
            2 => $"halv {Hour(hour + 1)}",
            _ => $"kvart i {Hour(hour + 1)}",
        };
    }
}
