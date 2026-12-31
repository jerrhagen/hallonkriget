using Hallonkriget.Sim.Advice;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Campaign;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Sim.Tests;

/// <summary>Snabbstart: gården som står färdig från första sekunden (data/snabbstart.json).</summary>
public class QuickStartTests
{
    public static readonly TheoryData<string> Maps = new() { "grannarna", "slatten", "myrbacken", "skogstjarnen", "hallonbacken" };

    /// <summary>En snabbstartad match med alla startplatser. first: lägret på den första platsen, sedan varannan.</summary>
    private static GameState Quick(string id, Faction first = Faction.Torpet, bool computer = false, ulong seed = 5, MatchStart start = MatchStart.Quick)
    {
        var map = TestData.Map(id);
        var players = map.Starts.Select((_, i) => new PlayerSetup((Faction)(((int)first + i) % 2), computer)).ToArray();
        return GameState.NewMatch(MatchSetup.OnMap(seed, map, TestData.Game, players) with { Start = start });
    }

    private static QuickStartDef Def(Faction faction) => TestData.Game.QuickStartFor(faction)!;

    /// <summary>Alla hus får plats på alla kartor, för båda lägren, vare sig en människa eller datorn spelar.</summary>
    [Theory, MemberData(nameof(Maps))]
    public void EveryHouseStandsFinishedOnEveryMap(string id)
    {
        foreach (var first in new[] { Faction.Torpet, Faction.Storgarden })
        foreach (bool computer in new[] { false, true })
        {
            var s = Quick(id, first, computer);
            foreach (var player in s.Players)
            {
                var wanted = Def(player.Faction).Houses.Select(h => h.Building).OrderBy(b => b);
                var stands = s.Buildings.Where(b => b.Owner == player.Id && b.Def.Buildable).ToList();
                Assert.Equal(wanted, stands.Select(b => b.Def.Index).OrderBy(b => b));
                Assert.All(stands, b => Assert.Equal(BuildingStage.Done, b.Stage));
            }
        }
    }

    [Fact]
    public void TheWorkersAreInPlaceAndTheStocksAreFilled()
    {
        var s = Quick("grannarna");
        foreach (var b in s.Buildings.Where(b => b.Def.Buildable))
        {
            var house = Def(s.Players[b.Owner].Faction).Houses.First(h => h.Building == b.Def.Index);
            foreach (var a in house.Stock) Assert.True(b.OutputCount(a.Good) <= a.Count);
        }
        foreach (var player in s.Players)
        {
            var def = Def(player.Faction);
            var home = s.Buildings.First(b => b.Owner == player.Id);
            foreach (var a in def.Stock) Assert.Equal(a.Count, home.OutputCount(a.Good));
            Assert.True(s.Stored(player.Id, s.Data.GoodIndex("kaffe")) >= 10);
            Assert.True(s.Stored(player.Id, s.Data.GoodIndex("verktyg")) >= 10);
        }
        // Alla är hemma i sina hus genast, utom de som ska ut på marken.
        for (int i = 0; i < 20; i++) s.Tick(Array.Empty<Command>());
        Assert.All(s.Buildings.Where(b => b.Def.Worker is not null), b => Assert.True(b.WorkerId >= 0, $"{b.Def.Id} saknar arbetare"));
        // Fler bärare än i en vanlig match, och en säng till var och en och till dem som ska utbildas.
        var normal = Quick("grannarna", start: MatchStart.Normal);
        Assert.All(s.Players, p => Assert.True(Carriers(s, p.Id) > Carriers(normal, p.Id)));
        Assert.All(s.Players, p => Assert.True(s.Population(p.Id) + 5 <= s.Beds(p.Id), $"{s.Population(p.Id)} av {s.Beds(p.Id)} sängar"));
    }

    private static int Carriers(GameState s, int player) => s.People.Count(p => p.Owner == player && p.Role == PersonRole.Carrier);

    [Fact]
    public void EveryDoorHasATroddenPathHome()
    {
        var s = Quick("grannarna");
        foreach (var b in s.Buildings.Where(b => b.Def.Buildable))
        {
            Assert.True(s.Map.IsTrodden(b.Entrance) || s.Map.TerrainAt(b.Entrance) != Terrain.Clearing, $"{b.Def.Id} har ingen stig vid dörren");
        }
        // En stig går inte att lägga på ängen eller i skogen, så några få hus har ett glapp på vägen hem.
        var houses = s.Buildings.Where(b => b.Def.Buildable && !b.Def.IsStorage).ToList();
        Assert.True(houses.Count(b => Sim.Advice.Roads.Reaches(s, b)) * 4 >= houses.Count * 3);
        Assert.DoesNotContain(s.Map.AllTiles(), p => s.Map.PathAt(p) == PathState.Planned);
    }

    /// <summary>På en speglad karta är gårdarna varandras spegelbilder. En människas gård har ingen egen smak.</summary>
    [Theory, InlineData(Faction.Torpet), InlineData(Faction.Storgarden)]
    public void TheFarmsAreMirrorImages(Faction faction)
    {
        var s = GameState.NewMatch(MatchSetup.OnMap(5, Ai.MirroredComputerTests.Mirrored(), TestData.Game, (faction, false), (faction, false)) with { Start = MatchStart.Quick });
        var west = s.Buildings.Where(b => b.Owner == 0).ToList();
        var east = s.Buildings.Where(b => b.Owner == 1).ToList();
        Assert.Equal(west.Select(b => b.Def), east.Select(b => b.Def));
        // Dörrarna ligger till höger om mitten på båda sidor. Stigarna från dem är därför inte exakt speglade, och något
        // hus kan hamna en ruta fel för att inte stå på en stig.
        int alike = west.Zip(east).Count(x => x.First.Origin.Y == x.Second.Origin.Y
            && x.First.Origin.X == s.MapWidth - x.Second.Origin.X - x.Second.Def.Width - x.Second.Def.FieldWidth);
        Assert.True(alike >= west.Count - 3, $"{alike} av {west.Count} hus står spegelvänt");
    }

    /// <summary>Datorn bygger vidare därifrån: det som redan står räknas av mot byggordningen.</summary>
    [Fact]
    public void TheComputerDoesNotBuildWhatAlreadyStands()
    {
        var s = Quick("grannarna", computer: true);
        int before = s.Buildings.Count;
        while (s.Buildings.Count < before + 6) s.Tick(Array.Empty<Command>());
        var steps = TestData.Game.Computer!.Steps;
        foreach (var player in s.Players)
        {
            // Husen av varje slag är aldrig fler än stegen som datorn har kommit till, frånsett boden som ger sängar.
            foreach (var group in s.Buildings.Where(b => b.Owner == player.Id && b.Def.Buildable && b.Def.Id != "boden").GroupBy(b => b.Def.Index))
            {
                int planned = steps.Take(s.Computer(player.Id)!.NextStep).Count(x => x.Building == group.Key);
                int given = Def(player.Faction).Houses.Count(h => h.Building == group.Key);
                Assert.True(group.Count() <= Math.Max(planned, given), $"{TestData.Game.Buildings[group.Key].Id}: {group.Count()}, planerat {planned}");
            }
            Assert.True(s.Computer(player.Id)!.NextStep > 15);
        }
    }

    /// <summary>
    /// Storgårdens gäss ligger i boden från början. De går fem och fem, så de fyra väntar på den första ungen ur hagen. Med fem i boden
    /// stod Vita divisionen klar med logen, och då vann Torpet bara 35 av hundra.
    /// </summary>
    [Fact]
    public void TheGeeseInTheStoreBecomeSoldiers()
    {
        var s = Quick("grannarna", computer: true);
        int farm = s.Players.Single(p => p.Faction == Faction.Storgarden).Id, geese = s.Data.Unit("gasskvadronen").Index;
        int waiting = Def(Faction.Storgarden).Houses.SelectMany(h => h.Stock).Where(a => a.Good == s.Data.GoodIndex("gas")).Sum(a => a.Count);
        Assert.InRange(waiting, 1, s.Data.Units[geese].Squad - 1);
        while (s.Players[farm].Equipped[geese] < waiting && s.TickCount < 25 * 60 * GameState.TicksPerSecond) s.Tick(Array.Empty<Command>());
        Assert.True(s.Players[farm].Equipped[geese] >= waiting, $"{s.Players[farm].Equipped[geese]} gäss har rustat efter tjugofem minuter");
    }

    [Fact]
    public void ANormalMatchOnlyHasTheFirstHouses()
    {
        var s = Quick("grannarna", start: MatchStart.Normal);
        Assert.Equal(2 + TestData.Game.StartFor(Faction.Torpet)!.Houses.Length + TestData.Game.StartFor(Faction.Storgarden)!.Houses.Length, s.Buildings.Count);
        Assert.Equal(MatchStart.Normal, MatchSetup.OnMap(1, TestData.Map("grannarna"), TestData.Game, (Faction.Torpet, false)).Start);
    }

    /// <summary>Valet följer med i reprisen, som också är sparfilen och det som skickas till de andra i ett nätspel.</summary>
    [Fact]
    public void TheChoiceIsPartOfTheReplay()
    {
        var setup = MatchSetup.OnMap(9, TestData.Map("grannarna"), TestData.Game, (Faction.Torpet, true), (Faction.Storgarden, true)) with { Start = MatchStart.Quick };
        var replay = Sim.Replay.Replay.For(setup);
        var state = GameState.NewMatch(setup);
        for (int i = 0; i < 1500; i++)
        {
            replay.Record(state.TickCount, Array.Empty<Command>());
            state.Tick(Array.Empty<Command>());
            replay.AfterTick(state);
        }
        var loaded = Sim.Replay.Replay.FromBytes(replay.ToBytes());
        Assert.Equal(MatchStart.Quick, loaded.Start);
        Assert.Equal(state.Hash(), loaded.Play(TestData.Game).Hash());
    }

    /// <summary>Rådgivaren ber inte om det som redan står, och har något att säga om det som inte gör det.</summary>
    [Theory, InlineData(Faction.Torpet), InlineData(Faction.Storgarden)]
    public void TheAdviceFitsTheFarm(Faction faction)
    {
        var s = Quick("grannarna", faction);
        var file = TestData.Read("radgivare.json");
        var lessons = Lesson.ParseMatch(file, faction, TestData.Game, MatchStart.Quick);
        var normal = Lesson.ParseMatch(file, faction, TestData.Game);
        Assert.True(lessons.Length < normal.Length);
        foreach (var l in lessons)
        {
            Assert.False(l.IsFollowed(s, 0), $"redan gjort från början: {l.Text}");
            foreach (var c in l.Until.Where(c => c.Kind is ConditionKind.Placed or ConditionKind.Profession)) Assert.False(s.Meets(0, c), l.Text);
        }
        var advisor = new Advisor(AdvisorLines.Parse(file, faction), 0) { Lessons = lessons };
        var said = new List<Remark>();
        for (int i = 0; i < 5 * 600; i++)
        {
            s.Tick(Array.Empty<Command>());
            if (advisor.Update(s) is { } r) said.Add(r);
        }
        Assert.Equal(lessons[0].Text, said[0].Text);
        Assert.Contains(said, r => r.Text.Contains("Logen"));
        Assert.DoesNotContain(said, r => r.Warning is not null);
        Assert.Equal(MatchStart.Quick, s.Start);
    }

    /// <summary>Ingen blir hungrig samtidigt som alla andra, och ingen svälter den första kvarten.</summary>
    [Fact]
    public void ThePeopleAreFedTheFirstQuarter()
    {
        var s = Quick("grannarna", computer: true);
        for (int i = 0; i < 15 * 600; i++) s.Tick(Array.Empty<Command>());
        // Vakterna från start slåss vid snåret, och de som ger upp där är inte hungriga.
        Assert.All(s.Players, p => Assert.Equal(0, p.GaveUp - p.SoldiersLost));
        Assert.All(s.Players, p => Assert.True(p.Produced[s.Data.GoodIndex("knackebrod")] > 0));
    }
}
