using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Determinism;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.Tests.Stability;

namespace Hallonkriget.Sim.Tests.Commands;

/// <summary>
/// I ett nätspel kommer kommandon från andra datorer. Ett kommando som pekar på grannens hus, grupp eller mark ska inte göra
/// något alls: samma match spelas två gånger, och i den ena skickar en spelare hela tiden order om den andras saker.
/// Kontrollsummorna ska vara lika i varje tick. Att anfalla grannen och skicka katten dit är förstås tillåtet och är inte med.
/// </summary>
[Collection(HeavyTests.Name)]
public class ForeignCommandTests
{
    [Theory]
    [InlineData("grannarna", 1, 25)]
    [InlineData("hallonbacken", 2, 50)]
    public void OrdersAboutSomeoneElsesThingsDoNothing(string mapId, int index, int fromMinute)
    {
        var map = TestData.Map(mapId);
        var left = LongMatchTests.Match(map, index, Difficulty.Hard);
        var right = LongMatchTests.Match(map, index, Difficulty.Hard);
        var none = Array.Empty<Command>();
        for (int t = 0; t < fromMinute * 600; t++)
        {
            left.Tick(none);
            right.Tick(none);
        }
        Assert.Contains(left.Groups, g => !g.IsEmpty);

        var rng = new Rng((ulong)(5 + index));
        var sent = new HashSet<CommandType>();
        for (int t = 0; t < 3000 && left.Winner < 0; t++)
        {
            var commands = new List<Command>();
            for (int k = 0; k < 6; k++)
                if (Meddle(right, rng) is { } c) commands.Add(c);
            foreach (var c in commands) sent.Add(c.Type);
            left.Tick(none);
            right.Tick(commands);
            Assert.True(left.Hash() == right.Hash(), $"Tick {left.TickCount}: ett av de här ändrade något hos grannen: {string.Join("; ", commands)}");
        }
        Assert.True(sent.Count >= 23, $"Bara {sent.Count} slags kommandon prövades");
    }

    /// <summary>Ett kommando från en spelare om något som tillhör en annan.</summary>
    private static Command? Meddle(GameState s, Rng rng)
    {
        byte me = (byte)rng.Next(s.Players.Count);
        var houses = s.Buildings.Where(b => b.Owner != me && b.Stage != BuildingStage.Ruined).ToList();
        var groups = s.Groups.Where(g => g.Owner != me && !g.IsEmpty).ToList();
        var land = Enumerable.Range(0, 40).Select(_ => new TilePoint(rng.Next(s.MapWidth), rng.Next(s.MapHeight))).Where(t => s.Map.OwnerAt(t) != GameMap.NoOwner && s.Map.OwnerAt(t) != me).ToList();
        if (houses.Count == 0) return null;
        var house = houses[rng.Next(houses.Count)];
        int House(Func<Building, bool> which) => houses.Where(which).ToList() is { Count: > 0 } some ? some[rng.Next(some.Count)].Id : house.Id;
        int group = groups.Count == 0 ? -1 : groups[rng.Next(groups.Count)].Id, other = groups.Count == 0 ? -1 : groups[rng.Next(groups.Count)].Id;
        var tile = land.Count == 0 ? house.Entrance : land[rng.Next(land.Count)];
        int good = rng.Next(s.Data.Goods.Count), unit = rng.Next(s.Data.Units.Count);
        Command C(CommandType type, int a = 0, int b = 0, int c = 0) => new(s.TickCount, me, type, a, b, c);

        return rng.Next(27) switch
        {
            0 => C(CommandType.SelectRecipe, House(b => b.Def.Recipes.Length > 1), rng.Range(-1, 2)),
            1 => C(CommandType.Train, House(b => b.Def.School is not null), rng.Next(s.Data.Professions.Count)),
            2 => C(CommandType.CancelTraining, House(b => b.TrainingQueue.Count > 0), rng.Range(0, 2)),
            3 => C(CommandType.BlockGood, house.Id, good, rng.Next(2)),
            4 => C(CommandType.Equip, House(b => b.Def.Barracks), unit, 3),
            5 => C(CommandType.OrderUnits, House(b => b.Def.Barracks), unit, rng.Range(-3, 5)),
            6 => C(CommandType.SetPriority, house.Id, rng.Next(3)),
            7 => C(CommandType.HoldGood, House(b => b.Def.IsStorage), good, rng.Next(2)),
            8 => C(CommandType.Demolish, house.Id),
            9 => C(CommandType.PlaceBuilding, s.Data.Buildings[rng.Next(s.Data.Buildings.Count)].Index, tile.X, tile.Y),
            10 => C(CommandType.PlanPath, tile.X, tile.Y),
            11 => C(CommandType.RemovePath, tile.X, tile.Y),
            12 => C(CommandType.PlanGravel, tile.X, tile.Y),
            13 => C(CommandType.PlaceTrap, tile.X, tile.Y),
            // Ingen här är i lag med någon, och ingen gård har varit en människas: lasset skickas inte, och datorn sitter kvar.
            24 => C(CommandType.SendGoods, rng.Range(-1, s.Players.Count), good, rng.Range(1, 30)),
            25 => C(CommandType.HumanReturns, rng.Range(-1, s.Players.Count)),
            _ when group < 0 => null,
            14 => C(CommandType.MoveGroup, group, tile.X, tile.Y),
            15 => C(CommandType.AttackGroup, group, s.Groups.FirstOrDefault(g => g.Owner == me && !g.IsEmpty)?.Id ?? 0),
            16 => C(CommandType.AttackBuilding, group, s.Buildings.First(b => b.Owner == me).Id),
            17 => C(CommandType.SetFormation, group, rng.Range(1, 8)),
            18 => C(CommandType.TurnGroup, group, rng.Next(8)),
            19 => C(CommandType.SplitGroup, group),
            20 => C(CommandType.MergeGroups, group, other),
            21 => C(CommandType.HaltGroup, group),
            22 => C(rng.Chance(50) ? CommandType.FeedGroup : CommandType.CancelFeeding, group),
            23 => C(rng.Chance(50) ? CommandType.StormGroup : CommandType.RetreatGroup, group),
            // Den egna gruppen går inte in i grannens.
            _ => s.Groups.FirstOrDefault(g => g.Owner == me && !g.IsEmpty) is { } mine ? C(CommandType.MergeGroups, mine.Id, group) : null,
        };
    }
}
