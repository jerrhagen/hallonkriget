using System.Text.Json;
using System.Text.RegularExpressions;
using Hallonkriget.Sim.Data;

namespace Hallonkriget.Sim.Tests.Buildings;

/// <summary>
/// Varorna i husens bilder (Sheet.vara i art/kit/sheet.py). De syns bara när huset har dem, så var och en måste vara en vara som
/// huset verkligen gör eller tar emot: annars syns den aldrig, eller säger något som inte är sant.
/// </summary>
public class PaintedGoodsTests
{
    private sealed record Ware(string Good, string Side, int Count);

    /// <summary>Husets id och läger, och varorna i vart och ett av dess utseenden.</summary>
    private static IEnumerable<(string Name, BuildingDef House, Faction Faction, Ware[] Wares)> Pictures()
    {
        using var file = JsonDocument.Parse(File.ReadAllText(Path.Combine(ArchitectureTests.RepoRoot(), "game", "art", "buildings", "husmatt.json")));
        foreach (var picture in file.RootElement.EnumerateObject())
        {
            var name = Regex.Match(picture.Name, "^(.+)_(torpet|storgarden)(_[bc])?$");
            if (!name.Success) continue;
            var wares = new List<Ware>();
            foreach (string list in new[] { "bitar", "varor", "delar" })
                if (picture.Value.TryGetProperty(list, out var all))
                    foreach (var piece in all.EnumerateArray())
                        if (piece.TryGetProperty("vara", out var w)) wares.Add(new Ware(w[0].GetString()!, w[1].GetString()!, w[2].GetInt32()));
            yield return (picture.Name, TestData.Game.Building(name.Groups[1].Value), name.Groups[2].Value == "torpet" ? Faction.Torpet : Faction.Storgarden, wares.Distinct().ToArray());
        }
    }

    /// <summary>Allt som huset kan ha på den sidan.</summary>
    private static HashSet<int> Has(BuildingDef house, Faction faction, string side)
    {
        var data = TestData.Game;
        var recipes = house.Recipes.Where(r => r.AllowedFor(faction)).ToArray();
        if (side is "ut" or "arbete") return recipes.SelectMany(r => r.Out).Select(a => a.Good).ToHashSet();
        if (side == "forrad") return house.IsStorage ? Enumerable.Range(0, data.Goods.Count).ToHashSet() : new HashSet<int>();
        var has = recipes.SelectMany(r => r.In).Select(a => a.Good).ToHashSet();
        if (house.Table > 0) has.UnionWith(data.Foods.Select(f => f.Good));
        if (house.School is { } school) has.UnionWith(school.Pay.SelectMany(p => p).Select(a => a.Good));
        if (house.Barracks) has.UnionWith(data.Units.Where(u => u.AllowedFor(faction)).SelectMany(u => u.Gear).Select(a => a.Good));
        return has;
    }

    [Fact]
    public void EveryPaintedGoodIsSomethingTheHouseHas()
    {
        var wrong = new List<string>();
        int seen = 0;
        foreach (var (name, house, faction, wares) in Pictures())
            foreach (var w in wares)
            {
                seen++;
                if (!Has(house, faction, w.Side).Contains(TestData.Game.GoodIndex(w.Good))) wrong.Add($"{name}: {w.Good} {w.Side}");
            }
        Assert.Empty(wrong);
        Assert.True(seen > 200, $"bara {seen} varor i husens bilder");
    }

    /// <summary>
    /// Den första syns när det finns en och den femte när det finns fem: fattas ett tal i bilden lägger spelet en sak för lite i
    /// högen. Fler än fem får inte plats, för så många är ett fullt lager.
    /// </summary>
    [Fact]
    public void ThePaintedGoodsAreCountedFromOne()
    {
        var wrong = new List<string>();
        foreach (var (name, _, _, wares) in Pictures())
            foreach (var kind in wares.Where(w => w.Side != "forrad").GroupBy(w => (w.Good, w.Side)))
            {
                var counts = kind.Select(w => w.Count).OrderBy(n => n).ToArray();
                if (!counts.SequenceEqual(Enumerable.Range(1, counts.Length)) || counts.Length > Sim.Buildings.Building.StockLimit) wrong.Add($"{name}: {kind.Key} {string.Join(',', counts)}");
            }
        Assert.Empty(wrong);
    }

    /// <summary>BuildingView håller reda på vad som syns i ett heltal, en bit för var och en.</summary>
    [Fact]
    public void ThereIsRoomForEveryPaintedGood() => Assert.All(Pictures(), p => Assert.True(p.Wares.Length <= 64, $"{p.Name} har {p.Wares.Length} varor"));
}
