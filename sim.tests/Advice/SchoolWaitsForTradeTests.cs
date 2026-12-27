using Hallonkriget.Sim.Advice;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Map;

namespace Hallonkriget.Sim.Tests.Advice;

/// <summary>
/// Nionde speltestet: tre i Lillstugan väntade på verktyg i över fyra minuter. Lanthandeln var ställd på verktyg mot ved, men lämnade
/// den sista veden åt Bagarstugan, och ingen sade något. Rådgivaren trodde att verktygen var på väg så fort bytet var valt.
/// </summary>
public class SchoolWaitsForTradeTests
{
    private const int LongEnough = Advisor.TradePatience + 600;

    private readonly Farm _farm = new(width: 60, height: 40, start: new TilePoint(5, 5));
    private readonly Building _school, _shop, _baker;

    public SchoolWaitsForTradeTests()
    {
        for (int x = 0; x < 60; x++) _farm.State.Map.SetTerrain(new TilePoint(x, 2), Terrain.Road);
        _farm.PlaceDone("boden", 40, 20);
        _school = _farm.PlaceDone("lillstugan", 20, 20);
        _shop = _farm.PlaceDone("lanthandeln", 30, 3);
        _baker = _farm.PlaceDone("bagarstugan", 20, 8);
        Assert.NotNull(_farm.State.StaffAtOnce(_shop));
        Assert.NotNull(_farm.State.StaffAtOnce(_baker));
        _farm.Command(CommandType.SelectRecipe, _shop.Id, Array.FindIndex(_shop.Def.Recipes, r => r.Out[0].Good == _farm.G("verktyg")));
        _farm.Command(CommandType.Train, _school.Id, _farm.Data.ProfessionIndex("bonde"));
    }

    /// <summary>Så här mycket ved ligger det på gården hela tiden, och inga verktyg. Kaffet räcker.</summary>
    private List<Remark> Run(Advisor advisor, int firewood, int ticks = LongEnough)
    {
        var said = new List<Remark>();
        for (int i = 0; i < ticks; i++)
        {
            foreach (var p in _farm.State.People) p.Mood = 100;
            foreach (var b in _farm.State.Buildings) while (b.TakeOutput(_farm.G("verktyg")) || b.TakeOutput(_farm.G("ved"))) { }
            if (firewood > 0) _farm.Home.CompleteAtOnce(new[] { new GoodAmount(_farm.G("ved"), firewood) });
            _farm.Run(1);
            if (advisor.Update(_farm.State) is { } r) said.Add(r);
        }
        return said;
    }

    private static Advisor New(Faction faction = Faction.Torpet) => new(AdvisorLines.Parse(TestData.Read("radgivare.json"), faction), 0) { Chatter = false };

    [Theory]
    [InlineData(Faction.Torpet)]
    [InlineData(Faction.Storgarden)]
    public void ItSaysWhatTheShopLacksAndWhoTakesIt(Faction faction)
    {
        var advisor = New(faction);
        var said = Run(advisor, _farm.State.LeftForOthers(_shop, _farm.G("ved")), LongEnough + Advisor.BubbleInterval).Where(r => r.Warning == WarningKind.TradeWaits).ToList();
        Assert.Equal(2, said.Count);
        Assert.NotEqual(said[0].Text, said[1].Text);
        foreach (var r in said)
        {
            Assert.Contains("verktyg", r.Text);
            Assert.Contains("ved", r.Text);
            Assert.Contains(_baker.Def.Name, r.Text);
            Assert.DoesNotContain("{", r.Text);
        }
        Assert.True(said[0].Tick >= Advisor.TradePatience, "vanlig väntan mellan två lass är inget att säga om");
        Assert.Equal(_baker.Id, advisor.SubjectOf(WarningKind.TradeWaits));
        Assert.DoesNotContain(advisor.Active, k => k == WarningKind.SchoolWaits);
    }

    [Fact]
    public void ItIsNotSaidTwiceInOtherWords()
    {
        // "Lanthandeln står still utan ved" är samma sak, och hjälper mindre.
        var said = Run(New(), 4, LongEnough + 2 * Advisor.BubbleInterval);
        Assert.DoesNotContain(said, r => r.Warning == WarningKind.HouseWaits && r.Text.Contains(_shop.Def.Name));
    }

    [Fact]
    public void NothingIsSaidWhenTheShopCanPay() => Assert.DoesNotContain(Run(New(), 12), r => r.Warning == WarningKind.TradeWaits);

    [Fact]
    public void NothingIsSaidWhenNobodyWaits()
    {
        _farm.Command(CommandType.CancelTraining, _school.Id);
        Assert.Empty(_school.TrainingQueue);
        Assert.DoesNotContain(Run(New(), 4), r => r.Warning == WarningKind.TradeWaits);
    }

    [Fact]
    public void LockingTheFirewoodHelpsAsItSays()
    {
        var advisor = New();
        Run(advisor, 4);
        Assert.Contains(WarningKind.TradeWaits, advisor.Active);
        _farm.Command(CommandType.BlockGood, _baker.Id, _farm.G("ved"), 1);
        Run(advisor, 4, 100);
        Assert.DoesNotContain(WarningKind.TradeWaits, advisor.Active);
    }

    [Fact]
    public void AShopThatIsClosedOnSundayIsNoNews()
    {
        int sunday = GameClock.At(6, 0) - _farm.State.ClockStart;
        while (_farm.State.TickCount < sunday) Run(New(), 12, 600);
        Assert.DoesNotContain(Run(New(), 4), r => r.Warning == WarningKind.TradeWaits);
    }
}
