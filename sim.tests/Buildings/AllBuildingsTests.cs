using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Sim.Tests.Buildings;

/// <summary>Alla 36 byggnader i data (omtaget 2026-12-22), och reglerna de behöver.</summary>
public class AllBuildingsTests
{
    private static GameData Data => TestData.Game;
    private static int G(string id) => Data.GoodIndex(id);

    private static GameState NewMatch() => GameState.NewMatch(new MatchSetup(
        Seed: 1, MapWidth: 40, MapHeight: 40,
        Players: new[]
        {
            new PlayerSetup(Faction.Torpet, IsComputer: false),
            new PlayerSetup(Faction.Storgarden, IsComputer: false),
        },
        Data: Data));

    private static Building Place(GameState s, string id, int x, int y, byte player = 0)
    {
        int count = s.Buildings.Count;
        s.Tick(new[] { new Command(s.TickCount, player, CommandType.PlaceBuilding, Data.Building(id).Index, x, y) });
        Assert.True(s.Buildings.Count == count + 1, $"{id} kunde inte placeras på ({x},{y})");
        return s.Buildings[^1];
    }

    /// <summary>Färdig byggnad med arbetaren på plats.</summary>
    private static Building Working(GameState s, string id, int x, int y, byte player = 0)
    {
        var b = Place(s, id, x, y, player);
        b.CompleteAtOnce(Array.Empty<GoodAmount>());
        s.StaffAtOnce(b);
        return b;
    }

    private static void Run(GameState s, int ticks)
    {
        for (int i = 0; i < ticks; i++) s.Tick(Array.Empty<Command>());
    }

    private static void Fill(GameState s, Terrain t, int x0, int y0, int x1, int y1)
    {
        for (int y = y0; y <= y1; y++)
        for (int x = x0; x <= x1; x++)
            s.Map.SetTerrain(new TilePoint(x, y), t);
    }

    /// <summary>
    /// Aron om kafferepet: "Vad innebär det att kaffe är spärrat? Och varför?" En spärr som spelaren inte har satt säger varför den finns. Logens ved
    /// släpps av sig själv när katapulten är framme, och där säger rutan det (Waiting.OpensByItself).
    /// </summary>
    [Fact]
    public void ALockFromTheStartSaysWhy()
    {
        Assert.Contains(Data.Buildings, b => b.Blocked.Length > 0 && !b.Barracks);
        foreach (var b in Data.Buildings.Where(b => b.Blocked.Length > 0 && !b.Barracks))
        {
            Assert.StartsWith("Spärrad från början: ", b.BlockedWhy);
            Assert.EndsWith(".", b.BlockedWhy);
            Assert.All(b.Blocked, g => Assert.Contains(Data.Goods[g].Name.ToLowerInvariant(), b.BlockedWhy));
        }
        Assert.All(Data.Buildings.Where(b => b.Blocked.Length == 0), b => Assert.Equal("", b.BlockedWhy));
    }

    [Fact]
    public void EveryBuildingInTheTableIsInTheData()
    {
        // Produktionskedjor, Alla byggnader: 36 rader, där stugan och mangårdsbyggnaden delar en.
        string[] table =
        {
            "stugan", "mangardsbyggnaden", "boden", "skogshuggarkojan", "sagboden", "vedboden",
            "stenrojarboden", "brunnen", "akern", "angen", "honshuset", "gashagen", "grisstian", "ladugarden",
            "farhagen", "fiskeboden", "barplockarstugan", "kvarnen", "bagarstugan", "koket",
            "slakteriet", "bryggstugan", "skrotboden", "smedjan",
            "snickarboden", "stickstugan", "garveriet", "lillstugan",
            "kafferepet", "logen", "lanthandeln", "vedtraven", "hundkojan", "uppfinnarverkstan",
            "rosteriet", "maskinhallen", "mjolkpallen",
        };
        // Gärdsgård och staket (fas 3) är inte byggnader i tabellen utan försvar som läggs ruta för ruta.
        Assert.Equal(table.Order(), Data.Buildings.Where(b => !b.IsWall).Select(b => b.Id).Order());
        Assert.Equal(36, table.Length - 1);
        Assert.Equal(47, Data.Goods.Count);
    }

    [Fact]
    public void SizesAndCostsFollowTheTable()
    {
        // En 1×1 kostar 3 + 1, en 2×2 6 + 3, en 3×3 10 + 6.
        foreach (var b in Data.Buildings.Where(b => b.Buildable && !b.IsWall))
        {
            Assert.Equal(b.Width, b.Height);
            var (boards, stone) = b.Width switch { 1 => (3, 1), 2 => (6, 3), _ => (10, 6) };
            Assert.Equal(new[] { (G("brador"), boards), (G("sten"), stone) }, b.Cost.Select(c => (c.Good, c.Count)).Order());
        }
        Assert.Equal(3, Data.Building("ladugarden").Width);
        Assert.Equal(3, Data.Building("logen").Width);
        Assert.Equal(3, Data.Building("maskinhallen").Width);
        Assert.Equal(1, Data.Building("stickstugan").Width);
    }

    [Fact]
    public void EveryFoodHasAKitchen()
    {
        // Hela matkedjan: varje mat på kafferepet kommer från en byggnad (kaffet från lanthandeln eller mjölkpallen).
        foreach (var food in Data.Foods)
            Assert.Contains(Data.Buildings, b => b.Recipes.Any(r => r.Out.Any(o => o.Good == food.Good)));
    }

    [Fact]
    public void EveryWorkerCanBeTrained()
    {
        foreach (var b in Data.Buildings.Where(b => b.Worker is not null))
        {
            var p = Data.Professions[Data.ProfessionIndex(b.Worker!)];
            Assert.Equal(PersonRole.Worker, p.Role);
            Assert.Equal(G("verktyg"), p.Tool);
        }
    }

    [Fact]
    public void FieldTakesSixTilesNextToTheFarm()
    {
        // Åkern är 2×2 plus 6 odlingsrutor, till höger om byggnaden.
        var s = NewMatch();
        var aker = Place(s, "akern", 10, 10);
        for (int y = 10; y <= 11; y++)
        for (int x = 12; x <= 14; x++)
        {
            var p = new TilePoint(x, y);
            Assert.Equal(Terrain.Field, s.Map.TerrainAt(p));
            Assert.Equal(0, s.Map.OwnerAt(p));
            Assert.True(s.Map.IsWalkable(p, MoveClass.Foot), "man kan gå över åkern");
            Assert.False(s.Map.CanLayPath(p));
        }
        Assert.Equal(new TilePoint(11, 12), aker.Entrance);
        Assert.False(s.CanPlace(0, Data.Building("vedboden"), new TilePoint(13, 10)));

        // Ingen plats för åkern där odlingsrutorna skulle hamna på en annan byggnad.
        Place(s, "vedboden", 22, 10);
        Assert.False(s.CanPlace(0, Data.Building("akern"), new TilePoint(19, 10)));
        Assert.True(s.CanPlace(0, Data.Building("akern"), new TilePoint(17, 10)));
    }

    [Fact]
    public void StoneRunsOutAndLeavesAClearing()
    {
        var s = NewMatch();
        var bod = Working(s, "stenrojarboden", 10, 10);
        var stony = new TilePoint(10, 14);
        s.Map.SetTerrain(stony, Terrain.Stony);
        int perTile = bod.Def.Gather!.PerTile;
        Assert.True(perTile > 0);

        for (int i = 0; i < perTile; i++)
        {
            Run(s, 400);
            bod.TakeOutput(G("sten"));
        }
        Assert.Equal(Terrain.Clearing, s.Map.TerrainAt(stony));
        Assert.Equal(perTile, s.Players[0].Produced[G("sten")]);
        Run(s, 600);
        Assert.Equal(perTile, s.Players[0].Produced[G("sten")]);
    }

    [Fact]
    public void ScrapHeapsRunOut()
    {
        var s = NewMatch();
        var bod = Working(s, "skrotboden", 10, 10);
        s.Map.SetTerrain(new TilePoint(12, 12), Terrain.ScrapHeap);
        int perTile = bod.Def.Gather!.PerTile;
        for (int i = 0; i < perTile + 3; i++)
        {
            Run(s, 400);
            bod.TakeOutput(G("skrot"));
        }
        Assert.Equal(perTile, s.Players[0].Produced[G("skrot")]);
        Assert.Equal(Terrain.Clearing, s.Map.TerrainAt(new TilePoint(12, 12)));
    }

    [Fact]
    public void WoodcutterPlantsOneSpruceForEveryFelled()
    {
        var s = NewMatch();
        var koja = Working(s, "skogshuggarkojan", 10, 10);
        Fill(s, Terrain.Forest, 8, 13, 12, 14);
        foreach (var p in s.Map.AllTiles().Where(p => s.Map.TerrainAt(p) == Terrain.Forest))
            for (int slot = 0; slot < GameMap.TreesPerTile; slot++) s.Map.SetTree(p, slot, TreeStage.Grown);
        Assert.Equal(1, koja.Def.Gather!.PlantEvery);
        int Count(TreeStage stage) => s.Map.AllTiles().Where(p => s.Map.TerrainAt(p) == Terrain.Forest)
            .Sum(p => s.Map.TreeCount(p, stage));
        int grown = Count(TreeStage.Grown);

        // Sex granar på kortare tid än en växtperiod: en planta hinner bli ungträd, men inte gran.
        for (int i = 0; i < 400 && s.Players[0].Produced[G("timmer")] < 6; i++)
        {
            Run(s, 10);
            while (koja.TakeOutput(G("timmer"))) { }
        }
        Assert.Equal(6, s.Players[0].Produced[G("timmer")]);
        Assert.True(s.TickCount < Data.Outdoor.TreeGrowTicks, "testet ska vara klart inom en växtperiod");
        Assert.Equal(grown - 6, Count(TreeStage.Grown));
        Assert.Equal(6, Count(TreeStage.Seedling) + Count(TreeStage.Young));
    }

    [Fact]
    public void WoodcutterPlantsOnAClearingWhenTheForestIsGone()
    {
        var s = NewMatch();
        var koja = Working(s, "skogshuggarkojan", 10, 10);
        var tree = new TilePoint(10, 13);
        s.Map.SetTerrain(tree, Terrain.Forest);
        for (int slot = 0; slot < GameMap.TreesPerTile; slot++) s.Map.SetTree(tree, slot, slot < 1 ? TreeStage.Grown : TreeStage.Stump);
        Run(s, 600);
        Assert.Equal(1, s.Players[0].Produced[G("timmer")]);
        Assert.Equal(Terrain.Clearing, s.Map.TerrainAt(tree));
        // Plantan som sattes när den sista fälldes står nära kojan, och blir en gran att hugga.
        var forest = s.Map.AllTiles().Where(p => s.Map.TerrainAt(p) == Terrain.Forest).ToList();
        var planted = Assert.Single(forest);
        Assert.True(GameState.Distance(planted, koja.Entrance) <= 30);
        Assert.NotEqual(PathState.Trodden, s.Map.PathAt(planted));
        Assert.Equal(1, s.Map.TreeCount(planted, TreeStage.Seedling));
        Assert.Equal(0, s.Map.TreeCount(planted, TreeStage.Grown));

        koja.TakeOutput(G("timmer"));
        Run(s, 2 * Data.Outdoor.TreeGrowTicks + 600);
        Assert.Equal(2, s.Players[0].Produced[G("timmer")]);
    }

    [Fact]
    public void BerryPickerPicksWhatGrowsNearby()
    {
        var s = NewMatch();
        var stuga = Working(s, "barplockarstugan", 10, 10);
        s.Map.SetTerrain(new TilePoint(15, 15), Terrain.PlumTree);
        Run(s, 600);
        Assert.Equal(0, stuga.OutputCount(G("hallon")));
        Assert.Equal(2, stuga.OutputCount(G("kart")));

        s.Map.SetTerrain(new TilePoint(5, 5), Terrain.RaspberryThicket);
        stuga.TakeOutput(G("kart"));
        stuga.TakeOutput(G("kart"));
        Run(s, 1000);
        Assert.True(stuga.OutputCount(G("hallon")) > 0);
        Assert.True(stuga.OutputCount(G("kart")) > 0);
    }

    [Fact]
    public void FishermanNeedsTheLake()
    {
        var s = NewMatch();
        Assert.False(s.CanPlace(0, Data.Building("fiskeboden"), new TilePoint(10, 10)));
        s.Map.SetTerrain(new TilePoint(11, 9), Terrain.Water);
        var bod = Working(s, "fiskeboden", 10, 10);
        Run(s, 251);
        Assert.Equal(1, bod.OutputCount(G("abborre")));
    }

    [Fact]
    public void HenHouseLaysEggsUnlessHensAreOrdered()
    {
        var s = NewMatch();
        var hus = Working(s, "honshuset", 10, 10);
        Assert.Equal(0, hus.SelectedRecipe);
        for (int i = 0; i < 3; i++) hus.PutInput(G("sad"));
        Run(s, 301);
        Assert.Equal(2, hus.OutputCount(G("agg")));
        Assert.Equal(0, hus.OutputCount(G("hona")));
    }

    [Theory]
    [InlineData("akern", "", "sad:1")]
    [InlineData("akern", "", "potatis:1")]
    [InlineData("kvarnen", "sad:1", "mjol:1")]
    [InlineData("bagarstugan", "mjol:1 vatten:1 ved:1", "knackebrod:3")]
    [InlineData("koket", "mjol:1 agg:1 mjolk:1 ved:1", "pannkakor:3")]
    [InlineData("koket", "hallon:2 ved:1", "sylt:2")]
    [InlineData("slakteriet", "gris:1 ved:1", "korv:3 skinn:2")]
    [InlineData("bryggstugan", "sad:1 vatten:1 ved:1", "svagdricka:3")]
    [InlineData("bryggstugan", "hallon:1 vatten:1 ved:1", "saft:3")]
    [InlineData("rosteriet", "sad:1 ved:1", "surrogatkaffe:4")]
    [InlineData("honshuset", "sad:1", "agg:2")]
    [InlineData("honshuset", "sad:2", "hona:2")]
    [InlineData("gashagen", "sad:2", "gas:1")]
    [InlineData("smedjan", "skrot:1 ved:1", "jarn:1")]
    [InlineData("smedjan", "jarn:1 brador:1", "hogaffel:1")]
    [InlineData("smedjan", "jarn:1", "kastrullock:1")]
    [InlineData("smedjan", "jarn:1", "syfingerborgar:10")]
    [InlineData("stickstugan", "ull:1", "stickad_mossa:1")]
    [InlineData("garveriet", "skinn:1 ved:1", "lader:1")]
    [InlineData("snickarboden", "brador:1 jarn:1", "verktyg:1")]
    [InlineData("snickarboden", "brador:1", "rafsa:1")]
    [InlineData("snickarboden", "brador:2", "tralans:1")]
    [InlineData("snickarboden", "brador:1 lader:1", "slangbella:2")]
    [InlineData("uppfinnarverkstan", "brador:3 jarn:2", "vedkatapult:1")]
    [InlineData("maskinhallen", "jarn:4 brador:2", "traktor:1")]
    public void RecipesFollowTheSmallerTree(string building, string input, string output)
    {
        // beslut.md 2026-12-22, Trädet krymps: recepten som ändras och de som tar säd.
        static (int, int)[] Parse(string s) => s.Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Select(x => x.Split(':')).Select(x => (G(x[0]), int.Parse(x[1]))).Order().ToArray();
        static (int, int)[] Have(GoodAmount[] a) => a.Select(x => (x.Good, x.Count)).Order().ToArray();
        Assert.Contains(Data.Building(building).Recipes, r => Have(r.In).SequenceEqual(Parse(input)) && Have(r.Out).SequenceEqual(Parse(output)));
    }

    [Fact]
    public void TheFieldGrowsGrainUnlessPotatoesAreChosen()
    {
        var s = NewMatch();
        var aker = Working(s, "akern", 10, 10);
        Run(s, 3000);
        Assert.True(aker.OutputCount(G("sad")) > 0);
        Assert.Equal(0, aker.OutputCount(G("potatis")));
    }

    [Fact]
    public void TheMachineHallHasRoomForTheIronOfAWholeTractor()
    {
        // Inlagret måste rymma en hel omgång av receptet, också om det tar fler än de vanliga fem.
        var s = NewMatch();
        var hall = Working(s, "maskinhallen", 20, 20, player: 1);
        for (int i = 0; i < hall.Def.Recipes[0].In[0].Count; i++) Assert.True(hall.PutInput(G("jarn")), $"järn {i + 1}");
        for (int i = 0; i < 2; i++) hall.PutInput(G("brador"));
        Run(s, hall.Def.Recipes[0].Ticks + 1);
        Assert.Equal(1, hall.OutputCount(G("traktor")));
    }

    /// <summary>Mejeribilen kommer klockan åtta varje morgon utom på söndagen, och köper all mjölk som står på pallen.</summary>
    [Fact]
    public void MilkStandTradesAllItsMilkForCoffeeEveryMorningButSunday()
    {
        var s = NewMatch();
        s.Map.SetTerrain(new TilePoint(20, 31), Terrain.Road);
        Assert.False(s.CanPlace(0, Data.Building("mjolkpallen"), new TilePoint(20, 30)), "bara Storgården");
        var pall = Working(s, "mjolkpallen", 20, 30, player: 1);
        for (int i = 0; i < 4; i++) pall.PutInput(G("mjolk"));

        const int day = GameClock.WeekTicks / 7, soon = 20;
        int morning = GameClock.At(0, GameClock.DairyHour);
        Run(s, morning - s.Clock - 5);
        Assert.Equal(0, pall.OutputCount(G("kaffe")));
        Run(s, soon);
        Assert.Equal(4, pall.OutputCount(G("kaffe")));
        Assert.Equal(4, s.Players[1].Produced[G("kaffe")]);
        Assert.Equal(0, pall.InputCount(G("mjolk")));

        // Mjölken som kommer efter bilen får vänta till nästa morgon.
        while (pall.TakeOutput(G("kaffe"))) { }
        while (pall.InputSpace(G("mjolk")) > 0) pall.PutInput(G("mjolk"));
        Assert.Equal(10, pall.InputCount(G("mjolk")));
        Run(s, day - 2 * soon);
        Assert.Equal(0, pall.OutputCount(G("kaffe")));
        Run(s, 2 * soon);
        Assert.Equal(10, pall.OutputCount(G("kaffe")));

        // Söndag: ingen mejeribil.
        while (pall.TakeOutput(G("kaffe"))) { }
        while (!GameClock.IsSunday(s.Clock)) Run(s, 1);
        for (int i = 0; i < 2; i++) pall.PutInput(G("mjolk"));
        Run(s, day);
        Assert.Equal(0, pall.OutputCount(G("kaffe")));
        Run(s, morning + soon);
        Assert.Equal(2, pall.OutputCount(G("kaffe")));
    }

    /// <summary>
    /// Pallen är Storgårdens eget hus och ska löna sig: samma mjölk ger dubbelt så mycket kaffe som i lanthandeln,
    /// ingen arbetare behövs, och en pall ger sextio koppar i veckan. Gården dricker runt hundra på en match.
    /// </summary>
    [Fact]
    public void MilkStandBeatsTheShop()
    {
        var stand = Data.Building("mjolkpallen");
        var here = Assert.Single(stand.Recipes);
        var shop = Data.Building("lanthandeln").Recipes.Single(r => r.Out[0].Good == G("kaffe") && r.In[0].Good == G("mjolk"));
        Assert.True(here.Out[0].Count * shop.In[0].Count >= 2 * shop.Out[0].Count * here.In[0].Count);
        Assert.Null(stand.Worker);

        var s = NewMatch();
        s.Map.SetTerrain(new TilePoint(20, 31), Terrain.Road);
        var pall = Working(s, "mjolkpallen", 20, 30, player: 1);
        int cups = 0;
        for (int t = 0; t < GameClock.WeekTicks; t++)
        {
            while (pall.InputSpace(G("mjolk")) > 0) pall.PutInput(G("mjolk"));
            Run(s, 1);
            while (pall.TakeOutput(G("kaffe"))) cups++;
        }
        Assert.Equal(60, cups);
    }
}
