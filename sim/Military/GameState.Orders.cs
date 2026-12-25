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

    /// <summary>
    /// Kön går runt: en av varje som har sin utrustning, sedan nästa, så att kaffedrängen inte väntar bakom sex räfsor när
    /// rekryterna kommer en i taget. Den som saknar utrustning hoppas över. Är det bara folket som fattas till en maskin med
    /// flera rekryter sparas de åt den, och de andra väntar tills den är ute, som i datorns loge.
    /// </summary>
    private void FillOrders(Building b)
    {
        while (NextOrder(b) is >= 0 and var unit && EquipOne(b, Data.Units[unit]))
        {
            if (Data.Units[unit].Recruits > 0) b.LastOrder = unit;
            b.ChangeOrder(unit, -1);
        }
    }

    /// <summary>Den i kön som ska ut härnäst, eller -1 när ingen kan det.</summary>
    private int NextOrder(Building b)
    {
        int saving = SavingFor(b);
        // Utan rekryter: gässen och hönsen tar inget från någon annan.
        foreach (var (unit, _) in b.Orders)
            if (Data.Units[unit].Recruits == 0 && CanEquip(b, Data.Units[unit])) return unit;
        if (saving >= 0) return CanEquip(b, Data.Units[saving]) ? saving : -1;
        int n = b.Orders.Count, after = 0;
        for (int i = 0; i < n; i++) if (b.Orders[i].Unit == b.LastOrder) after = i + 1;
        for (int k = 0; k < n; k++)
            if (b.Orders[(after + k) % n].Unit is var unit && CanEquip(b, Data.Units[unit])) return unit;
        return -1;
    }

    /// <summary>
    /// Enheten i logens kö som rekryterna sparas åt: den första som vill ha flera på en gång och har allt annat på plats.
    /// -1 när ingen är det.
    /// </summary>
    public int SavingFor(Building b)
    {
        foreach (var (unit, _) in b.Orders)
            if (Data.Units[unit] is { Recruits: > 1 } u && !HasMost(b.Owner, u) && HasGear(b, u)) return unit;
        return -1;
    }
}
