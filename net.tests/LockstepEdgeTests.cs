using Hallonkriget.Sim;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Replay;

namespace Hallonkriget.Net.Tests;

/// <summary>
/// Det en gäst får från värden som inte kan stämma. Värden tar inte emot listor mer än 64 steg fram, men gästen litade på
/// värdens stegnummer: en lista eller en historia för steg en halv miljard fick Lockstep att fylla på sin lista över steg
/// ända dit, och då tog minnet slut. Hittat i felsökningen (docs/granskning/felsokning.md).
/// </summary>
public class LockstepEdgeTests
{
    private static Lockstep Game()
    {
        var data = TestData.Game;
        var setup = MatchSetup.OnMap(4, TestData.Neighbours, data, new PlayerSetup(Faction.Torpet, false), new PlayerSetup(Faction.Storgarden, false));
        return new Lockstep(data, Replay.For(setup), 0);
    }

    [Fact]
    public void AStepFarBeyondAnyMatchIsRefused()
    {
        var game = Game();
        long before = GC.GetTotalMemory(true);
        // Först ett steg som är för stort men inte större än att provet överlever om det tas emot.
        Assert.False(game.AddBatch(1, 3_000_000, Array.Empty<Command>()));
        Assert.False(game.AddBatch(1, Lockstep.LastStep + 1, Array.Empty<Command>()));
        Assert.False(game.AddBatch(1, 500_000_000, Array.Empty<Command>()));
        game.AddHistory(new History(400_000_000, 2, new List<Command[]?[]> { new Command[]?[] { null, Array.Empty<Command>() } }));
        Assert.False(game.HasBatch(1, 400_000_000));
        Assert.True(GC.GetTotalMemory(true) - before < 50_000_000, "Listan över steg växte med stegnumret");
        // Det som hör till matchen tas emot som förut.
        Assert.True(game.AddBatch(1, Lockstep.HeadStart, Array.Empty<Command>()));
        Assert.True(game.AddBatch(1, 10_000, Array.Empty<Command>()));
    }

    /// <summary>Ett trasigt meddelande som ändå går att läsa ska inte heller kunna det.</summary>
    [Fact]
    public void ABatchForAnImpossibleStepIsABadMessage()
    {
        var bytes = NetCodec.Encode(new StepBatch(1, Lockstep.LastStep + 1, Array.Empty<Command>()));
        Assert.Throws<InvalidDataException>(() => NetCodec.Decode(bytes));
        Assert.IsType<StepBatch>(NetCodec.Decode(NetCodec.Encode(new StepBatch(1, Lockstep.LastStep, Array.Empty<Command>()))));
        var history = NetCodec.Encode(new History(Lockstep.LastStep, 2, new List<Command[]?[]> { new Command[]?[] { null, null }, new Command[]?[] { null, null } }));
        Assert.Throws<InvalidDataException>(() => NetCodec.Decode(history));
    }
}
