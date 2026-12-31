using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.Military;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Sim.Tests.Stability;

/// <summary>Felen som hittades i den sista granskningen, den 31 december 2026 (docs/granskning/slutgranskning/regler.md). Vart och ett föll före rättningen.</summary>
public class LastReviewTests
{
    private static readonly Command[] None = Array.Empty<Command>();

    private static GameState TwoFarms(byte team = 0) => GameState.NewMatch(new MatchSetup(5, 80, 40, new[]
    {
        new PlayerSetup(Faction.Torpet, false, new TilePoint(5, 12), Team: team), new PlayerSetup(Faction.Storgarden, false, new TilePoint(65, 12), Team: team),
    }, TestData.Game));

    private static void Give(GameState s, byte player, CommandType type, int a = 0, int b = 0, int c = 0) => s.Tick(new[] { new Command(s.TickCount, player, type, a, b, c) });

    /// <summary>En gås med nästan inget humör går hem av smällarna. Spelarens kommando kommer först i ticket, och gåsen är kvar i listan tills det är slut.</summary>
    [Theory, InlineData("gasskvadronen"), InlineData("honschocktruppen")]
    public void TheCrackersSendATiredAnimalHome(string unit)
    {
        var s = TwoFarms();
        s.Tick(None);
        byte owner = (byte)(unit == "gasskvadronen" ? 0 : 1), other = (byte)(1 - owner);
        var hero = s.HeroOf(owner)!;
        Field.Put(s, hero, new TilePoint(40, 30));
        var animal = s.SpawnSoldier(other, s.Data.Unit(unit), new TilePoint(42, 30));
        s.Tick(None);
        Field.Put(s, animal, new TilePoint(42, 30));
        (animal.Mood, animal.SatedUntil) = (10, 100_000);
        s.Players[owner].Pocket = s.Data.Heroes.Pocket.Single(p => p.Kind == TrickKind.Scare).Index;
        Give(s, owner, CommandType.UsePocket);
        Assert.DoesNotContain(s.People, p => p.Id == animal.Id);
    }

    /// <summary>Halt: gruppen står kvar där den är, också den från gården i öster, som ställer upp spegelvänt.</summary>
    [Theory, InlineData(0), InlineData(1)]
    public void AHaltedGroupStaysOnBothSidesOfTheMap(byte owner)
    {
        var s = TwoFarms();
        var g = s.NewGroupForTest(owner, s.Data.Unit("rafsbrigaden"), new TilePoint(40, 30), 4, 5);
        var men = Enumerable.Range(0, 5).Select(_ => s.SpawnSoldierIn(g, s.Data.Unit("rafsbrigaden"))).ToList();
        for (int i = 0; i < 100; i++) s.Tick(None);
        var before = men.Select(m => m.Tile).ToList();
        Give(s, owner, CommandType.HaltGroup, g.Id);
        for (int i = 0; i < 100; i++) s.Tick(None);
        Assert.Equal(before, men.Select(m => m.Tile).ToList());
    }

    /// <summary>En lagkamrats gäss skrämmer inte.</summary>
    [Fact]
    public void TheGeeseOfATeammateScareNobody()
    {
        int Loss(byte team)
        {
            var s = TwoFarms(team);
            var goose = s.SpawnSoldier(1, s.Data.Unit("gasskvadronen"), new TilePoint(40, 30));
            var man = s.SpawnPerson(0, PersonRole.Laborer, new TilePoint(41, 30));
            s.Tick(None);
            Field.Put(s, goose, new TilePoint(40, 30));
            int before = man.Mood;
            for (int i = 0; i < 20; i++)
            {
                man.Tile = man.From = new TilePoint(41, 30);
                s.Tick(None);
            }
            return before - man.Mood;
        }
        Assert.True(Loss(0) > 1, "utan lag skrämmer de");
        Assert.InRange(Loss(1), 0, 1);
    }

    /// <summary>Fienden som blir bjuden på kaffe stannar och tackar. En lagkamrat dricker och slåss vidare.</summary>
    [Theory, InlineData(0), InlineData(1)]
    public void ATeammateWhoIsGivenCoffeeIsNotHeldThere(byte team)
    {
        var s = TwoFarms(team);
        while (!s.IsCoffeeBreak) s.Tick(None);
        var server = s.SpawnSoldier(1, s.Data.Unit("kaffedrangen"), new TilePoint(41, 30));
        var guest = s.SpawnSoldier(0, s.Data.Unit("rafsbrigaden"), new TilePoint(40, 30));
        for (int i = 0; i < 100 && s.Players[0].Eaten[s.Data.GoodIndex("kaffe")] == 0; i++)
        {
            Field.Put(s, server, new TilePoint(41, 30));
            Field.Put(s, guest, new TilePoint(40, 30));
            (guest.Mood, server.Mood, guest.CoffeeDue, server.TrayCoffee) = (50, 50, true, 4);
            s.Tick(None);
        }
        Assert.Equal(1, s.Players[0].Eaten[s.Data.GoodIndex("kaffe")]);
        int breakTicks = s.Data.Combat.BreakTicks, ends = s.TickCount / s.Data.Combat.BreakEveryTicks * s.Data.Combat.BreakEveryTicks + breakTicks;
        Assert.Equal(team == 0, s.Groups[guest.Group].StillUntil > ends + 10);
    }

    /// <summary>Den som har stormat måste vila, också den halva som delas av.</summary>
    [Fact]
    public void SplittingAGroupDoesNotGiveItANewStorm()
    {
        var s = TwoFarms();
        var u = s.Data.Unit("rafsbrigaden");
        var g = s.NewGroupForTest(0, u, new TilePoint(30, 30), 2, 5);
        for (int i = 0; i < 10; i++) s.SpawnSoldierIn(g, u);
        g.StormReadyAt = 400;
        g.StillUntil = 300;
        Give(s, 0, CommandType.SplitGroup, g.Id);
        // Gubbarnas grupper kommer till i samma tick, så den nya är inte alltid sist.
        var split = Assert.Single(s.Groups, x => x.Owner == 0 && x.Unit == u.Index && x != g);
        Assert.Equal((400, 300), (split.StormReadyAt, split.StillUntil));
    }

    [Fact]
    public void MergingAGroupDoesNotGiveItANewStorm()
    {
        var s = TwoFarms();
        var u = s.Data.Unit("rafsbrigaden");
        var a = s.NewGroupForTest(0, u, new TilePoint(30, 30), 2, 5);
        var b = s.NewGroupForTest(0, u, new TilePoint(30, 34), 2, 5);
        s.SpawnSoldierIn(a, u);
        s.SpawnSoldierIn(b, u);
        (b.StormReadyAt, b.StillUntil) = (400, 300);
        Give(s, 0, CommandType.MergeGroups, a.Id, b.Id);
        Assert.Equal((2, 400, 300), (a.Members.Count, a.StormReadyAt, a.StillUntil));
    }

    /// <summary>En hundkoja som stänger den enda vägen går att bryta sig igenom som vilket hus som helst.</summary>
    [Fact]
    public void AKennelInTheOnlyWayIsBrokenDown()
    {
        var farm = new Farm(width: 40, height: 12);
        var kennel = farm.State.PlaceForTest(0, farm.Data.Building("hundkojan"), new TilePoint(20, 5));
        kennel.CompleteAtOnce(Array.Empty<GoodAmount>());
        for (int y = 0; y < 12; y++)
            if (farm.State.Map.OccupantAt(new TilePoint(20, y)) == 0) farm.State.Map.SetTerrain(new TilePoint(20, y), Terrain.Water);
        var p = farm.State.SpawnSoldier(1, farm.Data.Unit("traktorn"), new TilePoint(30, 6));
        p.Fuel = 5 * farm.Data.Unit("traktorn").Fuel!.Ticks;
        farm.Run(2);
        farm.Command(CommandType.MoveGroup, p.Group, 10, 6, player: 1);
        farm.RunUntil(() => p.Tile.X < 19, 6000, "traktorn är igenom");
    }
}
