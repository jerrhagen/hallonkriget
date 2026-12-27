using System.Collections.Generic;
using System.Linq;
using Godot;
using Hallonkriget.Game.Ui;

namespace Hallonkriget.Game;

/// <summary>
/// Letar efter det som är för litet för ett finger, för telefonens gränssnitt (Regi, steget smatt). Skärmen är 400 enheter hög där, och på
/// en på drygt sex tum är en enhet 0,16 mm. Det som syns och går att trycka på ska vara minst 7 mm åt båda hållen.
/// </summary>
public static class TooSmall
{
    /// <summary>Lite mindre än ett finger (Phone.Finger): fem eller sex i bredd får vara en aning smalare, om de är höga.</summary>
    public const float Finger = Phone.Finger - 3;

    /// <summary>En rad per slag av knapp och storlek, med hur många de är. Det som bara delvis syns i en lista som rullar räknas med sin hela storlek.</summary>
    public static void Print(Node root)
    {
        var small = Buttons(root).Select(b => (Button: b, b.GetGlobalRect().Size)).Where(x => x.Size.X < Finger || x.Size.Y < Finger)
            .GroupBy(x => $"{Place(x.Button)} {x.Button.GetType().Name} {Mathf.RoundToInt(x.Size.X)} x {Mathf.RoundToInt(x.Size.Y)}").ToList();
        foreach (var group in small) GD.Print($"Smått: {group.Count()} {group.Key}{Name(group.First().Button)}");
        GD.Print($"Smått, summa: {small.Sum(g => g.Count())}");
    }

    private static IEnumerable<BaseButton> Buttons(Node node)
    {
        if (node is BaseButton b and not GoodCell { IsPressable: false } && b.IsVisibleInTree() && b.MouseFilter != Control.MouseFilterEnum.Ignore) yield return b;
        foreach (var child in node.GetChildren())
            foreach (var found in Buttons(child)) yield return found;
    }

    /// <summary>Den av spelets egna delar som knappen ligger i.</summary>
    private static string Place(Node button)
    {
        for (var node = button.GetParent(); node is not null; node = node.GetParent())
            if (node.GetType().Namespace?.StartsWith("Hallonkriget") == true) return node.GetType().Name;
        return "?";
    }

    private static string Name(BaseButton button) => button switch
    {
        IconButton { Caption: { Length: > 0 } caption } => $" ({caption})",
        Button { Text: { Length: > 0 } text } => $" ({text})",
        _ => "",
    };
}
