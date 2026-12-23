using Hallonkriget.Sim;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Determinism;

namespace Hallonkriget.Net.Tests;

public class NetCodecTests
{
    private static readonly Command[] Two =
    {
        new(84, 1, CommandType.PlaceBuilding, 12, -3, 70), new(84, 1, CommandType.HaltGroup, int.MaxValue, int.MinValue),
    };

    public static readonly NetMessage[] All =
    {
        new Hello(NetCodec.ProtocolVersion, 9, ulong.MaxValue, "Åsa", 77, 1234),
        new Goodbye(GoodbyeReason.OtherData),
        new Goodbye(GoodbyeReason.OtherRules, NetCodec.ProtocolVersion, 21),
        new LobbyUpdate(4, 1, "grannarna", 2, new[]
        {
            new LobbySlot("Aron", SlotKind.Human, Faction.Torpet, Difficulty.Normal, true, 1, 5),
            new LobbySlot("Datorn", SlotKind.Computer, Faction.Storgarden, Difficulty.Hard, true),
        }, MatchStart.Quick),
        new Choose(3, Faction.Storgarden, true, 2, 4),
        new StartMatch(1, 99, 40, new[] { "Aron", "Åsa" }, new byte[] { 1, 2, 3 }, 1, 38, true) { Round = 3 },
        new Heirs(new[] { "", "192.168.1.10" }),
        new StepBatch(1, 84, Two) { Round = 200 },
        new Recent(new[] { new RecentLists(1, 83, new[] { null, Two, Array.Empty<Command>() }), new RecentLists(0, 5, Array.Empty<Command[]?>()) }) { Round = 2 },
        new StepBatch(0, 7, Array.Empty<Command>()),
        new History(83, 3, new List<Command[]?[]> { new Command[]?[] { null, Array.Empty<Command>(), null }, new Command[]?[] { Array.Empty<Command>(), Two, null } }),
        new Checksum(2, 1240, 0xDEADBEEF12345678),
        new DesyncFound(1240),
        new Ping(1 << 29, 80, 123456, -3),
        new Pong(1 << 29, 123400) { Round = 9 },
        new Status(4, 130, 2, 60000, 3000, -1, new[] { new PlayerLink(LinkState.Here, 40), new PlayerLink(LinkState.CatchingUp, 90, 430) }),
        new Ask(Wish.WaitLonger),
        new Say(1, true, "Åsa", "Nu går vi på Storgården! 🐈"),
        new Mark(2, MarkKind.Help, 40, 70),
        new Leave(),
    };

    [Fact]
    public void EveryMessageSurvivesTheWire()
    {
        foreach (var message in All)
        {
            var bytes = NetCodec.Encode(message);
            var read = NetCodec.Decode(bytes);
            Assert.Equal(message.GetType(), read.GetType());
            Assert.Equal(bytes, NetCodec.Encode(read));
        }
        var history = (History)NetCodec.Decode(NetCodec.Encode(All.OfType<History>().Single()));
        Assert.Null(history.Steps[0][0]);
        Assert.Equal(Two, history.Steps[1][1]);
    }

    [Fact]
    public void AnEmptyStepIsAFewBytes()
    {
        Assert.InRange(NetCodec.Encode(new StepBatch(1, 18_000, Array.Empty<Command>())).Length, 1, 7);
    }

    /// <summary>Trasiga byte ger InvalidDataException och aldrig något annat.</summary>
    [Fact]
    public void BrokenMessagesAreRefused()
    {
        var rng = new Rng(17);
        int refused = 0;
        for (int i = 0; i < 50_000; i++)
        {
            var bytes = NetCodec.Encode(All[rng.Next(All.Length)]);
            int changes = rng.Range(1, 4);
            for (int c = 0; c < changes; c++) bytes[rng.Next(bytes.Length)] = (byte)rng.Next(256);
            if (rng.Chance(30)) bytes = bytes[..rng.Next(bytes.Length)];
            try
            {
                NetCodec.Decode(bytes);
            }
            catch (InvalidDataException)
            {
                refused++;
            }
        }
        Assert.True(refused > 10_000);
    }

    [Fact]
    public void CommandsForSomeoneElseAreRefused()
    {
        var bytes = NetCodec.Encode(new StepBatch(1, 42, new[] { new Command(84, 2, CommandType.HaltGroup) }));
        Assert.Throws<InvalidDataException>(() => NetCodec.Decode(bytes));
    }

    /// <summary>En annan version av spelet får sitt nej även om resten av dess Hello ser annorlunda ut.</summary>
    [Fact]
    public void AnotherProtocolVersionIsRecognized()
    {
        var bytes = NetCodec.Encode(new Hello(NetCodec.ProtocolVersion + 1, 1, 2, "x", 3, 4)).Concat(new byte[] { 9, 9, 9 }).ToArray();
        Assert.Equal(NetCodec.ProtocolVersion + 1, Assert.IsType<Hello>(NetCodec.Decode(bytes)).Protocol);
    }
}
