using Hallonkriget.Sim;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Determinism;
using Hallonkriget.Sim.Replay;

namespace Hallonkriget.Net.Tests;

/// <summary>
/// Flera på samma gård: en plats är en människa och en gård är en spelare i simuleringen. Simuleringen ska aldrig märka att de är
/// flera, och gården ska aldrig lämnas åt datorn så länge någon är kvar på den.
/// </summary>
public class SharedFarmTests
{
    private const int Minute = 600;
    private static int Rounds => int.TryParse(Environment.GetEnvironmentVariable("HALLON_LANGKORNING"), out int n) ? n : 1;

    // ---- Lobbyn ----

    /// <summary>Värden, Kalle, Lisa och så vidare, var och en på sin gård.</summary>
    private static Table Lobby(ulong seed, params string[] names)
    {
        var table = new Table(seed, TestData.FourFarms);
        foreach (string name in names)
        {
            table.Join(name);
            table.Run(300);
        }
        return table;
    }

    private static ClientSession Guest(Table table, int seat) => (ClientSession)table.Seats[seat].Session;

    private static void Sit(Table table, int seat, string name)
    {
        table.Seats[seat].Session.Sit(name);
        table.Run(300);
    }

    private static int[] Shares(Table table) => table.Host.Lobby.Slots.Select(s => s.Shares).ToArray();

    [Fact]
    public void WhoSharesAFarmFollowsTheOneWhoHadIt()
    {
        var table = Lobby(1, "Kalle", "Lisa");
        Guest(table, 1).Choose(Faction.Storgarden, true, 1, 4);
        table.Run(300);
        Sit(table, 2, "Kalle");
        Assert.Equal(new[] { -1, -1, 1 }, Shares(table));
        Assert.All(table.Seats, s => Assert.Equal(table.Host.Lobby.Slots, s.Session.Lobby.Slots));

        void Same(Faction faction, byte team, byte color) =>
            Assert.All(new[] { 1, 2 }, i => Assert.Equal((faction, team, color), table.Host.Lobby.Slots[i] is var s ? (s.Faction, s.Team, s.Color) : default));
        Same(Faction.Storgarden, 1, 4);
        Guest(table, 1).Choose(Faction.Torpet, true, 2, 3);
        table.Run(300);
        Same(Faction.Torpet, 2, 3);

        // Lisa väljer inget åt gården, men matchen väntar på att hon är klar.
        Assert.False(table.Host.CanStart);
        Guest(table, 2).Choose(Faction.Storgarden, true, 1, 5);
        Assert.Equal((Faction.Torpet, true), (table.Seats[2].Session.Lobby.Slots[2].Faction, table.Seats[2].Session.Lobby.Slots[2].Ready));
        table.Run(300);
        Same(Faction.Torpet, 2, 3);
        Assert.True(table.Host.CanStart);
    }

    [Fact]
    public void TakingAFarmOfYourOwnAgain()
    {
        var table = Lobby(2, "Kalle", "Lisa");
        Sit(table, 2, "Värden");
        Guest(table, 2).Choose(Faction.Torpet, true);
        table.Run(300);
        Assert.Equal(new[] { -1, -1, 0 }, Shares(table));
        Sit(table, 2, "");
        Assert.Equal(new[] { -1, -1, -1 }, Shares(table));
        Assert.Equal(3, table.Host.Lobby.Slots.Select(s => s.Color).Distinct().Count());
        Assert.False(table.Host.Lobby.Slots[2].Ready);
        // En gång till ändrar inget.
        int revision = table.Host.Lobby.Revision;
        Sit(table, 2, "");
        Assert.Equal(revision, table.Host.Lobby.Revision);
    }

    /// <summary>Går den som hade gården, eller sätter den sig hos någon annan, blir gården nästas och ser ut som förut.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void TheNextOneInheritsTheFarm(bool leaves)
    {
        var table = Lobby(3, "Kalle", "Lisa", "Olle");
        Guest(table, 1).Choose(Faction.Storgarden, true, 2, 5);
        table.Run(300);
        Sit(table, 2, "Kalle");
        Sit(table, 3, "Lisa");
        Assert.Equal(new[] { -1, -1, 1, 1 }, Shares(table));
        if (leaves) table.Seats[1].Session.Leave();
        else table.Seats[1].Session.Sit("Värden");
        table.Run(300);
        Assert.Equal(leaves ? new[] { -1, -1, 1 } : new[] { -1, 0, -1, 2 }, Shares(table));
        var lisa = table.Host.Lobby.Slots.Single(s => s.Name == "Lisa");
        Assert.Equal((Faction.Storgarden, (byte)2, (byte)5), (lisa.Faction, lisa.Team, lisa.Color));
    }

    [Fact]
    public void OneFarmIsNotAMatchButOneFarmAndAComputerIs()
    {
        var table = Lobby(4, "Kalle");
        Sit(table, 1, "Värden");
        Guest(table, 1).Choose(Faction.Torpet, true);
        table.Run(300);
        Assert.False(table.Host.CanStart);
        Assert.True(table.Host.AddComputer(Faction.Storgarden));
        Assert.True(table.Host.CanStart);
        // Laget är gårdens, så ett lag med bara den räcker inte.
        table.Host.SetOwn(Faction.Torpet, 1, 0);
        table.Host.SetComputer(2, Faction.Storgarden, Difficulty.Normal, 1, 3);
        Assert.False(table.Host.CanStart);
    }

    [Fact]
    public void NobodySharesWithAComputerOrWithSomeoneWhoIsNotThere()
    {
        var table = Lobby(5, "Kalle");
        Assert.True(table.Host.AddComputer(Faction.Storgarden));
        table.Run(300);
        foreach (string name in new[] { "Datorn", "Kalle", "Någon annan" })
        {
            Sit(table, 1, name);
            Assert.Equal(new[] { -1, -1, -1 }, Shares(table));
        }
    }

    /// <summary>Värden kan också sätta sig hos någon, och då väljer den.</summary>
    [Fact]
    public void TheHostCanShareTheFarmOfAGuest()
    {
        var table = Lobby(6, "Kalle");
        table.Host.Sit("Kalle");
        Assert.Equal(new[] { 1, -1 }, Shares(table));
        table.Host.SetOwn(Faction.Storgarden, 2, 5);
        Assert.Equal((byte)0, table.Host.Lobby.Slots[0].Team);
        Guest(table, 1).Choose(Faction.Storgarden, true, 1, 4);
        table.Run(300);
        Assert.Equal((Faction.Storgarden, (byte)1, (byte)4), table.Host.Lobby.Slots[0] is var s ? (s.Faction, s.Team, s.Color) : default);
        Assert.True(table.Host.AddComputer(Faction.Torpet, team: 2));
        Assert.True(table.Host.CanStart);
        Assert.True(table.Host.Start(6));
        table.Run(3000);
        Assert.Equal(new[] { 0, 2 }, table.Seats.Select(t => t.Session.You));
        Assert.All(table.Seats, t => Assert.Equal(0, t.Session.Game!.LocalPlayer));
        Assert.Equal(new[] { "Värden\nKalle", "Datorn" }, table.Host.Game!.Replay.Names);
    }

    /// <summary>
    /// En förälder har valt karta och lagt till en dator, och sedan kommer barnet. Då byts kartan till en där alla får en egen gård.
    /// Sätter sig barnet på förälderns gård behövs den inte, och då är det den valda kartan igen.
    /// </summary>
    [Fact]
    public void TheMapThatGrewForAFarmGoesBackWhenItIsShared()
    {
        var table = new Table(15, TestData.Neighbours);
        table.Host.RoomFor = farms => farms <= 4 ? TestData.FourFarms : null;
        string chosen = table.Host.Lobby.MapId;
        Assert.True(table.Host.AddComputer(Faction.Storgarden));
        table.Join("Lina");  // Plats 2 i lobbyn, för datorn har plats 1, men nummer 1 vid provbordet.
        table.Run(500);
        Assert.Equal("fyra", table.Host.Lobby.MapId);
        Sit(table, 1, "Värden");
        Assert.Equal((chosen, 0), (table.Host.Lobby.MapId, Shares(table)[2]));
        // Den som ångrar sig får en egen gård med ett tryck, och då behövs den större kartan igen.
        Sit(table, 1, "");
        Assert.Equal(("fyra", -1), (table.Host.Lobby.MapId, Shares(table)[2]));
        // Lagen syns bara på en karta för fler än två. Är de andra i samma lag måste det gå att ändra, så då ligger den kvar.
        table.Host.SetOwn(Faction.Torpet, 1, 0);
        table.Host.SetComputer(1, Faction.Storgarden, Difficulty.Normal, 1, 1);
        Sit(table, 1, "Värden");
        Assert.Equal(("fyra", false), (table.Host.Lobby.MapId, table.Host.HasEnemies));
        table.Host.SetComputer(1, Faction.Storgarden, Difficulty.Normal, 0, 1);
        Sit(table, 1, "");
        // Har värden själv valt den stora kartan ligger den kvar.
        Assert.True(table.Host.SetMap(TestData.FourFarms));
        Sit(table, 1, "Värden");
        Assert.Equal(("fyra", 0), (table.Host.Lobby.MapId, Shares(table)[2]));
    }

    /// <summary>Kartan bestämmer hur många gårdarna är, inte hur många människorna är. Den som kommer när allt är taget delar med värden.</summary>
    [Fact]
    public void WhenTheFarmsAreTakenTheNextOneSharesWithTheHost()
    {
        var table = Lobby(7, "Kalle", "Lisa", "Olle", "Pelle", "Stina", "Maja", "Nils");
        Assert.Equal(new[] { -1, -1, -1, -1, 0, 0, 0, 0 }, Shares(table));
        Assert.All(table.Seats, s => Assert.Equal(SessionPhase.Lobby, s.Session.Phase));
        Sit(table, 4, "Olle");
        Assert.Equal(3, Shares(table)[4]);
        // Ingen gård är ledig att ta.
        Sit(table, 4, "");
        Assert.Equal(3, Shares(table)[4]);
        var ninth = table.Join("Eva");
        table.Run(500);
        Assert.Equal(GoodbyeReason.LobbyFull, ninth.Session.EndReason);
        table.Seats.Remove(ninth);

        Assert.False(table.Host.SetMap(TestData.Neighbours));
        // Olle går från sin gård, och då blir den Pelles, tills Pelle också sätter sig hos Kalle.
        Sit(table, 2, "Kalle");
        Sit(table, 3, "Kalle");
        Assert.Equal(new[] { -1, -1, 1, 1, -1, 0, 0, 0 }, Shares(table));
        Sit(table, 4, "Lisa");
        Assert.Equal(new[] { -1, -1, 1, 1, 1, 0, 0, 0 }, Shares(table));
        Assert.True(table.Host.SetMap(TestData.Neighbours));
        foreach (int i in Enumerable.Range(1, 7)) Guest(table, i).Choose(Faction.Torpet, true);
        table.Run(500);
        Assert.True(table.Host.Start(7));
        table.Run(10_000);
        Assert.All(table.Seats, s => Assert.Equal(2, s.State.Players.Count));
        Table.AssertSame(table.Seats, 80);
    }

    // ---- Matchen ----

    [Fact]
    public void TwoOnAFarmAgainstAComputer()
    {
        var table = Table.Playing(2, seed: 21, reorder: true, minDelay: 10, maxDelay: 120, farms: new[] { 0, 0 }, computers: 1);
        table.Run(5 * 60_000);
        int until = table.Seats.Min(s => s.Ticks) / 10 * 10;
        Assert.True(until > 4 * Minute);
        Table.AssertSame(table.Seats, until);
        Assert.Equal(new[] { 0, 2 }, table.Seats.Select(s => s.Session.You));
        foreach (var seat in table.Seats)
        {
            Assert.Equal(new[] { false, true }, seat.State.Players.Select(p => p.IsComputer));
            Assert.Equal(0, seat.Session.Game!.LocalPlayer);
            Assert.Empty(seat.TakenOverAt);
        }
        // Båda har styrt samma gård, och reprisen vet inte att de var två.
        var replay = Replay.FromBytes(table.Seats[1].Session.Game!.Replay.ToBytes());
        Assert.All(replay.Commands, c => Assert.Equal(0, c.Player));
        Assert.Equal(new[] { "Värden\nSpelare 1", "Datorn" }, replay.Names);
        Assert.All(table.Seats, s => Assert.True(s.Orders > 20, $"bara {s.Orders} order"));
        Assert.Equal(table.Seats[0].Orders + table.Seats[1].Orders, replay.Commands.Count(c => c.Tick < until) + table.Seats.Sum(s => s.OrdersFrom(until)));
        Assert.Equal(table.Seats[0].Hashes[until], replay.Play(TestData.Game, until).Hash());
    }

    /// <summary>Två mot två där ena laget delar gård. Pratet och pekandet stannar på gården, som i ett lag.</summary>
    [Fact]
    public void TwoAgainstTwoWhereOneTeamShares()
    {
        var table = Lobby(22, "Kalle", "Lisa", "Olle");
        Guest(table, 1).Choose(Faction.Storgarden, true, 2, 1);
        Guest(table, 3).Choose(Faction.Torpet, true, 2, 3);
        table.Host.SetOwn(Faction.Torpet, 1, 0);
        Sit(table, 2, "Värden");
        Guest(table, 2).Choose(Faction.Torpet, true);
        table.Run(300);
        Assert.True(table.Host.Start(22));
        table.Run(2000);
        var (aron, kalle, lisa, olle) = (table.Seats[0], table.Seats[1], table.Seats[2], table.Seats[3]);
        Assert.Equal(new[] { 0, 1, 3, 2 }, table.Seats.Select(s => s.Session.You));
        Assert.Equal(new[] { 0, 1, 0, 2 }, table.Seats.Select(s => (int)s.Session.Game!.LocalPlayer));
        Assert.All(table.Seats, s => Assert.True(s.State.AreTeammates(1, 2) && s.State.AreEnemies(0, 1)));

        lisa.Session.Say("Jag tar djuren", team: true);
        aron.Session.Point(MarkKind.Look, 12, 13);
        olle.Session.Say("Nu går vi", team: true);
        table.Run(1000);
        Assert.Equal(new[] { "Jag tar djuren" }, aron.Heard.Select(h => h.Text));
        Assert.Equal(new[] { "Jag tar djuren" }, lisa.Heard.Select(h => h.Text));
        Assert.Equal(new[] { "Nu går vi" }, kalle.Heard.Select(h => h.Text));
        Assert.Equal(0, Assert.Single(lisa.Marks).Player);
        Assert.Empty(kalle.Marks);
        foreach (var seat in table.Seats) seat.Player = new RandomPlayer(seat.Session.Game!.LocalPlayer, (ulong)seat.Session.You + 5) { Percent = 10 };
        table.Run(120_000);
        Table.AssertSame(table.Seats, table.Seats.Min(s => s.Ticks) / 10 * 10);
    }

    /// <summary>Utan lag är den man delar gård med ändå den enda som ser vart man pekar.</summary>
    [Fact]
    public void PointingReachesTheOneYouShareWithAlsoWithoutTeams()
    {
        var table = Table.Playing(3, seed: 23, farms: new[] { 0, 1, 0 });
        table.Run(2000);
        table.Seats[2].Session.Point(MarkKind.Help, 5, 6);
        table.Seats[2].Session.Say("Hjälp", team: true);
        table.Run(1000);
        Assert.Single(table.Seats[0].Marks);
        Assert.Single(table.Seats[0].Heard);
        Assert.Empty(table.Seats[1].Marks);
        Assert.Empty(table.Seats[1].Heard);
        // Den som inte har någon att peka för pekar för alla, som förut.
        table.Seats[1].Session.Point(MarkKind.Look, 7, 8);
        table.Run(1000);
        Assert.All(new[] { 0, 2 }, i => Assert.Equal(7, table.Seats[i].Marks[^1].X));
    }

    /// <summary>Vad den andra har valt, och vilka order den har gett, når bara den man delar gård med.</summary>
    [Fact]
    public void YouSeeWhatTheOtherHasPickedAndOrdered()
    {
        var table = Table.Playing(4, seed: 24, farms: new[] { 0, 1, 1, 0 });
        table.Run(2000);
        var (aron, kalle, lisa, olle) = (table.Seats[0], table.Seats[1], table.Seats[2], table.Seats[3]);
        foreach (var seat in table.Seats) seat.Player = null;
        table.Run(2000);
        foreach (var seat in table.Seats) seat.MateOrders.Clear();
        olle.Session.Pick(PickKind.Groups, new[] { 4, 7 });
        lisa.Session.Pick(PickKind.Building, new[] { 9 });
        table.Run(500);
        var picked = Assert.Single(aron.Picks);
        Assert.Equal((olle.Session.You, PickKind.Groups), (picked.Player, picked.Kind));
        Assert.Equal(new[] { 4, 7 }, picked.Ids);
        Assert.Equal((lisa.Session.You, PickKind.Building), Assert.Single(kalle.Picks) is var p ? (p.Player, p.Kind) : default);
        Assert.Empty(lisa.Picks);
        Assert.Empty(olle.Picks);

        var at = kalle.State.Buildings.First(b => b.Owner == 1).Entrance;
        kalle.Session.Submit(CommandType.PlanPath, at.X + 1, at.Y + 2);
        table.Run(2000);
        var (who, order) = Assert.Single(lisa.MateOrders);
        Assert.Equal((kalle.Session.You, CommandType.PlanPath, 1), (who, order.Type, order.Player));
        Assert.All(new[] { aron, kalle, olle }, s => Assert.Empty(s.MateOrders));
    }

    /// <summary>Alla order om samma sak i samma tick: den högre platsen gäller, lika hos alla.</summary>
    [Fact]
    public void TheLastOrderCounts()
    {
        var table = Table.Playing(2, seed: 25, minDelay: 10, maxDelay: 10, farms: new[] { 0, 0 }, computers: 1);
        table.Run(3000);
        foreach (var seat in table.Seats) seat.Player = null;
        var house = table.Host.Game!.State.Buildings.First(b => b.Owner == 0);
        table.Seats[1].Session.Submit(CommandType.SetPriority, house.Id, 2);
        table.Run(2000);
        table.Seats[0].Session.Submit(CommandType.SetPriority, house.Id, 0);
        table.Run(2000);
        Assert.Equal(new[] { 2, 0 }, table.Host.Game!.Replay.Commands.Where(c => c.Type == CommandType.SetPriority && c.A == house.Id).TakeLast(2).Select(c => c.B));
        Table.AssertSame(table.Seats, table.Seats.Min(s => s.Ticks) / 10 * 10);
    }

    // ---- När någon försvinner ----

    [Fact]
    public void AnInterruptionStopsTheMatchAndNobodyLosesTheFarm()
    {
        var table = Table.Playing(3, seed: 31, reorder: true, minDelay: 10, maxDelay: 80, farms: new[] { 0, 1, 1 });
        table.Run(60_000);
        var lost = table.Seats[2];
        table.Network.Cut(lost.Transport, 2_000, blocked: true);
        table.Run(15_000);
        int stopped = table.Seats[0].Ticks;
        Assert.Equal(new[] { 2 }, table.Host.WaitingFor);
        table.Network.Unblock(lost.Transport);
        table.RunUntil(() => table.Seats.All(s => s.Ticks >= stopped + Minute), 90_000, "igång igen");
        Table.AssertSame(table.Seats, stopped + Minute);
        Assert.All(table.Seats, s => Assert.Empty(s.TakenOverAt));
    }

    /// <summary>
    /// Den ena går: den andra spelar vidare och datorn rör inte gården. Den andra går också: då tar datorn över. Den som kommer
    /// tillbaka får sin plats på samma gård, och datorn släpper den.
    /// </summary>
    [Fact]
    public void TheComputerWaitsUntilNobodyIsLeft()
    {
        var table = Table.Playing(4, seed: 32, reorder: true, minDelay: 10, maxDelay: 80, farms: new[] { 0, 1, 1, 0 });
        table.Run(60_000);
        var (kalle, lisa) = (table.Seats[1], table.Seats[2]);
        int farm = kalle.Session.Game!.LocalPlayer, first = kalle.Session.You, second = lisa.Session.You;
        Assert.Equal(farm, lisa.Session.Game!.LocalPlayer);

        kalle.Session.Leave();
        table.Seats.Remove(kalle);
        table.RunUntil(() => table.Seats.All(s => s.TakenOverAt.ContainsKey(first)), 5_000, "den första borta");
        int ordersBefore = lisa.Orders, at = lisa.Ticks;
        table.Run(60_000);
        Assert.All(table.Seats, s => Assert.False(s.State.Players[farm].IsComputer));
        Assert.True(lisa.Orders > ordersBefore + 10);
        Assert.Contains(table.Host.Game!.Replay.Commands, c => c.Player == farm && c.Tick > at + 100);

        // Den första kommer tillbaka medan den andra spelar: ingen gård byter ägare, bara platsen.
        var back = table.Join("Spelare 1");
        table.RunUntil(() => table.Seats.All(s => s.ReturnedAt.ContainsKey(first)), 60_000, "den första tillbaka");
        back.Player = new RandomPlayer((byte)farm, 71);
        Assert.Equal((first, farm), (back.Session.You, back.Session.Game!.LocalPlayer));
        table.Run(30_000);
        Assert.True(back.Orders > 0);
        Assert.DoesNotContain(table.Host.Game!.Replay.Commands, c => c.Type is CommandType.ComputerTakeover or CommandType.HumanReturns);

        // Nu går båda, en i taget.
        foreach (var seat in new[] { lisa, back })
        {
            Assert.All(table.Seats, s => Assert.False(s.State.Players[farm].IsComputer));
            seat.Session.Leave();
            table.Seats.Remove(seat);
            table.Run(5_000);
        }
        Assert.All(table.Seats, s => Assert.True(s.State.Players[farm].IsComputer));
        Assert.Single(table.Host.Game!.Replay.Commands, c => c.Type == CommandType.ComputerTakeover);

        var again = table.Join("Spelare 2");
        table.RunUntil(() => table.Seats.All(s => s.ReturnedAt.ContainsKey(second)), 90_000, "den andra tillbaka");
        again.Player = new RandomPlayer((byte)farm, 72);
        Assert.All(table.Seats, s => Assert.False(s.State.Players[farm].IsComputer));
        int until = table.Seats.Min(s => s.Ticks) + Minute;
        table.RunUntil(() => table.Seats.All(s => s.Ticks >= until), 90_000, "en minut till");
        Table.AssertSame(table.Seats, until);
        var replay = Replay.FromBytes(again.Session.Game!.Replay.ToBytes());
        Assert.Equal(again.Hashes[until / 10 * 10], replay.Play(TestData.Game, until / 10 * 10).Hash());
    }

    /// <summary>Båda försvinner på en gång. Datorn tar över en gång, på samma tick hos alla, och lämnar gården till den första som kommer.</summary>
    [Fact]
    public void BothVanishAtOnce()
    {
        var table = Table.Playing(3, seed: 33, minDelay: 10, maxDelay: 60, farms: new[] { 0, 1, 1 });
        table.Run(30_000);
        var gone = table.Seats.Skip(1).ToList();
        foreach (var seat in gone)
        {
            table.Network.Cut(seat.Transport, 1_000, blocked: true);
            table.Seats.Remove(seat);
        }
        table.Run(28_000);
        Assert.False(table.Host.Game!.State.Players[1].IsComputer);
        // Den enas sista lista kan ha kommit ett steg längre än den andras. Matchen väntar ändå bara en gång.
        table.RunUntil(() => table.Host.Game!.State.Players[1].IsComputer, 5_000, "datorn har gården");
        Assert.Equal(new[] { 1, 2 }, table.Seats[0].TakenOverAt.Keys.OrderBy(p => p));
        Assert.Single(table.Host.Game!.Replay.Commands, c => c.Type == CommandType.ComputerTakeover);

        var back = table.Join("Spelare 2");
        table.RunUntil(() => table.Seats.All(s => s.ReturnedAt.ContainsKey(2)), 60_000, "den ena tillbaka");
        Assert.All(table.Seats, s => Assert.False(s.State.Players[1].IsComputer));
        var other = table.Join("Spelare 1");
        table.RunUntil(() => table.Seats.All(s => s.ReturnedAt.ContainsKey(1)), 60_000, "den andra tillbaka");
        Assert.Single(table.Host.Game!.Replay.Commands, c => c.Type == CommandType.HumanReturns);
        (back.Player, other.Player) = (new RandomPlayer(1, 5), new RandomPlayer(1, 6));
        int until = table.Seats.Min(s => s.Ticks) + Minute;
        table.RunUntil(() => table.Seats.All(s => s.Ticks >= until), 90_000, "en minut till");
        Table.AssertSame(table.Seats, until);
        Assert.True(back.Orders > 0 && other.Orders > 0);
    }

    /// <summary>
    /// Två på samma gård försvinner, den andra strax efter den första eller en stund senare, och värden är kvar. Säger spelet att datorn
    /// tar över gården om så många sekunder ska det också hända då, hos alla. Förut togs den ena över först, och sedan väntade matchen
    /// en halv minut till på den andra, vars listor räckte några steg längre.
    /// </summary>
    [Theory, InlineData(0), InlineData(700), InlineData(9_000), InlineData(24_000)]
    public void TheComputerTakesTheFarmWhenTheGameSaysSo(int laterMs)
    {
        var table = Table.Playing(4, seed: 45, minDelay: 10, maxDelay: 60, farms: new[] { 0, 1, 1, 2 });
        table.Run(30_000);
        var gone = table.Seats.Skip(1).Take(2).ToList();
        for (int i = 0; i < 2; i++)
        {
            if (i == 1) table.Run(laterMs);
            table.Network.Cut(gone[i].Transport, 500, blocked: true);
            table.Seats.Remove(gone[i]);
            if (i == 0) table.Run(250);
        }
        table.RunUntil(() => table.Host.StalledMs > 1_000, 5_000, "stilla");
        table.RunUntil(() => table.Seats.All(s => s.Session.PatienceLeftMs >= 0 && !s.Session.FarmsGoOn), 5_000, "beskedet framme");
        var promised = table.Seats.Select(s => table.Network.Now + s.Session.PatienceLeftMs).ToArray();
        while (!table.Host.Game!.State.Players[1].IsComputer)
        {
            Assert.All(table.Seats, s => Assert.False(s.Session.PatienceLeftMs > 0 && s.Session.FarmsGoOn, "nu säger spelet att matchen går vidare"));
            Assert.True(table.Network.Now < promised.Max() + 3_000, $"{table.Network.Now - promised.Max()} ms efter det spelet sa, och datorn har inte gården");
            table.Run(16);
        }
        Assert.All(promised, at => Assert.InRange(table.Network.Now - at, -1_000, 1_000));
        // Ingen fick kortare tid på sig än en halv minut.
        Assert.True(table.Host.StalledMs == 0 && promised.Min() > 30_000 + laterMs);
        Assert.Single(table.Host.Game!.Replay.Commands, c => c.Type == CommandType.ComputerTakeover);
        table.Run(5_000);
        Table.AssertSame(table.Seats, table.Seats.Min(s => s.Ticks) / 10 * 10);
    }

    /// <summary>Knappen "Låt datorn ta över" ger datorn gården med ett tryck, vem som än trycker, när båda på den är borta.</summary>
    [Theory, InlineData(0), InlineData(1)]
    public void OnePressGivesTheFarmToTheComputer(int who)
    {
        var table = Table.Playing(4, seed: 46, minDelay: 10, maxDelay: 60, farms: new[] { 0, 1, 1, 2 });
        table.Run(30_000);
        foreach (var seat in table.Seats.Skip(1).Take(2).ToList())
        {
            table.Network.Cut(seat.Transport, 500, blocked: true);
            table.Seats.Remove(seat);
            table.Run(250);
        }
        table.RunUntil(() => table.Seats.All(s => s.Session.PatienceLeftMs >= 0 && s.Session.StalledMs > 1_000 && !s.Session.FarmsGoOn), 8_000, "beskedet framme");
        table.Seats[who].Session.Request(Wish.LetComputer);
        table.Run(2_000);
        Assert.All(table.Seats, s => Assert.True(s.State.Players[1].IsComputer && s.Session.StalledMs == 0));
        Assert.Single(table.Host.Game!.Replay.Commands, c => c.Type == CommandType.ComputerTakeover);
    }

    /// <summary>
    /// Den ena är borta för gott, och den andra tappar kontakten en stund och kommer tillbaka. Den har kvar gården, och matchen väntar
    /// inte längre på den första när dess halva minut är ute.
    /// </summary>
    [Fact]
    public void WhoComesBackInTimeKeepsTheFarm()
    {
        var table = Table.Playing(4, seed: 47, minDelay: 10, maxDelay: 60, farms: new[] { 0, 1, 1, 2 });
        table.Run(30_000);
        var (gone, back) = (table.Seats[1], table.Seats[2]);
        table.Network.Cut(gone.Transport, 500, blocked: true);
        table.Seats.Remove(gone);
        table.Run(20_000);
        table.Network.Cut(back.Transport, 500, blocked: true);
        table.Run(18_000);
        Assert.True(table.Host.StalledMs > 30_000);
        Assert.Empty(table.Seats[0].TakenOverAt);
        table.Network.Unblock(back.Transport);
        int until = table.Seats[0].Ticks + 600;
        table.RunUntil(() => table.Seats.All(s => s.Ticks >= until), 75_000, "igång igen");
        Assert.All(table.Seats, s => Assert.Equal(new[] { 1 }, s.TakenOverAt.Keys));
        Assert.All(table.Seats, s => Assert.False(s.State.Players[1].IsComputer));
        Table.AssertSame(table.Seats, until / 10 * 10);
    }

    /// <summary>
    /// Värden och Spelare 2 delar gård, och båda försvinner. Ingen är kvar där, så datorn tar över den när tiden är ute, och det ska
    /// alla få veta: också när den döda värdens listor räcker längre än den andras, så att matchen bara väntar på Spelare 2.
    /// </summary>
    [Fact]
    public void ADeadHostDoesNotKeepTheFarmGoing()
    {
        var table = Table.Playing(4, seed: 44, minDelay: 10, maxDelay: 60, farms: new[] { 0, 1, 0, 1 });
        table.Run(30_000);
        var lost = table.Seats[2];
        lost.Frozen = true;
        table.RunUntil(() => table.Host.StalledMs > 1_000, 5_000, "stilla");
        Assert.Equal(new[] { 2 }, table.Host.WaitingFor);
        Assert.True(table.Host.FarmsGoOn);
        table.Network.Kill(table.Seats[0].Transport);
        table.Seats.RemoveAt(0);
        table.Seats.Remove(lost);
        table.RunUntil(() => table.Seats[0].Session.IsHost && table.Host.GatheringFor is [2] && table.Seats.All(s => s.Session.PatienceLeftMs >= 0), 60_000, "väntar");
        Assert.All(table.Seats, s => Assert.Equal(new[] { 2 }, s.Session.WaitingFor));
        Assert.All(table.Seats, s => Assert.False(s.Session.FarmsGoOn));
        table.RunUntil(() => table.Seats.All(s => s.State.Players[0].IsComputer), 40_000, "datorn har gården");
    }

    /// <summary>
    /// Värden dör, och ibland någon till, med gårdarna delade på måfå. Medan den nya värden väntar in de andra ska den och gästerna
    /// säga samma sak: vem de väntar på, och vad som händer när tiden är ute. Den som lämnar under tiden väntar ingen på.
    /// </summary>
    [Fact]
    public void EveryoneHearsTheSameWhileTheNewHostWaits()
    {
        var wrong = new System.Collections.Concurrent.ConcurrentBag<string>();
        int compared = 0;
        Parallel.For(0, Math.Max(1, Rounds) * 40, i =>
        {
            // Frön som ligger intill varandra börjar likadant.
            var rng = new Rng((ulong)(i + 1) * 0x9E3779B97F4A7C15);
            int players = rng.Range(3, 6);
            int count = rng.Range(2, Math.Min(players, 4));
            var farms = Enumerable.Range(0, players).Select(p => p < count ? p : rng.Next(count)).ToArray();
            var table = Table.Playing(players, (ulong)(300 + i), minDelay: 10, maxDelay: rng.Range(40, 200), farms: farms);
            table.Run(rng.Range(5_000, 15_000));
            var gone = table.Seats.Skip(2).Where(_ => rng.Chance(45)).ToList();
            void Lose(Seat seat)
            {
                table.Network.Cut(seat.Transport, 300, blocked: true);
                table.Seats.Remove(seat);
                table.Run(rng.Range(0, 400));
            }
            // Den som försvinner efter värden har skickat fler listor än den, och då är det värdens som saknas först.
            var after = gone.Where(_ => rng.Chance(50)).ToList();
            foreach (var seat in gone.Except(after)) Lose(seat);
            if (rng.Chance(50)) table.Network.Kill(table.Seats[0].Transport);
            else table.Host.Dispose();
            table.Seats.RemoveAt(0);
            foreach (var seat in after) Lose(seat);
            string? before = null;
            // Ibland trycker en gäst Lämna medan den nya värden väntar på någon annan.
            int leavesAt = table.Seats.Count > 2 && rng.Chance(40) ? rng.Range(0, 25_000) : -1;
            for (int t = 0; t < 90_000; t += 240)
            {
                table.Run(240);
                if (leavesAt >= 0 && t >= leavesAt && table.Seats[0].Session.IsHost && table.Host.GatheringFor.Count > 0 && table.Seats[^1].Session.Connected)
                {
                    table.Seats[^1].Session.Leave();
                    gone.Add(table.Seats[^1]);
                    table.Seats.RemoveAt(table.Seats.Count - 1);
                    leavesAt = -1;
                }
                if (!table.Seats[0].Session.IsHost || table.Host.GatheringFor.Count == 0 || table.Seats.Any(s => !s.Session.Connected || s.Session.PatienceLeftMs < 0))
                {
                    before = null;
                    continue;
                }
                var said = table.Seats.Select(s => $"väntar på {string.Join(",", s.Session.Awaited)}, {(s.Session.FarmsGoOn ? "går vidare" : "datorn tar")}").ToList();
                if (said.Count > 1) Interlocked.Increment(ref compared);
                // Ett nytt besked är en stund på väg till gästerna.
                string? differs = said.Distinct().Count() > 1 ? string.Join(" | ", said) : null;
                if (differs is not null && differs == before) wrong.Add($"{i}: gårdar {string.Join("", farms)}, borta {string.Join(",", gone.Select(s => s.Session.Game?.LocalSeat))}: {differs}");
                before = differs;
            }
        });
        Assert.True(compared > 100, $"bara {compared} jämförelser");
        Assert.True(wrong.IsEmpty, $"{wrong.Count} av {compared}:\n{string.Join("\n", wrong.Distinct().Order().Take(12))}");
    }

    /// <summary>Värden delar gård och går, eller dör. Den andra sköter gården, och den som står på tur blir värd.</summary>
    [Theory]
    [InlineData(41, false)]
    [InlineData(42, true)]
    [InlineData(43, true)]
    public void TheHostSharesAndDisappears(ulong seed, bool dies)
    {
        var table = Table.Playing(4, seed, reorder: true, minDelay: 10, maxDelay: 120, farms: new[] { 0, 1, 0, 2 });
        table.Run(45_000);
        int stopped = table.Seats[0].Ticks;
        var mate = table.Seats[2];
        if (dies) table.Network.Kill(table.Seats[0].Transport);
        else table.Host.Dispose();
        table.Seats.RemoveAt(0);
        table.RunUntil(() => table.Seats.All(s => s.Ticks >= stopped + 3 * Minute), 400_000, "igång igen");
        Table.AssertSame(table.Seats, stopped + 3 * Minute);
        foreach (var seat in table.Seats)
        {
            Assert.Equal(1, seat.Session.HostSeat);
            Assert.Equal(new[] { 0 }, seat.TakenOverAt.Keys);
            Assert.All(seat.State.Players, p => Assert.False(p.IsComputer));
        }
        Assert.Equal(0, mate.Session.Game!.LocalPlayer);
        Assert.Contains(table.Seats[0].Session.Game!.Replay.Commands, c => c.Player == 0 && c.Tick > stopped + 100);
        if (dies) return;

        // Den som är borta tar ingen med sig till nästa match: den som delade med den har gården för sig själv.
        var host = (HostSession)table.Seats[0].Session;
        Assert.True(host.BackToLobby());
        table.RunUntil(() => table.Seats.All(s => s.Session.Phase == SessionPhase.Lobby), 10_000, "i lobbyn");
        Assert.All(host.Lobby.Slots, s => Assert.Equal(-1, s.Shares));
        Assert.Equal(3, host.Lobby.Slots.Count);
    }

    /// <summary>Två på en gård, och ingen annan människa: värden går, och kompisen spelar vidare mot datorn.</summary>
    [Fact]
    public void TheMateBecomesTheHost()
    {
        var table = Table.Playing(2, seed: 44, farms: new[] { 0, 0 }, computers: 1);
        table.Run(20_000);
        table.Host.Dispose();
        table.Seats.RemoveAt(0);
        int stopped = table.Seats[0].Ticks;
        table.Run(60_000);
        var left = table.Seats[0];
        Assert.True(left.Session.IsHost);
        Assert.Equal((2, 2), (left.Session.You, left.Session.HostSeat));
        Assert.True(left.Ticks > stopped + 400);
        Assert.False(left.State.Players[0].IsComputer);
        Assert.True(left.Session.InControl);
    }

    [Fact]
    public void TheSameGroupSharesInTheNextMatchToo()
    {
        var table = Table.Playing(4, seed: 45, farms: new[] { 0, 1, 1, 0 });
        table.Run(10_000);
        Assert.True(table.Host.BackToLobby());
        table.RunUntil(() => table.Seats.All(s => s.Session.Phase == SessionPhase.Lobby), 10_000, "i lobbyn");
        var slots = table.Host.Lobby.Slots;
        Assert.Equal(new[] { "Värden", "Spelare 1", "Spelare 2", "Spelare 3" }, slots.Select(s => s.Name));
        Assert.Equal(new[] { -1, -1, 1, 0 }, Shares(table));
        foreach (var seat in table.Seats) seat.Hashes.Clear();
        foreach (int i in new[] { 1, 2, 3 }) Guest(table, i).Choose(Faction.Torpet, true);
        table.Run(500);
        Assert.True(table.Host.Start(46));
        table.Run(20_000);
        Assert.Equal(new[] { 0, 1, 1, 0 }, table.Seats.Select(s => (int)s.Session.Game!.LocalPlayer));
        Table.AssertSame(table.Seats, table.Seats.Min(s => s.Ticks) / 10 * 10);
    }

    // ---- Låsteget ----

    private static Replay Setup() => new(1, TestData.Neighbours,
        new[] { new PlayerSetup(Faction.Torpet, IsComputer: false), new PlayerSetup(Faction.Storgarden, IsComputer: true) }, TestData.Game.Fingerprint);

    /// <summary>Fel om vem som sitter var ska upptäckas när matchen börjar, inte mitt i den.</summary>
    [Fact]
    public void SeatsThatDoNotFitTheMatchAreRefused()
    {
        Assert.Equal(2, new Lockstep(TestData.Game, Setup(), 0).SeatCount);
        Assert.Equal(3, new Lockstep(TestData.Game, Setup(), 2, new byte[] { 0, 1, 0 }).SeatCount);
        foreach (var farms in new[] { new byte[] { 0 }, new byte[] { 1, 0 }, new byte[] { 0, 1, 2 }, new byte[] { 0, 1, 1 } })
            Assert.Throws<ArgumentException>(() => new Lockstep(TestData.Game, Setup(), 0, farms));
        Assert.Throws<ArgumentException>(() => new Lockstep(TestData.Game, Setup(), 3, new byte[] { 0, 1, 0 }));
        // En datorspelare har ingen människa som ser matchen därifrån.
        Assert.Throws<ArgumentException>(() => new Lockstep(TestData.Game, Setup(), 0, new byte[] { 0, 1, 0, 0, 0, 0, 0, 0, 0 }));
    }
}
