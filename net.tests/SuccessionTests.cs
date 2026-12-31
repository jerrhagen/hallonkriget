using Hallonkriget.Sim;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Determinism;
using Hallonkriget.Sim.Replay;

namespace Hallonkriget.Net.Tests;

/// <summary>Värden försvinner mitt i matchen: en av de andra blir värd, och spelet räknar vidare från samma steg.</summary>
public class SuccessionTests
{
    private const int ThreeMinutes = 1800;

    private static int Rounds => int.TryParse(Environment.GetEnvironmentVariable("HALLON_LANGKORNING"), out int n) ? n : 1;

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

    /// <summary>
    /// Som ovan, men den som gården tillhör vaknar just då och hinner först till den nya värden, med sina egna listor för samma steg.
    /// Det som en av de andra redan kan ha räknat med gäller: datorn har gården, och den som vaknade börjar om och får den tillbaka.
    /// </summary>
    [Theory, InlineData(true), InlineData(false)]
    public void WhoWakesUpAfterTheHandoverStartsOver(bool comesFirst)
    {
        var table = Table.Playing(4, seed: 27, minDelay: 10, maxDelay: 60);
        table.Run(20_000);
        var (told, late) = (table.Seats[2], table.Seats[3]);
        late.Frozen = true;
        table.Run(3_000);
        int step = told.Session.Game!.FirstMissing(3);
        Assert.True(told.Session.Game.AddBatch(3, step, new[] { new Command(step, 3, CommandType.ComputerTakeover, (int)Difficulty.Normal) }));
        table.Host.Dispose();
        table.Seats.RemoveAt(0);
        late.Frozen = false;
        told.Frozen = comesFirst;
        table.RunUntil(() => table.Seats[0].Session.IsHost && !table.Host.GatheringFor.Contains(comesFirst ? 3 : 2), 10_000, "framme, den första");
        told.Frozen = false;
        table.RunUntil(() => late.ReturnedAt.ContainsKey(3) && late.Session.InControl, 60_000, "tillbaka på gården");
        Assert.All(table.Seats, s => Assert.Equal(step + 1, s.TakenOverAt[3]));
        int until = table.Seats.Max(s => s.Ticks) + 600;
        table.RunUntil(() => table.Seats.All(s => s.Ticks >= until), 60_000, "igång igen");
        Table.AssertSame(table.Seats, until / 10 * 10);
        Assert.All(table.Seats, s => Assert.False(s.State.Players[3].IsComputer));
    }

    /// <summary>
    /// Samma sak på riktigt, och på måfå: en gäst tappar kontakten, värden lämnar gården till datorn och dör inom några tiondelar, och
    /// gästen får kontakt igen ungefär då. Några av de andra hann få veta det och några inte. Alla ska räkna lika.
    /// </summary>
    [Fact]
    public void TheHostDiesJustAfterAHandover()
    {
        var wrong = new System.Collections.Concurrent.ConcurrentBag<string>();
        int split = 0;
        // De första fyrtio börjar där nummer 138 gick isär innan den nya värden väntade in alla.
        Parallel.For(130, 130 + Rounds * 40, i =>
        {
            var rng = new Rng((ulong)(i + 1) * 0x9E3779B97F4A7C15);
            var table = Table.Playing(rng.Range(4, 5), (ulong)(500 + i), reorder: rng.Chance(50), minDelay: 10, maxDelay: rng.Range(60, 300));
            table.Run(rng.Range(5_000, 15_000));
            var lost = table.Seats[rng.Range(2, table.Seats.Count - 1)];
            int seat = lost.Session.You;
            // Ibland är det spelet som har hängt sig, och ibland trycker någon på knappen med detsamma.
            bool hung = rng.Chance(40), pressed = rng.Chance(40);
            if (hung) lost.Frozen = true;
            else table.Network.Cut(lost.Transport, 200, blocked: true);
            if (pressed)
            {
                table.RunUntil(() => table.Host.StalledMs > 0, 8_000, "stilla");
                table.Run(rng.Range(0, 200));
                table.Host.Request(Wish.LetComputer);
            }
            table.RunUntil(() => !table.Host.Game!.IsHuman(seat), 70_000, "överlämnad");
            table.Run(rng.Range(0, 250));
            if (rng.Chance(70)) table.Host.Dispose();
            else table.Network.Kill(table.Seats[0].Transport);
            table.Seats.RemoveAt(0);
            table.Network.Unblock(lost.Transport);
            lost.Frozen = false;
            var knows = table.Seats.Where(s => s != lost).Select(s => s.Session.Game!.IsHuman(seat)).ToList();
            if (knows.Distinct().Count() > 1) Interlocked.Increment(ref split);
            table.Run(140_000);
            string told = string.Join("", knows.Select(k => k ? "-" : "v"));
            if (table.Seats.Any(s => s.Session.Phase == SessionPhase.Desynced)) wrong.Add($"{i} ({told}): isär vid {table.Seats.Max(s => s.Session.DesyncTick)}");
            else if (table.Seats.Any(s => s != lost && s.Session.Phase != SessionPhase.Playing)) wrong.Add($"{i} ({told}): {string.Join(", ", table.Seats.Select(s => $"{s.Session.Phase} {s.Session.EndReason}"))}");
        });
        Assert.True(split > 0, "alla visste alltid detsamma");
        Assert.True(wrong.IsEmpty, $"{wrong.Count} av {Rounds * 40}, varav {split} där bara några visste:\n{string.Join("\n", wrong.Order().Take(12))}");
    }

    /// <summary>
    /// Värden försvinner, och medan den nya värden väntar in de andra trycker en gäst Lämna, eller startar om spelet. Någon annan, som
    /// kanske är sen, har redan fått dess senaste listor och räknat med dem. De gäller alltså, och datorn tar över först efter dem.
    /// </summary>
    [Theory, InlineData(false), InlineData(true)]
    public void AGuestLeavesWhileTheNewHostWaits(bool restarts)
    {
        var wrong = new System.Collections.Concurrent.ConcurrentBag<string>();
        int during = 0;
        Parallel.For(0, Rounds * 60, i =>
        {
            var rng = new Rng((ulong)(i + 1) * 0x9E3779B97F4A7C15);
            var table = Table.Playing(rng.Range(4, 5), (ulong)(1500 + i), reorder: rng.Chance(50), minDelay: 10, maxDelay: rng.Range(60, 300));
            table.Run(rng.Range(5_000, 15_000));
            var late = table.Seats[^1];
            var goes = table.Seats[rng.Range(2, table.Seats.Count - 2)];
            int seat = goes.Session.You;
            bool isLate = rng.Chance(60);
            if (rng.Chance(70)) table.Host.Dispose();
            else table.Network.Kill(table.Seats[0].Transport);
            table.Seats.RemoveAt(0);
            if (isLate) late.Frozen = true;
            table.RunUntil(() => table.Seats[0].Session.IsHost && goes.Session.HostSeat == table.Seats[0].Session.You && goes.Session.Connected, 60_000, "framme");
            table.Run(rng.Range(0, 1_200));
            if (((HostSession)table.Seats[0].Session).GatheringFor.Count > 0) Interlocked.Increment(ref during);
            if (restarts) table.Network.Kill(goes.Transport);
            else goes.Session.Leave();
            table.Seats.Remove(goes);
            if (restarts)
            {
                table.Run(rng.Range(0, 1_000));
                // Den som startar om skriver in den nya värdens adress.
                var heirs = table.Network.HeirsFor(table.Network.CreateClient());
                var transport = heirs.ClientTo($"dator {table.Seats[0].Session.You}", table.Seats[0].Session.You);
                table.Seats.Add(new Seat(new ClientSession(transport, TestData.Game, $"Spelare {seat}", heirs), transport));
            }
            table.Run(rng.Range(0, 2_000));
            late.Frozen = false;
            long stood = 0;
            for (int t = 0; t < 140_000; t += 100)
            {
                table.Run(100);
                stood = Math.Max(stood, table.Seats[0].Session.StalledMs);
            }
            string how = $"{i} ({(isLate ? "någon är sen" : "alla kom")}, plats {seat})";
            if (table.Seats.Any(s => s.Session.Phase == SessionPhase.Desynced)) wrong.Add($"{how}: isär vid {table.Seats.Max(s => s.Session.DesyncTick)}");
            else if (table.Seats.Any(s => s.Session.Phase != SessionPhase.Playing)) wrong.Add($"{how}: {string.Join(", ", table.Seats.Select(s => $"{s.Session.Phase} {s.Session.EndReason}"))}");
            // En halv minut, och tio sekunder till för de andra när någon hittar till en värd som har suttit ensam så länge.
            else if (stood > NetSession.PatienceMs + 15_000) wrong.Add($"{how}: matchen stod {stood} ms");
            else if (!restarts && !table.Host.Game!.State.Players[seat].IsComputer) wrong.Add($"{how}: datorn har inte gården");
            else if (restarts && table.Seats.Any(s => s.State.Players[seat].IsComputer)) wrong.Add($"{how}: gården är inte tillbaka");
            else Table.AssertSame(table.Seats, table.Seats.Min(s => s.Ticks) / 10 * 10);
        });
        Assert.True(during > 0, "ingen gick medan den nya värden väntade");
        Assert.True(wrong.IsEmpty, $"{wrong.Count} av {Rounds * 60}, varav {during} medan den nya värden väntade:\n{string.Join("\n", wrong.Order().Take(12))}");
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
