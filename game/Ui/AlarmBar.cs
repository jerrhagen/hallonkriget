using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Hallonkriget.Game.Audio;
using Hallonkriget.Game.View;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Advice;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Game.Ui;

/// <summary>
/// Larmen: de röda raderna överst på kartan när något går förlorat nu. En rad per slag, viktigast först, och på en telefon bara den
/// viktigaste. Ett tryck på en rad går dit, och det gör R också. Raden ligger kvar tills läget är över eller spelaren har varit där
/// (AlarmBook). Medan den syns väntar allt annat (Attention), och ingenting ligger på den.
///
/// Här räknas lägena ut, ur samma saker som ringarna på minikartan (Alarms). I en repris finns det inget att göra åt dem, och då finns inga
/// larm: berättaren säger sina rader i stället.
/// </summary>
public sealed partial class AlarmBar : VBoxContainer
{
    /// <summary>Så nära våra egna i strid är armén framme, och då är den inte på väg längre.</summary>
    private const int Arrived = 8;

    /// <summary>Så länge står det att gubben har gått hem. Det finns inget att göra åt det.</summary>
    private const double HeroSeconds = 12;

    /// <summary>Så stor del av tiden är kvar när ett förråd larmar en gång till.</summary>
    private const int LastPart = 3;

    private readonly Hud _hud;
    private readonly AlarmBook _book = new();
    private readonly List<Row> _rows = new();
    private double _since;

    /// <summary>Varje nytt larm, för den som spelar genom Regi.cs.</summary>
    public event Action<string>? Spoken;

    public AlarmBar(Hud hud)
    {
        _hud = hud;
        Visible = false;
        MouseFilter = MouseFilterEnum.Ignore;
        AnchorLeft = AnchorRight = 0.5f;
        GrowHorizontal = GrowDirection.Both;
        OffsetTop = Narrator.Top;
        AddThemeConstantOverride("separation", 2);
        // En text som bryts vet sin höjd först när den har fått sin bredd: först är den en bokstav bred och högre än skärmen. Rutan krymper så
        // fort raden har gjort det, och inte först vid nästa uppdatering. Det kan ändå bli en bildruta emellan, så den som läser hur långt ner
        // raderna når ska tåla ett för stort tal (HandBar.PlaceKeys).
        MinimumSizeChanged += () => Size = Vector2.Zero;
    }

    public override void _Ready()
    {
        for (int i = 0; i < (Phone.IsOn ? 1 : 3); i++)
        {
            var row = new Row(this);
            _rows.Add(row);
            AddChild(row);
            _hud.Card.Explain(row, c => c.Title("Larm").Line(Tablet.Point("Klicka, eller tryck på R, för att komma dit.", "Tryck för att komma dit.")), onlyHeld: true);
        }
    }

    public void Attach()
    {
        _book.Clear();
        Visible = false;
        Said = "";
    }

    /// <summary>Pågår ett läge som är värt ett larm, också om spelaren har varit där?</summary>
    public bool Any => _book.Any;

    /// <summary>Det som stod på raderna när de kom upp, utan tiden som räknas ner.</summary>
    public string Said { get; private set; } = "";
    private string _keys = "";

    public override void _Process(double delta) => _since += delta;

    /// <summary>Räknar om lägena. Anropas av gränssnittet några gånger i sekunden.</summary>
    public void Refresh(IReadOnlyList<Person> fighters)
    {
        bool raised = _book.Update(_since, Now(fighters), at => !_hud.Blocked && !_hud.Reading && !_hud.MapOpen && _hud.Sees(WorldView.TileCenter(at)));
        _since = 0;
        ShowRows();
        if (raised) GameAudio.Instance?.Play(Attention.AlarmSound);
        // Bara det som är nytt. Det som redan stod där har den som läser listan fått en gång.
        foreach (var alarm in _book.Untold(_rows.Count)) Spoken?.Invoke($"{Catalog.ShortClock(_hud.State.Clock)} Larm: {alarm.Text}");
    }

    private void ShowRows()
    {
        var rows = _book.Rows;
        Visible = rows.Count > 0;
        if (Visible)
        {
            string keys = string.Join(" ", rows.Take(_rows.Count).Select(r => r.Alarm.Key));
            if (keys != _keys) (_keys, Said) = (keys, string.Join(" ", rows.Take(_rows.Count).Select(r => r.Alarm.Text)));
        }
        else (_keys, Said) = ("", "");
        float room = GetViewportRect().Size.X - Hud.MapLeft - _hud.CornerWidth - 24;
        for (int i = 0; i < _rows.Count; i++)
        {
            _rows[i].Visible = i < rows.Count;
            if (i >= rows.Count) continue;
            // Den sista raden säger hur många det finns till, av alla slag.
            int more = i == _rows.Count - 1 ? rows.Skip(i).Sum(r => r.More + 1) - 1 : rows[i].More;
            _rows[i].Set(rows[i].Alarm, more, room);
        }
        if (!Visible) return;
        Size = Vector2.Zero;
        OffsetLeft = OffsetRight = (Hud.MapLeft - _hud.CornerWidth) / 2;
    }

    /// <summary>Hur långt ner raderna når mellan två x på skärmen. Raderna är olika breda, och bredvid en kort rad är det kartan.</summary>
    public float BottomBetween(float left, float right)
    {
        float bottom = 0;
        if (!Visible) return bottom;
        foreach (var row in _rows)
            if (row.Visible && row.GetGlobalRect() is var r && r.Position.X < right && r.End.X > left) bottom = Mathf.Max(bottom, r.End.Y);
        return bottom;
    }

    /// <summary>Tar spelaren till det viktigaste larmet som syns. Svarar false när det inte finns något.</summary>
    public bool Follow()
    {
        if (!Visible || _book.Rows.Count == 0) return false;
        Go(_book.Rows[0].Alarm);
        return true;
    }

    private void Go(Alarm alarm)
    {
        _hud.LookAt(WorldView.TileCenter(alarm.At));
        _book.Visited(alarm);
        ShowRows();
    }

    // ---- Lägena ----

    /// <summary>Låtsade larm, för att se raderna utan att vänta på ett krig: --larm=hus,arme,grupp (namnen i data/berattaren.json).</summary>
    public string[] Pretended { get; set; } = Array.Empty<string>();

    private Alarm Pretend(string key)
    {
        var s = _hud.State;
        string house = _hud.MyBuildings.FirstOrDefault()?.Def.Name ?? "Stugan";
        var at = new TilePoint(s.Map.Width / 2, s.Map.Height / 2);
        var kind = key switch { "hus" => AlarmKind.House, "djur" => AlarmKind.Birds, "snaret" => AlarmKind.Thicket, "grupp" => AlarmKind.Group, _ => key.StartsWith("arme") ? AlarmKind.Army : AlarmKind.Hero };
        return new Alarm(kind, "prov" + key, at, _hud.Lines.Say("larm." + key, 0, ("grannen", _hud.Called(_hud.Me)), ("hus", NarratorLines.Small(house)), ("de", "gässen"),
            ("vilka", "tjugo man och tio gäss"), ("tid", Advisor.When(80)), ("riktning", NarratorLines.QuarterOf(s, at, _hud.Me)), ("vi", "slangbellepojkarna"),
            ("plats", "vid hallonsnåret"), ("gubben", Catalog.HeroName(_hud.Data, _hud.Faction))), kind is AlarmKind.House or AlarmKind.Thicket ? 47 : -1);
    }

    private List<Alarm> Now(IReadOnlyList<Person> fighters)
    {
        var now = Pretended.Select(Pretend).ToList();
        var s = _hud.State;
        if (_hud.IsReplay || s.Winner >= 0 || s.Players[_hud.Me].Defeated || s.Mission is { Outcome: not Sim.Campaign.MissionOutcome.Ongoing }) return now;
        string Say(string key, params (string, string)[] fill) => _hud.Lines.Say("larm." + key, 0, fill);
        (string, string) House(Building b) => ("hus", NarratorLines.Small(b.Def.Name));

        // Var de på väg just dit kommer larmet i samma stund som klockan ringer, och tar marschens plats. Annars kan det vara någon som går förbi.
        var threatened = _hud.MyBuildings.Where(b => Alarms.IsThreatened(_hud, b) || b.CaptureTicks > 0 && _book.IsExpected(b.Id) && Alarms.Danger(_hud, b) is not null).ToList();
        foreach (var b in threatened)
        {
            var (ticks, limit) = Alarms.Danger(_hud, b)!.Value;
            byte who = b.CaptureTicks > 0 ? b.CaptureBy : b.SiegeBy;
            now.Add(new Alarm(b.Def.IsStorage ? AlarmKind.Store : AlarmKind.House, $"hus{b.Id}", b.Entrance, Say("hus", House(b), ("grannen", _hud.Called(who))),
                Math.Max(0, limit - ticks) / GameState.TicksPerSecond, b.Def.IsStorage && (limit - ticks) * LastPart <= limit ? 1 : 0, House: b.Id));
        }
        foreach (var b in _hud.MyBuildings.Where(b => Alarms.IsBesieged(b) && Alarms.Danger(_hud, b) is null))
        {
            var bird = s.People.Where(p => p.Owner == b.SiegeBy && p.Unit >= 0 && !_hud.Data.Units[p.Unit].TakesHouses).MinBy(p => Alarms.Apart(p.Tile, b.Entrance));
            now.Add(new Alarm(AlarmKind.Birds, $"djur{b.Id}", b.Entrance, Say("djur", House(b), ("de", bird is null ? "fåglar" : NarratorLines.UnitName(s, bird.Unit, bird.Owner)))));
        }
        if (s.HasThicketVictory && s.Thicket is { } a && s.ThicketHolder != GameMap.NoOwner && s.AreEnemies(s.ThicketHolder, _hud.Me)
            && s.JarsMade(s.ThicketHolder) >= _hud.Data.Thicket!.Jars && s.ThicketTicksLeft(s.ThicketHolder) is > 0 and <= Advisor.ThicketLate and var left)
            now.Add(new Alarm(AlarmKind.Thicket, "snaret", new TilePoint((a.X0 + a.X1) / 2, (a.Y0 + a.Y1) / 2), Say("snaret", ("grannen", _hud.Called(s.ThicketHolder))),
                left / GameState.TicksPerSecond, left <= 60 * GameState.TicksPerSecond ? 1 : 0));
        foreach (var army in _hud.Approaching)
        {
            // En utflykt är inget anfall, och den som är framme säger striden eller huset till om. Se Lookout.
            if (army.Count < Lookout.Least && army.House < 0 && s.Computer(army.Enemy) is null) continue;
            if (threatened.Any(b => b.CaptureBy == army.Enemy) || fighters.Any(p => Alarms.Apart(p.Tile, army.At) <= Arrived)) continue;
            string key = army.House >= 0 ? "arme_hus" : army.ToThicket ? "arme_snaret" : _hud.IsField ? "arme_falt" : "arme";
            var fill = new List<(string, string)> { ("vilka", Advisor.Force(s, army)), ("tid", Advisor.When(army.Seconds)), ("riktning", NarratorLines.QuarterOf(s, army.At, _hud.Me)) };
            if (army.House >= 0) fill.Add(House(s.Buildings[army.House]));
            now.Add(new Alarm(AlarmKind.Army, $"arme{army.Enemy}", army.At, Say(key, fill.ToArray()), House: army.House));
        }
        if (s.People.FirstOrDefault(p => p.Owner == _hud.Me && p.Unit >= 0 && _hud.Data.Units[p.Unit].Hero) is { } hero)
        {
            var name = ("gubben", Catalog.HeroName(_hud.Data, _hud.Faction));
            if (hero.Job is PersonJob.ToHome or PersonJob.Resting) now.Add(new Alarm(AlarmKind.Hero, "gubben", hero.Tile, Say("gubben_nere", name), Stage: 1, Most: HeroSeconds));
            else if (fighters.Contains(hero) && _hud.MoodPercent(new[] { hero }) < GroupStatus.HungryBelow)
                now.Add(new Alarm(AlarmKind.Hero, "gubben", hero.Tile, Say("gubben_trott", name, ("plats", NarratorLines.PlaceOf(s, hero.Tile, _hud.Me)))));
        }
        foreach (int id in fighters.Select(p => p.Group).Where(g => g >= 0).Distinct())
        {
            var g = s.Groups[id];
            // Samma gräns som skylten över gruppen, så att larmet och kartan säger detsamma.
            if (_hud.Data.Units[g.Unit] is not { Hero: false, Server: false, Recruits: > 0 } unit || !GroupStatus.IsTired(_hud, g)) continue;
            var at = s.GroupMiddle(g);
            now.Add(new Alarm(AlarmKind.Group, $"grupp{id}", at, Say("grupp", ("vi", NarratorLines.UnitName(unit, _hud.Faction)), ("plats", NarratorLines.PlaceOf(s, at, _hud.Me)))));
        }
        return now;
    }

    /// <summary>En rad: varningstecknet, vad det är, hur många till och tiden som är kvar.</summary>
    private sealed partial class Row : PanelContainer
    {
        private readonly AlarmBar _bar;
        private readonly Label _text = Style.Text("", Style.HeadSize, Style.OnAlarm, Style.Head), _more = Style.Text("", Style.TextSize, Style.OnAlarm), _time = Style.Text("", Style.HeadSize, Style.OnAlarm);
        private readonly StyleBox _still = Style.Alarm(false), _pointed = Style.Alarm(true);
        private Alarm? _alarm;
        private string _shown = "";
        private float _room;

        public Row(AlarmBar bar)
        {
            _bar = bar;
            Visible = false;
            MouseDefaultCursorShape = CursorShape.PointingHand;
            SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
            CustomMinimumSize = new Vector2(0, Phone.Tall(0));
            MouseEntered += () => AddThemeStyleboxOverride("panel", _pointed);
            MouseExited += () => AddThemeStyleboxOverride("panel", _still);
        }

        public override void _Ready()
        {
            AddThemeStyleboxOverride("panel", _still);
            var row = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
            row.AddThemeConstantOverride("separation", 8);
            _text.VerticalAlignment = VerticalAlignment.Center;
            // Siffrorna är lika breda, så raden ligger still medan tiden går.
            _time.CustomMinimumSize = new Vector2(38, 0);
            _time.HorizontalAlignment = HorizontalAlignment.Right;
            AddChild(row.With(new IconView(Icons.Symbol("varning"), 28), _text, _more, _time));
        }

        public void Set(Alarm alarm, int more, float room)
        {
            _alarm = alarm;
            _time.Visible = alarm.Left >= 0;
            if (_time.Visible) _time.Text = Goals.Clock(alarm.Left * GameState.TicksPerSecond);
            _more.Visible = more > 0;
            if (_more.Visible) _more.Text = $"+{more}";
            // Det som är runt texten: ramen, tecknet, tiden och hur många till.
            float space = Mathf.Max(120, room - 28 - 32 - (_time.Visible ? 46 : 0) - (_more.Visible ? 34 : 0));
            if (alarm.Text == _shown && Mathf.IsEqualApprox(space, _room)) return;
            (_shown, _room) = (alarm.Text, space);
            int size = Style.Reading(Phone.IsOn ? Style.TextSize : Style.HeadSize);
            _text.AddThemeFontSizeOverride("font_size", size);
            _text.Text = alarm.Text;
            float whole = Style.FontOf(Style.Head).GetStringSize(alarm.Text, HorizontalAlignment.Left, -1, size).X + 2;
            _text.AutowrapMode = whole > space ? TextServer.AutowrapMode.WordSmart : TextServer.AutowrapMode.Off;
            _text.CustomMinimumSize = new Vector2(Mathf.Min(whole, space), 0);
            Size = Vector2.Zero;
        }

        public override void _GuiInput(InputEvent e)
        {
            if (e is not InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true } || _alarm is not { } alarm) return;
            AcceptEvent();
            _bar.Go(alarm);
        }
    }
}
