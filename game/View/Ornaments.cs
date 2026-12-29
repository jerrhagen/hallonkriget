using System;
using System.Collections.Generic;
using Godot;

namespace Hallonkriget.Game.View;

/// <summary>
/// Det som bara är pynt får aldrig fälla gården. En bild till mejeribilen som inte fanns stoppade en gång hela Gard._Ready, och då
/// fanns varken rådgivare, fingrar, sparknapp eller Avsluta (docs/beslut.md, 26 december 2026). Det gömda, de vilda djuren, fisken,
/// nattfjärilarna, röken, vädret och vinden går därför genom det här: går något av dem sönder står det i loggen, det tas bort tills nästa gård
/// öppnas, och resten går vidare.
///
/// Felet göms inte: raden i loggen har undantaget med sig, och slumpklicken, startprovet och emulatorn räknar den som ett fel.
/// Det spelaren behöver för att spela ska inte hit. --trasigt=bilen,regnet låtsas att något av dem går sönder och --trasigt=allt att
/// vart och ett gör det (utom gomt, som är hela listan över det gömda på en gång). tools/slumpklick.py pynt provar att gården går ändå.
/// </summary>
public static class Ornaments
{
    private static readonly HashSet<string> _broken = new();
    private static string[] _pretended = Array.Empty<string>();

    public static void Read(IReadOnlyDictionary<string, string> args) =>
        _pretended = args.TryGetValue("trasigt", out var names) ? names.Split(',', StringSplitOptions.RemoveEmptyEntries) : Array.Empty<string>();

    /// <summary>En ny gård: allt får en chans till.</summary>
    public static void Begin() => _broken.Clear();

    /// <summary>Är det helt? Frågas inuti samma try som använder det, för med --trasigt är det här det går sönder.</summary>
    public static bool Works(string what)
    {
        if (IsBroken(what)) return false;
        if (_pretended.Length > 0 && (Array.IndexOf(_pretended, what) >= 0 || _pretended[0] == "allt" && what != "gomt")) throw new InvalidOperationException($"--trasigt={what}");
        return true;
    }

    /// <summary>Gick det sönder tidigare på den här gården?</summary>
    public static bool IsBroken(string what) => _broken.Count > 0 && _broken.Contains(what);

    public static void Broke(string what, Exception why)
    {
        if (_broken.Add(what)) GD.PrintErr($"Pyntet {what} gick sönder och är borta tills nästa gård öppnas: {why}");
    }

    /// <summary>Lägger ut pyntet på on. Null om det inte gick.</summary>
    public static T? Lay<T>(string what, Node on, Func<T> make) where T : Node
    {
        try
        {
            if (!Works(what)) return null;
            var it = make();
            on.AddChild(it);
            return it;
        }
        catch (Exception why)
        {
            Broke(what, why);
            return null;
        }
    }

    /// <summary>Frågar pyntet om något. Är det trasigt svarar det ingenting. how ska vara static, som i Let.</summary>
    public static TAnswer? Ask<T, TWith, TAnswer>(string what, T it, TWith with, Func<T, TWith, TAnswer?> how)
    {
        try
        {
            return Works(what) ? how(it, with) : default;
        }
        catch (Exception why)
        {
            Broke(what, why);
            return default;
        }
    }

    /// <summary>Låter pyntet göra sitt i en bildruta. how ska vara static och få allt den behöver i with, så att inget läggs på högen.</summary>
    public static void Let<T, TWith>(string what, T it, TWith with, Action<T, TWith> how)
    {
        try
        {
            if (it is not null && Works(what)) how(it, with);
        }
        catch (Exception why)
        {
            Broke(what, why);
            if (it is CanvasItem item) item.Hide();
            if (it is CanvasLayer layer) layer.Hide();
        }
    }
}
