using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace Hallonkriget.Game.View;

/// <summary>
/// Husens bildfiler: läses i bakgrunden, ligger kvar medan de behövs och släpps sedan. De är två tredjedelar av spelets
/// bilder. Varje fil finns här en enda gång, för husens varianter delar stommen och kvarnens vingar.
///
/// En bild som ingen behöver avslutas i Sweep, på huvudtråden och bara när ingen annan har den. Får skräpsamlaren göra det sker
/// det på en annan tråd, och läses samma fil då igen tappar Godot 4.4 bort sig och kan krascha. Avslutas den medan någon har den
/// kvar ger GD.Load tillbaka samma avslutade objekt. Därför får ingen annan spara en husbild i ett fält: fråga HouseArt igen.
///
/// Med lätta bilder (LightPictures) är det inte Godot som läser husens filer, men de ligger här och släpps på samma sätt.
///
/// Slutscenen, dagboken, kartbordet och berättelsens sidor är lika stora och visas bara en stund. De går samma väg, med For.
/// </summary>
public static class HousePictures
{
    private static readonly Dictionary<string, Texture2D> Loaded = new();
    private static readonly HashSet<string> Asked = new();
    private static readonly Dictionary<string, int> Borrowed = new();

    /// <summary>Det ingen behöver, men som kanske fortfarande sitter i en nod som är på väg bort.</summary>
    private static readonly HashSet<string> Unwanted = new();

    /// <summary>Det som bara Look har bett om. Det släpps så fort någon har tittat.</summary>
    private static readonly HashSet<string> OnlyToLook = new();

    /// <summary>De lätta bilderna som är på väg in, och de hela som någon ska titta på.</summary>
    private static readonly Dictionary<string, Task<LightPictures.Half?>> Light = new(), Whole = new();

    /// <summary>Börjar läsa filen i bakgrunden.</summary>
    public static void Ask(string path)
    {
        Unwanted.Remove(path);
        OnlyToLook.Remove(path);
        if (Loaded.ContainsKey(path) || !Asked.Add(path)) return;
        if (LightPictures.Covers(path)) Light[path] = LightPictures.Begin(path);
        else ResourceLoader.LoadThreadedRequest(path);
    }

    public static bool IsReading(string path) => Asked.Contains(path) && !Loaded.ContainsKey(path)
        && (Light.TryGetValue(path, out var light) ? !light.IsCompleted : ResourceLoader.LoadThreadedGetStatus(path) == ResourceLoader.ThreadLoadStatus.InProgress);

    /// <summary>Bilden. Är den inte läst än väntar spelet på den.</summary>
    public static Texture2D Get(string path)
    {
        Unwanted.Remove(path);
        OnlyToLook.Remove(path);
        if (Loaded.TryGetValue(path, out var known)) return known;
        if (LightPictures.Covers(path)) Ask(path);
        return Loaded[path] = Asked.Contains(path) ? Fetch(path) : GD.Load<Texture2D>(path);
    }

    /// <summary>Det som någon har bett om, färdigläst. En fil som inte går att läsa lätt läses som vanligt.</summary>
    private static Texture2D Fetch(string path) =>
        !Light.Remove(path, out var light) ? (Texture2D)ResourceLoader.LoadThreadedGet(path) : LightPictures.Finish(light) ?? GD.Load<Texture2D>(path);

    /// <summary>Börjar läsa filen i bakgrunden, för Look.</summary>
    public static void AskToLook(string path)
    {
        if (LightPictures.Covers(path))
        {
            if (!Whole.ContainsKey(path)) Whole[path] = LightPictures.BeginWhole(path);
            return;
        }
        if (Loaded.ContainsKey(path) || Asked.Contains(path)) return;
        Ask(path);
        OnlyToLook.Add(path);
    }

    /// <summary>
    /// Det som är målat på bilden, för den som ska räkna om den. Behöver ingen annan bilden släpps den. Utan fönster kan svaret
    /// vara null: Godots låtsasritare tappar bort en bild ibland, när en annan läses på en annan tråd samtidigt.
    /// </summary>
    public static Image? Look(string path)
    {
        // Den lätta bilden duger inte: den som tittar räknar i filens mått, och ikonen ska vara lika skarp.
        if (LightPictures.Covers(path) && (Whole.Remove(path, out var whole) ? whole : LightPictures.BeginWhole(path)).GetAwaiter().GetResult() is { } read) return read.Image;
        bool wanted = (Loaded.ContainsKey(path) || Asked.Contains(path)) && !Unwanted.Contains(path) && !OnlyToLook.Contains(path);
        var image = Get(path).GetImage();
        if (!wanted) Unwanted.Add(path);
        return image;
    }

    /// <summary>Filen ligger kvar tills lika många har lämnat tillbaka den som har lånat den.</summary>
    public static void Borrow(string path)
    {
        Borrowed[path] = Borrowed.GetValueOrDefault(path) + 1;
        Ask(path);
    }

    /// <summary>En stor bild som owner visar. Den läses nu och släpps när owner lämnar trädet, så owner får spara den i ett fält.</summary>
    public static Texture2D For(Node owner, string path)
    {
        Borrow(path);
        bool returned = false;
        owner.TreeExited += () =>
        {
            if (returned) return;
            returned = true;
            Return(path);
        };
        return Get(path);
    }

    public static void Return(string path)
    {
        if (--Borrowed[path] > 0) return;
        Borrowed.Remove(path);
        Unwanted.Add(path);
    }

    /// <summary>Matchen är slut. Det som menyn eller nästa match ber om efter det här stannar, resten släpps.</summary>
    public static void ForgetAll() => Unwanted.UnionWith(Asked.Concat(Loaded.Keys).Where(p => !Borrowed.ContainsKey(p)));

    /// <summary>Släpper det som ingen behöver. Anropas i varje bildruta, och nästan alltid finns det inget att göra.</summary>
    public static void Sweep()
    {
        if (Unwanted.Count > 0) Unwanted.RemoveWhere(Release);
    }

    /// <summary>Svarar true när det inte finns något kvar att släppa.</summary>
    private static bool Release(string path)
    {
        if (!Loaded.TryGetValue(path, out var picture))
        {
            if (!Asked.Contains(path)) return true;
            // Det som är bett om måste hämtas, annars behåller motorn det.
            if (!IsReading(path)) Loaded[path] = Fetch(path);
            return false;
        }
        if (picture.GetReferenceCount() > 1) return false;
        picture.Dispose();
        Loaded.Remove(path);
        Asked.Remove(path);
        return true;
    }
}
