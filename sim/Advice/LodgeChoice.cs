using System;
using System.Collections.Generic;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Determinism;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Sim.Advice;

/// <summary>
/// Vilken loge som ska öppnas när gården har flera: den där en ny beställning kan bli av först. Att bara räkna rekryter öppnade en loge
/// med tio man och ingen utrustning, medan räfsorna låg i den andra.
///
/// Bara en fråga från gränssnittet. Det som redan är beställt får sitt först, som i GameState.FillOrders.
/// </summary>
public static class LodgeChoice
{
    public static Building? Best(GameState s, byte player) => Best(s, player, b => b.Orders, b => s.RecruitsIn(b).Count, (b, good) => b.InputCount(good));

    /// <summary>
    /// Först den där flest går att utrusta med det som är inne, sedan med det som är på väg dit. Går det ingenstans är det den med flest
    /// rekryter över när kön har fått sina, och sist den med kortast kö. Null när gården inte har någon färdig loge. Gränssnittet räknar
    /// med det spelaren nyss har beställt, som i paus inte har nått simuleringen än (Waiting).
    /// </summary>
    public static Building? Best(GameState s, byte player, Func<Building, IReadOnlyList<UnitOrder>> orders, Func<Building, int> recruits, Func<Building, int, int> gear)
    {
        Building? best = null;
        (int, int, int, int) bestScore = default;
        foreach (var b in s.Buildings)
        {
            if (b.Owner != player || !b.Def.Barracks || b.Stage != BuildingStage.Done || b.IsTaken) continue;
            var queue = orders(b);
            int inside = recruits(b), coming = 0, wanted = 0, length = 0;
            foreach (var p in s.People) if (p.Role == PersonRole.Recruit && p.Job == PersonJob.ToWorkplace && p.Target == b.Id) coming++;
            foreach (var (unit, count) in queue)
            {
                wanted += count * s.Data.Units[unit].Recruits;
                length += count;
            }
            var score = (Free(s, b, queue, inside, good => gear(b, good)), Free(s, b, queue, inside + coming, good => gear(b, good) + b.Incoming[good]), inside - wanted, -length);
            if (best is null || score.CompareTo(bestScore) > 0) (best, bestScore) = (b, score);
        }
        return best;
    }

    /// <summary>Hur många beställningar av den enhet det räcker längst till som kan gå ut när kön har fått det den kan använda.</summary>
    private static int Free(GameState s, Building b, IReadOnlyList<UnitOrder> queue, int recruits, Func<int, int> gear)
    {
        var used = new int[s.Data.Goods.Count];
        int Possible(UnitDef u)
        {
            if (s.HasMost(b.Owner, u)) return 0;
            int n = u.MostPerFarm > 0 ? 1 : int.MaxValue;
            foreach (var a in u.Gear) n = IntMath.Min(n, IntMath.Max(0, gear(a.Good) - used[a.Good]) / (a.Count * u.Squad));
            return n;
        }

        foreach (var (unit, count) in queue)
        {
            var u = s.Data.Units[unit];
            int ready = IntMath.Min(count, Possible(u)), n = u.Recruits > 0 ? IntMath.Min(ready, recruits / u.Recruits) : ready;
            foreach (var a in u.Gear) used[a.Good] += n * a.Count * u.Squad;
            recruits -= n * u.Recruits;
            // Fattas bara folket till en maskin sparas de åt den (GameState.SavingFor).
            if (n < ready && u.Recruits > 1) recruits = 0;
        }

        int most = 0;
        foreach (var u in s.Data.Units)
        {
            // Kaffedrängen behöver bara en rekryt och skulle göra varje loge med folk lika bra. Rekryterna räknas sist.
            if (u.Gear.Length == 0 || u.Fixed is not null || u.Household || !u.AllowedFor(s.Players[b.Owner].Faction) || !s.IsUnlocked(b.Owner, u)) continue;
            most = IntMath.Max(most, u.Recruits > 0 ? IntMath.Min(Possible(u), recruits / u.Recruits) : Possible(u));
        }
        return most;
    }
}
