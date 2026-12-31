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
/// att slåss med får den närmaste fienden, tills ingen är kvar.
///
///     Lätt      ger nya order en gång i minuten, så den grupp som har slagit sin fiende blir stående
///     Normal    ger nya order varje sekund, och stormar när det är nära
///     Svår      stannar på vägen när det är långt, ordnar leden och går sedan samlat. Den stormar inte: i en stor strid förlorar den som
///               löser upp sina led och blir andfådd
///
/// Mät med sim.cli dator 200 svar normal --karta=slagfaltet (och stora_slaget, latt) när något här ändras.
/// </summary>
public sealed partial class GameState
{
    /// <summary>En fiende så nära någon av de egna är ett anfall, och då väntar ingen längre.</summary>
    private const int AlarmTiles = 14;

    /// <summary>Så nära tar var grupp den fiende som är närmast. Längre bort går alla åt samma håll, i bredd.</summary>
    private const int OwnFoeTiles = 10;

    /// <summary>Lätt: så långt är det mellan orderna. Att hålla tillbaka några grupper gav ett av lägren åtta slag av tio.</summary>
    private const int SlowOrderTicks = 60 * TicksPerSecond;

    /// <summary>Svår: är det längre än så här till fienden stannar armén på vägen, så långt ifrån, och väntar högst så länge på de sista.</summary>
    private const int LongMarchTiles = 40, LineUpTiles = 18, LineUpTicks = 90 * TicksPerSecond;

    /// <summary>
    /// Svår: är det nära redan från början, som på Stora slaget, står armén så länge till innan den går rakt på. På Slagfältet, där den
    /// marscherar fram först, gjorde samma väntan att den vann 43 slag av 100 mot normal som Torpet och 83 som Storgården.
    /// </summary>
    private const int StandTicks = 30 * TicksPerSecond;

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
        if (!state.Advancing && (FoeIsNear(player.Id) || (TickCount >= state.AdvanceAt && !IsLiningUp(player, state)))) (state.Advancing, state.AdvanceAt) = (true, TickCount);
        if (state.Advancing && (player.Difficulty != Difficulty.Easy || (TickCount - state.AdvanceAt) % SlowOrderTicks == 0)) Advance(player.Id);
        if (player.Difficulty != Difficulty.Easy) StormWhenItPays(player.Id, onlyBusy: player.Difficulty == Difficulty.Hard);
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

    /// <summary>Är armén på väg till platsen där den ordnar leden? Första gången frågan ställs ger den sig av om det är
    /// långt nog, och annars står den kvar en stund till.</summary>
    private bool IsLiningUp(Player player, ComputerBattle state)
    {
        if (player.Difficulty != Difficulty.Hard) return false;
        if (state.LineUpUntil == 0)
        {
            bool marches = MarchCloser(player.Id);
            state.LineUpUntil = TickCount + (marches ? LineUpTicks : 1);
            if (!marches) state.AdvanceAt = TickCount + StandTicks;
            return true;
        }
        if (TickCount >= state.LineUpUntil) return false;
        foreach (var g in _groups)
            if (g.Owner == player.Id && !g.IsEmpty && g.Order == GroupOrder.Move) return true;
        return false;
    }

    /// <summary>Flyttar hela uppställningen rakt mot fienden, tills den som står längst fram har LineUpTiles kvar. Svarar nej när det är för nära för det.</summary>
    private bool MarchCloser(byte player)
    {
        if (NearestFoeOfArmy(player) is not { } foe || MiddleOfArmy(player) is not { } from) return false;
        int nearest = int.MaxValue;
        foreach (var p in _people)
        {
            if (p.Owner != player || !StillFights(p)) continue;
            foreach (var q in _people)
                if (AreEnemies(q.Owner, player) && StillFights(q)) nearest = IntMath.Min(nearest, Chebyshev(p.Tile, q.Tile));
        }
        var to = GroupMiddle(foe);
        int dx = to.X - from.X, dy = to.Y - from.Y, far = Chebyshev(from, to), steps = nearest - LineUpTiles;
        if (nearest <= LongMarchTiles || far == 0) return false;
        bool any = false;
        foreach (var g in _groups)
        {
            if (g.Owner != player || g.IsEmpty) continue;
            var move = Data.Units[g.Unit].Vehicle ? MoveClass.Vehicle : MoveClass.Foot;
            var there = new TilePoint(IntMath.Clamp(g.Anchor.X + dx * steps / far, 1, Map.Width - 2), IntMath.Clamp(g.Anchor.Y + dy * steps / far, 1, Map.Height - 2));
            if (NearestTile(there, 8, p => Map.IsWalkable(p, move)) is not { } at) continue;
            MoveGroup(player, g.Id, at);
            any = true;
        }
        return any;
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
        if (MiddleOfArmy(player) is not { } middle) return null;
        Group? best = null;
        int nearest = int.MaxValue;
        foreach (var q in _people)
        {
            if (!AreEnemies(q.Owner, player) || !TakesRoom(q) || q.Group < 0 || Distance(middle, q.Tile) is var d && d >= nearest) continue;
            (nearest, best) = (d, _groups[q.Group]);
        }
        return best;
    }

    private TilePoint? MiddleOfArmy(byte player)
    {
        int x = 0, y = 0, n = 0;
        foreach (var p in _people)
        {
            if (p.Owner != player || !StillFights(p)) continue;
            x += p.Tile.X;
            y += p.Tile.Y;
            n++;
        }
        return n == 0 ? null : new TilePoint(x / n, y / n);
    }
}
