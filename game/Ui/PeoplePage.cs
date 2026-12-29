using System;
using System.Linq;
using Godot;

namespace Hallonkriget.Game.Ui;

/// <summary>Folkfliken: lediga sängar och humöret överst, sedan utbildningen med antalet av varje yrke.</summary>
public partial class PeoplePage : Page
{
    public PeoplePage(Hud hud) : base(hud)
    {
    }

    protected override string Shape() => Hud.Faction.ToString();

    protected override void Build()
    {
        var top = Row(6);
        var beds = new IconCount(Icons.Symbol("sang"), 30, "0") { MouseFilter = MouseFilterEnum.Stop };
        Hud.Card.Explain(beds, c =>
        {
            int people = Hud.State.Population(Hud.Me), all = Hud.State.Beds(Hud.Me);
            c.Title("Lediga sängar").Line(all > people ? $"{people} i folket och {all} sängar." : $"{people} i folket men bara {all} sängar. Bygg en bod för att få utbilda fler.");
        });
        var mood = new Meter("gron");
        var percent = Style.Text("");
        var moodRow = Row(6).Fill();
        moodRow.MouseFilter = MouseFilterEnum.Stop;
        moodRow.With(Style.Small("Humör"), mood, percent);
        Hud.Card.Explain(moodRow, c => c.Title("Humör i snitt").Line("Sjunker hela tiden. Mat på kafferepet höjer det. Den som når noll ger upp, går hem och vilar. Yrket finns kvar."));
        AddChild(top.With(beds, new Control { CustomMinimumSize = new Vector2(6, 0) }, moodRow));

        var school = new SchoolView(Hud, only: null);
        AddChild(school);

        Live(() =>
        {
            int free = Math.Max(0, Hud.State.Beds(Hud.Me) - Hud.State.Population(Hud.Me));
            beds.Set(free.ToString(), free == 0 ? Style.Red : Style.Ink);
            int average = Hud.MoodPercent(Hud.State.People.Where(p => p.Owner == Hud.Me));
            mood.SetMood(average);
            percent.Text = average.ToString();
            school.Refresh();
        });
    }
}
