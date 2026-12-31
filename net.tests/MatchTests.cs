using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Replay;

namespace Hallonkriget.Net.Tests;

/// <summary>Hela matcher i minnet: låsteget, avvikelser, den som tappar kontakten och datorn som tar över.</summary>
public class MatchTests
{
    private const int TenMinutes = 10 * 60 * 10;

    [Fact]
    public void FourPlayersTenMinutesWithDelayAndReordering()
    {
        var table = Table.Playing(4, seed: 1958, reorder: true, minDelay: 20, maxDelay: 140);
        table.RunUntil(() => table.Seats.All(s => s.Ticks >= TenMinutes), 12 * 60_000, "tio minuter spelade");

        Table.AssertSame(table.Seats, TenMinutes);
        Assert.All(table.Seats, s => Assert.Equal(-1, s.Session.DesyncTick));
        // Annars prövar testet ingenting.
        Assert.True(table.Network.Reordered > 1000, $"{table.Network.Reordered} omkastade meddelanden");
        var state = table.Seats[0].State;
        for (byte p = 0; p < 4; p++)
        {
            Assert.True(table.Host.Game!.Replay.Commands.Count(c => c.Player == p) > 200);
            Assert.True(state.Buildings.Count(b => b.Owner == p) > 5, $"spelare {p} placerade nästan inget");
        }
        int done = state.Buildings.Count(b => b.Stage == BuildingStage.Done);
        Assert.True(done > 12, $"{done} färdiga byggnader");
        // Reprisen hos en klient spelar upp samma match.
        var bytes = table.Seats[3].Session.Game!.Replay.ToBytes();
        Assert.Equal(table.Seats[0].Hashes[TenMinutes], Replay.FromBytes(bytes).Play(TestData.Game, TenMinutes).Hash());
    }

    /// <summary>Två människor och två datorer på Stora slaget, tills det är avgjort. Alla ser samma vinnare i samma tick.</summary>
    [Fact]
    public void ABattlefieldIsPlayedToTheLastMan()
    {
        var table = Table.Playing(2, seed: 1958, map: TestData.Battlefield(4), reorder: true, minDelay: 20, maxDelay: 140, computers: 2);
        var won = new int[2];
        for (int i = 0; i < 2; i++)
        {
            int at = i;
            table.Seats[i].AfterTick = s => { if (won[at] == 0 && s.Winner >= 0) won[at] = s.TickCount; };
        }
        table.RunUntil(() => won.All(t => t > 0), 30 * 60_000, "avgjort");
        Assert.All(table.Seats, s => Assert.True(s.State.IsBattlefield));
        Assert.Equal(won[0], won[1]);
        Assert.Equal(table.Seats[0].State.Winner, table.Seats[1].State.Winner);
        Table.AssertSame(table.Seats, won[0] / 10 * 10);
        Assert.All(table.Seats, s => Assert.Equal(-1, s.Session.DesyncTick));
    }

    [Fact]
    public void AMatchKeepsNormalSpeed()
    {
        var table = Table.Playing(4, seed: 5, minDelay: 10, maxDelay: 60);
        long start = table.Network.Now;
        table.Run(120_000);
        long expected = (table.Network.Now - start) / 100;
        foreach (var seat in table.Seats) Assert.InRange(seat.Ticks, expected - 20, expected + 5);
    }

    /// <summary>Ett kommando körs på samma tick hos alla, när försprånget har gått, och det är det tick som sessionen lovade.</summary>
    [Fact]
    public void ACommandRunsWhenTheLeadHasPassed()
    {
        var table = Table.Playing(2, seed: 3, map: TestData.Neighbours);
        foreach (var seat in table.Seats) seat.Player = null;
        var client = table.Seats[1];
        table.RunUntil(() => client.Ticks == 101, 20_000, "framme vid tick 101");
        int promised = client.Session.Game!.NextCommandTick;
        Assert.InRange(promised, 101, 103);
        client.Session.Submit(CommandType.PlanPath, 70, 30);
        table.RunUntil(() => table.Seats.All(s => s.Ticks > 120), 20_000, "förbi tick 120");
        foreach (var seat in table.Seats)
        {
            var command = Assert.Single(seat.Session.Game!.Replay.Commands);
            Assert.Equal(new Command(promised, 1, CommandType.PlanPath, 70, 30), command);
        }
    }

    [Fact]
    public void APlantedErrorIsFoundAtTheRightTick()
    {
        var table = Table.Playing(4, seed: 12, reorder: true, minDelay: 10, maxDelay: 90);
        table.Seats[2].AfterTick = s => { if (s.TickCount == 1234) s.Rng.NextULong(); };
        table.RunUntil(() => table.Seats.All(s => s.Session.Phase == SessionPhase.Desynced), 200_000, "stannat");
        table.Run(1000);

        int stopped = table.Seats[0].Ticks;
        foreach (var seat in table.Seats)
        {
            Assert.Equal(1240, seat.Session.DesyncTick);
            Assert.Single(seat.Desyncs);
            Assert.InRange(seat.Ticks, 1240, 1260);
        }
        table.Run(5000);
        Assert.Equal(stopped, table.Seats[0].Ticks);

        // Repriserna som spelarna sparar räcker för att hitta felet och vem som räknade fel.
        var c = ReplayComparison.Compare(table.Seats[0].Session.Game!.Replay, table.Seats[2].Session.Game!.Replay, TestData.Game);
        Assert.Equal(-1, c.FirstCommandTick);
        Assert.Equal(1240, c.FirstChecksumTick);
        Assert.Equal(1230, c.LastEqualChecksumTick);
        Assert.Equal(-1, c.FirstWrongInA);
        Assert.Equal(1240, c.FirstWrongInB);
    }

    [Fact]
    public void EveryoneWaitsForAPlayerWhoStandsStill()
    {
        var table = Table.Playing(3, seed: 21);
        table.Run(30_000);
        table.Seats[2].Frozen = true;
        table.Run(5_000);
        int tick = table.Seats[0].Ticks;
        foreach (var seat in table.Seats.Take(2))
        {
            Assert.Equal(new[] { 2 }, seat.Session.WaitingFor);
            Assert.InRange(seat.Session.StalledMs, 4_000, 5_000);
        }
        table.Run(5_000);
        Assert.Equal(tick, table.Seats[0].Ticks);

        table.Seats[2].Frozen = false;
        table.Run(10_000);
        Assert.All(table.Seats, s => Assert.True(s.Ticks > tick + 80));
        Assert.All(table.Seats, s => Assert.Empty(s.Session.WaitingFor));
        Table.AssertSame(table.Seats, tick);
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(8_000, false)]
    [InlineData(0, true)]
    [InlineData(8_000, true)]
    public void APlayerWhoLosesContactCatchesUp(int hostNoticesAfterMs, bool reorder)
    {
        var table = Table.Playing(4, seed: 77, reorder: reorder, minDelay: 10, maxDelay: 80);
        table.Run(60_000);
        var lost = table.Seats[2];
        table.Network.Cut(lost.Transport, hostNoticesAfterMs, blocked: true);
        table.Run(12_000);
        int stopped = table.Seats[0].Ticks;
        Assert.Equal(new[] { 2 }, table.Seats[0].Session.WaitingFor);
        Assert.False(lost.Session.Connected);
        table.Run(3_000);
        Assert.Equal(stopped, table.Seats[0].Ticks);

        table.Network.Unblock(lost.Transport);
        table.RunUntil(() => table.Seats.All(s => s.Ticks >= stopped + 600), 90_000, "igång igen");
        Table.AssertSame(table.Seats, stopped + 600);
        Assert.All(table.Seats, s => Assert.False(s.State.Players[2].IsComputer));
        Assert.All(table.Seats, s => Assert.Equal(-1, s.Session.DesyncTick));
    }

    /// <summary>Spelet kraschade: en ny process utan minne får hela matchen och räknar ikapp från början.</summary>
    [Fact]
    public void APlayerWhoRestartsTheGameCatchesUpFromTheStart()
    {
        var table = Table.Playing(3, seed: 99, reorder: true, minDelay: 10, maxDelay: 60);
        table.Run(180_000);
        var crashed = table.Seats[1];
        table.Network.Cut(crashed.Transport, hostNoticesAfterMs: 6_000, blocked: true);
        table.Seats.RemoveAt(1);
        table.Run(10_000);
        int stopped = table.Seats[0].Ticks;

        var back = table.Join("Spelare 1");
        long start = table.Network.Now;
        table.RunUntil(() => back.Ticks >= stopped, 20_000, "ikapp");
        Assert.True(table.Network.Now - start < 10_000, $"det tog {table.Network.Now - start} ms");
        Assert.Equal(1, back.Session.Game!.LocalPlayer);
        back.Player = new RandomPlayer(1, 4711);
        table.RunUntil(() => table.Seats.All(s => s.Ticks >= stopped + 600), 90_000, "igång igen");
        Table.AssertSame(table.Seats, stopped + 600);
        Assert.Contains(table.Host.Game!.Replay.Commands, c => c.Player == 1 && c.Tick > stopped + 10);
    }

    /// <summary>
    /// Heter två likadant blir den andra "Kalle 2" i lobbyn. Den som startade om spelet säger ändå bara Kalle, och ska få sin
    /// egen plats fast den första Kalle, eller värden, sitter kvar på sin.
    /// </summary>
    [Theory, InlineData("Kalle", "Kalle 2"), InlineData("Värden", "Värden 2"), InlineData("Kalle med ett långt n", "Kalle med ett lång 2")]
    public void TheSecondWithTheSameNameAlsoGetsTheFarmBack(string name, string numbered)
    {
        var table = new Table(98, TestData.FourFarms);
        table.Join(name == "Värden" ? "Kalle" : name);
        table.Run(1000);
        table.Join(name);
        table.Run(1000);
        Assert.Equal(numbered, table.Host.Lobby.Slots[2].Name);
        foreach (var seat in table.Seats.Skip(1)) ((ClientSession)seat.Session).Choose(Sim.Faction.Torpet, ready: true);
        table.RunUntil(() => table.Host.CanStart, 20_000, "alla klara");
        Assert.True(table.Host.Start(98));
        table.Run(20_000);
        table.Network.Cut(table.Seats[2].Transport, hostNoticesAfterMs: 6_000, blocked: true);
        table.Seats.RemoveAt(2);
        table.Run(10_000);
        int stopped = table.Seats[0].Ticks;

        var back = table.Join(name);
        table.RunUntil(() => back.Ticks >= stopped, 20_000, "ikapp");
        Assert.Equal(2, back.Session.Game!.LocalPlayer);
        table.RunUntil(() => table.Seats.All(s => s.Ticks >= stopped + 100), 30_000, "igång igen");
    }

    /// <summary>
    /// Är både "Kalle" och "Kalle 2" borta säger båda Kalle när de kommer tillbaka. Var och en ska ändå få sin egen gård, vem som än
    /// kommer först: värden känner igen datorn de satt vid.
    /// </summary>
    [Theory, InlineData(1), InlineData(2)]
    public void BothWithTheSameNameGetTheirOwnFarmBack(int first)
    {
        var table = new Table(99, TestData.FourFarms);
        for (int i = 0; i < 2; i++)
        {
            table.Join("Kalle");
            table.Run(1000);
        }
        foreach (var seat in table.Seats.Skip(1)) ((ClientSession)seat.Session).Choose(Sim.Faction.Torpet, ready: true);
        table.RunUntil(() => table.Host.CanStart, 20_000, "alla klara");
        Assert.True(table.Host.Start(99));
        table.Run(20_000);
        var gone = table.Seats.ToArray();
        foreach (var seat in gone.Skip(1))
        {
            table.Network.Cut(seat.Transport);
            table.Seats.Remove(seat);
        }
        table.Run(5_000);
        int stopped = table.Seats[0].Ticks;

        foreach (int seat in new[] { first, 3 - first })
        {
            var back = table.Join("Kalle", sameMachineAs: gone[seat]);
            table.RunUntil(() => back.Ticks >= stopped, 20_000, "ikapp");
            Assert.Equal(seat, back.Session.Game!.LocalPlayer);
        }
        table.RunUntil(() => table.Seats.All(s => s.Ticks >= stopped + 100), 30_000, "igång igen");
        Table.AssertSame(table.Seats, stopped / 10 * 10);
    }

    public static TheoryData<string, int> NamesAndOrders()
    {
        var all = new TheoryData<string, int>();
        foreach (int length in new[] { 5, 18, 19, 20 })
            foreach (int first in new[] { 0, 2, 3 }) all.Add("Kalle och Lisa hemma"[..length], first);
        return all;
    }

    /// <summary>
    /// Kalle och Kalle 2 sitter bakom samma router när värden går, och en tredje blir värd. Den nya värden känner inte deras nummer, bara
    /// namnen. Båda kommer samtidigt, eller så kommer den ena fram (first) och är sedan tyst en stund, och då kommer den andra. Var och en
    /// ska till sin egen gård: ingen får den andras, och ingen får hej då. Ett namn får vara 20 tecken, och där ska tvåan få plats.
    /// </summary>
    [Theory, MemberData(nameof(NamesAndOrders))]
    public void TwoWithTheSameNameAndAddressKeepTheirFarmsAtANewHost(string name, int first)
    {
        var table = new Table(97, TestData.FourFarms);
        table.Join("Spelare 1");
        table.Run(1000);
        var kalle = table.Join(name);
        table.Run(1000);
        table.Join(name, sameMachineAs: kalle);
        table.Run(1000);
        foreach (var seat in table.Seats.Skip(1)) ((ClientSession)seat.Session).Choose(Sim.Faction.Torpet, ready: true);
        table.RunUntil(() => table.Host.CanStart, 20_000, "alla klara");
        Assert.EndsWith(" 2", table.Host.Lobby.Slots[3].Name);
        Assert.True(table.Host.Start(97));
        table.Run(20_000);
        var both = table.Seats.Skip(2).ToArray();
        var (one, two) = first == 3 ? (both[1], both[0]) : (both[0], both[1]);
        two.Frozen = first > 0;
        table.Host.Dispose();
        table.Seats.RemoveAt(0);
        if (first > 0)
        {
            table.RunUntil(() => table.Seats[0].Session.IsHost && !table.Host.GatheringFor.Contains(first), 10_000, "framme, den första");
            one.Frozen = true;
            table.Run(4_000);
            two.Frozen = false;
            table.Run(3_000);
            one.Frozen = false;
        }
        int until = table.Seats.Max(s => s.Ticks) + 300;
        table.RunUntil(() => table.Seats.All(s => s.Ticks >= until), 90_000, "igång igen");
        Assert.Equal(new[] { 2, 3 }, both.Select(s => (int)s.Session.Game!.LocalSeat));
        Assert.All(table.Seats, s => Assert.Equal(new[] { 0 }, s.TakenOverAt.Keys));
        Table.AssertSame(table.Seats, until / 10 * 10);
    }

    [Fact]
    public void TheComputerTakesOverAfterThirtySecondsOnTheSameTickForAll()
    {
        var table = Table.Playing(4, seed: 31, reorder: true, minDelay: 10, maxDelay: 120);
        table.Run(120_000);
        var gone = table.Seats[3];
        table.Network.Cut(gone.Transport, hostNoticesAfterMs: 5_000, blocked: true);
        table.Seats.Remove(gone);
        table.Run(25_000);
        int stopped = table.Seats[0].Ticks;
        Assert.All(table.Seats, s => Assert.Empty(s.TakenOverAt));
        table.RunUntil(() => table.Seats.All(s => s.Ticks > stopped), 7_000, "igång igen");
        table.RunUntil(() => table.Seats.All(s => s.Ticks >= stopped + 1800), 200_000, "spelat tre minuter till");

        int at = Assert.Single(table.Seats[0].TakenOverAt).Value;
        foreach (var seat in table.Seats)
        {
            Assert.Equal(at, Assert.Single(seat.TakenOverAt).Value);
            Assert.True(seat.TakenOverAt.ContainsKey(3));
            Assert.True(seat.State.Players[3].IsComputer);
        }
        Table.AssertSame(table.Seats, stopped + 1800);

        // Den som kommer tillbaka för sent räknar ikapp medan de andra spelar vidare, och får sin gård av datorn på samma tick hos alla.
        foreach (var seat in table.Seats) seat.ForgetWaits();
        var late = table.Join("Spelare 3");
        table.RunUntil(() => table.Seats.All(s => s.ReturnedAt.ContainsKey(3)), 60_000, "spelare 3 tillbaka");
        Assert.Single(table.Seats.Select(s => s.ReturnedAt[3]).Distinct());
        late.Player = new RandomPlayer(3, 99);
        int back = late.Ticks;
        table.RunUntil(() => table.Seats.All(s => s.Ticks >= back + 600), 90_000, "en minut till");
        Table.AssertSame(table.Seats, back + 600);
        Assert.All(table.Seats, s => Assert.False(s.State.Players[3].IsComputer));
        Assert.Contains(table.Host.Game!.Replay.Commands, c => c.Player == 3 && c.Tick > back && c.Type != CommandType.ComputerTakeover);
        Assert.All(table.Seats.Take(3), s => Assert.True(s.WaitedMs < 1500, $"de andra fick vänta {s.WaitedMs} ms"));
    }

    /// <summary>Förbindelsen står kvar men spelet svarar inte. Också då tar datorn över.</summary>
    [Fact]
    public void AFrozenGameIsTakenOverToo()
    {
        var table = Table.Playing(3, seed: 8);
        table.Run(20_000);
        table.Seats[1].Frozen = true;
        table.Run(29_000);
        Assert.Empty(table.Seats[0].TakenOverAt);
        table.Run(5_000);
        Assert.True(table.Seats[0].TakenOverAt.ContainsKey(1));
        Assert.Equal(table.Seats[0].TakenOverAt[1], table.Seats[2].TakenOverAt[1]);
        // När den vaknar får den gården tillbaka av sig själv.
        table.Seats[1].Frozen = false;
        table.RunUntil(() => table.Seats.All(s => s.ReturnedAt.ContainsKey(1)), 60_000, "tillbaka");
        Assert.Equal(1, table.Seats[1].Restarts);
        int back = table.Seats[0].Ticks;
        table.RunUntil(() => table.Seats.All(s => s.Ticks >= back + 600), 90_000, "en minut till");
        Table.AssertSame(table.Seats, back + 600);
    }

    [Fact]
    public void APlayerWhoLeavesIsTakenOverAtOnce()
    {
        var table = Table.Playing(3, seed: 8);
        table.Run(20_000);
        table.Seats[1].Session.Leave();
        table.Run(2_000);
        Assert.True(table.Seats[0].TakenOverAt.ContainsKey(1));
        Assert.Equal(table.Seats[0].TakenOverAt[1], table.Seats[2].TakenOverAt[1]);
        table.Run(10_000);
        Table.AssertSame(new[] { table.Seats[0], table.Seats[2] }, 250);
    }

    /// <summary>Två försvinner samtidigt och bara den ena kommer tillbaka.</summary>
    [Fact]
    public void TwoLostPlayersOneReturns()
    {
        var table = Table.Playing(4, seed: 64, reorder: true, minDelay: 10, maxDelay: 60);
        table.Run(60_000);
        var (returns, gone) = (table.Seats[1], table.Seats[2]);
        table.Network.Cut(returns.Transport, 2_000, blocked: true);
        table.Network.Cut(gone.Transport, 4_000, blocked: true);
        table.Run(20_000);
        table.Network.Unblock(returns.Transport);
        int stopped = table.Seats[0].Ticks;
        var rest = new[] { table.Seats[0], table.Seats[1], table.Seats[3] };
        table.RunUntil(() => rest.All(s => s.Ticks > stopped + 600), 120_000, "igång igen");
        Assert.All(rest, s => Assert.Equal(new[] { 2 }, s.TakenOverAt.Keys));
        Table.AssertSame(rest, stopped + 600);
        // Den som inte når någon alls spelar vidare för sig själv, mot datorn.
        Assert.True(gone.Session.IsHost);
    }

    /// <summary>En värd med en datorspelare och en gäst: datorn skickar inget, och ingen väntar på den.</summary>
    [Fact]
    public void ComputerPlayersRunEverywhere()
    {
        var table = new Table(5, TestData.FourFarms);
        table.Join("Gäst");
        table.Run(500);
        Assert.True(table.Host.AddComputer(Hallonkriget.Sim.Faction.Storgarden, Hallonkriget.Sim.Difficulty.Hard));
        ((ClientSession)table.Seats[1].Session).Choose(Hallonkriget.Sim.Faction.Storgarden, true);
        table.Run(500);
        Assert.True(table.Host.Start(4));
        table.Run(300_000);
        Assert.True(table.Seats[1].State.Buildings.Count(b => b.Owner == 2) > 3);
        Table.AssertSame(table.Seats, 2900);
    }
}
