using System.Collections.Generic;
using System.Linq;
using Godot;
using Hallonkriget.Game.Ui;
using Hallonkriget.Game.View;

namespace Hallonkriget.Game;

/// <summary>
/// Förteckningen (F33): allt som rör sig på kartan, på väg åt höger, snett nedåt, rakt nedåt, snett uppåt och rakt uppåt, med vilka
/// vyer det har.
///
///     godot --path game --resolution 1900x2700 res://Scenes/Figurprov.tscn -- --visa=hall --skarmbild=ark.png
///
/// Figurerna vänds av samma kod som i spelet (Klippdocka.Face), så det som saknar en vy visas från sidan här också.
/// --visa=hall:sixten,major visar bara dem, i --zoom=3 och med alla rörelser de har framifrån. --visa=varv:sixten,major låter dem gå i
/// en fyrkant, tillbaka igen och snett, så att vändningen går att granska (--gang=spring för en annan gångart, --filma=100 --fixed-fps 90
/// för var trettiondels sekund).
/// </summary>
public partial class Figurprov
{
    private sealed record Mover(string Name, string Figure, float Scale, string Motion = "");

    private static float Usual(string figure) => PersonView.ScaleOf(figure);

    private static readonly (string Title, Mover[] Movers)[] Everything =
    {
        ("1. Alltid i bild", new Mover[]
        {
            new("Sixten", "sixten", 0.74f, "ga"), new("Major", "major", 0.66f, "ga"),
        }),
        ("2. Förbanden som är många", new Mover[]
        {
            new("Höns-chocktruppen", "honschocktruppen", 0.56f), new("Gässen, Torpet", "gas_marten", 0.5f), new("Gässen, Storgården", "gas_parad", 0.5f),
            new("Fläskkavalleriet", "flaskkavalleriet", 0.42f), new("Cykelkåren", "cykelkaren", 0.42f),
        }),
        ("3. Förbanden som är ett ekipage", new Mover[]
        {
            new("Kon Rosa", "rosa", 0.42f), new("Traktorn", "traktorn", 0.42f), new("Vedkatapulten", "vedkatapulten", 0.42f), new("Ångpiskan", "angpiskan", 0.42f),
            new("Höskrindan", "hoskrindan", 0.42f),
        }),
        ("4. Gårdens djur", new Mover[]
        {
            new("Hönan", "hona", 0.56f), new("Gåsen", "gas", 0.5f), new("Grisen", "gris", 0.42f), new("Suggan", "sugga", 0.42f), new("Kon", "ko", 0.42f), new("Fåret", "far", 0.42f),
            new("Vakthunden", "vakthund", 0.42f),
        }),
        ("5. De vilda och det gömda", new Mover[]
        {
            new("Haren", "hare_spring", 0.42f), new("Rådjuret", "radjur", 0.42f), new("Kråkan", "kraka_flyger", 0.42f), new("Svalan", "svala", 0.36f), new("Grodan", "groda", 0.42f),
            new("Skvadern", "skvader", 0.42f), new("Luciahönan", "hona_lucia", 0.56f), new("Älgen", "alg", 0.42f), new("Tomten", "tomte_lykta", 0.42f),
        }),
        ("Folket och soldaterna, att jämföra med", new Mover[]
        {
            new("Pysslingen", "t_barare", 0.42f), new("Drängen", "s_barare", 0.42f), new("Räfsbrigaden, Torpet", "t_rafsbrigaden", 0.42f),
            new("Räfsbrigaden, Storgården", "s_rafsbrigaden", 0.42f), new("Algot", "t_gubben", 0.42f),
        }),
    };

    /// <summary>Hållen på arket: som vyerna, från sidan och runt nedåt och sedan uppåt.</summary>
    private static readonly Vector2[] Ways = { new(1, 0), new(0.707f, 0.707f), new(0, 1), new(0.707f, -0.707f), new(0, -1) };

    private static string ViewsOf(string figure)
    {
        var f = DollLibrary.Get(figure);
        var names = new[] { ("sida", DollView.Side), ("snett fram", DollView.F45), ("fram", DollView.Front), ("snett bak", DollView.B45), ("bak", DollView.Back) };
        var has = names.Where(n => f.Pieces[(int)n.Item2] is not null && f.Skeleton.Views[(int)n.Item2] is not null).Select(n => n.Item1).ToArray();
        return has.Length == 1 ? "bara från sidan" : string.Join(", ", has);
    }

    private void Write(string text, float x, float y, int size, Color color, string kind = "")
    {
        var label = Style.Text(text, size, color, kind);
        label.Position = new Vector2(x, y);
        AddChild(label);
    }

    private void ShowViews(float width)
    {
        const float zoom = 1.7f, left = 34;
        float x = left, y = 78;
        Write("Allt som rör sig på kartan: på väg åt höger, nedåt och uppåt, rakt och snett", left, 18, 30, Style.Ink, Style.Head);
        foreach (var (title, movers) in Everything)
        {
            Write(title, left, y, 22, Style.Ink, Style.Head);
            y += 40;
            x = left;
            float tall = 0;
            foreach (var m in movers)
            {
                var f = DollLibrary.Get(m.Figure);
                float s = m.Scale * zoom, wide = Mathf.Max(66, (f.ShadowWidth + 24) * s), room = Mathf.Max(wide * Ways.Length + 24, 260);
                if (x + room > width - left + 30)
                {
                    x = left;
                    y += tall + 78;
                    tall = 0;
                }
                if (tall == 0) tall = movers.Max(o => DollLibrary.Get(o.Figure).Height * o.Scale * zoom);
                string views = ViewsOf(m.Figure);
                Write(m.Name, x, y - 2, 18, Style.Ink);
                Write(views, x, y + 19, 15, views.StartsWith("bara") ? Style.Red : Style.Green);
                for (int d = 0; d < Ways.Length; d++)
                {
                    var at = new Vector2(x + wide * (d + 0.5f), y + tall + 48);
                    var way = Ways[d];
                    _stage.AddChild(new Way { Position = at + new Vector2(0, 14), Heading = way });
                    var doll = Add(m.Figure, at.X, at.Y, velocity: way * 90);
                    doll.Scale = Vector2.One * s;
                    doll.Team = PersonView.PlayerColors[m.Figure is "gas_marten" ? 0 : 1];
                    if (m.Motion != "") doll.Play(m.Motion);
                }
                x += room;
            }
            y += tall + 86;
        }
        GD.Print($"Arket är {y} högt.");
    }

    /// <summary>Några figurer stora, i alla sina rörelser och från de fem hållen.</summary>
    private void ShowClose(string[] figures, float zoom, float width)
    {
        float x = 30, y = 20;
        foreach (var name in figures)
        {
            var f = DollLibrary.Get(name);
            float wide = Mathf.Max(60, f.ShadowWidth + 30) * zoom, tall = (f.Height + 34) * zoom;
            foreach (var (motion, m) in f.Skeleton.Motions)
            {
                if (m.Moves[0] is not null || m.Poses[1] is null) continue;
                if (x + wide * Ways.Length > width)
                {
                    x = 30;
                    y += tall + 20;
                }
                Write(motion, x, y - 6, 16, Style.Ink);
                for (int d = 0; d < Ways.Length; d++)
                {
                    var doll = Add(name, x + wide * (d + 0.5f), y + tall - 14, motion, Ways[d] * 120);
                    doll.Play(motion);
                    doll.Scale = Vector2.One * zoom;
                }
                x += wide * Ways.Length + 10;
            }
            x = 30;
            y += tall + 26;
        }
    }

    /// <summary>En rutt som varje figur går, runt och runt, i figurens egna pixlar från mitten.</summary>
    private static readonly Vector2[] Rounds = { new(-90, -60), new(90, -60), new(90, 60), new(-90, 60), new(-90, -60), new(-90, 60), new(90, 60), new(-90, 60), new(0, -60), new(90, 60), new(90, -60) };

    private sealed class Walker
    {
        public required Klippdocka Doll { get; init; }
        public required Vector2 Middle { get; init; }
        public required float Speed { get; init; }
        public int Next { get; set; }
    }

    private readonly List<Walker> _walkers = new();

    private void ShowRounds(string[] figures, float zoom, float width, string gait)
    {
        float wide = 0, x = 0, y = 0;
        foreach (var name in figures)
        {
            var f = DollLibrary.Get(name);
            wide = Mathf.Max(wide, (f.ShadowWidth + 200) * zoom);
        }
        foreach (var name in figures)
        {
            if (x + wide > width) (x, y) = (0, y + 300 * zoom);
            var doll = new Klippdocka(name) { Scale = Vector2.One * zoom };
            _stage.AddChild(doll);
            if (gait != "") doll.Play(gait);
            else doll.Walk();
            var motion = DollLibrary.Get(name).Skeleton.Motions[doll.Motion];
            var w = new Walker { Doll = doll, Middle = new Vector2(x + wide / 2, y + 190 * zoom), Speed = motion.Length * 1.7f * zoom };
            doll.Position = w.Middle + Rounds[0] * zoom;
            _walkers.Add(w);
            x += wide;
        }
    }

    private void WalkRounds(float seconds, float zoom)
    {
        foreach (var w in _walkers)
        {
            var goal = w.Middle + Rounds[w.Next] * zoom;
            float step = w.Speed * seconds;
            if (w.Doll.Position.DistanceTo(goal) <= step) w.Next = (w.Next + 1) % Rounds.Length;
            else w.Doll.Face(goal - w.Doll.Position);
            w.Doll.Position = w.Doll.Position.MoveToward(goal, step);
            w.Doll.Advance(seconds, step / zoom);
        }
    }

    /// <summary>En liten pil på marken: åt det hållet är den på väg.</summary>
    private sealed partial class Way : Node2D
    {
        public Vector2 Heading { get; init; }

        public override void _Draw()
        {
            Vector2 tip = Heading * 9, side = Heading.Orthogonal() * 4.5f;
            DrawLine(-tip, tip, Style.Faded, 2, true);
            DrawLine(tip, tip - Heading * 6 + side, Style.Faded, 2, true);
            DrawLine(tip, tip - Heading * 6 - side, Style.Faded, 2, true);
        }
    }
}
