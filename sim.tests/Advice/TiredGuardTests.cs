using Hallonkriget.Sim.Advice;
using Hallonkriget.Sim.Ai;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.Military;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Sim.Tests.Advice;

/// <summary>
/// Nionde speltestet: vakten vid hallonsnåret stod kvar tills den var trött, grannen kom med utvilat folk, och tio man gick hem mot en.
/// Datorn byter av sin vakt, och nu säger rådgivaren till spelaren när det är dags.
/// </summary>
public class TiredGuardTests
{
    private static readonly TilePoint AtThicket = new(46, 19), Beside = new(50, 21);
    private readonly Farm _farm = Farm.OnMap("grannarna", foe: Faction.Storgarden);
    private readonly Building _table;

    public TiredGuardTests()
    {
        // Kafferepet hemma, för långt bort för att vakten ska gå dit av sig själv.
        _table = Table(near: false);
    }

    private GameState State => _farm.State;

    private Building Table(bool near)
    {
        var def = _farm.Data.Building("kafferepet");
        int Away(TilePoint t) => Math.Max(Math.Abs(t.X - AtThicket.X), Math.Abs(t.Y - AtThicket.Y));
        var home = State.Buildings.First(b => b.Owner == 0).Entrance;
        var spot = State.Map.AllTiles().Where(t => State.CanPlace(0, def, t) && (near ? Away(t) is > 10 and < 20 : Away(t) > TiredGuard.TableReach + 3)).MinBy(t => GameState.Distance(t, home));
        var table = _farm.PlaceDone("kafferepet", spot.X, spot.Y);
        _farm.Put(table, "knackebrod", 10);
        return table;
    }

    private Group Squad(int men, int percent, TilePoint at, string unit = "rafsbrigaden")
    {
        var g = State.SpawnGroupForTest(0, _farm.Data.Unit(unit), men, at);
        SetMood(g, percent);
        return g;
    }

    private void SetMood(Group g, int percent)
    {
        foreach (var p in State.People) if (p.Group == g.Id) p.Mood = State.MaxMood(p) * percent / 100;
    }

    private TilePoint AtHome => new(_table.Entrance.X, _table.Entrance.Y + 3);

    private static Advisor New(Faction faction = Faction.Torpet) => new(AdvisorLines.Parse(TestData.Read("radgivare.json"), faction), 0) { Chatter = false };

    /// <summary>Humöret hålls som det är, så att bara tiden går.</summary>
    private List<Remark> Listen(Advisor advisor, int ticks)
    {
        var mood = State.People.ToDictionary(p => p.Id, p => p.Mood);
        var said = new List<Remark>();
        for (int i = 0; i < ticks; i++)
        {
            foreach (var p in State.People) if (mood.TryGetValue(p.Id, out int m)) p.Mood = m;
            _farm.Run(1);
            if (advisor.Update(State) is { } r && r.Warning == WarningKind.GuardTired) said.Add(r);
        }
        return said;
    }

    [Theory]
    [InlineData(Faction.Torpet)]
    [InlineData(Faction.Storgarden)]
    public void ItAsksForTheRestedOnesWhenThereAreAny(Faction faction)
    {
        Squad(8, TiredGuard.TiredPercent, AtThicket);
        var rested = Squad(6, 95, AtHome);
        var advisor = New(faction);
        var said = Listen(advisor, Advisor.Grace + 100);
        var remark = Assert.Single(said);
        Assert.InRange(remark.Tick, Advisor.Grace, Advisor.Grace + 100);
        Assert.Contains("sex man", remark.Text);
        Assert.Contains("skålen", remark.Text);
        Assert.Equal(new[] { rested.Id }, advisor.Guard!.Relief);
        // En gång till med andra ord, och sedan inte mer förrän läget har varit borta.
        said = Listen(advisor, 3 * Advisor.BubbleInterval);
        Assert.NotEqual(remark.Text, Assert.Single(said).Text);
        Assert.Contains("sex man", said[0].Text);
    }

    [Theory]
    [InlineData(Faction.Torpet)]
    [InlineData(Faction.Storgarden)]
    public void ItSaysHowToFeedThemWhenThereIsNoOneElse(Faction faction)
    {
        Squad(8, 50, AtThicket);
        Squad(2, 95, AtHome); // för få för att vara en avlösning
        var said = Listen(New(faction), Advisor.Grace + 2 * Advisor.BubbleInterval);
        Assert.Equal(2, said.Count);
        Assert.Contains("skålen", said[0].Text);
        Assert.Contains("en i taget", said[0].Text);
        Assert.Contains("kafferep intill", said[1].Text);
        Assert.All(said, r => Assert.DoesNotContain("{", r.Text));
    }

    [Fact]
    public void ARestedGuardIsLeftAlone()
    {
        Squad(8, TiredGuard.TiredPercent + 5, AtThicket);
        Squad(6, 95, AtHome);
        Assert.Null(TiredGuard.Of(State, 0));
    }

    /// <summary>Tre trötta bland åtta pigga är ingen trött vakt.</summary>
    [Fact]
    public void AFewTiredOnesAmongTheRestAreNotTheGuard()
    {
        var few = Squad(3, 30, AtThicket);
        var most = Squad(8, 90, Beside);
        Assert.Null(TiredGuard.Of(State, 0));
        SetMood(most, 50);
        Assert.Equal(new[] { few.Id, most.Id }, TiredGuard.Of(State, 0)!.Tired);
    }

    [Fact]
    public void ThoseWhoAreAlreadyEatingNeedNoAdvice()
    {
        var guard = Squad(8, 50, AtThicket);
        Assert.NotNull(TiredGuard.Of(State, 0));
        _farm.Command(CommandType.FeedGroup, guard.Id);
        Assert.Null(TiredGuard.Of(State, 0));
        _farm.Run(50);
        Assert.Contains(State.People, p => p.Group == guard.Id && p.Job == PersonJob.ToEat);
        Assert.Null(TiredGuard.Of(State, 0));
    }

    /// <summary>En grupp i taget: medan den första äter gäller rådet den som står kvar.</summary>
    [Fact]
    public void WhenOneGroupEatsTheOtherIsStillTired()
    {
        var first = Squad(6, 50, AtThicket);
        var second = Squad(6, 50, Beside);
        _farm.Command(CommandType.FeedGroup, first.Id);
        Assert.Equal(new[] { second.Id }, TiredGuard.Of(State, 0)!.Tired);
    }

    /// <summary>Den låtsade nybörjaren gör som rådet säger och matar en grupp i taget, men tömmer aldrig snåret.</summary>
    [Fact]
    public void TheNewcomerFeedsTheGuardButNeverMoreThanHalf()
    {
        var guard = new[] { Squad(5, 60, AtThicket), Squad(5, 60, Beside), Squad(5, 60, new TilePoint(46, 23)) };
        var newcomer = new AdvicePlayer(_farm.Data, TestData.Read("radgivare.json"), Faction.Torpet, 0);
        var fed = new List<int>();
        for (int i = 0; i < 2 * Advisor.Grace; i++)
        {
            var orders = newcomer.Next(State).ToArray();
            fed.AddRange(orders.Where(c => c.Type == CommandType.FeedGroup).Select(c => c.A));
            State.Tick(orders);
        }
        Assert.Contains(Assert.Single(fed), guard.Select(g => g.Id));
    }

    /// <summary>Det som sägs ska stämma: med ett kafferep intill går vakten dit av sig själv, hälften i taget.</summary>
    [Fact]
    public void WithATableCloseByTheyTakeTurnsOnTheirOwn()
    {
        var near = Table(near: true);
        var guard = Squad(8, 55, AtThicket);
        Assert.Null(TiredGuard.Of(State, 0));
        int most = 0;
        for (int i = 0; i < 1200; i++)
        {
            _farm.Run(1);
            most = Math.Max(most, State.People.Count(p => p.Group == guard.Id && p.Job is PersonJob.ToEat or PersonJob.Eating));
        }
        Assert.InRange(most, 1, 4);
        Assert.True(near.InputCount(_farm.G("knackebrod")) < 10, "de åt vid kafferepet intill");
    }

    [Fact]
    public void WithNeitherFoodNorReliefThereIsNothingToSay()
    {
        while (_table.TakeInput(_farm.G("knackebrod"))) { }
        Squad(8, 50, AtThicket);
        Assert.Null(TiredGuard.Of(State, 0));
        Squad(6, 95, AtHome);
        Assert.Equal(6, TiredGuard.Of(State, 0)!.Rested);
    }

    /// <summary>I ett uppdrag, och när bara bodarna gäller, finns det ingen vakt att byta av.</summary>
    [Fact]
    public void WithoutTheThicketVictoryNoOneGuardsIt()
    {
        var s = GameState.NewMatch(MatchSetup.OnMap(3, TestData.Map("grannarna"), TestData.Game, (Faction.Torpet, false), (Faction.Storgarden, false)) with { Victory = VictoryRule.StoresOnly });
        s.SpawnGroupForTest(0, TestData.Game.Unit("rafsbrigaden"), 8, AtThicket);
        foreach (var p in s.People) p.Mood = 10;
        Assert.Null(TiredGuard.Of(s, 0));
    }

    /// <summary>Grannens trötta vakt är inget att säga till om, och kaffepysslingen är ingen avlösning.</summary>
    [Fact]
    public void OnlyOurOwnSoldiersCount()
    {
        var theirs = State.SpawnGroupForTest(1, _farm.Data.Unit("rafsbrigaden"), 8, AtThicket);
        SetMood(theirs, 40);
        Assert.Null(TiredGuard.Of(State, 0));
        Squad(8, 50, Beside);
        for (int i = 0; i < 6; i++) Squad(1, 100, AtHome, "kaffedrangen");
        Assert.Equal(0, TiredGuard.Of(State, 0)!.Rested);
    }
}
