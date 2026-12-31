using Hallonkriget.Game.Ui;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Sim.Tests.Diary;

/// <summary>Sidan Hela gården: vad husens tid har gått till (game/Ui/Bottlenecks.cs) och varornas väg genom gården (game/Ui/FarmBooks.cs).</summary>
public class FarmBooksTests
{
    private const int Minute = 60 * GameState.TicksPerSecond;

    private readonly Farm _farm = new(width: 60, height: 40, start: new TilePoint(5, 5));
    private readonly Bottlenecks _stops = new();
    private readonly FarmBooks _books = new();

    public FarmBooksTests()
    {
        foreach (var b in _farm.State.Buildings) for (int g = 0; g < _farm.Data.Goods.Count; g++) while (b.TakeOutput(g)) { }
    }

    private Building Staffed(string id, int x, int y)
    {
        var b = _farm.PlaceDone(id, x, y);
        Assert.NotNull(_farm.State.StaffAtOnce(b));
        return b;
    }

    /// <summary>Tiden går. Är ingen hungrig äter ingen heller.</summary>
    private void Run(int ticks, Action? everyTick = null, bool fed = true)
    {
        for (int i = 0; i < ticks; i++)
        {
            if (fed) foreach (var p in _farm.State.People) p.Mood = _farm.State.MaxMood(p);
            everyTick?.Invoke();
            _farm.Run(1);
            _stops.Update(_farm.State, 0);
            _books.Update(_farm.State, 0);
        }
    }

    private HouseShare Of(Building b, bool whole = false) => _stops.Shares(_farm.State, 0, whole).Single(h => h.House == b);
    private GoodFlow Flow(string good, bool whole = false) => _books.Flows(_farm.State, 0, whole, _stops, Enumerable.Range(0, _farm.Data.Goods.Count).ToList()).Single(f => f.Good == _farm.G(good));

    [Fact]
    public void EveryHouseHasItsTimeSplitWithTheWorstFirst()
    {
        var smithy = _farm.PlaceDone("smedjan", 14, 24);
        var bakery = Staffed("bagarstugan", 20, 5);
        var saw = Staffed("sagboden", 30, 5);
        var wood = Staffed("vedboden", 40, 5);
        _farm.PlaceDone("boden", 26, 14);
        _farm.Place("kvarnen", 44, 24);
        int planks = _farm.G("brador"), timber = _farm.G("timmer"), firewood = _farm.G("ved");
        Run(3 * Minute, () =>
        {
            while (saw.OutputCount(planks) < Building.StockLimit) saw.AddByHand(planks);
            while (wood.InputCount(timber) < 2 && wood.PutInput(timber)) { }
            while (wood.TakeOutput(firewood)) { }
        });
        var shares = _stops.Shares(_farm.State, 0, false);
        Assert.Equal(new[] { smithy, bakery, saw, wood }.OrderBy(b => b == wood).ThenBy(b => b.Id), shares.Select(h => h.House));
        Assert.Equal((0, Of(smithy).All), (Of(smithy).Work, Of(smithy).Vacant));
        // Den första sekunden hinner ingen fråga efter något.
        Assert.InRange(Of(bakery).Short, 177, 181);
        Assert.InRange(Of(saw).Full, 177, 181);
        Assert.InRange(Of(wood).Working, 0.9f, 1);
        Assert.All(shares, h => Assert.InRange(h.All, 179, 181));
        Assert.StartsWith("väntar på ", Bottlenecks.Reason(_farm.Data, Of(bakery).Why!));
        Assert.Null(_stops.Shares(_farm.State, 1, false).FirstOrDefault());
    }

    /// <summary>Den som äter eller vilar är borta, och den som är ute och fäller träd arbetar.</summary>
    [Fact]
    public void EatingIsAwayAndGatheringIsWork()
    {
        var bakery = Staffed("bagarstugan", 20, 5);
        var baker = _farm.State.People.First(p => p.Id == bakery.WorkerId);
        baker.Mood = baker.MoodTimer = 1;
        _farm.RunUntil(() => baker.Job == PersonJob.Resting, 600, "hemma");
        Run(Minute, () => baker.Timer = 100, fed: false);
        Assert.Equal(Of(bakery).All, Of(bakery).Away);
        var worker = _farm.State.People.First(p => p.Id == bakery.WorkerId);
        foreach (var job in new[] { PersonJob.ToField, PersonJob.Gathering, PersonJob.FromField })
        {
            worker.Job = job;
            Assert.Equal(HouseTime.Work, Idleness.Time(_farm.State, bakery, default));
        }
    }

    [Fact]
    public void TheWholeMatchRemembersWhatTenMinutesForget()
    {
        var bakery = _farm.PlaceDone("bagarstugan", 20, 5);
        Run(5 * Minute);
        _farm.State.StaffAtOnce(bakery);
        Run(10 * Minute + 10);
        Assert.Equal(0, Of(bakery).Vacant);
        Assert.InRange(Of(bakery, whole: true).Vacant, 299, 301);
        Assert.InRange(Of(bakery, whole: true).All, 899, 902);
        Assert.Equal(IdleKind.Goods, Of(bakery, whole: true).Why!.Why.Kind);
        _stops.Clear();
        Assert.Empty(_stops.Shares(_farm.State, 0, true));
    }

    /// <summary>Brödet är gjort, och mjölet har gått åt. Det som bara bärs mellan husen är varken eller.</summary>
    [Fact]
    public void WhatIsMadeAndWhatIsUsed()
    {
        var store = _farm.State.Buildings.First(b => b.Owner == 0 && b.Def.IsStorage);
        foreach (var (good, count) in new[] { ("mjol", 20), ("vatten", 20), ("ved", 20) })
            for (int i = 0; i < count; i++) store.AddByHand(_farm.G(good));
        Staffed("bagarstugan", 20, 5);
        for (int x = 8; x <= 22; x++) _farm.State.Map.SetPath(new TilePoint(x, 9), PathState.Trodden);
        Run(9 * Minute);
        var bread = Flow("knackebrod");
        Assert.True(bread.In > 0, "inget bröd");
        Assert.Equal(_farm.State.Players[0].Produced[bread.Good], bread.In);
        var flour = Flow("mjol");
        Assert.Equal((0, 20 - Held(flour.Good)), (flour.In, flour.Out));
        Assert.True(flour.Out > 0);
        Assert.Equal(flour.Out, Flow("mjol", whole: true).Out);
    }

    private int Held(int good) => _farm.State.Buildings.Where(b => b.Owner == 0).Sum(b => b.InputCount(good) + b.OutputCount(good)) + _farm.State.People.Where(p => p.Carrying == good).Sum(p => p.CarryingCount);

    [Fact]
    public void WhatRunsOutAndWhatHeapsUpComesFirst()
    {
        var store = _farm.State.Buildings.First(b => b.Owner == 0 && b.Def.IsStorage);
        int stone = _farm.G("sten"), planks = _farm.G("brador"), coffee = _farm.G("kaffe");
        for (int i = 0; i < 20; i++) store.AddByHand(stone);
        for (int i = 0; i < 5; i++) store.AddByHand(coffee);
        var saw = Staffed("sagboden", 30, 5);
        Staffed("bagarstugan", 20, 5);
        int tick = 0;
        Run(5 * Minute, () =>
        {
            // Fyra stenar i minuten går åt, tjugo fanns och femton läggs till.
            if (tick++ % (Minute / 4) == 0) store.TakeOutput(stone);
            while (saw.OutputCount(planks) < Building.StockLimit) saw.AddByHand(planks);
            while (store.TakeOutput(planks)) { }
        });
        for (int i = 0; i < 10; i++) store.AddByHand(stone);
        var flows = _books.Flows(_farm.State, 0, false, _stops, Enumerable.Range(0, _farm.Data.Goods.Count).ToList());
        Assert.Equal(GoodState.Gone, flows[0].State);
        Assert.Equal((GoodState.Ending, 2), (Flow("sten").State, Flow("sten").Minutes));
        Assert.Equal((GoodState.Heaping, saw), (Flow("brador").State, Flow("brador").FullIn));
        Assert.Equal(GoodState.Fine, Flow("kaffe").State);
        Assert.Equal(flows.Select(f => f.State).OrderBy(x => x), flows.Select(f => f.State));
    }

    /// <summary>Aron: "Det står ju på varje rad." Är förråden fulla sägs det en gång på bladet, och inte om var och en av varorna.</summary>
    [Fact]
    public void FullStoresAreNotSaidOfEveryGood()
    {
        var store = _farm.State.Buildings.First(b => b.Owner == 0 && b.Def.IsStorage);
        int planks = _farm.G("brador"), stone = _farm.G("sten");
        var saw = Staffed("sagboden", 30, 5);
        Run(3 * Minute, () =>
        {
            while (saw.OutputCount(planks) < Building.StockLimit) saw.AddByHand(planks);
            while (store.StoredTotal < store.Def.Storage) store.AddByHand(stone);
        });
        Assert.Equal(GoodState.Fine, Flow("brador").State);
        Assert.Equal(StoreNote.Full, _books.Note(_farm.State, 0, _stops));
        while (store.TakeOutput(stone)) { }
        Assert.Equal(GoodState.Heaping, Flow("brador").State);
    }

    /// <summary>Aron: "Då förstår man ju om det står still pga fullt förråd eller pga att bärare inte hinner hämta."</summary>
    [Theory]
    [InlineData(PersonJob.ToPickup, StoreNote.Carriers)]
    [InlineData(PersonJob.Idle, StoreNote.Room)]
    public void WhenTheCarriersAreTooFewItIsSaid(PersonJob job, StoreNote expected)
    {
        int planks = _farm.G("brador");
        var saw = Staffed("sagboden", 30, 5);
        for (int second = 0; second < 180; second++)
        {
            _farm.Run(GameState.TicksPerSecond);
            while (saw.OutputCount(planks) < Building.StockLimit) saw.AddByHand(planks);
            foreach (var p in _farm.State.People)
            {
                p.Mood = _farm.State.MaxMood(p);
                if (p.Role == PersonRole.Carrier) p.Job = job;
            }
            _stops.Update(_farm.State, 0);
            _books.Update(_farm.State, 0);
            foreach (var p in _farm.State.People) if (p.Role == PersonRole.Carrier) p.Job = PersonJob.Idle;
        }
        Assert.Equal(expected, _books.Note(_farm.State, 0, _stops));
    }

    /// <summary>
    /// Ett förråd tar emot en vara bara upp till en gräns. Har alla nått den står sågboden med fullt fast det finns plats och lediga bärare, och
    /// det är varken förrådens eller bärarnas fel. Gränsen är den som bärarna själva följer.
    /// </summary>
    [Fact]
    public void WhatTheFarmHasEnoughOfIsNoFault()
    {
        int planks = _farm.G("brador");
        var saw = Staffed("sagboden", 9, 5);
        for (int x = 5; x <= 12; x++) _farm.State.Map.SetPath(new TilePoint(x, 9), PathState.Trodden);
        Run(12 * Minute, () => { while (saw.OutputCount(planks) < Building.StockLimit) saw.AddByHand(planks); });
        Assert.True(FarmBooks.HasEnough(_farm.State, 0, planks), $"{Flow("brador").Stored} i förråden");
        Assert.False(FarmBooks.HasEnough(_farm.State, 0, _farm.G("sten")));
        Assert.Equal(GoodState.Plenty, Flow("brador").State);
        Assert.Equal(StoreNote.Room, _books.Note(_farm.State, 0, _stops));
    }

    /// <summary>Efter matchen är de tagna husen med. Den som förlorade har annars inget att titta på.</summary>
    [Fact]
    public void AfterTheMatchTheTakenHousesAreShownToo()
    {
        var saw = Staffed("sagboden", 9, 5);
        Run(2 * Minute);
        saw.TakenBy = 1;
        Assert.DoesNotContain(_stops.Shares(_farm.State, 0, whole: true), h => h.House == saw);
        Assert.Contains(_stops.Shares(_farm.State, 0, whole: true, taken: true), h => h.House == saw && h.All > 0);
    }

    /// <summary>Huset som grannen tar har kvar sina varor. De har inte gått åt, och inte kommit in när huset tas tillbaka.</summary>
    [Fact]
    public void ATakenHouseIsNotUse()
    {
        var shed = _farm.PlaceDone("boden", 26, 14);
        int stone = _farm.G("sten");
        for (int i = 0; i < 9; i++) shed.AddByHand(stone);
        Run(Minute);
        shed.TakenBy = 1;
        Run(Minute);
        Assert.DoesNotContain(_books.Flows(_farm.State, 0, true, _stops, new[] { stone }), f => f.Out > 0 || f.In > 0);
        shed.TakenBy = GameMap.NoOwner;
        Run(Minute);
        Assert.Equal((0, 0, 9), (Flow("sten").In, Flow("sten").Out, Flow("sten").Stored));
    }

    [Fact]
    public void ThePointsOfTheCurves()
    {
        Run(Minute);
        Assert.InRange(_books.Points.Count, 6, 7);
        Assert.Equal(_farm.State.Population(0), _books.Points[^1].People);
        Run(10 * Minute);
        Assert.InRange(_books.Curve(whole: false).Count, 60, 62);
        Assert.True(_books.Curve(whole: true).Count > 65);
        // En laddad match börjar från tomt.
        var early = new Farm(width: 60, height: 40, start: new TilePoint(5, 5));
        early.Run(5);
        _books.Update(early.State, 0);
        Assert.Single(_books.Points);
    }

    /// <summary>Kurvan slutar på samma tal som tabellen visar, också mellan två punkter.</summary>
    [Fact]
    public void TheCurveEndsWhereTheTableStands()
    {
        var shed = _farm.PlaceDone("boden", 26, 14);
        int stone = _farm.G("sten");
        for (int second = 1; second <= 35; second++)
        {
            shed.AddByHand(stone);
            _farm.Run(GameState.TicksPerSecond);
            _books.Update(_farm.State, 0);
            Assert.Equal(_books.Flows(_farm.State, 0, true, _stops, new[] { stone })[0].Stored, _books.Curve(whole: true)[^1].Stored[stone]);
        }
        Assert.InRange(_books.Points.Count, 4, 5);
        Assert.Equal(FarmBooks.Step, _books.Points[2].Second - _books.Points[1].Second);
    }

    /// <summary>Förråden är fulla när allt i dem tillsammans fyller dem, också om det är ont om någon vara.</summary>
    [Fact]
    public void TheRoomInTheStores()
    {
        var (_, before) = FarmBooks.Room(_farm.State, 0);
        var shed = _farm.PlaceDone("boden", 26, 14);
        for (int i = 0; i < 9; i++) shed.AddByHand(_farm.G("sten"));
        Assert.Equal((9, before + shed.Def.Storage), FarmBooks.Room(_farm.State, 0));
        shed.TakenBy = 1;
        Assert.Equal((0, before), FarmBooks.Room(_farm.State, 0));
    }

    /// <summary>Räkningen läser bara: matchen blir densamma med och utan den.</summary>
    [Fact]
    public void CountingChangesNothing()
    {
        var other = new Farm(width: 60, height: 40, start: new TilePoint(5, 5));
        var same = new Farm(width: 60, height: 40, start: new TilePoint(5, 5));
        for (int i = 0; i < 2 * Minute; i++)
        {
            other.Run(1);
            same.Run(1);
            _stops.Update(same.State, 0);
            _books.Update(same.State, 0);
        }
        Assert.Equal(other.State.Hash(), same.State.Hash());
    }
}
