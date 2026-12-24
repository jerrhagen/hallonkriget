using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Events;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.People;
using Hallonkriget.Sim.Tests.Scouts;

namespace Hallonkriget.Sim.Tests.Humor;

/// <summary>De komiska detaljerna som också är regler, designdokumentet (Bärare och logistik; Balansprinciper punkt 7).</summary>
public class HumorTests
{
    private static ScoutTests.Neighbours Quiet(Faction west = Faction.Torpet, Faction east = Faction.Storgarden)
    {
        var n = new ScoutTests.Neighbours(west, east);
        n.SendEveryoneToBed();
        return n;
    }

    private static Person Soldier(ScoutTests.Neighbours n, byte owner, string unit, int x, int y)
    {
        var p = n.State.SpawnSoldier(owner, n.Data.Unit(unit), new TilePoint(x, y));
        p.MoodTimer = 100_000;
        return p;
    }

    private static void Path(ScoutTests.Neighbours n, int fromX, int toX, int y)
    {
        for (int x = fromX; x <= toX; x++)
            if (n.State.Map.CanLayPath(new TilePoint(x, y))) n.State.Map.SetPath(new TilePoint(x, y), PathState.Trodden);
    }

    // ---- Pipan ----

    [Fact]
    public void TheFarmhandLightsHisPipeOnThePathEveryFiveMinutes()
    {
        var n = Quiet();
        var rules = n.Data.Humor!.Pipe;
        n.House(1, "vedboden", 40, 18, "ved", 5);
        Path(n, 41, 67, 20);
        var man = n.Carrier(1, 42, 20);
        man.PipeTimer = 0;
        n.RunUntil(() => n.Saw(GameEventKind.LitPipe));
        Assert.Equal(PauseKind.Pipe, man.Pause);
        Assert.True(n.State.Map.IsTrodden(man.Tile));
        var at = man.Tile;
        n.Run(rules.Ticks - 2);
        Assert.Equal(at, man.Tile);
        n.Run(20);
        Assert.NotEqual(at, man.Tile);
        Assert.InRange(man.PipeTimer, rules.EveryTicks - rules.Ticks - 30, rules.EveryTicks);
    }

    [Fact]
    public void TheOneBehindHimHasToWait()
    {
        int Walk(bool smoke)
        {
            var n = Quiet();
            Path(n, 30, 60, 25);
            var smoker = n.Carrier(1, 40, 25);
            smoker.Job = PersonJob.AtWork;
            var behind = n.Carrier(1, 35, 25);
            n.State.Drop(new TilePoint(46, 25), n.G("ved"), 1);
            behind.PipeTimer = 100_000;
            if (smoke) n.State.LightForTest(smoker);
            int start = n.State.TickCount;
            n.RunUntil(() => behind.Tile.X >= 42);
            return n.State.TickCount - start;
        }
        int free = Walk(false), blocked = Walk(true);
        Assert.InRange(blocked - free, 25, TestData.Game.Humor!.Pipe.Ticks);
    }

    [Fact]
    public void ThePeopleAtTorpetDoNotSmoke()
    {
        var n = Quiet();
        n.House(0, "vedboden", 30, 18, "ved", 5);
        Path(n, 10, 31, 20);
        var carrier = n.Carrier(0, 31, 21);
        carrier.PipeTimer = 0;
        n.Run(400);
        Assert.False(n.Saw(GameEventKind.LitPipe));
    }

    // ---- Pannkakorna ----

    [Fact]
    public void PancakesMakeTheCarrierSlowAndHappy()
    {
        var n = Quiet();
        n.House(0, "koket", 40, 18, "pannkakor", 5);
        var carrier = n.Carrier(0, 41, 21);
        n.RunUntil(() => carrier.Carrying == n.G("pannkakor"));
        Assert.True(n.State.IsHappy(carrier));
        Assert.Equal(carrier.Speed * 90 / 100, n.State.EffectiveSpeed(carrier));
        int mood = carrier.Mood;
        carrier.MoodTimer = 3;
        n.Run(60);
        Assert.Equal(mood, carrier.Mood);
    }

    // ---- Skräcken ----

    [Fact]
    public void AFrightenedCarrierDropsTheGoodAndAnyoneMayTakeIt()
    {
        var n = Quiet();
        n.House(0, "vedboden", 40, 18, "ved", 3);
        var carrier = n.Carrier(0, 41, 21);
        n.RunUntil(() => carrier.Carrying >= 0);
        n.Run(20);
        Soldier(n, 1, "gasskvadronen", carrier.Tile.X, carrier.Tile.Y + 1);
        n.RunUntil(() => n.Saw(GameEventKind.Frightened), 30);
        Assert.Single(n.State.Dropped);
        Assert.True(n.Home(0).Incoming.All(c => c == 0));

        // Så länge gåsen står där går ingen dit och hämtar.
        carrier.Mood = 100;
        n.Run(150);
        Assert.Single(n.State.Dropped);
        Assert.DoesNotContain(n.State.People, p => p.Job == PersonJob.ToDropped && p.Owner == 0);

        // Grannens dräng är inte rädd för sina egna gäss. Då är det hans.
        carrier.Job = PersonJob.Resting;
        carrier.Timer = 100_000;
        var other = n.Carrier(1, n.State.Dropped[0].Tile.X + 2, 24);
        int before = n.Home(1).OutputCount(n.G("ved"));
        n.RunUntil(() => n.Saw(GameEventKind.PickedUp), 200);
        Assert.Empty(n.State.Dropped);
        n.RunUntil(() => other.Carrying < 0, 800);
        Assert.Equal(before + 1, n.Home(1).OutputCount(n.G("ved")));
    }

    [Fact]
    public void HeIsNotFrightenedAgainAtOnce()
    {
        var n = Quiet();
        var carrier = n.Carrier(0, 40, 20);
        for (int i = 0; i < 3; i++) Soldier(n, 1, "gasskvadronen", 41 + i, 20);
        carrier.Mood = 100;
        n.Run(100);
        Assert.Equal(1, n.Seen.Count(e => e.Kind == GameEventKind.Frightened));
    }

    // ---- Potatisen ----

    [Fact]
    public void TheSowStopsForPotatoes()
    {
        var n = Quiet();
        var pile = n.House(0, "akern", 38, 18, "potatis", 3);
        var sow = Soldier(n, 1, "flaskkavalleriet", 50, 21);
        sow.Mood = 50;
        n.Run(3);
        n.State.Tick(new[] { new Command(n.State.TickCount, 1, CommandType.MoveGroup, sow.Group, 25, 21) });
        n.RunUntil(() => n.Saw(GameEventKind.AteTreat));
        Assert.Equal(PauseKind.Treat, sow.Pause);
        Assert.Equal(2, pile.OutputCount(n.G("potatis")));
        var at = sow.Tile;
        n.Run(n.Data.Humor!.TreatFor(sow.Unit)!.Ticks - 2);
        Assert.Equal(at, sow.Tile);
        n.RunUntil(() => sow.Tile.X <= 26);
        Assert.Equal(1, n.Seen.Count(e => e.Kind == GameEventKind.AteTreat));
        Assert.Equal(55, sow.Mood);
    }

    /// <summary>I full galopp mot fienden ser hon inga potatisar.</summary>
    [Fact]
    public void AStormingSowRunsPastThePotatoes()
    {
        var n = Quiet();
        n.House(0, "akern", 38, 18, "potatis", 3);
        var sow = Soldier(n, 1, "flaskkavalleriet", 50, 21);
        n.Run(3);
        n.State.Tick(new[] { new Command(n.State.TickCount, 1, CommandType.MoveGroup, sow.Group, 25, 21) });
        sow.StormTicks = 200;
        n.RunUntil(() => sow.Tile.X <= 32);
        Assert.False(n.Saw(GameEventKind.AteTreat));
    }

    [Fact]
    public void SheEatsTheRipeOnesInTheField()
    {
        var n = Quiet();
        var farm = n.House(0, "akern", 38, 18);
        int potato = Array.FindIndex(farm.Def.Recipes, r => r.Out[0].Good == n.G("potatis"));
        var field = Building.FieldTiles(farm.Def, farm.Origin).ToList();
        foreach (var t in field) n.State.Map.SetCrop(t, CropStage.Ripe, potato);
        var sow = Soldier(n, 1, "flaskkavalleriet", 50, 17);
        n.Run(3);
        n.State.Tick(new[] { new Command(n.State.TickCount, 1, CommandType.MoveGroup, sow.Group, 25, 20) });
        n.RunUntil(() => n.Saw(GameEventKind.AteTreat));
        Assert.Equal(1, field.Count(t => n.State.Map.CropAt(t) == CropStage.Stubble));
    }

    [Fact]
    public void ABlowMakesHerForgetThePotato()
    {
        var n = Quiet();
        n.House(0, "akern", 38, 18, "potatis", 3);
        var sow = Soldier(n, 1, "flaskkavalleriet", 50, 21);
        n.Run(3);
        n.State.Tick(new[] { new Command(n.State.TickCount, 1, CommandType.MoveGroup, sow.Group, 25, 21) });
        n.RunUntil(() => sow.Pause == PauseKind.Treat);
        Soldier(n, 0, "rafsbrigaden", sow.Tile.X, sow.Tile.Y + 1);
        n.RunUntil(() => sow.Pause == PauseKind.None, 60);
        Assert.True(sow.Mood < 100);
    }

    // ---- Höet ----

    /// <summary>Rosa går dit höet går. Suggan bryr sig inte om hö, och Rosa inte om potatis.</summary>
    [Fact]
    public void RosaStopsForHayAndNotForPotatoes()
    {
        var n = Quiet();
        var hay = n.House(1, "angen", 34, 20, "ho", 3);
        var potatoes = n.House(1, "akern", 44, 18, "potatis", 3);
        var rosa = Soldier(n, 0, "rosa", 52, 21);
        rosa.Mood = 100;
        n.Run(3);
        n.State.Tick(new[] { new Command(n.State.TickCount, 0, CommandType.MoveGroup, rosa.Group, 22, 21) });
        n.RunUntil(() => n.Saw(GameEventKind.AteTreat));
        var ate = n.Seen.Single(e => e.Kind == GameEventKind.AteTreat);
        Assert.Equal((n.G("ho"), rosa.Unit, hay.Id), (ate.Good, ate.Unit, ate.Building));
        Assert.Equal(PauseKind.Treat, rosa.Pause);
        n.RunUntil(() => rosa.Pause == PauseKind.None);
        Assert.Equal(100 + n.Data.Humor!.TreatFor(rosa.Unit)!.Mood, rosa.Mood);
        Assert.Equal((2, 3), (hay.OutputCount(n.G("ho")), potatoes.OutputCount(n.G("potatis"))));
        n.RunUntil(() => rosa.Tile.X <= 24);
        Assert.Equal(1, n.Seen.Count(e => e.Kind == GameEventKind.AteTreat));

        var other = Quiet();
        other.House(0, "angen", 34, 20, "ho", 3);
        var sow = Soldier(other, 1, "flaskkavalleriet", 50, 21);
        other.Run(3);
        other.State.Tick(new[] { new Command(other.State.TickCount, 1, CommandType.MoveGroup, sow.Group, 25, 21) });
        other.RunUntil(() => sow.Tile.X <= 26);
        Assert.False(other.Saw(GameEventKind.AteTreat));
    }

    // ---- Sömnen ----

    [Fact]
    public void ASulkyHenFallsAsleepOnHerFeet()
    {
        var n = Quiet();
        var hen = Soldier(n, 0, "honschocktruppen", 35, 20);
        n.Run(5);
        Assert.Equal(PauseKind.None, hen.Pause);
        hen.Mood = 15;
        n.RunUntil(() => hen.Pause != PauseKind.None, 60);
        Assert.Equal(PauseKind.Nap, hen.Pause);
        n.Run(n.Data.Humor!.Nap.Ticks);
        Assert.Equal(PauseKind.None, hen.Pause);
        Assert.Equal(15 + n.Data.Humor.Nap.Mood, hen.Mood);
    }

    // ---- Kyrktiden ----

    [Fact]
    public void NobodyStrikesInChurchTimeButGeeseAreNotBelievers()
    {
        var n = Quiet();
        int sunday = GameClock.WeekTicks * 6 / 7;
        n.Run(sunday);
        while (!n.State.IsChurchTime) n.Run(1);
        var man = Soldier(n, 0, "rafsbrigaden", 35, 20);
        var foe = Soldier(n, 1, "rafsbrigaden", 36, 20);
        man.Mood = foe.Mood = 5000;
        n.Seen.Clear();
        n.Run(60);
        Assert.False(n.Saw(GameEventKind.Strike));
        var goose = Soldier(n, 1, "gasskvadronen", 35, 21);
        n.Run(60);
        Assert.Contains(n.Seen, e => e.Kind == GameEventKind.Strike && e.Person == goose.Id);
        Assert.DoesNotContain(n.Seen, e => e.Kind == GameEventKind.Strike && (e.Person == man.Id || e.Person == foe.Id));
        while (n.State.IsChurchTime) n.Run(1);
        n.Seen.Clear();
        n.RunUntil(() => n.Seen.Any(e => e.Kind == GameEventKind.Strike && (e.Person == man.Id || e.Person == foe.Id)), 100);
    }

    // ---- Gästen ----

    [Fact]
    public void TheNeighbourIsOfferedCoffeeAndStaysToSayThankYou()
    {
        var n = Quiet();
        n.Run(5950);
        var guest = Soldier(n, 0, "rafsbrigaden", 40, 20);
        var hand = Soldier(n, 1, "kaffedrangen", 41, 21);
        hand.TrayCoffee = 4;
        n.RunUntil(() => n.Saw(GameEventKind.GuestServed), 100);
        Assert.False(guest.CoffeeDue);
        Assert.Equal(3, hand.TrayCoffee);
        Assert.Equal(6000 + 600 + n.Data.Humor!.GuestStillTicks, n.State.Groups[guest.Group].StillUntil);
    }

    // ---- Allt på en gång ----

    /// <summary>Utan humor.json finns ingen av reglerna, som i de små testernas data.</summary>
    [Fact]
    public void WithoutTheFileNothingHappens()
    {
        var data = GameData.Parse(TestData.Read("goods.json"), TestData.Read("buildings.json"), TestData.Read("food.json"), TestData.Read("professions.json"),
            TestData.Read("trade.json"), TestData.Read("units.json"));
        Assert.Null(data.Humor);
        var state = GameState.NewMatch(new MatchSetup(1, 40, 30, new[] { new PlayerSetup(Faction.Storgarden, false, new TilePoint(10, 10)) }, Data: data));
        for (int i = 0; i < 200; i++) state.Tick(Array.Empty<Command>());
        Assert.Null(state.ScoutOf(0));
    }
}
