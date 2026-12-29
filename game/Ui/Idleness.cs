using System;
using System.Collections.Generic;
using System.Linq;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Advice;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Game.Ui;

/// <summary>Varför ett hus inte arbetar just nu.</summary>
public enum IdleKind : byte
{
    /// <summary>Det arbetar, eller börjar strax.</summary>
    None,
    /// <summary>Gården har nog av det huset gör.</summary>
    Enough,
    /// <summary>Varan ligger framme men sparas åt de andra husen.</summary>
    Saved,
    /// <summary>Grödan växer.</summary>
    Growing,

    // ---- Härifrån står huset still, och det är något att göra åt. ----

    /// <summary>Huset har ingen arbetare.</summary>
    Vacant,
    /// <summary>Utlagret är fullt av varan.</summary>
    Full,
    /// <summary>Varan fattas.</summary>
    Goods,
    /// <summary>Varan är spärrad i huset.</summary>
    Locked,
    /// <summary>Handlaren har inget att betala med.</summary>
    NoPay,
    /// <summary>Det finns inget att hämta i närheten.</summary>
    Bare,
    /// <summary>Grannens folk står i hallonsnåret.</summary>
    Thicket,
}

/// <summary>Vad en sekund i ett hus gick till, i översikten över hela gården (FarmPage).</summary>
public enum HouseTime : byte
{
    /// <summary>Räknas inte: ett bygge, ett taget hus, en stängd handel eller ett hus som inte gör några varor.</summary>
    None,
    /// <summary>Arbetaren är i gång, går ut efter något eller väntar på att grödan växer.</summary>
    Work,
    /// <summary>Det som behövs har inte kommit, eller finns inte.</summary>
    Short,
    /// <summary>Utlagret är fullt, eller så har gården nog av varan.</summary>
    Full,
    /// <summary>Huset har ingen arbetare.</summary>
    Vacant,
    /// <summary>Arbetaren äter, vilar eller är på väg dit eller tillbaka.</summary>
    Away,
}

/// <summary>
/// Orsaken till att ett hus inte arbetar, och varan det gäller (eller -1). Recipe är receptet som den som inget hittar är ute efter. Husets sida (BuildingPage) och listan över husen som står still
/// (Bottlenecks) frågar samma sak här, så att de aldrig säger olika. Läser bara tillståndet, klarar sig utan Godot och provas i
/// sim.tests/Diary.
/// </summary>
public readonly record struct Idleness(IdleKind Kind, int Good = -1, int Recipe = -1)
{
    /// <summary>Står huset still av något som spelaren kan göra något åt?</summary>
    public bool IsStop => Kind >= IdleKind.Vacant;

    /// <summary>
    /// Varför ett eget hus står still, sett över hela huset: också när det saknar arbetare. Den som är ute, äter eller vilar är ingen
    /// orsak, och inte heller ett bygge, ett taget hus, en stängd handel eller ett byte som ingen har valt.
    /// </summary>
    public static Idleness Of(GameState s, Building b)
    {
        if (b.Stage != BuildingStage.Done || b.IsTaken || b.Def.Worker is null) return default;
        if (b.WorkerId < 0) return PersonTexts.Awaited(s, b) is not null ? default : new(IdleKind.Vacant);
        if (!b.HasWorker || b.CurrentRecipe >= 0) return default;
        if (IsShut(s, b)) return default;
        if (HeldUpAtThicket(s, b)) return new(IdleKind.Thicket);
        return Locked(b, b.IsBlocked) is >= 0 and var locked ? new(IdleKind.Locked, locked) : AtWork(s, b, b.TradesInTurn);
    }

    /// <summary>Vad huset gör just nu, som en del av dess tid. why är svaret från Of för samma hus.</summary>
    public static HouseTime Time(GameState s, Building b, Idleness why)
    {
        if (b.Stage != BuildingStage.Done || b.IsTaken || b.Def.Worker is null || b.Def.Recipes.Length == 0) return HouseTime.None;
        switch (why.Kind)
        {
            case IdleKind.Vacant: return HouseTime.Vacant;
            case IdleKind.Full or IdleKind.Enough: return HouseTime.Full;
            case IdleKind.Growing: return HouseTime.Work;
            case not IdleKind.None: return HouseTime.Short;
        }
        if (b.WorkerId < 0) return HouseTime.Away; // Den som hör dit har gett upp och är på väg tillbaka.
        if (b.CurrentRecipe >= 0) return HouseTime.Work;
        if (IsShut(s, b)) return HouseTime.None;
        if (b.HasWorker) return HouseTime.Work;
        foreach (var p in s.People)
            if (p.Id == b.WorkerId) return p.Job is PersonJob.ToField or PersonJob.Gathering or PersonJob.FromField ? HouseTime.Work : HouseTime.Away;
        return HouseTime.Away;
    }

    /// <summary>Handeln är stängd, eller så har ingen valt något byte.</summary>
    private static bool IsShut(GameState s, Building b) =>
        b.Def.IsTrade && (s.Mission is { TradeClosed: true } || b.SelectedRecipe < 0 && !b.TradesInTurn) || b.Def.ClosedSundays && GameClock.IsSunday(s.Clock);

    /// <summary>Plockar huset i hallonsnåret, och står grannens folk där?</summary>
    public static bool HeldUpAtThicket(GameState s, Building b) =>
        !s.MayPickInThicket(b.Owner) && Turns(b).Any(r => r.Gather?.Terrain == Terrain.RaspberryThicket);

    /// <summary>Varan som är spärrad i huset, när inget av recepten går för det, eller -1. En sådan vara kommer inte hur länge man än väntar.</summary>
    public static int Locked(Building b, Func<int, bool> isBlocked)
    {
        var locks = Turns(b).Select(r => r.In.FirstOrDefault(a => b.InputCount(a.Good) < a.Count && isBlocked(a.Good))).ToList();
        return locks.Count > 0 && locks.All(a => a.Count > 0) ? locks[0].Good : -1;
    }

    /// <summary>Varför arbetaren, som är på plats, står still: utlagret är fullt, eller så saknas en vara.</summary>
    public static Idleness AtWork(GameState s, Building b, bool tradesInTurn)
    {
        var turns = Turns(b).ToList();
        if (turns.Count == 0) return default;
        // Gården har nog av det huset gör: katapulter, räfsor. Då ska järnet och brädorna räcka till annat.
        var first = turns[0];
        turns.RemoveAll(r => s.HasEnough(b, Array.IndexOf(b.Def.Recipes, r)));
        if (turns.Count == 0) return new(IdleKind.Enough, first.Out[0].Good);
        // Huset som turas om står still först när inget av recepten går. Då sägs det som fattas till det första med plats i utlagret.
        bool IsFull(GoodAmount a) => b.OutputCount(a.Good) + a.Count > Math.Max(Building.StockLimit, a.Count);
        var roomy = turns.Where(r => !r.Out.Any(IsFull)).ToList();
        if (roomy.Count == 0) return new(IdleKind.Full, turns[0].Out.First(IsFull).Good);
        var missing = roomy.Select(r => r.In.FirstOrDefault(a => b.InputCount(a.Good) < a.Count)).Where(a => a.Count > 0).ToList();
        if (missing.Count > 0)
        {
            // Det som är slut går före det som ligger framme och ska bäras hit. Bagaren med mjöl på väg och ingen ved väntar på veden.
            int gone = Standstill.Missing(s, b), good = gone >= 0 ? gone : missing[0].Good;
            if (s.LeftForOthers(b, good) > 0 && InStorage(s, b.Owner, good) > 0) return new(IdleKind.Saved, good);
            return new(gone >= 0 && b.Def.IsTrade && tradesInTurn ? IdleKind.NoPay : IdleKind.Goods, good);
        }
        if (b.Def.FieldWidth > 0) return new(IdleKind.Growing);
        return (roomy[0].Gather ?? b.Def.Gather) is null ? default : new(IdleKind.Bare, Recipe: Array.IndexOf(b.Def.Recipes, roomy[0]));
    }

    /// <summary>Receptet som är valt, eller alla som huset turas om mellan.</summary>
    public static IEnumerable<Recipe> Turns(Building b) => b.Def.Recipes.Where((_, i) => b.TakesTurn(i));

    /// <summary>Hur mycket av varan som ligger i gårdens förråd.</summary>
    public static int InStorage(GameState s, byte player, int good)
    {
        int n = 0;
        foreach (var b in s.Buildings)
            if (b.Owner == player && b.Def.IsStorage && b.Stage == BuildingStage.Done) n += b.OutputCount(good);
        return n;
    }
}
