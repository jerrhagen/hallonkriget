using Hallonkriget.Game.Ui;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Sim.Tests.Diary;

/// <summary>Personens sida: namnen och det som sägs om var och en (game/Ui/PersonNames.cs och PersonTexts.cs).</summary>
public class PersonTextTests
{
    private static readonly PersonNames Names = PersonNames.Parse(TestData.Read("namn.json"));

    [Fact]
    public void EveryoneHasANameOfTheirOwnATradeAndSomethingToDoThroughAWholeMatch()
    {
        var s = GameState.NewMatch(MatchSetup.OnMap(1958, TestData.Map("grannarna"), TestData.Game,
            new PlayerSetup(Faction.Torpet, true), new PlayerSetup(Faction.Storgarden, true)));
        var called = new Dictionary<int, string>();
        var maids = new HashSet<int>();
        var heard = new HashSet<string>();
        var none = Array.Empty<Command>();
        while (s.TickCount < 70 * 600 && s.Winner < 0)
        {
            s.Tick(none);
            if (s.TickCount % 37 != 0) continue;
            foreach (var p in s.People)
            {
                string doing = PersonTexts.Doing(s, p);
                Assert.True(doing.EndsWith('.') && char.IsUpper(doing[0]) && !doing.Contains("  "), doing);
                Assert.NotEqual("", PersonTexts.Trade(s, p));
                heard.Add(doing);
                // Den som blir soldat byter syssla men inte namn. Husbonden är husbonde från början. Kaffepigan på
                // Storgården tar brickan efter en av pojkarna i familjen, så länge hon bär den.
                string name = Names.Of(s, p), before = called.GetValueOrDefault(p.Id, name);
                if (p.Unit >= 0 && s.Data.Units[p.Unit].Server && p.Owner == 1) maids.Add(p.Id);
                Assert.Equal(before.Split(' ')[^1], name.Split(' ')[^1]);
                if (!maids.Contains(p.Id)) Assert.Equal(before, name);
                called[p.Id] = name;
            }
            foreach (var farm in s.People.GroupBy(p => p.Owner))
                Assert.Empty(farm.GroupBy(p => Names.Of(s, p)).Where(g => g.Count() > 1).Select(g => g.Key));
        }
        Assert.Contains("Algot", called.Values);
        Assert.Contains("Holger", called.Values);
        // Minst så mycket hinner sägas i en match: bära, bygga, arbeta, äta och slåss.
        foreach (string word in new[] { "Bär ", "Bygger ", "Arbetar i ", "Går till kafferepet", "Sitter vid kafferepet", "Är i fält", "Trampar upp", "Ledig." })
            Assert.Contains(heard, h => h.StartsWith(word));
        Assert.DoesNotContain(heard, h => h is "Är ute och bär." or "Arbetar." or "Arbetar ute." or "Går ut och arbetar.");
    }

    /// <summary>Med fyra gårdar blir det över sexhundra personer, och då räckte förleden inte.</summary>
    [Fact]
    public void NobodySharesANameOnTheirFarmInAMatchWithFourFarms()
    {
        var s = GameState.NewMatch(MatchSetup.OnMap(3, TestData.Map("hallonbacken"), TestData.Game,
            Enumerable.Range(0, 4).Select(i => new PlayerSetup(i % 2 == 0 ? Faction.Torpet : Faction.Storgarden, true)).ToArray()));
        var none = Array.Empty<Command>();
        while (s.TickCount < 70 * 600 && s.Winner < 0)
        {
            s.Tick(none);
            if (s.TickCount % 600 != 0) continue;
            foreach (var farm in s.People.GroupBy(p => p.Owner))
                Assert.Empty(farm.GroupBy(p => Names.Of(s, p)).Where(g => g.Count() > 1).Select(g => g.Key));
        }
    }

    [Fact]
    public void ASoldierIsCalledWhatTheCompanyIsCalledOnThatFarm()
    {
        var s = GameState.NewMatch(MatchSetup.OnMap(1958, TestData.Map("grannarna"), TestData.Game, new PlayerSetup(Faction.Torpet, true), new PlayerSetup(Faction.Storgarden, true)));
        var soldier = s.People.First(p => p.Owner == 0 && p.Unit >= 0);
        Assert.Equal("Husbonde på Torpet", PersonTexts.Trade(s, soldier));
        soldier.Unit = s.Data.Unit("rafsbrigaden").Index;
        Assert.Equal("Krattkompaniet", PersonTexts.Trade(s, soldier));
    }

    [Fact]
    public void NobodySharesABedAndTheOneWithoutHasNone()
    {
        var farm = new Farm(start: new TilePoint(8, 8));
        var s = farm.State;
        int beds = s.Beds(0);
        for (int i = s.Population(0); i < beds + 2; i++) s.SpawnPerson(0, PersonRole.Carrier, farm.Home.Entrance);
        var sleepers = s.People.Where(p => p.Owner == 0 && PersonTexts.SleepsInBed(s, p)).ToList();
        Assert.Equal(s.Population(0), sleepers.Count);
        Assert.Equal(2, sleepers.Count(p => PersonTexts.Home(s, p) is null));
        // En bod till, och de två flyttar in på loftet.
        var shed = farm.PlaceDone("boden", farm.Home.Origin.X + 6, farm.Home.Origin.Y);
        Assert.Equal(2, sleepers.Count(p => PersonTexts.Home(s, p) == shed));
        Assert.DoesNotContain(sleepers, p => PersonTexts.Home(s, p) is null);
    }

    [Fact]
    public void TheCarrierSaysWhatAndWhere()
    {
        var farm = new Farm(start: new TilePoint(8, 8));
        var s = farm.State;
        farm.Place("boden", farm.Home.Origin.X + 6, farm.Home.Origin.Y + 1);
        var said = new List<string>();
        for (int i = 0; i < 1200; i++)
        {
            farm.Run(1);
            said.AddRange(s.People.Where(p => p.Role == PersonRole.Carrier && p.Owner == 0).Select(p => PersonTexts.Doing(s, p)));
        }
        Assert.Contains("Går till stugan efter brädor, som ska till bygget av boden.", said);
        Assert.Contains("Bär brädor från stugan till bygget av boden.", said);
    }

    [Fact]
    public void HungerIsToldInMinutes()
    {
        var farm = new Farm(start: new TilePoint(8, 8));
        var p = farm.State.People.First(q => q.Owner == 0 && q.Role == PersonRole.Carrier);
        p.Mood = 100;
        // 70 steg à 12 sekunder ner till 30.
        Assert.Equal(15, PersonTexts.MinutesToHunger(farm.State, p));
        p.Mood = 31;
        Assert.Equal(1, PersonTexts.MinutesToHunger(farm.State, p));
        p.Mood = 30;
        Assert.Equal(0, PersonTexts.MinutesToHunger(farm.State, p));
    }
}
