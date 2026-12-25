using Hallonkriget.Game.Audio;

namespace Hallonkriget.Sim.Tests.Audio;

/// <summary>Ordningen på den lugna musiken: samma slinga ska inte komma tillbaka hela tiden i en lång match.</summary>
public class TuneOrderTests
{
    private static string TuneOf(string track) => track.Split('_')[0];

    [Fact]
    public void TheWalkingTuneComesFirstAsItAlwaysHas()
    {
        for (int seed = 0; seed < 20; seed++) Assert.Equal("garden", new TuneOrder(new Random(seed)).Next(army: false, night: false));
    }

    [Fact]
    public void AllFifteenAreHeardBeforeAnyOfThemReturns()
    {
        for (int seed = 0; seed < 50; seed++)
        {
            var order = new TuneOrder(new Random(seed));
            var heard = Enumerable.Range(0, 15).Select(_ => order.Next(false, false)).ToList();
            Assert.Equal(15, heard.Distinct().Count());
            // Och samma melodi kommer aldrig två gånger i rad, vad den än har på sig.
            Assert.All(heard.Zip(heard.Skip(1)), p => Assert.NotEqual(TuneOf(p.First), TuneOf(p.Second)));
        }
    }

    [Fact]
    public void TheNightHasItsOwnTunes()
    {
        var order = new TuneOrder(new Random(1));
        string last = order.Next(false, false);
        for (int i = 0; i < 200; i++)
        {
            bool night = i % 7 > 4;
            string next = order.Next(army: false, night);
            Assert.Equal(night, next.EndsWith("_natt"));
            Assert.NotEqual(TuneOf(last), TuneOf(next));
            last = next;
        }
        var nights = Enumerable.Range(0, 4).Select(_ => order.Next(false, true)).ToList();
        Assert.Equal(TuneOrder.Tunes.Count(t => t.Night is not null), nights.Distinct().Count());
    }

    [Fact]
    public void WithAnArmyTheMarchIsOneOfFour()
    {
        var order = new TuneOrder(new Random(2));
        Assert.Equal(TuneOrder.March, order.Gather());
        var heard = Enumerable.Range(0, 40).Select(_ => order.Next(army: true, night: false)).ToList();
        Assert.Equal(10, heard.Count(t => t == TuneOrder.March));
        Assert.NotEqual(TuneOrder.March, heard[0]);
        // Aldrig på natten.
        Assert.DoesNotContain(TuneOrder.March, Enumerable.Range(0, 40).Select(_ => order.Next(army: true, night: true)));
    }

    [Theory]
    [InlineData(12, false), InlineData(20, false), InlineData(21, true), InlineData(23.9f, true), InlineData(0, true), InlineData(2, true), InlineData(3, false)]
    public void ItIsNightFromDuskUntilTheSmallHours(float hour, bool night) => Assert.Equal(night, TuneOrder.IsNight(hour));
}
