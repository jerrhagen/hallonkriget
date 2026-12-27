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
        new HostVersion("1.12.3"),
        new LobbyUpdate(4, 1, "grannarna", 2, new[]
        {
            new LobbySlot("Aron", SlotKind.Human, Faction.Torpet, Difficulty.Normal, true, 1, 5),
            new LobbySlot("Datorn", SlotKind.Computer, Faction.Storgarden, Difficulty.Hard, true),
            new LobbySlot("Lina", SlotKind.Human, Faction.Torpet, Difficulty.Normal, false, 1, 5, Shares: 0),
        }, MatchStart.Quick, VictoryRule.StoresOnly, 7, SightRule.Seen, PlaceRule.Places),
        new Choose(3, Faction.Storgarden, true, 2, 4),
        new Sit("Åsa"),
        new Sit(""),
        new StartMatch(1, 99, 40, new[] { "Aron", "Åsa" }, new byte[] { 1, 2, 3 }, 1, 38, true) { Round = 3 },
        new StartMatch(2, 99, 40, new[] { "Aron", "Åsa", "Lina" }, new byte[] { 1, 2, 3 }, 1, 38, false, new byte[] { 0, 1, 0 }) { Round = 3 },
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
        new Picked(2, PickKind.Groups, new[] { 4, 1 << 20 }) { Round = 4 },
        new Picked(0, PickKind.Nothing, Array.Empty<int>()),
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
        var bytes = NetCodec.Encode(new Hello(NetCodec.ProtocolVersion + 1, 1, 2, "x", 3, 4) { Version = "7.8.9" }).Concat(new byte[] { 9, 9, 9 }).ToArray();
        var hello = Assert.IsType<Hello>(NetCodec.Decode(bytes));
        Assert.Equal(NetCodec.ProtocolVersion + 1, hello.Protocol);
        Assert.Equal("7.8.9", hello.Version);
    }

    /// <summary>
    /// De här tre får aldrig se ut på ett annat sätt: alla versioner av spelet ska kunna läsa dem. Ändra inte testet.
    /// </summary>
    [Fact]
    public void WhatEveryVersionCanReadNeverChanges()
    {
        var hello = NetCodec.Encode(new Hello(4, 1, 2, "x", 3, 4) { Version = "0.9.0" });
        Assert.Equal(new byte[] { 1, (byte)'H', (byte)'K', (byte)'N', (byte)'E', (byte)'T', 8, 10, (byte)'0', (byte)'.', (byte)'9', (byte)'.', (byte)'0' }, hello[..13]);
        Assert.Equal(new byte[] { 12, 10, (byte)'0', (byte)'.', (byte)'9', (byte)'.', (byte)'0' }, NetCodec.Encode(new HostVersion("0.9.0")));
        Assert.Equal(new byte[] { 2, 12 }, NetCodec.Encode(new Goodbye(GoodbyeReason.OtherVersion)));
        // Före 0.9.0, protokoll 3: ingen version.
        Assert.Equal(new Hello(3, 0, 0, "", 0, 0) { Version = "" }, NetCodec.Decode(new byte[] { 1, (byte)'H', (byte)'K', (byte)'N', (byte)'E', (byte)'T', 6, 40, 1, 2, 3 }));
    }

    /// <summary>Versionen visas för spelaren. Text som inte är en version kommer inte igenom.</summary>
    [Fact]
    public void SomethingThatIsNotAVersionIsReadAsNothing()
    {
        Assert.Equal("", Assert.IsType<HostVersion>(NetCodec.Decode(NetCodec.Encode(new HostVersion("Skicka dina pengar")))).Version);
    }
}
