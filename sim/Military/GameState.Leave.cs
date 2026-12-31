using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.Military;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Sim;

/// <summary>
/// Att dra sig ur en strid. En grupp som får order att gå vänder ryggen till och går, i stället för att var och en stannar för fienden
/// intill sig. Det tar en stund att vända sig om, och då slår fienden fritt i ryggen: den som träffas stannar och slåss igen, de andra
/// kommer undan. Den som är snabbare hinner ifatt dem på vägen. Den som har försökt måste vila innan det går igen, så det lönar sig inte
/// att klicka om och om igen. Siffrorna står i data/units.json (rules.leave). Gubben lyder alltid (WalksAway).
///
/// Det gäller den som ger sina order som kommandon: spelaren, repriserna och spelplanerna. Datorn flyttar sina grupper direkt med
/// MoveGroup, och de stannar för den som står intill som förut (docs/beslut.md, 31 december 2026).
/// </summary>
public sealed partial class GameState
{
    private LeaveRules Leaving => Data.Combat.Leave;

    /// <summary>Är soldaten på väg ur en strid? Då går soldaten förbi den som står intill, utan att stanna.</summary>
    private bool LeavesFight(Person p) => TickCount < p.LeavesUntil;

    /// <summary>Har soldaten fått order att gå men inte hunnit vända sig om än?</summary>
    private bool IsTurningToLeave(Person p) => LeavesFight(p) && p.LeavesUntil - TickCount > Leaving.Ticks - Leaving.TurnTicks;

    /// <summary>Spelarens order att gå: står någon i gruppen intill en fiende går alla sin väg, utom den som nyss försökte.</summary>
    private void LeaveTheFight(Group g)
    {
        if (Leaving.Ticks <= 0 || !IsLocked(g)) return;
        foreach (int m in g.Members)
        {
            if (FindPerson(m) is not { Job: PersonJob.Soldiering } p || (p.LeavesUntil > 0 && TickCount < p.LeavesUntil + Leaving.RestTicks)) continue;
            p.LeavesUntil = TickCount + Leaving.Ticks;
        }
    }

    private bool IsLocked(Group g)
    {
        foreach (int m in g.Members)
            if (FindPerson(m) is { Job: PersonJob.Soldiering } p && HasFoeBeside(p)) return true;
        return false;
    }

    /// <summary>Ett slag tog: den som var på väg bort måste stanna och slåss.</summary>
    private void CaughtLeaving(Person p)
    {
        if (LeavesFight(p)) p.LeavesUntil = TickCount;
    }
}
