using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Hallonkriget.Game.Ui;

namespace Hallonkriget.Game;

/// <summary>
/// Mäter huvudmenyn i alla gränssnittets storlekar och säger om någon knapp eller rad hamnar utanför fönstret. En knapp till i menyn
/// får inte skjuta ut det som står längst ner. Steget heter menyprov (Regi.cs), och mäter menyn som den är: med Fortsätt om det finns
/// en match, och med raden om en ny version om --utgavor har svarat. Vad som var framme står i svaret.
/// </summary>
public static class Menyprov
{
    /// <summary>Så lite får något sticka ut, i gränssnittets enheter. Det är bara avrundning.</summary>
    private const float Slack = 0.5f;

    /// <summary>Lägger provet i kön. Menyn får några bildrutor på sig att ställa upp sig i varje storlek.</summary>
    public static void Queue(Queue<Action> steps, Window root)
    {
        float before = root.ContentScaleFactor;
        int outside = 0;
        foreach (int scale in Settings.Scales)
        {
            steps.Enqueue(() => root.ContentScaleFactor = scale / 100f);
            for (int i = 0; i < 4; i++) steps.Enqueue(() => { });
            steps.Enqueue(() => outside += Measure(root, scale));
        }
        steps.Enqueue(() =>
        {
            root.ContentScaleFactor = before;
            GD.Print($"Menyprov: {Settings.Scales.Length} storlekar, {outside} saker utanför fönstret. Knapparna är {string.Join(", ", Things(root).OfType<Button>().Select(b => b.Text))}");
        });
    }

    /// <summary>Hur många knappar och rader som inte syns hela.</summary>
    private static int Measure(Window root, int scale)
    {
        var window = root.GetVisibleRect();
        var things = Things(root);
        var hidden = things.Where(c => !window.Grow(Slack).Encloses(c.GetGlobalRect())).ToList();
        float last = things.Count == 0 ? 0 : things.Max(c => c.GetGlobalRect().End.Y);
        // Panelens ram ska också synas ända ner.
        float frame = things.Count == 0 ? 0 : Panel(things[0]).GetGlobalRect().End.Y - window.End.Y;
        GD.Print($"Menyprov: {scale} procent, fönstret är {window.Size.Y:F0} högt, det sista slutar vid {last:F0}" + (frame > Slack ? $", ramen är {frame:F0} för hög" : "") +
                 (hidden.Count > 0 ? $", syns inte hela: {string.Join(", ", hidden.Select(Name))}" : ""));
        return hidden.Count + (frame > Slack ? 1 : 0);
    }

    /// <summary>Allt med text i menyns panel, men inte på bladet bredvid.</summary>
    private static List<Control> Things(Window root) =>
        Below(root).OfType<MainMenu>().SelectMany(Below).OfType<Control>().Where(c => c is Button or Label { Text.Length: > 0 } && c.IsVisibleInTree() && !IsOnSheet(c)).ToList();

    private static bool IsOnSheet(Node node) => node is SheetPlace || node.GetParent() is { } above and not MainMenu && IsOnSheet(above);

    private static Control Panel(Node node) => node is PanelContainer panel ? panel : Panel(node.GetParent());

    private static IEnumerable<Node> Below(Node node) => node.GetChildren().SelectMany(c => Below(c).Prepend(c));

    private static string Name(Control c) => c is Button b ? b.Text : ((Label)c).Text;
}
