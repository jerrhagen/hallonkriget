using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Hallonkriget.Game.Net;
using Hallonkriget.Game.View;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Events;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Game.Ui;

/// <summary>
/// En rad i loggen: när och var det hände. Front är en rapport om en strid; den skrivs på maskin. Weight är hur bråttom det är och Topic vad
/// den handlar om, för den som annars skulle säga samma sak (Attention).
/// </summary>
public sealed record NewsItem(int Tick, string Text, TilePoint? At, bool Front = false)
{
    public Weight Weight { get; init; } = Weight.News;
    public string? Topic { get; init; }
}

/// <summary>
/// Berättarrösten: en rad i journalfilmsstil överst på skärmen när något händer. Den jämför
/// tillståndet med hur det såg ut tick innan. En rad i taget, och den försvinner av sig själv. Ett klick på
/// raden flyttar kameran dit det hände. Allt den har sagt finns i News, som loggen (NewsPanel) visar.
///
/// När den får säga något avgör ordningen (Attention). Det som är värt ett larm säger larmen (AlarmBar), och då står raden bara i loggen.
/// </summary>
public partial class Narrator : PanelContainer
{
    private const double Seconds = 8;

    /// <summary>Där papperet börjar, under raden överst.</summary>
    internal const float Top = 64;

    /// <summary>Så lång speltid ska det ha varit lugnt innan en ny sammanstötning är värd en rad.</summary>
    private const int CalmTicks = 60 * GameState.TicksPerSecond;

    /// <summary>Tas många hus på en gång räcker det med en rad. De andra står i loggen.</summary>
    private const int HouseTicks = 20 * GameState.TicksPerSecond;

    /// <summary>Så länge dröjer det innan samma hus kan vara hotat igen.</summary>
    private const int ThreatTicks = 60 * GameState.TicksPerSecond;

    private const int MostNews = 60;

    private readonly Hud _hud;
    private readonly Label _text = Style.Tale("");
    private readonly List<Waiting> _waiting = new();

    /// <summary>
    /// En rad som väntar på sin tur sedan At. Now: den ska fram genast, också under ett larm. Så är det med svaret på något som spelaren
    /// gjorde. Keeps: den blir aldrig för gammal, som det ett uppdrag berättar.
    /// </summary>
    private sealed record Waiting(NewsItem Item, double At, bool Now = false, bool Keeps = false);

    private Waiting? _current;
    private double _clock;

    /// <summary>Så många får vänta på en gång. Blir de fler är den äldsta gammal och står bara i loggen.</summary>
    private const int MostWaiting = 2;
    private readonly List<NewsItem> _news = new();
    private IMatch? _match;
    private NewsItem? _shown;
    private double _left;
    private bool _anyHouse, _anySoldier;
    private int _lastClash = -CalmTicks;
    private bool _church;
    private HashSet<byte> _out = new();
    private readonly Dictionary<int, int> _taken = new();
    private readonly Dictionary<int, int> _threatened = new(), _besieged = new(), _chased = new();
    private Hallonkriget.Sim.Advice.Lookout _lookout = new(0);
    private Hallonkriget.Sim.Advice.ThicketWatch _thicket = new(0);
    private int _lastHouse = -HouseTicks;
    private int _lastSurrogate = -HouseTicks;
    private bool _anyBreak;

    /// <summary>Uppdragets händelser som redan är berättade.</summary>
    private readonly HashSet<int> _told = new();

    /// <summary>Varje rad, för den som spelar genom Regi.cs.</summary>
    public event Action<string>? Spoken;

    public NarratorLines Lines { get; } = NarratorLines.Parse(GameFiles.ReadText("berattaren.json"));

    /// <summary>Slaget av raden som syns.</summary>
    public Weight Shown => _shown?.Weight ?? Weight.News;

    /// <summary>Det som har hänt, äldst först.</summary>
    public IReadOnlyList<NewsItem> News => _news;

    public Narrator(Hud hud)
    {
        _hud = hud;
        Visible = false;
        MouseDefaultCursorShape = CursorShape.PointingHand;
    }

    public override void _Ready()
    {
        AddThemeStyleboxOverride("panel", Style.Nine("pratbubbla"));
        _text.HorizontalAlignment = HorizontalAlignment.Center;
        AddChild(_text);
        AnchorLeft = AnchorRight = 0.5f;
        GrowHorizontal = GrowDirection.Both;
        OffsetLeft = OffsetRight = Middle;
        OffsetTop = Top;
    }

    /// <summary>Börjar från hur det är nu: det som redan har hänt berättas inte igen.</summary>
    public void Attach()
    {
        if (_match is not null) _match.Ticked -= OnTick;
        _match = _hud.Match;
        _match.Ticked += OnTick;
        _waiting.Clear();
        _news.Clear();
        (_shown, _current) = (null, null);
        _left = 0;
        _taken.Clear();
        _threatened.Clear();
        _pranks.Clear();
        _stole = false;
        _besieged.Clear();
        _chased.Clear();
        _lookout = new(_hud.Me);
        _thicket = new(_hud.Me);
        _thicket.StartFrom(_hud.State);
        _lastHouse = _lastSurrogate = -HouseTicks;
        // Den som laddar en match med soldater har varit med om en rast.
        _anyBreak = _hud.State.IsCoffeeBreak || _hud.State.TickCount >= _hud.Data.Combat.BreakEveryTicks && Soldiers().Any();
        foreach (var b in _hud.State.Buildings.Where(b => b.IsTaken)) _taken[b.Id] = b.TakenBy;
        _anyHouse = FirstHouse() is not null;
        _anySoldier = Soldiers().Any();
        _lastClash = Fighters().Any() ? _hud.State.TickCount : -CalmTicks;
        _church = _hud.State.IsChurchTime;
        _out = Out().ToHashSet();
        _told.Clear();
        if (_hud.State.Mission is { } mission)
            for (int i = 0; i < mission.FiredAt.Length; i++) if (mission.FiredAt[i] >= 0) _told.Add(i);
    }

    public override void _ExitTree()
    {
        if (_match is not null) _match.Ticked -= OnTick;
    }

    private Building? FirstHouse() => _hud.MyBuildings.FirstOrDefault(b => b.Def.Buildable && !b.Def.IsWall && b.Stage == BuildingStage.Done);

    private IEnumerable<Person> Soldiers() => _hud.State.People.Where(p => p.Owner == _hud.Me && p.Unit >= 0 && !_hud.Data.Units[p.Unit].Hero);

    private IEnumerable<Person> Fighters() => Alarms.Fighters(_hud);

    /// <summary>Finns det en kopp att bära ut? Det som står färdigt i Lanthandeln räknas.</summary>
    private bool AnyCoffee() => _hud.Data.GoodIndex("kaffe") is var coffee && _hud.MyBuildings.Any(b => b.Stage == BuildingStage.Done && !b.IsTaken && b.OutputCount(coffee) > 0);

    private void OnTick()
    {
        // Den sista raden är sagd, eller sägs av Announce.
        if (_hud.IsDeciding || _hud.Mission is null && _hud.State.Winner >= 0) return;
        int tick = _hud.State.TickCount;
        foreach (var e in _hud.State.Events) TellBuilding(e);
        // Händelserna finns bara i ticket då de sker. Alla som blev utan kaffe blir det i samma tick.
        bool dry = false;
        foreach (var e in _hud.State.Events)
        {
            TellPrank(e);
            TellParcel(e);
            TellPlace(e);
            // En rad per rast, vid den första koppen.
            if (e.Kind == GameEventKind.Served && e.Player == _hud.Me && _hud.Data.Goods[e.Good].Id == "surrogatkaffe" && tick - _lastSurrogate > _hud.Data.Combat.BreakTicks)
            {
                _lastSurrogate = tick;
                Tell("surrogat", e.At);
            }
            if (e.Kind == GameEventKind.NoCoffee && e.Player == _hud.Me && !dry)
            {
                dry = true;
                Tell(!AnyCoffee() ? "utan_kaffe_slut" : Soldiers().Any(p => _hud.Data.Units[p.Unit].Server) ? "utan_kaffe_med_barare" : "utan_kaffe", e.At, Lines.ServerOf(_hud.State, _hud.Me));
            }
        }
        if (tick % GameState.TicksPerSecond != 0) return;

        TellComing();
        foreach (var b in _hud.Match.Memory.JustEnded)
            if (BattleReport.IsWorthTelling(b))
                Add(new NewsItem(tick, BattleReport.Tell(Lines, b, ClockNow()), b.At, Front: true) { Topic = BattleReport.IsAtThicket(_hud.State, b) ? Attention.Thicket : Attention.Battle }, quiet: !_hud.Order.IsNew("slag_slut", b.OursHome + b.TheirsHome), first: true);
        TellThicket();
        foreach (var b in Alarms.Threatened(_hud))
        {
            if (tick - _threatened.GetValueOrDefault(b.Id, -ThreatTicks) < ThreatTicks) continue;
            _threatened[b.Id] = tick;
            Tell("hus_hotat", b.Entrance, ("hus", NarratorLines.Small(b.Def.Name)));
        }
        foreach (var b in _hud.MyBuildings.Where(b => Alarms.IsBesieged(b) && Alarms.Danger(_hud, b) is null))
        {
            if (tick - _besieged.GetValueOrDefault(b.Id, -ThreatTicks) < ThreatTicks) continue;
            _besieged[b.Id] = tick;
            var bird = _hud.State.People.Where(p => p.Owner == b.SiegeBy && p.Unit >= 0 && !_hud.Data.Units[p.Unit].TakesHouses).MinBy(p => Alarms.Apart(p.Tile, b.Entrance));
            Tell("djur_vid_huset", b.Entrance, ("hus", NarratorLines.Small(b.Def.Name)), ("de", bird is null ? "fåglar" : NarratorLines.UnitName(_hud.State, bird.Unit, bird.Owner)));
        }
        TellMission();
        if (!_anyHouse && FirstHouse() is { } house)
        {
            _anyHouse = true;
            // Ett uppdrag börjar med hus som redan står, och har sina egna rader.
            if (_hud.Mission is null) Tell("forsta_huset", house.Entrance, ("hus", NarratorLines.Small(house.Def.Name)));
        }
        if (!_anySoldier && Soldiers().FirstOrDefault() is { } soldier)
        {
            _anySoldier = true;
            Tell("forsta_soldaten", soldier.Tile);
        }
        // Första gången alla sätter sig undrar man varför.
        if (!_anyBreak && _hud.State.IsCoffeeBreak && Soldiers().FirstOrDefault(p => p.CoffeeDue) is { } thirsty)
        {
            _anyBreak = true;
            Tell("forsta_rasten", thirsty.Tile);
        }
        if (Fighters().FirstOrDefault() is { } fighter)
        {
            if (tick - _lastClash >= CalmTicks) TellClash(fighter);
            _lastClash = tick;
        }
        // Raden säger att kyrkan är välbesökt, så den väntar tills klockorna ringer.
        if (_hud.State.IsChurchTime is var church && church != _church)
        {
            _church = church;
            if (church) Tell("sondag", null);
        }
        TellOut();
        foreach (var b in _hud.State.Buildings)
        {
            int before = _taken.GetValueOrDefault(b.Id, -1), now = b.IsTaken ? b.TakenBy : -1;
            if (before == now) continue;
            _taken[b.Id] = now;
            var name = ("hus", NarratorLines.Small(b.Def.Name));
            bool ours = b.Owner == _hud.Me;
            if (now < 0)
            {
                if (ours) Tell("ater_hus", b.Entrance, name);
                continue;
            }
            if (!ours && now != _hud.Me) continue;
            if (b.Def.IsStorage && _hud.Mission is null)
            {
                // Det sista förrådet: då säger slutet vem som tog det (Announce).
                if (_hud.State.Players[b.Owner].Defeated && (ours || _hud.State.Winner >= 0)) continue;
                // Förråden avgör matchen, så där sägs hur många som är kvar.
                int left = _hud.State.Buildings.Count(o => o.Owner == b.Owner && o.Def.IsStorage && o.Stage == BuildingStage.Done && !o.IsTaken);
                Add(new NewsItem(tick, Lines.Count(ours ? "forlorat_forrad" : "tagit_forrad", left, name), b.Entrance));
                continue;
            }
            Tell(ours ? "forlorat_hus" : "tagit_hus", b.Entrance, tick - _lastHouse < HouseTicks, name);
            _lastHouse = tick;
        }
    }

    /// <summary>
    /// En armé har lämnat sin gård på väg hit, eller valt vilket hus den ska ta. Ett uppdrag har sina egna rader om vågorna;
    /// där räcker ringen på minikartan och det rådgivaren säger.
    /// </summary>
    private void TellComing()
    {
        var warning = _lookout.Update(_hud.State, Hallonkriget.Sim.Advice.Lookout.Approaching(_hud.State, _hud.Me));
        if (warning is not { Army: var army } || _hud.Mission is not null) return;
        if (warning.IsNew) Tell(_hud.IsField ? "anfall_pa_vag_falt" : army.Men == 0 ? "anfall_pa_vag_djur" : "anfall_pa_vag", army.At, ("riktning", NarratorLines.QuarterOf(_hud.State, army.At, _hud.Me)));
        else Tell("anfall_mot_hus", _hud.State.Buildings[army.House].Entrance, ("hus", NarratorLines.Small(_hud.State.Buildings[army.House].Def.Name)));
    }

    /// <summary>Snåret har bytt ägare, eller någon närmar sig segern där.</summary>
    private void TellThicket()
    {
        if (_thicket.Update(_hud.State) is not { } r || _hud.State.Thicket is not { } a) return;
        string who = r.Ours ? "vi" : "grannen";
        string key = r.News switch
        {
            // Den som ställer sig där utan sylt ska få veta att klockan väntar, och sedan när den går.
            Hallonkriget.Sim.Advice.ThicketNews.Taken when !r.Counts => $"snaret_vantar_{who}",
            Hallonkriget.Sim.Advice.ThicketNews.Taken => $"snaret_{who}",
            Hallonkriget.Sim.Advice.ThicketNews.Started => $"snaret_borjar_{who}",
            Hallonkriget.Sim.Advice.ThicketNews.JamMissing => $"snaret_utan_sylt_{who}",
            // Utan sylten är det ingen brådska, och det ska sägas.
            _ when !r.HasJam => $"snaret_tid_utan_sylt_{who}",
            _ => $"snaret_tid_{who}",
        };
        // Så länge det är lång tid kvar är det ett besked. Sedan säger larmet det.
        bool late = r.Left <= Hallonkriget.Sim.Advice.Advisor.ThicketLate;
        int seconds = r.Left / GameState.TicksPerSecond, minutes = Math.Max(1, (seconds + 30) / 60);
        var fill = ("minuter", minutes == 1 ? "en minut" : $"{NarratorLines.Word(minutes)} minuter");
        Tell(key, new TilePoint((a.X0 + a.X1) / 2, (a.Y0 + a.Y1) / 2), false, late ? Attention.Of(key) : Weight.News, fill);
    }

    /// <summary>Hus som djuren har skrämt tomma, och hus som någon har brutit sig igenom.</summary>
    private void TellBuilding(GameEvent e)
    {
        if (e.Kind is not (GameEventKind.ChasedOut or GameEventKind.BrokenDown)) return;
        var b = _hud.State.Buildings[e.Building];
        bool ours = b.Owner == _hud.Me;
        if (!ours && e.Player != _hud.Me) return;
        // Den som tar över efter den som gick hem går också hem. Det räcker att säga det en gång.
        if (e.Kind == GameEventKind.ChasedOut)
        {
            if (_hud.State.TickCount - _chased.GetValueOrDefault(b.Id, -2 * ThreatTicks) < 2 * ThreatTicks) return;
            _chased[b.Id] = _hud.State.TickCount;
        }
        string key = e.Kind == GameEventKind.BrokenDown ? ours ? "hus_brutet" : "vi_brot_hus" : ours ? "djur_skramde" : "vara_djur_skramde";
        Tell(key, e.At, ("hus", NarratorLines.Small(b.Def.Name)), ("de", NarratorLines.UnitName(_hud.State, e.Unit, e.Player)));
    }

    /// <summary>Det som har hänt i uppdraget sedan sist, med raderna ur dess fil.</summary>
    private void TellMission()
    {
        if (_hud.State.Mission is not { } mission) return;
        for (int i = 0; i < mission.FiredAt.Length; i++)
        {
            if (mission.FiredAt[i] < 0 || !_told.Add(i) || mission.Mission.Events[i] is not { Say.Length: > 0 } e) continue;
            // Raden om en våg får stå under larmet om den: den säger vad uppdraget handlar om.
            Add(new NewsItem(_hud.State.TickCount, e.Say, e.Wave.Length > 0 ? e.Wave[0].At : null), now: e.Wave.Length > 0, keeps: true);
        }
    }

    /// <summary>"14.10".</summary>
    private string ClockNow() => Catalog.Clock(_hud.State.Clock).Split(' ')[1].Replace(':', '.');

    private void TellClash(Person ours)
    {
        // Helst en soldat: en bärare som blir jagad är ett överfall, inte en sammanstötning.
        var front = Fighters().FirstOrDefault(p => p.Unit >= 0) ?? ours;
        var foe = _hud.State.People.FirstOrDefault(p => p.Id == front.Foe) ?? _hud.State.People
            .Where(p => _hud.State.AreEnemies(p.Owner, _hud.Me) && p.Unit >= 0 && !p.Inside)
            .MinBy(p => Math.Max(Math.Abs(p.Tile.X - front.Tile.X), Math.Abs(p.Tile.Y - front.Tile.Y)));
        // Gubbarna har namn.
        string Unit(Person? p) => p is null ? "" : NarratorLines.UnitName(_hud.State, p.Unit, p.Owner);
        string clock = ClockNow();
        // Möter en räfsbrigad en räfsbrigad, när två gårdar är av samma sort, ska det gå att höra vems som är vems.
        string de = Unit(foe) == Unit(front) ? $"{Unit(foe)} från andra sidan" : Unit(foe);
        string key = Unit(foe) == "" ? "sammanstotning_okand" : front.Unit < 0 ? "overfall" : "sammanstotning";
        Tell(key, front.Tile, ("tid", clock), ("plats", NarratorLines.PlaceOf(_hud.State, front.Tile, _hud.Me)),
            ("vi", front.Unit < 0 ? "vårt folk" : Unit(front)), ("de", de));
    }

    private void Tell(string key, TilePoint? at, params (string, string)[] fill) => Tell(key, at, false, fill);

    /// <summary>quiet: bara i loggen.</summary>
    private void Tell(string key, TilePoint? at, bool quiet, params (string, string)[] fill) => Tell(key, at, quiet, Attention.Of(key), fill);

    private void Tell(string key, TilePoint? at, bool quiet, Weight weight, params (string, string)[] fill) =>
        Add(new NewsItem(_hud.State.TickCount, Lines.Say(key, _hud.State.TickCount / GameState.TicksPerSecond, fill), at, IsFront(key)) { Weight = weight, Topic = Attention.TopicOf(key) },
            // Larmet visar det själv, utom i en repris, där det inte finns några.
            quiet || weight == Weight.Alarm && !_hud.IsReplay);

    /// <summary>Raderna om en strid: en rapport från fronten, som börjar med klockslag och plats.</summary>
    private static bool IsFront(string key) => key.StartsWith("sammanstotning") || key.StartsWith("overfall") || key.StartsWith("anfall_");

    /// <summary>En rad utifrån. Den hamnar i loggen och sägs inte.</summary>
    public void Report(string line, TilePoint? at) => Add(new NewsItem(_hud.State.TickCount, line, at), quiet: true);

    /// <summary>En rad från rådgivaren som inte fick plats. Den hamnar i loggen.</summary>
    public void Missed(int tick, string name, string line) => Add(new NewsItem(tick, $"{name}: {line}", null), quiet: true);

    /// <summary>
    /// quiet: bara i loggen. first: går före det som väntar, för hur striden gick ska sägas medan man minns den. Småprat väntar aldrig: är det
    /// inte lugnt när det händer står det bara i loggen.
    /// </summary>
    private void Add(NewsItem item, bool quiet = false, bool first = false, bool now = false, bool keeps = false)
    {
        _news.Add(item);
        if (_news.Count > MostNews) _news.RemoveAt(0);
        // Har Sixten eller Major just förklarat samma sak räcker det.
        quiet |= item.Topic is { } topic && _hud.Order.Since(Voice.Advisor, topic) < Attention.Again && topic is not (Attention.Thicket or Attention.Battle);
        if (quiet || item.Weight == Weight.SmallTalk && (_left > 0 || _waiting.Count > 0 || !_hud.Order.May(Voice.Narrator, Weight.SmallTalk))) return;
        _waiting.Insert(first ? 0 : _waiting.Count, new Waiting(item, _clock, now, keeps));
        while (_waiting.Count(w => !w.Keeps && !w.Now) > MostWaiting) _waiting.Remove(_waiting.Where(w => !w.Keeps && !w.Now).MinBy(w => w.At)!);
    }

    /// <summary>
    /// Det som avgjorde matchen: raden tar plats genast, mitt på skärmen, och de som väntade är för gamla. Gränssnittet
    /// är undanplockat så länge (EndMoment).
    /// </summary>
    public void Announce(int tick, string line, TilePoint at)
    {
        _waiting.Clear();
        Add(new NewsItem(tick, line, at, Front: true), now: true);
        _left = 0;
    }

    /// <summary>Raden står mitt på skärmen i stället för mitt på kartan bredvid panelen.</summary>
    public bool IsAlone { get; set; }

    /// <summary>Mitt på det som är fritt mellan panelen och lappen om hallonsnåret, som är för bred för att ligga under raden.</summary>
    private float Middle => IsAlone ? 0 : (Hud.MapLeft - _hud.CornerWidth) / 2;

    /// <summary>Ett besked som inte hör till kriget, som att spelet är sparat. Hamnar inte i loggen.</summary>
    public void Notify(string line)
    {
        line = Tablet.Words(line);
        if (_left > 0 && _shown?.Text.Replace('\n', ' ') == line) return;
        // Raden som stod där får komma tillbaka efteråt: den kan ha sagt att det brinner.
        if (_left > Seconds / 2 && _shown?.At is not null) _waiting.Insert(0, _current!);
        _waiting.Insert(0, new Waiting(new NewsItem(_hud.State.TickCount, line, null), _clock, Now: true));
        _left = 0;
    }

    /// <summary>Får raden synas nu?</summary>
    private bool May(Waiting w) => w.Now || _hud.Order.May(Voice.Narrator, w.Item.Weight);

    public override void _Process(double delta)
    {
        _clock += delta;
        // Loggen ligger på samma ställe och har redan raden.
        if (_hud.NewsOpen && _waiting.All(w => w.Item.At is not null))
        {
            _waiting.Clear();
            _left = 0;
        }
        if (IsCrowded)
        {
            Visible = false;
            return;
        }
        _left -= delta;
        // Ett larm kom: raden går undan med en gång, och den som ingen hann läsa kommer tillbaka efteråt.
        if (_left > 0 && _hud.Order.AlarmShown && _current is { Now: false } cut)
        {
            if (_left > Seconds / 2) _waiting.Insert(0, cut);
            _left = 0;
            _hud.Order.Stops(Voice.Narrator);
        }
        if (_left > 0 && !IsAlone) PutUnder();
        // På telefonen kan lådan dras ut medan raden är framme, och då är det mindre plats.
        if (_left > 0 && Phone.IsOn && _shown is not null && (!Visible || _room != Room))
        {
            _text.Text = _shown.Text;
            Visible = true;
            Fit();
        }
        if (_left > 0) return;
        _waiting.RemoveAll(w => !w.Now && !w.Keeps && _clock - w.At > Attention.Stale);
        _current = _waiting.Find(May);
        Visible = _current is not null;
        if (_current is null) return;
        _shown = _current.Item;
        _waiting.Remove(_current);
        Spoken?.Invoke($"{Catalog.ShortClock(_hud.State.ClockAt(_shown.Tick))} Berättaren: {_shown.Text}");
        _text.Text = _shown.Text;
        _text.ThemeTypeVariation = _shown.Front ? Style.Report : Style.Story;
        _text.AddThemeFontSizeOverride("font_size", Style.Reading(_shown.Front ? Style.SmallSize : Phone.IsOn ? Style.TextSize : Style.HeadSize));
        Fit();
        // Ett besked läses på ett ögonblick.
        _left = _shown.At is null && _shown.Text.Length < 30 ? Seconds / 3 : Seconds;
        _hud.Order.Speaks(Voice.Narrator, _shown.Weight, _left);
        _hud.Order.Tells(Voice.Narrator, _shown.Topic);
        PutUnder();
    }

    /// <summary>Under larmen, när de syns samtidigt.</summary>
    private void PutUnder()
    {
        float top = IsAlone || _hud.AlarmBottom == 0 ? Top : _hud.AlarmBottom + 4;
        if (!Mathf.IsEqualApprox(top, OffsetTop)) (OffsetTop, OffsetBottom) = (top, top + Size.Y);
    }

    /// <summary>Så bred får raden vara, och så bred fick den vara när den delades.</summary>
    private float Room => IsAlone ? GetViewportRect().Size.X - 60 : GetViewportRect().Size.X - Hud.MapLeft - _hud.CornerWidth - 40;

    private float _room;

    /// <summary>
    /// På telefonen med lådan ute och lappen i hörnet utfälld finns det ingen plats kvar, ibland mindre än ingen. Raden väntar då de tio
    /// sekunder som lappen är utfälld.
    /// </summary>
    private bool IsCrowded => Phone.IsOn && Room < 180;

    /// <summary>En lång rad delas i två eller tre lika långa, så att den inte går ut över kartans kanter.</summary>
    private void Fit()
    {
        var font = _text.GetThemeFont("font");
        int size = _text.GetThemeFontSize("font_size");
        float Measure(string text) => font.GetStringSize(text, HorizontalAlignment.Left, -1, size).X;
        _room = Room;
        float room = Mathf.Min(620, _room), whole = Measure(_text.Text);
        if (whole > room)
        {
            string Split(float line)
            {
                string done = "", now = "";
                foreach (var word in _text.Text.Split(' '))
                {
                    if (now != "" && Measure($"{now} {word}") > Mathf.Min(line, room)) (done, now) = (done + now + "\n", word);
                    else now = now == "" ? word : $"{now} {word}";
                }
                return done + now;
            }

            float least = Mathf.Ceil(whole / room), line = whole / least * 1.06f;
            string split = Split(line);
            // Bredvid lådan på telefonen är raderna korta, och ett långt ord kan ge en rad för mycket. Då får de bli lite bredare.
            while (Phone.IsOn && line > 0 && line < room && split.Count(c => c == '\n') >= least) split = Split(line *= 1.06f);
            _text.Text = split;
        }
        // Rutan krymper runt mitten av kartan, inte runt sitt vänstra hörn.
        Size = Vector2.Zero;
        Place();
    }

    internal void Place() => OffsetLeft = OffsetRight = Middle;

    public override void _GuiInput(InputEvent e)
    {
        if (e is not InputEventMouseButton { Pressed: true }) return;
        if (_shown?.At is { } at) _hud.LookAt(WorldView.TileCenter(at));
        _left = 0;
        _hud.Order.Stops(Voice.Narrator);
        AcceptEvent();
    }
}

/// <summary>
/// Loggen: det berättaren har sagt, nyast överst. Den fälls ut under raden överst. Ett klick på en rad
/// flyttar kameran dit det hände.
/// </summary>
public partial class NewsPanel : PanelContainer
{
    private const float Width = 420, MostHeight = 330;

    private readonly Hud _hud;
    private readonly Narrator _narrator;
    private readonly VBoxContainer _list = new VBoxContainer().Fill();
    private readonly ScrollContainer _scroll = new() { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
    private NewsItem? _newest;

    public NewsPanel(Hud hud, Narrator narrator)
    {
        (_hud, _narrator) = (hud, narrator);
        Visible = false;
        Place();
    }

    internal void Place() => Position = new Vector2(Hud.MapLeft, Mathf.Max(52, _hud.AlarmBottom + 4));

    public override void _Ready()
    {
        _list.AddThemeConstantOverride("separation", 0);
        AddChild(_scroll.Rolling(_list));
    }

    public void Toggle()
    {
        Visible = !Visible;
        _newest = null;
        Refresh();
    }

    public void Refresh()
    {
        if (!Visible) return;
        // Ett larm får inget ligga på, och det kan komma medan loggen är uppe.
        Place();
        var newest = _narrator.News.Count > 0 ? _narrator.News[^1] : null;
        if (newest == _newest && _list.GetChildCount() > 0) return;
        _newest = newest;
        _list.Clear();
        if (newest is null) _list.AddChild(Style.Small("Inget att rapportera."));
        float height = 0;
        foreach (var item in _narrator.News.Reverse())
        {
            var row = Row(item);
            height += row.CustomMinimumSize.Y;
            _list.AddChild(row);
        }
        _scroll.CustomMinimumSize = new Vector2(Width, Mathf.Clamp(height, 24, MostHeight));
        _scroll.ScrollVertical = 0;
        Size = Vector2.Zero;
    }

    private Button Row(NewsItem item)
    {
        const float left = 92, textWidth = Width - 17 - left - 12;
        var b = new Button { ThemeTypeVariation = Style.FlatButton, FocusMode = FocusModeEnum.None };
        var time = Style.Text(Catalog.ShortClock(_hud.State.ClockAt(item.Tick)), 14, Style.Faded, Style.Report);
        time.Position = new Vector2(4, 6);
        string kind = item.Front ? Style.Report : Style.Story;
        int size = Style.Reading(item.Front ? Style.SmallSize : Style.TextSize);
        var text = Style.Wrapped(Style.Text(item.Text, size, kind: kind), textWidth);
        text.Position = new Vector2(left, 4);
        text.VerticalAlignment = VerticalAlignment.Top;
        float height = GetThemeFont("font", kind).GetMultilineStringSize(item.Text, HorizontalAlignment.Left, textWidth, size).Y;
        b.CustomMinimumSize = new Vector2(0, height + 12);
        b.With(time, text);
        b.Disabled = item.At is null;
        if (item.At is { } at) b.OnPress(() => _hud.LookAt(WorldView.TileCenter(at)));
        return b;
    }
}
