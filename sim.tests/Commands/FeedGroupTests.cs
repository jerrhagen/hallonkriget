using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Events;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.Military;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Sim.Tests.Commands;

/// <summary>Att mata en grupp (steg O4).</summary>
public class FeedGroupTests
{
    private static List<Person> Rakes(Farm farm, int count, int mood)
    {
        var men = Enumerable.Range(0, count).Select(i => farm.State.SpawnSoldier(0, farm.Data.Unit("rafsbrigaden"), new TilePoint(24 + i, 12))).ToList();
        farm.Run(60);
        foreach (var m in men)
        {
            m.Mood = mood;
            m.MoodTimer = 100_000;
        }
        return men;
    }

    [Fact]
    public void TheMenEatAtTheTableAndComeBackToTheirPlaces()
    {
        var farm = new Farm();
        var table = farm.PlaceDone("kafferepet", 10, 10);
        farm.Put(table, "knackebrod", 10);
        var men = Rakes(farm, 3, mood: 45);
        var places = men.Select(m => m.Tile).ToList();
        Assert.True(farm.State.CanFeed(0, men[0].Group));
        farm.Command(CommandType.FeedGroup, men[0].Group);
        farm.Run(1);
        Assert.All(men, m => Assert.Equal(PersonJob.ToEat, m.Job));
        farm.RunUntil(() => men.All(m => m.Mood == 60), 1000, "alla har ätit");
        farm.RunUntil(() => men.Select(m => m.Tile).SequenceEqual(places), 1000, "alla är tillbaka");
        Assert.Equal(7, table.InputCount(farm.G("knackebrod")));
        // Mätta går de inte en gång till.
        Assert.False(farm.State.CanFeed(0, men[0].Group));
    }

    [Fact]
    public void TheCoffeeHandGoesToThemInstead()
    {
        var farm = new Farm();
        var table = farm.PlaceDone("kafferepet", 4, 4);
        farm.Put(table, "knackebrod", 10);
        var men = Rakes(farm, 4, mood: 45);
        var hand = farm.State.SpawnSoldier(0, farm.Data.Unit("kaffedrangen"), new TilePoint(8, 12));
        hand.TrayFood = 4;
        hand.TrayFoodGood = farm.G("knackebrod");
        farm.Run(5);
        farm.Command(CommandType.FeedGroup, men[0].Group);
        int served = 0;
        for (int i = 0; i < 800 && men.Any(m => m.Mood < 60); i++)
        {
            farm.Run(1);
            served += farm.State.Events.Count(e => e.Kind == GameEventKind.Served && e.Person == hand.Id);
            Assert.DoesNotContain(men, m => m.Job == PersonJob.ToEat);
        }
        Assert.All(men, m => Assert.Equal(60, m.Mood));
        Assert.Equal(4, served);
        Assert.Equal(10, table.InputCount(farm.G("knackebrod")));
    }

    [Fact]
    public void WithoutFoodNothingHappens()
    {
        var farm = new Farm();
        farm.PlaceDone("kafferepet", 10, 10);
        var men = Rakes(farm, 2, mood: 45);
        Assert.False(farm.State.CanFeed(0, men[0].Group));
        farm.Command(CommandType.FeedGroup, men[0].Group);
        farm.Run(20);
        Assert.All(men, m => Assert.Equal(PersonJob.Soldiering, m.Job));
        Assert.All(men, m => Assert.False(m.MealDue));
    }

    [Fact]
    public void SomeoneElsesGroupIsNotFed()
    {
        var farm = new Farm();
        var table = farm.PlaceDone("kafferepet", 10, 10);
        farm.Put(table, "knackebrod", 10);
        var men = Rakes(farm, 2, mood: 45);
        farm.Command(CommandType.FeedGroup, men[0].Group, player: 1);
        farm.Command(CommandType.FeedGroup, 99);
        Assert.All(men, m => Assert.False(m.MealDue));
    }
}
