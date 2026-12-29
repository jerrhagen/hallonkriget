using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.Military;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Sim.Tests.Commands;

/// <summary>Att ångra Mata: maten tas tillbaka för den som inte har börjat äta.</summary>
public class CancelFeedingTests
{
    /// <summary>En grupp räfsor med x som första ruta. Fullt humör är 60, och vid 36 går de och äter av sig själva.</summary>
    private static List<Person> Rakes(Farm farm, int count, int mood, int x = 24, int y = 12)
    {
        var men = Enumerable.Range(0, count).Select(i => farm.State.SpawnSoldier(0, farm.Data.Unit("rafsbrigaden"), new TilePoint(x + i, y))).ToList();
        farm.Run(60);
        foreach (var m in men)
        {
            m.Mood = mood;
            m.MoodTimer = 100_000;
        }
        return men;
    }

    private static Building Table(Farm farm, int x, int y, int bread = 10)
    {
        var table = farm.PlaceDone("kafferepet", x, y);
        farm.Put(table, "knackebrod", bread);
        return table;
    }

    private static Person Hand(Farm farm, int x, int y)
    {
        var hand = farm.State.SpawnSoldier(0, farm.Data.Unit("kaffedrangen"), new TilePoint(x, y));
        farm.Run(60);
        hand.TrayFood = 4;
        hand.TrayFoodGood = farm.G("knackebrod");
        return hand;
    }

    [Fact]
    public void ThoseOnTheirWayTurnBackToTheirPlaces()
    {
        var farm = new Farm();
        var table = Table(farm, 4, 10);
        var men = Rakes(farm, 3, mood: 45);
        var places = men.Select(m => m.Tile).ToList();
        int group = men[0].Group;
        Assert.False(farm.State.IsBeingFed(0, group));
        farm.Command(CommandType.FeedGroup, group);
        farm.Run(40);
        Assert.All(men, m => Assert.Equal(PersonJob.ToEat, m.Job));
        Assert.True(farm.State.IsBeingFed(0, group));

        farm.Command(CommandType.CancelFeeding, group);
        Assert.False(farm.State.IsBeingFed(0, group));
        farm.RunUntil(() => men.Select(m => m.Tile).SequenceEqual(places), 400, "alla är tillbaka");
        farm.Run(200);
        Assert.Equal(places, men.Select(m => m.Tile));
        Assert.All(men, m => Assert.Equal(PersonJob.Soldiering, m.Job));
        Assert.Equal(10, table.InputCount(farm.G("knackebrod")));

        // Det går att beställa igen.
        farm.Command(CommandType.FeedGroup, group);
        farm.RunUntil(() => men.All(m => m.Mood == 60), 1500, "alla har ätit");
    }

    [Fact]
    public void TheTiredTurnBackTooAlsoCloseToTheTable()
    {
        // Så trötta att de hade gått själva om de stod så här nära. De skickades långt bortifrån, och ska tillbaka dit.
        var farm = new Farm(width: 80);
        var table = Table(farm, 4, 10);
        var men = Rakes(farm, 2, mood: 30, x: 50);
        var places = men.Select(m => m.Tile).ToList();
        farm.Run(20);
        Assert.All(men, m => Assert.Equal(PersonJob.Soldiering, m.Job));
        farm.Command(CommandType.FeedGroup, men[0].Group);
        farm.RunUntil(() => men.All(m => m.Tile.X < table.Entrance.X + 12), 1500, "nästan framme");
        farm.Command(CommandType.CancelFeeding, men[0].Group);
        for (int i = 0; i < 1500 && !men.Select(m => m.Tile).SequenceEqual(places); i++)
        {
            farm.Run(1);
            Assert.All(men, m => Assert.Equal(PersonJob.Soldiering, m.Job));
        }
        Assert.Equal(places, men.Select(m => m.Tile));
        Assert.Equal(10, table.InputCount(farm.G("knackebrod")));
    }

    [Fact]
    public void TheOneWhoIsEatingFinishesTheMeal()
    {
        var farm = new Farm();
        var table = Table(farm, 10, 10);
        var men = Rakes(farm, 2, mood: 45);
        farm.Command(CommandType.FeedGroup, men[0].Group);
        farm.RunUntil(() => men.Any(m => m.Job == PersonJob.Eating), 1000, "någon har satt sig");
        var eats = men.First(m => m.Job == PersonJob.Eating);
        farm.Command(CommandType.CancelFeeding, men[0].Group);
        farm.Run(1);
        Assert.Equal(PersonJob.Eating, eats.Job);
        farm.RunUntil(() => men.All(m => m.Job == PersonJob.Soldiering), 1000, "måltiden är slut");
        Assert.Equal(60, eats.Mood);
    }

    [Fact]
    public void TheOneWhoWaitsForASeatTurnsBack()
    {
        var farm = new Farm();
        var table = Table(farm, 10, 10);
        int seats = table.Def.Seats;
        var men = Rakes(farm, seats + 2, mood: 45);
        farm.Command(CommandType.FeedGroup, men[0].Group);
        farm.RunUntil(() => farm.State.WaitingForSeat(table) > 0, 1500, "någon väntar på en plats");
        var waits = men.First(m => m.Job == PersonJob.ToEat && m.Pause == PauseKind.FullTable);
        farm.Command(CommandType.CancelFeeding, men[0].Group);
        farm.Run(1);
        Assert.Equal(PersonJob.Soldiering, waits.Job);
        farm.RunUntil(() => men.All(m => m.Job == PersonJob.Soldiering && !m.IsMoving), 1500, "alla står på sina platser");
        Assert.Equal(45, waits.Mood);
    }

    [Fact]
    public void TheOneWhoWentOnHisOwnGoesOn()
    {
        var farm = new Farm();
        Table(farm, 4, 10);
        var men = Rakes(farm, 2, mood: 45);
        men[0].Mood = 30;
        farm.Run(5);
        Assert.Equal(PersonJob.ToEat, men[0].Job);
        Assert.False(farm.State.IsBeingFed(0, men[0].Group));
        farm.Command(CommandType.FeedGroup, men[0].Group);
        farm.Run(5);
        Assert.Equal(PersonJob.ToEat, men[1].Job);
        farm.Command(CommandType.CancelFeeding, men[0].Group);
        farm.Run(5);
        Assert.Equal(PersonJob.ToEat, men[0].Job);
        Assert.Equal(PersonJob.Soldiering, men[1].Job);
    }

    [Fact]
    public void TheCoffeeHandTurnsHome()
    {
        var farm = new Farm();
        var men = Rakes(farm, 2, mood: 45);
        var hand = Hand(farm, 4, 12);
        var home = hand.Tile;
        farm.Command(CommandType.FeedGroup, men[0].Group);
        farm.Run(50);
        Assert.True(hand.Tile.X > home.X + 2, "drängen är på väg");
        Assert.True(farm.State.IsBeingFed(0, men[0].Group));
        farm.Command(CommandType.CancelFeeding, men[0].Group);
        Assert.All(men, m => Assert.False(m.MealDue));
        farm.RunUntil(() => hand.Tile == home, 400, "drängen är hemma");
        farm.Run(100);
        Assert.Equal(home, hand.Tile);
        Assert.Equal(4, hand.TrayFood);
        Assert.All(men, m => Assert.Equal(45, m.Mood));
    }

    [Fact]
    public void TheCoffeeHandGoesToSomeoneElseWhoAsked()
    {
        var farm = new Farm();
        var near = Rakes(farm, 1, mood: 45, x: 22, y: 6);
        farm.Command(CommandType.HaltGroup, near[0].Group);
        var far = Rakes(farm, 1, mood: 45, x: 24, y: 26);
        Assert.NotEqual(near[0].Group, far[0].Group);
        var hand = Hand(farm, 4, 8);
        farm.Command(CommandType.FeedGroup, near[0].Group);
        farm.Command(CommandType.FeedGroup, far[0].Group);
        farm.Run(30);
        Assert.Equal(near[0].Tile, hand.Path[^1]);
        farm.Command(CommandType.CancelFeeding, near[0].Group);
        Assert.True(farm.State.IsBeingFed(0, far[0].Group));
        farm.RunUntil(() => far[0].Mood == 60, 1000, "den andra gruppen har fått mat");
        Assert.Equal(45, near[0].Mood);
        Assert.Equal(3, hand.TrayFood);
    }

    [Fact]
    public void WithNothingToTakeBackNothingChanges()
    {
        ulong Play(bool undo)
        {
            var farm = new Farm();
            Table(farm, 4, 10);
            var men = Rakes(farm, 2, mood: 45);
            men[0].Mood = 30; // går av sig själv
            for (int i = 0; i < 300; i++)
            {
                if (undo && i % 20 == 0)
                {
                    farm.State.Tick(new Command[]
                    {
                        new(farm.State.TickCount, 0, CommandType.CancelFeeding, men[0].Group),
                        new(farm.State.TickCount, 0, CommandType.CancelFeeding, 99),
                        new(farm.State.TickCount, 0, CommandType.CancelFeeding, -1),
                    });
                }
                else farm.Run(1);
            }
            return farm.State.Hash();
        }
        Assert.Equal(Play(undo: false), Play(undo: true));
    }

    [Fact]
    public void SomeoneElseCannotTakeItBack()
    {
        var farm = new Farm();
        Table(farm, 4, 10);
        var men = Rakes(farm, 2, mood: 45);
        farm.Command(CommandType.FeedGroup, men[0].Group);
        farm.Run(5);
        farm.Command(CommandType.CancelFeeding, men[0].Group, player: 1);
        farm.Run(5);
        Assert.All(men, m => Assert.Equal(PersonJob.ToEat, m.Job));
        Assert.False(farm.State.IsBeingFed(1, men[0].Group));
    }

    [Fact]
    public void TheSameCommandsGiveTheSameSum()
    {
        List<ulong> Play()
        {
            var farm = new Farm();
            Table(farm, 4, 10);
            var men = Rakes(farm, 4, mood: 45);
            var sums = new List<ulong>();
            for (int i = 0; i < 600; i++)
            {
                if (i % 90 == 10) farm.Command(CommandType.FeedGroup, men[0].Group);
                else if (i % 90 == 50) farm.Command(CommandType.CancelFeeding, men[0].Group);
                else farm.Run(1);
                sums.Add(farm.State.Hash());
            }
            return sums;
        }
        Assert.Equal(Play(), Play());
    }

    [Fact]
    public void WhoWasSentIsInTheHash()
    {
        var farm = new Farm(start: new TilePoint(5, 5));
        var sums = Enum.GetValues<MealTrip>().Select(trip =>
        {
            farm.State.People[0].MealTrip = trip;
            return farm.State.Hash();
        }).ToList();
        Assert.Equal(sums.Count, sums.Distinct().Count());
    }
}
