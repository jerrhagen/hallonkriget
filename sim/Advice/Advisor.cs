using System;
using System.Collections.Generic;
using System.Text.Json;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Sim.Advice;

/// <summary>Det Sixten eller Major varnar för. Ordningen är viktigast först.</summary>
public enum WarningKind : byte
{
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
    HandWork,
    NoTrader,
}

/// <summary>En pratbubbla. Warning är null för pratet.</summary>
public sealed record Remark(int Tick, string Text, WarningKind? Warning);

/// <summary>Replikerna i data/radgivare.json för en av rådgivarna.</summary>
public sealed class AdvisorLines
{
    public static readonly string[] WarningIds =
    {
        "inget_kafferep", "inget_pa_bordet", "svalt", "gav_upp", "lite_kaffe_lordag",
        "ingen_arbetare", "inga_barare", "bararna_hinner_inte", "forradet_fullt", "inga_sangar", "skolan_vantar", "for_hand", "ingen_handlare",
    };

    public string Name { get; }
    public IReadOnlyList<string[]> Warnings { get; }
    public IReadOnlyList<string> Chatter { get; }

    private AdvisorLines(string name, string[][] warnings, string[] chatter)
    {
        Name = name;
        Warnings = warnings;
        Chatter = chatter;
    }

    /// <summary>Läser rådgivaren för fraktionen: Sixten för Torpet, Major för Storgården.</summary>
    public static AdvisorLines Parse(string json, Faction faction)
    {
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement.GetProperty(faction == Faction.Torpet ? "sixten" : "major");
        var warnings = new string[WarningIds.Length][];
        var w = root.GetProperty("varningar");
        for (int i = 0; i < WarningIds.Length; i++)
        {
            if (!w.TryGetProperty(WarningIds[i], out var list) || list.GetArrayLength() == 0)
                throw new FormatException($"radgivare.json: {WarningIds[i]} saknas");
            warnings[i] = Strings(list);
        }
        return new AdvisorLines(root.GetProperty("namn").GetString()!, warnings, Strings(root.GetProperty("prat")));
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
/// Rådgivaren är inte en del av GameState och påverkar inte matchen. Den läser bara, och är
/// deterministisk så att den kan testas: samma tillstånd i samma ordning ger samma repliker.
/// </summary>
public sealed class Advisor
{
    /// <summary>En pratbubbla var tredje minut.</summary>
    public const int BubbleInterval = 3 * 60 * GameState.TicksPerSecond;

    /// <summary>Hur länge ett läge ska ha hållit i sig innan det är värt en varning.</summary>
    public const int Grace = 20 * GameState.TicksPerSecond;

    /// <summary>Varningar kollas inte varje tick.</summary>
    public const int CheckInterval = GameState.TicksPerSecond;

    /// <summary>I ett uppdrag: så länge väntar nästa råd, så att det förra hinner läsas, längre när det förra bara sägs en gång, och så ofta upprepas det som inte är gjort.</summary>
    public const int LessonPause = 8 * GameState.TicksPerSecond, OncePause = 20 * GameState.TicksPerSecond, LessonRepeat = 90 * GameState.TicksPerSecond;

    /// <summary>Så många gånger sägs ett råd innan nästa får komma före. Den som inte vill dra en stig ska ändå få höra resten.</summary>
    public const int LessonPatience = 2;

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
    private int _chatterIndex;
    private int _lastBubble;
    private int _gaveUpSeen;
    private int _lastFight = -1;
    private bool _firstCheck = true;
    private int _lastCheck = -CheckInterval;

    private static readonly int WarningCount = Enum.GetValues<WarningKind>().Length;

    /// <summary>Uppdragets råd. De hör till pratet och tystnar med det.</summary>
    public IReadOnlyList<Lesson> Lessons { get; init; } = Array.Empty<Lesson>();
    private readonly List<int> _taught = new(); // råd som är sagda, och följda om det gick att följa dem
    private readonly List<int> _told = new(); // hur många gånger ett råd är sagt
    private int _lesson = -1, _lessonSaid;

    /// <summary>Rådet som är sagt och väntar på att bli följt, eller null. Gränssnittet pekar ut det som rådet handlar om.</summary>
    public Lesson? Current { get; private set; }

    /// <summary>Det som förklaras första gången det händer. Hör till pratet.</summary>
    public FirstTimes? Firsts { get; init; }

    /// <summary>Pratet kan slås av. Varningarna kommer ändå.</summary>
    public bool Chatter { get; set; } = true;

    public string Name => _lines.Name;

    public Advisor(AdvisorLines lines, byte player)
    {
        _lines = lines;
        _player = player;
        Array.Fill(_since, -1);
        Array.Fill(_subject, -1);
    }

    /// <summary>Lägena som gäller just nu, viktigast först, oavsett om de har varnats för.</summary>
    public List<WarningKind> Active { get; } = new();

    /// <summary>Anropas efter varje tick (eller mer sällan). Returnerar en ny replik eller null.</summary>
    public Remark? Update(GameState s)
    {
        int tick = s.TickCount;
        Firsts?.Read(s);
        if (tick - _lastCheck < CheckInterval) return null;
        _lastCheck = tick;

        if (Current is { } given && (!Chatter || given.IsFollowed(s, _player))) Current = null;

        var found = new (bool On, int Count, int Subject, int Extra)[WarningCount];
        Check(s, found);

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
            if (_since[k] < 0)
            {
                _since[k] = tick;
                _subject[k] = found[k].Subject;
            }
            bool instant = kind is WarningKind.GaveUp;
            if (!instant && tick - _since[k] < Grace) continue;
            Active.Add(kind);
            // Ett läge som kommer och går är inte nytt varje gång.
            bool again = !instant && _spoken[k] > 0 && _spokenOf[k] == found[k].Subject && tick - _spoken[k] < BubbleInterval;
            if (!_said[k] && fresh is null && !again)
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
        if (Chatter && (_lastBubble == 0 || tick - _lastBubble >= LessonPause) && Firsts?.Next() is { } first)
        {
            _lastBubble = tick;
            return new Remark(tick, first, null);
        }
        if (Chatter && Teach(s) is { } advice) return advice;

        if (tick - _lastBubble < BubbleInterval) return null;
        _lastBubble = tick;
        // Var tredje minut: det viktigaste som fortfarande gäller, annars prat om det är på.
        foreach (var kind in Active)
        {
            if (kind == WarningKind.GaveUp) continue;
            int k = (int)kind;
            return Say(s, kind, found[k].Count, found[k].Subject, found[k].Extra);
        }
        if (!Chatter || _lines.Chatter.Count == 0) return null;
        var text = _lines.Chatter[_chatterIndex++ % _lines.Chatter.Count];
        return new Remark(tick, text, null);
    }

    /// <summary>Rådet som är på tur, när det är nytt eller har väntat länge nog på att bli gjort.</summary>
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
            if (Told(i) < LessonPatience || (i == _lesson && tick - _lessonSaid < LessonRepeat)) next = i;
        }
        if (next < 0) next = waiting;
        if (next < 0) return null;
        bool fresh = next != _lesson;
        if (fresh ? _lastBubble > 0 && tick - _lastBubble < (_lesson >= 0 && Lessons[_lesson].Once && _lastBubble == _lessonSaid ? OncePause : LessonPause) : tick - _lessonSaid < LessonRepeat) return null;
        (_lesson, _lessonSaid, _lastBubble) = (next, tick, tick);
        while (_told.Count <= next) _told.Add(0);
        _told[next]++;
        if (Lessons[next].Once) _taught.Add(next);
        else Current = Lessons[next];
        return new Remark(tick, Lessons[next].Text, null);
    }

    private int Told(int lesson) => lesson < _told.Count ? _told[lesson] : 0;

    private static readonly string[] Words =
        { "inget", "en", "två", "tre", "fyra", "fem", "sex", "sju", "åtta", "nio", "tio", "elva", "tolv", "tretton", "fjorton", "femton", "sexton", "sjutton", "arton", "nitton", "tjugo" };

    private Remark Say(GameState s, WarningKind kind, int count, int subject, int extra)
    {
        (_spoken[(int)kind], _spokenOf[(int)kind]) = (s.TickCount, subject);
        var options = _lines.Warnings[(int)kind];
        // Små tal skrivs ut: "7 gav upp" är en tabell och inget en katt säger.
        string many = count >= 0 && count < Words.Length ? Words[count] : count.ToString();
        var text = options[_lineIndex[(int)kind]++ % options.Length].Replace("{antal}", many);
        text = char.ToUpperInvariant(text[0]) + text[1..];
        if (subject >= 0) text = text.Replace("{byggnad}", s.Buildings[subject].Def.Name);
        if (extra >= 0 && kind == WarningKind.NoWorker)
            text = text.Replace("{yrke}", s.Data.Professions[extra].Name.ToLowerInvariant());
        if (extra >= 0 && kind is WarningKind.SchoolWaits or WarningKind.NoTrader)
            text = text.Replace("{vara}", s.Data.Goods[extra].Name.ToLowerInvariant());
        if (extra >= 0 && kind == WarningKind.HandWork)
            text = text.Replace("{vara}", s.Data.Goods[extra].Name.ToLowerInvariant()).Replace("{hus}", MissingMaker(s, extra)!.Name);
        return new Remark(s.TickCount, text, kind);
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
            if (p.Mood <= data.Mood.EatAt) hungry++;
            if (p.Mood <= StarvingMood) starving++;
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
                    if (f.With < 0 && b.InputCount(f.Good) > 0) anyFood = true;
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
        // Det som hände innan rådgivaren kom, i ett laddat spel, är redan sagt.
        if (HasJustFought(s) || (_firstCheck && s.TickCount > CheckInterval)) _gaveUpSeen = player.GaveUp;
        _firstCheck = false;
        if (player.GaveUp > _gaveUpSeen)
        {
            int n = player.GaveUp - _gaveUpSeen;
            _gaveUpSeen = player.GaveUp;
            _since[(int)WarningKind.GaveUp] = -1;
            _said[(int)WarningKind.GaveUp] = false;
            found[(int)WarningKind.GaveUp] = (true, n, -1, -1);
        }

        // Lördag och lite kaffe: lanthandeln är stängd i morgon.
        if (kaffe >= 0 && GameClock.Weekday(s.TickCount) == 5 && coffee <= 2)
            found[(int)WarningKind.LowCoffeeSaturday] = (true, coffee, -1, -1);

        // En färdig byggnad som saknar arbetare, och ingen med yrket finns.
        foreach (var b in s.Buildings)
        {
            if (b.Owner != _player || b.Stage != BuildingStage.Done || b.Def.Worker is null || b.HasWorker) continue;
            int profession = data.ProfessionIndex(b.Def.Worker);
            if (HasProfession(s, b.Def.Worker)) continue;
            found[(int)WarningKind.NoWorker] = (true, 1, b.Id, profession);
            break;
        }

        // Bärarna. I ett uppdrag utan Lillstuga går det inte att få fler, och då är det inget att säga.
        bool more = CanBuild(s, d => d.School is not null);
        if (more && carriers == 0) found[(int)WarningKind.NoCarriers] = (true, 0, -1, -1);
        // Medan ett råd i ett uppdrag väntar vet det bättre vad som ska göras härnäst.
        else if (more && Current is null && idleCarriers == 0 && FullOutputs(s) >= BusyWhenFull) found[(int)WarningKind.CarriersBusy] = (true, carriers, -1, -1);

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
        else if (s.Mission is not { TradeClosed: true } && WaitingSchool(s) is { School: >= 0 } waits) found[(int)(s.HasTrader(_player) ? WarningKind.SchoolWaits : WarningKind.NoTrader)] = (true, 1, waits.School, waits.Good);

        // Hantlangarna gör materialet för hand, och huset som skulle göra det är inte ens påtänkt.
        if (s.MissingMaterial(_player) is >= 0 and var material && MissingMaker(s, material) is not null)
            found[(int)WarningKind.HandWork] = (true, 1, -1, material);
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
    private (int School, int Good) WaitingSchool(GameState s)
    {
        foreach (var b in s.Buildings)
        {
            if (b.Owner != _player || b.Stage != BuildingStage.Done || b.Def.School is not { } school || b.Training >= 0 || b.TrainingQueue.Count == 0) continue;
            int tool = b.TrainingQueue[0].Tool;
            if (tool >= 0 && b.InputCount(tool) == 0 && !IsComing(s, tool)) return (b.Id, tool);
            bool paid = false;
            foreach (var pay in school.Pay)
            {
                bool all = true;
                foreach (var a in pay) if (b.InputCount(a.Good) < a.Count && !IsComing(s, a.Good)) all = false;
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
            if (b.Def.IsTrade && b.WorkerId >= 0 && b.SelectedRecipe >= 0 && b.Def.Recipes[b.SelectedRecipe].Out[0].Good == good) return true;
        }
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

    /// <summary>Slåss någon fiende just nu, var som helst?</summary>
    private bool IsAttacked(GameState s)
    {
        foreach (var p in s.People)
            if (p.Owner != _player && p.Role == PersonRole.Soldier && (p.Foe >= 0 || p.CombatTicks > 0)) return true;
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
