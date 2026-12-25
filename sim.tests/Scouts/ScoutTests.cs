using Hallonkriget.Sim.Advice;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Events;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.People;
using Hallonkriget.Sim.Scouts;

namespace Hallonkriget.Sim.Tests.Scouts;

/// <summary>Sixten och Major i reglerna, designdokumentet (Enheter: Spejare).</summary>
public class ScoutTests
{
    /// <summary>Två gårdar mitt emot varandra, Torpet i väster och Storgården i öster, och händelserna medan testet kör.</summary>
    internal sealed class Neighbours
    {
        public GameState State { get; }
        public List<GameEvent> Seen { get; } = new();
        public GameData Data => State.Data;

        public Neighbours(Faction west = Faction.Torpet, Faction east = Faction.Storgarden, bool computer = false, Difficulty level = Difficulty.Normal, ulong seed = 7)
        {
            State = GameState.NewMatch(new MatchSetup(seed, 80, 40,
                new[] { new PlayerSetup(west, computer, new TilePoint(8, 18), level), new PlayerSetup(east, computer, new TilePoint(66, 18), level) }, Data: TestData.Game));
            // Gubbarna jagar bort den som kommer hem till dem, och det är ett eget test.
            foreach (var p in State.People) if (p.Role == PersonRole.Soldier) p.Mood = 0;
        }

        public Scout Cat => State.ScoutOf(0)!;
        public Scout Dog => State.ScoutOf(1)!;
        public Building Home(byte player) => State.Buildings[player];
        public int G(string id) => Data.GoodIndex(id);

        public void Send(byte player, int x, int y, int building = -1) => Tick(new Command(State.TickCount, player, CommandType.SendScout, x, y, building));

        public void Send(byte player, Building b) => Send(player, b.Entrance.X, b.Entrance.Y, b.Id);

        public void Run(int ticks)
        {
            for (int i = 0; i < ticks; i++) Tick();
        }

        public void RunUntil(Func<bool> done, int max = 1500)
        {
            for (int i = 0; i < max && !done(); i++) Tick();
            Assert.True(done(), $"inte klart efter {max} tick");
        }

        public bool Saw(GameEventKind kind) => Seen.Any(e => e.Kind == kind);

        private void Tick(params Command[] commands)
        {
            State.Tick(commands);
            Seen.AddRange(State.Events);
        }

        /// <summary>Ett färdigt hus utan arbetare, med något i utlagret.</summary>
        public Building House(byte player, string id, int x, int y, string? good = null, int count = 1)
        {
            var b = State.PlaceForTest(player, Data.Building(id), new TilePoint(x, y));
            b.CompleteAtOnce(good is null ? Array.Empty<GoodAmount>() : new[] { new GoodAmount(G(good), count) });
            return b;
        }

        public Person Carrier(byte player, int x, int y)
        {
            var p = State.SpawnPerson(player, PersonRole.Carrier, new TilePoint(x, y));
            p.Load = State.Players[player].Faction == Faction.Torpet ? 1 : 2;
            return p;
        }

        /// <summary>De som redan finns på gårdarna håller sig ur vägen.</summary>
        public void SendEveryoneToBed()
        {
            foreach (var p in State.People)
                if (p.Role != PersonRole.Soldier) (p.Job, p.Timer) = (PersonJob.Resting, 1_000_000);
        }
    }

    [Fact]
    public void EveryFarmHasOneAndItStaysHomeUntilItIsSent()
    {
        var n = new Neighbours();
        Assert.True(n.Cat.IsCat);
        Assert.False(n.Dog.IsCat);
        n.Run(600);
        Assert.Equal(ScoutState.Home, n.Cat.State);
        Assert.Equal(ScoutState.Home, n.Dog.State);
    }

    [Fact]
    public void ItGoesWhereItIsSentAndComesHomeByItself()
    {
        var n = new Neighbours();
        n.Send(0, 35, 20);
        Assert.Equal(ScoutState.Going, n.Cat.State);
        n.RunUntil(() => n.Cat.State == ScoutState.Busy);
        Assert.Equal(new TilePoint(35, 20), n.Cat.Tile);
        n.RunUntil(() => n.Cat.State == ScoutState.Home);
        Assert.Equal(n.Home(0).Entrance, n.Cat.Tile);
    }

    /// <summary>1,8 rutor per sekund på gräs.</summary>
    [Fact]
    public void ItIsFast()
    {
        var n = new Neighbours();
        var from = n.Cat.Tile;
        n.Send(0, from.X + 27, from.Y);
        int start = n.State.TickCount;
        n.RunUntil(() => n.Cat.State == ScoutState.Busy);
        Assert.InRange(n.State.TickCount - start, 145, 160);
    }

    [Fact]
    public void TheCatStealsFromTheNeighboursHouseAndCarriesItHome()
    {
        var n = new Neighbours();
        n.SendEveryoneToBed();
        var coop = n.House(1, "honshuset", 40, 18, "agg", 3);
        n.Send(0, coop);
        n.RunUntil(() => n.Saw(GameEventKind.Stole));
        Assert.Equal(2, coop.OutputCount(n.G("agg")));
        Assert.Equal(n.G("agg"), n.Cat.Carrying);
        int before = n.Home(0).OutputCount(n.G("agg"));
        n.RunUntil(() => n.Cat.State == ScoutState.Home);
        Assert.Equal(before + 1, n.Home(0).OutputCount(n.G("agg")));
        Assert.Contains(n.Seen, e => e.Kind == GameEventKind.BroughtHome && e.Player == 0 && e.Good == n.G("agg"));
    }

    [Fact]
    public void HeTakesAtMostOneThingAMinute()
    {
        var n = new Neighbours();
        n.SendEveryoneToBed();
        var coop = n.House(1, "honshuset", 30, 18, "agg", 5);
        var thefts = new List<int>();
        for (int t = 0; t < 2400; t++)
        {
            if (n.Cat.State == ScoutState.Home) n.Send(0, coop);
            else n.Run(1);
            if (n.State.Events.Any(e => e.Kind == GameEventKind.Stole && e.Good >= 0)) thefts.Add(n.State.TickCount);
        }
        Assert.InRange(thefts.Count, 2, 4);
        for (int i = 1; i < thefts.Count; i++) Assert.True(thefts[i] - thefts[i - 1] >= 600);
    }

    [Fact]
    public void AnEmptyHouseGivesNothingAndTheStorehouseIsLocked()
    {
        var n = new Neighbours();
        n.SendEveryoneToBed();
        var coop = n.House(1, "honshuset", 40, 18);
        n.Send(0, coop);
        n.RunUntil(() => n.Cat.State == ScoutState.Home, 3000);
        Assert.Contains(n.Seen, e => e.Kind == GameEventKind.Stole && e.Good < 0);

        var store = n.House(1, "boden", 40, 28, "agg", 3);
        n.Send(0, store);
        n.RunUntil(() => n.Cat.State == ScoutState.Home, 3000);
        Assert.Equal(3, store.OutputCount(n.G("agg")));
    }

    [Fact]
    public void ASoldierChasesItHomeAndItStaysAwayForAWhile()
    {
        var n = new Neighbours();
        n.SendEveryoneToBed();
        var coop = n.House(1, "honshuset", 40, 18, "agg", 3);
        n.Send(0, coop);
        n.RunUntil(() => n.Cat.Carrying >= 0);
        n.State.SpawnSoldier(1, n.Data.Unit("rafsbrigaden"), new TilePoint(n.Cat.Tile.X + 1, n.Cat.Tile.Y));
        n.RunUntil(() => n.Cat.State == ScoutState.Fleeing, 20);
        Assert.Equal(-1, n.Cat.Carrying);
        Assert.Contains(n.State.Dropped, d => d.Good == n.G("agg"));
        n.RunUntil(() => n.Cat.State == ScoutState.Hiding);
        n.Send(0, 35, 20);
        Assert.Equal(ScoutState.Hiding, n.Cat.State);
        n.Run(n.Data.Humor!.Scouts.AwayTicks);
        Assert.Equal(ScoutState.Home, n.Cat.State);
        n.Send(0, 35, 20);
        Assert.Equal(ScoutState.Going, n.Cat.State);
    }

    [Fact]
    public void ADogOnAChainChasesItToo()
    {
        var n = new Neighbours();
        var kennel = n.House(1, "hundkojan", 40, 18);
        n.Send(0, 41, 20);
        n.RunUntil(() => n.Cat.State == ScoutState.Fleeing);
        Assert.Contains(n.Seen, e => e.Kind == GameEventKind.ChasedOff && e.Player == 0 && e.Building == kennel.Id);
    }

    [Fact]
    public void HensChaseNoOne()
    {
        var n = new Neighbours(Faction.Torpet, Faction.Torpet);
        n.State.SpawnSoldier(1, n.Data.Unit("honschocktruppen"), new TilePoint(36, 20));
        n.Send(0, 35, 20);
        n.RunUntil(() => n.Cat.State == ScoutState.Home, 3000);
        Assert.False(n.Saw(GameEventKind.ChasedOff));
    }

    [Fact]
    public void WhereMajorIsCarriersDropWhatTheyCarry()
    {
        var n = new Neighbours();
        n.SendEveryoneToBed();
        var coop = n.House(0, "honshuset", 28, 18, "agg", 3);
        // En bit från stugan, så att Major inte möter Sixten hemma.
        n.Send(1, 22, 20);
        n.RunUntil(() => n.Dog.State == ScoutState.Busy);
        var carrier = n.Carrier(0, 28, 21);
        n.RunUntil(() => n.Saw(GameEventKind.Frightened), 290);
        Assert.Equal(PersonJob.Scared, carrier.Job);
        Assert.Contains(n.State.Dropped, d => d.Good == n.G("agg"));
        Assert.True(n.Saw(GameEventKind.Barked));
        Assert.Equal(-1, carrier.Carrying);
        Assert.True(coop.Outgoing.All(c => c == 0));
        Assert.True(n.Home(0).Incoming.All(c => c == 0));
    }

    [Fact]
    public void MajorBitesTheOnesWhoAreNotAfraid()
    {
        var n = new Neighbours(Faction.Storgarden, Faction.Storgarden);
        n.SendEveryoneToBed();
        var man = n.Carrier(0, 35, 20);
        int before = man.Mood;
        n.Send(1, 36, 20);
        n.RunUntil(() => n.Saw(GameEventKind.Bit));
        Assert.InRange(man.Mood, before - 7, before - 5);
        n.Run(150);
        Assert.Equal(1, n.Seen.Count(e => e.Kind == GameEventKind.Bit));
        Assert.False(n.Saw(GameEventKind.Frightened));
    }

    /// <summary>Hemma är man modig, också en katt.</summary>
    [Fact]
    public void TheOneOnItsOwnLandChasesTheOther()
    {
        var n = new Neighbours();
        n.SendEveryoneToBed();
        var door = n.Home(0).Entrance;
        n.Send(1, door.X + 2, door.Y + 1);
        n.RunUntil(() => n.Dog.State == ScoutState.Fleeing);
        Assert.Equal(ScoutState.Chasing, n.Cat.State);
        Assert.Contains(n.Seen, e => e.Kind == GameEventKind.ChasedOff && e.Player == 1 && e.Target == 0);
        n.RunUntil(() => n.Cat.State == ScoutState.Home);
        n.RunUntil(() => n.Dog.State == ScoutState.Hiding);
    }

    [Fact]
    public void OnNobodysLandTheDogChasesTheCatAndForgetsItsErrand()
    {
        var n = new Neighbours();
        n.Send(0, 37, 20);
        n.RunUntil(() => n.Cat.State == ScoutState.Busy);
        n.Send(1, 30, 20);
        n.RunUntil(() => n.Cat.State == ScoutState.Fleeing);
        Assert.Equal(ScoutState.Chasing, n.Dog.State);
        n.RunUntil(() => n.Dog.State == ScoutState.Home);
        Assert.Equal(1, n.Seen.Count(e => e.Kind == GameEventKind.ScoutSent && e.Player == 1));
    }

    [Fact]
    public void TheWatchdogsObeyMajorAndThenOneSoldierIsNotEnough()
    {
        var n = new Neighbours();
        n.SendEveryoneToBed();
        var kennel = n.House(1, "hundkojan", 60, 20);
        n.Send(1, kennel);
        n.RunUntil(() => n.Dog.Pack.Count == 1);
        Assert.True(kennel.AwayUntil > n.State.TickCount);
        n.State.SpawnSoldier(0, n.Data.Unit("rafsbrigaden"), new TilePoint(40, 17));
        n.Run(60);
        n.Send(1, 40, 20);
        n.RunUntil(() => n.Dog.State == ScoutState.Busy);
        n.Run(50);
        Assert.False(n.Saw(GameEventKind.ChasedOff));
        n.State.SpawnSoldier(0, n.Data.Unit("rafsbrigaden"), new TilePoint(41, 18));
        n.RunUntil(() => n.Dog.State == ScoutState.Fleeing, 60);
        n.RunUntil(() => n.Dog.State == ScoutState.Hiding);
        n.Run(2);
        Assert.Equal(0, kennel.AwayUntil);
    }

    [Fact]
    public void NobodyEatsWhileTheCatIsOnTheTable()
    {
        var n = new Neighbours();
        n.SendEveryoneToBed();
        var table = n.House(1, "kafferepet", 40, 18);
        for (int i = 0; i < 5; i++) table.PutInput(n.G("knackebrod"));
        n.Send(0, table);
        n.RunUntil(() => n.Saw(GameEventKind.CatOnTable));
        var guest = n.Carrier(1, 44, 21);
        guest.Mood = 25;
        n.Run(150);
        Assert.Equal(PauseKind.CatOnTable, guest.Pause);
        Assert.False(n.Saw(GameEventKind.Ate));
        n.RunUntil(() => n.Saw(GameEventKind.Ate), 400);
        Assert.NotEqual(ScoutState.Busy, n.Cat.State);
    }

    [Fact]
    public void TheCatBringsHomeWhatLiesOnTheGround()
    {
        var n = new Neighbours();
        n.SendEveryoneToBed();
        n.State.Drop(new TilePoint(35, 20), n.G("korv"), 1);
        n.Send(0, 35, 20);
        n.RunUntil(() => n.Cat.State == ScoutState.Home);
        Assert.Empty(n.State.Dropped);
        Assert.Contains(n.Seen, e => e.Kind == GameEventKind.BroughtHome && e.Good == n.G("korv"));
    }

    /// <summary>
    /// Sixten bär en sak i taget. Skickades han vidare till grannens hus med något i munnen tog han en sak till, och den
    /// första var borta ur världen. Varuräkningen såg det i en lång match (grannarna 5 med HALLON_LANGKORNING: en potatis).
    /// </summary>
    [Fact]
    public void TheCatCarriesOneThingAtATime()
    {
        var n = new Neighbours();
        n.SendEveryoneToBed();
        var coop = n.House(1, "honshuset", 40, 18, "agg", 3);
        n.State.Drop(new TilePoint(35, 20), n.G("korv"), 1);
        n.Send(0, 35, 20);
        n.RunUntil(() => n.Cat.Carrying == n.G("korv"));
        int sausages = n.Home(0).OutputCount(n.G("korv"));
        n.Send(0, coop);
        Assert.Equal(ScoutState.Going, n.Cat.State);
        n.RunUntil(() => n.Cat.State == ScoutState.Home);
        Assert.Equal(3, coop.OutputCount(n.G("agg")));
        Assert.Equal(sausages + 1, n.Home(0).OutputCount(n.G("korv")));
        Assert.DoesNotContain(n.Seen, e => e.Kind == GameEventKind.Stole);
    }

    /// <summary>Datorn skickar sina före det första anfallet, och ofta nog för att det ska märkas.</summary>
    [Fact]
    public void TheComputerSendsItsCatAndDogEarly()
    {
        var state = GameState.NewMatch(MatchSetup.OnMap(3, TestData.Map("grannarna"), TestData.Game, (Faction.Torpet, true), (Faction.Storgarden, true)));
        var sent = new int[2];
        int thefts = 0, frights = 0;
        for (int t = 0; t < 40 * 600; t++)
        {
            state.Tick(Array.Empty<Command>());
            foreach (var e in state.Events)
            {
                if (e.Kind == GameEventKind.ScoutSent) sent[e.Player]++;
                if (e.Kind == GameEventKind.Stole && e.Good >= 0) thefts++;
                if (e.Kind == GameEventKind.Frightened) frights++;
            }
        }
        Assert.InRange(sent[0], 4, 12);
        Assert.InRange(sent[1], 4, 12);
        Assert.True(thefts > 0, "Sixten har inte tagit något");
        Assert.True(frights > 0, "Major har inte skrämt någon");
    }

    /// <summary>En katt på tomten är ingen armé: berättaren ska inte se damm i öster.</summary>
    [Fact]
    public void ACatOrADogIsNotAnAttack()
    {
        var n = new Neighbours();
        n.SendEveryoneToBed();
        var coop = n.House(1, "honshuset", 40, 18, "agg", 3);
        var kennel = n.House(1, "hundkojan", 60, 20);
        var seen = new[] { new Lookout(0), new Lookout(1) };
        n.Send(0, coop);
        n.Send(1, kennel);
        for (int i = 0; i < 900; i++)
        {
            if (i == 300) n.Send(1, 24, 20);
            else n.Run(1);
            for (byte p = 0; p < 2; p++)
            {
                var coming = Lookout.Approaching(n.State, p);
                Assert.Empty(coming);
                Assert.Null(seen[p].Update(n.State, coming));
            }
        }
        Assert.True(n.Saw(GameEventKind.Stole) && n.Saw(GameEventKind.DogJoined));
        Assert.All(n.State.Buildings, b => Assert.True(!b.IsTaken && b.SiegeTicks == 0));
    }

    [Fact]
    public void NonsenseIsIgnored()
    {
        var n = new Neighbours();
        n.Send(0, -5, 900);
        n.Send(0, 20, 20, 100_000);
        n.Send(1, 10, 10, -7);
        n.Run(200);
    }

    /// <summary>Sylten är halva segern vid snåret: en stulen burk räknas hos den som fick hem den.</summary>
    [Fact]
    public void AStolenJarChangesSides()
    {
        var n = new Neighbours();
        var kitchen = n.House(1, "koket", 58, 12, "sylt", 2);
        n.State.Players[1].Produced[n.G("sylt")] = 10;
        n.Send(0, kitchen);
        n.RunUntil(() => n.Cat.Carrying >= 0);
        Assert.Equal(10, n.State.JarsMade(1));
        n.RunUntil(() => n.Saw(GameEventKind.BroughtHome));
        Assert.Equal((1, 9), (n.State.JarsMade(0), n.State.JarsMade(1)));
    }

    /// <summary>
    /// Ställs ett hus ut på rutan där spejaren sitter går vägen hem genom huset, som för folket. Spejaren släpptes bara fram
    /// till öppna rutor, räknade ut samma väg igen och satt kvar i huset resten av matchen. Inspektionen hittade Sixten i ett
    /// av grannens hus på Hallonbacken, på flykt i en kvart.
    /// </summary>
    [Fact]
    public void AHouseBuiltOnTheScoutDoesNotKeepHim()
    {
        var n = new Neighbours();
        n.Send(0, 36, 20);
        n.RunUntil(() => n.Cat.State == ScoutState.Busy);
        var at = n.Cat.Tile;
        var house = n.House(1, "logen", at.X - 2, at.Y - 1);
        Assert.NotEqual(0, n.State.Map.OccupantAt(at));
        Assert.NotEqual(0, n.State.Map.OccupantAt(new TilePoint(at.X - 1, at.Y)));
        n.RunUntil(() => n.Cat.State == ScoutState.Home);
        Assert.Equal(1, house.Owner);
    }
}
