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

/// <summary>En rad i loggen: när och var det hände.</summary>
public sealed record NewsItem(int Tick, string Text, TilePoint? At);

/// <summary>
/// Berättarrösten: en rad i journalfilmsstil överst på skärmen när något händer. Den jämför
/// tillståndet med hur det såg ut tick innan. En rad i taget, och den försvinner av sig själv. Ett klick på
/// raden flyttar kameran dit det hände. Allt den har sagt finns i News, som loggen (NewsPanel) visar.
/// </summary>
public partial class Narrator : PanelContainer
{
    private const double Seconds = 8;

    /// <summary>Så lång speltid ska det ha varit lugnt innan en ny sammanstötning är värd en rad.</summary>
    private const int CalmTicks = 60 * GameState.TicksPerSecond;

    /// <summary>Så långt bort kan den stå som man slåss med: vedkatapulten når längst, åtta rutor.</summary>
    private const int FoeReach = 10;

    private const int MostNews = 60;

    private readonly Hud _hud;
    private readonly Label _text = Style.Heading("");
    private readonly Queue<NewsItem> _waiting = new();
    private readonly List<NewsItem> _news = new();
    private IMatch? _match;
    private NewsItem? _shown;
    private double _left;
    private bool _anyHouse, _anySoldier;
    private int _lastClash = -CalmTicks, _day;
    private int _out;
    private readonly Dictionary<int, int> _taken = new();

    /// <summary>Uppdragets händelser som redan är berättade.</summary>
    private readonly HashSet<int> _told = new();

    /// <summary>Varje rad, för den som spelar genom Regi.cs.</summary>
    public event Action<string>? Spoken;

    public NarratorLines Lines { get; } = NarratorLines.Load();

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
        OffsetLeft = OffsetRight = Hud.PanelWidth / 2;
        OffsetTop = 64;
    }

    /// <summary>Börjar från hur det är nu: det som redan har hänt berättas inte igen.</summary>
    public void Attach()
    {
        if (_match is not null) _match.Ticked -= OnTick;
        _match = _hud.Match;
        _match.Ticked += OnTick;
        _waiting.Clear();
        _news.Clear();
        _shown = null;
        _left = 0;
        _taken.Clear();
        foreach (var b in _hud.State.Buildings.Where(b => b.IsTaken)) _taken[b.Id] = b.TakenBy;
        _anyHouse = FirstHouse() is not null;
        _anySoldier = Soldiers().Any();
        _lastClash = Fighters().Any() ? _hud.State.TickCount : -CalmTicks;
        _day = GameClock.Day(_hud.State.TickCount);
        _out = NeighboursOut();
        _told.Clear();
        if (_hud.State.Mission is { } mission)
            for (int i = 0; i < mission.FiredAt.Length; i++) if (mission.FiredAt[i] >= 0) _told.Add(i);
    }

    private int NeighboursOut() => _hud.State.Players.Count(p => p.Id != _hud.Me && p.Defeated);

    public override void _ExitTree()
    {
        if (_match is not null) _match.Ticked -= OnTick;
    }

    private Building? FirstHouse() => _hud.MyBuildings.FirstOrDefault(b => b.Def.Buildable && !b.Def.IsWall && b.Stage == BuildingStage.Done);

    private IEnumerable<Person> Soldiers() => _hud.State.People.Where(p => p.Owner == _hud.Me && p.Unit >= 0 && !_hud.Data.Units[p.Unit].Hero);

    private IEnumerable<Person> Fighters() => _hud.State.People.Where(p => p.Owner == _hud.Me && p.CombatTicks > 0 && IsNearFoe(p));

    /// <summary>
    /// Finns det någon att slåss med? Den som blir utan kaffe räknas av kärnan som slagen en stund, fast ingen
    /// fiende är i närheten.
    /// </summary>
    private bool IsNearFoe(Person p) => p.Foe >= 0 || _hud.State.People.Any(q => q.Owner != _hud.Me && q.Unit >= 0 && !q.Inside &&
        Math.Max(Math.Abs(q.Tile.X - p.Tile.X), Math.Abs(q.Tile.Y - p.Tile.Y)) <= FoeReach);

    private void OnTick()
    {
        int tick = _hud.State.TickCount;
        // Händelserna finns bara i ticket då de sker. Alla som blev utan kaffe blir det i samma tick.
        foreach (var e in _hud.State.Events)
        {
            if (e.Kind != GameEventKind.NoCoffee || e.Player != _hud.Me) continue;
            Tell("utan_kaffe", e.At);
            break;
        }
        if (tick % GameState.TicksPerSecond != 0) return;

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
        if (Fighters().FirstOrDefault() is { } fighter)
        {
            if (tick - _lastClash >= CalmTicks) TellClash(fighter);
            _lastClash = tick;
        }
        if (GameClock.Day(tick) is var day && day != _day)
        {
            _day = day;
            if (GameClock.IsSunday(tick)) Tell("sondag", null);
        }
        if (NeighboursOut() is var gone && gone != _out)
        {
            _out = gone;
            // När den sista är ute tar slutscenen vid.
            if (_hud.State.Winner < 0) Tell("granne_ute", null);
        }
        foreach (var b in _hud.State.Buildings)
        {
            int before = _taken.GetValueOrDefault(b.Id, -1), now = b.IsTaken ? b.TakenBy : -1;
            if (before == now) continue;
            _taken[b.Id] = now;
            var name = ("hus", NarratorLines.Small(b.Def.Name));
            if (now == _hud.Me) Tell("tagit_hus", b.Entrance, name);
            else if (now >= 0 && b.Owner == _hud.Me) Tell("forlorat_hus", b.Entrance, name);
            else if (now < 0 && b.Owner == _hud.Me) Tell("ater_hus", b.Entrance, name);
        }
    }

    /// <summary>Det som har hänt i uppdraget sedan sist, med raderna ur dess fil.</summary>
    private void TellMission()
    {
        if (_hud.State.Mission is not { } mission) return;
        for (int i = 0; i < mission.FiredAt.Length; i++)
        {
            if (mission.FiredAt[i] < 0 || !_told.Add(i) || mission.Mission.Events[i] is not { Say.Length: > 0 } e) continue;
            Add(new NewsItem(_hud.State.TickCount, e.Say, e.Wave.Length > 0 ? e.Wave[0].At : null));
        }
    }

    private void TellClash(Person ours)
    {
        // Helst en soldat: en bärare som blir jagad är ett överfall, inte en sammanstötning.
        var front = Fighters().FirstOrDefault(p => p.Unit >= 0) ?? ours;
        var foe = _hud.State.People.FirstOrDefault(p => p.Id == front.Foe) ?? _hud.State.People
            .Where(p => p.Owner != _hud.Me && p.Unit >= 0 && !p.Inside)
            .MinBy(p => Math.Max(Math.Abs(p.Tile.X - front.Tile.X), Math.Abs(p.Tile.Y - front.Tile.Y)));
        // Gubbarna har namn.
        string Unit(Person? p) => p is not { Unit: >= 0 } ? "" : !_hud.Data.Units[p.Unit].Hero ? NarratorLines.Small(_hud.Data.Units[p.Unit].Name)
            : _hud.State.Players[p.Owner].Faction == Faction.Torpet ? "Algot" : "Holger";
        string clock = Catalog.Clock(_hud.State.TickCount).Split(' ')[1].Replace(':', '.');
        string key = Unit(foe) == "" ? "sammanstotning_okand" : front.Unit < 0 ? "overfall" : "sammanstotning";
        Tell(key, front.Tile, ("tid", clock), ("plats", NarratorLines.PlaceOf(_hud.State, front.Tile, _hud.Me)),
            ("vi", front.Unit < 0 ? "vårt folk" : Unit(front)), ("de", Unit(foe)));
    }

    private void Tell(string key, TilePoint? at, params (string, string)[] fill)
    {
        Add(new NewsItem(_hud.State.TickCount, Lines.Say(key, _hud.State.TickCount / GameState.TicksPerSecond, fill), at));
    }

    private void Add(NewsItem item)
    {
        _news.Add(item);
        if (_news.Count > MostNews) _news.RemoveAt(0);
        // Mer än två i kö hinner bli gammalt.
        if (_waiting.Count < 2) _waiting.Enqueue(item);
    }

    /// <summary>Ett besked som inte hör till kriget, som att spelet är sparat. Hamnar inte i loggen.</summary>
    public void Notify(string line)
    {
        _waiting.Clear();
        _waiting.Enqueue(new NewsItem(_hud.State.TickCount, line, null));
        _left = 0;
    }

    public override void _Process(double delta)
    {
        // Loggen ligger på samma ställe och har redan raden.
        if (_hud.NewsOpen && _waiting.All(n => n.At is not null))
        {
            _waiting.Clear();
            _left = 0;
        }
        _left -= delta;
        if (_left > 0) return;
        Visible = _waiting.Count > 0;
        if (!Visible) return;
        _shown = _waiting.Dequeue();
        Spoken?.Invoke($"{Catalog.ShortClock(_shown.Tick)} Berättaren: {_shown.Text}");
        _text.Text = _shown.Text;
        Fit();
        _left = Seconds;
    }

    /// <summary>En lång rad delas i två eller tre lika långa, så att den inte går ut över kartans kanter.</summary>
    private void Fit()
    {
        var font = GetThemeDefaultFont();
        float Measure(string text) => font.GetStringSize(text, HorizontalAlignment.Left, -1, 16).X;
        float room = Mathf.Min(620, GetViewportRect().Size.X - Hud.PanelWidth - 60), whole = Measure(_text.Text);
        if (whole > room)
        {
            float line = whole / Mathf.Ceil(whole / room) * 1.06f;
            string done = "", now = "";
            foreach (var word in _text.Text.Split(' '))
            {
                if (now != "" && Measure($"{now} {word}") > Mathf.Min(line, room)) (done, now) = (done + now + "\n", word);
                else now = now == "" ? word : $"{now} {word}";
            }
            _text.Text = done + now;
        }
        // Rutan krymper runt mitten av kartan, inte runt sitt vänstra hörn.
        Size = Vector2.Zero;
        OffsetLeft = OffsetRight = Hud.PanelWidth / 2;
    }

    public override void _GuiInput(InputEvent e)
    {
        if (e is not InputEventMouseButton { Pressed: true }) return;
        if (_shown?.At is { } at) _hud.LookAt(WorldView.TileCenter(at));
        _left = 0;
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
        Position = new Vector2(Hud.PanelWidth, 52);
    }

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
        const int size = 14;
        const float left = 92, textWidth = Width - 17 - left - 12;
        var b = new Button { ThemeTypeVariation = Style.FlatButton, FocusMode = FocusModeEnum.None };
        var time = Style.Text(Catalog.ShortClock(item.Tick), 13, Style.Faded);
        time.Position = new Vector2(6, 5);
        var text = Style.Wrapped(Style.Text(item.Text, size), textWidth);
        text.Position = new Vector2(left, 4);
        text.VerticalAlignment = VerticalAlignment.Top;
        float height = GetThemeDefaultFont().GetMultilineStringSize(item.Text, HorizontalAlignment.Left, textWidth, size).Y;
        b.CustomMinimumSize = new Vector2(0, height + 12);
        b.With(time, text);
        b.Disabled = item.At is null;
        if (item.At is { } at) b.OnPress(() => _hud.LookAt(WorldView.TileCenter(at)));
        return b;
    }
}
