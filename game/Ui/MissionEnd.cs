using System;
using System.Linq;
using Godot;
using Hallonkriget.Sim.Campaign;

namespace Hallonkriget.Game.Ui;

/// <summary>
/// Beskedet när ett uppdrag är över: hur det gick, och målen. Gick det bra fortsätter berättelsen härifrån, med
/// bilden efter uppdraget och tidningen (Storybook.cs); annars går det om från början.
/// </summary>
public partial class MissionEnd : CanvasLayer
{
    private const float Width = 440;

    private readonly Hud _hud;
    private readonly NarratorLines _lines;
    private readonly SheetPlace _place = new();
    private bool _showsFarm;

    public MissionEnd(Hud hud, NarratorLines lines)
    {
        (_hud, _lines) = (hud, lines);
        Layer = 20;
    }

    public override void _Ready()
    {
        var root = new Control { Theme = Style.Build() };
        root.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        AddChild(root);
        var shade = new ColorRect { Color = new Color(Style.Ink, 0.55f), MouseFilter = Control.MouseFilterEnum.Ignore };
        shade.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        _place.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        if (Phone.IsOn) (_place.OffsetLeft, _place.OffsetRight) = (Phone.Left, -Phone.Right);
        root.With(shade, _place, new KeyFocus());
        ShowResult();
    }

    /// <summary>Statistiken: bladet Hela gården (FarmPage), för den som vill se i lugn och ro hur det gick till.</summary>
    private void ShowFarm()
    {
        _showsFarm = true;
        _place.Clear();
        _place.AddChild(new FarmPage(_hud, ShowResult, over: true));
    }

    /// <summary>Escape.</summary>
    public void PutAwayFarm()
    {
        if (_showsFarm) ShowResult();
    }

    private void ShowResult()
    {
        _showsFarm = false;
        _place.Clear();
        var state = _hud.State.Mission!;
        var mission = state.Mission;
        bool won = state.Outcome == MissionOutcome.Won;

        var rows = new VBoxContainer();
        rows.AddThemeConstantOverride("separation", 12);
        _place.AddChild(new PanelContainer().With(rows));
        rows.With(
            Style.Title($"{mission.Number}. {mission.Name}"),
            Style.Wrapped(Style.Text(Story(state), 0, kind: Style.Report), Width));
        var goals = new VBoxContainer();
        goals.AddThemeConstantOverride("separation", 2);
        for (int i = 0; i < mission.Goals.Length; i++) goals.AddChild(GoalLine(i));
        rows.AddChild(goals);
        rows.AddChild(Buttons(won));
    }

    private Control GoalLine(int index)
    {
        var goal = _hud.Mission!.Goals[index];
        var progress = _hud.State.Progress(index);
        // Det som bara skulle behållas är inte klarat om uppdraget föll på något annat, men inte missat heller.
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 8);
        string count = Goals.Count(goal, progress);
        return row.With(Goals.Picture(_hud.Data, goal, 28), Style.Text(goal.Text).Fill(), Style.Text(progress.Met ? "" : count, color: Style.Red),
            new IconView(Icons.Symbol(progress.Met ? "klart" : "stang"), 20));
    }

    /// <summary>Beskedet i journalfilmston: hur lång tid det tog, eller vad det föll på.</summary>
    private string Story(MissionState state)
    {
        int minutes = Math.Max(1, state.EndedAt / 600);
        var time = ("tid", minutes == 1 ? "en minut" : $"{NarratorLines.Word(minutes)} minuter");
        if (state.Outcome == MissionOutcome.Won) return _lines.Say("uppdrag_klart", state.Mission.Number, time);
        if (state.FailedGoal >= 0)
        {
            var house = _hud.Data.Buildings[state.Mission.Goals[state.FailedGoal].Index];
            // Djuren tog inte huset, men de höll det.
            bool animals = !_hud.MyBuildings.Any(b => b.Def == house && b.IsTaken) && _hud.MyBuildings.Any(b => b.Def == house && b.SiegeTicks > 0);
            return _lines.Say(animals ? "uppdrag_hus_djur" : "uppdrag_hus", 0, ("hus", NarratorLines.Small(house.Name)), time);
        }
        return _lines.Say(state.TimeRanOut ? "uppdrag_tiden" : "uppdrag_garden", 0, time);
    }

    private HBoxContainer Buttons(bool won)
    {
        var row = new HBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter };
        row.AddThemeConstantOverride("separation", 8);
        var again = (won ? "Spela igen" : "Försök igen", (Action)(() => _hud.AgainRequested?.Invoke()));
        // Det man oftast vill står först.
        foreach (var (text, press) in won
            ? new[] { ("Vad som hände sedan", () => _hud.StoryRequested?.Invoke()), again, ("Statistik", ShowFarm) }
            : new[] { again, ("Till kartbordet", () => _hud.TableRequested?.Invoke()), ("Statistik", ShowFarm) })
        {
            var b = MenuParts.Button(text);
            b.CustomMinimumSize = new Vector2(184, Phone.Tall(40));
            row.AddChild(b.OnPress(press));
        }
        return row;
    }
}
