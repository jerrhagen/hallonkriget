using Hallonkriget.Sim;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Determinism;
using Hallonkriget.Sim.Map;

namespace Hallonkriget.Net.Tests;

/// <summary>
/// Matcher där allt som kan hända händer, på måfå: hackiga förbindelser, avbrott, datorer som står stilla, spelare som går
/// och värdar som dör. De som är kvar ska ha samma spel hela vägen, och matchen får aldrig bli stående.
/// HALLON_LANGKORNING=40 kör fyrtio gånger så många.
/// </summary>
public class ChaosTests
{
    private static int Rounds => int.TryParse(Environment.GetEnvironmentVariable("HALLON_LANGKORNING"), out int n) ? n : 1;

    [Fact]
    public void WhateverHappensTheRestPlayTheSameMatch()
    {
        var happened = new System.Collections.Concurrent.ConcurrentBag<string>();
        Parallel.For(0, 12 * Rounds, i => Play((ulong)(i + 1), happened));
        // Annars prövar testet ingenting.
        foreach (var what in new[] { "avbrott", "gick", "värden dog", "ny värd", "datorn tog över", "två tillsammans" })
            Assert.True(happened.Contains(what), $"aldrig: {what}");
    }

    /// <summary>Samma sak när några delar gård, två eller tre på samma, ibland mot en dator.</summary>
    [Fact]
    public void WhateverHappensAlsoWithSharedFarms()
    {
        var happened = new System.Collections.Concurrent.ConcurrentBag<string>();
        Parallel.For(0, 12 * Rounds, i => Play((ulong)(i + 1), happened, shared: true));
        foreach (var what in new[] { "avbrott", "gick", "värden dog", "ny värd", "datorn tog över", "två tillsammans", "gården gick vidare", "gården blev datorns" })
            Assert.True(happened.Contains(what), $"aldrig: {what}");
    }

    /// <summary>Samma sak på ett slagfält, där det inte finns något hus att räkna från. Två eller tre människor och en dator.</summary>
    [Fact]
    public void WhateverHappensAlsoOnABattlefield()
    {
        var happened = new System.Collections.Concurrent.ConcurrentBag<string>();
        Parallel.For(0, 12 * Rounds, i => Play((ulong)(i + 1), happened, battlefield: true));
        foreach (var what in new[] { "avbrott", "gick", "värden dog", "ny värd", "datorn tog över", "två tillsammans", "någon vann slaget" })
            Assert.True(happened.Contains(what), $"aldrig: {what}");
    }

    /// <summary>
    /// Matcher som har gått fel förut. 61: en lista hann före beskedet att börja om. 559: klockan började om vid en överlämning.
    /// 605: gården hade lämnats tillbaka en gång tidigare. 1092: en summa från en spelare som datorn just hade ersatt. 2684: ensam kvar.
    /// </summary>
    [Theory]
    [InlineData(33)]
    [InlineData(61)]
    [InlineData(559)]
    [InlineData(605)]
    [InlineData(1092)]
    [InlineData(2684)]
    public void MatchesThatOnceWentWrong(ulong seed) => Play(seed, new System.Collections.Concurrent.ConcurrentBag<string>());

    /// <summary>Vilken gård var och en sitter på: minst två delar, och är det bara en gård spelar en dator mot den.</summary>
    private static int[] SomeShare(int players, Rng rng)
    {
        var farms = new int[players];
        int count = 1;
        for (int i = 1; i < players; i++) farms[i] = rng.Next(Math.Min(count + 1, Math.Min(4, players - 1))) is var farm && farm == count ? count++ : farm;
        return farms;
    }

    private static void Play(ulong seed, System.Collections.Concurrent.ConcurrentBag<string> happened, bool shared = false, bool battlefield = false)
    {
        var rng = new Rng(seed * 0x9E3779B97F4A7C15UL);
        int players = shared ? rng.Range(3, 6) : battlefield ? rng.Range(2, 3) : rng.Range(2, 4);
        var farms = shared ? SomeShare(players, new Rng(seed + 77)) : null;
        var table = Table.Playing(players, seed, battlefield ? TestData.Battlefield(players) : null, reorder: rng.Chance(70), minDelay: 10, maxDelay: rng.Range(30, 200),
            farms: farms, computers: farms?.Max() == 0 || battlefield && players == 3 ? 1 : 0);
        var network = table.Network;
        var story = new List<string>();
        var cut = new List<(Seat Seat, long Until)>();
        var still = new List<(Seat Seat, long Until)>();
        // Ett slag tar åtta, nio minuter när ingen ger några order, och några av dem ska hinna bli avgjorda.
        long end = network.Now + (battlefield ? 8 : 5) * 60_000;
        while (network.Now < end)
        {
            table.Run(rng.Range(500, 6000));
            for (int i = cut.Count - 1; i >= 0; i--)
                if (cut[i].Until <= network.Now)
                {
                    network.Unblock(cut[i].Seat.Transport);
                    cut.RemoveAt(i);
                }
            for (int i = still.Count - 1; i >= 0; i--)
                if (still[i].Until <= network.Now)
                {
                    still[i].Seat.Frozen = false;
                    still.RemoveAt(i);
                }
            var seat = table.Seats[rng.Next(table.Seats.Count)];
            if (seat.Session.Phase != SessionPhase.Playing) continue;
            int kind = rng.Next(100);
            story.Add($"{network.Now / 1000} s: {kind} spelare {seat.Session.Game!.LocalPlayer}");
            // Hackigt: långa och ojämna fördröjningar en stund.
            if (kind < 25) (network.MinDelayMs, network.MaxDelayMs) = (rng.Range(5, 100), rng.Range(100, 1500));
            else if (kind < 45) (network.MinDelayMs, network.MaxDelayMs) = (10, 60);
            else if (kind < 65)
            {
                seat.Frozen = true;
                still.Add((seat, network.Now + rng.Range(200, 9000)));
            }
            // Bara den som fortfarande är ansluten med sin första förbindelse har en att klippa.
            else if (kind < 88 && !seat.Session.IsHost && seat.Session.HostSeat == 0)
            {
                network.Cut(seat.Transport, rng.Range(0, 8000), blocked: true);
                cut.Add((seat, network.Now + rng.Range(500, 20_000)));
                happened.Add("avbrott");
            }
            else if (kind < 92 && table.Seats.Count > 2)
            {
                seat.Session.Dispose();
                table.Seats.Remove(seat);
                happened.Add("gick");
            }
            else if (kind < 95 && seat.Session.IsHost && seat.Session.HostSeat == 0 && table.Seats.Count > 2)
            {
                network.Kill(seat.Transport);
                table.Seats.Remove(seat);
                happened.Add("värden dog");
            }
        }
        // Lugnt nät: alla som är kvar ska igång igen, eller ha fått veta att det är slut för dem.
        foreach (var (seat, _) in cut) network.Unblock(seat.Transport);
        foreach (var (seat, _) in still) seat.Frozen = false;
        (network.MinDelayMs, network.MaxDelayMs) = (10, 60);
        string Where() => $"frö {seed}, {players} spelare: {string.Join("; ", table.Seats.Select(s => $"{s.Session.Game!.LocalPlayer} tick {s.Ticks} {s.Session.Phase} {s.Session.EndReason} värd {s.Session.HostSeat}"))}\n{string.Join("\n", story)}";
        table.Run(120_000);
        // Den som blev ensam kvar får välja själv: spelet står still tills hen låter datorn ta över de andra. Finns det någon
        // annan som spelar ska de två ha hittat varandra.
        foreach (var seat in table.Seats)
        {
            if (seat.Session is not HostSession { Alone: true } alone) continue;
            Assert.True(table.Seats.Count(s => s.Session.Phase == SessionPhase.Playing) == 1, "hittar inte varandra. " + Where());
            alone.Request(Wish.LetComputer);
            happened.Add("ensam");
        }
        var before = table.Seats.ToDictionary(s => s, s => s.Ticks);
        table.Run(20_000);
        foreach (var seat in table.Seats)
        {
            Assert.True(seat.Session.DesyncTick < 0, "isär. " + Where());
            Assert.True(seat.Session.Phase == SessionPhase.Ended || seat.Ticks > before[seat] + 150, "står still. " + Where());
        }
        // De som spelar med samma värd spelar samma match, från början till slut.
        foreach (var group in table.Seats.Where(s => s.Session.Phase == SessionPhase.Playing).GroupBy(s => s.Session.HostSeat))
        {
            Assert.True(group.Count(s => s.Session.IsHost) == 1, "fel antal värdar. " + Where());
            Table.AssertSame(group, group.Min(s => s.Ticks) / 10 * 10);
            if (group.Key != 0) happened.Add("ny värd");
            if (group.First().TakenOverAt.Count > 0) happened.Add("datorn tog över");
            if (group.Count() > 1) happened.Add("två tillsammans");
            if (group.First().State.Winner >= 0) happened.Add("någon vann slaget");
            // Datorn har en gård bara när ingen som sitter på den är kvar i matchen.
            var game = group.First().Session.Game!;
            foreach (int farm in game.Farms.Distinct().Where(f => !game.Replay.Players[f].IsComputer))
            {
                var seats = Enumerable.Range(0, game.SeatCount).Where(s => game.FarmOf(s) == farm).ToList();
                Assert.True(game.State.Players[farm].IsComputer == seats.All(s => !game.IsHuman(s)), $"fel sköter gård {farm}. " + Where());
                if (seats.Count > 1) happened.Add(game.State.Players[farm].IsComputer ? "gården blev datorns" : "gården gick vidare");
            }
        }
    }

    /// <summary>
    /// En klient som skickar vad som helst när som helst: trasiga byte och riktiga meddelanden i fel läge. Värden kastar inte,
    /// och de andra spelar vidare.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void NothingAGuestSendsStopsTheOthers(bool playing)
    {
        var rng = new Rng(playing ? 5UL : 6UL);
        var table = playing ? Table.Playing(3, seed: 9) : new Table(9, TestData.FourFarms);
        if (!playing) table.Join("Snäll");
        table.Run(5000);
        var strangers = new List<ITransport>();
        for (int round = 0; round < 400; round++)
        {
            var transport = table.Network.CreateClient();
            strangers.Add(transport);
            transport.Connect();
            table.Run(100);
            if (rng.Chance(70)) transport.Send(ITransport.HostPeer, NetCodec.Encode(new Hello(NetCodec.ProtocolVersion, Sim.Replay.Replay.RulesVersion, TestData.Game.Fingerprint, rng.Chance(50) ? "" : "Spelare 1", rng.NextULong(), rng.Next(100000))));
            for (int k = 0; k < 5; k++) transport.Send(ITransport.HostPeer, Any(rng));
            table.Run(100);
            transport.Disconnect(ITransport.HostPeer);
        }
        table.Run(3000);
        Assert.Equal(playing ? SessionPhase.Playing : SessionPhase.Lobby, table.Seats[0].Session.Phase);
        if (!playing)
        {
            Assert.Equal(new[] { "Värden", "Snäll" }, table.Host.Lobby.Slots.Select(s => s.Name));
            return;
        }
        int tick = table.Seats[0].Ticks;
        table.Run(5000);
        Assert.True(table.Seats[0].Ticks > tick + 40);
        Table.AssertSame(new[] { table.Seats[0], table.Seats[2] }, tick / 10 * 10);
    }

    private static byte[] Any(Rng rng)
    {
        byte player = (byte)rng.Range(0, 5);
        int step = rng.Chance(50) ? rng.Range(0, 300) : rng.Next(int.MaxValue / 4);
        var commands = new[] { new Command(step, player, CommandType.ComputerTakeover, 1) };
        NetMessage message = rng.Next(11) switch
        {
            0 => new Goodbye(GoodbyeReason.HostLeft),
            1 => new LobbyUpdate(rng.Range(0, 1000), 0, "slatten", 2, new[] { new LobbySlot("X", SlotKind.Human, Faction.Torpet, Difficulty.Easy, true) }),
            2 => new Choose(rng.Range(-5, 1000), Faction.Torpet, true),
            3 => new StartMatch(0, 1, step, new[] { "a", "b" }, new byte[] { 1, 2, 3 }, 1, step),
            4 => new StepBatch(player, step, rng.Chance(50) ? commands : Array.Empty<Command>()),
            5 => new History(step, 4, new[] { new Command[]?[4] }),
            6 => new Checksum(player, rng.Range(-10, 5000), rng.NextULong()),
            7 => new Heirs(new[] { "a", "b" }),
            8 => new Leave(),
            _ => new Hello(NetCodec.ProtocolVersion, 1, 2, "X", 3, step),
        };
        var bytes = NetCodec.Encode(message);
        for (int i = 0; i < rng.Range(0, 2); i++) bytes[rng.Next(bytes.Length)] = (byte)rng.Next(256);
        return bytes;
    }
}
