using Hallonkriget.Sim.Advice;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Sim.Tests.Advice;

/// <summary>Har gården flera loger öppnar knappen i arméfliken den där en beställning kan bli av först, med utrustningen inräknad.</summary>
public class LodgeChoiceTests
{
    private readonly Farm _farm = new(width: 60, height: 40);
    private readonly Building _first, _second;

    public LodgeChoiceTests()
    {
        _first = _farm.PlaceDone("logen", 20, 12);
        _second = _farm.PlaceDone("logen", 32, 12);
    }

    private Building? Best => LodgeChoice.Best(_farm.State, 0);

    private void Recruits(Building b, int count, PersonJob job = PersonJob.InBarracks)
    {
        for (int i = 0; i < count; i++)
        {
            var p = _farm.State.SpawnPerson(0, PersonRole.Recruit, b.Entrance);
            p.Job = job;
            p.Target = b.Id;
        }
    }

    private void Order(Building b, string unit, int count) => _farm.Command(CommandType.OrderUnits, b.Id, _farm.Data.Unit(unit).Index, count);

    [Fact]
    public void TheOneWithTheGearGoesBeforeTheOneWithMoreRecruits()
    {
        Recruits(_first, 10);
        Recruits(_second, 1);
        _farm.Put(_second, "rafsa");
        Assert.Same(_second, Best);
    }

    [Fact]
    public void GearWithoutAnyoneToCarryItIsNotEnough()
    {
        _farm.Put(_first, "rafsa", 3);
        Recruits(_second, 1);
        _farm.Put(_second, "rafsa");
        Assert.Same(_second, Best);
    }

    [Fact]
    public void AllOfTheGearHasToBeThere()
    {
        Recruits(_first, 5);
        _farm.Put(_first, "hogaffel", 3);
        Recruits(_second, 1);
        _farm.Put(_second, "rafsa");
        Assert.Same(_second, Best);
    }

    [Fact]
    public void WhatIsOnItsWayCounts()
    {
        Recruits(_first, 10);
        Recruits(_second, 1);
        _second.Incoming[_farm.G("rafsa")]++;
        Assert.Same(_second, Best);
    }

    [Fact]
    public void RecruitsOnTheirWayCount()
    {
        Recruits(_first, 10);
        _farm.Put(_second, "rafsa");
        Recruits(_second, 1, PersonJob.ToWorkplace);
        Assert.Same(_second, Best);
    }

    [Fact]
    public void WhatIsInsideGoesBeforeWhatIsOnItsWay()
    {
        Recruits(_first, 5);
        _first.Incoming[_farm.G("rafsa")] += 5;
        Recruits(_second, 1);
        _farm.Put(_second, "rafsa");
        Assert.Same(_second, Best);
    }

    [Fact]
    public void TheQueueTakesItsShareFirst()
    {
        // Två räfsor är på väg till den första, men två är redan beställda. Den andra har bara en på väg, och ingen kö.
        Order(_first, "rafsbrigaden", 2);
        Recruits(_first, 5);
        _first.Incoming[_farm.G("rafsa")] += 2;
        Recruits(_second, 1);
        _second.Incoming[_farm.G("rafsa")]++;
        Assert.Same(_second, Best);
    }

    [Fact]
    public void AQueueThatWaitsForOtherGearTakesNothing()
    {
        // Högafflarna saknar allt, så räfsan och rekryten är lediga (GameState.FillOrders hoppar över dem).
        Order(_first, "hogaffelgardet", 3);
        Recruits(_first, 1);
        _farm.Put(_first, "rafsa");
        Recruits(_second, 4);
        Assert.Same(_first, Best);
    }

    [Fact]
    public void RecruitsSavedForAMachineAreNotFree()
    {
        Order(_first, "vedkatapulten", 1);
        Recruits(_first, 1);
        _farm.Put(_first, "vedkatapult");
        _farm.Put(_first, "rafsa");
        Recruits(_second, 1);
        _farm.Put(_second, "rafsa");
        Assert.Same(_second, Best);
    }

    [Fact]
    public void WithoutGearAnywhereTheRecruitsLeftOverDecide()
    {
        Recruits(_second, 3);
        Assert.Same(_second, Best);
        Recruits(_first, 5);
        Assert.Same(_first, Best);
        Order(_first, "rafsbrigaden", 4);
        Assert.Same(_second, Best);
    }

    [Fact]
    public void TheShortestQueueBreaksATie()
    {
        Order(_first, "gasskvadronen", 1);
        Assert.Same(_second, Best);
    }

    [Fact]
    public void AnyLodgeIsBetterThanNoneAndNoneIsNull()
    {
        Assert.Same(_first, Best);
        Assert.Null(LodgeChoice.Best(new Farm().State, 0));
        Assert.Null(LodgeChoice.Best(_farm.State, 1));
    }

    [Fact]
    public void TheOrdersThePlayerJustGaveCountToo()
    {
        // I paus ligger beställningen kvar i matchens kö, och gränssnittet räknar med den.
        Recruits(_first, 1);
        _farm.Put(_first, "rafsa");
        Recruits(_second, 1);
        _second.Incoming[_farm.G("rafsa")]++;
        Assert.Same(_first, Best);
        var rake = new[] { new UnitOrder(_farm.Data.Unit("rafsbrigaden").Index, 1) };
        Assert.Same(_second, LodgeChoice.Best(_farm.State, 0, b => b == _first ? rake : b.Orders, b => _farm.State.RecruitsIn(b).Count, (b, good) => b.InputCount(good)));
    }
}
