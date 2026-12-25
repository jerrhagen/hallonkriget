using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Sim.Tests.Military;

/// <summary>Logens kö: tio räfsor beställs på en gång och görs när rekryterna och räfsorna kommer.</summary>
public class OrderTests
{
    private static int Rake => TestData.Game.Unit("rafsbrigaden").Index;
    private static int Guard => TestData.Game.Unit("hogaffelgardet").Index;

    private static (Farm, Building) Start()
    {
        var farm = new Farm(start: new TilePoint(5, 5));
        return (farm, farm.PlaceDone("logen", 14, 5));
    }

    private static void Recruits(Farm farm, Building barn, int count)
    {
        int before = farm.State.RecruitsIn(barn).Count;
        for (int i = 0; i < count; i++) farm.State.SpawnPerson(0, PersonRole.Recruit, barn.Entrance);
        farm.RunUntil(() => farm.State.RecruitsIn(barn).Count + farm.State.People.Count(p => p.Unit == Rake) >= before + count, 100, "rekryterna är i logen");
    }

    private static int Count(Farm farm, int unit) => farm.State.People.Count(p => p.Owner == 0 && p.Unit == unit);

    [Fact]
    public void TenRakesComeAsTheMenAndTheRakesDo()
    {
        var (farm, barn) = Start();
        farm.Command(CommandType.OrderUnits, barn.Id, Rake, 10);
        Assert.Equal(new[] { new UnitOrder(Rake, 10) }, barn.Orders);
        farm.Put(barn, "rafsa", 3);
        Recruits(farm, barn, 5);
        farm.Run(20);
        Assert.Equal(3, Count(farm, Rake));
        Assert.Equal(new[] { new UnitOrder(Rake, 7) }, barn.Orders);
        farm.Put(barn, "rafsa", 9);
        Recruits(farm, barn, 6);
        farm.Run(20);
        Assert.Equal(10, Count(farm, Rake));
        Assert.Empty(barn.Orders);
        Assert.Single(farm.State.RecruitsIn(barn));
    }

    [Fact]
    public void WhatIsAtHandIsMadeAtOnce()
    {
        var (farm, barn) = Start();
        farm.Put(barn, "rafsa", 1);
        Recruits(farm, barn, 1);
        farm.Command(CommandType.OrderUnits, barn.Id, Rake, 1);
        Assert.Equal(1, Count(farm, Rake));
        Assert.Empty(barn.Orders);
    }

    [Fact]
    public void TheFirstInTheQueueDoesNotStopTheNext()
    {
        var (farm, barn) = Start();
        farm.Command(CommandType.OrderUnits, barn.Id, Guard, 2);
        farm.Command(CommandType.OrderUnits, barn.Id, Rake, 2);
        farm.Put(barn, "rafsa", 1);
        Recruits(farm, barn, 1);
        farm.Run(20);
        Assert.Equal(new[] { new UnitOrder(Guard, 2), new UnitOrder(Rake, 1) }, barn.Orders);
    }

    [Fact]
    public void TheQueueCanBeChangedAndHasALimit()
    {
        var (farm, barn) = Start();
        farm.Command(CommandType.OrderUnits, barn.Id, Rake, 5);
        farm.Command(CommandType.OrderUnits, barn.Id, Rake, -2);
        Assert.Equal(3, barn.Orders.Single().Count);
        farm.Command(CommandType.OrderUnits, barn.Id, Rake, int.MaxValue);
        Assert.Equal(Building.MostOrdered, barn.Orders.Single().Count);
        farm.Command(CommandType.OrderUnits, barn.Id, Rake, int.MinValue);
        Assert.Empty(barn.Orders);
        // Grannens loge, gubben, vedtraven, Storgårdens traktor och enheter som inte finns går inte att beställa.
        farm.Command(CommandType.OrderUnits, barn.Id, Rake, 5, player: 1);
        foreach (int unit in new[] { "gubben", "vedtraven", "traktorn" }.Select(id => TestData.Game.Unit(id).Index).Append(-1).Append(99))
            farm.Command(CommandType.OrderUnits, barn.Id, unit, 1);
        Assert.Empty(barn.Orders);
    }

    [Fact]
    public void ATakenLogeForgetsItsOrdersAndTheQueueIsInTheChecksum()
    {
        var farm = new Farm(start: new TilePoint(5, 5));
        var barn = farm.PlaceDone("logen", 26, 20);
        ulong before = farm.State.Hash();
        farm.Command(CommandType.OrderUnits, barn.Id, Rake, 5);
        var other = new Farm(start: new TilePoint(5, 5));
        other.PlaceDone("logen", 26, 20);
        other.Run(1);
        Assert.NotEqual(before, farm.State.Hash());
        Assert.NotEqual(other.State.Hash(), farm.State.Hash());
        farm.Run(20);
        farm.State.SpawnSoldier(1, farm.Data.Unit("hogaffelgardet"), barn.Entrance);
        farm.Run(1);
        farm.Command(CommandType.AttackBuilding, 1, barn.Id, player: 1);
        farm.RunUntil(() => barn.IsTaken, 1200, "logen är tagen");
        Assert.Empty(barn.Orders);
    }

    /// <summary>Kaffedrängen vill bara ha en rekryt. Förut väntade han bakom sex räfsor som tog dem en i taget.</summary>
    [Fact]
    public void TheQueueGoesRoundWhenTheMenComeOneAtATime()
    {
        var (farm, barn) = Start();
        int server = TestData.Game.Unit("kaffedrangen").Index;
        farm.Put(barn, "rafsa", 6);
        farm.Command(CommandType.OrderUnits, barn.Id, Rake, 6);
        farm.Command(CommandType.OrderUnits, barn.Id, server, 1);
        Recruits(farm, barn, 1);
        farm.Run(20);
        Assert.Equal((1, 0), (Count(farm, Rake), Count(farm, server)));
        farm.State.SpawnPerson(0, PersonRole.Recruit, barn.Entrance);
        farm.RunUntil(() => Count(farm, server) == 1, 200, "kaffedrängen");
        Assert.Equal(new[] { new UnitOrder(Rake, 5) }, barn.Orders);
    }

    /// <summary>Femte speltestet: hästen och skrindan stod klara i tre minuter medan räfsorna bakom tog rekryterna en i taget.</summary>
    [Fact]
    public void RecruitsAreSavedForTheMachineThatOnlyLacksMen()
    {
        var (farm, barn) = Start();
        int machine = TestData.Game.Unit("vedkatapulten").Index;
        farm.Put(barn, "rafsa", 3);
        farm.Command(CommandType.OrderUnits, barn.Id, Rake, 3);
        farm.Command(CommandType.OrderUnits, barn.Id, machine, 1);
        // Utan katapulten går räfsorna först.
        Assert.Equal(-1, farm.State.SavingFor(barn));
        Recruits(farm, barn, 1);
        farm.Run(20);
        Assert.Equal(1, Count(farm, Rake));

        farm.Put(barn, "vedkatapult", 1);
        Assert.Equal(machine, farm.State.SavingFor(barn));
        Recruits(farm, barn, 1);
        farm.Run(50);
        Assert.Equal((1, 0), (Count(farm, Rake), Count(farm, machine)));
        farm.State.SpawnPerson(0, PersonRole.Recruit, barn.Entrance);
        farm.RunUntil(() => Count(farm, machine) == 1, 200, "katapulten");
        Assert.Equal(new[] { new UnitOrder(Rake, 2) }, barn.Orders);
        farm.State.SpawnPerson(0, PersonRole.Recruit, barn.Entrance);
        farm.RunUntil(() => Count(farm, Rake) == 2, 200, "räfsorna fortsätter");
    }
}
