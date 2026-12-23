using System.Linq;
using Godot;
using Hallonkriget.Game.Audio;
using Hallonkriget.Game.Ui;
using Hallonkriget.Sim;

namespace Hallonkriget.Game.View;

/// <summary>
/// Radion i köksfönstret. Den som zoomar in på den egna stugan medan det är lugnt hör vad de säger på den sommaren 1958, en
/// rad i taget, och en vals genom en högtalare stor som ett tefat. Raderna blandas av matchens frö och alla kommer innan
/// någon kommer igen.
/// </summary>
public sealed class RadioSecret : Secret
{
    private const float SeenFrom = 1.15f, Listens = 2, Reads = 7.5f, Pauses = 3.5f;

    private readonly PanelContainer _paper;
    private readonly Label _text;
    private readonly int[] _order;
    private int _next;
    private float _clock;
    private bool _saying, _forced;

    public RadioSecret(Secrets all) : base(all)
    {
        var random = all.Dice(12);
        _order = Enumerable.Range(0, all.Texts.Radio.Length).ToArray();
        // Juristen måste komma före att juristen har gått hem, så listan börjar på olika ställen i stället för att blandas helt.
        int from = (int)(random.Next() * _order.Length);
        _order = _order.Select(i => (i + from) % _order.Length).ToArray();
        _paper = new PanelContainer { Visible = false, MouseFilter = Control.MouseFilterEnum.Ignore, Theme = Style.Build() };
        _paper.AddThemeStyleboxOverride("panel", Style.Nine("pratbubbla"));
        _text = Style.Wrapped(Style.Text("", 13, Style.Faded), 230);
        _text.HorizontalAlignment = HorizontalAlignment.Center;
        _text.MouseFilter = Control.MouseFilterEnum.Ignore;
        _paper.AddChild(_text);
        all.Sky.AddChild(_paper);
    }

    public override string Name => "radion";

    /// <summary>Ett fönster på den egna stugan mitt i bilden, eller null.</summary>
    private Rect2? Window()
    {
        if (All.Zoom < SeenFrom || All.HasVisitors || !_forced && !All.IsCalm || All.HomeOf(All.Match.LocalPlayer) is not { } home || World.HouseOf(home.Id) is not { } house) return null;
        var middle = All.View.Grow(-Mathf.Min(All.View.Size.X, All.View.Size.Y) * 0.12f);
        // Det längst till vänster: där är det fritt bredvid huset för papperet.
        Rect2? best = null;
        foreach (var w in house.Windows)
            if (middle.HasPoint(w.GetCenter()) && (best is null || w.Position.X < best.Value.Position.X)) best = w;
        return best;
    }

    public override void Show(float seconds)
    {
        var window = Window();
        GameAudio.Instance?.Radio(window is not null && All.Match.Speed > 0 ? window.Value.GetCenter() : null, (float)World.GetProcessDeltaTime());
        if (window is not { } w)
        {
            _paper.Visible = _saying = false;
            _clock = 0;
            return;
        }
        _clock += seconds;
        if (!_saying && _clock > (_next == 0 ? Listens : Pauses))
        {
            (_saying, _clock) = (true, 0);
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
        if (seconds > 0 && Now % 14 == 0 && _beat != Now) World.Effects.Float("not", new Vector2(w.End.X + 4, World.HouseOf(All.HomeOf(All.Match.LocalPlayer)!.Id)!.Front + 4), World.HouseOf(All.HomeOf(All.Match.LocalPlayer)!.Id)!.Front + 4 - w.GetCenter().Y);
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
