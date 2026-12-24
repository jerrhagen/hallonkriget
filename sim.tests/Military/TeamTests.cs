using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Events;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.Military;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Sim.Tests.Military;

/// <summary>Lag: vilka som slåss, delad seger, lassen mellan lagkamrater, och den som får tillbaka sin gård av datorn.</summary>
public class TeamTests
{
    private static readonly Command[] None = Array.Empty<Command>();

    /// <summary>Fyra gårdar på rad. Spelare 0 och 1 är ett lag, 2 och 3 det andra.</summary>
    private static GameState TwoAgainstTwo(bool computers = false) => GameState.NewMatch(new MatchSetup(5, 120, 30, new[]
    {
        new PlayerSetup(Faction.Torpet, computers, new TilePoint(5, 12), Team: 1),
        new PlayerSetup(Faction.Storgarden, computers, new TilePoint(35, 12), Team: 1),
        new PlayerSetup(Faction.Torpet, computers, new TilePoint(65, 12), Team: 2),
        new PlayerSetup(Faction.Storgarden, computers, new TilePoint(95, 12), Team: 2),
    }, TestData.Game));

    private static Building HomeOf(GameState s, int player) => s.Buildings.First(b => b.Owner == player);

    private static int Squad(GameState s, byte owner, int count, int x, int y)
    {
        var unit = s.Data.Unit("hogaffelgardet");
        var men = Enumerable.Range(0, count).Select(i => s.SpawnSoldier(owner, unit, new TilePoint(x + i % 5, y + i / 5))).ToList();
        for (int i = 0; i < 2; i++) s.Tick(None);
        return men[0].Group;
    }

    private static void Give(GameState s, byte player, CommandType type, int a = 0, int b = 0, int c = 0) =>
        s.Tick(new[] { new Command(s.TickCount, player, type, a, b, c) });

    private static void RunUntil(GameState s, Func<bool> done, int max, string what)
    {
        for (int i = 0; i < max && !done(); i++) s.Tick(None);
        Assert.True(done(), $"Efter {max} tick: inte {what}");
    }

    [Fact]
    public void WithoutTeamsEveryoneIsAnEnemy()
    {
        var s = GameState.NewMatch(new MatchSetup(5, 90, 30, new[]
        {
            new PlayerSetup(Faction.Torpet, false, new TilePoint(5, 12)), new PlayerSetup(Faction.Torpet, false, new TilePoint(35, 12)),
        }, TestData.Game));
        Assert.True(s.AreEnemies(0, 1));
        Assert.False(s.AreEnemies(0, 0));
        var t = TwoAgainstTwo();
        Assert.False(t.AreEnemies(0, 1));
        Assert.True(t.AreTeammates(3, 2));
        Assert.False(t.AreTeammates(3, 3));
        Assert.True(t.AreEnemies(1, 2));
    }

    [Fact]
    public void TeammatesStandNextToEachOtherWithoutFighting()
    {
        var s = TwoAgainstTwo();
        int mine = Squad(s, 0, 5, 20, 20), theirs = Squad(s, 1, 5, 20, 22);
        int before = s.People.Count;
        Give(s, 0, CommandType.AttackGroup, mine, theirs);
        Assert.Equal(GroupOrder.Idle, s.Groups[mine].Order);
        Give(s, 0, CommandType.AttackBuilding, mine, HomeOf(s, 1).Id);
        Assert.Equal(GroupOrder.Idle, s.Groups[mine].Order);
        for (int i = 0; i < 300; i++) s.Tick(None);
        Assert.Equal(before, s.People.Count);
        Assert.Equal(0, s.Players[0].SoldiersLost + s.Players[1].SoldiersLost);

        // Mot det andra laget slåss de.
        int foes = Squad(s, 2, 5, 20, 18);
        Give(s, 2, CommandType.AttackGroup, foes, mine);
        RunUntil(s, () => s.Players.Sum(p => p.SoldiersLost) > 0, 600, "strid");
        Assert.All(s.People.Where(p => p.Foe >= 0), p => Assert.DoesNotContain(s.People, q => q.Id == p.Foe && s.AreTeammates(p.Owner, q.Owner)));
    }

    /// <summary>En lagkamrats soldat vid dörren försvarar huset, och tar tillbaka det när fienden har gått.</summary>
    [Fact]
    public void ATeammateDefendsAndFreesTheHouse()
    {
        var s = TwoAgainstTwo();
        var home = HomeOf(s, 1);
        foreach (var p in s.People) if (p.Owner == 1 && p.Role == PersonRole.Soldier) p.Role = PersonRole.Worker;
        var guard = s.SpawnSoldier(0, s.Data.Unit("hogaffelgardet"), home.Entrance with { X = home.Entrance.X + 2 });
        s.Tick(None);
        var thief = s.SpawnSoldier(2, s.Data.Unit("hogaffelgardet"), home.Entrance);
        // Ingen av dem slår någon: det är dörren det gäller.
        for (int i = 0; i < 250; i++)
        {
            (guard.Mood, thief.Mood) = (s.MaxMood(guard), s.MaxMood(thief));
            s.Tick(None);
        }
        Assert.False(home.IsTaken);
        Assert.Equal(0, home.CaptureTicks);

        home.Plunder(2);
        Assert.True(home.IsTaken);
        thief.Mood = 1;
        RunUntil(s, () => !home.IsTaken, 1200, "huset är fritt igen");
    }

    [Fact]
    public void TheTeamWinsTogether()
    {
        var s = TwoAgainstTwo();
        foreach (var p in s.People) p.Role = PersonRole.Worker;
        HomeOf(s, 1).Plunder(2);
        for (int i = 0; i < 20; i++) s.Tick(None);
        Assert.True(s.Players[1].Defeated);
        Assert.Equal(-1, s.Winner);
        HomeOf(s, 2).Plunder(0);
        for (int i = 0; i < 20; i++) s.Tick(None);
        Assert.Equal(-1, s.Winner);
        HomeOf(s, 3).Plunder(0);
        for (int i = 0; i < 20; i++) s.Tick(None);
        Assert.Equal(0, s.Winner);
        Assert.Equal(new[] { true, true, false, false }, new[] { 0, 1, 2, 3 }.Select(s.HasWon));
    }

    [Fact]
    public void TheComputerAttacksTheOtherTeam()
    {
        var s = TwoAgainstTwo(computers: true);
        for (int i = 0; i < 4; i++) Squad(s, 0, 10, 10, 18 + 2 * i);
        HomeOf(s, 0).CompleteAtOnce(new[] { new Hallonkriget.Sim.Data.GoodAmount(s.Data.GoodIndex("kaffe"), 10) });
        Group? attacking = null;
        for (int t = 0; t < 45 * 600 && attacking is null; t++)
        {
            if (t % 100 == 0) foreach (var p in s.People) if (p.Role == PersonRole.Soldier) p.Mood = s.MaxMood(p);
            s.Tick(None);
            attacking = s.Groups.FirstOrDefault(g => g.Owner == 0 && !g.IsEmpty && g.Order == GroupOrder.AttackBuilding);
        }
        Assert.NotNull(attacking);
        // Grannen bredvid är en lagkamrat. Den närmaste fienden är spelare 2.
        Assert.Equal(2, s.Buildings[attacking!.Target].Owner);
    }

    [Fact]
    public void GoodsGoToATeammateButNotToAnEnemy()
    {
        var s = TwoAgainstTwo();
        int coffee = s.Data.GoodIndex("kaffe");
        var (mine, theirs) = (HomeOf(s, 0), HomeOf(s, 1));
        mine.CompleteAtOnce(new[] { new Hallonkriget.Sim.Data.GoodAmount(coffee, 8) });
        int had = mine.OutputCount(coffee), others = theirs.OutputCount(coffee);
        Give(s, 0, CommandType.SendGoods, 2, coffee, 5);
        Give(s, 0, CommandType.SendGoods, 0, coffee, 5);
        Give(s, 0, CommandType.SendGoods, 9, coffee, 5);
        Give(s, 0, CommandType.SendGoods, 1, -4, 5);
        Give(s, 0, CommandType.SendGoods, 1, coffee, -5);
        Assert.Empty(s.Parcels);
        Assert.Equal(had, mine.OutputCount(coffee));

        ulong before = s.Hash();
        Give(s, 0, CommandType.SendGoods, 1, coffee, 5);
        Assert.Contains(s.Events, e => e is { Kind: GameEventKind.ParcelSent, Player: 0, Target: 1, Count: 5 });
        Assert.NotEqual(before, s.Hash());
        Assert.Equal(had - 5, mine.OutputCount(coffee));
        Assert.Equal(others, theirs.OutputCount(coffee));
        GameEvent? arrived = null;
        for (int i = 0; i < GameState.ParcelTicks + 1 && arrived is null; i++)
        {
            s.Tick(None);
            foreach (var e in s.Events) if (e.Kind == GameEventKind.ParcelArrived) arrived = e;
        }
        Assert.Equal((byte)1, arrived!.Value.Player);
        Assert.True(theirs.OutputCount(coffee) >= others + 4, "lasset kom fram"); // någon kan ha hunnit ta en kopp
        Assert.Empty(s.Parcels);
    }

    [Fact]
    public void ALoadIsNeverMoreThanThereIs()
    {
        var s = TwoAgainstTwo();
        int planks = s.Data.GoodIndex("brador");
        HomeOf(s, 0).CompleteAtOnce(new[] { new Hallonkriget.Sim.Data.GoodAmount(planks, 300) });
        Give(s, 0, CommandType.SendGoods, 1, planks, 1000);
        Assert.Equal(GameState.ParcelMax, Assert.Single(s.Parcels).Count);
        // Tappar mottagaren sitt sista förråd medan lasset är på väg vänder det hem. Gubben tar annars tillbaka stugan.
        foreach (var p in s.People) p.Role = PersonRole.Worker;
        HomeOf(s, 1).Plunder(2);
        int left = HomeOf(s, 0).OutputCount(planks);
        for (int i = 0; i <= GameState.ParcelTicks; i++) s.Tick(None);
        Assert.Empty(s.Parcels);
        Assert.True(HomeOf(s, 0).OutputCount(planks) > left);
    }

    /// <summary>Ögonblicksbilden (sparfilen, och hoppen i en repris) har med lagen och lassen som är på väg.</summary>
    [Fact]
    public void ASavedMatchRemembersTheTeamsAndTheLoads()
    {
        var s = TwoAgainstTwo();
        int coffee = s.Data.GoodIndex("kaffe");
        HomeOf(s, 0).CompleteAtOnce(new[] { new Hallonkriget.Sim.Data.GoodAmount(coffee, 8) });
        Give(s, 0, CommandType.SendGoods, 1, coffee, 5);
        Assert.Single(s.Parcels);
        var copy = Hallonkriget.Sim.Replay.Snapshot.Read<GameState>(Hallonkriget.Sim.Replay.Snapshot.Write(s, s.Data), s.Data);
        Assert.Equal(s.Parcels, copy.Parcels);
        Assert.True(copy.AreTeammates(0, 1));
        for (int i = 0; i <= GameState.ParcelTicks; i++)
        {
            s.Tick(None);
            copy.Tick(None);
            Assert.Equal(s.Hash(), copy.Hash());
        }
        Assert.Empty(copy.Parcels);
    }

    [Fact]
    public void AHumanGetsTheFarmBack()
    {
        var s = TwoAgainstTwo();
        Give(s, 1, CommandType.ComputerTakeover, (int)Difficulty.Normal);
        for (int i = 0; i < 3000; i++) s.Tick(None);
        Assert.NotNull(s.Computer(1));
        Give(s, 0, CommandType.HumanReturns, 1);
        Assert.False(s.Players[1].IsComputer);
        Assert.Null(s.Computer(1));
        int buildings = s.Buildings.Count(b => b.Owner == 1);
        for (int i = 0; i < 3000; i++) s.Tick(None);
        Assert.Equal(buildings, s.Buildings.Count(b => b.Owner == 1));
        // Och datorn kan ta över igen.
        Give(s, 1, CommandType.ComputerTakeover, (int)Difficulty.Hard);
        for (int i = 0; i < 100; i++) s.Tick(None);
        Assert.True(s.Players[1].IsComputer);
    }
}
