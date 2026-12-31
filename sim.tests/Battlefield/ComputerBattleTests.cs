using System.Collections.Concurrent;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.Military;
using Hallonkriget.Sim.People;
using Hallonkriget.Sim.Tests.Stability;
using Xunit.Abstractions;

namespace Hallonkriget.Sim.Tests.Battlefield;

/// <summary>Datorn på ett slagfält: den låter den andra ställa upp, går sedan till anfall och slutar inte förrän slaget är avgjort.</summary>
[Collection(HeavyTests.Name)]
public class ComputerBattleTests(ITestOutputHelper output)
{
    private static readonly Command[] None = Array.Empty<Command>();

    private static GameState AgainstHuman(Difficulty level, ulong seed = 1, string map = "slagfaltet") => GameState.NewMatch(MatchSetup.OnMap(seed, TestData.Map(map), TestData.Game,
        new PlayerSetup(Faction.Torpet, false), new PlayerSetup(Faction.Storgarden, true, null, level)));

    private static bool IsAdvancing(GameState s, int player) => s.Computer(player)?.Battle is { Advancing: true };

    /// <summary>Minst en och en halv minut att ställa upp på, och ändå inte för länge: den som bara väntar blir anfallen.</summary>
    [Theory]
    [InlineData(Difficulty.Easy, 210, 270)]
    [InlineData(Difficulty.Normal, 160, 200)]
    [InlineData(Difficulty.Hard, 105, 135)]
    public void ItGivesTheOtherTimeToLineUpAndThenComes(Difficulty level, int from, int to)
    {
        for (ulong seed = 1; seed <= 4; seed++)
        {
            var s = AgainstHuman(level, seed);
            var before = s.People.ToDictionary(p => p.Id, p => p.Tile);
            List<Group> Off() => s.Groups.Where(g => g.Owner == 1 && !g.IsEmpty && g.Order != GroupOrder.Idle).ToList();
            while (Off().Count == 0)
            {
                Assert.All(s.People, p => Assert.Equal(before[p.Id], p.Tile));
                s.Tick(None);
                Assert.True(s.TickCount <= to * GameState.TicksPerSecond, $"Datorn står kvar efter {s.TickCount / GameState.TicksPerSecond} sekunder");
            }
            Assert.InRange(s.TickCount / GameState.TicksPerSecond, from, to);
            s.Tick(None);
            // Hela armén på en gång, och i samma marsch.
            var groups = s.Groups.Where(g => g.Owner == 1 && !g.IsEmpty).ToList();
            var off = Off();
            Assert.All(off, g => Assert.Equal(level == Difficulty.Hard ? GroupOrder.Move : GroupOrder.AttackGroup, g.Order));
            Assert.Single(off.Select(g => g.March).Distinct());
            Assert.Equal(groups.Count, off.Count);
        }
    }

    /// <summary>På svår stannar armén en bit från fienden, ordnar leden och går sedan till anfall, alla på en gång.</summary>
    [Fact]
    public void OnHardItLinesUpAgainBeforeItAttacks()
    {
        var s = AgainstHuman(Difficulty.Hard);
        while (s.Groups.All(g => g.Owner == 0 || g.Order == GroupOrder.Idle) && s.TickCount < 2700) s.Tick(None);
        // Berättarens varsel kommer när armén bryter upp, och räknar alla.
        var army = s.Groups.Where(g => g.Owner == 1 && !g.IsEmpty).ToList();
        Assert.All(army, g => Assert.True(s.IsApproaching(g, 0), $"{s.Data.Units[g.Unit].Id} vid {g.Anchor}"));
        while (!IsAdvancing(s, 1) && s.TickCount < 2700) s.Tick(None);
        Assert.InRange(s.TickCount, 1300, 2699);
        var foes = s.People.Where(p => p.Owner == 0).ToList();
        var own = s.People.Where(p => p.Owner == 1).ToList();
        Assert.InRange(own.Min(p => foes.Min(q => Math.Max(Math.Abs(p.Tile.X - q.Tile.X), Math.Abs(p.Tile.Y - q.Tile.Y)))), 15, 24);
        Assert.DoesNotContain(s.People, p => p.CombatTicks > 0);
        // Den som ändå blir anfallen på vägen slåss på en gång.
        Assert.Single(s.Groups.Where(g => g.Owner == 1 && !g.IsEmpty).Select(g => (g.Order, g.March)).Distinct());
    }

    /// <summary>Är det nära från början har svår ingenstans att marschera. Då står den en halv minut till och går sedan rakt på.</summary>
    [Fact]
    public void OnHardItStandsALittleLongerWhenTheEnemyIsNearFromTheStart()
    {
        for (ulong seed = 1; seed <= 4; seed++)
        {
            var s = AgainstHuman(Difficulty.Hard, seed, "stora_slaget");
            while (!IsAdvancing(s, 1) && s.TickCount < 1800)
            {
                Assert.All(s.Groups.Where(g => g.Owner == 1), g => Assert.Equal(GroupOrder.Idle, g.Order));
                s.Tick(None);
            }
            Assert.InRange(s.TickCount / GameState.TicksPerSecond, 135, 165);
        }
    }

    /// <summary>Det menyn säger om hur länge datorn står still stämmer på var karta och nivå, på en tiondel när.</summary>
    [Theory]
    [InlineData("slagfaltet", 240, 180, 120)]
    [InlineData("stora_slaget", 240, 180, 150)]
    public void TheMenuKnowsHowLongItStands(string mapId, int easy, int normal, int hard)
    {
        var map = TestData.Map(mapId);
        foreach (var (level, seconds) in new[] { (Difficulty.Easy, easy), (Difficulty.Normal, normal), (Difficulty.Hard, hard) })
        {
            Assert.Equal(seconds, GameState.BattleWaitTicks(level, map) / GameState.TicksPerSecond);
            var s = AgainstHuman(level, 3, mapId);
            while (s.TickCount < 3000 && s.Groups.All(g => g.Owner != 1 || g.Order == GroupOrder.Idle)) s.Tick(None);
            Assert.InRange(s.TickCount / GameState.TicksPerSecond, seconds * 9 / 10, seconds * 11 / 10 + 1);
        }
    }

    /// <summary>
    /// Den svårare datorn är inte sämre än den lättare, på något av fälten. Slagen är få, så gränsen är vid: mät med sim.cli dator 200 svar
    /// normal --karta=slagfaltet när datorn, arméerna eller striden ändras.
    /// </summary>
    [Theory]
    [InlineData("slagfaltet", Difficulty.Hard, Difficulty.Normal)]
    [InlineData("slagfaltet", Difficulty.Normal, Difficulty.Easy)]
    [InlineData("slagfaltet", Difficulty.Hard, Difficulty.Easy)]
    [InlineData("stora_slaget", Difficulty.Hard, Difficulty.Normal)]
    [InlineData("stora_slaget", Difficulty.Normal, Difficulty.Easy)]
    [InlineData("stora_slaget", Difficulty.Hard, Difficulty.Easy)]
    public void TheHarderOneIsNotTheWeaker(string mapId, Difficulty harder, Difficulty easier)
    {
        const int Battles = 48;
        var map = TestData.Map(mapId);
        int won = 0;
        Parallel.For(0, Battles, i =>
        {
            // Läger och plats turas om.
            byte better = (byte)(i % 2);
            var players = Enumerable.Range(0, 2).Select(k => new PlayerSetup((Faction)((k + i / 2) % 2), true, null, k == better ? harder : easier)).ToArray();
            var s = GameState.NewMatch(MatchSetup.OnMap((ulong)(300 + i), map, TestData.Game, players));
            while (s.Winner < 0 && s.TickCount < 20 * 600) s.Tick(None);
            if (s.Winner == better) Interlocked.Increment(ref won);
        });
        output.WriteLine($"{mapId}: {harder} vann {won} av {Battles} mot {easier}");
        Assert.InRange(won * 100 / Battles, 45, 100);
    }

    /// <summary>
    /// Den som bara skickar grupp efter grupp mot närmaste fiende ska oftast vinna på lätt. Mät med sim.cli slaget slagfaltet 200 latt
    /// --nyborjare=en när datorn, arméerna eller striden ändras.
    /// </summary>
    [Theory]
    [InlineData("slagfaltet")]
    [InlineData("stora_slaget")]
    public void ANewcomerCanWinOnEasy(string mapId)
    {
        const int Battles = 24;
        var map = TestData.Map(mapId);
        int won = 0;
        Parallel.For(0, Battles, i =>
        {
            byte me = (byte)(i / 2 % 2);
            var s = GameState.NewMatch(MatchSetup.OnMap((ulong)(900 + i), map, TestData.Game,
                Enumerable.Range(0, 2).Select(k => new PlayerSetup((Faction)((k + i) % 2), k != me, null, Difficulty.Easy)).ToArray()));
            while (s.Winner < 0 && s.TickCount < 20 * 600)
            {
                // Efter en minut, ett klick var femte sekund: en grupp som inget gör får den närmaste fienden.
                var g = s.TickCount >= 600 && s.TickCount % 50 == 0 ? s.Groups.FirstOrDefault(x => x.Owner == me && !x.IsEmpty && x.Order == GroupOrder.Idle) : null;
                var foe = g is null ? null : s.People.Where(p => p.Owner != me && p.Group >= 0 && p.Mood > 0)
                    .MinBy(p => Math.Max(Math.Abs(p.Tile.X - s.GroupCenter(g).X), Math.Abs(p.Tile.Y - s.GroupCenter(g).Y)));
                s.Tick(foe is null ? None : new[] { new Command(s.TickCount, me, CommandType.AttackGroup, g!.Id, foe.Group) });
            }
            if (s.Winner == me) Interlocked.Increment(ref won);
        });
        output.WriteLine($"{mapId}: nybörjaren vann {won} av {Battles} på lätt");
        Assert.InRange(won * 100 / Battles, 55, 100);
    }

    /// <summary>
    /// Den som skickar en grupp i taget från början, var tjugonde sekund, ska inte möta hela armén med den första. Förut vann den 43 slag av
    /// 100 som Torpet och 99 som Storgården på Slagfältet, och 36 och 28 på Stora slaget.
    /// </summary>
    [Theory]
    [InlineData("slagfaltet")]
    [InlineData("stora_slaget")]
    public void SendingOneGroupAtATimeWorksOnEasyForBothCamps(string mapId)
    {
        const int Battles = 24;
        var map = TestData.Map(mapId);
        var won = new int[2];
        Parallel.For(0, Battles, i =>
        {
            byte me = (byte)(i / 2 % 2);
            var s = GameState.NewMatch(MatchSetup.OnMap((ulong)(500 + i), map, TestData.Game,
                Enumerable.Range(0, 2).Select(k => new PlayerSetup((Faction)((k + i) % 2), k != me, null, Difficulty.Easy)).ToArray()));
            while (s.Winner < 0 && s.TickCount < 20 * 600)
            {
                // Den som inget gör och inte slåss får den närmaste fienden, en grupp åt gången.
                var g = s.TickCount >= 600 && s.TickCount % 200 == 0 ? s.Groups.FirstOrDefault(x => x.Owner == me && !x.IsEmpty && x.Order == GroupOrder.Idle && !s.People.Any(p => p.Group == x.Id && p.CombatTicks > 0)) : null;
                var foe = g is null ? null : s.People.Where(p => p.Owner != me && p.Group >= 0 && p.Mood > 0)
                    .MinBy(p => Math.Max(Math.Abs(p.Tile.X - s.GroupCenter(g).X), Math.Abs(p.Tile.Y - s.GroupCenter(g).Y)));
                s.Tick(foe is null ? None : new[] { new Command(s.TickCount, me, CommandType.AttackGroup, g!.Id, foe.Group) });
            }
            if (s.Winner == me) Interlocked.Increment(ref won[(int)s.Players[me].Faction]);
        });
        output.WriteLine($"{mapId}: en grupp i taget vann {won[0]} av {Battles / 2} som Torpet och {won[1]} av {Battles / 2} som Storgården på lätt");
        Assert.All(won, n => Assert.InRange(n, Battles / 2 * 3 / 4, Battles / 2));
    }

    /// <summary>Kommer någon nära innan datorn har brutit upp går normal till anfall med alla. På lätt går bara den närmaste gruppen, och de andra väntar.</summary>
    [Theory]
    [InlineData(Difficulty.Normal)]
    [InlineData(Difficulty.Easy)]
    public void ItMeetsTheOneWhoComesBefore(Difficulty level)
    {
        var s = AgainstHuman(level);
        for (int i = 0; i < 50; i++) s.Tick(None);
        var g = s.Groups.First(x => x.Owner == 0 && s.Data.Units[x.Unit].Id == "rafsbrigaden");
        var foe = s.Groups.First(x => x.Owner == 1 && s.Data.Units[x.Unit].Id == "rafsbrigaden");
        s.Tick(new[] { new Command(s.TickCount, 0, CommandType.AttackGroup, g.Id, foe.Id) });
        List<Group> Off() => s.Groups.Where(x => x.Owner == 1 && !x.IsEmpty && x.Order == GroupOrder.AttackGroup).ToList();
        while (Off().Count == 0 && s.TickCount < 900) s.Tick(None);
        Assert.InRange(s.TickCount, 200, 899);
        int groups = s.Groups.Count(x => x.Owner == 1 && !x.IsEmpty);
        if (level == Difficulty.Normal)
        {
            Assert.DoesNotContain(s.People, p => p.Owner == 1 && p.CombatTicks > 0);
            Assert.Equal(groups, Off().Count);
            return;
        }
        Assert.InRange(Off().Count, 1, 3);
        Assert.Contains(foe, Off());
        // En halv minut senare slåss de, och de som står längst bort har inte rört sig.
        for (int i = 0; i < 300; i++) s.Tick(None);
        Assert.False(IsAdvancing(s, 1));
        Assert.InRange(s.Groups.Count(x => x.Owner == 1 && !x.IsEmpty && x.Order == GroupOrder.Idle), groups / 2, groups);
        // Berättaren säger att armén har brutit upp först när den har gjort det.
        Assert.DoesNotContain(s.Groups, x => s.IsApproaching(x, 0));
        // När dess egen tid är inne kommer alla.
        while (!IsAdvancing(s, 1) && s.TickCount < 2700) s.Tick(None);
        Assert.InRange(s.TickCount / GameState.TicksPerSecond, 210, 270);
        s.Tick(None);
        Assert.Contains(s.Groups, x => s.IsApproaching(x, 0));
    }

    /// <summary>Den som lämnar ett nätspel mitt i slaget får sin armé skött av datorn, och får den tillbaka.</summary>
    [Fact]
    public void ItTakesOverAnArmyAndGivesItBack()
    {
        var s = AgainstHuman(Difficulty.Normal);
        while (s.TickCount < 2700) s.Tick(None);
        s.Tick(new[] { new Command(s.TickCount, 0, CommandType.ComputerTakeover, (int)Difficulty.Normal) });
        Assert.False(IsAdvancing(s, 0));
        for (int i = 0; i < 200; i++) s.Tick(None);
        Assert.True(IsAdvancing(s, 0));
        s.Tick(new[] { new Command(s.TickCount, 0, CommandType.HumanReturns) });
        Assert.Null(s.Computer(0));
        Assert.False(s.Players[0].IsComputer);
        while (s.Winner < 0 && s.TickCount < 12000) s.Tick(None);
        Assert.True(s.Winner >= 0);
    }

    /// <summary>
    /// Dator mot dator tar alltid slut, och ingen plats och inget läger är mycket bättre än de andra. Gränserna är vida, för matcherna är få:
    /// mät med sim.cli slaget när arméerna eller striden ändras.
    /// </summary>
    [Theory]
    [InlineData("slagfaltet", Difficulty.Normal, 48, false)]
    [InlineData("slagfaltet", Difficulty.Easy, 48, false)]
    [InlineData("slagfaltet", Difficulty.Hard, 8, false)]
    [InlineData("stora_slaget", Difficulty.Normal, 48, false)]
    [InlineData("stora_slaget", Difficulty.Easy, 48, false)]
    [InlineData("stora_slaget", Difficulty.Hard, 6, true)]
    public void EveryBattleIsDecidedAndTheSidesAreEven(string mapId, Difficulty level, int battles, bool teams)
    {
        var map = TestData.Map(mapId);
        int armies = map.Starts.Length;
        var won = new ConcurrentBag<(int Place, Faction Camp, int Ticks, int Fight)>();
        Parallel.For(0, battles, i =>
        {
            // Lägren turas om på platserna.
            var players = map.Starts.Select((_, k) => new PlayerSetup((Faction)((k + i) % 2), true, null, level, teams ? (byte)(1 + k / 2) : (byte)0)).ToArray();
            var s = GameState.NewMatch(MatchSetup.OnMap((ulong)(700 + i), map, TestData.Game, players));
            int first = -1;
            while (s.Winner < 0 && s.TickCount < 20 * 600)
            {
                s.Tick(None);
                if (first < 0 && s.People.Any(p => p.CombatTicks > 0)) first = s.TickCount;
            }
            won.Add((s.Winner, s.Winner < 0 ? default : s.Players[s.Winner].Faction, s.TickCount, s.TickCount - first));
        });
        output.WriteLine($"{mapId}, {level}: {string.Join(", ", Enumerable.Range(0, armies).Select(k => won.Count(w => w.Place == k)))}, Torpet {won.Count(w => w.Camp == Faction.Torpet)} av {battles}, {won.Average(w => w.Ticks) / 600:F1} minuter (längst {won.Max(w => w.Ticks) / 600.0:F1}), striden {won.Average(w => w.Fight) / 600:F1}");
        Assert.DoesNotContain(won, w => w.Place < 0);
        // Från det första slaget till sista man: så länge att det går att se vad som händer och hinna göra något åt det. Fyra arméer möts flera gånger.
        Assert.InRange(won.Average(w => w.Fight) / 600, 2.3, armies == 2 ? 4.5 : 7);
        if (battles < 20) return;
        Assert.InRange(won.Count(w => w.Camp == Faction.Torpet) * 100 / battles, 30, 70);
        for (int k = 0; k < armies; k++) Assert.InRange(won.Count(w => w.Place == k) * 100 / battles, armies == 2 ? 30 : 4, armies == 2 ? 70 : 55);
    }
}
