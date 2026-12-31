using System.Collections.Concurrent;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Determinism;
using Hallonkriget.Sim.Replay;
using Xunit.Abstractions;

namespace Hallonkriget.Net.Tests;

/// <summary>
/// Någon i matchen har ett trasigt spel, eller ett elakt: det skickar meddelanden som går att läsa men inte stämmer, och en del som
/// inte går att läsa. De andra får inte krascha av det, och de som är hela ska räkna lika. NetCodecTests provar bara läsningen;
/// här tar en riktig värd och en riktig gäst emot det. HALLON_LANGKORNING gör det längre.
/// </summary>
public class BrokenPeerTests(ITestOutputHelper output)
{
    private static int Rounds => int.TryParse(Environment.GetEnvironmentVariable("HALLON_LANGKORNING"), out int n) ? n : 0;

    /// <summary>Skickar ibland något annat än det som spelet ville ha skickat, och ibland samma sak en gång till.</summary>
    private sealed class BrokenTransport(ITransport inner, ulong seed) : ITransport
    {
        private readonly Rng _rng = new(seed);
        private readonly List<byte[]> _sent = new();

        /// <summary>Så många av hundra meddelanden är trasiga.</summary>
        public int Percent { get; set; }
        public int Broken { get; private set; }

        /// <summary>Det senaste trasiga, så att den som läser ett fel ser vad som kom.</summary>
        public string Last { get; private set; } = "";
        public byte Round { get; set; }
        public int Step { get; set; }
        public int Seat { get; set; }

        /// <summary>Bara sådant som går att läsa och kommer från rätt plats, så att den trasiga får vara kvar länge.</summary>
        public bool Polite { get; init; }

        /// <summary>Ändrar det som gästen berättar för en ny värd om stegen den har hört.</summary>
        public Func<History, History>? InHistory { get; init; }

        /// <summary>Skickar värdens sorters meddelanden också.</summary>
        public bool AsHost { get; init; }

        public void Connect() => inner.Connect();
        public void Send(int peer, byte[] data) => inner.Send(peer, Maybe(data));
        public void SendFast(int peer, byte[] data) => inner.SendFast(peer, Maybe(data));
        public void Disconnect(int peer) => inner.Disconnect(peer);
        public string AddressOf(int peer) => inner.AddressOf(peer);
        public bool TryReceive(out TransportEvent e) => inner.TryReceive(out e);
        public void Dispose() => inner.Dispose();

        private byte[] Maybe(byte[] data)
        {
            if (_sent.Count < 400) _sent.Add(data);
            else _sent[_rng.Next(_sent.Count)] = data;
            if (InHistory is not null && NetCodec.Decode(data) is History history)
            {
                Broken++;
                return NetCodec.Encode(InHistory(history) with { Round = history.Round });
            }
            if (!_rng.Chance(Percent)) return data;
            Broken++;
            switch (Polite ? 7 : _rng.Next(8))
            {
                case 0:
                    Last = "avklippt";
                    return data[.._rng.Next(data.Length + 1)];
                case 1:
                {
                    var changed = (byte[])data.Clone();
                    for (int n = _rng.Range(1, 3); n > 0; n--) changed[_rng.Next(changed.Length)] = (byte)_rng.Next(256);
                    Last = "ändrade byte";
                    return changed;
                }
                case 2:
                    Last = "ett gammalt en gång till";
                    return _sent[_rng.Next(_sent.Count)];
                default:
                    var message = Any();
                    Last = message.ToString()!;
                    return NetCodec.Encode(message);
            }
        }

        private int Number() => _rng.Next(8) switch
        {
            0 => int.MaxValue, 1 => int.MinValue, 2 => -1, 3 => 0, 4 => 1, 5 => Step + _rng.Range(-70, 70), 6 => _rng.Range(-300, 300), _ => _rng.Next(int.MaxValue),
        };

        private int StepNear() => IntMath.Clamp(!Polite && _rng.Next(6) == 0 ? _rng.Next(Lockstep.LastStep) : Step + _rng.Range(-70, Polite ? 60 : 70), 0, Lockstep.LastStep);
        private byte Who() => (byte)(Polite || _rng.Chance(75) ? Seat : _rng.Next(5) == 0 ? _rng.Next(256) : _rng.Next(4));
        private string Words() => _rng.Next(4) switch { 0 => "", 1 => "Spelare 1", 2 => new string('å', _rng.Range(1, 200)), _ => "a\u0000\n\t\u202e" };
        private T One<T>() where T : struct, Enum => Enum.GetValues<T>()[_rng.Next(Enum.GetValues<T>().Length)];

        private Command[] Orders(byte player, int step)
        {
            var orders = new Command[_rng.Chance(70) ? _rng.Range(0, 3) : _rng.Range(0, 60)];
            for (int i = 0; i < orders.Length; i++)
            {
                var type = One<CommandType>();
                if (Polite && type == CommandType.HumanReturns) type = CommandType.MoveGroup;
                orders[i] = new Command(step, player, type, Small(), Small(), Small());
            }
            return orders;
            int Small() => _rng.Chance(70) ? _rng.Range(-2, 90) : Number();
        }

        private NetMessage Any()
        {
            byte who = Who();
            int step = StepNear();
            var message = Kind();
            return message with { Round = Polite || _rng.Chance(90) ? Round : (byte)_rng.Next(256) };

            NetMessage Kind() => _rng.Next(AsHost ? 21 : Polite ? 14 : 16) switch
            {
                0 => new Choose(Number(), One<Faction>(), _rng.Chance(50), (byte)_rng.Next(256), (byte)_rng.Next(256)),
                1 => new Sit(Words()),
                2 => new Ping(Number(), Number(), Number(), Number()),
                3 or 4 or 5 => new StepBatch(who, step, Orders(who, step)),
                6 => new Recent(Enumerable.Range(0, _rng.Range(0, 5)).Select(_ => Lists(Who())).ToArray()),
                7 => new Checksum(who, _rng.Chance(50) ? step * 10 : Number(), (ulong)Number()),
                8 => _rng.Chance(10) || Polite ? _rng.Chance(Polite ? 2 : 100) ? new DesyncFound(Number()) : new Ask(Wish.Resume) : new Pong(Number(), Number()),
                9 => History(),
                10 => new Ask(One<Wish>()),
                11 => new Say(who, _rng.Chance(50), Words(), Words()),
                12 => new Mark(who, One<MarkKind>(), Number(), Number()),
                13 => new Picked(who, One<PickKind>(), Enumerable.Range(0, _rng.Range(0, 60)).Select(_ => Number()).ToArray()),
                14 => new Hello(NetCodec.ProtocolVersion, Number(), (ulong)Number(), Words(), (ulong)Number(), IntMath.Max(0, Number())),
                15 => _rng.Chance(10) ? new Leave() : new Hallonkriget.Net.HostVersion("9.9.9"),
                16 => new Status(Number(), Number(), Number(), Number(), Number(), Number(), Enumerable.Range(0, _rng.Range(0, 5)).Select(_ => new PlayerLink(One<LinkState>(), Number(), Number())).ToArray()),
                17 => new Heirs(Enumerable.Range(0, _rng.Range(0, 5)).Select(_ => Words()).ToArray()),
                18 => Lobby(),
                19 => Start(),
                _ => _rng.Chance(5) ? new Goodbye(One<GoodbyeReason>()) : new Say(who, false, Words(), Words()),
            };

            RecentLists Lists(byte player)
            {
                int first = StepNear();
                return new RecentLists(player, first, Enumerable.Range(0, _rng.Range(0, 6)).Select(i => _rng.Chance(30) ? null : Orders(player, first + i)).ToArray());
            }

            NetMessage History()
            {
                int players = _rng.Chance(70) ? 3 : _rng.Range(0, 5);
                return new History(step, players, Enumerable.Range(0, _rng.Range(0, 5)).Select(i => Enumerable.Range(0, players).Select(p => _rng.Chance(40) ? null : Orders((byte)p, step + i)).ToArray()).ToArray());
            }

            NetMessage Lobby()
            {
                var slots = Enumerable.Range(0, _rng.Range(1, 5)).Select(_ => new LobbySlot(Words(), One<SlotKind>(), One<Faction>(), One<Difficulty>(), true, (byte)_rng.Next(256), (byte)_rng.Next(256))).ToArray();
                return new LobbyUpdate(Number(), _rng.Next(slots.Length), Words(), Number(), slots, One<MatchStart>(), One<VictoryRule>(), Number(), One<SightRule>(), One<PlaceRule>());
            }

            NetMessage Start()
            {
                // En riktig uppsättning med något ändrat, så att den ofta går att läsa men inte att spela.
                var map = _rng.Chance(50) ? TestData.FourFarms : TestData.Battlefield(2);
                var players = Enumerable.Range(0, _rng.Range(0, 5)).Select(_ => new PlayerSetup(One<Faction>(), _rng.Chance(30), null, One<Difficulty>(), (byte)_rng.Next(4))).ToArray();
                var setup = new Replay((ulong)_rng.Next(4), map, players, TestData.Game.FingerprintFor(null, SightRule.All, PlaceRule.None)) { Start = One<MatchStart>(), Victory = One<VictoryRule>() }.ToBytes();
                for (int n = _rng.Range(0, 2); n > 0; n--) setup[_rng.Next(setup.Length)] = (byte)_rng.Next(256);
                var names = Enumerable.Range(0, _rng.Range(1, 4)).Select(_ => Words()).ToArray();
                return new StartMatch((byte)_rng.Next(names.Length), 7, IntMath.Max(0, Number()), names, setup, (byte)_rng.Next(names.Length), step, _rng.Chance(50),
                    _rng.Chance(50) ? null : names.Select(_ => (byte)_rng.Next(5)).ToArray());
            }
        }
    }

    [Fact]
    public void ABrokenGuestDoesNotBringTheOthersDown()
    {
        var wrong = new ConcurrentBag<string>();
        int broken = 0, returns = 0, stopped = 0;
        long ticks = 0;
        Parallel.For(0, Rounds > 0 ? Rounds * 20 : 12, i =>
        {
            var table = new Table((ulong)(40 + i), i % 3 == 2 ? TestData.Battlefield(4) : TestData.FourFarms);
            var good = table.Join("Spelare 1");
            table.Run(500);
            var transport = new BrokenTransport(table.Network.CreateClient(), (ulong)(900 + i)) { Seat = 2, Polite = i % 2 == 0 };
            var evil = new Seat(new ClientSession(transport, TestData.Game, "Trasig"), transport);
            table.Seats.Add(evil);
            table.Run(500);
            foreach (var seat in new[] { good, evil }) ((ClientSession)seat.Session).Choose(Faction.Storgarden, ready: true);
            table.RunUntil(() => table.Host.CanStart, 10_000, "alla klara");
            bool started = i % 4 != 3 && table.Host.Start((ulong)(3 + i));
            for (int p = 0; p < 2; p++) table.Seats[p].Player = new RandomPlayer((byte)p, (ulong)(i * 7 + p));
            transport.Percent = i % 4 < 2 ? 3 : 25;
            try
            {
                for (int s = 0; s < 400; s++)
                {
                    transport.Round = Round(table.Host);
                    transport.Step = table.Host.Game?.NextStep ?? 0;
                    table.Run(100);
                    // Den som har fått hej då kommer tillbaka under samma namn, och börjar om från noll.
                    if (evil.Session.Phase != SessionPhase.Ended) continue;
                    if (table.Host.Phase == SessionPhase.Desynced) break;
                    table.Seats.Remove(evil);
                    Interlocked.Add(ref broken, transport.Broken);
                    Interlocked.Increment(ref returns);
                    transport = new BrokenTransport(table.Network.CreateClient(), (ulong)(2000 + i * 500 + s)) { Seat = 2, Percent = transport.Percent, Polite = transport.Polite };
                    evil = new Seat(new ClientSession(transport, TestData.Game, "Trasig"), transport);
                    table.Seats.Add(evil);
                }
                // Den trasiga går. Det den pausade eller höll upp ska de andra kunna spela vidare från.
                evil.Session.Leave();
                table.Seats.Remove(evil);
                table.Host.Request(Wish.Resume);
                int before = good.Ticks;
                table.Run(NetSession.PatienceMs + HostSession.ResumeMs + 5_000);
                if (table.Host.Phase == SessionPhase.Desynced) Interlocked.Increment(ref stopped);
                else if (started && (good.Session.Phase != SessionPhase.Playing || good.Ticks < before + 10)) wrong.Add($"{i}: den hela gästen är {good.Session.Phase} vid tick {good.Ticks}, värden vid {table.Seats[0].Ticks}, förut {before}, {table.Host.Status}");
                int until = Math.Min(table.Seats[0].Ticks, good.Ticks) / 10 * 10;
                Interlocked.Add(ref ticks, until);
                for (int t = 10; t <= until; t += 10)
                    if (table.Seats[0].Hashes[t] != good.Hashes[t])
                    {
                        wrong.Add($"{i}: värden och den hela gästen skiljer sig vid tick {t}");
                        break;
                    }
            }
            catch (Exception e)
            {
                wrong.Add($"{i}: efter {transport.Last}: {e}");
            }
            Interlocked.Add(ref broken, transport.Broken);
        });
        output.WriteLine($"{broken} trasiga meddelanden, {returns} gånger tillbaka, {stopped} matcher stoppade av den trasiga, {ticks} tick lika");
        foreach (var w in wrong.OrderBy(w => w)) output.WriteLine(w);
        Assert.True(broken > 200);
        Assert.Empty(wrong);
    }

    /// <summary>
    /// Bara värden lämnar över en gård till datorn, i det första steget som saknas. Gjorde en gäst det längre fram blev det ett hål före,
    /// och eftersom platsen då redan var datorns fyllde ingen i det: matchen stod stilla för alltid, också när gästen hade gått.
    /// </summary>
    [Fact]
    public void AGuestCannotHandOverItsFarmFurtherOnAndStopTheMatch()
    {
        var table = Table.Playing(3, seed: 21);
        table.Run(3_000);
        int step = table.Host.Game!.NextStep + 40;
        var orders = new[] { new Command(step, 2, CommandType.ComputerTakeover, (int)Difficulty.Normal) };
        table.Seats[2].Transport.Send(ITransport.HostPeer, NetCodec.Encode(new StepBatch(2, step, orders) { Round = table.Host.Lobby.Round }));
        table.Run(200);
        table.Seats[2].Session.Leave();
        table.Seats.RemoveAt(2);
        table.Run(NetSession.PatienceMs + 15_000);
        Assert.True(table.Seats[0].Ticks > step + 50, $"värden står vid {table.Seats[0].Ticks}");
        Table.AssertSame(table.Seats, Math.Min(table.Seats[0].Ticks, table.Seats[1].Ticks) / 10 * 10);
    }

    /// <summary>
    /// Alla skickar sina senaste listor flera gånger. En lista som värden redan har är inget skäl att säga hej då, vad som än står i den:
    /// den kan ha kommit därifrån. En ny lista som ger tillbaka en gård är det fortfarande.
    /// </summary>
    [Theory, InlineData(CommandType.HumanReturns, false), InlineData(CommandType.ComputerTakeover, false), InlineData(CommandType.HumanReturns, true), InlineData(CommandType.ComputerTakeover, true)]
    public void OnlyANewListCanBeAgainstTheRules(CommandType type, bool isNew)
    {
        var table = Table.Playing(3, seed: 23);
        table.Run(3_000);
        var game = table.Host.Game!;
        int step = isNew ? game.NextStep + 40 : game.FirstMissing(2) - 1;
        Assert.Equal(!isNew, game.HasBatch(2, step));
        table.Seats[2].Transport.Send(ITransport.HostPeer, NetCodec.Encode(new StepBatch(2, step, new[] { new Command(step, 2, type, 1, 0, 0) }) { Round = table.Host.Lobby.Round }));
        table.Run(500);
        Assert.Equal(isNew ? SessionPhase.Ended : SessionPhase.Playing, table.Seats[2].Session.Phase);
    }

    /// <summary>Vägen till en ny värd för den som har ett trasigt spel: det är trasigt där också.</summary>
    private sealed class BrokenHeirs(IHeirs inner, Func<ITransport, ITransport> through) : IHeirs
    {
        public ITransport OpenHost(int player) => inner.OpenHost(player);
        public ITransport ClientTo(string address, int player) => through(inner.ClientTo(address, player));
    }

    /// <summary>
    /// En startad match för fyra där den sista har ett helt spel, tills värden försvinner och den ska berätta för en ny värd vad den har
    /// hört. Då går det genom change.
    /// </summary>
    private static Table WithABrokenHistory(ulong seed, int maxDelay, Func<History, History> change)
    {
        var table = new Table(seed, TestData.FourFarms) { Network = { MinDelayMs = 10, MaxDelayMs = maxDelay, Reorder = seed % 2 == 0 } };
        for (int p = 1; p < 3; p++)
        {
            table.Join($"Spelare {p}");
            table.Run(500 + 4 * maxDelay);
        }
        var transport = table.Network.CreateClient();
        var heirs = new BrokenHeirs(table.Network.HeirsFor(transport), t => new BrokenTransport(t, seed) { InHistory = change });
        table.Seats.Add(new Seat(new ClientSession(transport, TestData.Game, "Trasig", heirs), transport));
        table.Run(500 + 4 * maxDelay);
        foreach (var seat in table.Seats.Skip(1)) ((ClientSession)seat.Session).Choose(Faction.Storgarden, ready: true);
        table.RunUntil(() => table.Host.CanStart, 10_000, "alla klara");
        Assert.True(table.Host.Start(seed));
        for (int p = 0; p < 4; p++) table.Seats[p].Player = new RandomPlayer((byte)p, seed * 7 + (ulong)p);
        return table;
    }

    /// <summary>
    /// Samma sak när värden har försvunnit. Den nya värden tog emot allt som gästen sa att den hade hört, också ett övertagande längre
    /// fram. Ingen fyllde hålet före det när gästen hade gått, och matchen stod för alltid.
    /// </summary>
    [Fact]
    public void AGuestCannotStopTheMatchAtANewHost()
    {
        int step = 0;
        var table = WithABrokenHistory(24, 60, h =>
        {
            step = h.FirstStep + 40;
            var steps = Enumerable.Range(0, 41).Select(i => i < h.Steps.Count ? h.Steps[i] : new Command[]?[h.Players]).ToArray();
            steps[40][3] = new[] { new Command(step, 3, CommandType.ComputerTakeover, (int)Difficulty.Normal) };
            return h with { Steps = steps };
        });
        table.Run(10_000);
        table.Host.Dispose();
        table.Seats.RemoveAt(0);
        table.RunUntil(() => step > 0, 10_000, "framme hos den nya värden");
        table.Run(500);
        table.Seats[2].Session.Leave();
        table.Seats.RemoveAt(2);
        table.Run(NetSession.PatienceMs + 15_000);
        Assert.True(table.Seats.All(s => s.Ticks > step + 50), $"de andra står vid {table.Seats[0].Ticks} och {table.Seats[1].Ticks}");
        Table.AssertSame(table.Seats, table.Seats.Min(s => s.Ticks) / 10 * 10);
    }

    /// <summary>
    /// Berättar gästen att datorn har tagit dess egen gård, precis efter dess sista lista, gäller också listorna före, fast den nya värden
    /// inte har hört dem.
    /// </summary>
    [Fact]
    public void AGuestCanTellOfItsOwnHandover()
    {
        int step = 0, known = 0;
        Table? table = null;
        table = WithABrokenHistory(24, 60, h =>
        {
            known = table!.Host.Game!.FirstMissing(3);
            int own = Enumerable.Range(0, h.Steps.Count).Last(i => h.Steps[i][3] is not null) + 3;
            step = h.FirstStep + own;
            var steps = Enumerable.Range(0, Math.Max(h.Steps.Count, own + 1)).Select(i => i < h.Steps.Count ? h.Steps[i].ToArray() : new Command[]?[h.Players]).ToArray();
            for (int i = 0; i < own; i++) steps[i][3] ??= Array.Empty<Command>();
            steps[own][3] = new[] { new Command(step, 3, CommandType.ComputerTakeover, (int)Difficulty.Normal) };
            return h with { Steps = steps };
        });
        table.Run(10_000);
        var broken = table.Seats[3];
        table.Host.Dispose();
        table.Seats.RemoveAt(0);
        table.RunUntil(() => step > 0, 10_000, "framme hos den nya värden");
        table.Run(2_000);
        Assert.True(known < step, $"värden hade redan listorna till {step}");
        Assert.NotEqual(GoodbyeReason.BadMessage, broken.Session.EndReason);
        table.Seats.Remove(broken);
        table.RunUntil(() => table.Seats.All(s => s.TakenOverAt.ContainsKey(3)), 10_000, "överlämnad hos alla");
        Assert.All(table.Seats, s => Assert.Equal(step + 1, s.TakenOverAt[3]));
        table.Run(20_000);
        Table.AssertSame(table.Seats, table.Seats.Min(s => s.Ticks) / 10 * 10);
    }

    /// <summary>
    /// Säger historien att datorn har tagit över en annan gästs gård, just där en riktig värd hade gjort det, så gäller det. Men den gästen
    /// sitter kvar, och ska få börja om och få gården tillbaka, som när värden själv lämnar över en. Den blev stående för alltid.
    /// </summary>
    [Fact]
    public void TheGuestWhoseFarmWasHandedOverStartsAgainAtTheNewHost()
    {
        Table? table = null;
        int step = 0;
        table = WithABrokenHistory(26, 60, h =>
        {
            step = table!.Host.Game!.FirstMissing(2);
            var steps = Enumerable.Range(0, Math.Max(h.Steps.Count, step - h.FirstStep + 1)).Select(i => i < h.Steps.Count ? h.Steps[i].ToArray() : new Command[]?[h.Players]).ToArray();
            steps[step - h.FirstStep][2] = new[] { new Command(step, 2, CommandType.ComputerTakeover, (int)Difficulty.Normal) };
            return h with { Steps = steps };
        });
        table.Run(10_000);
        var (whole, broken) = (table.Seats[2], table.Seats[3]);
        table.Host.Dispose();
        table.Seats.RemoveAt(0);
        // Den hela kommer fram först, så att det är känt vilka listor som finns från den.
        table.RunUntil(() => table.Seats[0].Session.IsHost, 10_000, "en ny värd");
        broken.Frozen = true;
        table.RunUntil(() => table.Host.GatheringFor.SequenceEqual(new[] { 3 }), 10_000, "framme, den hela");
        broken.Frozen = false;
        table.RunUntil(() => step > 0, 10_000, "framme, den trasiga");
        table.Run(500);
        broken.Session.Leave();
        table.Seats.Remove(broken);
        table.RunUntil(() => whole.ReturnedAt.ContainsKey(2) && whole.Session.InControl, 60_000, "tillbaka på gården");
        Assert.Equal(step + 1, whole.TakenOverAt[2]);
        int until = table.Host.Game!.NextStep + 300;
        table.RunUntil(() => table.Seats.All(s => s.Ticks >= until), 60_000, "igång igen");
        Table.AssertSame(table.Seats, until / 10 * 10);
    }

    /// <summary>
    /// Slumpade fel i historien till en ny värd: listor, övertaganden och återkomster som ingen har skickat, mest i den trasigas eget namn
    /// och i den gamla värdens. De som är kvar ska kunna spela vidare och räkna lika. Säger den trasiga något annat i en hel spelares namn
    /// än det den själv har räknat med stannar matchen med besked, och det räknas för sig.
    /// </summary>
    [Fact]
    public void ABrokenHistoryDoesNotStopTheOthers()
    {
        var wrong = new ConcurrentBag<string>();
        int told = 0, refused = 0, stopped = 0;
        Parallel.For(0, Rounds > 0 ? Rounds * 100 : 40, i =>
        {
            var rng = new Rng((ulong)(6000 + i));
            var said = new List<string>();
            var table = WithABrokenHistory((ulong)(300 + i), rng.Range(20, 200), h =>
            {
                Interlocked.Increment(ref told);
                var steps = Enumerable.Range(0, Math.Max(h.Steps.Count, rng.Range(1, 70))).Select(n => n < h.Steps.Count ? h.Steps[n].ToArray() : new Command[]?[h.Players]).ToArray();
                for (int n = rng.Range(1, 6); n > 0; n--)
                {
                    int at = rng.Next(steps.Length), seat = rng.Chance(60) ? 3 : rng.Chance(80) ? 0 : rng.Next(4), step = h.FirstStep + at;
                    var type = rng.Chance(50) ? CommandType.ComputerTakeover : rng.Chance(40) ? CommandType.HumanReturns : CommandType.MoveGroup;
                    steps[at][seat] = rng.Chance(15) ? Array.Empty<Command>() : new[] { new Command(step, (byte)seat, type, type == CommandType.HumanReturns ? rng.Next(4) : 1, 0, 0) };
                    said.Add($"{type} plats {seat} steg {step}");
                }
                return h with { Steps = steps };
            });
            try
            {
                table.Run(rng.Range(1_000, 8_000));
                if (rng.Chance(50)) table.Host.Dispose();
                else table.Network.Kill(table.Seats[0].Transport);
                table.Seats.RemoveAt(0);
                var evil = table.Seats[2];
                table.Run(rng.Range(5_000, 60_000));
                if (evil.Session.EndReason == GoodbyeReason.BadMessage) Interlocked.Increment(ref refused);
                evil.Session.Leave();
                table.Seats.Remove(evil);
                table.Run(2 * NetSession.PatienceMs + 15_000);
                int before = table.Seats.Min(s => s.Ticks);
                table.Run(NetSession.PatienceMs + 15_000);
                if (table.Seats.Any(s => s.Session.Phase == SessionPhase.Desynced)) Interlocked.Increment(ref stopped);
                else if (table.Seats.Any(s => s.Session.Phase != SessionPhase.Playing || s.Ticks < before + 100))
                    wrong.Add($"{i}: står vid {string.Join(", ", table.Seats.Select(s => $"{s.Ticks} ({s.Session.Phase})"))}, förut {before}, efter {string.Join("; ", said)}");
                else Table.AssertSame(table.Seats, table.Seats.Min(s => s.Ticks) / 10 * 10);
            }
            catch (Exception e)
            {
                wrong.Add($"{i}: efter {string.Join("; ", said)}: {e}");
            }
        });
        output.WriteLine($"{told} trasiga historier, {refused} fick nej, {stopped} matcher stannade med besked");
        foreach (var w in wrong.OrderBy(w => w)) output.WriteLine(w);
        Assert.True(told > 20);
        Assert.Empty(wrong);
    }

    /// <summary>
    /// Gästen gör sina listor färdiga för hela försprånget på en gång och skickar dem. Sa värden att försprånget var elva dygn blev
    /// det miljontals listor, och spelet stod stilla medan minnet fylldes. En riktig värd går aldrig över MaxLeadMs.
    /// </summary>
    [Theory, InlineData(NetSession.MaxLeadMs, false), InlineData(NetSession.MaxLeadMs + 1, true), InlineData(1_000_000, true), InlineData(-1, true)]
    public void AGuestDoesNotBelieveInAnUnreasonableLead(int leadMs, bool refuses)
    {
        var table = Table.Playing(2, seed: 22);
        table.Run(3_000);
        var guest = table.Seats[1];
        int before = guest.Session.Game!.NextStep;
        // Numret är högre än något som värden själv hinner till.
        table.Seats[0].Transport.Send(1, NetCodec.Encode(new Status(1_000, leadMs, -1, 0, -1, -1, Array.Empty<PlayerLink>()) { Round = table.Host.Lobby.Round }));
        table.Run(200);
        Assert.Equal(refuses, guest.Session.Phase == SessionPhase.Ended);
        if (refuses) Assert.Equal(GoodbyeReason.BadMessage, guest.Session.EndReason);
        Assert.InRange(guest.Session.Game?.NextCommandTick ?? before, before, before + 20);
    }

    [Fact]
    public void ABrokenHostDoesNotBringAGuestDown()
    {
        var wrong = new ConcurrentBag<string>();
        int broken = 0, tables = 0;
        Parallel.For(0, Rounds > 0 ? Rounds * 200 : 100, i =>
        {
            BrokenTransport? transport = null;
            var table = new Table((ulong)(70 + i), i % 3 == 2 ? TestData.Battlefield(4) : TestData.FourFarms, inner => transport = new BrokenTransport(inner, (ulong)(4000 + i)) { AsHost = true, Seat = 0 });
            var guests = new[] { table.Join("Spelare 1"), table.Join("Spelare 2") };
            table.Run(500);
            if (i % 5 == 4) transport!.Percent = 10;
            foreach (var g in guests) ((ClientSession)g.Session).Choose(Faction.Storgarden, ready: true);
            table.Run(500);
            table.Host.Start((ulong)(3 + i));
            for (int p = 0; p < 3; p++) table.Seats[p].Player = new RandomPlayer((byte)p, (ulong)(i * 7 + p));
            table.Run(1000);
            transport!.Percent = i % 2 == 0 ? 3 : 25;
            Interlocked.Increment(ref tables);
            try
            {
                for (int s = 0; s < 100 && guests.Any(g => g.Session.Phase != SessionPhase.Ended); s++)
                {
                    transport.Round = Round(table.Host);
                    transport.Step = table.Host.Game?.NextStep ?? 0;
                    table.Run(100);
                    // Det gränssnittet gör när det ritar och någon klickar.
                    foreach (var g in guests)
                        if (g.Session.Phase == SessionPhase.Lobby) ((ClientSession)g.Session).Choose(Faction.Torpet, ready: true);
                }
            }
            catch (Exception e)
            {
                wrong.Add($"{i}: efter {transport.Last}: {e}");
            }
            Interlocked.Add(ref broken, transport.Broken);
        });
        output.WriteLine($"{broken} trasiga meddelanden i {tables} matcher");
        foreach (var w in wrong.OrderBy(w => w)) output.WriteLine(w);
        Assert.True(broken > 200);
        Assert.Empty(wrong);
    }

    private static byte Round(HostSession host) => host.Lobby.Round;
}
