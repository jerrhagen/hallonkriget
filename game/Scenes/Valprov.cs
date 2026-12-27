using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Hallonkriget.Game.Ui;

namespace Hallonkriget.Game;

/// <summary>
/// Trycker på varje val på bladet som är framme i en meny, i alla kombinationer, och säger vilka val som gör att bladet byter
/// storlek eller att något på det flyttar sig. Ett blad ska ligga still när man väljer. Steget heter valprov (Regi.cs).
/// </summary>
public sealed class Valprov
{
    /// <summary>Knapparna som är ett val hör till den här gruppen. En ny sorts val på ett blad ska också dit.</summary>
    public const string Group = "val";

    /// <summary>Flikarna på ett blad som är delat (Ui/PhoneSheet.cs). Då provas allt en gång med varje flik framme.</summary>
    public const string Tabs = "flikar";

    /// <summary>Fler kombinationer än så provas inte. Då ändras ett val i taget, som på sidan med inställningarna.</summary>
    private const int Most = 1000;

    /// <summary>Så lite får något flytta sig, i gränssnittets enheter. Det är bara avrundning.</summary>
    private const float Slack = 0.5f;

    private sealed record Look(Rect2 Sheet, Dictionary<string, (string Name, Vector2 At)> Things);

    private readonly Window _root;
    private readonly Dictionary<string, Look> _seen = new();
    private int[] _now = Array.Empty<int>();

    private Valprov(Window root) => _root = root;

    /// <summary>Lägger provet i kön, ett steg i taget så att bladet hinner ställa upp sig emellan.</summary>
    public static void Queue(Queue<Action> steps, Window root)
    {
        var check = new Valprov(root);
        var rows = check.Rows();
        if (rows.Count == 0)
        {
            steps.Enqueue(() => GD.Print("Valprov: här finns inga val"));
            return;
        }
        // Ingenting behöver ritas för att mätas.
        steps.Enqueue(() => RenderingServer.RenderLoopEnabled = false);
        // En ensam knapp, som Mer, trycks in en gång och går inte att ångra. Den provas sist, och allt annat en gång till efter den.
        int once = rows.FindIndex(r => r.Count == 1);
        var counts = rows.Select(r => r.Count).ToArray();
        // Knapparna kan vara borta när provet är slut.
        var names = rows.ConvertAll(r => string.Join(", ", r.Select(Name)));
        var start = rows.Select(r => Math.Max(0, r.FindIndex(b => b.ToggleMode))).ToArray();
        check._now = start.ToArray();
        var all = counts.Aggregate(1L, (a, b) => a * b) <= Most ? Every(counts) : OneByOne(counts, start);
        int tabs = Math.Max(1, check.TabButtons().Count);
        for (int round = 0; round < tabs * (once < 0 ? 1 : 2); round++)
        {
            int now = round;
            if (round == tabs) steps.Enqueue(() => Press(check.Rows()[once][0]));
            if (check.TabButtons().Count > 0) steps.Enqueue(() => Press(check.TabButtons()[now % tabs]));
            foreach (var wanted in all)
            {
                steps.Enqueue(() => check.Choose(wanted));
                steps.Enqueue(() => { });
                steps.Enqueue(() => check._seen[Key(now, wanted)] = check.Measure());
            }
        }
        steps.Enqueue(() => check.Choose(start));
        if (check.TabButtons().Count > 0) steps.Enqueue(() => Press(check.TabButtons()[0]));
        steps.Enqueue(() =>
        {
            RenderingServer.RenderLoopEnabled = true;
            check.Report(names, all, start, counts.Aggregate(1L, (a, b) => a * b) <= Most, once, tabs);
        });
    }

    private static string Key(int round, int[] choice) => $"{round}:{string.Join(',', choice)}";

    private static List<int[]> Every(int[] counts)
    {
        var all = new List<int[]> { new int[counts.Length] };
        for (int i = 0; i < counts.Length; i++)
            all = all.SelectMany(c => Enumerable.Range(0, counts[i]).Select(v => With(c, i, v))).ToList();
        return all;
    }

    private static List<int[]> OneByOne(int[] counts, int[] start) =>
        counts.SelectMany((n, i) => Enumerable.Range(0, n).Select(v => With(start, i, v))).ToList();

    private static int[] With(int[] choice, int at, int value)
    {
        var other = choice.ToArray();
        other[at] = value;
        return other;
    }

    /// <summary>Trycker på knappen som heter så, på bladet som är framme.</summary>
    public static void Press(Window root, string name)
    {
        if (new Valprov(root).Find() is { } sheet && Below(sheet).OfType<Button>().FirstOrDefault(b => b.IsVisibleInTree() && !b.Disabled && Name(b) == name) is { } button) Press(button);
        else GD.Print($"Knappen {name} finns inte på bladet");
    }

    /// <summary>En Pixel 9 är så här hög på tvären, i millimeter, och ett finger behöver minst så här mycket.</summary>
    private const float PhoneHeight = 65, Finger = 7;

    /// <summary>
    /// Skriver hur stort det minsta man kan trycka på är, i millimeter på en telefon, och allt som är för litet för ett finger.
    /// Gäller allt som syns, också utanför bladet. Steget heter knappmatt (Regi.cs).
    /// </summary>
    public static void Sizes(Window root)
    {
        float unit = PhoneHeight / root.GetVisibleRect().Size.Y;
        var all = Below(root).OfType<Control>().Where(c => c is BaseButton or LineEdit && c.IsVisibleInTree()).Select(c => (Name: Name(c), Size: c.GetGlobalRect().Size * unit)).ToList();
        var small = all.Where(c => Mathf.Min(c.Size.X, c.Size.Y) < Finger).ToList();
        GD.Print($"Knappmått: {all.Count} att trycka på, {small.Count} mindre än {Finger} mm. Den minsta är {Tenths(all.Select(c => Mathf.Min(c.Size.X, c.Size.Y)).DefaultIfEmpty().Min())}");
        foreach (var (name, size) in small) GD.Print($"Knappmått: {name} är {Tenths(size.X)} gånger {Tenths(size.Y)}");
    }

    private static string Tenths(float mm) => mm.ToString("F1", System.Globalization.CultureInfo.InvariantCulture);

    private static void Press(Button button) => button.EmitSignal(BaseButton.SignalName.Pressed);

    private void Choose(int[] wanted)
    {
        for (int i = 0; i < wanted.Length; i++)
        {
            if (_now[i] == wanted[i]) continue;
            // Lobbyns bord byggs om när man väljer, så knapparna letas upp på nytt varje gång.
            Press(Rows()[i][wanted[i]]);
            _now[i] = wanted[i];
        }
    }

    /// <summary>Valen på bladet, uppifrån. Knappar bredvid varandra är samma val.</summary>
    private List<List<Button>> Rows() => Find() is not { } sheet ? new() :
        Below(sheet).OfType<Button>().Where(b => b.IsInGroup(Group) && !b.Disabled).GroupBy(b => b.GetParent()).Select(g => g.ToList()).ToList();

    private List<Button> TabButtons() => Find() is not { } sheet ? new() : Below(sheet).OfType<Button>().Where(b => b.IsInGroup(Tabs)).ToList();

    private Sheet? Find() => Below(_root).OfType<SheetPlace>().SelectMany(Below).OfType<Sheet>().FirstOrDefault(s => s.IsVisibleInTree());

    private static IEnumerable<Node> Below(Node node) => node.GetChildren().SelectMany(c => Below(c).Prepend(c));

    private static string Name(Control c) => c switch
    {
        Button { Text.Length: > 0 } b => b.Text,
        Label l => l.Text,
        _ => Below(c).OfType<Label>().FirstOrDefault()?.Text ?? c.GetClass(),
    };

    private Look Measure()
    {
        var things = new Dictionary<string, (string, Vector2)>();
        if (Find() is not { } sheet) return new(default, things);
        foreach (var c in Below(sheet).OfType<Control>().Where(c => c is Button or Label { Text.Length: > 0 } or LineEdit && c.IsVisibleInTree()))
        {
            // Samma sak är den på samma ställe i trädet, och en rad bara om den säger detsamma.
            string where = "";
            for (Node n = c; n != sheet; n = n.GetParent()) where = $"{n.GetIndex()}/{where}";
            things[c is Label l ? where + l.Text : where] = (Name(c), c.GlobalPosition);
        }
        return new(sheet.GetGlobalRect() with { Size = sheet.Size * sheet.Scale }, things);
    }

    private void Report(List<string> names, List<int[]> all, int[] start, bool every, int once, int tabs)
    {
        int rounds = tabs * (once < 0 ? 1 : 2), moving = 0;
        for (int i = 0; i < names.Count; i++)
        {
            int at = i;
            var pairs = at == once ? from tab in Enumerable.Range(0, tabs) from c in all select (_seen[Key(tab, c)], _seen[Key(tab + tabs, c)]) :
                from round in Enumerable.Range(0, rounds) from c in all
                where every ? c[at] > 0 : c.Where((v, j) => j != at).SequenceEqual(start.Where((_, j) => j != at))
                select (_seen[Key(round, With(c, at, every ? 0 : start[at]))], _seen[Key(round, c)]);
            var grown = Vector2.Zero;
            var moved = new Dictionary<string, float>();
            foreach (var (a, b) in pairs)
            {
                grown = grown.Max((a.Sheet.Size - b.Sheet.Size).Abs());
                foreach (var (key, (name, place)) in b.Things)
                    if (a.Things.TryGetValue(key, out var before) && before.At.DistanceTo(place) is > Slack and var far) moved[name] = Math.Max(moved.GetValueOrDefault(name), far);
            }
            bool still = grown.X <= Slack && grown.Y <= Slack && moved.Count == 0;
            if (!still) moving++;
            string most = moved.Count == 0 ? "" : $", {moved.Count} saker flyttar sig, mest {string.Join(" och ", moved.OrderByDescending(m => m.Value).Take(2).Select(m => $"{m.Key} ({m.Value:F0})"))}";
            GD.Print($"Valprov: {names[i]}: {(still ? "allt ligger still" : $"bladet ändras {grown.X:F0} på bredden och {grown.Y:F0} på höjden{most}")}");
        }
        var sheet = _seen[Key(0, all[0])].Sheet;
        GD.Print($"Valprov: {all.Count * rounds} sätt att välja, {moving} val flyttar något. Bladet är {sheet.Size.X:F0} gånger {sheet.Size.Y:F0}");
    }
}
