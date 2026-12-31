using System.Text.Json.Nodes;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Events;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.Military;
using Hallonkriget.Sim.People;
using Xunit.Abstractions;

namespace Hallonkriget.Sim.Tests.Military;

/// <summary>
/// Att dra sig ur en strid (GameState.Leave.cs): två grupper slåss, och den ena får order att gå därifrån. Hur många kommer undan, och vad
/// kostar det? Med HALLON_LANGKORNING=10 går tio gånger fler strider, och tabellen står i utskriften, med och utan regeln.
/// </summary>
public class RetreatTests(ITestOutputHelper output)
{
    private const int Width = 90, Height = 40;

    /// <summary>Så många tick efter ordern räknas de som är kvar.</summary>
    private const int Later = 600;

    private static readonly int Longer = int.TryParse(Environment.GetEnvironmentVariable("HALLON_LANGKORNING"), out int n) ? n : 1;

    private static readonly GameData Rules = TestData.Game;

    /// <summary>Samma speldata utan regeln: den som har en fiende intill sig stannar och slåss vad ordern än säger.</summary>
    private static readonly GameData Before = GameData.FromFiles(name =>
    {
        string text = TestData.Read(name);
        if (name != "units.json") return text;
        var json = JsonNode.Parse(text)!;
        Assert.True(json["rules"]!.AsObject().Remove("leave"));
        return json.ToJsonString();
    });

    private static bool Stands(Person p) => p.Role == PersonRole.Soldier && p.Job == PersonJob.Soldiering;

    // ---- En strid ----

    /// <summary>Left var kvar när ordern gavs, Away kom undan, Blows är slagen de fick efter ordern och Back de av dem som kom från sidan eller bakifrån.</summary>
    private readonly record struct Outcome(double Left, double Away, double Blows, double Back);

    /// <summary>Snittet av många strider. Med again ges ordern om en gång i sekunden, som av den som klickar och klickar.</summary>
    private static Outcome Fight(GameData data, string ours, string theirs, int m, int seconds, int fights, bool again = false)
    {
        var all = new Outcome[fights];
        Parallel.For(0, fights, i => all[i] = One(data, ours, theirs, m, seconds, (ulong)i + 1, again));
        return new Outcome(all.Average(r => r.Left), all.Average(r => r.Away), all.Average(r => r.Blows), all.Average(r => r.Back));
    }

    private static List<Person> Squad(GameState s, byte owner, string unit, int count, int x, int y)
    {
        var list = new List<Person>();
        for (int i = 0; i < count; i++) list.Add(s.SpawnSoldier(owner, s.Data.Unit(unit), new TilePoint(x + (owner == 0 ? -1 : 1) * (i / 5), y + i % 5)));
        for (int t = 0; t < 2; t++) s.Tick(Array.Empty<Command>());
        return list;
    }

    /// <summary>Tio av våra möter m av deras, båda på order att anfalla. Efter några sekunder får våra order att gå hem.</summary>
    private static Outcome One(GameData data, string ours, string theirs, int m, int seconds, ulong seed, bool again)
    {
        // Varannan strid är de som drar sig ur på andra sidan, så att platsen i listan och på kartan inte räknas in.
        byte us = (byte)(seed % 2), foe = (byte)(1 - us);
        var s = GameState.NewMatch(new MatchSetup(seed * 7919, Width, Height, new[]
        {
            new PlayerSetup(Faction.Torpet, false, new TilePoint(3, 5)), new PlayerSetup(Faction.Storgarden, false, new TilePoint(Width - 6, 5)),
        }, data));
        var place = new Random((int)seed);
        var a = Squad(s, us, ours, 10, us == 0 ? 40 : 50, 18 + place.Next(-1, 2));
        var b = Squad(s, foe, theirs, m, foe == 0 ? 40 : 50, 18 + place.Next(-1, 2));
        void Order(byte player, CommandType type, int x, int y = 0, int z = 0) => s.Tick(new[] { new Command(s.TickCount, player, type, x, y, z) });
        void GoHome()
        {
            if (a.FirstOrDefault(Stands) is { } one) Order(us, CommandType.MoveGroup, one.Group, us == 0 ? 12 : Width - 13, 19);
        }
        Order(us, CommandType.AttackGroup, a[0].Group, b[0].Group);
        Order(foe, CommandType.AttackGroup, b[0].Group, a[0].Group);
        for (int t = 0; t < 600 && !a.Any(p => p.CombatTicks > 0); t++) s.Tick(Array.Empty<Command>());
        for (int t = 0; t < seconds * GameState.TicksPerSecond; t++) s.Tick(Array.Empty<Command>());
        int left = a.Count(Stands), blows = 0, back = 0;
        var ids = a.ToDictionary(p => p.Id);
        GoHome();
        for (int t = 0; t < Later; t++)
        {
            // Åt vilket håll de är vända nu, innan den som träffas har vänt sig om.
            var facing = a.ToDictionary(p => p.Id, p => p.Facing);
            if (again && t % 10 == 9 && t < 200) GoHome();
            else s.Tick(Array.Empty<Command>());
            foreach (var e in s.Events)
            {
                if (e.Kind != GameEventKind.Strike || !ids.TryGetValue(e.Target, out var hit) || s.People.FirstOrDefault(p => p.Id == e.Person) is not { } by) continue;
                blows++;
                var (fx, fy) = Group.Directions[facing[hit.Id]];
                if ((by.Tile.X - hit.Tile.X) * fx + (by.Tile.Y - hit.Tile.Y) * fy <= 0) back++;
            }
        }
        return new Outcome(left, a.Count(Stands), blows, back);
    }

    // ---- Vad det är värt ----

    private static readonly int[] Seconds = { 2, 6, 12 };

    public static TheoryData<string, string, int> Pairs => new()
    {
        { "rafsbrigaden", "rafsbrigaden", 10 },
        { "rafsbrigaden", "hogaffelgardet", 10 },
        { "hogaffelgardet", "hogaffelgardet", 10 },
        { "hogaffelgardet", "rafsbrigaden", 10 },
        { "rafsbrigaden", "flaskkavalleriet", 6 },
        { "rafsbrigaden", "flaskkavalleriet", 10 },
    };

    /// <summary>
    /// Tio mot tio av samma slag: den som får order att gå räddar mer än hälften, men aldrig alla, vilken sekund ordern än kommer. Utan
    /// regeln kom tre undan i början och en eller två senare. Samma sak för den som klickar om och om igen.
    /// </summary>
    [Theory, InlineData("rafsbrigaden"), InlineData("hogaffelgardet")]
    public void MostGetAwayFromTheirOwnKind(string unit)
    {
        foreach (int seconds in Seconds)
        {
            var now = Fight(Rules, unit, unit, 10, seconds, 60);
            Assert.True(now.Away is > 5 and < 8.5, $"efter {seconds} s kom {now.Away:0.0} av 10 undan");
            Assert.True(Fight(Before, unit, unit, 10, seconds, 30).Away < now.Away - 2, $"efter {seconds} s hjälpte regeln inte");
            var again = Fight(Rules, unit, unit, 10, seconds, 60, again: true);
            Assert.True(again.Away < now.Away + 1, $"efter {seconds} s kom {again.Away:0.0} undan med många klick, {now.Away:0.0} med ett");
        }
    }

    /// <summary>Högafflarna är långsammare än krattorna men slår hårdare: ju längre man väntar, desto fler blir kvar.</summary>
    [Fact]
    public void WaitingCostsAgainstTheForks()
    {
        double soon = Fight(Rules, "rafsbrigaden", "hogaffelgardet", 10, 2, 80).Away, late = Fight(Rules, "rafsbrigaden", "hogaffelgardet", 10, 12, 80).Away;
        Assert.True(soon is > 6.5 and < 9.5, $"tidigt kom {soon:0.0} av 10 undan");
        Assert.True(late > 4 && late < soon - 0.7, $"sent kom {late:0.0} av 10 undan, tidigt {soon:0.0}");
    }

    /// <summary>Kavalleriet hinner ifatt: lika många suggor tar de flesta.</summary>
    [Fact]
    public void TheCavalryCatchesUp()
    {
        double late = Fight(Rules, "rafsbrigaden", "flaskkavalleriet", 10, 6, 80).Away;
        Assert.True(late < 5, $"{late:0.0} av 10 kom undan från suggorna");
    }

    /// <summary>Tabellen i docs/beslut.md. I den vanliga körningen går bara några strider per rad.</summary>
    [Theory, MemberData(nameof(Pairs))]
    public void Table(string ours, string theirs, int m)
    {
        foreach (var (data, name) in new[] { (Before, "utan regeln"), (Rules, "med regeln") })
        foreach (int seconds in Seconds)
        {
            var r = Fight(data, ours, theirs, m, seconds, 10 * Longer);
            output.WriteLine($"10 {ours} mot {m} {theirs}, {name}, order efter {seconds} s: {r.Left:0.0} kvar då, {r.Away:0.0} kom undan, {r.Blows:0} slag efteråt varav {r.Back:0} i sidan eller ryggen");
            Assert.InRange(r.Away, 0, r.Left);
        }
    }

    // ---- Hur det går till ----

    /// <summary>En av våra och en av deras som slåss. Deras slår inte av sig själv, så att testet bestämmer när slaget kommer.</summary>
    private static (Farm Farm, Person Ours, Person Theirs) Duel()
    {
        var farm = new Farm(width: 60, height: 40);
        var a = farm.State.SpawnSoldier(0, farm.Data.Unit("rafsbrigaden"), new TilePoint(28, 20));
        var b = farm.State.SpawnSoldier(1, farm.Data.Unit("rafsbrigaden"), new TilePoint(31, 20));
        farm.Run(2);
        farm.Command(CommandType.AttackGroup, a.Group, b.Group);
        farm.RunUntil(() => a.Foe == b.Id && b.Foe == a.Id && a.StepProgress >= a.StepTotal && b.StepProgress >= b.StepTotal && GameState.Chebyshev(a.Tile, b.Tile) == 1, 200, "de slåss");
        b.StrikeTimer = 10_000;
        return (farm, a, b);
    }

    private static int Turning => TestData.Game.Combat.Leave.TurnTicks;

    /// <summary>Den som får order att gå vänder ryggen till, står kvar så länge det tar och går sedan, med fienden intill sig.</summary>
    [Fact]
    public void HeTurnsHisBackAndGoes()
    {
        var (farm, a, b) = Duel();
        var (from, foe) = (a.Tile, b.Tile);
        farm.Command(CommandType.MoveGroup, a.Group, 8, 20);
        Assert.Equal(6, a.Facing);
        Assert.Equal(-1, a.Foe);
        farm.Run(Turning - 1);
        Assert.Equal(from, a.Tile);
        farm.Run(20);
        Assert.True(GameState.Chebyshev(a.Tile, foe) > 1, "soldaten gick inte");
        farm.RunUntil(() => a.Tile == new TilePoint(8, 20), 400, "framme");
    }

    /// <summary>Den som träffas mitt i vändningen får ett slag i ryggen, stannar och slår tillbaka.</summary>
    [Fact]
    public void ABlowInTheBackStopsHim()
    {
        var (farm, a, b) = Duel();
        int mood = a.Mood;
        b.StrikeTimer = 2;
        farm.Command(CommandType.MoveGroup, a.Group, 8, 20);
        farm.Run(3);
        var rake = farm.Data.Units[a.Unit];
        Assert.Equal(mood - 2 * (rake.Attack - rake.Defence), a.Mood);
        farm.Run(10);
        Assert.Equal(b.Id, a.Foe);
        Assert.Equal(1, GameState.Chebyshev(a.Tile, b.Tile));
    }

    /// <summary>Den som blev kvar kan försöka igen först efter en vila.</summary>
    [Fact]
    public void HeCanNotTryAgainAtOnce()
    {
        var (farm, a, b) = Duel();
        b.StrikeTimer = 2;
        farm.Command(CommandType.MoveGroup, a.Group, 8, 20);
        farm.Run(3);
        b.StrikeTimer = 10_000;
        var stood = a.Tile;
        int rest = farm.Data.Combat.Leave.RestTicks;
        for (int t = 0; t < rest - 10; t += 5)
        {
            // Ingen av dem får vinna under tiden.
            (a.Mood, b.Mood) = (60, 60);
            farm.Command(CommandType.MoveGroup, a.Group, 8, 20);
            farm.Run(4);
            Assert.Equal(stood, a.Tile);
        }
        (a.Mood, b.Mood) = (60, 60);
        farm.Run(15);
        farm.Command(CommandType.MoveGroup, a.Group, 8, 20);
        farm.Run(Turning + 15);
        Assert.NotEqual(stood, a.Tile);
    }

    /// <summary>Under kafferasten går ingen någonstans, och då slåss de med den som står intill i stället för att vända ryggen till.</summary>
    [Fact]
    public void OnTheirBreakTheyFightOn()
    {
        var (farm, a, b) = Duel();
        farm.State.Groups[a.Group].StillUntil = farm.State.TickCount + 100;
        farm.Command(CommandType.MoveGroup, a.Group, 8, 20);
        farm.Run(10);
        Assert.Equal(b.Id, a.Foe);
        Assert.Equal(Group.DirectionTo(a.Tile, b.Tile, -1), a.Facing);
    }

    /// <summary>En order att anfalla är ingen order att gå: då slåss de som förut. Och den som marscherar förbi en fiende utan att ha varit i strid stannar.</summary>
    [Fact]
    public void OnlyAnOrderToGoLetsThemLeave()
    {
        var (farm, a, b) = Duel();
        farm.Command(CommandType.AttackGroup, a.Group, b.Group);
        farm.Run(10);
        Assert.Equal(0, a.LeavesUntil);
        Assert.Equal(b.Id, a.Foe);

        farm = new Farm(width: 60, height: 40);
        var walker = farm.State.SpawnSoldier(0, farm.Data.Unit("rafsbrigaden"), new TilePoint(20, 18));
        var guard = farm.State.SpawnSoldier(1, farm.Data.Unit("hogaffelgardet"), new TilePoint(30, 18));
        farm.Run(60);
        farm.Command(CommandType.MoveGroup, walker.Group, 45, guard.Tile.Y);
        farm.RunUntil(() => walker.Foe == guard.Id && walker.CombatTicks > 0, 300, "soldaten stannar för vakten");
        Assert.Equal(0, walker.LeavesUntil);
    }
}
