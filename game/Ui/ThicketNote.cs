using System.Collections.Generic;
using System.Linq;
using Godot;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Map;

namespace Hallonkriget.Game.Ui;

/// <summary>
/// Läget vid hallonsnåret i en match mot datorn: en lapp uppe till höger, på samma ställe som målen i ett uppdrag, med en rad per
/// gård. Gubben, burkarna sylt, ett streck som fylls medan gården håller snåret, och tiden den har kvar. Tiden är grön hos
/// oss medan vi håller det, och röd hos en granne som snart har vunnit. Hur det går till står i rutan när man pekar. Ett klick
/// flyttar kameran dit. Mot andra har spelarna namn, och då står läget i deras lapp (PlayersNote).
///
/// På en telefon är lappen en rad tills man trycker på den (Fold): burkarna hos oss, eller hos en granne som håller på att vinna, och
/// tiden medan den går.
///
/// Ett finger pekar inte, så på plattan och telefonen står det på lappen själv vems raden är, vad som krävs för att vinna och, tills vi har
/// kokat den första burken, var sylten kommer ifrån. Aron såg inte det i sin första match på telefonen.
/// </summary>
public partial class ThicketNote : PanelContainer
{
    private const float Corner = 8;

    /// <summary>Grannens tid blir röd när så mycket är kvar.</summary>
    private const int Late = 4 * 60 * GameState.TicksPerSecond;

    private readonly Hud _hud;
    private readonly VBoxContainer _rows = new();
    private readonly List<(byte Player, Control Row, Label Jars, ClockLine Line, Label Time)> _farms = new();
    private Label? _rule, _source;
    private Control? _air;
    private float _names;
    private readonly Fold _fold;
    private GameState? _shown;

    /// <summary>Musen är på lappen: då visas platsen på kartan.</summary>
    public bool IsPointedAt { get; private set; }

    public ThicketNote(Hud hud)
    {
        _hud = hud;
        _fold = Fold.On(this, Refresh);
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
        _hud.Card.Explain(this, c => Explain(_hud, c), onlyHeld: true);
    }

    /// <summary>Hur man vinner vid snåret, och hur det är just nu.</summary>
    public static void Explain(Hud hud, Card c)
    {
        var state = hud.State;
        if (hud.Data.Thicket is not { } rules || !state.HasThicketVictory) return;
        c.Title("Hallonsnåret");
        c.Line($"Den som har kokat {NarratorLines.Word(rules.Jars)} burkar sylt och hållit snåret i {NarratorLines.Word(rules.HoldTicks / (60 * GameState.TicksPerSecond))} minuter har vunnit.");
        c.Line($"Tiden går medan bara våra soldater är där, från den första burken, och bakåt medan grannens är det. Gäss och höns kan stå i vägen, men inte hålla det. Algot och Holger räknas inte där.");
        if (state.Players[hud.Me].Team > 0) c.Line("Laget har burkarna och tiden gemensamt.");
        c.Line(Now(hud), hud.IsOurSide(state.ThicketHolder) ? Style.Green : state.ThicketHolder != GameMap.NoOwner ? Style.Red : null);
    }

    private static string Now(Hud hud)
    {
        var state = hud.State;
        if (hud.IsOurSide(state.ThicketHolder))
            return state.ThicketTicksLeft(hud.Me) == 0 ? "Tiden är inne. Nu fattas bara sylten."
                : state.HasStartedJam(hud.Me) ? "Vi håller snåret. Vår tid går." : "Vi håller snåret. Vår tid går när den första burken är kokt.";
        if (state.ThicketHolder != GameMap.NoOwner)
            return $"{hud.Called(state.ThicketHolder)} håller snåret{(state.HasStartedJam(state.ThicketHolder) ? "" : ", men har ingen sylt än")}. Våra plockare kommer inte åt hallonen.";
        bool ours = false, theirs = false;
        foreach (var p in state.People)
        {
            if (p.Role != Sim.People.PersonRole.Soldier || p.Inside || p.Unit < 0 || hud.Data.Units[p.Unit] is not { Server: false, Household: false } || !state.IsAtThicket(p.Tile) || !hud.Eyes.Sees(p)) continue;
            if (hud.IsOurSide(p.Owner)) ours = true;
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
            Control whose = Tablet.IsOn ? Whose(p.Id) : new DollIcon(p.Faction == Faction.Torpet ? "t_gubben" : "s_gubben", 30);
            _rows.AddChild(row.With(whose, new IconView(Icons.Good(_hud.Data, _hud.Data.GoodIndex("sylt")), 24), jars, line, time));
            _farms.Add((p.Id, row, jars, line, time));
        }
        if (Tablet.IsOn) Teach();
        Fit();

        static Label Number(float width)
        {
            var label = Style.Text("");
            label.HorizontalAlignment = HorizontalAlignment.Right;
            label.CustomMinimumSize = new Vector2(width, 0);
            return label;
        }
    }

    /// <summary>De två gubbarna är så lika i telefonens storlek att de inte säger vems raden är.</summary>
    private Label Whose(byte player) => Style.Text(player == _hud.Me ? "Vi" : _hud.IsOurSide(player) ? "Laget" : _hud.Called(player));

    /// <summary>Vad som gäller, under gårdarnas rader och lika brett som de.</summary>
    private void Teach()
    {
        var rules = _hud.Data.Thicket!;
        // Namnen i en spalt, så att burkarna och tiden står rakt under varandra.
        _names = _farms.Max(f => NameOn(f.Row).GetCombinedMinimumSize().X);
        foreach (var f in _farms) NameOn(f.Row).CustomMinimumSize = new Vector2(_names, 0);
        float wide = _rows.GetCombinedMinimumSize().X;
        _rows.AddChild(_air = new Control { CustomMinimumSize = new Vector2(0, 3), MouseFilter = MouseFilterEnum.Ignore });
        _rule = Line($"Så vinner man vid snåret: {NarratorLines.Word(rules.Jars)} burkar sylt och {NarratorLines.Word(rules.HoldTicks / (60 * GameState.TicksPerSecond))} minuter ensam där.");
        _source = Line($"Sylt kokas i {MakerOf("sylt")}, av hallon från {MakerOf("hallon")}.");

        Label Line(string text)
        {
            var line = Style.Wrapped(Style.Text(text, Style.SmallSize), wide);
            _rows.AddChild(line);
            return line;
        }
    }

    /// <summary>Namnet i en rad. Det står efter gårdens färg, när de är fler än två.</summary>
    private Control NameOn(Control row) => row.GetChild<Control>(State.Players.Count > 2 ? 1 : 0);

    private string MakerOf(string good)
    {
        int wanted = _hud.Data.GoodIndex(good);
        return _hud.Data.Buildings.First(b => b.Recipes.Any(r => r.Out.Any(a => a.Good == wanted))).Name;
    }

    private void Fit()
    {
        var size = GetCombinedMinimumSize();
        float top = _hud.CornerTop(size.X);
        (OffsetLeft, OffsetRight, OffsetTop, OffsetBottom) = (-Corner - size.X, -Corner, top, top + size.Y);
    }

    public void Refresh()
    {
        Visible = State.HasThicketVictory && _hud.NameOf(0) is null;
        if (!Visible) return;
        if (_shown != State)
        {
            _shown = State;
            Build();
        }
        else Fit();
        int only = _fold.IsOpen ? -1 : MostUrgent(_hud);
        foreach (var (player, row, jars, line, time) in _farms)
        {
            row.Visible = only < 0 ? !State.Players[player].Defeated : player == only;
            Show(_hud, player, jars, line, time);
            if (Phone.IsOn) (line.Visible, time.Visible) = (only < 0, only < 0 || Runs(State, player) || State.Players[player].ThicketTicks > 0);
        }
        if (_rule is null || _source is null || _air is null) return;
        (_air.Visible, _rule.Visible, _source.Visible) = (only < 0, only < 0, only < 0 && State.JarsMade(_hud.Me) == 0);
        foreach (var f in _farms) NameOn(f.Row).CustomMinimumSize = new Vector2(only < 0 ? _names : 0, 0);
    }

    /// <summary>Fäller ihop lappen på en telefon, så att kartan är fri. Provet av greppen gör det mellan varje (GripTrial).</summary>
    public void FoldUp()
    {
        _fold.Close();
        Refresh();
    }

    /// <summary>Gården som raden på en telefon handlar om: den vars tid går, en granne som snart har vunnit, och annars vi.</summary>
    internal static int MostUrgent(Hud hud)
    {
        var state = hud.State;
        if (state.ThicketHolder != GameMap.NoOwner && Runs(state, state.ThicketHolder)) return hud.IsOurSide(state.ThicketHolder) ? hud.Me : state.ThicketHolder;
        var close = state.Players.Where(p => !p.Defeated && !hud.IsOurSide(p.Id) && state.HasStartedJam(p.Id) && state.ThicketTicksLeft(p.Id) <= Late).MinBy(p => state.ThicketTicksLeft(p.Id));
        return close is not null && state.ThicketTicksLeft(close.Id) < state.ThicketTicksLeft(hud.Me) ? close.Id : hud.Me;
    }

    /// <summary>Går gårdens tid? Före den första burken står den, också för den som håller snåret.</summary>
    private static bool Runs(GameState state, byte player) =>
        state.ThicketHolder != GameMap.NoOwner && !state.AreEnemies(state.ThicketHolder, player) && state.HasStartedJam(player);

    /// <summary>Burkarna, tiden och strecket för en gård, eller för laget den är med i.</summary>
    internal static void Show(Hud hud, byte player, Label jars, ClockLine line, Label time)
    {
        var (state, rules) = (hud.State, hud.Data.Thicket!);
        int made = state.JarsMade(player), left = state.ThicketTicksLeft(player);
        bool ours = hud.IsOurSide(player), runs = Runs(state, player);
        jars.Text = $"{Mathf.Min(made, rules.Jars)}/{rules.Jars}";
        jars.AddThemeColorOverride("font_color", made >= rules.Jars ? ours ? Style.Green : Style.Red : Style.Ink);
        time.Text = Goals.Clock(left);
        time.AddThemeColorOverride("font_color", ours ? runs ? Style.Green : Style.Ink : left <= Late ? Style.Red : Style.Ink);
        line.Show(state.Players[player].ThicketTicks / (float)rules.HoldTicks, runs);
    }

    public override void _GuiInput(InputEvent e)
    {
        if (e is not InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true } || State.Thicket is not { } a) return;
        AcceptEvent();
        if (_fold.Press())
        {
            // Rutan om ett hus ligger ovanpå det som nu fälls ut.
            _hud.Card.PutAway();
            Refresh();
            return;
        }
        _hud.LookAt(new Vector2(a.X0 + a.X1 + 1, a.Y0 + a.Y1 + 1) / 2 * View.WorldView.Tile);
        if (Phone.IsOn) _fold.Close();
    }

    /// <summary>Tiden som ett streck i gårdens färg på ett tunnare, draget för hand. En vimpel står där det är på väg framåt.</summary>
    internal partial class ClockLine : Control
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
