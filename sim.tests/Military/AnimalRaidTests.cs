using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Campaign;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Events;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.People;
using Hallonkriget.Sim.Tests.Campaign;

namespace Hallonkriget.Sim.Tests.Military;

/// <summary>
/// Granskningen: tio gäss vid minut 29 vann mot datorn på svår. Djur jagar ut folk och står i vägen, men det krävs en
/// människa vid dörren för att ta ett hus (F1, docs/beslut.md).
/// </summary>
public class AnimalRaidTests
{
    private static List<Person> Send(Farm farm, string unit, int count, Building house, byte owner = 1)
    {
        var men = Enumerable.Range(0, count).Select(i => farm.State.SpawnSoldier(owner, farm.Data.Unit(unit), new TilePoint(26 + i % 5, 20 + i / 5))).ToList();
        farm.Run(2);
        foreach (int g in men.Select(m => m.Group).Distinct()) farm.Command(CommandType.AttackBuilding, g, house.Id, player: owner);
        return men;
    }

    [Fact]
    public void GeeseChaseTheMillerHomeButTheMillStays()
    {
        var farm = new Farm(start: new TilePoint(5, 5));
        var mill = farm.PlaceDone("kvarnen", 20, 12);
        var miller = farm.State.SpawnPerson(0, PersonRole.Worker, mill.Entrance, "mjolnare");
        farm.RunUntil(() => mill.HasWorker, 100, "mjölnaren är på plats");
        farm.Put(mill, "sad", 5);
        Send(farm, "gasskvadronen", 10, mill);
        var seen = new List<GameEvent>();
        farm.RunUntil(() =>
        {
            seen.AddRange(farm.State.Events);
            return miller.Job is PersonJob.ToHome or PersonJob.Resting;
        }, 1500, "mjölnaren har gått hem");
        seen.AddRange(farm.State.Events);
        Assert.Contains(seen, e => e.Kind == GameEventKind.ChasedOut && e.Building == mill.Id && e.Player == 1);
        farm.Run(3000);
        Assert.False(mill.IsTaken);
        Assert.Equal(0, farm.State.Players[1].BuildingsTaken);
        Assert.True(mill.InputCount(farm.G("sad")) + mill.OutputCount(farm.G("mjol")) + farm.Home.OutputCount(farm.G("mjol")) > 0, "ingen har plundrat kvarnen");
    }

    [Theory, InlineData("rafsbrigaden", true), InlineData("slangbellepojkarna", true), InlineData("flaskkavalleriet", true),
     InlineData("gubben", false), InlineData("gasskvadronen", false), InlineData("honschocktruppen", false)]
    public void ItTakesAPersonToTakeAHouse(string unit, bool takes)
    {
        var farm = new Farm(start: new TilePoint(5, 5));
        var store = farm.PlaceDone("boden", 22, 18);
        Send(farm, unit, 1, store);
        farm.Run(400 + farm.State.TicksToTake(store));
        Assert.Equal(takes, store.IsTaken);
    }

    /// <summary>En enda man bland gässen räcker, och tar det lika lång tid för honom som annars.</summary>
    [Fact]
    public void OneManAmongTheGeeseTakesTheHouse()
    {
        var farm = new Farm(start: new TilePoint(5, 5));
        var store = farm.PlaceDone("boden", 22, 18);
        Send(farm, "gasskvadronen", 5, store);
        farm.Run(600);
        Assert.False(store.IsTaken);
        Send(farm, "rafsbrigaden", 1, store);
        farm.RunUntil(() => store.IsTaken, 1000 + farm.State.TicksToTake(store), "räfsan tar boden");
    }

    /// <summary>Gäss vid dörren skyddar huset och håller kvar ett taget, men tar inte tillbaka det.</summary>
    [Fact]
    public void AnimalsGuardAHouseButDoNotTakeItBack()
    {
        var farm = new Farm(start: new TilePoint(5, 5));
        var store = farm.PlaceDone("boden", 22, 18);
        farm.State.SpawnSoldier(0, farm.Data.Unit("gasskvadronen"), store.Entrance);
        farm.Run(20);
        store.TakenBy = 1;
        farm.Run(600);
        Assert.True(store.IsTaken);
        var man = farm.State.SpawnSoldier(0, farm.Data.Unit("rafsbrigaden"), store.Entrance);
        farm.Run(1);
        farm.Command(CommandType.MoveGroup, man.Group, store.Entrance.X, store.Entrance.Y + 1);
        farm.RunUntil(() => !store.IsTaken, 600, "räfsan tar tillbaka boden");
    }

    /// <summary>Uppdrag 5: gässen tar inte hönshuset, men har de hållit dörren länge nog räknas det som förlorat.</summary>
    [Fact]
    public void AMissionCanCountTheHouseAsLostToAnimals()
    {
        const string rules = """ "start": { "buildings": [ { "id": "honshuset", "at": [20, 12] } ] }, "neighbour": { "kind": "raiders" }, "goals": [ { "endure_minutes": 15 }, { "keep": "honshuset"SECONDS } ], "events": [ { "minute": 0, "wave": [ { "unit": "gasskvadronen", "count": 1, "at": [30, 13], "targets": ["honshuset"] } ] } ] """;
        var kept = TestMission.Start(rules.Replace("SECONDS", ""));
        kept.Run(4 * 600);
        Assert.Equal(MissionOutcome.Ongoing, kept.Mission!.Outcome);
        var lost = TestMission.Start(rules.Replace("SECONDS", ", \"animals_seconds\": 40"));
        for (int i = 0; i < 4 * 600 && lost.Mission!.Outcome == MissionOutcome.Ongoing; i++) lost.Run(1);
        Assert.Equal(MissionOutcome.Lost, lost.Mission!.Outcome);
        Assert.False(lost.Own("honshuset").IsTaken);
        Assert.InRange(lost.Own("honshuset").SiegeTicks, 400, 410);
    }
}
