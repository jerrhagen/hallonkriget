using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Campaign;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Game.Ui;

/// <summary>
/// Utbildningen: kön med sex platser och alla yrken under samma rubriker som husen i byggfliken. Används både i folkfliken, för alla
/// Lillstugor tillsammans, och när en Lillstuga är vald. Trettio små figurer i mössa går inte att skilja åt, så knappen är
/// huset där den arbetar, med figuren i hörnet, i samma ordning som husen. Namnet står på en lapp när man pekar.
/// </summary>
public partial class SchoolView : VBoxContainer
{
    private const int Columns = 5;
    private static int Places => Phone.Abreast(Hud.InnerWidth, 6);

    /// <summary>Så många ställer sig i kön med skift nere, som i logen.</summary>
    private const int ManyAtOnce = 5;
    private static float CellHeight => Phone.Tall(38);
    private static float Place => Phone.IsOn ? Hud.InnerWidth / Places : 39.5f;
    private const float Cell = 48, FigureSize = 34, ButtonFigure = 35, HouseSize = 33, HeadSize = 25;

    private readonly Hud _hud;
    private readonly Building? _only;
    private readonly HBoxContainer _queue = new();
    private readonly Meter _progress = new("gul");
    private readonly List<Action> _live = new();
    private string _queueShape = "-";

    public SchoolView(Hud hud, Building? only)
    {
        _hud = hud;
        _only = only;
        SizeFlagsHorizontal = SizeFlags.ExpandFill;
        AddThemeConstantOverride("separation", 4);
        _queue.AddThemeConstantOverride("separation", Phone.IsOn ? 0 : 3);
        _queue.CustomMinimumSize = new Vector2(0, Phone.Tall(Place));
        AddChild(_queue);
        AddChild(_progress);

        var groups = new VBoxContainer();
        groups.AddThemeConstantOverride("separation", 1);
        var shown = Catalog.ProfessionGroups(hud.Data, hud.Faction).Select(g => (g.Name, Here: g.Professions.Where(HasUse).ToList())).Where(g => g.Here.Count > 0).ToList();
        for (int i = 0; i < shown.Count; i++)
        {
            // Två små grupper delar rad, som i byggfliken.
            if (i > 0 && i + 1 < shown.Count && shown[i].Here.Count + shown[i + 1].Here.Count <= Columns - 1)
            {
                var row = new HBoxContainer();
                row.AddThemeConstantOverride("separation", 12);
                groups.AddChild(row.With(Group(shown[i].Name, shown[i].Here).Fill(), Group(shown[i + 1].Name, shown[i + 1].Here).Fill()));
                i++;
            }
            else groups.AddChild(Group(shown[i].Name, shown[i].Here));
        }
        AddChild(groups);
    }

    private VBoxContainer Group(string name, List<ProfessionDef> professions)
    {
        var grid = new GridContainer { Columns = Columns };
        grid.AddThemeConstantOverride("v_separation", 2);
        foreach (var p in professions) grid.AddChild(ProfessionButton(p));
        var group = new VBoxContainer();
        group.AddThemeConstantOverride("separation", 0);
        return group.With(new SectionTitle(name), grid);
    }

    /// <summary>Finns det något hus för yrket i den här matchen? I ett uppdrag är en del av dem låsta.</summary>
    private bool HasUse(ProfessionDef p) => p.Role switch
    {
        PersonRole.Worker => _hud.Data.Buildings.Any(b => b.Worker == p.Id && _hud.InPlay(b)),
        PersonRole.Recruit => _hud.Data.Buildings.Any(b => b.Barracks && _hud.InPlay(b)),
        _ => true,
    };

    private List<Building> Schools() => _only is not null
        ? new List<Building> { _only }
        : _hud.MyBuildings.Where(b => b.Def.School is not null && b.Stage == BuildingStage.Done && !b.IsTaken).ToList();

    /// <summary>Lillstugan med kortast kö, eller null när ingen finns eller alla köer är fulla.</summary>
    public static Building? WithRoom(Hud hud, IEnumerable<Building> schools) =>
        schools.Where(b => hud.Waiting.Queue(b).Count < b.Def.School!.QueueLimit).MinBy(b => hud.Waiting.Queue(b).Count);

    public void Refresh()
    {
        var schools = Schools();
        var waiting = schools.SelectMany(s => _hud.Waiting.Queue(s).Select((p, i) => new Pupil(s, i, p))).ToList();
        string shape = string.Join(",", waiting.Select(w => $"{w.School.Id}{w.Profession.Id}{w.Taught}{_hud.State.HasToolFor(w.School, w.Profession)}")) + schools.Count;
        if (shape != _queueShape)
        {
            _queueShape = shape;
            BuildQueue(schools, waiting);
        }
        _progress.Visible = schools.Count > 0;
        var busy = schools.FirstOrDefault(s => s.Training >= 0);
        _progress.Value = busy is null ? 0 : 100 - busy.CycleTicksLeft * 100.0 / busy.Def.School!.Ticks;
        foreach (var update in _live) update();
    }

    /// <summary>En plats i en av köerna. Den första lärs upp just nu om utbildningen har börjat.</summary>
    private readonly record struct Pupil(Building School, int Index, ProfessionDef Profession)
    {
        public bool Taught => Index == 0 && School.Training >= 0;
    }

    private void BuildQueue(List<Building> schools, List<Pupil> waiting)
    {
        _queue.Clear();
        if (schools.Count == 0)
        {
            _queue.AddChild(Style.Text("Ingen Lillstuga än", Style.SmallSize, Style.Red));
            return;
        }
        for (int i = 0; i < Places; i++)
        {
            // En plats i kön: tom ruta tills någon väntar på den.
            if (i >= waiting.Count)
            {
                var empty = new Panel { CustomMinimumSize = new Vector2(Place, Place), Modulate = new Color(1, 1, 1, 0.45f), MouseFilter = MouseFilterEnum.Ignore };
                empty.AddThemeStyleboxOverride("panel", Style.Nine("knapp_liten_avstangd"));
                _queue.AddChild(empty);
                continue;
            }
            var place = waiting[i];
            var b = IconButton.WithPicture(new DollIcon(Icons.Figure(place.Profession, _hud.Faction), FigureSize), Place);
            if (i == Places - 1 && waiting.Count > Places) b.Mark = $"+{waiting.Count - Places}";
            (b.Disabled, b.Bright) = (place.Taught, true);
            bool lacksTool = !place.Taught && !_hud.State.HasToolFor(place.School, place.Profession);
            b.Dim = lacksTool;
            b.OnPress(() => _hud.Submit(CommandType.CancelTraining, place.School.Id, place.Index + 1));
            _hud.Card.Explain(b, c => c.Title(place.Profession.Name).Line(place.Taught ? "Lärs upp just nu." : "Klicka för att ta bort ur kön.")
                .Line(lacksTool ? "Väntar på ett verktyg. De som inte behöver något går före." : "", Style.Red));
            _queue.AddChild(b);
        }
    }

    private IconButton ProfessionButton(ProfessionDef profession)
    {
        var house = _hud.Data.Buildings.FirstOrDefault(d => profession.Role == PersonRole.Recruit ? d.Barracks : profession.Role == PersonRole.Worker && d.Worker == profession.Id && d.AllowedFor(_hud.Faction));
        string figure = Icons.Figure(profession, _hud.Faction);
        IconButton b;
        if (profession.Role == PersonRole.Worker && house is not null && Icons.House(house, _hud.Faction) is { } picture)
        {
            b = new IconButton(picture, Cell) { IconSize = HouseSize, Shift = new Vector2(-6, 2) };
            var head = new DollIcon(figure, HeadSize) { Position = new Vector2(Cell - HeadSize, -1) };
            b.AddChild(head);
            _live.Add(() => head.Modulate = new Color(1, 1, 1, b.Disabled && !b.Bright ? Style.Dim : 1));
        }
        else b = IconButton.WithPicture(new DollIcon(figure, ButtonFigure), Cell);
        b.CustomMinimumSize = new Vector2(Cell, CellHeight);
        // Kön räknar med det som just har beställts (Waiting), så fem på en gång fyller den och inte mer.
        void Train(int count)
        {
            for (int i = 0; i < count; i++)
                if (WithRoom(_hud, Schools()) is { } school) _hud.Submit(CommandType.Train, school.Id, profession.Index);
        }
        b.OnPress(() => Train(Input.IsKeyPressed(Key.Shift) ? ManyAtOnce : 1));
        _live.Add(() =>
        {
            int count = Count(profession);
            b.Mark = count > 0 || Vacant(profession) > 0 ? count.ToString() : "";
            b.MarkColor = Vacant(profession) > 0 ? Style.Red : Style.Ink;
            b.Bright = count > 0;
            b.Circled = _hud.IsAdvised(ConditionKind.Profession, profession.Index);
            b.Disabled = WithRoom(_hud, Schools()) is null;
        });
        _hud.Card.Explain(b, c =>
        {
            c.Title(profession.Name).About(BookTopic.Of(profession)).Cost(Price(profession));
            int vacant = Vacant(profession);
            if (vacant > 0) c.Line(vacant == 1 ? "Ett hus står utan." : $"{vacant} hus står utan.", Style.Red);
            c.Line(Task(profession)).Line(profession.Role == PersonRole.Worker || c.IsHeld ? "" : "Skift ger fem.");
            if (Schools().Count > 0 && WithRoom(_hud, Schools()) is null) c.Line("Kön är full. Den blir kortare när någon är utlärd.", Style.Red);
            if (Schools().Count > 0 && _hud.State.Population(_hud.Me) >= _hud.State.Beds(_hud.Me)) c.Line("Ingen ledig säng. Bygg en bod.", Style.Red);
            if (!c.IsHeld) return;
            int queued = Queued(profession).Count();
            c.Line(queued > 0 ? $"{queued} i kö." : "", Style.Ink)
                .Count(by => { if (by > 0) Train(by); else for (int i = 0; i > by; i--) DropLast(profession); }, queued > 0, WithRoom(_hud, Schools()) is not null, ManyAtOnce);
        });
        return b;
    }

    /// <summary>De som väntar på att bli ett yrke, utom den som redan lärs upp.</summary>
    private IEnumerable<Pupil> Queued(ProfessionDef profession) =>
        Schools().SelectMany(s => _hud.Waiting.Queue(s).Select((p, i) => new Pupil(s, i, p))).Where(p => p.Profession == profession && !p.Taught);

    private void DropLast(ProfessionDef profession)
    {
        if (Queued(profession).LastOrDefault() is { School: { } school } last) _hud.Submit(CommandType.CancelTraining, school.Id, last.Index + 1);
    }

    /// <summary>Kaffe, eller surrogat om det bara finns det, och ett verktyg för den som behöver.</summary>
    private IEnumerable<GoodAmount> Price(ProfessionDef profession)
    {
        var ways = _hud.Data.Buildings.First(b => b.School is not null).School!.Pay;
        var way = ways.FirstOrDefault(w => w.All(a => _hud.InStorage(a.Good) >= a.Count)) ?? ways[0];
        return profession.Tool < 0 ? way : way.Append(new GoodAmount(profession.Tool, 1));
    }

    private string Task(ProfessionDef profession) => profession.Role switch
    {
        PersonRole.Carrier => profession.For(_hud.Faction).Load is > 1 and var load
            ? $"Bär varor mellan husen, {NarratorLines.Word(load)} av samma slag åt gången." : "Bär varor mellan husen, en i taget.",
        PersonRole.Laborer => "Bygger hus och trampar stigar.",
        PersonRole.Recruit => "Väntar i logen på utrustning.",
        _ => $"Arbetar i {string.Join(" och ", _hud.Data.Buildings.Where(d => d.Worker == profession.Id && d.AllowedFor(_hud.Faction)).Select(d => d.Name))}.",
    };

    private int Count(ProfessionDef profession) => _hud.State.People.Count(p => p.Owner == _hud.Me && p.Role == profession.Role &&
        (profession.Role != PersonRole.Worker || p.Profession == profession.Id));

    /// <summary>Färdiga hus som saknar arbetaren, utöver dem som någon i kön eller någon ledig kan ta. En utkik saknar ingen.</summary>
    private int Vacant(ProfessionDef profession)
    {
        if (profession.Role != PersonRole.Worker) return 0;
        int houses = _hud.MyBuildings.Count(b => b.Def.Worker == profession.Id && b.Stage == BuildingStage.Done && _hud.Eyes.Lookout(b.Def) == 0);
        int coming = _hud.MyBuildings.Sum(b => _hud.Waiting.Queue(b).Count(q => q == profession));
        return Math.Max(0, houses - Count(profession) - coming);
    }
}
