using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Map;

namespace Hallonkriget.Sim.Tests.Commands;

public class HaltTests
{
    [Fact]
    public void AGroupThatHaltsStaysWhereItStands()
    {
        var farm = new Farm(width: 60, height: 40);
        var men = Enumerable.Range(0, 5).Select(i => farm.State.SpawnSoldier(0, farm.Data.Unit("rafsbrigaden"), new TilePoint(20 + i, 20))).ToList();
        farm.Run(300);
        var before = men.Select(m => m.Tile).ToList();
        farm.Command(CommandType.HaltGroup, men[0].Group);
        farm.Run(100);
        Assert.Equal(before, men.Select(m => m.Tile).ToList());
    }
}
