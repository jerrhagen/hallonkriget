using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Handbook;

namespace Hallonkriget.Sim.Tests.Handbook;

/// <summary>Kedjorna och sambanden: att varje streck är en rad i ett recept, och att inget fattas.</summary>
public class ChainTests
{
    private static readonly GameData Data = TestData.Game;

    /// <summary>Alla kedjor som spelet och häftet kan visa.</summary>
    private static IEnumerable<Chain> All()
    {
        foreach (var c in BookTests.Book.Chains) yield return c;
        foreach (var f in new[] { Faction.Torpet, Faction.Storgarden })
        {
            foreach (var g in Data.Goods) if (BookTests.Book.ChainFor(g.Index, f) is { } c) yield return c;
            foreach (var u in Data.Units) if (u.AllowedFor(f) && BookTests.Book.ChainFor(u, f) is { } c) yield return c;
        }
    }

    [Fact]
    public void EveryArrowIsALineInARecipe()
    {
        Assert.All(All(), chain =>
        {
            foreach (var e in chain.Edges)
            {
                Assert.Contains(chain.Nodes[e.From].Recipe.Out, a => a.Good == e.Good);
                if (chain.Nodes[e.To].Good >= 0) Assert.Contains(chain.Nodes[e.To].Recipe.In, a => a == new GoodAmount(e.Good, e.Count));
                Assert.Contains(chain.Nodes[e.From].Recipe, chain.Nodes[e.From].House.Recipes);
                Assert.True(Links.Allowed(chain.Nodes[e.From].House.Faction, chain.Faction));
            }
        });
    }

    [Fact]
    public void NothingARecipeNeedsIsMissing()
    {
        Assert.All(All(), chain => Assert.All(chain.Nodes, n =>
            Assert.Equal(n.Recipe.In.Select(a => a.Good).Order(), chain.Edges.Where(e => e.To == n.Id).Select(e => e.Good).Order())));
    }

    [Fact]
    public void HousesStandInStepsWithoutOverlapping()
    {
        Assert.All(All(), chain =>
        {
            Assert.Single(chain.Nodes, n => n.Layer == 0);
            var places = chain.Nodes.Select(n => (n.Layer, n.Row)).ToList();
            foreach (var e in chain.Edges)
            {
                Assert.True(chain.Nodes[e.From].Layer > chain.Nodes[e.To].Layer);
                Assert.Equal(chain.Nodes[e.From].Layer - chain.Nodes[e.To].Layer - 1, e.Rows.Length);
                for (int i = 0; i < e.Rows.Length; i++) places.Add((chain.Nodes[e.From].Layer - 1 - i, e.Rows[i]));
            }
            Assert.Equal(places.Count, places.Distinct().Count());
            foreach (var step in places.GroupBy(p => p.Layer))
            {
                var rows = step.Select(p => p.Row).Order().ToList();
                for (int i = 1; i < rows.Count; i++) Assert.True(rows[i] - rows[i - 1] >= 2);
                Assert.InRange(rows[^1], rows[0], 2 * chain.Rows - 1);
            }
            Assert.Equal(chain.Layers - 1, chain.Nodes.Max(n => n.Layer));
        });
    }

    [Fact]
    public void BreadComesFromTheField()
    {
        var chain = BookTests.Book.ChainFor(Data.GoodIndex("knackebrod"), Faction.Torpet)!;
        var steps = chain.Nodes.GroupBy(n => n.Layer).OrderByDescending(g => g.Key).Select(g => string.Join("+", g.OrderBy(n => n.House.Id).Select(n => n.House.Id)));
        Assert.Equal("akern+skogshuggarkojan > brunnen+kvarnen+vedboden > bagarstugan", string.Join(" > ", steps));
    }

    /// <summary>Kaffet köps för ved när handboken säger det, och på Storgården kommer det annars från mjölkpallen.</summary>
    [Fact]
    public void CoffeeCanBeBoughtOrComeWithTheMilk()
    {
        int coffee = Data.GoodIndex("kaffe");
        var bought = BookTests.Book.Chains.Single(c => c.Id == "kaffet");
        var milk = BookTests.Book.Chains.Single(c => c.Id == "mjolkkaffet");
        Assert.Equal("lanthandeln", bought.Nodes.Single(n => n.Layer == 0).House.Id);
        Assert.Contains(bought.Nodes, n => n.House.Id == "vedboden");
        Assert.Equal("mjolkpallen", milk.Nodes.Single(n => n.Layer == 0).House.Id);
        Assert.All(new[] { bought, milk }, c => Assert.Equal(coffee, c.Good));
        Assert.Null(ChainBuilder.ForGood(Data, Data.GoodIndex("bensin"), Faction.Torpet));
    }

    [Fact]
    public void EveryGoodComesFromSomewhereAndGoesSomewhere()
    {
        Assert.All(Data.Goods, g =>
        {
            Assert.NotEmpty(Links.Sources(Data, g.Index, null));
            Assert.NotEmpty(Links.Uses(Data, g.Index, null));
        });
    }

    [Fact]
    public void ALanceIsOfNoUseOnTorpet()
    {
        int lance = Data.GoodIndex("tralans");
        Assert.False(Links.IsUseful(Data, lance, Faction.Torpet));
        Assert.True(Links.IsUseful(Data, lance, Faction.Storgarden));
        Assert.DoesNotContain(Links.Recipes(Data, Data.Building("snickarboden"), Faction.Torpet), r => r.Out[0].Good == lance);
    }

    /// <summary>Tabellen över vad som slår vad räknar som striden gör: anfall minus försvar, minst ett.</summary>
    [Fact]
    public void StrikesAreCountedAsInCombat()
    {
        UnitDef a = new() { Attack = 4, Mood = 60, Defence = 1 }, b = new() { Attack = 7, Mood = 90, Defence = 4 }, server = new() { Mood = 60 };
        Assert.Equal(90, Links.StrikesToBeat(a, b));
        Assert.Equal(10, Links.StrikesToBeat(b, a));
        Assert.Equal(0, Links.StrikesToBeat(server, a));
        Assert.Equal(1, Links.StrikesToBeat(new UnitDef { Attack = 15, HitOneIn = 3 }, b));
        var hero = new UnitDef { Attack = 15, HitOneIn = 3, HeroHit = 30, Mood = 120, Hero = true }; // bara den andra gubben tål mer än en träff
        Assert.Equal((4, 1), (Links.StrikesToBeat(hero, hero), Links.StrikesToBeat(hero, b)));
        Assert.Equal(6, Links.StrikesToBeat(b, a, 60)); // den som är trött har mindre kvar: 36 av 60
    }
}
