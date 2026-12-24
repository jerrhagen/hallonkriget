using System.Collections.Generic;
using System.Linq;
using Godot;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Map;

namespace Hallonkriget.Game.Ui;

/// <summary>
/// Läget vid hallonsnåret i en vanlig match: en lapp uppe till höger, på samma ställe som målen i ett uppdrag, med en rad per
/// gård. Gubben, burkarna sylt, ett streck som fylls medan gården håller snåret, och tiden den har kvar. Tiden är grön hos
/// oss medan vi håller det, och röd hos en granne som snart har vunnit. Hur det går till står i rutan när man pekar. Ett klick
/// flyttar kameran dit.
/// </summary>
public partial class ThicketNote : PanelContainer
{
    private const float Corner = 8;

    /// <summary>Grannens tid blir röd när så mycket är kvar.</summary>
    private const int Late = 4 * 60 * GameState.TicksPerSecond;

    private readonly Hud _hud;
    private readonly VBoxContainer _rows = new();
    private readonly List<(byte Player, Control Row, Label Jars, ClockLine Line, Label Time)> _farms = new();
    private GameState? _shown;

    /// <summary>Musen är på lappen: då visas platsen på kartan.</summary>
    public bool IsPointedAt { get; private set; }

    public ThicketNote(Hud hud)
    {
        _hud = hud;
        Visible = false;
        MouseDefaultCursorShape = CursorShape.PointingHand;
        (AnchorLeft, AnchorRight) = (1, 1);
        GrowHorizontal = GrowDirection.Begin;
        MinimumSizeChanged += Fit;
        MouseEntered += () => IsPointedAt = true;
        MouseExited += () => IsPointedAt = false;
    }

    private GameState State => _hud.State;

    public override void _Ready()
    {
        AddThemeStyleboxOverride("panel", Style.Nine("pratbubbla"));
        _rows.AddThemeConstantOverride("separation", 2);
        AddChild(_rows);
        _hud.Card.Explain(this, c =>
        {
            if (_hud.Data.Thicket is not { } rules || !State.HasThicketVictory) return;
            c.Title("Hallonsnåret");
            c.Line($"Den som har kokat {NarratorLines.Word(rules.Jars)} burkar sylt och hållit snåret i {NarratorLines.Word(rules.HoldTicks / (60 * GameState.TicksPerSecond))} minuter har vunnit.");
            c.Line("Tiden går medan bara våra soldater är där, och bakåt medan grannens är det. Djur, Algot och Holger kan stå i vägen, men inte hålla det.");
            c.Line(Now(), State.ThicketHolder == _hud.Me ? Style.Green : State.ThicketHolder != GameMap.NoOwner ? Style.Red : null);
        });
    }

    private string Now()
    {
        if (State.ThicketHolder == _hud.Me)
            return State.ThicketTicksLeft(_hud.Me) == 0 ? "Tiden är inne. Nu fattas bara sylten." : "Vi håller snåret. Vår tid går.";
        if (State.ThicketHolder != GameMap.NoOwner) return "Grannen håller snåret. Våra plockare kommer inte åt hallonen.";
        bool ours = false, theirs = false;
        foreach (var p in State.People)
        {
            if (p.Role != Sim.People.PersonRole.Soldier || p.Inside || !State.IsAtThicket(p.Tile)) continue;
            if (p.Owner == _hud.Me) ours = true;
            else theirs = true;
        }
        return ours && theirs ? "Båda är där. Tiden står still." : "Ingen håller snåret. Tiden står still.";
    }

    private void Build()
    {
        _rows.Clear();
        _farms.Clear();
        int players = State.Players.Count;
        foreach (var p in State.Players.OrderBy(p => p.Id != _hud.Me))
        {
            var row = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
            row.AddThemeConstantOverride("separation", 7);
            if (players > 2) row.AddChild(new ColorRect { Color = Minimap.ColorOf(p.Id, _hud.Me, players), CustomMinimumSize = new Vector2(5, 20), SizeFlagsVertical = SizeFlags.ShrinkCenter, MouseFilter = MouseFilterEnum.Ignore });
            var jars = Number(38);
            var line = new ClockLine(Minimap.ColorOf(p.Id, _hud.Me, players));
            var time = Number(40);
            _rows.AddChild(row.With(new DollIcon(p.Faction == Faction.Torpet ? "t_gubben" : "s_gubben", 30), new IconView(Icons.Good(_hud.Data, _hud.Data.GoodIndex("sylt")), 24), jars, line, time));
            _farms.Add((p.Id, row, jars, line, time));
        }
        Fit();

        static Label Number(float width)
        {
            var label = Style.Text("");
            label.HorizontalAlignment = HorizontalAlignment.Right;
            label.CustomMinimumSize = new Vector2(width, 0);
            return label;
        }
    }

    private void Fit()
    {
        var size = GetCombinedMinimumSize();
        float top = _hud.CornerTop(size.X);
        (OffsetLeft, OffsetRight, OffsetTop, OffsetBottom) = (-Corner - size.X, -Corner, top, top + size.Y);
    }

    public void Refresh()
    {
        Visible = State.HasThicketVictory;
        if (!Visible) return;
        if (_shown != State)
        {
            _shown = State;
            Build();
        }
        else Fit();
        var rules = _hud.Data.Thicket!;
        foreach (var (player, row, jars, line, time) in _farms)
        {
            row.Visible = !State.Players[player].Defeated;
            int made = State.JarsMade(player), left = State.ThicketTicksLeft(player);
            bool holds = State.ThicketHolder == player, ours = player == _hud.Me;
            jars.Text = $"{Mathf.Min(made, rules.Jars)}/{rules.Jars}";
            jars.AddThemeColorOverride("font_color", made >= rules.Jars ? ours ? Style.Green : Style.Red : Style.Ink);
            time.Text = Goals.Clock(left);
            time.AddThemeColorOverride("font_color", ours ? holds ? Style.Green : Style.Ink : left <= Late ? Style.Red : Style.Ink);
            line.Show(State.Players[player].ThicketTicks / (float)rules.HoldTicks, holds);
        }
    }

    public override void _GuiInput(InputEvent e)
    {
        if (e is not InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true } || State.Thicket is not { } a) return;
        _hud.LookAt(new Vector2(a.X0 + a.X1 + 1, a.Y0 + a.Y1 + 1) / 2 * View.WorldView.Tile);
        AcceptEvent();
    }

    /// <summary>Tiden som ett streck i gårdens färg på ett tunnare, draget för hand. En vimpel står där det är på väg framåt.</summary>
    private partial class ClockLine : Control
    {
        private readonly Color _color;
        private float _share;
        private bool _holds;

        public ClockLine(Color color)
        {
            _color = color;
            CustomMinimumSize = new Vector2(92, 26);
            MouseFilter = MouseFilterEnum.Ignore;
        }

        public void Show(float share, bool holds)
        {
            if (Mathf.IsEqualApprox(share, _share) && holds == _holds) return;
            (_share, _holds) = (share, holds);
            QueueRedraw();
        }

        public override void _Draw()
        {
            float y = Size.Y * 0.66f, wide = Size.X - 8;
            Vector2 At(float share) => new(3 + share * wide, y + Mathf.Sin(share * 9) * 0.7f);
            var whole = new Vector2[13];
            for (int i = 0; i < whole.Length; i++) whole[i] = At(i / (float)(whole.Length - 1));
            DrawPolyline(whole, new Color(Style.Ink, 0.45f), 1.4f, true);
            // Ett litet tvärstreck där det tar slut.
            DrawLine(At(1) + new Vector2(0, -4), At(1) + new Vector2(0, 4), new Color(Style.Ink, 0.6f), 1.6f, true);
            if (_share > 0)
            {
                int steps = Mathf.Max(2, Mathf.CeilToInt(_share * 12) + 1);
                var done = new Vector2[steps];
                for (int i = 0; i < steps; i++) done[i] = At(_share * i / (steps - 1));
                DrawPolyline(done, _color, 5, true);
            }
            if (!_holds) return;
            var foot = At(_share);
            var top = foot - new Vector2(0, 15);
            DrawLine(foot, top, Style.Ink, 1.3f, true);
            var cloth = new[] { top, top + new Vector2(9, 3), top + new Vector2(0, 6) };
            DrawColoredPolygon(cloth, _color);
            DrawPolyline(new[] { cloth[0], cloth[1], cloth[2] }, Style.Ink, 0.8f, true);
        }
    }
}
