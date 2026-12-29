using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using Hallonkriget.Game.Ui;

namespace Hallonkriget.Game;

/// <summary>
/// Letar efter det som är för litet för ett finger, för telefonens gränssnitt (Regi, steget smatt). Det som syns och går att trycka på ska
/// vara minst 7 mm. Det räknas i millimeter på en Pixel 9 och inte i enheter, för en enhet är olika stor med Liten, Vanlig och Stor.
/// </summary>
public static class TooSmall
{
    /// <summary>En Pixel 9 är så här hög på tvären, i millimeter.</summary>
    private const float PhoneHeight = 65;

    /// <summary>Ett finger, på en tiondel när. Fem eller sex i bredd får vara en aning smalare, om de är höga.</summary>
    private const float Tall = 6.9f, Wide = 6.6f;

    /// <summary>En rad per slag av knapp och storlek, med hur många de är. Det som bara delvis syns i en lista som rullar räknas med sin hela storlek.</summary>
    public static void Print(Window root)
    {
        float unit = PhoneHeight / root.GetVisibleRect().Size.Y;
        var all = Targets(root).Select(c => (Target: c, Size: c.GetGlobalRect().Size * unit)).ToList();
        var small = all.Where(x => x.Size.X < Wide || x.Size.Y < Tall)
            .GroupBy(x => $"{Place(x.Target)} {x.Target.GetType().Name} {Tenths(x.Size.X)} x {Tenths(x.Size.Y)} mm").ToList();
        foreach (var group in small) GD.Print($"Smått: {group.Count()} {group.Key}{Name(group.First().Target)}");
        var wide = Under<Fitted>(root).Where(f => f.IsVisibleInTree() && f.Outside > 0.5f).ToList();
        foreach (var page in wide) GD.Print($"Smått: sidan i lådan är {Tenths(page.Outside * unit)} mm för bred, så högerkanten syns inte");
        GD.Print($"Smått, summa: {small.Sum(g => g.Count()) + wide.Count} av {all.Count}. Den minsta är {Tenths(all.Select(x => Mathf.Min(x.Size.X, x.Size.Y)).DefaultIfEmpty().Min())} mm");
    }

    private static string Tenths(float mm) => mm.ToString("F1", CultureInfo.InvariantCulture);

    /// <summary>Knapparna, och fälten man skriver i.</summary>
    private static IEnumerable<Control> Targets(Node node)
    {
        if (node is BaseButton and not GoodCell { IsPressable: false } or LineEdit && node is Control c && c.IsVisibleInTree() && c.MouseFilter != Control.MouseFilterEnum.Ignore) yield return c;
        foreach (var child in node.GetChildren())
            foreach (var found in Targets(child)) yield return found;
    }

    private static IEnumerable<T> Under<T>(Node node) => node.GetChildren().SelectMany(c => Under<T>(c)).Concat(node is T found ? new[] { found } : System.Array.Empty<T>());

    /// <summary>Den av spelets egna delar som knappen ligger i.</summary>
    private static string Place(Node button)
    {
        for (var node = button.GetParent(); node is not null; node = node.GetParent())
            if (node.GetType().Namespace?.StartsWith("Hallonkriget") == true) return node.GetType().Name;
        return "?";
    }

    private static string Name(Control target) => target switch
    {
        IconButton { Caption: { Length: > 0 } caption } => $" ({caption})",
        Button { Text: { Length: > 0 } text } => $" ({text})",
        _ => "",
    };
}
