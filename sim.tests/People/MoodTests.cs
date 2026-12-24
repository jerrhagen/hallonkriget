using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Sim.Tests.People;

public class MoodTests
{
    /// <summary>En gård utan start: inga personer utom de testet skapar.</summary>
    private static Farm Empty() => new(width: 30, height: 20);

    [Fact]
    public void MoodDropsOnePointEveryTwelveSeconds()
    {
        var farm = Empty();
        var p = farm.State.SpawnPerson(0, PersonRole.Worker, new TilePoint(3, 3), "ingen");
        Assert.Equal(100, p.Mood);
        farm.Run(120);
        Assert.Equal(99, p.Mood);
        farm.Run(120 * 69);
        Assert.Equal(30, p.Mood); // fjorton minuter till 30, då man går och äter
    }

    /// <summary>
    /// Alla soldater blir hungriga lika fort, räknat i hur stor del av humöret som är kvar: femtio procent fortare än den
    /// som arbetar. Annars räcker en gås i fem minuter och en traktor i tjugo, och en lång marsch tar bara på dem som har
    /// lite humör från början.
    /// </summary>
    [Theory]
    [InlineData("gasskvadronen")]
    [InlineData("rafsbrigaden")]
    [InlineData("hogaffelgardet")]
    [InlineData("traktorn")]
    public void EverySoldierIsHalfHungryAfterTheSameTime(string unit)
    {
        var farm = Empty();
        var p = farm.State.SpawnSoldier(0, farm.Data.Unit(unit), new TilePoint(12, 12));
        farm.Run(120 * 50 * 100 / farm.Data.Combat.SoldierHungerPercent);
        Assert.InRange(p.Mood * 100 / farm.State.MaxMood(p), 48, 52);
    }

    [Fact]
    public void HungryPersonEatsAtTheKafferep()
    {
        var farm = Empty();
        var table = farm.PlaceDone("kafferepet", 10, 5);
        farm.Put(table, "knackebrod");
        var p = farm.State.SpawnPerson(0, PersonRole.Worker, new TilePoint(3, 10), "ingen");
        p.Mood = 31;
        farm.Run(10);
        Assert.Equal(PersonJob.Idle, p.Job); // inte hungrig än
        p.Mood = 30;
        farm.RunUntil(() => table.InputCount(farm.G("knackebrod")) == 0, 300, "knäckebrödet uppätet");
        Assert.Equal(table.Entrance, p.Tile);
        Assert.InRange(p.Mood, 55, 60); // +30, minus det som gick åt på vägen
    }

    [Fact]
    public void EatsTheBestFirstAndOnePortionOfEachKindUntilFull()
    {
        var farm = Empty();
        var table = farm.PlaceDone("kafferepet", 10, 5);
        farm.Put(table, "knackebrod", 2);
        farm.Put(table, "korv");
        farm.Put(table, "svagdricka");
        var p = farm.State.SpawnPerson(0, PersonRole.Worker, table.Entrance, "ingen");
        p.Mood = 30;
        farm.RunUntil(() => p.Job == PersonJob.Idle && p.Mood > 30, 600, "mätt");
        // Korv (+45) först, sedan ett knäckebröd (+30). Då är humöret fullt och svagdrickan står kvar.
        Assert.Equal(100, p.Mood);
        Assert.Equal(0, table.InputCount(farm.G("korv")));
        Assert.Equal(1, table.InputCount(farm.G("knackebrod")));
        Assert.Equal(1, table.InputCount(farm.G("svagdricka")));
    }

    [Fact]
    public void JamIsNotAMealOnItsOwn()
    {
        var farm = Empty();
        var table = farm.PlaceDone("kafferepet", 10, 5);
        farm.Put(table, "sylt");
        var p = farm.State.SpawnPerson(0, PersonRole.Worker, table.Entrance, "ingen");
        p.Mood = 20;
        farm.Run(2);
        Assert.Equal(PersonJob.Idle, p.Job); // bara sylt på bordet: inget att äta
        Assert.Equal(1, table.InputCount(farm.G("sylt")));
        farm.Put(table, "pannkakor");
        farm.RunUntil(() => p.Job == PersonJob.Idle && p.Mood > 20, 600, "mätt");
        Assert.Equal(20 + 60 + 15, p.Mood);
        Assert.Equal(0, table.InputCount(farm.G("sylt")));
    }

    /// <summary>Hallonen är värda något också för den som inte har råd med pannkakor: sylt på brödet, och något annat emellan gör inget.</summary>
    [Fact]
    public void JamGoesOnBreadToo()
    {
        var farm = Empty();
        var table = farm.PlaceDone("kafferepet", 10, 5);
        foreach (var good in new[] { "knackebrod", "abborre", "sylt" }) farm.Put(table, good);
        var p = farm.State.SpawnPerson(0, PersonRole.Worker, table.Entrance, "ingen");
        p.Mood = 20;
        farm.RunUntil(() => p.Job == PersonJob.Idle && p.Mood > 20, 600, "mätt");
        Assert.Equal(20 + 30 + 30 + 15, p.Mood);
        Assert.Equal(0, table.InputCount(farm.G("sylt")));
        Assert.True(p.AttackBonusTicks > 0);
    }

    /// <summary>En portion tar femton sekunder. Den som bara behöver en bit bröd sitter en kort stund, och den som äter en hel måltid längre.</summary>
    [Fact]
    public void AMealTakesFifteenSecondsAPortion()
    {
        int Sits(int mood, params string[] foods)
        {
            var farm = Empty();
            var table = farm.PlaceDone("kafferepet", 10, 5);
            foreach (var f in foods) farm.Put(table, f);
            var p = farm.State.SpawnPerson(0, PersonRole.Worker, table.Entrance, "ingen");
            p.Mood = mood;
            farm.RunUntil(() => p.Job == PersonJob.Eating, 10, "sitter");
            int mooded = p.Mood;
            int sat = farm.RunUntil(() => p.Job != PersonJob.Eating, 1000, "reser sig");
            Assert.True(p.Mood >= mooded); // den som äter blir inte hungrig under tiden
            return sat;
        }
        Assert.Equal(150, Sits(20, "knackebrod"));
        Assert.Equal(450, Sits(20, "knackebrod", "abborre", "sylt"));
    }

    [Fact]
    public void SixSitAtTheTableAndTheOthersWaitForASeat()
    {
        var farm = Empty();
        var table = farm.PlaceDone("kafferepet", 10, 5);
        farm.Put(table, "knackebrod", 10);
        farm.Put(table, "abborre", 10);
        var folk = Enumerable.Range(0, 10).Select(_ => farm.State.SpawnPerson(0, PersonRole.Worker, table.Entrance, "ingen")).ToList();
        foreach (var p in folk) p.Mood = 30;
        farm.Run(20);
        Assert.Equal(6, farm.State.SeatsTaken(table));
        Assert.Equal(4, farm.State.WaitingForSeat(table));
        Assert.All(folk.Where(p => p.Job != PersonJob.Eating), p => Assert.Equal((PersonJob.ToEat, PauseKind.FullTable), (p.Job, p.Pause)));
        farm.RunUntil(() => folk.All(p => p.Mood > 80), 700, "alla har ätit");
        Assert.Equal(0, farm.State.WaitingForSeat(table));
    }

    /// <summary>De som sitter står inte i vägen: annars kom maten aldrig fram till ett fullt bord.</summary>
    [Fact]
    public void ThoseWhoEatAreNotInTheWayOfTheCarrier()
    {
        var farm = Empty();
        var table = farm.PlaceDone("kafferepet", 10, 5);
        farm.Put(table, "knackebrod", 10);
        for (int x = 4; x <= table.Entrance.X; x++) farm.State.Map.SetPath(new TilePoint(x, table.Entrance.Y), PathState.Trodden);
        for (int i = 0; i < 10; i++) farm.State.SpawnPerson(0, PersonRole.Worker, table.Entrance, "ingen").Mood = 30;
        farm.Run(20);
        var late = farm.State.SpawnPerson(0, PersonRole.Worker, new TilePoint(4, table.Entrance.Y), "ingen");
        late.Mood = 30;
        farm.RunUntil(() => late.Tile == table.Entrance, 120, "framme");
        Assert.Equal(0, farm.State.CrowdingAt(table.Entrance));
    }

    [Fact]
    public void AFullTableSendsTheNextOnesToTheOtherOne()
    {
        var farm = Empty();
        var near = farm.PlaceDone("kafferepet", 10, 5);
        var far = farm.PlaceDone("kafferepet", 20, 5);
        farm.Put(near, "knackebrod", 10);
        farm.Put(near, "abborre", 10);
        farm.Put(far, "knackebrod", 10);
        var folk = Enumerable.Range(0, 10).Select(_ => farm.State.SpawnPerson(0, PersonRole.Worker, near.Entrance, "ingen")).ToList();
        foreach (var p in folk) p.Mood = 30;
        farm.RunUntil(() => folk.All(p => p.Job == PersonJob.Eating), 200, "alla sitter");
        Assert.Equal((6, 4), (farm.State.SeatsTaken(near), farm.State.SeatsTaken(far)));
    }

    /// <summary>En soldat som blir slagen reser sig genast, och den vars grupp får en order reser sig efter portionen.</summary>
    [Theory, InlineData(true), InlineData(false)]
    public void ASoldierGetsUpFromTheTable(bool hit)
    {
        var farm = Empty();
        var table = farm.PlaceDone("kafferepet", 10, 5);
        foreach (var f in new[] { "knackebrod", "korv" }) farm.Put(table, f);
        var man = farm.State.SpawnSoldier(0, farm.Data.Unit("rafsbrigaden"), table.Entrance);
        man.Mood = farm.State.MaxMood(man) * 2 / 10;
        farm.RunUntil(() => man.Job == PersonJob.Eating, 60, "sitter");
        if (hit)
        {
            farm.State.SpawnSoldier(1, farm.Data.Unit("hogaffelgardet"), new TilePoint(table.Entrance.X + 1, table.Entrance.Y));
            farm.RunUntil(() => man.CombatTicks > 0, 40, "slagen");
            farm.Run(2);
            Assert.Equal(PersonJob.Soldiering, man.Job);
            return;
        }
        farm.Command(CommandType.MoveGroup, man.Group, 25, 15);
        farm.RunUntil(() => man.Job == PersonJob.Soldiering, 155, "reser sig efter portionen");
        Assert.Equal(1, table.InputCount(farm.G("knackebrod"))); // korven hann han med
    }

    [Fact]
    public void CoffeeIsBlockedOnTheTableUntilThePlayerOpensIt()
    {
        var farm = Empty();
        var table = farm.PlaceDone("kafferepet", 10, 5);
        Assert.Equal(0, table.InputSpace(farm.G("kaffe")));
        Assert.Equal(10, table.InputSpace(farm.G("knackebrod"))); // högst tio av varje sort
        farm.Command(CommandType.BlockGood, table.Id, farm.G("kaffe"), 0);
        Assert.Equal(10, table.InputSpace(farm.G("kaffe")));
        farm.Command(CommandType.BlockGood, table.Id, farm.G("knackebrod"), 1);
        Assert.Equal(0, table.InputSpace(farm.G("knackebrod")));
    }

    [Fact]
    public void TheTableHoldsFortyPortionsInTotalAndTenOfEachFood()
    {
        var farm = Empty();
        var table = farm.PlaceDone("kafferepet", 10, 5);
        farm.Put(table, "abborre", 10);
        // Den billiga maten tränger inte ut den bättre.
        Assert.False(table.PutInput(farm.G("abborre")));
        foreach (var food in new[] { "knackebrod", "korv", "pannkakor" }) farm.Put(table, food, 10);
        Assert.False(table.PutInput(farm.G("svagdricka")));
    }

    [Fact]
    public void WithoutFoodPeopleKeepWorkingThenGiveUpRestAndComeBack()
    {
        var farm = new Farm(width: 30, height: 20, start: new TilePoint(5, 5));
        var home = farm.Home;
        var p = farm.State.SpawnPerson(0, PersonRole.Worker, new TilePoint(12, 15), "ingen");
        p.Mood = 1;
        p.MoodTimer = 1;
        farm.Run(1);
        Assert.Equal(PersonJob.ToHome, p.Job);
        Assert.Equal(1, farm.State.Players[0].GaveUp);
        farm.RunUntil(() => p.Job == PersonJob.Resting, 600, "hemma");
        Assert.Equal(home.Entrance, p.Tile);
        Assert.True(p.Inside);
        int rest = farm.RunUntil(() => p.Job != PersonJob.Resting, 3000, "utvilad");
        Assert.InRange(rest, 1790, 1800); // tre minuter
        Assert.Equal(100, p.Mood);
        Assert.False(p.Inside);
    }

    [Fact]
    public void CarrierThatGivesUpTakesTheGoodsHomeAndReservationsBalance()
    {
        var farm = new Farm(width: 30, height: 20, start: new TilePoint(5, 5));
        var site = farm.Place("vedboden", 20, 12);
        farm.RunUntil(() => farm.State.People.Any(p => p.Carrying >= 0), 600, "någon bär");
        var carrier = farm.State.People.First(p => p.Carrying >= 0);
        carrier.Mood = 1;
        carrier.MoodTimer = 1;
        int good = carrier.Carrying;
        int atHome = farm.Home.OutputCount(good);
        farm.Run(1);
        Assert.Equal(PersonJob.ToHome, carrier.Job);
        Assert.DoesNotContain(farm.State.Deliveries, d => d.Carrier == carrier.Id);
        foreach (var b in farm.State.Buildings)
        for (int g = 0; g < farm.Data.Goods.Count; g++)
            Assert.Equal(farm.State.Deliveries.Count(d => d.To == b.Id && d.Good == g), b.Incoming[g]);
        // Varan följer med hem och läggs i stugan. En annan bärare kan ha hunnit hämta en till bygget
        // under tiden, så stugan har en mer än förut eller lika många.
        farm.RunUntil(() => carrier.Job == PersonJob.Resting, 600, "hemma");
        Assert.Equal(-1, carrier.Carrying);
        Assert.InRange(farm.Home.OutputCount(good), atHome, atHome + 1);
        // Bygget blir ändå klart: de andra bär det som behövs.
        farm.RunUntil(() => site.Stage == BuildingStage.Done, 5000, "vedboden byggd");
    }

    [Fact]
    public void WorkerEatsBetweenCyclesAndReturnsToTheSameWorkplace()
    {
        var farm = Empty();
        var well = farm.PlaceDone("brunnen", 4, 4);
        var otherWell = farm.PlaceDone("brunnen", 8, 4);
        var table = farm.PlaceDone("kafferepet", 14, 4);
        farm.Put(table, "knackebrod");
        var p = farm.State.SpawnPerson(0, PersonRole.Worker, well.Entrance, "vattenbarare");
        farm.RunUntil(() => well.HasWorker, 100, "vattenbäraren på plats");
        Assert.Equal(p.Id, well.WorkerId);
        p.Mood = 30;
        farm.RunUntil(() => p.Job == PersonJob.ToEat, 400, "går och äter");
        Assert.Equal(-1, well.CurrentRecipe); // gick mellan två omgångar
        farm.RunUntil(() => p.Mood > 50 && well.HasWorker, 1000, "tillbaka efter maten");
        Assert.Equal(-1, otherWell.WorkerId);
    }
}
