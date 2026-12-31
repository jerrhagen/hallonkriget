using Hallonkriget.Sim.Ai;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Determinism;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.Military;

namespace Hallonkriget.Sim;

/// <summary>
/// Datorspelaren och vakten från start (start.json, snabbstart.json), reflex 7. Innan gården har en loge går några av dem till
/// hallonsnåret, äter hemma och byts av. Där möter de grannens vakt, och matchens första strider blir små. De går aldrig till en
/// grannes gård: anfallen börjar när de gjorde förut, och vakten räknas inte med i armén som behövs för dem (<see cref="Armed"/>).
///
/// Den som inte anfaller först (lätt) skickar alltid lika många, hur många som än står där. De andra skickar alla som behövs,
/// och låter bli när de är för få. När logen står, eller grannens klocka vid snåret har börjat gå, tar <see cref="HoldThicket"/> över.
/// </summary>
public sealed partial class GameState
{
    /// <summary>Så många gånger starkare, i procent, får de som står i snåret vara för att vakten ska gå dit.</summary>
    private const int OutnumberedPercent = 150;

    /// <summary>Svarar nej när det inte längre är vaktens sak.</summary>
    private bool StandWatch(Player player, ComputerState ai, ComputerPlan plan, DifficultyPlan level, Building home)
    {
        if (level.Watch == 0 || player.Watch == 0 || !HasThicketVictory || HasBarn(player.Id) || RivalClock(player.Id) > 0) return false;
        if (TickCount < level.WatchFrom) return true;
        ai.Guard.RemoveAll(id => _groups[id].IsEmpty);
        var middle = ThicketMiddle(home);
        var (foes, enemy) = FoesInThicket(player.Id, middle);
        int guards = 0;
        for (int i = ai.Guard.Count - 1; i >= 0; i--)
        {
            var g = _groups[ai.Guard[i]];
            if (foes == 0 && AverageMood(g) < plan.Thicket.ReliefPercent)
            {
                ai.Guard.RemoveAt(i);
                MoveGroup(player.Id, g.Id, Gathering(home));
                continue;
            }
            guards += Worth(g);
        }

        if (guards == 0 && TickCount >= ai.WatchNext && TickCount - ai.AttackedAt >= CalmTicks)
        {
            // Hungriga går de inte. De äter hemma så snart det finns ett bord, som alla andra.
            Group? best = null;
            foreach (var g in _groups) if (CanGuard(g, player.Id, home) && (best is null || g.Members.Count > best.Members.Count)) best = g;
            if (best is null || (level.Attacks && foes * 100 > Worth(best) * OutnumberedPercent)) return true;
            // Så få som möjligt: resten står kvar hemma och är nästa avlösning. Mot den som är fler går alla, utom på lätt.
            int men = level.Attacks && foes > level.Watch * Rake ? best.Members.Count : level.Watch;
            while (best.Members.Count >= 2 * men) SplitGroup(player.Id, best.Id);
            ai.Guard.Add(best.Id);
            MoveGroup(player.Id, best.Id, middle);
            ai.OnWatch = true;
            ai.WatchNext = TickCount + level.WatchEvery;
        }
        LeadGuards(player.Id, ai, enemy, middle);
        return true;
    }

    /// <summary>Logen står. Den som inte anfaller först går hem från snåret, och ställer sig där igen när den brukar.</summary>
    private void EndWatch(byte player, ComputerState ai, DifficultyPlan level, Building home)
    {
        ai.OnWatch = false;
        if (level.Attacks) return;
        foreach (int id in ai.Guard) MoveGroup(player, id, Gathering(home));
        ai.Guard.Clear();
    }
}
