using System;
using System.Linq;
using Godot;
using Hallonkriget.Sim.Campaign;

namespace Hallonkriget.Game.Ui;

/// <summary>
/// Sidan efter ett uppdrag: hur det gick, målen, och om det gick bra det som skrevs om saken efteråt. Härifrån går
/// det vidare till kartbordet, eller om från början.
/// </summary>
public partial class MissionEnd : CanvasLayer
{
    private readonly Hud _hud;
    private readonly NarratorLines _lines;

    public MissionEnd(Hud hud, NarratorLines lines)
    {
        (_hud, _lines) = (hud, lines);
        Layer = 20;
    }

    public override void _Ready()
    {
        var state = _hud.State.Mission!;
        var mission = state.Mission;
        bool won = state.Outcome == MissionOutcome.Won;

        var root = new Control { Theme = Style.Build() };
        root.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        AddChild(root);
        var shade = new ColorRect { Color = new Color(Style.Ink, 0.55f), MouseFilter = Control.MouseFilterEnum.Ignore };
        shade.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        var place = new SheetPlace();
        place.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        root.With(shade, place, new KeyFocus());

        var rows = new VBoxContainer();
        rows.AddThemeConstantOverride("separation", 12);
        place.AddChild(new PanelContainer().With(rows));
        rows.With(
            Style.Title($"{mission.Number}. {mission.Name}"),
            Style.Wrapped(Style.Text(Story(state), 0, kind: Style.Report), TableArt.Sheet.X));
        // I ett lågt fönster med stort gränssnitt får bara det ena plats, och pappret visar redan att det gick bra.
        if (!won || GetViewport().GetVisibleRect().Size.Y >= 680)
        {
            var goals = new VBoxContainer();
            goals.AddThemeConstantOverride("separation", 2);
            for (int i = 0; i < mission.Goals.Length; i++) goals.AddChild(GoalLine(i));
            rows.AddChild(goals);
        }
        if (won) rows.AddChild(After(mission));
        rows.AddChild(Buttons(won));
    }

    /// <summary>
    /// Det som skrevs efteråt, och bredvid det en bild av saken om uppdraget har en: efter_<id>.png i art/ui/, lika hög
    /// som pappret. Bilden får stå över i ett fönster där båda inte ryms.
    /// </summary>
    private Control After(Mission mission)
    {
        var paper = new MissionPaper(mission.After);
        string file = Icons.Symbol("efter_" + mission.Id);
        if (!ResourceLoader.Exists(file)) return paper;
        var picture = GD.Load<Texture2D>(file);
        var size = picture.GetSize() * (TableArt.Sheet.Y / picture.GetHeight());
        if (GetViewport().GetVisibleRect().Size.X < TableArt.Sheet.X + size.X + 70) return paper;
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 12);
        return row.With(new TextureRect
        {
            Texture = picture, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, CustomMinimumSize = size, MouseFilter = Control.MouseFilterEnum.Ignore,
            TextureFilter = CanvasItem.TextureFilterEnum.LinearWithMipmaps,
        }, paper);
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
        var table = ("Till kartbordet", (Action)(() => _hud.TableRequested?.Invoke()));
        var again = (won ? "Spela igen" : "Försök igen", (Action)(() => _hud.AgainRequested?.Invoke()));
        // Det man oftast vill står först.
        foreach (var (text, press) in won ? new[] { table, again } : new[] { again, table })
        {
            var b = MenuParts.Button(text);
            b.CustomMinimumSize = new Vector2(168, 40);
            row.AddChild(b.OnPress(press));
        }
        return row;
    }
}
