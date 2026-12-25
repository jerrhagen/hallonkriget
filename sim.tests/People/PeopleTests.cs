using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Sim.Tests.People;

public class PeopleTests
{
    [Fact]
    public void MatchStartsWithFiveCarriersAndTwoLaborers()
    {
        var farm = new Farm(start: new TilePoint(5, 5));
        Assert.Equal(5, farm.State.People.Count(p => p.Role == PersonRole.Carrier && p.Owner == 0));
        Assert.Equal(2, farm.State.People.Count(p => p.Role == PersonRole.Laborer && p.Owner == 0));
        Assert.All(farm.State.People, p => Assert.Equal(farm.Home.Entrance, p.Tile));
        Assert.DoesNotContain(farm.State.People, p => p.Owner == 1); // spelare 2 har ingen start
    }

    [Theory]
    [InlineData(true, 100)]   // 12 rutor stig: 1,2 rutor per sekund
    [InlineData(false, 200)]  // samma sträcka på gräs tar dubbelt så lång tid
    public void WalksAtTheSpeedOfTheGround(bool path, int expectedTicks)
    {
        var farm = new Farm();
        if (path) farm.LayPath(new TilePoint(2, 10), new TilePoint(14, 10));
        var p = farm.State.SpawnPerson(0, PersonRole.Worker, new TilePoint(2, 10), "ingen");
        var target = new TilePoint(14, 10);
        WalkTo(farm.State, p, target);
        int ticks = farm.RunUntil(() => p.Tile == target && !p.IsMoving, 1000, "gå");
        Assert.InRange(ticks, expectedTicks - 2, expectedTicks + 2);
    }

    [Fact]
    public void MeetingOnANarrowPathMakesAQueueButNoJam()
    {
        var farm = new Farm();
        farm.LayPath(new TilePoint(2, 10), new TilePoint(20, 10));
        // En vägg av vatten runt stigen, så att ingen kan gå runt.
        for (int x = 1; x <= 21; x++)
        {
            farm.State.Map.SetTerrain(new TilePoint(x, 9), Terrain.Water);
            farm.State.Map.SetTerrain(new TilePoint(x, 11), Terrain.Water);
        }

        // Fyra från vänster och fyra från höger, på samma smala stig.
        var people = new List<(Person P, TilePoint Goal)>();
        for (int i = 0; i < 4; i++)
        {
            people.Add((farm.State.SpawnPerson(0, PersonRole.Worker, new TilePoint(2, 10), "ingen"), new TilePoint(20, 10)));
            people.Add((farm.State.SpawnPerson(0, PersonRole.Worker, new TilePoint(20, 10), "ingen"), new TilePoint(2, 10)));
        }
        foreach (var (p, goal) in people) WalkTo(farm.State, p, goal);

        // Mötet ger kö, men ingen fastnar för alltid.
        int waited = 0;
        farm.RunUntil(() =>
        {
            waited += people.Count(q => q.P.WaitTicks > 0);
            return people.All(q => q.P.Tile == q.Goal && !q.P.IsMoving);
        }, 3000, "alla fram");
        Assert.True(waited > 0, "ingen behövde vänta");
    }

    [Fact]
    public void LaborerTreadsAPlannedPath()
    {
        var farm = new Farm(start: new TilePoint(5, 5));
        farm.PlanPath(new TilePoint(6, 9), new TilePoint(12, 9));
        Assert.Equal(PathState.Planned, farm.State.Map.PathAt(new TilePoint(12, 9)));
        farm.RunUntil(() => Enumerable.Range(6, 7).All(x => farm.State.Map.PathAt(new TilePoint(x, 9)) == PathState.Trodden),
            2000, "stigen upptrampad");
    }

    /// <summary>
    /// Speltestet: den första stigen låg orörd i åtta minuter medan det byggdes. Den ena hantlangaren tar stigen
    /// och den andra bygger, så att båda blir klara.
    /// </summary>
    [Fact]
    public void APathIsTroddenWhileTheHousesAreBuilt()
    {
        var farm = new Farm(start: new TilePoint(5, 5));
        while (farm.Home.InputSpace(farm.G("brador")) > 5) farm.Home.PutInput(farm.G("brador"));
        var sites = new[] { farm.Place("sagboden", 14, 5), farm.Place("vedboden", 18, 6), farm.Place("kvarnen", 21, 5) };
        farm.Run(300);
        farm.PlanPath(new TilePoint(6, 9), new TilePoint(15, 9));
        int building = 0;
        farm.RunUntil(() =>
        {
            if (farm.State.People.Any(p => p.Job == PersonJob.Treading) && farm.State.People.Any(p => p.Job == PersonJob.Building)) building++;
            Assert.True(farm.State.People.Count(p => p.Job is PersonJob.ToPathTile or PersonJob.Treading) <= 1 || sites.All(b => b.WorkDone >= b.WorkAllowed), "båda på stigen medan det går att bygga");
            return Enumerable.Range(6, 10).All(x => farm.State.Map.PathAt(new TilePoint(x, 9)) == PathState.Trodden);
        }, 1800, "tio rutor stig inom tre minuter");
        Assert.True(building > 0, "ingen byggde under tiden");
        Assert.Contains(sites, b => b.Stage == BuildingStage.Construction);
    }

    [Fact]
    public void PathsCannotBePlannedOnBuildingsOrWater()
    {
        var farm = new Farm(start: new TilePoint(5, 5));
        farm.State.Map.SetTerrain(new TilePoint(20, 20), Terrain.Water);
        farm.PlanPath(new TilePoint(6, 6), new TilePoint(6, 6));
        farm.PlanPath(new TilePoint(20, 20), new TilePoint(20, 20));
        Assert.Equal(PathState.None, farm.State.Map.PathAt(new TilePoint(6, 6)));
        Assert.Equal(PathState.None, farm.State.Map.PathAt(new TilePoint(20, 20)));
    }

    [Fact]
    public void LaborersBuildWhatTheMaterialAllows()
    {
        var farm = new Farm();
        var site = farm.Place("vedboden", 10, 10);
        var a = farm.State.SpawnPerson(0, PersonRole.Laborer, new TilePoint(10, 14));
        var b = farm.State.SpawnPerson(0, PersonRole.Laborer, new TilePoint(10, 14));
        var c = farm.State.SpawnPerson(0, PersonRole.Laborer, new TilePoint(10, 14));
        farm.Run(50);
        Assert.Equal(0, site.WorkDone); // inget material, inget arbete

        foreach (var cost in site.Def.Cost)
            for (int i = 0; i < cost.Count; i++) site.DeliverMaterial(cost.Good);
        farm.Run(30);
        Assert.Equal(2, new[] { a, b, c }.Count(p => p.Job is PersonJob.ToSite or PersonJob.Building));

        // Två hantlangare bygger dubbelt så fort: 600 tick arbete på ungefär 300.
        farm.RunUntil(() => site.Stage == BuildingStage.Done, 400, "bygget klart");
        farm.Run(2);
        Assert.All(new[] { a, b, c }, p => Assert.Equal(PersonJob.Idle, p.Job));
    }

    /// <summary>
    /// Sjätte speltestet: första skogshuggarkojan stod med alla brädor framme i över tre minuter medan husen närmare stugan
    /// byggdes, och hela gården väntade på timmer. Det som har väntat går före, men ingen springer över gården för några sekunder.
    /// </summary>
    [Theory]
    [InlineData(0, false)]
    [InlineData(60, false)]
    [InlineData(240, true)]
    public void ASiteThatHasWaitedGoesBeforeTheNearest(int seconds, bool farFirst)
    {
        var farm = new Farm();
        var far = farm.Place("skogshuggarkojan", 18, 10);
        foreach (var cost in far.Def.Cost)
            for (int i = 0; i < cost.Count; i++) far.DeliverMaterial(cost.Good);
        far.TimberSince = 0;
        farm.Run(seconds * GameState.TicksPerSecond);
        var near = farm.Place("vedboden", 10, 10);
        foreach (var cost in near.Def.Cost)
            for (int i = 0; i < cost.Count; i++) near.DeliverMaterial(cost.Good);
        near.TimberSince = farm.State.TickCount;
        var p = farm.State.SpawnPerson(0, PersonRole.Laborer, new TilePoint(10, 14));
        farm.Run(2);
        Assert.Equal((farFirst ? far : near).Id, p.Target);
    }

    /// <summary>Tiden räknas från den sista brädan, inte från den första.</summary>
    [Fact]
    public void ASiteWaitsFromTheLastBoard()
    {
        var farm = new Farm(start: new TilePoint(5, 5));
        var site = farm.Place("sagboden", 14, 5);
        farm.RunUntil(() => site.WorkAllowed > 0, 2000, "första brädan");
        Assert.Equal(-1, site.TimberSince);
        farm.RunUntil(() => site.WorkAllowed >= site.Def.BuildTicks, 4000, "sista brädan");
        Assert.InRange(site.TimberSince, farm.State.TickCount - 1, farm.State.TickCount);
    }

    [Fact]
    public void WorkerGoesToItsBuilding()
    {
        var farm = new Farm();
        var vedboden = farm.Place("vedboden", 10, 10);
        var wrong = farm.State.SpawnPerson(0, PersonRole.Worker, new TilePoint(2, 2), "bagare");
        var right = farm.State.SpawnPerson(0, PersonRole.Worker, new TilePoint(2, 2), "vedhuggare");
        farm.Run(20);
        Assert.Equal(PersonJob.Idle, right.Job); // byggplatsen behöver ingen arbetare än

        foreach (var cost in vedboden.Def.Cost)
            for (int i = 0; i < cost.Count; i++) vedboden.DeliverMaterial(cost.Good);
        while (vedboden.Stage == BuildingStage.Construction) vedboden.AddWork();

        farm.RunUntil(() => vedboden.HasWorker, 500, "vedhuggaren på plats");
        Assert.True(right.Inside);
        Assert.Equal(PersonJob.Idle, wrong.Job);
    }

    [Fact]
    public void BuildingInTheWayMakesPeopleWalkAround()
    {
        var farm = new Farm();
        var p = farm.State.SpawnPerson(0, PersonRole.Worker, new TilePoint(2, 10), "ingen");
        WalkTo(farm.State, p, new TilePoint(20, 10));
        farm.Run(10);
        farm.Place("sagboden", 10, 9);
        farm.RunUntil(() => p.Tile == new TilePoint(20, 10) && !p.IsMoving, 1000, "fram runt sågboden");
    }

    /// <summary>Skickar iväg en person direkt, som ett jobb skulle göra.</summary>
    private static void WalkTo(GameState state, Person p, TilePoint goal)
    {
        var path = new List<TilePoint>();
        Assert.True(new Pathfinder(state.Map).FindPath(p.Tile, goal, MoveClass.Foot, path));
        p.Path.Clear();
        p.Path.AddRange(path);
        p.PathIndex = 0;
        p.StepProgress = p.StepTotal = 0;
    }
}
