using Hallonkriget.Sim.Ai;
using Hallonkriget.Sim.Battlefield;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Determinism;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.Military;

namespace Hallonkriget.Sim;

/// <summary>
/// Datorn på ett slagfält. Den står uppställd en stund, så att den andra hinner ordna sina led, och går sedan till anfall med hela armén
/// på en gång. Kommer någon nära före det går den till anfall då. När den väl har börjat slutar den inte: den grupp som inte har någon
/// att slåss med får den närmaste fienden, varje sekund, tills ingen är kvar.
/// </summary>
public sealed partial class GameState
{
    /// <summary>En fiende så nära någon av de egna är ett anfall, och då väntar ingen längre.</summary>
    private const int AlarmTiles = 14;

    /// <summary>Så nära tar var grupp den fiende som är närmast. Längre bort går alla åt samma håll, i bredd.</summary>
    private const int OwnFoeTiles = 10;

    /// <summary>Den som tar över en armé mitt i en match ser sig om så länge först.</summary>
    private const int LookAroundTicks = 10 * TicksPerSecond;

    /// <summary>Så länge står datorn uppställd, räknat från matchens början, på en tiondel när.</summary>
    public static int BattleWaitTicks(Difficulty d) => TicksPerSecond * d switch
    {
        Difficulty.Easy => 240,
        Difficulty.Hard => 120,
        _ => 180,
    };

    private void PlayBattle(Player player, ComputerState ai)
    {
        var state = ai.Battle ??= new ComputerBattle { AdvanceAt = IntMath.Max(TickCount + LookAroundTicks, BattleWaitTicks(player.Difficulty) * Rng.Range(90, 110) / 100) };
        if (!state.Advancing && (TickCount >= state.AdvanceAt || FoeIsNear(player.Id))) state.Advancing = true;
        if (state.Advancing) Advance(player.Id);
        if (player.Difficulty != Difficulty.Easy) StormWhenItPays(player.Id);
        var level = HeroLevel.For(player.Difficulty);
        if (IsTurnOf(player, level.LookTicks) && HeroOf(player.Id) is { Group: >= 0 } hero) PlayTricks(player.Id, level, hero);
    }

    private bool FoeIsNear(byte player)
    {
        foreach (var p in _people)
        {
            if (p.Owner != player || !StillFights(p)) continue;
            if (p.CombatTicks > 0) return true;
            foreach (var q in _people)
                if (AreEnemies(q.Owner, player) && StillFights(q) && Chebyshev(p.Tile, q.Tile) <= AlarmTiles) return true;
        }
        return false;
    }

    /// <summary>
    /// Ger order åt alla som inte har någon att slåss med. Alla som är långt ifrån får samma mål i samma tick, och då marscherar de
    /// tillsammans (JoinMarch).
    /// </summary>
    private void Advance(byte player)
    {
        if (NearestFoeOfArmy(player) is not { } common) return;
        foreach (var g in _groups)
        {
            if (g.Owner != player || g.IsEmpty || Data.Units[g.Unit].Server) continue;
            bool has = g.Order == GroupOrder.AttackGroup && !_groups[g.Target].IsEmpty;
            if (NearestEnemyOf(g) is not { } near) return;
            var from = GroupMiddle(g);
            bool close = Chebyshev(from, GroupMiddle(near)) <= OwnFoeTiles;
            // Den som redan har sin fiende nära byter inte, och den som är på väg går vidare.
            if (has && (!close || Chebyshev(from, GroupMiddle(_groups[g.Target])) <= OwnFoeTiles)) continue;
            AttackGroup(player, g.Id, (close ? near : common).Id);
        }
    }

    /// <summary>Fiendegruppen närmast arméns mitt.</summary>
    private Group? NearestFoeOfArmy(byte player)
    {
        int x = 0, y = 0, n = 0;
        foreach (var p in _people)
        {
            if (p.Owner != player || !StillFights(p)) continue;
            x += p.Tile.X;
            y += p.Tile.Y;
            n++;
        }
        if (n == 0) return null;
        var middle = new TilePoint(x / n, y / n);
        Group? best = null;
        int nearest = int.MaxValue;
        foreach (var q in _people)
        {
            if (!AreEnemies(q.Owner, player) || !TakesRoom(q) || q.Group < 0 || Distance(middle, q.Tile) is var d && d >= nearest) continue;
            (nearest, best) = (d, _groups[q.Group]);
        }
        return best;
    }
}
