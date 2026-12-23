using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Sim.Tests.People;

public class SchoolTests
{
    private static int Count(Farm farm, string profession) => farm.State.People.Count(p => p.Profession == profession);

    [Fact]
    public void MatchStartsWithTheStartCrew()
    {
        // Fem bärare, två hantlangare och sju arbetare för de första husen (O3; före det tre och sex).
        var farm = new Farm(start: new TilePoint(5, 5));
        Assert.Equal(14, farm.State.People.Count(p => p.Owner == 0 && p.Role != PersonRole.Soldier));
        // Och gubben, som bor i stugan och inte räknas i befolkningen.
        Assert.Single(farm.State.People, p => p.Owner == 0 && p.Role == PersonRole.Soldier);
        Assert.Equal(14, farm.State.Population(0));
        // Alla från start har en säng, så att raden överst inte är röd från första sekunden.
        Assert.Equal(14, farm.State.Beds(0));
        foreach (var job in new[] { "skogshuggare", "sagare", "vedhuggare", "stenrojare", "bonde", "vattenbarare", "fiskare" })
            Assert.Equal(1, Count(farm, job));
    }

    [Fact]
    public void TrainsAWorkerForCoffeeAndATool()
    {
        var farm = new Farm(start: new TilePoint(5, 5));
        var school = farm.PlaceDone("lillstugan", 12, 5);
        farm.PlaceDone("boden", 16, 5); // tio sovplatser till
        farm.Command(CommandType.Train, school.Id, farm.Data.ProfessionIndex("bagare"));
        Assert.Single(school.TrainingQueue);

        int ticks = farm.RunUntil(() => Count(farm, "bagare") == 1, 2000, "en bagare");
        Assert.InRange(ticks, 300, 1000); // bärarna hämtar kaffe och verktyg, sedan 30 sekunder
        Assert.Empty(school.TrainingQueue);
        Assert.Equal(3, farm.Home.OutputCount(farm.G("kaffe")));
        Assert.Equal(3, farm.Home.OutputCount(farm.G("verktyg")));
        var baker = farm.State.People.Single(p => p.Profession == "bagare");
        Assert.Equal(PersonRole.Worker, baker.Role);
    }

    [Fact]
    public void NoTrainingWithoutBeds()
    {
        // Stugan har 14 sovplatser, Lillstugan 1, och gården har redan 14 personer: en får plats, inte två.
        var farm = new Farm(start: new TilePoint(5, 5));
        var school = farm.PlaceDone("lillstugan", 12, 5);
        Assert.Equal(15, farm.State.Beds(0));
        for (int i = 0; i < 2; i++) farm.Command(CommandType.Train, school.Id, farm.Data.ProfessionIndex("barare"));
        farm.Run(1500);
        Assert.Equal(-1, school.Training);
        Assert.Equal(15, farm.State.Population(0));
        Assert.Single(school.TrainingQueue);
    }

    [Fact]
    public void TwoCupsOfSurrogateCountAsOneCupOfCoffee()
    {
        var farm = new Farm(width: 30, height: 20);
        var school = farm.PlaceDone("lillstugan", 10, 5);
        farm.Command(CommandType.Train, school.Id, farm.Data.ProfessionIndex("bagare"));
        farm.Put(school, "surrogatkaffe", 1);
        farm.Put(school, "verktyg");
        farm.Run(20);
        Assert.Equal(-1, school.Training); // en kopp surrogat räcker inte
        farm.Put(school, "surrogatkaffe", 1);
        farm.RunUntil(() => Count(farm, "bagare") == 1, 400, "en bagare");
        Assert.Equal(0, school.InputCount(farm.G("surrogatkaffe")));
    }

    [Fact]
    public void CarriersAndLaborersNeedNoTool()
    {
        var farm = new Farm(width: 30, height: 20);
        var school = farm.PlaceDone("lillstugan", 10, 5);
        farm.PlaceDone("boden", 14, 5);
        farm.Command(CommandType.Train, school.Id, farm.Data.ProfessionIndex("barare"));
        farm.Command(CommandType.Train, school.Id, farm.Data.ProfessionIndex("hantlangare"));
        Assert.Equal(0, school.InputSpace(farm.G("verktyg"))); // ingen i kön behöver verktyg
        farm.Put(school, "kaffe", 2);
        farm.RunUntil(() => farm.State.People.Count == 2, 700, "två nya");
        Assert.Contains(farm.State.People, p => p.Role == PersonRole.Carrier);
        Assert.Contains(farm.State.People, p => p.Role == PersonRole.Laborer);
    }

    [Fact]
    public void TheQueueHoldsSixAndTheLastCanBeCancelled()
    {
        var farm = new Farm(width: 30, height: 20);
        var school = farm.PlaceDone("lillstugan", 10, 5);
        for (int i = 0; i < 8; i++) farm.Command(CommandType.Train, school.Id, farm.Data.ProfessionIndex("barare"));
        Assert.Equal(6, school.TrainingQueue.Count);
        farm.Command(CommandType.CancelTraining, school.Id);
        Assert.Equal(5, school.TrainingQueue.Count);
        farm.Command(CommandType.Train, school.Id, 999); // okänt yrke
        Assert.Equal(5, school.TrainingQueue.Count);
    }

    [Fact]
    public void TheSchoolAsksOnlyForWhatTheQueueNeeds()
    {
        var farm = new Farm(width: 30, height: 20);
        var school = farm.PlaceDone("lillstugan", 10, 5);
        Assert.Equal(0, school.InputSpace(farm.G("kaffe"))); // tom kö: begär inget
        farm.Command(CommandType.Train, school.Id, farm.Data.ProfessionIndex("bagare"));
        farm.Command(CommandType.Train, school.Id, farm.Data.ProfessionIndex("mjolnare"));
        // Ett verktyg i taget, och kaffe eller surrogat för två.
        Assert.Equal(1, school.InputSpace(farm.G("verktyg")));
        Assert.Equal(2, school.InputSpace(farm.G("kaffe")));
        Assert.Equal(4, school.InputSpace(farm.G("surrogatkaffe")));
    }

    /// <summary>
    /// Den som ger startförrådets två koppar till bärare har ingen handlare och inget kaffe, och utan handlare
    /// kommer inget mer. Därför kommer den första handlaren ändå, och går före dem som väntar på kaffe.
    /// </summary>
    [Fact]
    public void TheFirstTraderComesWithoutCoffeeWhenThereIsNone()
    {
        var farm = new Farm(start: new TilePoint(5, 5));
        var school = farm.PlaceDone("lillstugan", 14, 5);
        farm.PlaceDone("boden", 20, 5);
        int Job(string id) => farm.Data.ProfessionIndex(id);
        int Traders() => farm.State.People.Count(p => p.Profession == "handlare");
        for (int i = 0; i < 2; i++) farm.Command(CommandType.Train, school.Id, Job("barare"));
        farm.RunUntil(() => school.TrainingQueue.Count == 0, 3000, "kaffet är slut");
        farm.Command(CommandType.Train, school.Id, Job("bagare"));
        farm.Run(1000);
        Assert.Equal(-1, school.Training);
        farm.Command(CommandType.Train, school.Id, Job("handlare"));
        farm.Command(CommandType.Train, school.Id, Job("handlare"));
        farm.RunUntil(() => Traders() == 1, 1000, "handlaren");
        // Bara den första. De andra får vänta på kaffet som hen köper.
        farm.Run(1500);
        Assert.Equal(1, Traders());
        Assert.Equal(-1, school.Training);
    }

    [Fact]
    public void ATraderPaysAsLongAsThereIsCoffee()
    {
        var farm = new Farm(start: new TilePoint(5, 5));
        var school = farm.PlaceDone("lillstugan", 14, 5);
        farm.PlaceDone("boden", 20, 5);
        farm.Command(CommandType.Train, school.Id, farm.Data.ProfessionIndex("handlare"));
        farm.RunUntil(() => farm.State.People.Any(p => p.Profession == "handlare"), 3000, "handlaren");
        Assert.Equal(3, farm.State.Stored(0, farm.G("kaffe")));
        Assert.Equal(3, farm.State.Stored(0, farm.G("verktyg")));
    }

    /// <summary>
    /// Granskningen: en gåsvaktare väntade på ett verktyg som inte fanns, och bakom honom stod fyra rekryter i två och en halv
    /// minut. Nu går de som inte saknar något före, och den som väntar står kvar först.
    /// </summary>
    [Fact]
    public void WhoWaitsForAToolThatDoesNotExistLetsTheOthersPass()
    {
        var farm = new Farm(width: 30, height: 20);
        var school = farm.PlaceDone("lillstugan", 10, 5);
        farm.PlaceDone("boden", 14, 5);
        farm.Command(CommandType.Train, school.Id, farm.Data.ProfessionIndex("gasvaktare"));
        for (int i = 0; i < 2; i++) farm.Command(CommandType.Train, school.Id, farm.Data.ProfessionIndex("rekryt"));
        farm.Put(school, "kaffe", 3);
        farm.RunUntil(() => farm.State.People.Count(p => p.Role == PersonRole.Recruit) == 1, 400, "den första rekryten");
        Assert.Equal(new[] { "gasvaktare", "rekryt" }, school.TrainingQueue.Select(q => q.Id).OrderBy(x => x));
        farm.RunUntil(() => farm.State.People.Count(p => p.Role == PersonRole.Recruit) == 2, 400, "den andra rekryten");
        Assert.Equal("gasvaktare", school.TrainingQueue.Single().Id);
        farm.Put(school, "verktyg");
        farm.RunUntil(() => Count(farm, "gasvaktare") == 1, 400, "gåsvaktaren");
    }

    /// <summary>Finns verktyget på gården är det bara att vänta på bäraren: då behåller alla sin plats.</summary>
    [Fact]
    public void WhoWaitsForAToolOnItsWayKeepsHisTurn()
    {
        var farm = new Farm(start: new TilePoint(5, 5));
        var school = farm.PlaceDone("lillstugan", 12, 5);
        farm.PlaceDone("boden", 16, 5);
        farm.Command(CommandType.Train, school.Id, farm.Data.ProfessionIndex("bagare"));
        farm.Command(CommandType.Train, school.Id, farm.Data.ProfessionIndex("rekryt"));
        farm.RunUntil(() => school.Training >= 0, 1000, "utbildningen börjar");
        Assert.Equal("bagare", farm.Data.Professions[school.Training].Id);
    }
}
