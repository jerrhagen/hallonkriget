using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Events;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.Military;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Sim.Tests.Military;

/// <summary>
/// Närstriden är man mot man: var och en har en ruta, en motståndare och är vänd mot den. Ingen går igenom en fiende, och den
/// som inte får plats i ledet går runt till flanken.
/// </summary>
public class MeleeTests
{
    private static Farm Field() => new(width: 60, height: 40);

    private static List<Person> Squad(Farm farm, byte owner, string unit, int count, int x, int y, int columns = 5)
    {
        var u = farm.Data.Unit(unit);
        var list = new List<Person>();
        for (int i = 0; i < count; i++) list.Add(farm.State.SpawnSoldier(owner, u, new TilePoint(x + i / columns, y + i % columns)));
        farm.Run(2);
        farm.Command(CommandType.SetFormation, list[0].Group, columns, player: owner);
        return list;
    }

    private static void Clash(Farm farm, List<Person> a, List<Person> b)
    {
        farm.Command(CommandType.AttackGroup, a[0].Group, b[0].Group, player: a[0].Owner);
        farm.Command(CommandType.AttackGroup, b[0].Group, a[0].Group, player: b[0].Owner);
    }

    private static bool Fights(Person p) => p.Role == PersonRole.Soldier && p.Job == PersonJob.Soldiering;
    private static int Apart(TilePoint a, TilePoint b) => GameState.Chebyshev(a, b);

    public static TheoryData<string, int, string, int> Battles => new()
    {
        { "rafsbrigaden", 15, "rafsbrigaden", 15 },
        { "hogaffelgardet", 12, "rafsbrigaden", 20 },
        { "flaskkavalleriet", 6, "hogaffelgardet", 10 },
        { "gasskvadronen", 15, "rafsbrigaden", 10 },
        { "honschocktruppen", 10, "slangbellepojkarna", 10 },
    };

    /// <summary>I närstrid har var och en sin egen ruta, och ingen är någonsin på en fiendes ruta eller byter plats med hen.</summary>
    [Theory, MemberData(nameof(Battles))]
    public void NobodyWalksThroughTheEnemy(string ours, int n, string theirs, int m)
    {
        var farm = Field();
        var all = Squad(farm, 0, ours, n, 14, 14);
        var foes = Squad(farm, 1, theirs, m, 36, 15);
        Clash(farm, all, foes);
        all.AddRange(foes);
        int close = 0;
        for (int t = 0; t < 2500; t++)
        {
            farm.Run(1);
            // Djuren som har gett upp finns inte längre i tillståndet.
            var men = farm.State.People.Where(Fights).ToList();
            foreach (var p in men)
            foreach (var q in men)
            {
                if (p.Owner >= q.Owner) continue;
                Assert.False(p.Tile == q.Tile, $"tick {t}: {p.Id} och {q.Id} är på samma ruta");
                Assert.False(p.Tile == q.From && q.Tile == p.From, $"tick {t}: {p.Id} och {q.Id} bytte plats");
                if (Apart(p.Tile, q.Tile) == 1) close++;
            }
            var locked = men.Where(p => p.StepProgress >= p.StepTotal && p.Foe >= 0 && men.Any(q => q.Id == p.Foe && Apart(p.Tile, q.Tile) <= 1)).ToList();
            Assert.Equal(locked.Count, locked.Select(p => p.Tile).Distinct().Count());
        }
        Assert.True(close > 100, "det ska ha varit en strid");
    }

    /// <summary>Varje slag går mot en motståndare inom räckhåll, och den som slår är vänd mot hen.</summary>
    [Theory, MemberData(nameof(Battles))]
    public void EveryBlowIsAimedAtTheOneInFront(string ours, int n, string theirs, int m)
    {
        var farm = Field();
        var a = Squad(farm, 0, ours, n, 14, 14);
        var b = Squad(farm, 1, theirs, m, 36, 15);
        Clash(farm, a, b);
        var men = a.Concat(b).ToDictionary(p => p.Id);
        int blows = 0;
        for (int t = 0; t < 2500; t++)
        {
            // Den som har gett upp och vilat ut kan stå var som helst, så bara slagen mellan soldater räknas.
            var soldiers = men.Values.Where(Fights).Select(p => p.Id).ToHashSet();
            farm.Run(1);
            foreach (var e in farm.State.Events)
            {
                if (e.Kind != GameEventKind.Strike || !soldiers.Contains(e.Target)) continue;
                blows++;
                Person p = men[e.Person], q = men[e.Target];
                Assert.Equal(1, Apart(p.Tile, q.Tile));
                Assert.NotEqual(p.Owner, q.Owner);
                if (Fights(p)) Assert.True(Group.DirectionTo(p.Tile, e.At, -1) == p.Facing, $"tick {t}: {p.Id} på {p.Tile} slog mot {e.At} men var vänd åt {p.Facing}");
            }
        }
        Assert.True(blows > 20, $"bara {blows} slag");
    }

    /// <summary>Två lika led som möts blir par: nästan alla har varsin motståndare som också har dem.</summary>
    [Fact]
    public void TwoLinesMeetManToMan()
    {
        var farm = Field();
        var a = Squad(farm, 0, "hogaffelgardet", 6, 18, 14, columns: 6);
        var b = Squad(farm, 1, "hogaffelgardet", 6, 34, 14, columns: 6);
        Clash(farm, a, b);
        var men = a.Concat(b).ToDictionary(p => p.Id);
        farm.RunUntil(() => men.Values.Any(p => p.CombatTicks > 0), 600, "leden möts");
        farm.Run(60);
        int pairs = a.Count(p => p.Foe >= 0 && men[p.Foe].Foe == p.Id && Apart(p.Tile, men[p.Foe].Tile) == 1);
        Assert.True(pairs >= 5, $"bara {pairs} av 6 slåss man mot man");
    }

    /// <summary>Tio mot tre som står på rad: de som inte får plats framför går runt, och någon kommer i ryggen på dem.</summary>
    [Fact]
    public void TheOnesWithoutAnOpponentGoRoundTheFlank()
    {
        var farm = Field();
        var few = Squad(farm, 1, "hogaffelgardet", 3, 34, 16, columns: 3);
        farm.Command(CommandType.TurnGroup, few[0].Group, 6, player: 1);
        farm.Run(60);
        var many = Squad(farm, 0, "rafsbrigaden", 10, 18, 14);
        farm.Command(CommandType.AttackGroup, many[0].Group, few[0].Group);
        farm.RunUntil(() => many.Any(p => p.CombatTicks > 0), 800, "de möts");
        foreach (var p in few) p.Mood = 100_000;
        farm.Run(150);
        int line = few.Max(p => p.Tile.X);
        Assert.Contains(many, p => Fights(p) && p.Tile.X > line);
        int busy = many.Count(p => p.Foe >= 0 && few.Any(q => q.Id == p.Foe && Apart(p.Tile, q.Tile) == 1));
        Assert.True(busy >= 9, $"bara {busy} av 10 kom åt någon");
    }

    /// <summary>Den som slåss med någon framför sig har ryggen bar: ett slag därifrån tar dubbelt.</summary>
    [Fact]
    public void AManWhoFightsHasHisBackToTheOthers()
    {
        var farm = Field();
        var man = farm.State.SpawnSoldier(1, farm.Data.Unit("hogaffelgardet"), new TilePoint(20, 20));
        var front = farm.State.SpawnSoldier(0, farm.Data.Unit("hogaffelgardet"), new TilePoint(19, 20));
        farm.Run(1);
        farm.Command(CommandType.AttackGroup, front.Group, man.Group);
        farm.RunUntil(() => man.CombatTicks > 0 && man.Foe == front.Id && front.StepProgress >= front.StepTotal, 200, "de slåss");
        int facing = man.Facing;
        var (fx, fy) = Group.Directions[facing];
        var behind = farm.State.SpawnSoldier(0, farm.Data.Unit("hogaffelgardet"), new TilePoint(man.Tile.X - fx, man.Tile.Y - fy));
        front.StrikeTimer = 10_000;
        man.MoodTimer = 10_000;
        int before = man.Mood;
        farm.RunUntil(() => man.Mood < before, 100, "slaget i ryggen");
        Assert.Equal(6, before - man.Mood);
        Assert.Equal(facing, man.Facing);
    }

    /// <summary>Ett led slår inte i takt, och två som slåss slår varannan gång.</summary>
    [Fact]
    public void ALineDoesNotStrikeInStep()
    {
        var farm = Field();
        var a = Squad(farm, 0, "hogaffelgardet", 10, 18, 12, columns: 10);
        var b = Squad(farm, 1, "hogaffelgardet", 10, 34, 12, columns: 10);
        Clash(farm, a, b);
        farm.RunUntil(() => a.Any(p => p.CombatTicks > 0), 600, "leden möts");
        int most = 0, all = 0;
        for (int t = 0; t < 300; t++)
        {
            farm.Run(1);
            int now = farm.State.Events.Count(e => e.Kind == GameEventKind.Strike);
            most = Math.Max(most, now);
            all += now;
        }
        Assert.True(all > 100, $"bara {all} slag på en halv minut");
        Assert.True(most <= 8, $"{most} slog på en gång");
    }

    /// <summary>Skyttarna stannar på avstånd så länge de har något att skjuta.</summary>
    [Fact]
    public void ShootersKeepTheirDistance()
    {
        var farm = Field();
        var boys = Squad(farm, 0, "slangbellepojkarna", 8, 14, 14);
        var men = Squad(farm, 1, "hogaffelgardet", 5, 30, 14);
        farm.State.Groups[men[0].Group].StillUntil = 100_000;
        farm.Command(CommandType.AttackGroup, boys[0].Group, men[0].Group);
        for (int t = 0; t < 600; t++)
        {
            farm.Run(1);
            foreach (var p in boys.Where(p => p.Shots > 0))
                Assert.All(men.Where(Fights), q => Assert.True(Apart(p.Tile, q.Tile) >= 2, $"tick {t}: skytten gick fram till fienden"));
        }
        Assert.Contains(boys, p => p.Shots < 10);
    }

    /// <summary>Den som jagar ut arbetare i en öppning stänger den inte för de egna. Det gör bara den som slåss med en soldat.</summary>
    [Fact]
    public void AManWhoChasesWorkersDoesNotBlockTheGap()
    {
        var farm = new Farm(width: 40, height: 12);
        for (int y = 0; y < 12; y++)
            if (y != 6) farm.PlaceDone("gardsgard", 20, y);
        var first = farm.State.SpawnSoldier(0, farm.Data.Unit("hogaffelgardet"), new TilePoint(20, 6));
        var worker = farm.State.SpawnPerson(1, PersonRole.Carrier, new TilePoint(21, 6));
        var second = farm.State.SpawnSoldier(0, farm.Data.Unit("rafsbrigaden"), new TilePoint(14, 6));
        farm.Run(1);
        farm.State.Groups[first.Group].StillUntil = 100_000;
        farm.Command(CommandType.MoveGroup, second.Group, 32, 6);
        bool chased = false;
        for (int t = 0; t < 300; t++)
        {
            worker.Mood = 100;
            farm.Run(1);
            chased |= first.Foe == worker.Id && first.Tile == new TilePoint(20, 6);
        }
        Assert.True(chased, "den första jagar aldrig arbetaren");
        Assert.True(second.Tile.X > 21, $"den andra står kvar på {second.Tile}");
    }

    [Fact]
    public void TheDirectionIsPartOfTheChecksum()
    {
        var farm = Field();
        var man = farm.State.SpawnSoldier(0, farm.Data.Unit("rafsbrigaden"), new TilePoint(20, 20));
        ulong before = farm.State.Hash();
        man.Facing = (man.Facing + 1) % 8;
        Assert.NotEqual(before, farm.State.Hash());
    }
}
