using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.Military;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Sim.Tests.Military;

/// <summary>En grupp som står på sin plats stannar där (F7): den jagar inte längre bort än en bit, och i hallonsnåret går inte alla och äter på en gång.</summary>
public class HoldingTests
{
    private static int Chebyshev(TilePoint a, TilePoint b) => Math.Max(Math.Abs(a.X - b.X), Math.Abs(a.Y - b.Y));

    /// <summary>Fyra räfsor på en öppen äng och en ensam fiende som drar sig undan österut. Svarar hur långt någon följde efter, från platsen.</summary>
    private static (int Farthest, Farm Farm, Group Guard) Chase(bool ordered)
    {
        var farm = new Farm(width: 80, height: 30);
        var at = new TilePoint(12, 15);
        var guard = farm.State.SpawnGroupForTest(0, farm.Data.Unit("rafsbrigaden"), 4, at);
        var foe = farm.State.SpawnGroupForTest(1, farm.Data.Unit("hogaffelgardet"), 1, new TilePoint(17, 15));
        if (ordered) farm.Command(CommandType.AttackGroup, guard.Id, foe.Id);
        int farthest = 0;
        for (int i = 0; i < 400; i++)
        {
            farm.State.Tick(foe.IsEmpty || i % 20 != 0 ? Array.Empty<Command>() : new[] { new Command(farm.State.TickCount, 1, CommandType.MoveGroup, foe.Id, 75, 15) });
            foreach (var p in farm.State.People)
            {
                if (p.Unit >= 0) p.Mood = farm.State.MaxMood(p);
                if (p.Owner == 0 && p.Role == PersonRole.Soldier) farthest = Math.Max(farthest, Chebyshev(p.Tile, at));
            }
        }
        return (farthest, farm, guard);
    }

    [Fact]
    public void AGroupOnItsPlaceLetsTheEnemyGo()
    {
        var (farthest, farm, guard) = Chase(ordered: false);
        Assert.InRange(farthest, 2, 10);
        // Och sedan står alla på sina platser igen.
        farm.Run(200);
        Assert.Equal(GroupOrder.Idle, guard.Order);
        Assert.All(guard.Members, m => Assert.True(Chebyshev(farm.State.People.Single(p => p.Id == m).Tile, guard.Anchor) <= 3));
    }

    /// <summary>
    /// Sjätte speltestet: den som hade order att anfalla följde den som flydde hela vägen hem. Nu följer hon längre än den som bara
    /// står på sin plats, men släpper honom sedan och ställer sig där han stod när ordern gavs.
    /// </summary>
    [Fact]
    public void AnAttackLetsGoOfTheOneWhoFlees()
    {
        var (farthest, farm, group) = Chase(ordered: true);
        Assert.InRange(farthest, 11, 5 + TestData.Game.Combat.ChaseRadius + 4);
        farm.Run(300);
        Assert.Equal(GroupOrder.Idle, group.Order);
        Assert.Equal(new TilePoint(17, 15), group.Anchor);
        Assert.All(group.Members, m => Assert.True(Chebyshev(farm.State.People.Single(p => p.Id == m).Tile, group.Anchor) <= 3));
    }

    /// <summary>Den som kommer emot flyr inte, hur långt han än har gått sedan ordern gavs, och den som står kvar anfalls som förut.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void AnAttackMeetsTheOneWhoComes(bool comes)
    {
        var farm = new Farm(width: 80, height: 30);
        var group = farm.State.SpawnGroupForTest(0, farm.Data.Unit("rafsbrigaden"), 6, new TilePoint(12, 15));
        var foe = farm.State.SpawnGroupForTest(1, farm.Data.Unit("rafsbrigaden"), 1, new TilePoint(70, 15));
        farm.Command(CommandType.AttackGroup, group.Id, foe.Id);
        if (comes) farm.State.Tick(new[] { new Command(farm.State.TickCount, 1, CommandType.MoveGroup, foe.Id, 20, 15) });
        farm.RunUntil(() =>
        {
            Assert.True(foe.IsEmpty || group.Order == GroupOrder.AttackGroup);
            return foe.IsEmpty;
        }, 3000, "fienden slagen");
    }

    /// <summary>Ledaren gick hem för att äta, och de andra stod kvar i snåret. Anfallet gäller dem som står kvar.</summary>
    [Fact]
    public void AnAttackDoesNotFollowTheLeaderToTheTable()
    {
        var farm = new Farm(width: 80, height: 30);
        var group = farm.State.SpawnGroupForTest(0, farm.Data.Unit("rafsbrigaden"), 4, new TilePoint(12, 15));
        var foes = farm.State.SpawnGroupForTest(1, farm.Data.Unit("rafsbrigaden"), 4, new TilePoint(40, 15));
        var leader = farm.State.People.Single(p => p.Id == foes.Members[0]);
        farm.Command(CommandType.AttackGroup, group.Id, foes.Id);
        leader.Tile = new TilePoint(75, 15);
        leader.Job = PersonJob.Eating;
        leader.Timer = 100_000;
        farm.Run(20);
        Assert.Equal(GroupOrder.AttackGroup, group.Order);
        Assert.True(Chebyshev(group.Anchor, new TilePoint(40, 15)) <= 3, $"går mot {group.Anchor}");
    }

    /// <summary>Sex hungriga i hallonsnåret med ett kafferep alldeles intill: tre går åt gången, och till sist har alla ätit.</summary>
    [Fact]
    public void AtTheThicketHalfOfThemStayWhileTheOthersEat()
    {
        var s = GameState.NewMatch(MatchSetup.OnMap(3, TestData.Map("grannarna"), TestData.Game, (Faction.Torpet, false), (Faction.Storgarden, false)));
        var middle = new TilePoint(44, 19);
        var table = s.PlaceForTest(0, TestData.Game.Building("kafferepet"), new TilePoint(34, 24));
        table.CompleteAtOnce(Array.Empty<GoodAmount>());
        var u = TestData.Game.Unit("rafsbrigaden");
        // Två grupper, för det är platsen som inte får stå tom, inte gruppen.
        var men = new List<Person>();
        foreach (int dx in new[] { 0, 3 })
        {
            var g = s.SpawnGroupForTest(0, u, 3, new TilePoint(middle.X + dx, middle.Y));
            men.AddRange(g.Members.Select(m => s.People.Single(p => p.Id == m)));
        }
        foreach (var p in men) p.Mood = s.MaxMood(p) / 2;
        int most = 0;
        var ate = new HashSet<int>();
        for (int i = 0; i < 4000 && ate.Count < men.Count; i++)
        {
            table.PutInput(TestData.Game.GoodIndex("knackebrod"));
            s.Tick(Array.Empty<Command>());
            most = Math.Max(most, men.Count(p => p.Job is PersonJob.ToEat or PersonJob.Eating));
            foreach (var p in men) if (p.Mood * 4 > s.MaxMood(p) * 3) ate.Add(p.Id);
        }
        Assert.Equal(men.Count, ate.Count);
        Assert.Equal(men.Count / 2, most);
        Assert.Equal(0, s.ThicketHolder);
    }
}
