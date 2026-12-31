using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Events;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.Military;
using Hallonkriget.Sim.People;
using Xunit.Abstractions;

namespace Hallonkriget.Sim.Tests.Military;

/// <summary>
/// Reträtten (GameState.Retreat.cs): två grupper slåss, och den ena drar sig ur. Hur många kommer undan, och vad kostar det? Med
/// HALLON_LANGKORNING=10 går tio gånger fler strider, och tabellen står i utskriften, med en vanlig order att gå och med reträtten.
/// </summary>
public class RetreatTests(ITestOutputHelper output)
{
    private const int Width = 90, Height = 40;

    /// <summary>Så många tick efter ordern räknas de som är kvar.</summary>
    private const int Later = 600;

    private static readonly int Longer = int.TryParse(Environment.GetEnvironmentVariable("HALLON_LANGKORNING"), out int n) ? n : 1;

    private static RetreatRules Rules => TestData.Game.Combat.Retreat;

    private static bool Stands(Person p) => p.Role == PersonRole.Soldier && p.Job == PersonJob.Soldiering;

    // ---- En strid ----

    /// <summary>Go: en vanlig order att gå hem. Retreat: reträtt, och hem så fort de har ställt upp sig. Stay: reträtt, och sedan står de kvar där.</summary>
    private enum Way { Go, Retreat, Stay }

    /// <summary>
    /// Left var kvar när ordern gavs, Loose hade ingen fiende inom två rutor åtta sekunder senare, Away var kvar i fält efter en minut,
    /// Blows är slagen de fick efter ordern och Back de av dem som kom från sidan eller bakifrån.
    /// </summary>
    private readonly record struct Outcome(double Left, double Loose, double Away, double Blows, double Back);

    /// <summary>Snittet av många strider. Med again trycker någon på knappen en gång i sekunden.</summary>
    private static Outcome Fight(Way way, string ours, string theirs, int m, int seconds, int fights, bool again = false)
    {
        var all = new Outcome[fights];
        Parallel.For(0, fights, i => all[i] = One(way, ours, theirs, m, seconds, (ulong)i + 1, again));
        return new Outcome(all.Average(r => r.Left), all.Average(r => r.Loose), all.Average(r => r.Away), all.Average(r => r.Blows), all.Average(r => r.Back));
    }

    private static List<Person> Squad(GameState s, byte owner, string unit, int count, int x, int y)
    {
        var list = new List<Person>();
        for (int i = 0; i < count; i++) list.Add(s.SpawnSoldier(owner, s.Data.Unit(unit), new TilePoint(x + (owner == 0 ? -1 : 1) * (i / 5), y + i % 5)));
        for (int t = 0; t < 2; t++) s.Tick(Array.Empty<Command>());
        return list;
    }

    /// <summary>Tio av våra möter m av deras, båda på order att anfalla. Efter några sekunder drar våra sig ur.</summary>
    private static Outcome One(Way way, string ours, string theirs, int m, int seconds, ulong seed, bool again)
    {
        // Varannan strid är de som drar sig ur på andra sidan, så att platsen i listan och på kartan inte räknas in.
        byte us = (byte)(seed % 2), foe = (byte)(1 - us);
        var s = GameState.NewMatch(new MatchSetup(seed * 7919, Width, Height, new[]
        {
            new PlayerSetup(Faction.Torpet, false, new TilePoint(3, 5)), new PlayerSetup(Faction.Storgarden, false, new TilePoint(Width - 6, 5)),
        }, TestData.Game));
        var place = new Random((int)seed);
        var a = Squad(s, us, ours, 10, us == 0 ? 40 : 50, 18 + place.Next(-1, 2));
        var b = Squad(s, foe, theirs, m, foe == 0 ? 40 : 50, 18 + place.Next(-1, 2));
        void Order(byte player, CommandType type, int x, int y = 0, int z = 0) => s.Tick(new[] { new Command(s.TickCount, player, type, x, y, z) });
        void Ours(CommandType type, int x = 0, int y = 0)
        {
            if (a.FirstOrDefault(Stands) is { } one) Order(us, type, one.Group, x, y);
        }
        void GoHome() => Ours(CommandType.MoveGroup, us == 0 ? 12 : Width - 13, 19);
        Order(us, CommandType.AttackGroup, a[0].Group, b[0].Group);
        Order(foe, CommandType.AttackGroup, b[0].Group, a[0].Group);
        for (int t = 0; t < 600 && !a.Any(p => p.CombatTicks > 0); t++) s.Tick(Array.Empty<Command>());
        for (int t = 0; t < seconds * GameState.TicksPerSecond; t++) s.Tick(Array.Empty<Command>());
        int left = a.Count(Stands), loose = 0, blows = 0, back = 0;
        var ids = a.ToDictionary(p => p.Id);
        if (way == Way.Go) GoHome();
        else Ours(CommandType.RetreatGroup);
        for (int t = 1; t < Later; t++)
        {
            // Åt vilket håll de är vända nu, innan den som träffas har vänt sig om.
            var facing = a.ToDictionary(p => p.Id, p => p.Facing);
            if (again && t % 10 == 0 && t < 200) Ours(CommandType.RetreatGroup);
            else if (way == Way.Retreat && t == 80) GoHome();
            else s.Tick(Array.Empty<Command>());
            if (t == 80) loose = a.Count(p => Stands(p) && b.All(q => !Stands(q) || GameState.Chebyshev(p.Tile, q.Tile) > 2));
            foreach (var e in s.Events)
            {
                if (e.Kind != GameEventKind.Strike || !ids.TryGetValue(e.Target, out var hit) || s.People.FirstOrDefault(p => p.Id == e.Person) is not { } by) continue;
                blows++;
                var (fx, fy) = Group.Directions[facing[hit.Id]];
                if ((by.Tile.X - hit.Tile.X) * fx + (by.Tile.Y - hit.Tile.Y) * fy <= 0) back++;
            }
        }
        return new Outcome(left, loose, a.Count(Stands), blows, back);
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
        { "slangbellepojkarna", "rafsbrigaden", 10 },
        { "slangbellepojkarna", "flaskkavalleriet", 6 },
        { "slangbellepojkarna", "flaskkavalleriet", 10 },
        { "honschocktruppen", "rafsbrigaden", 10 },
        { "vedkatapulten", "rafsbrigaden", 10 },
    };

    /// <summary>Mot samma slags fotfolk kommer de flesta undan i början, och det är mycket fler än med en vanlig order.</summary>
    [Fact]
    public void MostGetAwayFromTheirOwnKind()
    {
        foreach (string unit in new[] { "rafsbrigaden", "hogaffelgardet" })
        {
            double back = Fight(Way.Retreat, unit, unit, 10, 2, 60).Away, go = Fight(Way.Go, unit, unit, 10, 2, 60).Away;
            Assert.InRange(back, 5.5, 8.8);
            Assert.True(back > go + 2, $"{unit}: {back:0.0} av 10 kom undan med reträtten och {go:0.0} med en vanlig order");
        }
    }

    /// <summary>Den som skjuter går på en vanlig order, och kommer undan om den går i tid. Med reträtten först klarar sig ännu fler.</summary>
    [Fact]
    public void ThoseWhoShootGetAwayInTime()
    {
        double go = Fight(Way.Go, "slangbellepojkarna", "rafsbrigaden", 10, 2, 60).Away, back = Fight(Way.Retreat, "slangbellepojkarna", "rafsbrigaden", 10, 2, 60).Away;
        Assert.True(go > 5, $"{go:0.0} av 10 kom undan på en vanlig order");
        Assert.True(back > go + 0.5, $"{back:0.0} av 10 kom undan med reträtten och {go:0.0} med en vanlig order");
    }

    /// <summary>Den som väntar får lämna fler efter sig.</summary>
    [Fact]
    public void WaitingCosts()
    {
        double early = Fight(Way.Retreat, "rafsbrigaden", "hogaffelgardet", 10, 2, 60).Away, late = Fight(Way.Retreat, "rafsbrigaden", "hogaffelgardet", 10, 12, 60).Away;
        Assert.True(early > late + 0.5, $"{early:0.0} av 10 efter två sekunder och {late:0.0} efter tolv");
    }

    /// <summary>Kavalleriet hinner ifatt: lika många suggor tar de flesta.</summary>
    [Fact]
    public void TheCavalryCatchesUp()
    {
        double pigs = Fight(Way.Retreat, "rafsbrigaden", "flaskkavalleriet", 10, 6, 60).Away;
        Assert.True(pigs < 5, $"{pigs:0.0} av 10 kom undan från suggorna");
    }

    /// <summary>Att trycka på knappen om och om igen ger ingenting: gruppen måste vila emellan.</summary>
    [Fact]
    public void PressingAgainAndAgainDoesNotHelp()
    {
        double once = Fight(Way.Stay, "rafsbrigaden", "rafsbrigaden", 10, 6, 60).Loose, again = Fight(Way.Stay, "rafsbrigaden", "rafsbrigaden", 10, 6, 60, again: true).Loose;
        Assert.Equal(once, again);
    }

    /// <summary>Tabellen i docs/beslut.md. I den vanliga körningen går bara några strider per rad.</summary>
    [Theory, MemberData(nameof(Pairs))]
    public void Table(string ours, string theirs, int m)
    {
        foreach (var (way, name) in new[] { (Way.Go, "gå hem"), (Way.Retreat, "reträtt och hem"), (Way.Stay, "reträtt och stå") })
        foreach (int seconds in Seconds)
        {
            var r = Fight(way, ours, theirs, m, seconds, 10 * Longer);
            output.WriteLine($"10 {ours} mot {m} {theirs}, {name}, order efter {seconds} s: {r.Left:0.0} kvar då, {r.Loose:0.0} loss efter åtta sekunder, {r.Away:0.0} kom undan, {r.Blows:0} slag efteråt varav {r.Back:0} i sidan eller ryggen");
            Assert.InRange(r.Away, 0, r.Left);
        }
    }

    // ---- Hur det går till ----

    /// <summary>En av våra och en av deras som slåss. Deras slår inte av sig själv, så att testet bestämmer när slaget kommer.</summary>
    private static (Farm Farm, Person Ours, Person Theirs) Duel(string ours = "rafsbrigaden")
    {
        var farm = new Farm(width: 60, height: 40);
        var a = farm.State.SpawnSoldier(0, farm.Data.Unit(ours), new TilePoint(28, 20));
        var b = farm.State.SpawnSoldier(1, farm.Data.Unit("rafsbrigaden"), new TilePoint(31, 20));
        if (farm.Data.Unit(ours).Fuel is { } fuel) a.Fuel = 5 * fuel.Ticks;
        farm.Run(2);
        farm.Command(CommandType.AttackGroup, a.Group, b.Group);
        farm.RunUntil(() => a.Foe == b.Id && b.Foe == a.Id && a.StepProgress >= a.StepTotal && b.StepProgress >= b.StepTotal && GameState.Chebyshev(a.Tile, b.Tile) == 1, 300, "de slåss");
        b.StrikeTimer = 100_000;
        return (farm, a, b);
    }

    private static void Retreat(Farm farm, Person p) => farm.Command(CommandType.RetreatGroup, p.Group);

    private static RetreatStatus Status(Farm farm, Person p) => farm.State.RetreatStatusOf(p.Owner, p.Group);

    /// <summary>Vänder ryggen till, står kvar så länge det tar, springer rakt bort och ställer upp sig med ansiktet mot fienden, andfådd.</summary>
    [Fact]
    public void TheyTurnRunAndLineUpAgain()
    {
        var (farm, a, b) = Duel();
        var from = a.Tile;
        int toFoe = Group.DirectionTo(a.Tile, b.Tile, -1);
        // Deras står kvar: här är det bara språnget som provas.
        farm.State.Groups[b.Group].StillUntil = farm.State.TickCount + 100_000;
        Retreat(farm, a);
        Assert.Contains(farm.State.Events, e => e.Kind == GameEventKind.Retreat && e.Target == a.Group && e.Player == 0);
        Assert.Equal((toFoe + 4) % 8, a.Facing);
        Assert.Equal(-1, a.Foe);
        farm.Run(Rules.TurnTicks - 2);
        Assert.Equal(from, a.Tile);
        var g = farm.State.Groups[a.Group];
        int ticks = farm.RunUntil(() => a.Tile == g.Anchor && a.StepProgress >= a.StepTotal, 200, "framme");
        Assert.InRange(GameState.Chebyshev(from, a.Tile), Rules.Distance * 5 / 7, Rules.Distance);
        // Fortare än den som bara går: samma väg tillbaka tar längre tid, också utan andfåddheten.
        farm.Run(2);
        Assert.Equal(toFoe, g.Facing);
        Assert.Equal(toFoe, a.Facing);
        Assert.InRange(a.WindedTicks, 1, farm.Data.Combat.Storm.WindedTicks);
        farm.Run(farm.Data.Combat.Storm.WindedTicks);
        farm.Command(CommandType.MoveGroup, a.Group, from.X, from.Y);
        int walk = farm.RunUntil(() => GameState.Chebyshev(a.Tile, from) == 0, 400, "tillbaka");
        Assert.True(ticks * 4 < walk * 3, $"{ticks} tick i språng och {walk} i vanlig takt");
    }

    /// <summary>Den som träffas mitt i vändningen får ett slag i ryggen, stannar och slår tillbaka.</summary>
    [Fact]
    public void ABlowInTheBackStopsTheRunner()
    {
        var (farm, a, b) = Duel();
        int mood = a.Mood;
        b.StrikeTimer = 2;
        Retreat(farm, a);
        farm.Run(3);
        var rake = farm.Data.Units[a.Unit];
        Assert.Equal(mood - 2 * (rake.Attack - rake.Defence), a.Mood);
        farm.Run(10);
        Assert.Equal(0, a.RetreatTicks);
        Assert.Equal(b.Id, a.Foe);
        Assert.Equal(1, GameState.Chebyshev(a.Tile, b.Tile));
    }

    /// <summary>En vanlig order att gå får ingen loss: den som har en fiende intill sig stannar och slåss, som i designdokumentet.</summary>
    [Fact]
    public void AnOrderToGoLeavesThemThere()
    {
        var (farm, a, b) = Duel();
        var from = a.Tile;
        farm.Command(CommandType.MoveGroup, a.Group, 8, 20);
        farm.Run(60);
        Assert.Equal(from, a.Tile);
        Assert.Equal(b.Id, a.Foe);
        Assert.Equal(0, a.RetreatTicks);
    }

    /// <summary>
    /// Den som skjuter kan ge sig av innan fienden är framme. Med reträtten slutar den skjuta, vänder och springer, på samma villkor som de
    /// andra.
    /// </summary>
    [Fact]
    public void ThoseWhoShootStopShootingAndRun()
    {
        (Farm, Person, Person) Range()
        {
            var farm = new Farm(width: 60, height: 40);
            var a = farm.State.SpawnSoldier(0, farm.Data.Unit("slangbellepojkarna"), new TilePoint(28, 20));
            var b = farm.State.SpawnSoldier(1, farm.Data.Unit("hogaffelgardet"), new TilePoint(33, 20));
            farm.Run(1);
            farm.State.Groups[b.Group].StillUntil = 100_000;
            farm.RunUntil(() => a.Foe == b.Id && a.CombatTicks > 0, 100, "skjuter");
            return (farm, a, b);
        }
        var (farm, a, b) = Range();
        var from = a.Tile;
        // Ingen står intill, så den är inte låst, men reträtten går ändå.
        Assert.False(farm.State.IsLocked(farm.State.Groups[a.Group]));
        int shots = a.Shots;
        Assert.Equal(RetreatStatus.Ready, Status(farm, a));
        Retreat(farm, a);
        Assert.Equal(-1, a.Foe);
        Assert.Equal(farm.State.TickCount - 1 + Rules.RestTicks, farm.State.Groups[a.Group].RetreatReadyAt);
        farm.Run(Rules.TurnTicks - 2);
        Assert.Equal(from, a.Tile);
        var place = farm.State.Groups[a.Group].Anchor;
        farm.RunUntil(() => a.Tile == place && a.StepProgress >= a.StepTotal, 200, "framme");
        farm.Run(2);
        Assert.Equal(shots, a.Shots);
        Assert.Equal(from.X - Rules.Distance, a.Tile.X);
        Assert.True(a.WindedTicks > 0);
        Assert.False(farm.State.IsLocked(farm.State.Groups[a.Group]));

        // Den som har skjutit slut gör reträtt på samma avstånd som de andra.
        (farm, a, b) = Range();
        a.Shots = 0;
        Assert.False(farm.State.IsLocked(farm.State.Groups[a.Group]));
        Assert.Equal(RetreatStatus.NoFoeNear, Status(farm, a));
    }

    /// <summary>
    /// IsLocked säger det som händer: en soldat av varje slag får order att gå, med en fiende på varje avstånd, och den som sägs vara låst står
    /// kvar medan alla andra går. Fienden är en soldat, någon som arbetar, eller båda, och den som skjuter har skott eller inga.
    /// </summary>
    [Fact]
    public void TheOneSaidToBeLockedIsTheOneWhoStays()
    {
        var wrong = new List<string>();
        int stays = 0, goes = 0;
        var from = new TilePoint(28, 20);
        foreach (var u in TestData.Game.Units.Where(u => !u.Hero && !u.Server && u.Fixed is null))
            // Katapulten utan skott väntar på logen och går inte på någon order alls, så den provas bara med.
            foreach (bool shots in u.IsRanged && u.Melee > 0 ? new[] { true, false } : new[] { true })
                foreach (int soldier in new[] { 0, 1, 2, 3, 5, 6, 7, 8, 9, 12 })
                    foreach (int worker in new[] { 0, 1, 2 })
                        foreach (int notice in new[] { 1, 6, 11 })
                        {
                            var farm = new Farm(width: 60, height: 40);
                            var s = farm.State;
                            Person Stand(byte owner, UnitDef unit, TilePoint at)
                            {
                                var g = s.NewGroupForTest(owner, unit, at, owner == 0 ? 2 : 6, 1);
                                g.StillUntil = 100_000;
                                return s.SpawnSoldierIn(g, unit);
                            }
                            var a = Stand(0, u, from);
                            if (u.Fuel is { } fuel) a.Fuel = 5 * fuel.Ticks;
                            if (!shots) a.Shots = 0;
                            if (soldier > 0) Stand(1, farm.Data.Unit("hogaffelgardet"), new TilePoint(from.X + soldier, from.Y));
                            if (worker > 0) s.SpawnPerson(1, PersonRole.Carrier, new TilePoint(from.X, from.Y + worker));
                            farm.Run(notice);
                            Assert.Equal(from, a.Tile);
                            s.Groups[a.Group].StillUntil = 0;
                            bool locked = s.IsLocked(a);
                            Assert.Equal(locked, s.IsLocked(s.Groups[a.Group]));
                            farm.Command(CommandType.MoveGroup, a.Group, 8, 20);
                            farm.Run(8);
                            bool stayed = a.Tile == from;
                            if (stayed) stays++;
                            else goes++;
                            if (stayed != locked) wrong.Add($"{u.Id}, skott {shots}, soldat {soldier}, arbetare {worker}, efter {notice}: {(locked ? "låst" : "fri")}, men {(stayed ? "står kvar" : "går")}");
                        }
        // Och när soldaten de redan siktar på har gått en bit, så att den bara är kvar i sikte för den som inte släpper den.
        foreach (var u in TestData.Game.Units.Where(u => !u.Hero && !u.Server && u.Fixed is null))
            foreach (bool shots in u.IsRanged && u.Melee > 0 ? new[] { true, false } : new[] { true })
                foreach (int soldier in new[] { 3, 5, 6 })
                    foreach (int then in new[] { 6, 7, 8, 9, 10, 11 })
                        foreach (int worker in new[] { 0, 1, 2 })
                        {
                            var farm = new Farm(width: 60, height: 40);
                            var s = farm.State;
                            var g = s.NewGroupForTest(0, u, from, 2, 1);
                            g.StillUntil = 100_000;
                            var a = s.SpawnSoldierIn(g, u);
                            if (u.Fuel is { } fuel) a.Fuel = 5 * fuel.Ticks;
                            if (!shots) a.Shots = 0;
                            var h = s.NewGroupForTest(1, farm.Data.Unit("hogaffelgardet"), new TilePoint(from.X + soldier, from.Y), 6, 1);
                            h.StillUntil = 100_000;
                            var b = s.SpawnSoldierIn(h, farm.Data.Unit("hogaffelgardet"));
                            farm.Run(8);
                            // Den som arbetar kommer medan de siktar.
                            if (worker > 0) s.SpawnPerson(1, PersonRole.Carrier, new TilePoint(from.X, from.Y + worker));
                            s.PeopleOnTile[s.Map.Index(b.Tile)]--;
                            b.Tile = b.From = new TilePoint(from.X + then, from.Y);
                            s.PeopleOnTile[s.Map.Index(b.Tile)]++;
                            farm.Run(1);
                            Assert.Equal(from, a.Tile);
                            g.StillUntil = 0;
                            bool locked = s.IsLocked(a);
                            farm.Command(CommandType.MoveGroup, a.Group, 8, 20);
                            farm.Run(8);
                            bool stayed = a.Tile == from;
                            if (stayed) stays++;
                            else goes++;
                            if (stayed != locked) wrong.Add($"{u.Id}, skott {shots}, soldat {soldier} och sedan {then}, arbetare {worker}: {(locked ? "låst" : "fri")}, men {(stayed ? "står kvar" : "går")}");
                        }
        output.WriteLine($"{stays} stod kvar och {goes} gick");
        Assert.True(wrong.Count == 0, $"{wrong.Count} fel\n" + string.Join("\n", wrong));
        Assert.True(stays > 200 && goes > 200, $"{stays} stod kvar och {goes} gick");
    }

    /// <summary>Någon som arbetar och står intill låser också, och då går det att göra reträtt, bort från den.</summary>
    [Theory]
    [InlineData("rafsbrigaden")]
    [InlineData("slangbellepojkarna")]
    public void SomeoneWhoWorksLocksThemToo(string unit)
    {
        var farm = new Farm(width: 60, height: 40);
        var a = farm.State.SpawnSoldier(0, farm.Data.Unit(unit), new TilePoint(28, 20));
        farm.Run(1);
        Assert.Equal(RetreatStatus.NoFoeNear, Status(farm, a));
        farm.State.SpawnPerson(1, PersonRole.Carrier, new TilePoint(29, 20));
        Assert.True(farm.State.IsLocked(a));
        Assert.Equal(RetreatStatus.Ready, Status(farm, a));
        Retreat(farm, a);
        Assert.False(farm.State.IsLocked(a));
        var place = farm.State.Groups[a.Group].Anchor;
        Assert.Equal(28 - Rules.Distance, place.X);
        farm.RunUntil(() => a.Tile == place && a.StepProgress >= a.StepTotal, 200, "framme");
    }

    /// <summary>Gruppen vilar innan den kan göra om det, och den som delar den eller slår ihop den kommer inte förbi vilan.</summary>
    [Fact]
    public void TheyRestBeforeTheyCanDoItAgain()
    {
        var farm = new Farm(width: 60, height: 40);
        var us = Enumerable.Range(0, 4).Select(i => farm.State.SpawnSoldier(0, farm.Data.Unit("rafsbrigaden"), new TilePoint(28, 18 + i))).ToList();
        farm.State.SpawnSoldier(1, farm.Data.Unit("rafsbrigaden"), new TilePoint(30, 20));
        farm.Run(2);
        var g = farm.State.Groups[us[0].Group];
        Assert.Equal(RetreatStatus.Ready, farm.State.RetreatStatusOf(0, g.Id));
        farm.Command(CommandType.RetreatGroup, g.Id);
        Assert.Equal(RetreatStatus.Resting, farm.State.RetreatStatusOf(0, g.Id));
        Assert.Equal(StormStatus.Resting, farm.State.StormStatusOf(0, g.Id));
        farm.Command(CommandType.SplitGroup, g.Id);
        var other = farm.State.Groups[us.Select(p => p.Group).First(id => id != g.Id)];
        Assert.Equal(RetreatStatus.Resting, farm.State.RetreatStatusOf(0, other.Id));
        Assert.Equal(g.RetreatReadyAt, other.RetreatReadyAt);

        var fresh = farm.State.SpawnSoldier(0, farm.Data.Unit("rafsbrigaden"), new TilePoint(20, 24));
        farm.Run(1);
        Assert.Equal(0, farm.State.Groups[fresh.Group].RetreatReadyAt);
        int storm = g.StormReadyAt;
        Assert.True(storm > farm.State.TickCount);
        farm.Command(CommandType.MergeGroups, fresh.Group, g.Id);
        Assert.Equal(other.RetreatReadyAt, farm.State.Groups[fresh.Group].RetreatReadyAt);
        // Inte heller stormningens vila, som reträtten ger, går att slippa på det sättet.
        Assert.Equal(storm, farm.State.Groups[fresh.Group].StormReadyAt);
        Assert.Equal(StormStatus.Resting, farm.State.StormStatusOf(0, fresh.Group));
        farm.Run(Rules.RestTicks);
        Assert.NotEqual(RetreatStatus.Resting, farm.State.RetreatStatusOf(0, other.Id));
    }

    /// <summary>Den som är hungrig går till bordet först när reträtten är slut, också när den snabba hinner fram långt innan tiden är ute.</summary>
    [Theory]
    [InlineData("rafsbrigaden", 1)]
    [InlineData("rafsbrigaden", 6)]
    [InlineData("flaskkavalleriet", 1)]
    [InlineData("flaskkavalleriet", 6)]
    [InlineData("cykelkaren", 6)]
    public void TheHungryLineUpBeforeTheyEat(string unit, int count)
    {
        var farm = new Farm(width: 60, height: 40);
        var us = Enumerable.Range(0, count).Select(i => farm.State.SpawnSoldier(0, farm.Data.Unit(unit), new TilePoint(28, 20 - count / 2 + i))).ToList();
        var b = farm.State.SpawnSoldier(1, farm.Data.Unit("rafsbrigaden"), new TilePoint(30, 20));
        farm.Run(2);
        farm.State.Groups[b.Group].StillUntil = 100_000;
        farm.Put(farm.PlaceDone("kafferepet", 16, 25), "knackebrod", 10);
        foreach (var p in us) p.Mood = farm.Data.Units[p.Unit].Mood / 3;
        Retreat(farm, us[0]);
        Assert.All(us, p => Assert.True(p.RetreatTicks > 0));
        bool ate = false;
        for (int t = 0; t < 400; t++)
        {
            farm.Run(1);
            foreach (var p in us)
            {
                bool eats = p.Job is PersonJob.ToEat or PersonJob.Eating;
                ate |= eats;
                Assert.False(eats && p.RetreatTicks > 0, $"{p.Id} går och äter mitt i reträtten, efter {t} tick");
            }
        }
        Assert.True(ate, "ingen gick och åt");
    }

    /// <summary>En ny order gäller i stället, och den som har hunnit springa är andfådd ändå.</summary>
    [Fact]
    public void ANewOrderEndsIt()
    {
        foreach (var type in new[] { CommandType.MoveGroup, CommandType.AttackGroup, CommandType.HaltGroup })
        {
            var (farm, a, b) = Duel();
            farm.State.Groups[b.Group].StillUntil = farm.State.TickCount + 100_000;
            Retreat(farm, a);
            farm.Run(Rules.TurnTicks + 10);
            Assert.True(a.RetreatTicks > 0);
            var (x, y) = type switch { CommandType.MoveGroup => (10, 10), CommandType.AttackGroup => (b.Group, 0), _ => (0, 0) };
            farm.Command(type, a.Group, x, y);
            Assert.Equal(0, a.RetreatTicks);
            Assert.True(a.WindedTicks > 0, $"{type}: inte andfådd");
        }
    }

    /// <summary>Under rasten, utan bensin och utan någon fiende i närheten går det inte, och då händer ingenting.</summary>
    [Fact]
    public void WhenItCanNotBeDoneNothingHappens()
    {
        void Stays(Farm farm, Person p, RetreatStatus why)
        {
            Assert.Equal(why, Status(farm, p));
            Retreat(farm, p);
            Assert.Equal(0, p.RetreatTicks);
            Assert.Equal(0, farm.State.Groups[p.Group].RetreatReadyAt);
            Assert.DoesNotContain(farm.State.Events, e => e.Kind == GameEventKind.Retreat);
        }
        var (farm, a, b) = Duel();
        farm.State.Groups[a.Group].StillUntil = farm.State.TickCount + 100;
        Stays(farm, a, RetreatStatus.OnBreak);
        farm.Run(5);
        Assert.Equal(b.Id, a.Foe);

        (farm, a, _) = Duel("traktorn");
        Assert.Equal(RetreatStatus.Ready, Status(farm, a));
        a.Fuel = 0;
        Stays(farm, a, RetreatStatus.NoFuel);

        farm = new Farm(width: 60, height: 40);
        a = farm.State.SpawnSoldier(0, farm.Data.Unit("rafsbrigaden"), new TilePoint(20, 20));
        b = farm.State.SpawnSoldier(1, farm.Data.Unit("rafsbrigaden"), new TilePoint(20 + Rules.Reach + 3, 20));
        farm.Run(1);
        Stays(farm, a, RetreatStatus.NoFoeNear);
        // Grannens grupper lyder inte.
        Assert.Equal(RetreatStatus.NotThisUnit, farm.State.RetreatStatusOf(0, b.Group));
        Assert.Equal(RetreatStatus.NotThisUnit, farm.State.RetreatStatusOf(0, 999));
        Assert.Equal(RetreatStatus.NotThisUnit, farm.State.RetreatStatusOf(0, -1));
    }

    /// <summary>
    /// På söndag förmiddag slår ingen soldat, och då går det inte heller att göra reträtt. Men gässen och hönsen går inte i kyrkan. De
    /// slåss vidare och kan vara låsta, så för dem är det som vanligt.
    /// </summary>
    [Theory]
    [InlineData("gasskvadronen", true)]
    [InlineData("honschocktruppen", true)]
    [InlineData("rafsbrigaden", false)]
    [InlineData("slangbellepojkarna", false)]
    [InlineData("flaskkavalleriet", false)]
    public void OnlyThoseInChurchStayThere(string unit, bool goes)
    {
        var farm = new Farm(width: 60, height: 40);
        while (!farm.State.IsChurchTime) farm.Run(1);
        var a = farm.State.SpawnSoldier(0, farm.Data.Unit(unit), new TilePoint(28, 20));
        var b = farm.State.SpawnSoldier(1, farm.Data.Unit("gasskvadronen"), new TilePoint(29, 20));
        a.Mood = b.Mood = 5000;
        farm.Run(3);
        Assert.True(farm.State.IsChurchTime);
        Assert.Equal(goes ? RetreatStatus.Ready : RetreatStatus.InChurch, Status(farm, a));
        var from = a.Tile;
        Retreat(farm, a);
        Assert.Equal(goes, a.RetreatTicks > 0);
        farm.Run(60);
        Assert.True(goes == GameState.Chebyshev(from, a.Tile) >= 3, $"från {from} till {a.Tile}");
    }

    /// <summary>Algot och Holger går därifrån ändå, kaffedrängen slåss inte och det som är uppställt för gott flyttar sig inte.</summary>
    [Fact]
    public void NotForThoseOnTheirOwn()
    {
        foreach (var u in TestData.Game.Units.Where(u => u.Hero || u.Server || u.Fixed is not null))
        {
            var farm = new Farm(width: 60, height: 40);
            var p = farm.State.SpawnSoldier(0, u, new TilePoint(28, 20));
            farm.State.SpawnSoldier(1, farm.Data.Unit("rafsbrigaden"), new TilePoint(30, 20));
            farm.Run(1);
            Assert.True(RetreatStatus.NotThisUnit == Status(farm, p), u.Id);
        }
    }

    /// <summary>Är det vatten bakom dem springer de snett, och är det vatten åt alla håll blir de kvar.</summary>
    [Fact]
    public void WaterBehindThem()
    {
        var (farm, a, b) = Duel();
        int away = a.Tile.X < b.Tile.X ? -1 : 1;
        for (int y = 0; y < 40; y++) farm.State.Map.SetTerrain(new TilePoint(a.Tile.X + away * 3, y), Terrain.Water);
        // En sjö tre rutor bort, från kant till kant: inte ens snett går det.
        Assert.Equal(RetreatStatus.NoRoom, Status(farm, a));
        // En tjärn: snett går det.
        (farm, a, b) = Duel();
        away = a.Tile.X < b.Tile.X ? -1 : 1;
        for (int y = -1; y <= 1; y++) farm.State.Map.SetTerrain(new TilePoint(a.Tile.X + away * 3, a.Tile.Y + y), Terrain.Water);
        var from = a.Tile;
        farm.State.Groups[b.Group].StillUntil = farm.State.TickCount + 100_000;
        Assert.Equal(RetreatStatus.Ready, Status(farm, a));
        Retreat(farm, a);
        var place = farm.State.Groups[a.Group].Anchor;
        Assert.True(place.Y != from.Y && (place.X - from.X) * away > 0, $"från {from} till {place}");
        farm.RunUntil(() => a.Tile == place, 300, "framme snett bakåt");
    }

    /// <summary>En match som sparas mitt i språnget är samma match när den laddas.</summary>
    [Fact]
    public void ASaveMidRetreatIsTheSameMatch()
    {
        var (farm, a, b) = Duel();
        b.StrikeTimer = 20;
        Retreat(farm, a);
        farm.Run(Rules.TurnTicks + 4);
        Assert.True(a.RetreatTicks > 0);
        var loaded = Sim.Replay.Snapshot.Read<GameState>(Sim.Replay.Snapshot.Write(farm.State, farm.Data), farm.Data);
        Assert.Equal(farm.State.Hash(), loaded.Hash());
        for (int t = 0; t < 600; t++)
        {
            farm.State.Tick(Array.Empty<Command>());
            loaded.Tick(Array.Empty<Command>());
            Assert.True(farm.State.Hash() == loaded.Hash(), $"olika efter {t} tick");
        }
    }
}
