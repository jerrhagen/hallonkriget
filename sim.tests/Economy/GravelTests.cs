using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Campaign;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.People;
using Hallonkriget.Sim.Tests.Campaign;

namespace Hallonkriget.Sim.Tests.Economy;

/// <summary>Grusvägen: en trampad stig som kostar sten, går fortare och rymmer fler (sim/Economy/GameState.Gravel.cs).</summary>
public class GravelTests
{
    private static readonly GravelRules Rules = TestData.Game.Gravel!;

    /// <summary>En gård med en trampad stig från (x0, 12) till (x1, 12), och de här många stenarna i stugan.</summary>
    private static Farm WithPath(int x0 = 8, int x1 = 13, int stone = 20)
    {
        var farm = new Farm(start: new TilePoint(5, 5));
        farm.LayPath(new TilePoint(x0, 12), new TilePoint(x1, 12));
        while (farm.Home.OutputCount(farm.G("sten")) > stone) farm.Home.TakeOutput(farm.G("sten"));
        while (farm.Home.OutputCount(farm.G("sten")) < stone) farm.Home.AddByHand(farm.G("sten"));
        return farm;
    }

    private static void Order(Farm farm, int x0, int x1, int y = 12) =>
        farm.State.Tick(Enumerable.Range(x0, x1 - x0 + 1).Select(x => new Command(farm.State.TickCount, 0, CommandType.PlanGravel, x, y)).ToArray());

    private static int Count(Farm farm, PathState state) => farm.State.Map.AllTiles().Count(p => farm.State.Map.PathAt(p) == state);

    [Fact]
    public void AOrderedPathBecomesGravelAndCostsOneStoneATile()
    {
        var farm = WithPath();
        Order(farm, 8, 13);
        Assert.Equal(6, farm.State.GravelSites.Count);
        Assert.Equal(6, Count(farm, PathState.Trodden)); // stigen går att gå på medan den väntar
        farm.RunUntil(() => Count(farm, PathState.Gravel) == 6, 3000, "sex rutor grus");
        farm.RunUntil(() => farm.State.Deliveries.Count == 0, 600, "bärarna klara");
        Assert.Equal(20 - 6 * Rules.Stone.Count, farm.Home.OutputCount(farm.G("sten")));
        Assert.Empty(farm.State.GravelSites);
    }

    [Fact]
    public void CarriersBringTheStoneAndALaborerLaysIt()
    {
        var farm = WithPath();
        Order(farm, 8, 13);
        bool carried = false, laid = false;
        int most = 0;
        farm.RunUntil(() =>
        {
            carried |= farm.State.People.Any(p => p.Role == PersonRole.Carrier && p.Carrying == farm.G("sten"));
            laid |= farm.State.People.Any(p => p.Role == PersonRole.Laborer && p.Job == PersonJob.LayingGravel);
            most = Math.Max(most, farm.State.Deliveries.Count(d => d.Tile is not null));
            return Count(farm, PathState.Gravel) == 6;
        }, 3000, "sex rutor grus");
        Assert.True(carried && laid);
        // Vägen får inte ta alla bärare från gården.
        Assert.InRange(most, 1, Rules.Carriers);
    }

    [Fact]
    public void ADrangSpreadsHisTwoStonesOnTwoTiles()
    {
        var farm = Farm.OnMap("brodgarden", Faction.Storgarden);
        var at = farm.Home.Entrance;
        farm.LayPath(new TilePoint(at.X, at.Y + 1), new TilePoint(at.X + 3, at.Y + 1));
        int before = farm.Home.OutputCount(farm.G("sten")), trips = 0, seen = -1;
        Order(farm, at.X, at.X + 3, at.Y + 1);
        farm.RunUntil(() =>
        {
            foreach (var d in farm.State.Deliveries.Where(d => d.Tile is not null && d.Id > seen)) (trips, seen) = (trips + 1, d.Id);
            return Count(farm, PathState.Gravel) == 4 && farm.State.Deliveries.Count == 0;
        }, 3000, "fyra rutor grus");
        Assert.Equal(2, trips);
        Assert.Equal(before - 4, farm.Home.OutputCount(farm.G("sten")));
    }

    [Fact]
    public void OnlyAPathCanBeGravelled()
    {
        var farm = WithPath();
        farm.Command(CommandType.PlanGravel, 20, 20);   // gräs
        farm.Command(CommandType.PlanGravel, -1, 400);  // utanför kartan
        farm.State.Map.SetTerrain(new TilePoint(22, 20), Terrain.Road);
        farm.Command(CommandType.PlanGravel, 22, 20);   // landsvägen
        farm.State.Map.SetOwner(new TilePoint(9, 12), 1);
        farm.Command(CommandType.PlanGravel, 9, 12);    // grannens stig
        Assert.Empty(farm.State.GravelSites);
        farm.Command(CommandType.PlanGravel, 8, 12);
        farm.Command(CommandType.PlanGravel, 8, 12);    // två gånger är en
        Assert.Single(farm.State.GravelSites);
    }

    /// <summary>Den som drar grus över en stig som inte är trampad än får vänta på att den blir det.</summary>
    [Fact]
    public void APlannedPathIsTroddenFirst()
    {
        var farm = WithPath();
        farm.PlanPath(new TilePoint(8, 15), new TilePoint(10, 15));
        Order(farm, 8, 10, 15);
        Assert.Equal(3, farm.State.GravelSites.Count);
        farm.RunUntil(() => Count(farm, PathState.Gravel) == 3, 4000, "tre rutor grus");
    }

    [Fact]
    public void AWalkOnGravelTakesAQuarterLessTime()
    {
        int Ticks(PathState state)
        {
            var farm = new Farm();
            for (int x = 2; x <= 22; x++) farm.State.Map.SetPath(new TilePoint(x, 10), state);
            var p = farm.State.SpawnPerson(0, PersonRole.Worker, new TilePoint(2, 10), "ingen");
            Send(farm.State, p, new TilePoint(22, 10));
            return farm.RunUntil(() => p.Tile == new TilePoint(22, 10) && !p.IsMoving, 1000, "framme");
        }
        int path = Ticks(PathState.Trodden), gravel = Ticks(PathState.Gravel);
        Assert.InRange(gravel * 100 / path, 73, 78);
        Assert.Equal(TerrainRules.GravelStepCost, TerrainRules.StepCost(Terrain.Road, MoveClass.Foot));
    }

    /// <summary>Designdokumentet: två kan mötas på en stig, den tredje väntar. På grus går den tredje också förbi.</summary>
    [Fact]
    public void ThreeCanMeetOnGravel()
    {
        int Waited(PathState state, int people)
        {
            var farm = new Farm();
            for (int x = 2; x <= 22; x++) farm.State.Map.SetPath(new TilePoint(x, 10), state);
            var all = Enumerable.Range(0, people).Select(i => farm.State.SpawnPerson(0, PersonRole.Worker, new TilePoint(2, 10), "ingen")).ToList();
            foreach (var p in all) Send(farm.State, p, new TilePoint(22, 10));
            int waited = 0;
            farm.RunUntil(() =>
            {
                waited += all.Count(p => p.WaitTicks > 0);
                return all.All(p => p.Tile == new TilePoint(22, 10));
            }, 2000, "framme");
            return waited;
        }
        Assert.Equal(3, Rules.PeoplePerTile);
        Assert.True(Waited(PathState.Trodden, 3) > 0);
        Assert.Equal(0, Waited(PathState.Gravel, 3));
        Assert.True(Waited(PathState.Gravel, 4) > 0);
    }

    [Fact]
    public void TearingUpTakesTheOrderFirstAndThenTheRoad()
    {
        var farm = WithPath();
        var tile = new TilePoint(8, 12);
        farm.Command(CommandType.PlanGravel, tile.X, tile.Y);
        farm.Command(CommandType.RemovePath, tile.X, tile.Y);
        Assert.Empty(farm.State.GravelSites);
        Assert.Equal(PathState.Trodden, farm.State.Map.PathAt(tile));

        farm.State.Map.SetPath(tile, PathState.Gravel);
        farm.Command(CommandType.RemovePath, tile.X, tile.Y);
        Assert.Equal(PathState.None, farm.State.Map.PathAt(tile));
    }

    [Fact]
    public void StoneUnderWayGoesBackWhenTheOrderIsTakenBack()
    {
        var farm = WithPath(20, 25, stone: 9);
        Order(farm, 20, 25);
        farm.RunUntil(() => farm.State.People.Any(p => p.Carrying == farm.G("sten")), 1000, "sten på väg");
        foreach (var site in farm.State.GravelSites.ToList()) farm.Command(CommandType.RemovePath, site.Tile.X, site.Tile.Y);
        farm.RunUntil(() => farm.State.Deliveries.Count == 0, 1500, "bärarna är lediga");
        Assert.Equal(9, farm.Home.OutputCount(farm.G("sten")));
        Assert.Equal(6, Count(farm, PathState.Trodden));
        Assert.All(Enumerable.Range(0, farm.Data.Goods.Count), g => Assert.Equal((0, 0), (farm.Home.Incoming[g], farm.Home.Outgoing[g])));
    }

    [Fact]
    public void NoHouseIsBuiltOnGravel()
    {
        var farm = WithPath();
        var def = farm.Data.Building("vedboden");
        var tile = new TilePoint(8, 12);
        Assert.True(farm.State.CanPlace(0, def, tile));
        farm.State.Map.SetPath(tile, PathState.Gravel);
        Assert.False(farm.State.CanPlace(0, def, tile));
    }

    /// <summary>Ett hus på en stig som väntar på grus eller på att trampas: beställningen är borta, och ingen går dit mer.</summary>
    [Fact]
    public void AHouseOnTheOrderedTileTakesTheOrderAway()
    {
        var farm = WithPath();
        farm.Command(CommandType.PlanPath, 8, 15);
        Order(farm, 8, 8);
        Order(farm, 8, 8, 15);
        farm.Place("vedboden", 8, 12);
        farm.Place("vedboden", 8, 15);
        Assert.Empty(farm.State.GravelSites);
        farm.RunUntil(() => farm.State.Buildings.Count(b => b.Stage == BuildingStage.Done) == 3, 4000, "båda husen byggda");
        farm.Run(100);
        Assert.DoesNotContain(farm.State.People, p => p.Job is PersonJob.ToPathTile or PersonJob.Treading or PersonJob.ToGravel or PersonJob.LayingGravel);
    }

    /// <summary>Husen som väntar får sin sten först: vägen är en förbättring och inget man svälter för.</summary>
    [Fact]
    public void HousesGetTheirStoneFirst()
    {
        var farm = WithPath(stone: 3);
        var house = farm.Place("sagboden", 14, 5);
        Order(farm, 8, 13);
        farm.RunUntil(() => house.Stage == BuildingStage.Done, 4000, "sågboden byggd");
        Assert.Equal(0, Count(farm, PathState.Gravel));
    }

    [Fact]
    public void OrdersAndCrowdingArePartOfTheHash()
    {
        var (a, b) = (WithPath(), WithPath());
        a.Run(1);
        b.Run(1);
        Assert.Equal(a.State.Hash(), b.State.Hash());
        Order(a, 8, 8);
        b.Run(1);
        Assert.NotEqual(a.State.Hash(), b.State.Hash());
    }

    /// <summary>Där folk får vänta på varandra växer ett mått, som rådgivaren och datorn läser. Det glöms efter hand.</summary>
    [Fact]
    public void CrowdingIsCountedWhereSomeoneWaitsAndFades()
    {
        var farm = new Farm();
        for (int x = 2; x <= 22; x++) farm.State.Map.SetPath(new TilePoint(x, 10), PathState.Trodden);
        for (int i = 0; i < 6; i++) Send(farm.State, farm.State.SpawnPerson(0, PersonRole.Worker, new TilePoint(2, 10), "ingen"), new TilePoint(22, 10));
        farm.Run(100);
        int most = farm.State.Map.AllTiles().Max(farm.State.CrowdingAt);
        Assert.True(most > 0);
        farm.Run(10 * 600);
        Assert.True(farm.State.Map.AllTiles().Max(farm.State.CrowdingAt) * 20 < most * 10);
    }

    /// <summary>Rådet om grus kommer när stigen är full och det finns sten, och är följt när något är beställt.</summary>
    [Fact]
    public void TheAdviceComesWhenThePathIsCrowded()
    {
        var farm = WithPath();
        MissionCondition crowded = new(ConditionKind.Crowded, -1, 100), gravel = new(ConditionKind.Gravel, -1, 1);
        Assert.False(farm.State.Meets(0, crowded));
        for (int i = 0; i < 500 && !farm.State.Meets(0, crowded); i++)
        {
            if (i % 5 == 0) Send(farm.State, farm.State.SpawnPerson(0, PersonRole.Worker, new TilePoint(8, 12), "ingen"), new TilePoint(13, 12));
            farm.Run(1);
        }
        foreach (var x in Enumerable.Range(8, 6)) farm.State.Map.SetOwner(new TilePoint(x, 12), 0);
        Assert.True(farm.State.Meets(0, crowded));
        Assert.False(farm.State.Meets(1, crowded));
        Assert.False(farm.State.Meets(0, gravel));
        Order(farm, 9, 9);
        Assert.True(farm.State.Meets(0, gravel));
        foreach (var faction in new[] { Faction.Torpet, Faction.Storgarden })
        foreach (var start in new[] { MatchStart.Normal, MatchStart.Quick })
            Assert.Single(Sim.Advice.Lesson.ParseMatch(TestData.Read("radgivare.json"), faction, farm.Data, start), l => l.Until.Contains(gravel) && l.After.Contains(crowded));
    }

    /// <summary>Ett uppdrag låser grusvägen om det inte säger något annat.</summary>
    [Fact]
    public void AMissionUnlocksIt()
    {
        foreach (bool open in new[] { false, true })
        {
            var s = TestMission.Start(""" "start": { "stock": { "sten": 5 }, "people": { "barare": 3, "hantlangare": 1 }, "paths": [[[8, 12], [12, 12]]] }, "goals": [ { "make": "agg" } ]""" + (open ? """, "gravel": true""" : ""));
            s.Give(CommandType.PlanGravel, 9, 12);
            Assert.Equal(open ? 1 : 0, s.GravelSites.Count);
        }
    }

    /// <summary>En stig som ingen kommer till, över ett vatten, hindrar inte de andra från att bli grusade.</summary>
    [Fact]
    public void AnIslandDoesNotStopTheRest()
    {
        var farm = WithPath();
        for (int y = 0; y < farm.State.MapHeight; y++) farm.State.Map.SetTerrain(new TilePoint(30, y), Terrain.Water);
        farm.LayPath(new TilePoint(33, 12), new TilePoint(35, 12));
        Order(farm, 33, 35);
        Order(farm, 8, 13);
        farm.RunUntil(() => Count(farm, PathState.Gravel) == 6, 3000, "sex rutor grus på den här sidan");
        farm.Run(200);
        Assert.Equal(3, farm.State.GravelSites.Count);
        Assert.Empty(farm.State.Deliveries);
    }

    /// <summary>Datorn grusar från stugan och utåt när den har sten över, och behåller några stenar till husen.</summary>
    [Fact(Skip = "Väntar på balansen efter att snåret (F3) och den nya närstriden (F9) slogs ihop: se F7 i docs/implementationsplan.md")]
    public void TheComputerGravelsItsMainStreet()
    {
        var s = GameState.NewMatch(MatchSetup.OnMap(3, TestData.Map("grannarna"), TestData.Game, (Faction.Torpet, true), (Faction.Storgarden, true)) with { Start = MatchStart.Quick });
        s.Run(20 * 600);
        foreach (var player in s.Players)
        {
            var tiles = s.Map.AllTiles().Where(p => s.Map.PathAt(p) == PathState.Gravel && s.Map.OwnerAt(p) == player.Id).ToHashSet();
            Assert.True(tiles.Count >= 10, $"bara {tiles.Count} rutor");
            // En sammanhängande gata, inte lappar.
            var home = s.Buildings.First(b => b.Owner == player.Id).Entrance;
            var street = new HashSet<TilePoint> { home };
            var next = new Queue<TilePoint>(street);
            while (next.TryDequeue(out var at))
                foreach (var p in tiles.Where(p => Math.Max(Math.Abs(p.X - at.X), Math.Abs(p.Y - at.Y)) == 1))
                    if (street.Add(p)) next.Enqueue(p);
            Assert.True(tiles.Count(street.Contains) >= tiles.Count * 9 / 10, $"{tiles.Count(street.Contains)} av {tiles.Count} hänger ihop med stugan");
        }
    }

    private static void Send(GameState state, Person p, TilePoint goal)
    {
        var path = new List<TilePoint>();
        Assert.True(new Pathfinder(state.Map).FindPath(p.Tile, goal, MoveClass.Foot, path));
        p.Path.Clear();
        p.Path.AddRange(path);
        p.PathIndex = 0;
        p.StepProgress = p.StepTotal = 0;
    }
}
