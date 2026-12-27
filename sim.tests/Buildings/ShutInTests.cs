using Hallonkriget.Sim.Advice;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Sim.Tests.Buildings;

/// <summary>Den som bygger in sitt eget folk, en dörr eller hela gården får veta det, före och efter.</summary>
public class ShutInTests
{
    private static Data.BuildingDef Wall => TestData.Game.Building("gardsgard");

    /// <summary>Murar runt rutan, utom den rutan som lämnas.</summary>
    private static TilePoint Ring(Farm farm, TilePoint around, int leave)
    {
        var gap = around;
        int i = 0;
        for (int dy = -1; dy <= 1; dy++)
        for (int dx = -1; dx <= 1; dx++)
        {
            if (dx == 0 && dy == 0) continue;
            var t = new TilePoint(around.X + dx, around.Y + dy);
            if (!farm.State.Map.IsWalkable(t, MoveClass.Foot)) continue;
            if (i++ == leave) gap = t;
            else farm.State.PlaceForTest(0, Wall, t);
        }
        return gap;
    }

    [Fact]
    public void TheHouseThatClosesADoorIsPointedOut()
    {
        var farm = new Farm(start: new TilePoint(5, 5));
        var mill = farm.PlaceDone("kvarnen", 20, 14);
        var gap = Ring(farm, mill.Entrance, leave: 1);
        Assert.Equal(EnclosureKind.None, farm.State.ShutIn(0).Kind);
        Assert.Equal(new Enclosure(EnclosureKind.House, mill.Id), farm.State.WouldShutIn(0, Wall, gap));
        Assert.Equal(EnclosureKind.None, farm.State.WouldShutIn(0, Wall, new TilePoint(30, 20)).Kind);
        farm.State.PlaceForTest(0, Wall, gap);
        Assert.Equal(new Enclosure(EnclosureKind.House, mill.Id), farm.State.ShutIn(0));

        var advisor = new Advisor(AdvisorLines.Parse(TestData.Read("radgivare.json"), Faction.Torpet), 0);
        var said = new List<Remark>();
        for (int i = 0; i < 9000; i++)
        {
            foreach (var p in farm.State.People) p.Mood = 100;
            farm.Run(1);
            if (advisor.Update(farm.State) is { } r) said.Add(r);
        }
        // Två gånger, och sedan vet man det.
        Assert.Equal(2, said.Count(r => r.Warning == WarningKind.ShutInHouse));
        Assert.Contains("Kvarnen", said.First(r => r.Warning == WarningKind.ShutInHouse).Text);
    }

    [Fact]
    public void PeopleBehindTheLastHouseAreCounted()
    {
        var farm = new Farm(start: new TilePoint(5, 5));
        var at = new TilePoint(25, 20);
        farm.State.SpawnPerson(0, PersonRole.Carrier, at);
        var gap = Ring(farm, at, leave: 3);
        Assert.Equal(new Enclosure(EnclosureKind.People, People: 1), farm.State.WouldShutIn(0, Wall, gap));
    }

    /// <summary>
    /// Datorn lägger sin gärdsgård ruta för ruta. En traktor som stod i gluggen mellan ladugården och logen fick en mur mitt på, som aldrig
    /// blev byggd, och en på var sida, och kom aldrig därifrån (grannarna, svår, frö 9005: en kvart med order om anfall). Datorn hoppar över
    /// var fjärde rad, så vilken ruta den börjar på beror på var gården ligger.
    /// </summary>
    [Theory]
    [InlineData(5)]
    [InlineData(6)]
    [InlineData(7)]
    [InlineData(8)]
    public void TheComputerDoesNotWallInItsOwnTractor(int row)
    {
        var farm = new Farm(start: new TilePoint(5, row));
        var s = farm.State;
        var home = s.Buildings[0];
        int x = home.Entrance.X + 10, y = home.Entrance.Y;
        farm.PlaceDone("logen", x - 3, y - 1);
        farm.PlaceDone("logen", x + 1, y - 1);
        var tractor = s.SpawnPerson(0, PersonRole.Soldier, new TilePoint(x, y));

        s.PlaceWall(0, Wall, 6, home);
        Assert.Equal(6, s.Buildings.Count(b => b.Def == Wall));
        Assert.True(new Pathfinder(s.Map).CanReach(tractor.Tile, home.Entrance, MoveClass.Foot));
    }

    /// <summary>Hantlangaren som står på muren hen bygger är inte instängd.</summary>
    [Fact]
    public void TheOneWhoBuildsTheWallIsNotShutIn()
    {
        var farm = new Farm(start: new TilePoint(5, 5));
        farm.State.PlaceForTest(0, Wall, new TilePoint(20, 14));
        farm.State.SpawnPerson(0, PersonRole.Laborer, new TilePoint(20, 14));
        Assert.Equal(EnclosureKind.None, farm.State.WouldShutIn(0, Wall, new TilePoint(21, 14)).Kind);
        Assert.Equal(EnclosureKind.None, farm.State.ShutIn(0).Kind);
    }

    [Fact]
    public void ARowOfHousesThatClosesTheFarmIsPointedOut()
    {
        var s = GameState.NewMatch(MatchSetup.OnMap(7, TestData.Map("grannarna"), TestData.Game, (Faction.Torpet, false), (Faction.Storgarden, false)));
        var home = s.Buildings[0].Entrance;
        // En ring av murar runt stugan, med en lucka där en bod får plats.
        var def = TestData.Game.Building("boden");
        var ring = new List<TilePoint>();
        for (int d = -8; d <= 8; d++) ring.AddRange(new[] { new TilePoint(home.X + d, home.Y - 8), new TilePoint(home.X + d, home.Y + 8), new TilePoint(home.X - 8, home.Y + d), new TilePoint(home.X + 8, home.Y + d) });
        var origin = new TilePoint(home.X, home.Y + 8 - def.Height + 1);
        foreach (var t in ring.Distinct())
            if (s.Map.Inside(t) && s.Map.IsWalkable(t, MoveClass.Foot) && !(t.Y == home.Y + 8 && t.X >= origin.X && t.X < origin.X + def.Width)) s.PlaceForTest(0, Wall, t);
        Assert.Equal(EnclosureKind.None, s.ShutIn(0).Kind);
        // Dörren vetter ut, så den nya boden själv hamnar på fel sida.
        Assert.Equal(EnclosureKind.NewDoor, s.WouldShutIn(0, def, origin).Kind);
        s.PlaceForTest(0, def, origin);
        Assert.Equal(EnclosureKind.House, s.ShutIn(0).Kind);
        // Med huset åt andra hållet är det hela gården som är stängd.
        var closed = GameState.NewMatch(MatchSetup.OnMap(7, TestData.Map("grannarna"), TestData.Game, (Faction.Torpet, false), (Faction.Storgarden, false)));
        foreach (var t in ring.Distinct())
            if (closed.Map.Inside(t) && closed.Map.IsWalkable(t, MoveClass.Foot)) closed.PlaceForTest(0, Wall, t);
        Assert.Equal(EnclosureKind.Farm, closed.ShutIn(0).Kind);
    }
}
