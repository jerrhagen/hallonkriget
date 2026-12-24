using Hallonkriget.Sim.Buildings;

namespace Hallonkriget.Sim;

/// <summary>
/// Logens kö: spelaren beställer tio räfsor och får dem allteftersom rekryterna och räfsorna kommer, i stället för att
/// klicka en gång per man när allt är på plats. Kön stannar inte: fattas något till det första görs det som går.
/// </summary>
public sealed partial class GameState
{
    private void OrderUnits(byte player, int building, int unit, int change)
    {
        if (OwnBuilding(player, building) is not { Def.Barracks: true, Stage: BuildingStage.Done, IsTaken: false } b) return;
        if (unit < 0 || unit >= Data.Units.Count || !CanOrder(player, Data.Units[unit])) return;
        int most = Data.Units[unit].MostPerFarm;
        b.ChangeOrder(unit, change, most > 0 ? most : Building.MostOrdered);
        FillOrders(b);
    }

    private void UpdateOrders()
    {
        if (TickCount % TicksPerSecond != 0) return;
        foreach (var b in _buildings)
            if (b.Orders.Count > 0) FillOrders(b);
    }

    private void FillOrders(Building b)
    {
        for (int i = 0; i < b.Orders.Count; i++)
        {
            var (unit, count) = b.Orders[i];
            int done = 0;
            while (done < count && EquipOne(b, Data.Units[unit])) done++;
            if (done == 0) continue;
            b.ChangeOrder(unit, -done);
            if (done == count) i--;
        }
    }
}
