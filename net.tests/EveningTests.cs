using Hallonkriget.Sim;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Replay;
using Xunit.Abstractions;

namespace Hallonkriget.Net.Tests;

/// <summary>
/// En kväll med fyra kompisar på fyra olika uppkopplingar: långa vägar, tappade och omkastade paket, någon som hackar, någon
/// som försvinner och kommer tillbaka, värden som stänger. Kontrollsummorna ska vara lika hela vägen, och det ska gå att
/// spela under tiden. Allt går över ett nät i minnet; mellan processer provar game/Net/natprov.py.
/// </summary>
public class EveningTests(ITestOutputHelper output)
{
    private static int Rounds => int.TryParse(Environment.GetEnvironmentVariable("HALLON_LANGKORNING"), out int n) ? n : 0;

    private const int Minute = 600;

    private void Report(string what, Table table) => output.WriteLine(
        $"{what}: försprång {table.Seats[0].Session.Status.LeadMs} ms, {table.Network.Lost} tappade, {table.Network.Reordered} omkastade, väntan "
        + string.Join(", ", table.Seats.Select(s => $"{s.Waits} ggr {s.WaitedMs} ms")));

    /// <summary>
    /// 100–300 ms åt vardera hållet, med tappade och omkastade paket. En lista går två gånger genom nätet på väg till en annan
    /// gäst, så det blir en bit över en halv sekund från klick till handling, men matchen ska gå jämnt.
    /// </summary>
    [Theory]
    [InlineData(1, 3, false)]
    [InlineData(2, 3, true)]
    [InlineData(3, 10, true)]
    public void FourPlayersOverABadNetwork(ulong seed, int loss, bool reorder)
    {
        var table = Table.Playing(4, seed, reorder: reorder, minDelay: 100, maxDelay: 300, loss: loss);
        table.Run(20_000);
        foreach (var seat in table.Seats) seat.ForgetWaits();
        table.Run(5 * 60_000);
        Report($"{loss} % tappade", table);
        Assert.True(table.Network.Lost > 100);
        int tick = table.Seats.Min(s => s.Ticks);
        Assert.True(tick > 5 * Minute, $"bara {tick} tick på fem minuter");
        Table.AssertSame(table.Seats, tick);
        Assert.All(table.Seats, s => Assert.DoesNotContain(s.State.Players, p => p.IsComputer));
        // Högst en hundradel av tiden får gå åt till att vänta när tre procent försvinner, och en tjugondel när en tiondel gör det.
        Assert.All(table.Seats, s => Assert.InRange(s.WaitedMs, 0, loss <= 3 ? 3_000 : 15_000));
    }

    /// <summary>Har alla bra förbindelser händer det man klickar på nästan direkt.</summary>
    [Fact]
    public void AGoodNetworkAnswersFast()
    {
        var table = Table.Playing(4, seed: 4, minDelay: 5, maxDelay: 20);
        table.Run(60_000);
        foreach (var seat in table.Seats) seat.ForgetWaits();
        table.Run(60_000);
        Report("bra nät", table);
        Assert.InRange(table.Seats[0].Session.Status.LeadMs, NetSession.MinLeadMs, 90);
        Assert.All(table.Seats, s => Assert.InRange(s.WaitedMs, 0, 600));

        // Från klick till handling, mätt hos den som klickar.
        var kalle = table.Seats[2];
        foreach (var seat in table.Seats) seat.Player = null;
        table.Run(1000);
        var times = new List<int>();
        for (int i = 0; i < 40; i++)
        {
            int runs = -1, x = 10 + i;
            kalle.AfterTick = s => { if (runs < 0 && kalle.Session.Game!.Replay.Commands.Any(c => c.Type == CommandType.PlanPath && c.A == x && c.B == 90)) runs = s.TickCount; };
            kalle.Session.Submit(CommandType.PlanPath, x, 90);
            long from = table.Network.Now;
            table.RunUntil(() => runs >= 0, 2_000, "utfört");
            times.Add((int)(table.Network.Now - from));
            table.Run(37 * (i % 7));
        }
        output.WriteLine($"Klick till handling: i snitt {times.Average():0} ms, som mest {times.Max()} ms");
        Assert.InRange(times.Average(), 0, 170);
        Assert.InRange(times.Max(), 0, 240);
    }

    /// <summary>Blir nätet sämre mitt i matchen följer försprånget med, och när det blir bra igen krymper det.</summary>
    [Fact]
    public void TheLeadFollowsTheNetwork()
    {
        var table = Table.Playing(3, seed: 5, minDelay: 5, maxDelay: 20);
        table.Run(60_000);
        int good = table.Host.Status.LeadMs;
        (table.Network.MinDelayMs, table.Network.MaxDelayMs) = (100, 160);
        table.Run(15_000);
        int bad = table.Host.Status.LeadMs;
        foreach (var seat in table.Seats) seat.ForgetWaits();
        table.Run(30_000);
        Assert.InRange(bad, good + 100, 420);
        Assert.All(table.Seats, s => Assert.InRange(s.WaitedMs, 0, 1_000));
        (table.Network.MinDelayMs, table.Network.MaxDelayMs) = (5, 20);
        table.Run(60_000);
        output.WriteLine($"Försprånget: bra {good}, dåligt {bad}, bra igen {table.Host.Status.LeadMs}");
        Assert.InRange(table.Host.Status.LeadMs, NetSession.MinLeadMs, good + 60);
        Table.AssertSame(table.Seats, table.Seats.Min(s => s.Ticks));
    }

    /// <summary>En dator som står still en kvarts till en halv sekund var tredje sekund, över ett nät som tappar paket.</summary>
    [Fact]
    public void OneComputerStutters()
    {
        var table = Table.Playing(4, seed: 6, reorder: true, minDelay: 20, maxDelay: 60, loss: 2);
        for (int i = 0; i < 60; i++)
        {
            table.Run(2_700);
            table.Seats[3].Frozen = true;
            table.Run(250 + i % 6 * 50);
            table.Seats[3].Frozen = false;
        }
        Report("en som hackar", table);
        int tick = table.Seats.Min(s => s.Ticks);
        Assert.True(tick > 2 * Minute + Minute / 2, $"bara {tick} tick på tre minuter");
        Table.AssertSame(table.Seats, tick);
        Assert.False(table.Seats[0].State.Players[3].IsComputer);
    }

    /// <summary>Tio sekunder utan nät, tre gånger om, för olika spelare. Ingen blir av med sin gård, och alla är i takt efteråt.</summary>
    [Fact]
    public void TenSecondsWithoutNetwork()
    {
        var table = Table.Playing(4, seed: 7, reorder: true, minDelay: 60, maxDelay: 200, loss: 3);
        table.Run(30_000);
        foreach (int who in new[] { 2, 1, 3 })
        {
            table.Network.Cut(table.Seats[who].Transport, hostNoticesAfterMs: 6_000, blocked: true);
            table.Run(10_000);
            Assert.Equal(new[] { who }, table.Seats[0].Session.WaitingFor);
            Assert.Equal(LinkState.Gone, table.Seats[0].Session.Status.Players[who].State);
            table.Network.Unblock(table.Seats[who].Transport);
            int before = table.Seats[0].Ticks;
            table.RunUntil(() => table.Seats.All(s => s.Ticks > before + 300), 60_000, "igång efter avbrottet");
        }
        Table.AssertSame(table.Seats, table.Seats.Min(s => s.Ticks));
        Assert.All(table.Seats, s => Assert.DoesNotContain(s.State.Players, p => p.IsComputer));
        Assert.All(table.Seats, s => Assert.Equal(0, s.Restarts));
    }

    /// <summary>
    /// Någons bredband startar om, och det tar över en minut. Den som är borta tror att värden är död, men letar vidare efter den
    /// och hittar tillbaka av sig själv. De andra spelar under tiden, och datorn sköter gården.
    /// </summary>
    [Theory]
    [InlineData(4, 1, 40_000)]
    [InlineData(4, 2, 90_000)]
    [InlineData(4, 3, 150_000)]
    [InlineData(2, 1, 60_000)]
    public void AwayForOverAMinute(int players, int who, int away)
    {
        var table = Table.Playing(players, seed: 18, reorder: true, minDelay: 20, maxDelay: 120, loss: 2);
        table.Run(30_000);
        var lost = table.Seats[who];
        table.Network.Cut(lost.Transport, blocked: true);
        table.Run(away);
        Assert.All(table.Seats.Where(s => s != lost), s => Assert.True(s.State.Players[who].IsComputer));
        Assert.True(lost.Ticks < 320, "den som är ensam ska vänta på de andra");
        table.Network.Unblock(lost.Transport);
        table.RunUntil(() => table.Seats.All(s => s.ReturnedAt.ContainsKey(who)), 60_000, "tillbaka");
        table.Run(30_000);
        int tick = table.Seats.Min(s => s.Ticks);
        Table.AssertSame(table.Seats, tick);
        Assert.True(table.Seats[0].Session.IsHost);
        Assert.Single(table.Seats, s => s.Session.IsHost);
        Assert.All(table.Seats, s => Assert.DoesNotContain(s.State.Players, p => p.IsComputer));
        Assert.Contains(table.Host.Game!.Replay.Commands, c => c.Player == who && c.Tick > lost.ReturnedAt[who] + Lockstep.ReturnLead);
    }

    /// <summary>Den som blev ensam kan strunta i de andra och spela klart mot datorn.</summary>
    [Fact]
    public void TheOneLeftAloneCanPlayOn()
    {
        var table = Table.Playing(2, seed: 19);
        table.Run(30_000);
        table.Network.Kill(table.Seats[0].Transport);
        table.Seats.RemoveAt(0);
        table.Run(100_000);
        var alone = (HostSession)table.Seats[0].Session;
        Assert.True(alone.Alone);
        int tick = table.Seats[0].Ticks;
        alone.Request(Wish.LetComputer);
        table.Run(30_000);
        Assert.False(alone.Alone);
        Assert.True(table.Seats[0].Ticks > tick + 200);
        Assert.True(table.Seats[0].State.Players[0].IsComputer);
    }

    /// <summary>Den som stänger spelet lämnar gården till datorn på en gång, och ingen behöver vänta. Öppnar hen spelet igen får hen den tillbaka.</summary>
    [Fact]
    public void OneClosesTheGameAndComesBackLater()
    {
        var table = Table.Playing(4, seed: 8, reorder: true, minDelay: 40, maxDelay: 150, loss: 3);
        table.Run(40_000);
        var gone = table.Seats[2];
        gone.Session.Leave();
        table.Seats.RemoveAt(2);
        foreach (var seat in table.Seats) seat.ForgetWaits();
        table.Run(20_000);
        Assert.All(table.Seats, s => Assert.True(s.State.Players[2].IsComputer));
        Assert.All(table.Seats, s => Assert.InRange(s.WaitedMs, 0, 2_000));
        table.Run(60_000);

        var back = table.Join("Spelare 2");
        table.RunUntil(() => table.Seats.All(s => s.ReturnedAt.ContainsKey(2)), 60_000, "gården tillbaka");
        Assert.True(back.Session.InControl || back.Ticks <= back.ReturnedAt[2] + Lockstep.ReturnLead);
        back.Player = new RandomPlayer(2, 5);
        table.Run(60_000);
        int tick = table.Seats.Min(s => s.Ticks);
        Table.AssertSame(table.Seats, tick);
        Assert.All(table.Seats, s => Assert.False(s.State.Players[2].IsComputer));
        Assert.Contains(table.Host.Game!.Replay.Commands, c => c.Player == 2 && c.Tick > back.ReturnedAt[2] + Lockstep.ReturnLead);
    }

    /// <summary>Värden stänger på ett dåligt nät. Någon annan blir värd, och den gamla värden kan komma tillbaka dit.</summary>
    [Fact]
    public void TheHostClosesOnABadNetwork()
    {
        var table = Table.Playing(4, seed: 9, reorder: true, minDelay: 60, maxDelay: 250, loss: 5);
        table.Run(60_000);
        table.Host.Leave();
        var left = table.Seats.Skip(1).ToList();
        table.Seats.RemoveAt(0);
        int stopped = left.Max(s => s.Ticks);
        table.RunUntil(() => left.All(s => s.Ticks > stopped + 2 * Minute), 200_000, "vidare med ny värd");
        Table.AssertSame(left, stopped + 2 * Minute);
        Assert.Single(left, s => s.Session.IsHost);
        Assert.All(left, s => Assert.Equal(new[] { 0 }, s.TakenOverAt.Keys));
    }

    /// <summary>Två som ansluter i samma ögonblick, när det finns plats för båda och när det bara finns en gård kvar: då delar den ena med värden.</summary>
    [Fact]
    public void TwoJoinAtTheSameMoment()
    {
        for (ulong seed = 1; seed <= 10; seed++)
        {
            var table = new Table(seed, TestData.FourFarms) { Network = { Reorder = true, MinDelayMs = 20, MaxDelayMs = 200, LossPercent = 5 } };
            var two = new[] { table.Join("Kalle"), table.Join("Kalle") };
            table.RunUntil(() => two.All(s => s.Session.Phase == SessionPhase.Lobby && s.Session.Lobby.Slots.Count == 3), 20_000, "i lobbyn");
            table.Run(2_000);
            Assert.Equal(new[] { 1, 2 }, two.Select(s => s.Session.Lobby.You).OrderBy(n => n));
            Assert.Equal(new[] { "Kalle", "Kalle 2", "Värden" }, table.Host.Lobby.Slots.Select(s => s.Name).OrderBy(n => n));
            Assert.Equal(3, table.Host.Lobby.Slots.Select(s => s.Color).Distinct().Count());

            var last = new[] { table.Join("Lisa"), table.Join("Olle") };
            table.RunUntil(() => last.All(s => s.Session.Phase == SessionPhase.Lobby), 20_000, "i lobbyn");
            table.Run(2_000);
            Assert.Equal(new[] { -1, -1, -1, -1, 0 }, table.Host.Lobby.Slots.Select(s => s.Shares));

            // Och när bordet är fullt får bara en av dem plats.
            foreach (string name in new[] { "Stina", "Maja" })
            {
                table.Join(name);
                table.RunUntil(() => table.Seats[^1].Session.Phase == SessionPhase.Lobby, 20_000, "i lobbyn");
            }
            last = new[] { table.Join("Nils"), table.Join("Eva") };
            table.RunUntil(() => last.All(s => s.Session.Phase is SessionPhase.Lobby or SessionPhase.Ended), 20_000, "fått svar");
            Assert.Equal(GoodbyeReason.LobbyFull, Assert.Single(last, s => s.Session.Phase == SessionPhase.Ended).Session.EndReason);
            Assert.Equal(8, table.Host.Lobby.Slots.Count);
        }
    }

    // ---- Pausen och tålamodet ----

    /// <summary>Alla kan pausa, alla ser vem som gjorde det, och alla stannar på samma ställe. Ingen blir av med sin gård under tiden.</summary>
    [Fact]
    public void AnyoneCanPause()
    {
        var table = Table.Playing(4, seed: 10, reorder: true, minDelay: 30, maxDelay: 100, loss: 2);
        table.Run(20_000);
        table.Seats[2].Session.Request(Wish.Pause);
        table.Run(3_000);
        int tick = table.Seats[0].Ticks;
        Assert.All(table.Seats, s => Assert.Equal(2, s.Session.PausedBy));
        table.Run(120_000);
        Assert.All(table.Seats, s => Assert.InRange(s.Ticks, tick - 1, tick + 1));
        Assert.All(table.Seats, s => Assert.Equal(tick, s.Ticks));

        // Någon annan sätter igång det, med en nedräkning som alla ser.
        table.Seats[1].Session.Request(Wish.Resume);
        table.Run(1_000);
        Assert.All(table.Seats, s => Assert.InRange(s.Session.ResumeInMs, 1_000, HostSession.ResumeMs));
        Assert.All(table.Seats, s => Assert.Equal(tick, s.Ticks));
        table.Run(6_000);
        Assert.All(table.Seats, s => Assert.Equal(-1, s.Session.PausedBy));
        Assert.All(table.Seats, s => Assert.True(s.Ticks > tick + 20));
        Table.AssertSame(table.Seats, table.Seats.Min(s => s.Ticks));
        Assert.All(table.Seats, s => Assert.DoesNotContain(s.State.Players, p => p.IsComputer));
    }

    [Fact]
    public void WaitLongerOrLetTheComputerPlay()
    {
        var table = Table.Playing(3, seed: 11);
        table.Run(20_000);
        table.Seats[2].Frozen = true;
        table.Run(20_000);
        Assert.InRange(table.Seats[1].Session.PatienceLeftMs, 5_000, 12_000);
        table.Seats[1].Session.Request(Wish.WaitLonger);
        table.Run(1_000);
        Assert.InRange(table.Seats[1].Session.PatienceLeftMs, 60_000, 75_000);
        table.Run(40_000);
        Assert.False(table.Seats[0].State.Players[2].IsComputer);
        table.Seats[1].Session.Request(Wish.LetComputer);
        table.Run(2_000);
        Assert.All(table.Seats.Take(2), s => Assert.True(s.State.Players[2].IsComputer));
        Assert.All(table.Seats.Take(2), s => Assert.Equal(0, s.Session.StalledMs));
        // Nästa gång någon saknas gäller den vanliga tiden igen.
        table.Seats[1].Frozen = true;
        table.Run(10_000);
        Assert.InRange(table.Host.PatienceLeftMs, 15_000, 27_000);
    }

    // ---- Prat och pekande ----

    [Fact]
    public void TalkReachesEveryoneOrOnlyTheTeam()
    {
        var table = Teams(seed: 12);
        var (host, mate) = (table.Seats[0], table.Seats.Single(s => s.Session.You == 1));
        var others = table.Seats.Where(s => s.Session.You >= 2).ToList();
        mate.Session.Say("  Hej\nalla!  ");
        table.Run(500);
        Assert.All(table.Seats, s => Assert.Equal("Hej alla!".Replace(" ", ""), Assert.Single(s.Heard).Text.Replace(" ", "")));
        Assert.All(table.Seats, s => Assert.Equal(mate.Session.Names[1], s.Heard[0].Name));

        mate.Session.Say("Nu går vi", team: true);
        host.Session.Say("Jag kommer", team: true);
        mate.Session.Point(MarkKind.Attack, 40, 50);
        others[0].Session.Point(MarkKind.Help, 1, 2);
        table.Run(500);
        Assert.All(new[] { host, mate }, s => Assert.Equal(new[] { "Nu går vi", "Jag kommer" }.OrderBy(t => t), s.Heard.Skip(1).Select(h => h.Text).OrderBy(t => t)));
        Assert.All(others, s => Assert.Single(s.Heard));
        Assert.All(new[] { host, mate }, s => Assert.Equal((MarkKind.Attack, 40, 50, 1), Assert.Single(s.Marks) is var m ? (m.Kind, m.X, m.Y, m.Player) : default));
        Assert.All(others, s => Assert.Equal(MarkKind.Help, Assert.Single(s.Marks).Kind));
    }

    // ---- Lagen ----

    /// <summary>Två mot två, där lagkamraterna inte sitter bredvid varandra i lobbyn.</summary>
    private static Table Teams(ulong seed)
    {
        var table = new Table(seed, TestData.FourFarms);
        foreach (string name in new[] { "Kalle", "Lisa", "Olle" })
        {
            table.Join(name);
            table.Run(300);
        }
        table.Host.SetOwn(Faction.Torpet, 1, 0);
        ((ClientSession)table.Seats[1].Session).Choose(Faction.Storgarden, true, 2, 1);
        ((ClientSession)table.Seats[2].Session).Choose(Faction.Torpet, true, 1, 2);
        ((ClientSession)table.Seats[3].Session).Choose(Faction.Storgarden, true, 2, 0);
        table.Run(500);
        Assert.True(table.Host.Start(seed));
        table.Run(500);
        return table;
    }

    [Fact]
    public void TeammatesBecomeNeighboursAndColoursAreUnique()
    {
        var table = Teams(seed: 13);
        Assert.Equal(new[] { "Värden", "Lisa", "Kalle", "Olle" }, table.Host.Names);
        Assert.Equal(new[] { 0, 2, 1, 3 }, table.Seats.Select(s => s.Session.You));
        foreach (var seat in table.Seats)
        {
            var game = seat.Session.Game!;
            Assert.True(game.State.AreTeammates(0, 1));
            Assert.True(game.State.AreTeammates(2, 3));
            Assert.True(game.State.AreEnemies(0, 2));
            // Olle bad om värdens färg och fick behålla sin.
            Assert.Equal(4, game.Replay.Colors.Distinct().Count());
            Assert.Equal(table.Host.Names, game.Replay.Names);
        }
        table.Run(20_000);
        Table.AssertSame(table.Seats, table.Seats.Min(s => s.Ticks));
    }

    [Fact]
    public void EveryoneInTheSameTeamCannotStart()
    {
        var table = new Table(14, TestData.FourFarms);
        table.Join("Kalle");
        table.Run(500);
        table.Host.SetOwn(Faction.Torpet, 1, 0);
        ((ClientSession)table.Seats[1].Session).Choose(Faction.Torpet, true, 1, 1);
        table.Run(500);
        Assert.False(table.Host.CanStart);
        table.Host.AddComputer(Faction.Storgarden, Difficulty.Normal, 2);
        Assert.True(table.Host.CanStart);
    }

    // ---- Efter matchen ----

    /// <summary>Samma grupp spelar igen utan att ansluta på nytt, och ett försenat meddelande från förra matchen stör inte nästa.</summary>
    [Fact]
    public void TheSameGroupPlaysAgain()
    {
        var table = Table.Playing(4, seed: 15, reorder: true, minDelay: 20, maxDelay: 200, loss: 3);
        table.Run(30_000);
        for (int round = 2; round <= 4; round++)
        {
            Assert.True(table.Host.BackToLobby());
            table.RunUntil(() => table.Seats.All(s => s.Session.Phase == SessionPhase.Lobby), 10_000, "i lobbyn igen");
            Assert.Equal(4, table.Host.Lobby.Slots.Count);
            Assert.False(table.Host.CanStart);
            foreach (var seat in table.Seats) seat.Hashes.Clear();
            foreach (var seat in table.Seats.Skip(1)) ((ClientSession)seat.Session).Choose(Faction.Torpet, ready: true);
            table.RunUntil(() => table.Host.CanStart, 20_000, "alla klara");
            Assert.True(table.Host.Start((ulong)round));
            table.Run(30_000);
            Assert.All(table.Seats, s => Assert.Equal(round, s.Session.Round));
            int tick = table.Seats.Min(s => s.Ticks);
            Assert.True(tick > 200);
            Table.AssertSame(table.Seats, tick);
        }
    }

    /// <summary>Den som har startat om spelet mitt i matchen räknar sina val från början igen, och ändå ska det första hen väljer i nästa lobby gälla.</summary>
    [Fact]
    public void TheOneWhoRestartedTheGameCanChooseInTheNextLobby()
    {
        var table = Table.Playing(3, seed: 16);
        table.Run(5_000);
        // Några val till i en lobby, som någon som bläddrar bland färgerna innan matchen.
        Assert.True(table.Host.BackToLobby());
        table.RunUntil(() => table.Seats.All(s => s.Session.Phase == SessionPhase.Lobby), 10_000, "i lobbyn igen");
        for (byte color = 1; color <= 5; color++) ((ClientSession)table.Seats[2].Session).Choose(Faction.Torpet, ready: false, 0, color);
        foreach (var seat in table.Seats.Skip(1)) ((ClientSession)seat.Session).Choose(Faction.Torpet, ready: true);
        table.RunUntil(() => table.Host.CanStart, 20_000, "alla klara");
        Assert.True(table.Host.Start(3));
        table.Run(5_000);

        table.Seats[2].Session.Leave();
        table.Seats.RemoveAt(2);
        table.Run(2_000);
        var back = table.Join("Spelare 2");
        table.RunUntil(() => back.Session.Phase == SessionPhase.Playing, 20_000, "tillbaka i matchen");
        Assert.True(table.Host.BackToLobby());
        table.RunUntil(() => table.Seats.All(s => s.Session.Phase == SessionPhase.Lobby), 10_000, "i lobbyn igen");
        foreach (var seat in table.Seats.Skip(1)) ((ClientSession)seat.Session).Choose(Faction.Storgarden, ready: true);
        table.RunUntil(() => table.Host.CanStart, 5_000, "alla klara igen");
        Assert.Equal(Faction.Storgarden, table.Host.Lobby.Slots[2].Faction);
    }

    // ---- Den långa kvällen ----

    /// <summary>
    /// En lång match där allt händer efter hand. Vanligtvis tio minuter; med HALLON_LANGKORNING=1 två timmar.
    /// </summary>
    [Fact]
    public void ALongMatchWhereEverythingHappens()
    {
        int minutes = Rounds > 0 ? 120 : 10;
        var table = Table.Playing(4, seed: 17, reorder: true, minDelay: 30, maxDelay: 180, loss: 2);
        var rng = new Random(17);
        for (int minute = 0; table.Seats.Min(s => s.Ticks) < minutes * Minute; minute++)
        {
            Assert.True(minute < minutes * 2, "matchen står still för mycket");
            table.Run(45_000);
            int who = rng.Next(1, 4);
            switch (minute % 4)
            {
                case 0:
                    table.Network.Cut(table.Seats[who].Transport, rng.Next(0, 5_000), blocked: true);
                    table.Run(rng.Next(1_000, 10_000));
                    table.Network.Unblock(table.Seats[who].Transport);
                    break;
                case 1:
                    table.Seats[who].Session.Request(Wish.Pause);
                    table.Run(3_000);
                    table.Seats[0].Session.Request(Wish.Resume);
                    break;
                case 2:
                    table.Seats[who].Frozen = true;
                    table.Run(rng.Next(200, 4_000));
                    table.Seats[who].Frozen = false;
                    break;
                case 3:
                    // Hela trettio sekunder borta: datorn tar över, och sedan får spelaren gården igen.
                    table.Network.Cut(table.Seats[who].Transport, blocked: true);
                    table.Run(33_000);
                    table.Network.Unblock(table.Seats[who].Transport);
                    break;
            }
        }
        table.RunUntil(() => table.Seats.All(s => s.Session.InControl), 180_000, "alla tillbaka");
        table.Run(10_000);
        Report($"{minutes} minuter", table);
        int tick = table.Seats.Min(s => s.Ticks);
        output.WriteLine($"{tick} tick, {table.Host.Game!.Replay.Commands.Count} kommandon, omstarter {string.Join(", ", table.Seats.Select(s => s.Restarts))}");
        Table.AssertSame(table.Seats, tick);
        Assert.All(table.Seats, s => Assert.Equal(-1, s.Session.DesyncTick));
        Assert.All(table.Seats, s => Assert.DoesNotContain(s.State.Players, p => p.IsComputer));
    }
}
