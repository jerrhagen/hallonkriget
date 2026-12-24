using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Map;

namespace Hallonkriget.Sim.Tests.Buildings;

/// <summary>
/// Ett hus kräver nästan jämn mark. Är den ojämn jämnar hantlangarna den först, och är den för brant går det inte
/// att bygga där. Gärdsgårdar och åkrar följer marken som den är.
/// </summary>
public class GroundWorkTests
{
    /// <summary>En gård där marken lutar åt öster, slope steg per ruta, från kolumnen from.</summary>
    private static Farm Sloping(int slope, int from = 14)
    {
        var farm = new Farm(start: new TilePoint(4, 12));
        var map = farm.State.Map;
        for (int y = 0; y <= map.Height; y++)
        for (int x = 0; x <= map.Width; x++)
            map.SetHeight(x, y, 20 + Math.Max(0, x - from) * slope);
        return farm;
    }

    private static IEnumerable<(int X, int Y)> Corners(Building b)
    {
        for (int y = b.Origin.Y; y <= b.Origin.Y + b.Def.Height; y++)
        for (int x = b.Origin.X; x <= b.Origin.X + b.Def.Width; x++)
            yield return (x, y);
    }

    [Fact]
    public void OnFlatGroundThereIsNothingToLevel()
    {
        var farm = new Farm(start: new TilePoint(4, 12));
        var site = farm.Place("sagboden", 16, 12);
        Assert.Equal(0, site.GroundWork);
        // Ett par steg hit eller dit är jämnt nog.
        farm.State.Map.SetHeight(21, 21, TerrainRules.EvenEnough);
        Assert.Equal(0, farm.Place("sagboden", 20, 20).GroundWork);
    }

    [Fact]
    public void UnevenGroundIsLevelledBeforeTheHouseIsBuilt()
    {
        var farm = Sloping(3);
        var map = farm.State.Map;
        var site = farm.Place("sagboden", 16, 12);
        Assert.True(site.GroundWork > 0);
        Assert.InRange(site.GroundLevel, map.HeightAt(16, 12), map.HeightAt(16 + site.Def.Width, 12));
        int before = map.HeightAt(16, 12), work = site.GroundWork, version = map.HeightVersion;

        // Hantlangarna går dit och gräver, fast inget material har kommit än.
        farm.RunUntil(() => site.GroundWork < work, 600, "marken");
        Assert.Equal(0, site.WorkDone);
        // Marken flyttar sig i omgångar, och varje omgång syns.
        farm.RunUntil(() => map.HeightVersion != version, 600, "marken");
        Assert.NotEqual(before, map.HeightAt(16, 12));
        Assert.True(site.GroundWork > 0);

        farm.RunUntil(() => site.GroundWork == 0, 3000, "marken");
        Assert.All(Corners(site), c => Assert.Equal(site.GroundLevel, map.HeightAt(c.X, c.Y)));
        Assert.Equal(0, farm.State.Unevenness(site.Def, site.Origin));
        // Kartan minns hur marken låg: vyn ritar stödmuren och slänten efter skillnaden.
        Assert.Equal(before, map.NaturalHeightAt(16, 12));
        Assert.Equal(20 + 3 * (16 + site.Def.Width - 14), map.NaturalHeightAt(16 + site.Def.Width, 12));
        // Sedan byggs huset som vanligt.
        farm.RunUntil(() => site.Stage == BuildingStage.Done, 6000, "marken");
    }

    /// <summary>
    /// Jämningen är byggets första del och inget tillägg: arbetet med spaden räknas av från husets, så ett hus i en
    /// backe står färdigt ungefär lika fort som samma hus på plan mark.
    /// </summary>
    [Fact]
    public void LevellingIsTheFirstPartOfTheBuildingAndNotExtraWork()
    {
        static (int Ticks, Building Site) Build(Farm farm)
        {
            var site = farm.Place("ladugarden", 16, 12);
            int from = farm.State.TickCount;
            farm.RunUntil(() => site.Stage == BuildingStage.Done, 9000, "bygget");
            return (farm.State.TickCount - from, site);
        }
        var (flat, _) = Build(new Farm(start: new TilePoint(4, 12)));
        var (sloping, site) = Build(Sloping(6));
        Assert.True(site.GroundWorkTotal > 100, $"bara {site.GroundWorkTotal} tick markarbete");
        Assert.InRange(sloping, flat * 85 / 100, flat * 110 / 100);
        Assert.Equal(0, site.GroundCredit);
    }

    [Fact]
    public void TheSteeperTheGroundTheLongerItTakes()
    {
        int gentle = Sloping(2).Place("sagboden", 16, 12).GroundWork;
        int steep = Sloping(4).Place("sagboden", 16, 12).GroundWork;
        Assert.True(steep > gentle, $"{steep} mot {gentle}");
        Assert.True(Sloping(8).Place("ladugarden", 16, 12).GroundWork <= GameState.MaxGroundTicks);
    }

    [Fact]
    public void TheSlopeAroundTheHouseIsSoftened()
    {
        var farm = Sloping(4);
        var map = farm.State.Map;
        var site = farm.Place("sagboden", 16, 12);
        farm.RunUntil(() => site.GroundWork == 0, 3000, "marken");
        // Ringen närmast huset har följt med, och längre ut ligger marken som förut.
        int x = site.Origin.X + site.Def.Width + 1, y = site.Origin.Y;
        Assert.InRange(map.HeightAt(x, y), site.GroundLevel + 1, 20 + (x - 14) * 4 - 1);
        Assert.Equal(20 + (x + 2 - 14) * 4, map.HeightAt(x + 2, y));
        // Ingen ruta runt huset har blivit brantare än det går att bygga på.
        for (int ty = site.Origin.Y - 3; ty <= site.Origin.Y + site.Def.Height + 2; ty++)
        for (int tx = site.Origin.X - 3; tx <= site.Origin.X + site.Def.Width + 2; tx++)
            Assert.True(map.SlopeAt(new TilePoint(tx, ty)) <= TerrainRules.MaxBuildSlope, $"{tx},{ty} lutar {map.SlopeAt(new TilePoint(tx, ty))}");
    }

    [Fact]
    public void TooSteepGroundCannotBeBuiltOn()
    {
        var farm = Sloping(TerrainRules.MaxBuildSlope + 1);
        var def = farm.Data.Building("sagboden");
        Assert.True(farm.State.IsTooSteep(def, new TilePoint(16, 12)));
        Assert.False(farm.State.CanPlace(0, def, new TilePoint(16, 12)));
        int count = farm.State.Buildings.Count;
        farm.Command(CommandType.PlaceBuilding, def.Index, 16, 12);
        Assert.Equal(count, farm.State.Buildings.Count);
        // På den flacka delen går det bra.
        Assert.False(farm.State.IsTooSteep(def, new TilePoint(9, 12)));
        Assert.True(farm.State.CanPlace(0, def, new TilePoint(9, 12)));
        Assert.True(Sloping(TerrainRules.MaxBuildSlope).State.CanPlace(0, def, new TilePoint(16, 12)));
    }

    [Fact]
    public void FencesAndFieldsFollowTheGroundAsItIs()
    {
        var farm = Sloping(TerrainRules.MaxBuildSlope + 4);
        var map = farm.State.Map;
        var wall = farm.Data.Buildings.First(b => b.IsWall && b.AllowedFor(Faction.Torpet));
        Assert.True(farm.State.CanPlace(0, wall, new TilePoint(18, 12)));
        Assert.Equal(0, farm.Place(wall.Id, 18, 12).GroundWork);
        Assert.Equal(20 + 4 * (TerrainRules.MaxBuildSlope + 4), map.HeightAt(18, 12));

        // Åkerns hus ska stå jämnt, men odlingsrutorna får ligga i backen.
        var gentle = Sloping(5, from: 16);
        var field = gentle.Place("akern", 12, 16);
        gentle.RunUntil(() => field.GroundWork == 0, 3000, "marken");
        var tiles = Building.FieldTiles(field.Def, field.Origin).ToList();
        Assert.Contains(tiles, t => gentle.State.Map.SlopeAt(t) >= 4);
    }

    [Fact]
    public void AHouseBesideAnotherTakesItsLevelAndLeavesItsGroundAlone()
    {
        var farm = Sloping(3);
        var map = farm.State.Map;
        var first = farm.Place("sagboden", 16, 12);
        farm.RunUntil(() => first.GroundWork == 0, 3000, "marken");
        var second = farm.Place("sagboden", 16 + first.Def.Width, 12);
        Assert.Equal(first.GroundLevel, second.GroundLevel);
        farm.RunUntil(() => second.GroundWork == 0, 3000, "marken");
        Assert.All(Corners(first), c => Assert.Equal(first.GroundLevel, map.HeightAt(c.X, c.Y)));
        Assert.All(Corners(second), c => Assert.Equal(first.GroundLevel, map.HeightAt(c.X, c.Y)));
    }

    /// <summary>
    /// Ett hus som jämnas in i en backe gör slänten intill brantare än backen var. Tomten bredvid går ändå att bygga
    /// på, som innan: det är marken som den låg från början som avgör vad som är för brant. Annars hade varje hus
    /// i en backe stängt platsen bredvid sig, för spelaren och för datorn.
    /// </summary>
    [Fact]
    public void LevellingAHouseDoesNotMakeThePlotBesideItTooSteep()
    {
        var farm = Sloping(TerrainRules.MaxBuildSlope - 2);
        var map = farm.State.Map;
        var def = farm.Data.Building("sagboden");
        var beside = new TilePoint(16 + def.Width, 12);
        Assert.True(farm.State.CanPlace(0, def, beside));

        var first = farm.Place("sagboden", 16, 12);
        farm.RunUntil(() => first.GroundWork == 0, 3000, "marken");
        // Slänten upp från avsatsen är nu brantare än ett hus tål, mätt som marken ligger.
        Assert.True(map.SlopeAt(beside) > TerrainRules.MaxBuildSlope, $"slänten lutar bara {map.SlopeAt(beside)}");
        Assert.Equal(TerrainRules.MaxBuildSlope - 2, map.NaturalSlopeAt(beside));
        Assert.False(farm.State.IsTooSteep(def, beside));
        Assert.True(farm.State.CanPlace(0, def, beside));

        // Huset bredvid ställer sig på samma avsats.
        var second = farm.Place("sagboden", beside.X, beside.Y);
        Assert.Equal(first.GroundLevel, second.GroundLevel);
        farm.RunUntil(() => second.GroundWork == 0, 3000, "marken");
        Assert.All(Corners(second), c => Assert.Equal(first.GroundLevel, map.HeightAt(c.X, c.Y)));
        // Det som var för brant från början är det fortfarande, hur det än grävs.
        var steep = Sloping(TerrainRules.MaxBuildSlope + 1);
        Assert.True(steep.State.IsTooSteep(def, beside));
    }

    [Fact]
    public void WaterAndCliffsStayWhereTheyAre()
    {
        var farm = Sloping(3);
        var map = farm.State.Map;
        map.SetTerrain(new TilePoint(18, 12), Terrain.Water);
        map.SetTerrain(new TilePoint(15, 13), Terrain.Cliff);
        int water = map.HeightAt(18, 12), shore = map.HeightAt(19, 13), cliff = map.HeightAt(16, 14);
        var site = farm.Place("sagboden", 16, 12);
        Assert.Equal(2, site.Def.Width);
        farm.RunUntil(() => site.GroundWork == 0, 3000, "marken");
        Assert.Equal(water, map.HeightAt(18, 12));
        Assert.Equal(shore, map.HeightAt(19, 13));
        Assert.Equal(cliff, map.HeightAt(16, 14));
        Assert.Equal(site.GroundLevel, map.HeightAt(17, 13));
        Assert.Equal(site.GroundLevel, map.HeightAt(17, 12));
    }

    [Fact]
    public void TheCottageStandsOnLevelGroundFromTheStart()
    {
        var def = MapDef.Parse("""
            { "id": "prov", "size": [40, 30], "starts": [[18, 12]],
              "heights": { "features": [ { "slope": [8, 14, 32, 14], "height": 60 } ] } }
            """);
        var state = GameState.NewMatch(MatchSetup.OnMap(1, def, TestData.Game, (Faction.Torpet, false)));
        var home = state.Buildings[0];
        Assert.Equal(0, home.GroundWork);
        Assert.True(state.Unevenness(home.Def, home.Origin) <= TerrainRules.EvenEnough);
    }

    [Fact]
    public void LevellingIsTheSameEveryTime()
    {
        ulong Play()
        {
            var farm = Sloping(4);
            farm.Place("sagboden", 16, 12);
            farm.Place("sagboden", 22, 18);
            farm.Run(1500);
            return farm.State.Hash();
        }
        Assert.Equal(Play(), Play());
    }

    /// <summary>
    /// Datorn, och byggordningarna som letar plats på samma sätt, bygger i backen som på plan mark: närmast är bäst, och
    /// marken jämnas först. Bara det som är för brant väljs bort.
    /// </summary>
    [Fact]
    public void TheOneWhoLooksForASpotBuildsOnASlopeAndLevelsIt()
    {
        var flat = new Farm(start: new TilePoint(4, 12));
        var def = flat.State.Data.Building("vedboden");
        var first = flat.State.FindSpot(0, def)!.Value;

        var sloping = Sloping(3, from: 0);
        var spot = sloping.State.FindSpot(0, def)!.Value;
        Assert.Equal(first, spot);
        Assert.True(sloping.Place("vedboden", spot.X, spot.Y).GroundWork > 0);

        // Där det är för brant letar den vidare, och hittar ingen plats om hela gården är veckad som ett tvättbräde.
        var steep = new Farm(start: new TilePoint(4, 12));
        for (int y = 0; y <= steep.State.Map.Height; y++)
        for (int x = 0; x <= steep.State.Map.Width; x++)
            steep.State.Map.SetHeight(x, y, 20 + x % 2 * (TerrainRules.MaxBuildSlope + 1));
        Assert.Null(steep.State.FindSpot(0, def));
    }
}
