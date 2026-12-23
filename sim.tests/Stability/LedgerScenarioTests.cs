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
}
