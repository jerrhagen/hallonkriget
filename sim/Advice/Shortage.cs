using System.Collections.Generic;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Sim.Advice;

/// <summary>Varför materialet till ett bygge inte kommer.</summary>
public enum ShortageKind : byte
{
    /// <summary>Råvaran görs, men den räcker inte.</summary>
    TooSlow,
    /// <summary>Ett annat hus tar av samma råvara (Vedboden tar timret).</summary>
    Shared,
    /// <summary>Huset som ska hämta råvaran hittar ingen där det står.</summary>
    NothingLeft,
    /// <summary>Spelaren har spärrat råvaran i huset.</summary>
    Locked,
    /// <summary>Varan ligger i ett förråd som inte lämnar ut den.</summary>
    HeldBack,
    /// <summary>Varan ligger färdig, och alla bärare är upptagna med annat.</summary>
    NotFetched,
    /// <summary>Huset går för fullt med råvaran på hög, och det räcker ändå inte. Det behövs ett till.</summary>
    Overloaded,
}

/// <summary>
/// Det som ett bygge hänger på: Material fattas på byggplatsen, och House är huset att titta på. Good är det som fattas där,
/// Source gör det och Other tar också av det.
/// </summary>
public sealed record Shortage(ShortageKind Kind, int Material, Building House, int Good, Building? Source = null, Building? Other = null)
{
    /// <summary>
    /// Följer kedjan bakåt från bygget, högst två led: brädorna, sågboden, timret, skogshuggaren. Null när inget är fel eller
    /// när någon annan varning vet det: ett hus som fattas (HandWork) och en arbetare som fattas (NoWorker).
    /// </summary>
    public static Shortage? Of(GameState s, Building site)
    {
        for (int good = 0; good < s.Data.Goods.Count; good++)
            if (site.MaterialNeeded(good) - site.Incoming[good] > 0 && Cause(s, site.Owner, good) is { } cause) return cause;
        return null;
    }

    private static Shortage? Cause(GameState s, byte owner, int material)
    {
        var lies = Lies(s, owner, material);
        var makers = Makers(s, owner, material);
        // Det som just är färdigt är inte kvarglömt, när huset har arbete på hög och fortsätter. Då är det huset som är för litet.
        foreach (var (maker, recipe) in makers)
            if (maker == lies && !maker.IsHeld(material) && maker.OutputCount(material) < maker.Def.StockLimit - 1 && PiledUp(s, owner, maker, recipe) is not null)
            {
                lies = null;
                break;
            }
        // Ligger det i förrådet syns det däruppe att det finns, och då är det bara att vänta på sin tur.
        if (lies is not null) return lies.Def.IsStorage && !lies.IsHeld(material) ? null : Unmoved(s, owner, material, lies, material);
        Shortage? found = null, swamped = null;
        foreach (var (maker, recipe) in makers)
        {
            var piled = PiledUp(s, owner, maker, recipe);
            // En som arbetar räcker: då kommer det, och det är bara att vänta. Utom när råvaran växer på hög bakom den.
            if (maker.CurrentRecipe >= 0 && piled is null) return null;
            if (maker.CurrentRecipe >= 0) swamped ??= new(ShortageKind.Overloaded, material, maker, piled!.Value);
            else found ??= Idle(s, owner, material, maker, recipe);
        }
        return swamped is null ? found : NeedsAnother(s, swamped.House) ? swamped : null;
    }

    /// <summary>
    /// Råvaran som huset har fullt av, och som det ändå ligger mer av på gården, eller null. Ligger det inget mer är det råvaran
    /// som är knapp, och ett hus till hade bara delat på den. En plats får vara tom: den som arbetar tog nyss därifrån.
    /// </summary>
    private static int? PiledUp(GameState s, byte owner, Building maker, Recipe recipe)
    {
        foreach (var a in recipe.In)
            if (maker.InputCount(a.Good) + maker.Incoming[a.Good] < maker.Def.StockLimit - 1 || Lies(s, owner, a.Good) is not { } lies || lies.IsHeld(a.Good)) return null;
        return recipe.In.Length > 0 ? recipe.In[0].Good : null;
    }

    /// <summary>
    /// Går det att bygga ett till, och har alla som finns fullt upp? Är ett redan på väg, eller står det och väntar på sin arbetare
    /// eller på råvaran, är det det som ska hinna komma igång först.
    /// </summary>
    private static bool NeedsAnother(GameState s, Building house)
    {
        if (!house.Def.Buildable || !s.IsUnlocked(house.Owner, house.Def)) return false;
        foreach (var b in s.Buildings)
        {
            if (b.Owner != house.Owner || b.Def != house.Def || b.IsTaken || b.Stage == BuildingStage.Ruined) continue;
            if (b.Stage != BuildingStage.Done || b.WorkerId < 0 || PiledUp(s, b.Owner, b, b.Def.Recipes[0]) is null) return false;
        }
        return true;
    }

    /// <summary>Varför står huset still?</summary>
    private static Shortage? Idle(GameState s, byte owner, int material, Building maker, Recipe recipe)
    {
        if (IsDry(s, maker, recipe)) return new(ShortageKind.NothingLeft, material, maker, material);
        foreach (var a in recipe.In)
        {
            int good = a.Good;
            if (maker.InputCount(good) + maker.Incoming[good] >= a.Count) continue;
            if (maker.IsBlocked(good)) return new(ShortageKind.Locked, material, maker, good);
            if (Lies(s, owner, good) is { } lies) return Unmoved(s, owner, material, lies, good);
            Building? source = null, dry = null;
            foreach (var (b, r) in Makers(s, owner, good))
                if (IsDry(s, b, r)) dry ??= b;
                else source ??= b;
            if (source is null) return dry is null ? null : new(ShortageKind.NothingLeft, material, dry, good);
            foreach (var other in s.Buildings)
                if (other.Owner == owner && other != maker && other.Def != maker.Def && IsOpen(other) && other.WorkerId >= 0 && other.Uses(good) && !other.IsBlocked(good))
                    return new(ShortageKind.Shared, material, maker, good, source, other);
            return new(ShortageKind.TooSlow, material, maker, good, source);
        }
        return null;
    }

    /// <summary>Huset där varan ligger färdig utan att någon är på väg efter den. Ett förråd som håller den kvar bara om den inte finns någon annanstans.</summary>
    internal static Building? Lies(GameState s, byte owner, int good)
    {
        Building? held = null;
        foreach (var b in s.Buildings)
        {
            if (b.Owner != owner || b.IsTaken || b.OutputCount(good) - b.Outgoing[good] <= 0) continue;
            if (!b.IsHeld(good)) return b;
            held ??= b;
        }
        return held;
    }

    /// <summary>Den ligger där för att den är spärrad, eller för att ingen hinner. Är någon bärare ledig hämtas den strax.</summary>
    private static Shortage? Unmoved(GameState s, byte owner, int material, Building house, int good)
    {
        if (house.IsHeld(good)) return new(ShortageKind.HeldBack, material, house, good);
        return HasIdleCarrier(s, owner) ? null : new(ShortageKind.NotFetched, material, house, good);
    }

    internal static bool HasIdleCarrier(GameState s, byte owner)
    {
        foreach (var p in s.People)
            if (p.Owner == owner && p.Role == PersonRole.Carrier && p.Job == PersonJob.Idle) return true;
        return false;
    }

    /// <summary>Husen som gör varan och har någon som gör den.</summary>
    private static List<(Building House, Recipe Recipe)> Makers(GameState s, byte owner, int good)
    {
        var found = new List<(Building, Recipe)>();
        foreach (var b in s.Buildings)
        {
            if (b.Owner != owner || !IsOpen(b) || b.Def.IsTrade || (b.Def.Worker is not null && b.WorkerId < 0)) continue;
            foreach (var r in b.Def.Recipes)
                foreach (var a in r.Out)
                    if (a.Good == good) found.Add((b, r));
        }
        return found;
    }

    internal static bool IsDry(GameState s, Building b, Recipe r) => (r.Gather ?? b.Def.Gather) is { } g && b.CurrentRecipe < 0 && !s.HasSource(b, g);

    private static bool IsOpen(Building b) => b.Stage == BuildingStage.Done && !b.IsTaken;
}

/// <summary>
/// Hur länge ett bygge har hängt på samma hus. Att det kommer en bräda då och då räknas inte som att felet är borta: är
/// kedjan bruten sågar hantlangarna för hand, en i minuten. Först när den har gått som den ska en stund börjar det om.
/// </summary>
public sealed class ShortageWatch
{
    /// <summary>Så länge har felet varit borta innan det är glömt.</summary>
    public const int Forgotten = 15 * GameState.TicksPerSecond;

    private Shortage? _now;
    private int _since, _seen;

    /// <summary>Det som är fel sedan minst patience, eller null. Anropas varje gång rådgivaren tittar.</summary>
    public Shortage? Update(GameState s, byte player, int patience)
    {
        Shortage? found = null;
        foreach (var b in s.Buildings)
            if (found is null && b.Owner == player && b.Stage == BuildingStage.Construction) found = Shortage.Of(s, b);
        if (found is not null)
        {
            if (found.House != _now?.House || found.Kind != _now.Kind) _since = s.TickCount;
            (_now, _seen) = (found, s.TickCount);
        }
        else if (s.TickCount - _seen >= Forgotten) _now = null;
        return _now is not null && s.TickCount - _since >= patience ? _now : null;
    }
}
