using System.Linq;
using Godot;
using Hallonkriget.Game.Audio;
using Hallonkriget.Game.Ui;
using Hallonkriget.Sim;

namespace Hallonkriget.Game.View;

/// <summary>
/// Radion i köksfönstret. Den står alltid där, och den som är nära den egna stugan medan det är lugnt hör en vals genom en högtalare
/// stor som ett tefat. Den som då zoomar in på fönstret och väntar får också veta vad de säger på den sommaren 1958, ett par rader om
/// dagen (RadioHours). Raderna blandas av matchens frö och alla kommer innan någon kommer igen.
///
/// Raden är liten och ligger bredvid fönstret, aldrig på något annat som ska läsas. Får den inte plats säger radion inget.
/// </summary>
public sealed class RadioSecret : Secret
{
    /// <summary>Härifrån hörs musiken, och härifrån talet. 2 är närmast (CameraGlide).</summary>
    private const float HeardFrom = 1.15f, SeenFrom = 1.6f;

    /// <summary>Så bred är raden, och så långt från fönstret och från annat papper ligger den. I skärmens enheter.</summary>
    private const float Width = 200, Beside = 12, Air = 6;

    private readonly RadioHours _hours = new();
    private readonly PanelContainer _paper;
    private readonly Label _text;
    private readonly int[] _order;
    private bool _forced, _rush;
    private Node2D? _set;
    private int _house = -1;

    public RadioSecret(Secrets all) : base(all)
    {
        var random = all.Dice(12);
        _order = Enumerable.Range(0, all.Texts.Radio.Length).ToArray();
        // Juristen måste komma före att juristen har gått hem, så listan börjar på olika ställen i stället för att blandas helt.
        int from = (int)(random.Next() * _order.Length);
        _order = _order.Select(i => (i + from) % _order.Length).ToArray();
        _paper = new PanelContainer { Visible = false, MouseFilter = Control.MouseFilterEnum.Ignore, Theme = Style.Build() };
        _paper.AddThemeStyleboxOverride("panel", Style.Nine("pratbubbla"));
        _text = Style.Wrapped(Style.Tale("", Style.Reading(Style.SmallSize)), Width);
        _text.AddThemeConstantOverride("line_spacing", -4);
        _text.HorizontalAlignment = HorizontalAlignment.Center;
        _text.MouseFilter = Control.MouseFilterEnum.Ignore;
        _paper.AddChild(_text);
        all.Sky.AddChild(_paper);
    }

    public override string Name => "radion";

    private BuildingView? House => All.HomeOf(All.Match.LocalPlayer) is { } home ? World.HouseOf(home.Id) : null;

    /// <summary>Köksfönstret: det längst till vänster på nedre våningen. Där är det fritt bredvid huset för papperet.</summary>
    private static Rect2? Kitchen(BuildingView house)
    {
        Rect2? best = null;
        foreach (var w in house.Windows)
            if (best is not { } b || w.End.Y > b.End.Y + 20 || w.End.Y > b.End.Y - 20 && w.Position.X < b.Position.X) best = w;
        return best;
    }

    /// <summary>Köksfönstret, om det är nära nog att höra musiken: inzoomat, i bilden och lugnt.</summary>
    private Rect2? Window()
    {
        if (All.Zoom < HeardFrom || All.HasVisitors || !_forced && !All.IsCalm || House is not { } house || Kitchen(house) is not { } window) return null;
        return All.View.Grow(-Mathf.Min(All.View.Size.X, All.View.Size.Y) * 0.12f).HasPoint(window.GetCenter()) ? window : null;
    }

    /// <summary>Radion på fönsterbrädan, så länge huset står.</summary>
    private void Place()
    {
        var house = House;
        if ((house?.Building.Id ?? -1) == _house) return;
        _set?.QueueFree();
        (_set, _house) = (null, house?.Building.Id ?? -1);
        if (house is null || Kitchen(house) is not { } w) return;
        // Noden står vid väggens fot, så att det som går framför huset också går framför radion.
        World.Objects.AddChild(_set = new Node2D { Position = new Vector2(w.GetCenter().X - 2, house.Front + 0.5f) });
        float up = w.End.Y - 1 - Lay.Point(_set.Position).Y;
        var radio = SecretArt.Node("radio");
        radio.Position = new Vector2(0, up);
        _set.AddChild(radio);
        _set.AddChild(new Glow(new Vector2(6, up - 10), 26, Glow.Flame, 0.8f, 0));
    }

    /// <summary>Var radion syns, i bild.</summary>
    private Vector2? Set => _set is { } s ? Lay.Point(s.Position) + s.GetChild<Node2D>(0).Position : null;

    public override string? HintAt(Vector2 at) => Set is { } set && new Rect2(set - new Vector2(12, 15), new Vector2(24, 16)).HasPoint(Lay.Point(at)) ? "radio" : null;

    public override void Show(float seconds)
    {
        Place();
        var window = Window();
        GameAudio.Instance?.Radio(window is not null && All.Match.Speed > 0 ? window.Value.GetCenter() : null, (float)World.GetProcessDeltaTime());
        // Den som bygger, läser eller har lådan framme lyssnar inte. Inte heller den som bara far förbi.
        bool listens = window is { } near && All.Zoom >= SeenFrom && All.IsInTheMiddle(near.GetCenter()) && (_forced || All.HasNothingElse && All.Still > 1);
        if (_hours.Update(_rush ? RadioHours.Listens : seconds, _forced ? int.MaxValue : Now, _forced ? _hours.Line : GameClock.Day(State.Clock), listens))
        {
            _rush = false;
            _text.Text = All.Texts.Radio[_order[_hours.Line % _order.Length]];
            _paper.Size = Vector2.Zero;
        }
        _paper.Visible = _hours.Speaks && window is { } at && FindRoom(at);
        if (!_paper.Visible) return;
        var w = window!.Value;
        _paper.Modulate = new Color(1, 1, 1, Mathf.Clamp(Mathf.Min(_hours.Shown * 4, (RadioHours.Reads - _hours.Shown) * 3), 0, 1));
        if (seconds > 0 && Now % 14 == 0 && _beat != Now && House?.InAir(new Vector2(w.End.X + 4, w.GetCenter().Y)) is { } note) World.Effects.Float("not", note.Ground, note.Height);
        _beat = Now;
    }

    private int _beat = -1;

    /// <summary>
    /// Raden till vänster om fönstret, där gårdsplanen är fri, annars till höger, över eller under. Den är lika stor på skärmen hur långt
    /// in man än har zoomat. Svarar false när det ligger något annat på alla fyra ställena.
    /// </summary>
    private bool FindRoom(Rect2 window)
    {
        var (win, size) = (All.OnScreen(window), _paper.Size);
        var middle = win.GetCenter() - size / 2;
        foreach (var at in new[]
        {
            new Vector2(win.Position.X - size.X - Beside, middle.Y), new Vector2(win.End.X + Beside, middle.Y),
            new Vector2(middle.X, win.Position.Y - size.Y - Beside), new Vector2(middle.X, win.End.Y + Beside),
        })
        {
            if (!All.IsFree(new Rect2(at, size).Grow(Air))) continue;
            _paper.Scale = Vector2.One / All.Zoom;
            _paper.Position = All.FromScreen(at);
            return true;
        }
        return false;
    }

    public override Rect2? Words => _paper.Visible ? new Rect2(_paper.Position, _paper.Size * _paper.Scale) : null;

    /// <summary>Den första raden med en gång, och sedan en rad i taget så länge någon tittar, vad som än ligger framme.</summary>
    public override void Force() => (_forced, _rush) = (true, true);
}

/// <summary>Annonserna i bygdens tidning hamnar i loggen, bredvid kriget. Någon varannan dag, och ingen läser upp dem.</summary>
public sealed class AdvertSecret : Secret
{
    private readonly int _from;
    private int _next;
    private int _at;

    public AdvertSecret(Secrets all) : base(all)
    {
        var random = all.Dice(14);
        _from = (int)(random.Next() * all.Texts.Adverts.Length);
        // Den som laddar ett spel får inte alla på en gång, och den som är ny har nog av det som är på riktigt i loggen.
        _next = Now / Every;
        _at = _next * Every + (int)(random.Range(0.3f, 0.7f) * Every);
        while (_at <= Now || _at < Manners.QuietTicks) (_next, _at) = (_next + 1, _at + Every);
    }

    /// <summary>Två speldagar.</summary>
    private const int Every = GameClock.WeekTicks * 2 / 7;

    public override string Name => "annonsen";

    public override void Tick()
    {
        if (Now < _at) return;
        _at += Every;
        Print();
    }

    private void Print() => All.Report(All.Texts.Adverts[(_from + _next++) % All.Texts.Adverts.Length]);

    public override void Force()
    {
        for (int i = 0; i < 4; i++) Print();
    }
}
