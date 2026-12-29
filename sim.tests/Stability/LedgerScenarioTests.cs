using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Sim.Tests.Stability;

/// <summary>
/// Det varuräkningen (GoodsLedger) hittade i långa matcher, vart och ett i en liten gård där det går att se vad som händer.
/// </summary>
public class LedgerScenarioTests
{
    private static GameData Data => TestData.Game;
    private static int G(string id) => Data.GoodIndex(id);

    private static GameState NewMatch() => GameState.NewMatch(new MatchSetup(
        Seed: 1, MapWidth: 40, MapHeight: 40,
        Players: new[] { new PlayerSetup(Faction.Torpet, IsComputer: false, new TilePoint(4, 4)) },
        Data: Data));

    private static Building Working(GameState s, string id, int x, int y)
    {
        int count = s.Buildings.Count;
        s.Tick(new[] { new Command(s.TickCount, 0, CommandType.PlaceBuilding, Data.Building(id).Index, x, y) });
        Assert.True(s.Buildings.Count == count + 1, $"{id} kunde inte placeras på ({x},{y})");
        var b = s.Buildings[^1];
        b.CompleteAtOnce(Array.Empty<GoodAmount>());
        s.StaffAtOnce(b);
        return b;
    }

    /// <summary>
    /// Skogshuggaren som ger upp på väg hem tar stocken med sig till stugan (beslut 2026-10-08). Den stocken är huggen, så
    /// den ska räknas som tillverkad: annars finns det en stock i förrådet som ingen har gjort, och ett uppdrag som räknar
    /// det som görs (GoalKind.Make) räknar för lite.
    /// </summary>
    [Fact]
    public void TheLogOfAWoodcutterWhoGivesUpOnTheWayHomeCountsAsMade()
    {
        var s = NewMatch();
        var home = s.Buildings[0];
        var koja = Working(s, "skogshuggarkojan", 20, 10);
        var tree = new TilePoint(20, 16);
        s.Map.SetTerrain(tree, Terrain.Forest);
        for (int slot = 0; slot < GameMap.TreesPerTile; slot++) s.Map.SetTree(tree, slot, TreeStage.Grown);
        var huggare = s.People.Single(p => p.Id == koja.WorkerId);
        var ledger = new GoodsLedger(s);
        void Tick()
        {
            s.Tick(Array.Empty<Command>());
            ledger.AfterTick();
        }

        for (int i = 0; i < 2000 && huggare.Job != PersonJob.FromField; i++) Tick();
        Assert.Equal(PersonJob.FromField, huggare.Job);
        Assert.Equal(G("timmer"), huggare.Carrying);
        int stored = home.OutputCount(G("timmer")), made = s.Players[0].Produced[G("timmer")];

        huggare.Mood = 1;
        huggare.MoodTimer = 1;
        for (int i = 0; i < 2000 && huggare.Job != PersonJob.Resting; i++) Tick();
        Assert.Equal(PersonJob.Resting, huggare.Job);

        Assert.Equal(stored + 1, home.OutputCount(G("timmer")));
        Assert.Equal(made + 1, s.Players[0].Produced[G("timmer")]);
        Assert.Empty(ledger.Found);
    }

    /// <summary>
    /// Det som ligger på marken där ett hus ställs ut ska gå att hämta. Mitt under en ladugård är alla rutor runt om
    /// stängda, och då låg det kvar där för alltid, utan att synas och utan att någon kom åt det.
    /// </summary>
    [Fact]
    public void WhatLiesWhereAHouseIsPlacedIsMovedToTheDoor()
    {
        var s = NewMatch();
        var home = s.Buildings[0];
        int ved = G("ved"), stored = home.OutputCount(ved);
        s.Drop(new TilePoint(11, 9), ved, 2);
        var barn = s.PlaceForTest(0, Data.Building("ladugarden"), new TilePoint(10, 8));
        Assert.True(barn.Covers(new TilePoint(11, 9)));

        var lying = Assert.Single(s.Dropped);
        Assert.Equal(2, lying.Count);
        Assert.Equal(barn.Entrance, lying.Tile);

        for (int i = 0; i < 3000 && s.Dropped.Count > 0; i++) s.Tick(Array.Empty<Command>());
        for (int i = 0; i < 600 && s.Deliveries.Count > 0; i++) s.Tick(Array.Empty<Command>());
        Assert.Empty(s.Dropped);
        Assert.Equal(stored + 2, home.OutputCount(ved));
    }

    /// <summary>
    /// "Sylt räknas bara ihop med pannkakor" (beslut 2026-10-08): den som har ätit pannkakor får sylten också. Förut gällde
    /// det bara när pannkakorna var det sista hen åt, så en kopp kaffe emellan gjorde att sylten blev stående.
    /// </summary>
    [Fact]
    public void JamGoesWithThePancakesAlsoAfterACupOfCoffee()
    {
        var farm = new Farm();
        var table = farm.PlaceDone("kafferepet", 10, 5);
        table.SetBlocked(farm.G("kaffe"), false);
        farm.Put(table, "pannkakor");
        farm.Put(table, "kaffe");
        farm.Put(table, "sylt");
        var p = farm.State.SpawnPerson(0, PersonRole.Worker, table.Entrance, "ingen");
        p.Mood = 3;
        // Tre portioner, och varje portion tar sin tid sedan måltiden blev en stund vid bordet: den tredje tas när två är uppätna.
        farm.Run(2 * TestData.Game.Mood.PortionTicks + 5);
        Assert.Equal(0, table.InputCount(farm.G("pannkakor")));
        Assert.Equal(0, table.InputCount(farm.G("kaffe")));
        Assert.Equal(0, table.InputCount(farm.G("sylt")));
        Assert.Equal(3 + 60 + 20 + 15, p.Mood);
    }

    /// <summary>
    /// Två lag, och en fiende vid dörren till husen som ska tas. De tas i det tick provet vill: klockan vid dörren ställs fram
    /// strax innan. take svarar med husen som ska tas i just det här ticket, eller null när det inte är dags.
    /// </summary>
    private static (GameState State, GoodsLedger Ledger) TakenAtTheRightMoment(GameState s, Func<Building?> take)
    {
        for (int i = 0; i < 5000; i++)
        {
            var house = take();
            if (house is { CaptureTicks: > 0 }) house.CaptureTicks = 1_000_000;
            var ledger = new GoodsLedger(s);
            s.Tick(Array.Empty<Command>());
            if (house is { IsTaken: true }) return (s, ledger);
            // Dörrarna räknas en gång i sekunden. Var det inte nu börjar tiden om.
            foreach (var b in s.Buildings)
                if (b.CaptureTicks > 0) b.CaptureTicks = 1;
            foreach (var b in s.Buildings)
                while (b.Def.Id == "brunnen" && b.OutputCount(G("vatten")) > 2) b.TakeOutput(G("vatten"));
        }
        throw new Xunit.Sdk.XunitException("Huset togs aldrig i rätt tick");
    }

    private static GameState TeamsWithWells(out Building taken, out Building other)
    {
        var s = GameState.NewMatch(new MatchSetup(5, 120, 40, new[]
        {
            new PlayerSetup(Faction.Torpet, false, new TilePoint(5, 12), Team: 1),
            new PlayerSetup(Faction.Storgarden, false, new TilePoint(65, 12), Team: 1),
            new PlayerSetup(Faction.Storgarden, false, new TilePoint(100, 12), Team: 2),
        }, Data));
        taken = Working(s, "brunnen", 20, 28);
        // Den andra börjar en halv omgång senare, så att de aldrig blir klara i samma tick.
        for (int i = 0; i < 50; i++) s.Tick(Array.Empty<Command>());
        other = Working(s, "brunnen", 5, 28);
        return s;
    }

    /// <summary>En räfsa från det andra laget som står vid dörren tills huset är taget.</summary>
    private static void SendTo(GameState s, Building house)
    {
        var rake = s.SpawnSoldier(2, Data.Unit("rafsbrigaden"), new TilePoint(house.Entrance.X, house.Entrance.Y + 1));
        for (int i = 0; i < 2; i++) s.Tick(Array.Empty<Command>());
        s.Tick(new[] { new Command(s.TickCount, 2, CommandType.AttackBuilding, rake.Group, house.Id) });
    }

    /// <summary>
    /// Brunnen fick upp en hink i samma tick som den togs (grannarna 5, tick 42151, december 2026). Hinken gick med det som stod
    /// där förut, och det är inget fel. Men försvinner det en hink till någon annanstans i samma tick ska den hittas.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void WhatWasFinishedInTheTickTheHouseWasTakenGoesWithIt(bool alsoLost)
    {
        var s = TeamsWithWells(out var well, out _);
        SendTo(s, well);
        s.Buildings[0].PutOnTop(G("vatten"));
        int stood = 0;
        var (_, ledger) = TakenAtTheRightMoment(s, () =>
        {
            stood = well.OutputCount(G("vatten"));
            return well is { CurrentRecipe: >= 0, CycleTicksLeft: 1 } ? well : null;
        });
        if (alsoLost) Assert.True(s.Buildings[0].TakeOutput(G("vatten")));
        ledger.AfterTick();
        if (!alsoLost) Assert.Empty(ledger.Found);
        else Assert.StartsWith($"tick {s.TickCount}: {stood + 2} vatten försvann (högst {stood + 1} av dem", Assert.Single(ledger.Found));
    }

    /// <summary>
    /// Bara det tagna husets egen hink räknas. Här var den inte klar än, men en annan brunn fick upp sin i samma tick: en hink som
    /// försvinner då har ingen förklaring.
    /// </summary>
    [Fact]
    public void WhatAnotherHouseFinishedInThatTickExcusesNothing()
    {
        var s = TeamsWithWells(out var well, out var other);
        SendTo(s, well);
        s.Buildings[0].PutOnTop(G("vatten"));
        int stood = 0, made = 0;
        var (_, ledger) = TakenAtTheRightMoment(s, () =>
        {
            stood = well.OutputCount(G("vatten"));
            made = s.Players[0].Produced[G("vatten")];
            return other is { CurrentRecipe: >= 0, CycleTicksLeft: 1 } && well is { CurrentRecipe: >= 0, CycleTicksLeft: > 1 } ? well : null;
        });
        Assert.Equal(made + 1, s.Players[0].Produced[G("vatten")]);
        Assert.True(s.Buildings[0].TakeOutput(G("vatten")));
        ledger.AfterTick();
        Assert.StartsWith($"tick {s.TickCount}: {stood + 1} vatten försvann", Assert.Single(ledger.Found));
    }

    /// <summary>
    /// Lasset från lagkamraten ställdes in i samma tick som huset togs (lag 3, tick 29701, december 2026) och gick med resten. Bara
    /// lasset: en ved till som försvinner i samma tick ska hittas.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ALoadThatArrivesInTheTickTheHouseIsTakenGoesWithIt(bool alsoLost)
    {
        const int load = 4;
        for (int wait = 0; wait < GameState.TicksPerSecond; wait++)
        {
            var s = TeamsWithWells(out _, out _);
            var home = s.Buildings.First(b => b.Owner == 1);
            var sender = s.Buildings[0];
            for (int i = 0; i < load + 1; i++) sender.PutOnTop(G("sylt"));
            // Gårdens egen gubbe försvarar stugan när han är hemma.
            var hero = s.People.Single(p => p.Owner == 1 && p.Role == PersonRole.Soldier);
            s.Tick(new[] { new Command(s.TickCount, 1, CommandType.MoveGroup, hero.Group, 50, 30) });
            for (int i = 0; i < 400; i++) s.Tick(Array.Empty<Command>());
            SendTo(s, home);
            for (int i = 0; i < 30 + wait; i++) s.Tick(Array.Empty<Command>());
            s.Tick(new[] { new Command(s.TickCount, 0, CommandType.SendGoods, 1, G("sylt"), load) });
            var parcel = Assert.Single(s.Parcels);
            while (s.TickCount < parcel.ArrivesAt)
            {
                Assert.False(home.IsTaken);
                if (home.CaptureTicks > 0) home.CaptureTicks = 1;
                s.Tick(Array.Empty<Command>());
            }
            Assert.True(home.CaptureTicks > 0, "ingen står vid dörren");
            home.CaptureTicks = 1_000_000;
            int stood = home.OutputCount(G("sylt"));
            var ledger = new GoodsLedger(s);
            s.Tick(Array.Empty<Command>());
            Assert.Empty(s.Parcels);
            // Dörrarna räknas en gång i sekunden, och ett av tio tick är det rätta.
            if (!home.IsTaken) continue;
            if (alsoLost) Assert.True(sender.TakeOutput(G("sylt")));
            ledger.AfterTick();
            if (!alsoLost) Assert.Empty(ledger.Found);
            else Assert.StartsWith($"tick {s.TickCount}: {stood + load + 1} sylt försvann (högst {stood + load} av dem", Assert.Single(ledger.Found));
            return;
        }
        Assert.Fail("Huset togs aldrig i samma tick som lasset kom fram");
    }
}
