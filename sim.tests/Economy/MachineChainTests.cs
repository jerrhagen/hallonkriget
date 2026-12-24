using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Sim.Tests.Economy;

/// <summary>
/// Omtaget (2026-12-22): maskinerna är varor. Bärarna tar skrotet till smedjan, järnet
/// till verkstan och maskinen till logen, där den blir en enhet.
/// </summary>
public class MachineChainTests
{
    [Theory]
    [InlineData(Faction.Torpet, "uppfinnarverkstan", "vedkatapult", "vedkatapulten")]
    [InlineData(Faction.Torpet, "uppfinnarverkstan", "angpiska", "angpiskan")]
    [InlineData(Faction.Storgarden, "maskinhallen", "traktor", "traktorn")]
    [InlineData(Faction.Storgarden, "maskinhallen", "skrinda", "hoskrindan")]
    public void FromScrapToAMachineOutsideTheBarn(Faction faction, string workshop, string good, string unit)
    {
        var farm = Farm.OnMap("hemmanet", faction);
        farm.LayPath(new TilePoint(3, 5), new TilePoint(3, 12));
        farm.LayPath(new TilePoint(3, 12), new TilePoint(30, 12));
        var store = farm.Place("boden", 6, 10);
        store.CompleteAtOnce(new[]
        {
            new GoodAmount(farm.G("skrot"), 12), new GoodAmount(farm.G("ved"), 30), new GoodAmount(farm.G("brador"), 10),
            new GoodAmount(farm.G("bensin"), faction == Faction.Storgarden ? 2 : 0), new GoodAmount(farm.G("lader"), 1),
            new GoodAmount(farm.G("hast"), faction == Faction.Storgarden ? 1 : 0), new GoodAmount(farm.G("slangbella"), 2), new GoodAmount(farm.G("kart"), 3),
        });
        foreach (var (id, x, y) in new[] { ("smedjan", 9, 10), (workshop, 13, farm.Data.Building(workshop).Height == 3 ? 9 : 10) })
        {
            var b = farm.PlaceDone(id, x, y);
            farm.State.SpawnPerson(0, PersonRole.Worker, farm.Home.Entrance, b.Def.Worker!);
        }
        var barn = farm.PlaceDone("logen", 18, 9);
        for (int i = 0; i < 6; i++) farm.State.SpawnPerson(0, PersonRole.Carrier, farm.Home.Entrance);
        var u = farm.Data.Unit(unit);
        for (int i = 0; i < u.Recruits; i++) farm.State.SpawnPerson(0, PersonRole.Recruit, barn.Entrance);
        farm.RunUntil(() => farm.State.CanEquip(barn, u), 8000, $"{good} i logen");
        farm.Command(CommandType.Equip, barn.Id, u.Index, 1);
        var machine = Assert.Single(farm.State.People, p => p.Unit == u.Index);
        if (u.IsRanged) farm.RunUntil(() => machine.Shots > 0, 3000, "något att skjuta med");
        else Assert.True(machine.Fuel > 0);
    }
}
