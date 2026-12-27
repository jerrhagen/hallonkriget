using Hallonkriget.Game.Net;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Map;
using SimReplay = Hallonkriget.Sim.Replay.Replay;

namespace Hallonkriget.Sim.Tests.Replay;

/// <summary>Att titta på en sparad match (game/Net/ReplayMatch.cs): samma match som spelades, framåt och bakåt.</summary>
public class ReplayMatchTests
{
    private static readonly GameData Data = TestData.Game;

    private static readonly Lazy<(SimReplay Replay, List<ulong> Hashes)> Played = new(() =>
    {
        var map = TestData.Map("grannarna");
        var setup = MatchSetup.OnMap(7, map, Data, new[] { new PlayerSetup(Faction.Torpet, true), new PlayerSetup(Faction.Storgarden, true) }) with { Start = MatchStart.Quick };
        var state = GameState.NewMatch(setup);
        var replay = SimReplay.For(setup);
        var hashes = new List<ulong> { state.Hash() };
        for (int i = 0; i < 1500; i++)
        {
            // En stig här och där, så att det finns kommandon att spela upp.
            var commands = i % 100 == 50 ? new[] { new Command(i, (byte)(i / 100 % 2), CommandType.PlanPath, 20 + i / 100, 20) } : Array.Empty<Command>();
            replay.Record(i, commands);
            state.Tick(commands);
            replay.AfterTick(state);
            hashes.Add(state.Hash());
        }
        return (SimReplay.FromBytes(replay.ToBytes()), hashes);
    });

    [Fact]
    public void ItIsTheSameMatchAtEveryTick()
    {
        var (replay, hashes) = Played.Value;
        var match = new ReplayMatch(Data, replay) { Speed = 8 };
        match.Ticked += () => Assert.Equal(hashes[match.State.TickCount], match.State.Hash());
        for (int frame = 0; frame < 10_000 && !match.AtEnd; frame++) match.Update(1 / 30.0);
        Assert.Equal(1500, match.State.TickCount);
        Assert.Equal(-1, match.WrongAt);
        // Den stannar vid slutet, och går inte förbi det.
        Assert.Equal(0, match.Speed);
        match.Speed = 1;
        match.Update(10);
        Assert.Equal(1500, match.State.TickCount);
    }

    [Fact]
    public void ItGoesBackAndForth()
    {
        var (replay, hashes) = Played.Value;
        var match = new ReplayMatch(Data, replay, watching: 1) { Speed = 4 };
        foreach (int tick in new[] { 900, 300, 301, 0, 1200, 5000 })
        {
            var from = match;
            int before = from.State.TickCount;
            match = match.At(tick);
            Assert.Equal(Math.Min(tick, 1500), match.State.TickCount);
            Assert.Equal(hashes[match.State.TickCount], match.State.Hash());
            Assert.Equal((4, 1), (match.Speed, (int)match.LocalPlayer));
            // Den som visas just nu rörs inte, vart vi än går: hoppet räknas på en annan tråd, och ljudet läser den varje bildruta.
            Assert.NotSame(from, match);
            Assert.NotSame(from.State, match.State);
            Assert.Equal((before, hashes[before]), (from.State.TickCount, from.State.Hash()));
        }
    }

    /// <summary>Den sparar en bild av matchen då och då, så att den inte behöver räkna om allt för att gå bakåt.</summary>
    [Fact]
    public void GoingBackStartsAtTheNearestMark()
    {
        var (replay, hashes) = Played.Value;
        var match = new ReplayMatch(Data, replay, watching: 1, markEvery: 400).At(1450);
        foreach (var (to, from) in new[] { (1390, 1200), (1200, 1200), (1199, 800), (399, 0), (950, 399), (410, 400) })
        {
            match = match.At(to);
            Assert.Equal((to, from), (match.State.TickCount, match.CountedFrom));
            Assert.Equal(hashes[to], match.State.Hash());
            // Det som hände gårdarna är detsamma som om den hade spelats dit från början, också för den man inte ser med.
            var whole = new ReplayMatch(Data, replay).At(to);
            foreach (byte player in new byte[] { 0, 1 })
            {
                whole.WatchAs(player);
                match.WatchAs(player);
                Assert.Equal(Hallonkriget.Sim.Replay.Snapshot.Write(whole.Memory, Data), Hallonkriget.Sim.Replay.Snapshot.Write(match.Memory, Data));
            }
        }
        // Och härifrån går den vidare till samma slut.
        Assert.Equal(hashes[1500], match.At(1500).State.Hash());
        Assert.Equal(-1, match.WrongAt);
    }

    [Fact]
    public void NothingYouDoChangesIt()
    {
        var (replay, hashes) = Played.Value;
        var match = new ReplayMatch(Data, replay);
        match.Submit(CommandType.PlanPath, 25, 25);
        match = match.At(400);
        match.WatchAs(1);
        match.WatchAs(7);
        Assert.Equal(1, match.LocalPlayer);
        Assert.Equal(hashes[600], match.At(600).State.Hash());
    }

    [Fact]
    public void AMatchFromOtherRulesIsRefused()
    {
        var old = new SimReplay(1, Played.Value.Replay.Map, Played.Value.Replay.Players, Data.Fingerprint, SimReplay.RulesVersion - 1);
        Assert.Throws<InvalidDataException>(() => new ReplayMatch(Data, old));
    }
}
