using System.Collections.Generic;
using System.Linq;
using Godot;
using Hallonkriget.Game.Net;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Game.Ui;

/// <summary>
/// Berättarrösten: en rad i journalfilmsstil överst på skärmen när något händer. Den jämför
/// tillståndet med hur det såg ut tick innan. Bara en rad i taget, och den försvinner av sig själv.
/// </summary>
public partial class Narrator : PanelContainer
{
    private const double Seconds = 8;

    /// <summary>Så lång speltid ska det ha varit lugnt innan en ny sammanstötning är värd en rad.</summary>
    private const int CalmTicks = 60 * Sim.GameState.TicksPerSecond;

    private readonly Hud _hud;
    private readonly Label _text = Style.Heading("");
    private readonly Queue<string> _waiting = new();
    private LocalMatch? _match;
    private double _left;
    private bool _anyHouse, _anySoldier;
    private int _lastClash = -CalmTicks;
    private readonly HashSet<int> _taken = new();

    public Narrator(Hud hud)
    {
        _hud = hud;
        Visible = false;
        MouseFilter = MouseFilterEnum.Ignore;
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
        _left = 0;
        _taken.Clear();
        foreach (var b in _hud.State.Buildings.Where(b => b.IsTaken)) _taken.Add(b.Id);
        _anyHouse = FirstHouse() is not null;
        _anySoldier = Soldiers().Any();
        _lastClash = Fighting() ? _hud.State.TickCount : -CalmTicks;
    }

    public override void _ExitTree()
    {
        if (_match is not null) _match.Ticked -= OnTick;
    }

    private Building? FirstHouse() => _hud.MyBuildings.FirstOrDefault(b => b.Def.Buildable && !b.Def.IsWall && b.Stage == BuildingStage.Done);

    private IEnumerable<Person> Soldiers() => _hud.State.People.Where(p => p.Owner == _hud.Me && p.Unit >= 0 && !_hud.Data.Units[p.Unit].Hero);

    private bool Fighting() => _hud.State.People.Any(p => p.Owner == _hud.Me && p.CombatTicks > 0);

    private void OnTick()
    {
        int tick = _hud.State.TickCount;
        if (tick % Sim.GameState.TicksPerSecond != 0) return;

        if (!_anyHouse && FirstHouse() is { } house)
        {
            _anyHouse = true;
            Say($"{house.Def.Name} står färdig. Gården växer, och grannen har sett det.");
        }
        if (!_anySoldier && Soldiers().FirstOrDefault() is { } soldier)
        {
            _anySoldier = true;
            Say($"{_hud.Data.Units[soldier.Unit].Name} träder i tjänst. Fred råder, tills vidare.");
        }
        if (Fighting())
        {
            if (tick - _lastClash >= CalmTicks) Say("Sammanstötning. Båda sidor säger att det var den andra som började.");
            _lastClash = tick;
        }
        foreach (var b in _hud.State.Buildings)
        {
            if (!b.IsTaken)
            {
                _taken.Remove(b.Id);
                continue;
            }
            if (!_taken.Add(b.Id)) continue;
            if (b.TakenBy == _hud.Me) Say($"{b.Def.Name} är tagen. Grannen kallar det stöld.");
            else if (b.Owner == _hud.Me) Say($"{b.Def.Name} har fallit i grannens händer.");
        }
    }

    public void Say(string line)
    {
        // Mer än två i kö hinner bli gammalt.
        if (_waiting.Count < 2) _waiting.Enqueue(line);
    }

    public override void _Process(double delta)
    {
        _left -= delta;
        if (_left > 0) return;
        Visible = _waiting.Count > 0;
        if (!Visible) return;
        _text.Text = _waiting.Dequeue();
        Size = Vector2.Zero;
        _left = Seconds;
    }
}
