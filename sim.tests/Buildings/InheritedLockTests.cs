using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Map;

namespace Hallonkriget.Sim.Tests.Buildings;

/// <summary>
/// Ett nytt hus ärver låset på en vara när alla andra hus som tar den har det (femte speltestet: ett nytt kafferep åt upp
/// tio spärrade burkar sylt).
/// </summary>
public class InheritedLockTests
{
    private readonly Farm _farm = new(start: new TilePoint(5, 5));

    private int G(string id) => _farm.G(id);

    /// <summary>Bygger huset med hantlangare, så att det blir färdigt på det vanliga sättet.</summary>
    private Building Build(string id, int x, int y)
    {
        var b = _farm.Place(id, x, y);
        foreach (var c in b.Def.Cost) for (int i = 0; i < c.Count; i++) b.DeliverMaterial(c.Good);
        _farm.RunUntil(() => b.Stage == BuildingStage.Done, 6000, $"{id} är färdig");
        return b;
    }

    private void Lock(Building b, string good, bool locked = true) => _farm.Command(CommandType.BlockGood, b.Id, G(good), locked ? 1 : 0);

    [Fact]
    public void ANewTableKeepsTheJamLocked()
    {
        var first = _farm.PlaceDone("kafferepet", 12, 5);
        foreach (var b in _farm.State.Buildings.Where(b => b.Def.Table > 0).ToList()) Lock(b, "sylt");
        var second = Build("kafferepet", 12, 12);
        Assert.True(first.IsBlocked(G("sylt")));
        Assert.True(second.IsBlocked(G("sylt")) && second.IsLockChosen(G("sylt")));
        Assert.False(second.IsBlocked(G("pannkakor")));
        // Den som vill öppnar det som vilket lås som helst.
        Lock(second, "sylt", false);
        Assert.False(second.IsBlocked(G("sylt")));
    }

    [Fact]
    public void OneOpenHouseIsEnoughToLeaveItOpen()
    {
        var first = _farm.PlaceDone("kafferepet", 12, 5);
        _farm.PlaceDone("kafferepet", 20, 5);
        Lock(first, "sylt");
        Assert.False(Build("kafferepet", 12, 12).IsBlocked(G("sylt")));
    }

    /// <summary>Veden spärrad bara i Lanthandeln är spärrad för kökets skull.</summary>
    [Fact]
    public void ALockInAnotherSortOfHouseIsNotInherited()
    {
        var smithy = _farm.PlaceDone("smedjan", 12, 5);
        Lock(smithy, "ved");
        Assert.False(Build("koket", 12, 12).IsBlocked(G("ved")));
    }
}
