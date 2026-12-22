using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Sim.Tests.People;

/// <summary>
/// Synligt arbete (omtaget 2026-12-22, steg O2): samlarna går ut till sin ruta, arbetar där och bär
/// hem varan. Granar och grödor växer i steg.
/// </summary>
public class OutdoorWorkTests
{
    private static GameData Data => TestData.Game;
    private static int G(string id) => Data.GoodIndex(id);

    private static GameState NewMatch() => GameState.NewMatch(new MatchSetup(
        Seed: 1, MapWidth: 40, MapHeight: 40,
        Players: new[] { new PlayerSetup(Faction.Torpet, IsComputer: false) },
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

    private static Person WorkerOf(GameState s, Building b) => s.People.Single(p => p.Id == b.WorkerId);

    private static void Run(GameState s, int ticks)
    {
        for (int i = 0; i < ticks; i++) s.Tick(Array.Empty<Command>());
    }

    private static void GrownTree(GameState s, TilePoint p)
    {
        s.Map.SetTerrain(p, Terrain.Forest);
        for (int slot = 0; slot < GameMap.TreesPerTile; slot++) s.Map.SetTree(p, slot, TreeStage.Grown);
    }

    [Fact]
    public void WoodcutterWalksToTheTreeWorksThereAndCarriesTheLogHome()
    {
        var s = NewMatch();
        var koja = Working(s, "skogshuggarkojan", 10, 10);
        var tree = new TilePoint(10, 14);
        GrownTree(s, tree);
        var huggare = WorkerOf(s, koja);
        Assert.True(huggare.Inside);

        var seen = new List<PersonJob>();
        bool carriedLog = false, stoodAtTree = false;
        for (int i = 0; i < 400 && koja.OutputCount(G("timmer")) == 0; i++)
        {
            s.Tick(Array.Empty<Command>());
            if (seen.Count == 0 || seen[^1] != huggare.Job) seen.Add(huggare.Job);
            if (huggare.Job == PersonJob.Gathering)
            {
                stoodAtTree |= huggare.Tile == tree && !huggare.Inside;
                Assert.Equal(0, koja.OutputCount(G("timmer")));
                Assert.Equal(4, s.Map.TreeCount(tree, TreeStage.Grown));
            }
            if (huggare.Job == PersonJob.FromField) carriedLog |= huggare.Carrying == G("timmer");
        }
        Assert.Equal(new[] { PersonJob.ToField, PersonJob.Gathering, PersonJob.FromField, PersonJob.AtWork }, seen);
        Assert.True(stoodAtTree, "huggaren ska stå vid granen och arbeta");
        Assert.True(carriedLog, "huggaren ska bära hem timret");
        Assert.Equal(1, koja.OutputCount(G("timmer")));
        Assert.Equal(3, s.Map.TreeCount(tree, TreeStage.Grown));
        Assert.Equal(-1, huggare.Carrying);
        Assert.True(huggare.Inside);
    }

    [Fact]
    public void ATripTakesAboutAsLongAsTheRecipeWhenTheTreeIsClose()
    {
        // Gångtiden dras från arbetet på rutan, så att en samlare nära sin terräng gör lika mycket som förr.
        var s = NewMatch();
        var koja = Working(s, "skogshuggarkojan", 10, 10);
        GrownTree(s, new TilePoint(10, 12));
        GrownTree(s, new TilePoint(11, 12));
        int recipe = koja.Def.Recipes[0].Ticks;
        for (int i = 0; i < 4; i++)
        {
            Run(s, recipe + 30);
            Assert.True(koja.TakeOutput(G("timmer")), $"timmer {i + 1} efter {recipe + 30} tick");
        }
    }

    [Fact]
    public void TwoWoodcuttersNeverGoToTheSameTile()
    {
        var s = NewMatch();
        var a = Working(s, "skogshuggarkojan", 10, 10);
        var b = Working(s, "skogshuggarkojan", 12, 10);
        GrownTree(s, new TilePoint(11, 13));
        GrownTree(s, new TilePoint(11, 15));
        var pa = WorkerOf(s, a);
        var pb = WorkerOf(s, b);
        bool bothOut = false;
        for (int i = 0; i < 1500; i++)
        {
            s.Tick(Array.Empty<Command>());
            bool outA = pa.Job is PersonJob.ToField or PersonJob.Gathering;
            bool outB = pb.Job is PersonJob.ToField or PersonJob.Gathering;
            if (!outA || !outB) continue;
            bothOut = true;
            Assert.NotEqual(pa.TargetTile, pb.TargetTile);
        }
        Assert.True(bothOut);
    }

    [Fact]
    public void OnlyGrownTreesAreFelledAndSeedlingsGrowInSteps()
    {
        var s = NewMatch();
        var koja = Working(s, "skogshuggarkojan", 10, 10);
        var tree = new TilePoint(10, 13);
        s.Map.SetTerrain(tree, Terrain.Forest);
        for (int slot = 0; slot < GameMap.TreesPerTile; slot++) s.Map.SetTree(tree, slot, TreeStage.Stump);
        s.Map.SetTree(tree, 0, TreeStage.Seedling);

        var stages = new List<TreeStage> { TreeStage.Seedling };
        int period = Data.Outdoor.TreeGrowTicks;
        for (int i = 0; i < 2 * period && s.Map.TreeAt(tree, 0) != TreeStage.Grown; i++)
        {
            s.Tick(Array.Empty<Command>());
            Assert.Equal(0, s.Players[0].Produced[G("timmer")]);
            var stage = s.Map.TreeAt(tree, 0);
            if (stage != stages[^1]) stages.Add(stage);
        }
        Assert.Equal(new[] { TreeStage.Seedling, TreeStage.Young, TreeStage.Grown }, stages);
        Run(s, 400);
        Assert.Equal(1, s.Players[0].Produced[G("timmer")]);
    }

    [Fact]
    public void AForestOnTheMapStartsWithMixedAges()
    {
        var s = NewMatch();
        for (int y = 20; y < 30; y++)
        for (int x = 20; x < 30; x++)
            s.Map.SetTerrain(new TilePoint(x, y), Terrain.Forest);
        int Count(TreeStage stage) => s.Map.AllTiles().Sum(p => s.Map.TreeCount(p, stage));
        Assert.Equal(0, Count(TreeStage.Stump) - (s.Map.TileCount - 100) * GameMap.TreesPerTile);
        Assert.True(Count(TreeStage.Grown) > 200, "de flesta är fullvuxna");
        Assert.True(Count(TreeStage.Young) > 20);
        Assert.True(Count(TreeStage.Seedling) > 5);
    }

    [Fact]
    public void FarmerSowsTheFieldItGrowsInStepsAndIsHarvested()
    {
        var s = NewMatch();
        var aker = Working(s, "akern", 10, 10);
        var bonde = WorkerOf(s, aker);
        var tiles = Building.FieldTiles(aker.Def, aker.Origin).ToList();
        Assert.Equal(6, tiles.Count);
        Assert.All(tiles, t => Assert.Equal(CropStage.Plowed, s.Map.CropAt(t)));

        var seen = new HashSet<CropStage>();
        bool farmerOnField = false, carried = false;
        int mostChangesInOneTick = 0;
        var before = tiles.Select(t => s.Map.CropAt(t)).ToArray();
        for (int i = 0; i < 3000; i++)
        {
            s.Tick(Array.Empty<Command>());
            int changes = 0;
            for (int k = 0; k < tiles.Count; k++)
            {
                var stage = s.Map.CropAt(tiles[k]);
                seen.Add(stage);
                if (stage != before[k]) changes++;
                before[k] = stage;
            }
            mostChangesInOneTick = Math.Max(mostChangesInOneTick, changes);
            if (bonde.Job == PersonJob.Gathering) farmerOnField |= tiles.Contains(bonde.Tile);
            if (bonde.Job == PersonJob.FromField) carried |= bonde.Carrying == G("sad");
        }
        Assert.Subset(seen, new HashSet<CropStage> { CropStage.Plowed, CropStage.Sown, CropStage.Growing, CropStage.Ripe, CropStage.Stubble });
        Assert.Contains(CropStage.Sown, seen);
        Assert.Contains(CropStage.Growing, seen);
        Assert.Contains(CropStage.Ripe, seen);
        Assert.Contains(CropStage.Stubble, seen);
        Assert.Equal(1, mostChangesInOneTick);
        Assert.True(farmerOnField, "bonden ska stå på åkern och arbeta");
        Assert.True(carried, "bonden ska bära hem säden");
        Assert.True(s.Players[0].Produced[G("sad")] >= 5, $"fem minuter ska ge minst fem säd, gav {s.Players[0].Produced[G("sad")]}");
    }

    [Fact]
    public void PotatoesAreSownWhenTheyAreChosenAndHarvestedAsPotatoes()
    {
        var s = NewMatch();
        var aker = Working(s, "akern", 10, 10);
        s.Tick(new[] { new Command(s.TickCount, 0, CommandType.SelectRecipe, aker.Id, 1) });
        Run(s, 3000);
        Assert.Equal(0, s.Players[0].Produced[G("sad")]);
        Assert.True(s.Players[0].Produced[G("potatis")] > 0);
        var tiles = Building.FieldTiles(aker.Def, aker.Origin);
        Assert.All(tiles.Where(t => s.Map.CropAt(t) != CropStage.Plowed), t => Assert.Equal(1, s.Map.CropKindAt(t)));
    }

    [Fact]
    public void FishermanStandsOnTheShore()
    {
        var s = NewMatch();
        for (int x = 8; x <= 14; x++) s.Map.SetTerrain(new TilePoint(x, 9), Terrain.Water);
        var bod = Working(s, "fiskeboden", 10, 10);
        var fiskare = WorkerOf(s, bod);
        bool fished = false;
        for (int i = 0; i < 400 && bod.OutputCount(G("abborre")) == 0; i++)
        {
            s.Tick(Array.Empty<Command>());
            if (fiskare.Job != PersonJob.Gathering) continue;
            fished = true;
            Assert.NotEqual(Terrain.Water, s.Map.TerrainAt(fiskare.Tile));
            Assert.Equal(Terrain.Water, s.Map.TerrainAt(new TilePoint(fiskare.Tile.X, fiskare.Tile.Y - 1)));
        }
        Assert.True(fished);
        Assert.Equal(1, bod.OutputCount(G("abborre")));
    }

    [Fact]
    public void AGathererStaysHomeWhenTheOutputIsFull()
    {
        var s = NewMatch();
        var koja = Working(s, "skogshuggarkojan", 10, 10);
        for (int y = 12; y <= 14; y++) GrownTree(s, new TilePoint(10, y));
        Run(s, 3000);
        Assert.Equal(Building.StockLimit, koja.OutputCount(G("timmer")));
        var huggare = WorkerOf(s, koja);
        Assert.True(huggare.Inside);
        Assert.Equal(PersonJob.AtWork, huggare.Job);
    }

    [Fact]
    public void AWorkerWhoGivesUpOutdoorsLeavesTheHouseFreeAndComesBack()
    {
        var s = NewMatch();
        var koja = Working(s, "skogshuggarkojan", 10, 10);
        GrownTree(s, new TilePoint(10, 16));
        var huggare = WorkerOf(s, koja);
        while (huggare.Job != PersonJob.Gathering) s.Tick(Array.Empty<Command>());
        huggare.Mood = 1;
        huggare.MoodTimer = 1;
        Run(s, 3);
        Assert.Contains(huggare.Job, new[] { PersonJob.ToHome, PersonJob.Resting });
        Assert.Equal(-1, koja.CurrentRecipe);
        Assert.False(koja.HasWorker);

        Run(s, Data.Mood.RestTicks + 1200);
        Assert.True(s.Players[0].Produced[G("timmer")] > 0, "huggaren ska komma tillbaka och hugga");
    }
}
