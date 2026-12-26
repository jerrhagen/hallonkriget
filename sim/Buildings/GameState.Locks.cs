using Hallonkriget.Sim.Buildings;

namespace Hallonkriget.Sim;

/// <summary>
/// Låset på en vara sitter på huset. Den som har spärrat sylten i alla hus där den äts menar gården, inte husen som råkade
/// stå då: ett nytt kafferep åt upp tio spärrade burkar i femte speltestet.
/// </summary>
public sealed partial class GameState
{
    /// <summary>
    /// Ett färdigt hus ärver låset på en vara när alla andra hus på gården som tar den har det, och minst ett av dem använder
    /// den till samma sak: ett bord av ett bord, ett kök av ett kök. Är veden spärrad bara i Lanthandeln är det för att köket
    /// ska få den, och då ska det nya köket inte ärva. Förråden räknas inte, och lås som ingen har valt (veden i logen) ärvs inte.
    /// </summary>
    private void InheritLocks(Building built)
    {
        if (built.Def.IsStorage) return;
        var faction = _players[built.Owner].Faction;
        for (int good = 0; good < Data.Goods.Count; good++)
        {
            if (built.IsLockChosen(good) || !built.CanTake(good, faction)) continue;
            bool all = true, chosenByOneAlike = false;
            foreach (var b in _buildings)
            {
                if (b == built || b.Owner != built.Owner || b.IsTaken || b.Stage != BuildingStage.Done || b.Def.IsStorage || !b.CanTake(good, faction)) continue;
                all &= b.IsBlocked(good);
                chosenByOneAlike |= b.IsLockChosen(good) && (b.Def == built.Def || (b.Def.Table > 0 && built.Def.Table > 0));
            }
            if (all && chosenByOneAlike) built.ChooseBlocked(good, true);
        }
    }
}
