using System.Linq;
using Godot;
using Hallonkriget.Game.Audio;
using Hallonkriget.Game.Ui;
using Hallonkriget.Sim;

namespace Hallonkriget.Game.View;

/// <summary>
/// Radion i köksfönstret. Den står alltid där, men den som zoomar in på den egna stugan medan det är lugnt hör också vad de
/// säger på den sommaren 1958, en rad i taget, och en vals genom en högtalare stor som ett tefat. Raderna blandas av matchens
/// frö och alla kommer innan någon kommer igen. Ju längre man sitter kvar, desto mer vals mellan raderna: ingen ska få en skylt
/// framför huset var tionde sekund för att hen bygger nära.
/// </summary>
public sealed class RadioSecret : Secret
{
    private const float SeenFrom = 1.15f, Listens = 2, Reads = 7.5f, Pauses = 6, LongerEach = 7, LongestPause = 45;

    private readonly PanelContainer _paper;
    private readonly Label _text;
    private readonly int[] _order;
    private int _next, _heard;
    private float _clock, _away;
    private bool _saying, _forced;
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
        _text = Style.Wrapped(Style.Tale("", Style.Reading(16)), 260);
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

    /// <summary>Köksfönstret, om någon lyssnar: inzoomat, mitt i bilden och lugnt.</summary>
    private Rect2? Window()
    {
        if (All.Zoom < SeenFrom || All.HasVisitors || !_forced && !All.IsCalm || House is not { } house || Kitchen(house) is not { } window) return null;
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
        if (window is not { } w)
        {
            _paper.Visible = _saying = false;
            _clock = 0;
            // Den som har varit borta en stund får höra nästa rad med en gång.
            if ((_away += seconds) > 30) _heard = 0;
            return;
        }
        _away = 0;
        _clock += seconds;
        if (!_saying && _clock > (_heard == 0 ? Listens : Mathf.Min(Pauses + (_heard - 1) * LongerEach, LongestPause)))
        {
            (_saying, _clock) = (true, 0);
            _heard++;
            _text.Text = All.Texts.Radio[_order[_next++ % _order.Length]];
            _paper.Size = Vector2.Zero;
            _paper.Visible = true;
        }
        if (!_saying) return;
        if (_clock > Reads)
        {
            (_saying, _clock) = (false, 0);
            _paper.Visible = false;
            return;
        }
        // Papperet är lika stort på skärmen hur långt in man än har zoomat.
        float size = 1 / All.Zoom;
        _paper.Scale = new Vector2(size, size);
        var free = new Vector2(w.Position.X - (_paper.Size.X + 16) * size, w.GetCenter().Y - _paper.Size.Y * size * 0.7f);
        _paper.Position = new Vector2(Mathf.Max(free.X, All.View.Position.X + 10 * size), free.Y);
        _paper.Modulate = new Color(1, 1, 1, Mathf.Clamp(Mathf.Min(_clock * 4, (Reads - _clock) * 3), 0, 1));
        if (seconds > 0 && Now % 14 == 0 && _beat != Now && House?.InAir(new Vector2(w.End.X + 4, w.GetCenter().Y)) is { } note) World.Effects.Float("not", note.Ground, note.Height);
        _beat = Now;
    }

    private int _beat = -1;

    public override void Force() => _forced = true;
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
        // Den som laddar ett spel får inte alla på en gång.
        _next = Now / Every;
        _at = _next * Every + (int)(random.Range(0.3f, 0.7f) * Every);
        if (_at <= Now) (_next, _at) = (_next + 1, _at + Every);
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
