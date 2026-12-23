using Hallonkriget.Sim.Ai;
using Hallonkriget.Sim.Replay;

namespace Hallonkriget.Sim.Tests.Replay;

public class ReplayTests
{
    /// <summary>Brödgårdens byggordning i några minuter, inspelad.</summary>
    /// <summary>flat: kartan som den var före höjderna, för filer i äldre format.</summary>
    private static (Sim.Replay.Replay Replay, GameState State) Record(int minutes, bool flat = false)
    {
        var order = TestData.Order("brodgarden");
        var map = TestData.Map(order.MapId);
        if (flat) map = map with { Heights = Array.Empty<byte>() };
        var setup = MatchSetup.OnMap(1958, map, TestData.Game, (Faction.Torpet, false));
        var state = GameState.NewMatch(setup);
        var replay = new Sim.Replay.Replay(1958, map, setup.Players, TestData.Game.Fingerprint);
        var player = new BuildOrderPlayer(order, 0);
        for (int t = 0; t < minutes * 600; t++)
        {
            var commands = player.Next(state);
            replay.Record(state.TickCount, commands);
            state.Tick(commands);
            replay.AfterTick(state);
        }
        return (replay, state);
    }

    [Fact]
    public void SavedGameLoadsToTheSameState()
    {
        var (replay, original) = Record(8);
        var bytes = replay.ToBytes();
        var loaded = Sim.Replay.Replay.FromBytes(bytes).Play(TestData.Game);

        Assert.Equal(original.TickCount, loaded.TickCount);
        Assert.Equal(original.Hash(), loaded.Hash());
        Assert.True(bytes.Length < 20_000, $"reprisen är {bytes.Length} byte");
    }

    [Fact]
    public void LoadingCanStopAtAnEarlierTick()
    {
        var (replay, _) = Record(3);
        var state = replay.Play(TestData.Game, untilTick: 1234);
        Assert.Equal(1234, state.TickCount);
    }

    [Fact]
    public void AChangedChecksumIsFoundAtItsTick()
    {
        var (replay, _) = Record(3);
        var bytes = replay.ToBytes();
        // Den sista kontrollsumman ligger precis före sista ticket i filen. Ändra en byte i den.
        int endTickBytes = 2; // 1800 som varint
        bytes[^(endTickBytes + 3)] ^= 0x40;
        var e = Assert.Throws<ReplayMismatchException>(() => Sim.Replay.Replay.FromBytes(bytes).Play(TestData.Game));
        Assert.Equal(1800, e.Tick);
    }

    [Fact]
    public void OtherDataIsRefused()
    {
        var (replay, _) = Record(1);
        var other = new Sim.Replay.Replay(replay.Seed, replay.Map, replay.Players, replay.DataFingerprint + 1);
        Assert.Throws<ReplayMismatchException>(() => other.Play(TestData.Game));
    }

    [Fact]
    public void AFileSaysWhichVersionOfTheGameWroteIt()
    {
        var (replay, _) = Record(1);
        Assert.Equal(GameVersion.Current, Sim.Replay.Replay.FromBytes(replay.ToBytes()).Version);
        using var file = new MemoryStream(replay.ToBytes());
        Assert.Equal(new ReplayHeader(Sim.Replay.Replay.FormatVersion, Sim.Replay.Replay.RulesVersion, GameVersion.Current), Sim.Replay.Replay.ReadHeader(file));
    }

    /// <summary>Resten av en fil från en nyare version kan se ut hur som helst, men början går att läsa.</summary>
    [Fact]
    public void TheVersionOfANewerFileCanBeRead()
    {
        var file = "HKREPRIS"u8.ToArray().Concat(new byte[] { 100, 60, 12 }).Concat("1.4.0"u8.ToArray()).ToArray();
        file[10] = 10; // längden av texten, som zigzag-varint
        Assert.Throws<InvalidDataException>(() => Sim.Replay.Replay.FromBytes(file));
        Assert.Equal(new ReplayHeader(50, 30, "1.4.0"), Sim.Replay.Replay.ReadHeader(new MemoryStream(file)));
    }

    [Fact]
    public void FilesFromBeforeTheVersionCanStillBeRead()
    {
        // Format 4 har varken spelets version eller kartans höjder, och kartorna var platta då.
        var old = Record(1, flat: true).Replay.ToBytes(4);
        var replay = Sim.Replay.Replay.FromBytes(old);
        Assert.Equal("", replay.Version);
        Assert.True(replay.Fits(TestData.Game));
        Assert.Equal(600, replay.Play(TestData.Game).TickCount);
    }

    [Fact]
    public void FilesFromBeforeTheHeightsCanStillBeRead()
    {
        // Format 5 har spelets version men inga höjder.
        var replay = Sim.Replay.Replay.FromBytes(Record(1, flat: true).Replay.ToBytes(5));
        Assert.Equal(GameVersion.Current, replay.Version);
        Assert.Empty(replay.Map.Heights);
        Assert.Equal(600, replay.Play(TestData.Game).TickCount);
    }

    [Fact]
    public void NotAReplay()
    {
        Assert.Throws<InvalidDataException>(() => Sim.Replay.Replay.FromBytes(new byte[] { 1, 2, 3, 4, 5, 6, 7, 8, 9 }));
    }

    /// <summary>Listan med sparade spel läser alla filer i mappen. En trasig får inte stoppa menyn.</summary>
    [Fact]
    public void ABrokenFileIsRefusedInAnOrderlyWay()
    {
        var bytes = Record(1).Replay.ToBytes();
        var rng = new Hallonkriget.Sim.Determinism.Rng(3);
        int refused = 0;
        for (int i = 0; i < 4000; i++)
        {
            var broken = bytes[..(rng.Chance(30) ? rng.Next(bytes.Length) : bytes.Length)];
            for (int k = 0; k < 3 && broken.Length > 9; k++) broken[rng.Range(8, broken.Length - 1)] = (byte)rng.Next(256);
            try
            {
                Assert.NotEmpty(Sim.Replay.Replay.FromBytes(broken).Players);
            }
            catch (Exception e) when (e is InvalidDataException or EndOfStreamException)
            {
                refused++;
            }
        }
        Assert.True(refused > 1000);
    }

    /// <summary>
    /// Reprisregressionen (implementationsplanen, Tester): sparade repriser med samma regelversion ska
    /// spelas upp med samma kontrollsummor. Har simuleringen eller speldatan ändrats med flit höjs
    /// Replay.RulesVersion, och en ny reprisfil spelas in med kommandot i sim/Replay/README.md.
    /// </summary>
    [Fact]
    public void SavedReplaysStillGiveTheSameChecksums()
    {
        var dir = Path.Combine(ArchitectureTests.RepoRoot(), "sim.tests", "Replays");
        var files = Directory.GetFiles(dir, "*.hkr");
        Assert.NotEmpty(files);
        int current = 0;
        foreach (var file in files)
        {
            var replay = Sim.Replay.Replay.FromBytes(File.ReadAllBytes(file));
            if (replay.Rules != Sim.Replay.Replay.RulesVersion) continue;
            current++;
            Assert.True(replay.DataFingerprint == TestData.Game.Fingerprint,
                $"{Path.GetFileName(file)}: speldatan har ändrats. Höj Replay.RulesVersion och spela in reprisen igen (sim/Replay/README.md).");
            var state = replay.Play(TestData.Game);
            Assert.Equal(replay.Checksums[^1].Hash, state.Hash());
        }
        Assert.True(current > 0, $"Ingen reprisfil har regelversion {Sim.Replay.Replay.RulesVersion}. Spela in en (sim/Replay/README.md).");
    }
}
