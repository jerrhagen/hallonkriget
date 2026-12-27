using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Determinism;
using Hallonkriget.Sim.Map;

namespace Hallonkriget.Sim.Tests.Stability;

/// <summary>
/// En spelare som trycker på allt. Alla kommandon som finns kommer med, oftast på sådant som går att göra (de egna husen,
/// grupperna och marken runt gården), ibland på grannens saker och ibland med helt orimliga tal.
/// </summary>
public sealed class RandomCommands(ulong seed, int percent)
{
    private static readonly CommandType[] Types = Enum.GetValues<CommandType>();
    private static readonly int[] Absurd = { int.MinValue, int.MinValue + 1, -1, 0, 255, 256, 65536, int.MaxValue - 1, int.MaxValue };

    private readonly Rng _rng = new(seed);

    public HashSet<CommandType> Given { get; } = new();

    /// <summary>Fler hus än så ställer ingen gård ut: med tusentals prövar testet bara hur fort det går.</summary>
    private const int MostHouses = 70;

    /// <summary>Kommandon från spelarna som which säger ja till. De andra får sköta sig själva, så att det blir en match av det.</summary>
    public List<Command> Next(GameState s, Func<int, bool> which)
    {
        var list = new List<Command>();
        for (byte p = 0; p < s.Players.Count; p++)
            while (which(p) && _rng.Chance(percent)) list.Add(One(s, p));
        return list;
    }

    private Command One(GameState s, byte player)
    {
        var type = Types[_rng.Next(Types.Length)];
        // Annars står inget kvar, och alla gårdar spelas av datorn efter en minut.
        if (type is CommandType.Demolish or CommandType.ComputerTakeover && !_rng.Chance(8)) type = CommandType.PlaceBuilding;
        if (type == CommandType.PlaceBuilding && s.Buildings.Count(b => b.Owner == player && b.Stage != BuildingStage.Ruined) >= MostHouses) type = CommandType.SelectRecipe;
        Given.Add(type);
        int a, b, c;
        if (_rng.Chance(3)) (a, b, c) = (Absurd[_rng.Next(Absurd.Length)], Absurd[_rng.Next(Absurd.Length)], Absurd[_rng.Next(Absurd.Length)]);
        else (a, b, c) = Arguments(s, player, type);
        return new Command(s.TickCount, player, type, a, b, c);
    }

    private (int, int, int) Arguments(GameState s, byte player, CommandType type)
    {
        bool foreign = _rng.Chance(10);
        var houses = s.Buildings.Where(b => foreign || (b.Owner == player && b.Stage != BuildingStage.Ruined)).ToList();
        var groups = s.Groups.Where(g => foreign || (g.Owner == player && !g.IsEmpty)).ToList();
        var others = s.Groups.Where(g => g.Owner != player && !g.IsEmpty).ToList();
        int house = houses.Count == 0 ? 0 : houses[_rng.Next(houses.Count)].Id;
        int group = groups.Count == 0 ? 0 : groups[_rng.Next(groups.Count)].Id;
        int good = _rng.Range(-1, s.Data.Goods.Count);
        var (x, y) = Near(s, houses);

        int HouseWhere(Func<Building, bool> which) => houses.Find(b => which(b) && _rng.Chance(60))?.Id ?? house;
        switch (type)
        {
            case CommandType.PlaceBuilding:
                for (int i = 0; i < 20; i++)
                {
                    var def = s.Data.Buildings[_rng.Next(s.Data.Buildings.Count)];
                    var at = Near(s, houses);
                    if (s.CanPlace(player, def, new TilePoint(at.X, at.Y))) return (def.Index, at.X, at.Y);
                }
                return (_rng.Range(-1, s.Data.Buildings.Count), x, y);
            case CommandType.PlanPath or CommandType.RemovePath or CommandType.PlaceTrap:
                return (x, y, 0);
            case CommandType.PlanGravel:
                // Oftast en stig som finns.
                for (int i = 0; i < 30 && !s.CanPlanGravel(player, new TilePoint(x, y)); i++) (x, y) = Near(s, houses);
                return (x, y, 0);
            case CommandType.Train: return (HouseWhere(b => b.Def.School is not null), _rng.Range(-1, s.Data.Professions.Count), 0);
            case CommandType.CancelTraining: return (HouseWhere(b => b.Def.School is not null), _rng.Range(-1, 7), 0);
            case CommandType.SelectRecipe: return (HouseWhere(b => b.Def.Recipes.Length > 1), _rng.Range(-2, 6), 0);
            case CommandType.Equip: return (HouseWhere(b => b.Def.Barracks), _rng.Range(-1, s.Data.Units.Count), _rng.Range(-1, 5));
            case CommandType.OrderUnits: return (HouseWhere(b => b.Def.Barracks), _rng.Range(-1, s.Data.Units.Count), _rng.Range(-3, 8));
            case CommandType.BlockGood: return (house, good, _rng.Range(0, 1));
            case CommandType.HoldGood: return (HouseWhere(b => b.Def.IsStorage), good, _rng.Range(0, 1));
            case CommandType.SetPriority: return (house, _rng.Range(-1, 3), 0);
            case CommandType.Demolish: return (house, 0, 0);
            case CommandType.ComputerTakeover: return (_rng.Range(-1, 3), 0, 0);
            case CommandType.MoveGroup: return _rng.Chance(50) ? (group, x, y) : (group, _rng.Range(-2, s.MapWidth + 1), _rng.Range(-2, s.MapHeight + 1));
            case CommandType.AttackGroup: return (group, others.Count == 0 ? 0 : others[_rng.Next(others.Count)].Id, 0);
            case CommandType.AttackBuilding: return (group, _rng.Range(-1, s.Buildings.Count), 0);
            case CommandType.SetFormation: return (group, _rng.Range(-1, 25), 0);
            case CommandType.SendScout: return _rng.Chance(50) ? (x, y, -1) : (x, y, _rng.Range(-1, s.Buildings.Count));
            case CommandType.TurnGroup: return (group, _rng.Range(-1, 8), 0);
            case CommandType.MergeGroups: return (group, groups.Count == 0 ? 0 : groups[_rng.Next(groups.Count)].Id, 0);
            case CommandType.UseAbility: return (_rng.Range(-1, s.Data.Heroes.Abilities.Length + 1), 0, 0);
            case CommandType.UsePocket: return (0, 0, 0);
            case CommandType.SendGoods: return (_rng.Range(-1, s.Players.Count), good, _rng.Range(-3, 40));
            case CommandType.HumanReturns: return (_rng.Range(-1, s.Players.Count), 0, 0);
            default: return (group, 0, 0);
        }
    }

    /// <summary>En ruta i närheten av något av husen.</summary>
    private (int X, int Y) Near(GameState s, List<Building> houses)
    {
        var at = houses.Count == 0 ? new TilePoint(s.MapWidth / 2, s.MapHeight / 2) : houses[_rng.Next(houses.Count)].Entrance;
        return (at.X + _rng.Range(-9, 9), at.Y + _rng.Range(-9, 9));
    }
}
