using Hallonkriget.Sim;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Replay;

namespace Hallonkriget.Net.Tests;

/// <summary>Värden försvinner mitt i matchen: en av de andra blir värd, och spelet räknar vidare från samma steg.</summary>
public class SuccessionTests
{
    private const int ThreeMinutes = 1800;

    /// <summary>Alla utom värden spelar vidare med samma tillstånd, och datorn har tagit över hens gård på samma tick.</summary>
    private static void AssertGoesOn(Table table, IReadOnlyList<Seat> left, int until, params int[] gone)
    {
        table.RunUntil(() => left.All(s => s.Ticks >= until), 300_000, "igång igen");
        Table.AssertSame(left, until);
        foreach (var seat in left)
        {
            Assert.Equal(SessionPhase.Playing, seat.Session.Phase);
            Assert.Equal(gone, seat.TakenOverAt.Keys.OrderBy(p => p));
            Assert.Equal(-1, seat.Session.DesyncTick);
            foreach (int p in gone)
            {
                Assert.True(seat.State.Players[p].IsComputer);
                Assert.Equal(left[0].TakenOverAt[p], seat.TakenOverAt[p]);
            }
        }
        Assert.Single(left, s => s.Session.IsHost);
    }

    [Theory]
    [InlineData(1, false)]
    [InlineData(2, true)]
    [InlineData(3, true)]
    public void WhenTheHostLeavesTheNextPlayerTakesOver(ulong seed, bool reorder)
    {
        var table = Table.Playing(4, seed, reorder: reorder, minDelay: 10, maxDelay: 120);
        table.Run(60_000);
        int stopped = table.Seats[0].Ticks;
        table.Host.Dispose();
        var left = table.Seats.Skip(1).ToList();
        table.Seats.RemoveAt(0);
        table.Run(6_000);
        Assert.True(left.All(s => s.Ticks > stopped + 20), "de som är kvar ska inte behöva vänta");
        AssertGoesOn(table, left, stopped + ThreeMinutes, 0);
        Assert.True(left[0].Session.IsHost);
        Assert.All(left, s => Assert.Equal(1, s.Session.HostSeat));
        // Kommandona når fram genom den nya värden.
        Assert.All(new[] { 1, 2, 3 }, p => Assert.Contains(left[2].Session.Game!.Replay.Commands, c => c.Player == p && c.Tick > stopped + 600));
        // Reprisen hos en av dem spelar upp samma match.
        var replay = Replay.FromBytes(left[1].Session.Game!.Replay.ToBytes());
        int last = (stopped + ThreeMinutes) / 10 * 10;
        Assert.Equal(left[0].Hashes[last], replay.Play(TestData.Game, last).Hash());
    }

    /// <summary>Också med en ny värd kan gruppen spela igen: lobbyn kommer fram fast den nya värden har börjat om på sin numrering.</summary>
    [Fact]
    public void TheNewHostTakesTheGroupBackToTheLobby()
    {
        var table = Table.Playing(4, seed: 5, minDelay: 10, maxDelay: 60);
        table.Run(20_000);
        table.Host.Dispose();
        table.Seats.RemoveAt(0);
        table.Run(20_000);
        Assert.True(((HostSession)table.Seats[0].Session).BackToLobby());
        table.RunUntil(() => table.Seats.All(s => s.Session.Phase == SessionPhase.Lobby), 5_000, "i lobbyn");
        foreach (var seat in table.Seats) seat.Hashes.Clear();
        foreach (var seat in table.Seats.Skip(1)) ((ClientSession)seat.Session).Choose(Faction.Torpet, ready: true);
        table.RunUntil(() => table.Host.CanStart, 5_000, "alla klara");
        Assert.True(table.Host.Start(6));
        table.Run(20_000);
        Table.AssertSame(table.Seats, table.Seats.Min(s => s.Ticks) / 10 * 10);
    }

    /// <summary>Värdens dator dör: ingen hinner säga något, och det värden just skickade har bara nått några av de andra.</summary>
    [Theory]
    [InlineData(11)]
    [InlineData(12)]
    [InlineData(13)]
    [InlineData(14)]
    [InlineData(15)]
    [InlineData(16)]
    public void WhenTheHostCrashesTheOthersMeetAtTheNextPlayer(ulong seed)
    {
        var table = Table.Playing(4, seed, reorder: true, minDelay: 10, maxDelay: 250);
        table.Run(60_000 + (int)seed * 37);
        int stopped = table.Seats[0].Ticks;
        var left = table.Seats.Skip(1).ToList();
        table.Network.Kill(table.Seats[0].Transport);
        table.Seats.RemoveAt(0);
        table.Run(25_000);
        Assert.All(left, s => Assert.False(s.Session.IsHost)); // värden kan komma tillbaka
        AssertGoesOn(table, left, stopped + ThreeMinutes, 0);
    }

    /// <summary>
    /// Den gamla värden hann lämna en gård till datorn, och bara en av de andra fick veta det. Den kan ha räknat vidare med det, så den
    /// nya värden ska göra likadant och inte tro att gästen har ett trasigt spel.
    /// </summary>
    [Fact]
    public void WhatTheOldHostHandedOverStandsAtTheNewHost()
    {
        var table = Table.Playing(4, seed: 25, minDelay: 10, maxDelay: 60);
        table.Run(20_000);
        var gone = table.Seats[3];
        table.Network.Kill(gone.Transport);
        table.Seats.Remove(gone);
        table.Run(3_000);
        var told = table.Seats[2];
        int step = told.Session.Game!.FirstMissing(3);
        Assert.True(told.Session.Game.AddBatch(3, step, new[] { new Command(step, 3, CommandType.ComputerTakeover, (int)Difficulty.Normal) }));
        table.Host.Dispose();
        table.Seats.RemoveAt(0);
        AssertGoesOn(table, table.Seats, step + 600, 0, 3);
        Assert.All(table.Seats, s => Assert.Equal(step + 1, s.TakenOverAt[3]));
    }

    /// <summary>Värden och nästa på tur försvinner samtidigt: den tredje tar över, och den fjärde hittar dit.</summary>
    [Fact]
    public void WhenTheHeirIsGoneTooTheNextOneTakesOver()
    {
        var table = Table.Playing(4, seed: 21, minDelay: 10, maxDelay: 60);
        table.Run(60_000);
        int stopped = table.Seats[0].Ticks;
        var left = table.Seats.Skip(2).ToList();
        foreach (var seat in table.Seats.Take(2)) table.Network.Kill(seat.Transport);
        table.Seats.RemoveRange(0, 2);
        AssertGoesOn(table, left, stopped + 600, 0, 1);
        Assert.Equal(2, left.Single(s => s.Session.IsHost).Session.Game!.LocalPlayer);
    }

    /// <summary>Också den nya värden kan gå. Då är det nästa.</summary>
    [Fact]
    public void TheMatchOutlivesTwoHosts()
    {
        var table = Table.Playing(4, seed: 22, minDelay: 10, maxDelay: 60);
        table.Run(30_000);
        table.Host.Dispose();
        table.Seats.RemoveAt(0);
        table.Run(30_000);
        table.Seats[0].Session.Dispose();
        table.Seats.RemoveAt(0);
        int stopped = table.Seats[0].Ticks;
        AssertGoesOn(table, table.Seats, stopped + 600, 0, 1);
    }

    /// <summary>En av de andra kommer aldrig till den nya värden: datorn tar över den också, efter trettio sekunder.</summary>
    [Fact]
    public void WhoNeverComesToTheNewHostIsTakenOver()
    {
        var table = Table.Playing(4, seed: 23, minDelay: 10, maxDelay: 60);
        table.Run(60_000);
        var gone = table.Seats[3];
        table.Seats.Remove(gone);
        table.Network.Cut(gone.Transport, blocked: true);
        table.Host.Dispose();
        table.Seats.RemoveAt(0);
        int stopped = table.Seats[0].Ticks;
        table.Run(20_000);
        Assert.Equal(new[] { 3 }, ((HostSession)table.Seats[0].Session).GatheringFor);
        AssertGoesOn(table, table.Seats, stopped + 600, 0, 3);
    }

    /// <summary>Med två spelare blir den som är kvar ensam mot datorn, som när gästen går.</summary>
    [Fact]
    public void TheLastGuestPlaysOnAgainstTheComputer()
    {
        var table = Table.Playing(2, seed: 2);
        table.Run(10_000);
        int stopped = table.Seats[0].Ticks;
        table.Host.Dispose();
        table.Seats.RemoveAt(0);
        AssertGoesOn(table, table.Seats, stopped + 600, 0);
    }

    /// <summary>Den nya värdens förbindelser fungerar som den förstas: den som tappar kontakten kommer tillbaka.</summary>
    [Fact]
    public void AGuestCanComeBackToTheNewHost()
    {
        var table = Table.Playing(3, seed: 24, minDelay: 10, maxDelay: 60);
        table.Run(30_000);
        table.Host.Dispose();
        table.Seats.RemoveAt(0);
        table.Run(20_000);
        var lost = table.Seats[1];
        table.Network.Cut(lost.Transport, blocked: true);
        table.Run(8_000);
        table.Network.Unblock(lost.Transport);
        AssertGoesOn(table, table.Seats, table.Seats[0].Ticks + 600, 0);
    }

    /// <summary>
    /// Den nya värden har samma match som den gamla. Den som då kommer tillbaka från början får kartan, starten, hur man vinner och
    /// vad man ser av den nya värden, och ska räkna fram samma sak.
    /// </summary>
    [Fact]
    public void TheNewHostKnowsWhatTheOldOneChose()
    {
        var table = Table.Playing(3, seed: 24, minDelay: 10, maxDelay: 60, choose: host =>
        {
            host.SetStart(MatchStart.Quick);
            host.SetVictory(VictoryRule.StoresOnly);
            host.SetSight(SightRule.Seen);
            host.SetPlaces(PlaceRule.Places);
        });
        table.Run(30_000);
        table.Host.Dispose();
        table.Seats.RemoveAt(0);
        table.Run(20_000);
        var lost = table.Seats[1];
        table.Network.Cut(lost.Transport, blocked: true);
        table.Run(60_000);
        table.Network.Unblock(lost.Transport);
        table.RunUntil(() => table.Seats.All(s => s.ReturnedAt.ContainsKey(2)), 200_000, "tillbaka");
        int until = table.Seats[0].Ticks + 300;
        table.RunUntil(() => table.Seats.All(s => s.Ticks >= until), 60_000, "igång igen");
        Table.AssertSame(table.Seats, until);
        Assert.All(table.Seats, s => Assert.Equal(-1, s.Session.DesyncTick));
        Assert.All(table.Seats, s => Assert.Equal((MatchStart.Quick, VictoryRule.StoresOnly, SightRule.Seen, PlaceRule.Places), (s.State.Start, s.State.Victory, s.State.Sight, s.State.PlaceRule)));
    }

    /// <summary>Når ingen någon annan (alla sitter bakom sin egen router) spelar var och en vidare mot datorn.</summary>
    [Fact]
    public void WithoutAWayToTheOthersEachPlaysOnAlone()
    {
        var table = Table.Playing(3, seed: 25, minDelay: 10, maxDelay: 60);
        table.Run(30_000);
        int stopped = table.Seats[0].Ticks;
        table.Network.OnlyTheFirstHostCanBeReached = true;
        table.Host.Dispose();
        table.Seats.RemoveAt(0);
        table.RunUntil(() => table.Seats.All(s => s.Ticks > stopped + 600), 120_000, "igång var för sig");
        Assert.All(table.Seats, s => Assert.True(s.Session.IsHost));
        Assert.All(table.Seats, s => Assert.Equal(2, s.TakenOverAt.Count));
    }

    /// <summary>I lobbyn finns inget att ta över.</summary>
    [Fact]
    public void ALobbyEndsWithItsHost()
    {
        var table = new Table(4, TestData.FourFarms);
        var kalle = table.Join("Kalle");
        table.Run(500);
        table.Host.Dispose();
        table.Run(500);
        Assert.Equal(GoodbyeReason.HostLeft, kalle.Session.EndReason);
    }

    /// <summary>
    /// Många matcher där värden försvinner i ett olyckligt ögonblick, med ett segt nät som kastar om meddelanden och med
    /// någon som nyss har hackat. I hälften dör den nya värden också, mitt i eller strax efter bytet.
    /// </summary>
    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void TheOthersAlwaysAgree(bool silent, bool two)
    {
        var problems = new System.Collections.Concurrent.ConcurrentBag<string>();
        Parallel.For(0, 30, i =>
        {
            ulong seed = (ulong)(1000 + i);
            var rng = new Random((int)seed);
            var table = Table.Playing(two ? 4 : 3, seed, reorder: i % 3 != 0, minDelay: 5, maxDelay: 30 + rng.Next(300));
            table.Run(10_000 + rng.Next(3000));
            foreach (var s in table.Seats) s.Frozen = rng.Next(3) == 0;
            table.Run(rng.Next(1500));
            foreach (var s in table.Seats) s.Frozen = false;
            table.Run(rng.Next(400));
            for (int round = 0; round < (two ? 2 : 1); round++)
            {
                if (round > 0) table.Run(rng.Next(40_000));
                if (silent || round > 0) table.Network.Kill(table.Seats[0].Transport);
                else table.Host.Dispose();
                table.Seats.RemoveAt(0);
            }
            int until = table.Seats.Max(s => s.Ticks) + 200;
            try
            {
                table.RunUntil(() => table.Seats.All(s => s.Ticks >= until), 400_000, "igång igen");
                Table.AssertSame(table.Seats, until);
                Assert.All(table.Seats, s => Assert.Equal(-1, s.Session.DesyncTick));
                Assert.Single(table.Seats, s => s.Session.IsHost);
            }
            catch (Xunit.Sdk.XunitException e)
            {
                problems.Add($"{seed}: {e.Message}");
            }
        });
        Assert.True(problems.IsEmpty, string.Join("\n", problems));
    }
}
