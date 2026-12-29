using System.Collections.Generic;
using System.Linq;
using Godot;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Campaign;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Map;

namespace Hallonkriget.Game.Ui;

/// <summary>Hur ett uppdrags mål ser ut: ikonen och hur långt det har kommit, i samma form överallt.</summary>
public static class Goals
{
    /// <summary>Målets bild: enheten själv när logen ska rusta någon, annars ikonen. Klockan betyder bara tid.</summary>
    public static Control Picture(GameData data, GoalDef g, float size) =>
        g.Kind == GoalKind.Equip ? Icons.Unit(data, data.Units[g.Index], Faction.Torpet, size) : new IconView(Icon(data, g), size);

    private static string Icon(GameData data, GoalDef g)
    {
        string? House(int building) => Icons.House(data.Buildings[building], Faction.Torpet) ?? Icons.House(data.Buildings[building], Faction.Storgarden);
        return g.Kind switch
        {
            GoalKind.Make or GoalKind.Have => Icons.Good(data, g.Index),
            GoalKind.Clear => (Terrain)g.Index == Terrain.Stony ? "res://art/goods/sten.png" : Icons.Symbol("bygg"),
            GoalKind.Build when data.Buildings[g.Index].IsWall => Icons.Symbol(data.Buildings[g.Index].Id),
            GoalKind.Build or GoalKind.Keep => House(g.Index) ?? Icons.Symbol("bygg"),
            // Grannens hus har grannens färger.
            GoalKind.Take => Icons.House(data.Buildings[g.Index], Faction.Storgarden) ?? Icons.Symbol("anfall"),
            GoalKind.Repel => Icons.Symbol("anfall"),
            GoalKind.Hold => "res://art/goods/hallon.png",
            _ => Icons.Symbol("klocka"),
        };
    }

    /// <summary>"7 av 12", "4:30 kvar" för tid, eller en tom rad när det inte finns något att räkna.</summary>
    public static string Count(GoalDef g, GoalProgress p) => g.Kind switch
    {
        GoalKind.Endure or GoalKind.Hold => p.Met ? "" : Clock(p.Need - p.Done) + " kvar",
        GoalKind.Keep => "",
        _ => p.Need > 1 ? $"{p.Done} av {p.Need}" : "",
    };

    /// <summary>
    /// Som ovan, medan uppdraget spelas. En ruta stenbacke är många turer, så där räknas turerna ned: "36 turer kvar". I rutor stod
    /// talet still i flera minuter, och ingen såg att det gick framåt (femte speltestet).
    /// </summary>
    public static string Count(GameState s, int goal)
    {
        var (g, p) = (s.Mission!.Mission.Goals[goal], s.Progress(goal));
        if (g.Kind != GoalKind.Clear || p.Met || s.TripsLeft(goal) is not (> 0 and var trips)) return Count(g, p);
        return trips == 1 ? "1 tur kvar" : $"{trips} turer kvar";
    }

    /// <summary>Verklig tid i normal fart: "12:05".</summary>
    public static string Clock(int ticks)
    {
        int seconds = (ticks + GameState.TicksPerSecond - 1) / GameState.TicksPerSecond;
        return $"{seconds / 60}:{seconds % 60:00}";
    }
}

/// <summary>
/// Målen under ett uppdrag: en lapp uppe till höger med en ikon och ett tal per mål, och tiden som är kvar.
/// Ett klarat mål får en bock. Hela meningen står i rutan när man pekar.
///
/// På en telefon står bara det första målet som är kvar, och tiden om den är knapp, tills man trycker på lappen (Fold).
/// </summary>
public partial class GoalNote : PanelContainer
{
    /// <summary>Tiden blir röd när så mycket är kvar.</summary>
    private const int Late = 3 * 60 * GameState.TicksPerSecond;

    private const float Corner = 8;

    private readonly Hud _hud;
    private readonly VBoxContainer _rows = new();
    private readonly List<(GoalDef Goal, Control Row, Label Count, IconView Tick)> _goals = new();
    private readonly Fold _fold;
    private Label? _time;
    private readonly List<Control> _timeRows = new();
    private Mission? _shown;

    public GoalNote(Hud hud)
    {
        _hud = hud;
        _fold = Fold.On(this, Refresh);
        Visible = false;
        (AnchorLeft, AnchorRight) = (1, 1);
        GrowHorizontal = GrowDirection.Begin;
        MinimumSizeChanged += Fit;
    }

    public override void _Ready()
    {
        AddThemeStyleboxOverride("panel", Style.Nine("pratbubbla"));
        _rows.AddThemeConstantOverride("separation", 2);
        AddChild(_rows);
        _hud.Card.Explain(this, c =>
        {
            if (_hud.Mission is not { } m) return;
            c.Title(m.Name);
            for (int i = 0; i < m.Goals.Length; i++)
            {
                var p = _hud.State.Progress(i);
                c.Line($"{m.Goals[i].Text}." + (p.Met && m.Goals[i].Kind != GoalKind.Keep ? " Klart." : ""), p.Failed ? Style.Red : p.Met ? Style.Green : null);
                if (m.Goals[i].Kind == GoalKind.Hold && !p.Met) c.Line(Holding(m.Goals[i]), _hud.State.IsHeld(m.Goals[i]) ? Style.Green : Style.Red);
            }
            // Lappen räknar turerna, så här står rutorna.
            for (int i = 0; i < m.Goals.Length; i++)
                if (m.Goals[i] is { Kind: GoalKind.Clear } g && _hud.State.Progress(i) is { Met: false } cleared && _hud.Data.Buildings.FirstOrDefault(b => b.Gather is { PerTile: > 0 } x && (int)x.Terrain == g.Index) is { Gather: { } gather } house)
                    c.Line($"{cleared.Done} av {cleared.Need} rutor är röjda. En ruta är {gather.PerTile} turer. {house.Name} gör en tur på {house.Recipes[0].Ticks / GameState.TicksPerSecond} sekunder, och fler bodar gör flera på en gång.");
            if (m.TimeLimit > 0) c.Line($"{Goals.Clock(_hud.State.Mission!.TimeLeft(_hud.State.TickCount))} av {Goals.Clock(m.TimeLimit)} är kvar.");
        }, onlyHeld: true);
    }

    /// <summary>Varför tiden går eller står still på platsen som ska hållas.</summary>
    private string Holding(GoalDef hold)
    {
        if (_hud.State.IsHeld(hold)) return "Vi håller platsen. Tiden går.";
        bool ours = _hud.State.People.Any(p => p.Owner == _hud.Me && p.Unit >= 0 && !p.Inside && Alarms.Apart(p.Tile, hold.At) <= hold.Radius);
        return ours ? "Grannen är också där. Tiden står still." : "Ingen av våra soldater är där. Tiden står still.";
    }

    private void Build(Mission mission)
    {
        _rows.Clear();
        _goals.Clear();
        _timeRows.Clear();
        _time = null;
        foreach (var g in mission.Goals)
        {
            var row = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
            row.AddThemeConstantOverride("separation", 8);
            var count = Style.Text("").Fill();
            count.HorizontalAlignment = HorizontalAlignment.Right;
            count.CustomMinimumSize = new Vector2(66, 0);
            var tick = new IconView(Icons.Symbol("klart"), 20);
            _rows.AddChild(row.With(Goals.Picture(_hud.Data, g, 28), count, tick));
            _goals.Add((g, row, count, tick));
        }
        if (mission.TimeLimit > 0)
        {
            var row = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
            row.AddThemeConstantOverride("separation", 8);
            var time = _time = Style.Text("").Fill();
            time.HorizontalAlignment = HorizontalAlignment.Right;
            _timeRows.AddRange(new Control[] { Style.Divider(), row.With(new IconView(Icons.Symbol("klocka"), 24), time, new Control { CustomMinimumSize = new Vector2(20, 0), MouseFilter = MouseFilterEnum.Ignore }) });
            foreach (var part in _timeRows) _rows.AddChild(part);
        }
        Fit();
    }

    /// <summary>Lappen sitter i hörnet och växer åt vänster.</summary>
    private void Fit()
    {
        var size = GetCombinedMinimumSize();
        float top = _hud.CornerTop(size.X);
        (OffsetLeft, OffsetRight, OffsetTop, OffsetBottom) = (-Corner - size.X, -Corner, top, top + size.Y);
    }

    public void Refresh()
    {
        var mission = _hud.Mission;
        Visible = mission is not null;
        if (mission is null) return;
        if (_shown != mission)
        {
            _shown = mission;
            Build(mission);
        }
        else Fit();
        int next = _fold.IsOpen ? -1 : Next();
        for (int i = 0; i < _goals.Count; i++)
        {
            var (goal, row, count, tick) = _goals[i];
            var p = _hud.State.Progress(i);
            row.Visible = next < 0 || i == next;
            count.Text = Goals.Count(_hud.State, i);
            count.AddThemeColorOverride("font_color", p.Failed ? Style.Red : goal.Kind == GoalKind.Hold && !p.Met && _hud.State.IsHeld(goal) ? Style.Green : Style.Ink);
            tick.Alpha = p.Met ? 1 : 0;
        }
        int left = _hud.State.Mission!.TimeLeft(_hud.State.TickCount);
        foreach (var part in _timeRows) part.Visible = next < 0 || left < Late;
        if (left < 0 || _time is null) return;
        _time.Text = Goals.Clock(left);
        _time.AddThemeColorOverride("font_color", left < Late ? Style.Red : Style.Ink);
    }

    /// <summary>Målet som är kvar att göra. Det som bara ska stå kvar räknas som klart så länge det gör det, så det kommer sist.</summary>
    private int Next()
    {
        int first = _goals.FindIndex(g => g.Goal.Kind != GoalKind.Keep && !_hud.State.Progress(_goals.IndexOf(g)).Met);
        return first < 0 ? 0 : first;
    }

    /// <summary>Lappen tar bara emot musen för rutan med förklaringen. Ett klick går vidare till kartan.</summary>
    public override void _GuiInput(InputEvent e)
    {
        if (Phone.IsOn && e is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true })
        {
            if (!_fold.Press()) _fold.Close();
            Refresh();
        }
        if (e is InputEventMouseButton) GetViewport().SetInputAsHandled();
    }
}
