using System.Collections.Generic;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.People;
using Hallonkriget.Sim.Scouts;

namespace Hallonkriget.Sim;

/// <summary>
/// Datorns katt och hund, designdokumentet (Datorspelaren, Personlighet): Algot skickar Sixten för att stjäla i onödan, och
/// Holger skickar Major att skrämma bärare. Det är inte strategi utan karaktär, så målet väljs på måfå, men det gör att något
/// händer på gården långt före det första anfallet.
/// </summary>
public sealed partial class GameState
{
    private void PlayScout(Player player)
    {
        if (Data.Humor?.Scouts is not { } rules || ScoutOf(player.Id) is not { } s || !CanSendScout(player.Id)) return;
        // Hundarna är hämtade: vidare till grannen.
        bool gathered = s.State == ScoutState.Busy && s.Pack.Count > 0 && s.House >= 0 && _buildings[s.House].Owner == player.Id;
        if (s.State != ScoutState.Home && !gathered) return;
        int level = (int)player.Difficulty;
        if (s.NextErrand == 0) s.NextErrand = Determinism.IntMath.Max(TickCount, rules.FirstTick[level]) + rules.EveryTicks[level] * Rng.Range(0, 50) / 100;
        if (TickCount < s.NextErrand && !gathered) return;

        var neighbours = new List<byte>();
        foreach (var p in _players)
            if (AreEnemies(player.Id, p.Id) && !p.Defeated && HomeOf(p.Id) is not null) neighbours.Add(p.Id);
        if (neighbours.Count == 0) return;
        byte victim = neighbours[Rng.Next(neighbours.Count)];
        bool sent = s.IsCat ? GoStealing(s, victim, rules.TableOneIn) : GoScaring(s, victim, gathered);
        s.NextErrand = TickCount + (sent ? rules.EveryTicks[level] * Rng.Range(75, 125) / 100 : 20 * TicksPerSecond);
    }

    /// <summary>Vilket hus som helst där det finns något framme. Vad det är spelar ingen roll. Ibland blir det bordet.</summary>
    private bool GoStealing(Scout s, byte victim, int tableOneIn)
    {
        bool table = Rng.Next(tableOneIn) == 0;
        // Han går helst inte dit där hunden ligger, om det finns något annat.
        var door = HomeOf(victim)!.Entrance;
        int quiet = Data.Humor!.Scouts.HomeRadius + 2;
        List<Building> houses = new(), near = new();
        foreach (var b in _buildings)
        {
            if (b.Owner != victim || b.Stage != BuildingStage.Done || b.IsTaken) continue;
            if (table ? b.Def.Table > 0 : CanStealFrom(s, b) && HasLoot(b)) (Chebyshev(b.Entrance, door) <= quiet ? near : houses).Add(b);
        }
        if (houses.Count == 0) houses = near;
        if (houses.Count == 0) return false;
        var house = houses[Rng.Next(houses.Count)];
        SendScout(s.Owner, house.Entrance, house.Id);
        return s.State == ScoutState.Going;
    }

    private bool HasLoot(Building b)
    {
        for (int g = 0; g < Data.Goods.Count; g++) if (Available(b, g) > 0) return true;
        return false;
    }

    /// <summary>Dit en av grannens bärare är på väg med något. Finns det en hundkoja hemma hämtar han ibland hunden först.</summary>
    private bool GoScaring(Scout s, byte victim, bool gathered)
    {
        if (!gathered && Rng.Next(2) == 0)
            foreach (var b in _targets)
                if (b.Owner == s.Owner && IsKennel(b) && b.Stage == BuildingStage.Done && !b.IsTaken && b.AwayUntil == 0)
                {
                    SendScout(s.Owner, b.Entrance, b.Id);
                    return s.State == ScoutState.Going;
                }
        var targets = new List<TilePoint>();
        foreach (var p in _people)
            if (p.Owner == victim && p.Role == PersonRole.Carrier && !p.Inside && p.Carrying >= 0 && p.Path.Count > 0) targets.Add(p.Path[^1]);
        if (targets.Count == 0) return false;
        var at = targets[Rng.Next(targets.Count)];
        // En ruta från dörren: där går alla förbi.
        SendScout(s.Owner, new TilePoint(at.X, at.Y + 1), -1);
        return s.State == ScoutState.Going;
    }
}
