using Hallonkriget.Sim;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Determinism;
using Hallonkriget.Sim.Map;

namespace Hallonkriget.Net;

/// <summary>
/// En spelare som klickar på måfå, för att pröva multiplayer: bygger hus där det går, planerar stigar,
/// utbildar folk, byter recept och flyttar grupper, och ger ibland order som inte går att utföra.
/// </summary>
public sealed class RandomPlayer(byte player, ulong seed)
{
    private readonly Rng _rng = new(seed);

    /// <summary>Hur ofta ett kommando ges, i procent av tickarna.</summary>
    public int Percent { get; init; } = 5;

    /// <summary>Anropas efter varje tick. Kommandot går till submit.</summary>
    public void Play(GameState state, Action<CommandType, int, int, int> submit)
    {
        if (!_rng.Chance(Percent)) return;
        var own = state.Buildings.Where(b => b.Owner == player).ToList();
        if (own.Count == 0) return;
        var home = own[0].Entrance;
        var near = new TilePoint(home.X + _rng.Range(-14, 14), home.Y + _rng.Range(-14, 14));
        var some = own[_rng.Next(own.Count)];
        var groups = state.Groups.Where(g => g.Owner == player && !g.IsEmpty).ToList();
        int kind = _rng.Next(100);

        if (kind < 30)
        {
            // Några försök, så att det blir en gård av det.
            for (int i = 0; i < 12; i++)
            {
                var def = state.Data.Buildings[_rng.Next(state.Data.Buildings.Count)];
                var at = new TilePoint(home.X + _rng.Range(-14, 14), home.Y + _rng.Range(-14, 14));
                if (!state.CanPlace(player, def, at)) continue;
                submit(CommandType.PlaceBuilding, def.Index, at.X, at.Y);
                return;
            }
        }
        else if (kind < 45) submit(CommandType.PlanPath, near.X, near.Y, 0);
        else if (kind < 50) submit(CommandType.PlanGravel, near.X, near.Y, 0);
        else if (kind < 65)
        {
            var school = own.Find(b => b.Def.School is not null && b.Stage == BuildingStage.Done) ?? some;
            submit(CommandType.Train, school.Id, _rng.Next(state.Data.Professions.Count), 0);
        }
        else if (kind < 75) submit(CommandType.SelectRecipe, some.Id, _rng.Range(-1, 4), 0);
        else if (kind < 80) submit(CommandType.BlockGood, some.Id, _rng.Next(state.Data.Goods.Count), _rng.Range(0, 1));
        else if (kind < 83) submit(CommandType.Equip, some.Id, _rng.Next(state.Data.Units.Count), 1);
        else if (kind < 86) submit(CommandType.PlaceTrap, near.X, near.Y, 0);
        else if (kind < 90) submit(CommandType.PlaceBuilding, _rng.Range(-1, 50), _rng.Range(-4, 130), _rng.Range(-4, 130));
        else if (groups.Count > 0)
        {
            var group = groups[_rng.Next(groups.Count)];
            if (kind < 97) submit(CommandType.MoveGroup, group.Id, near.X, near.Y);
            else submit(CommandType.TurnGroup, group.Id, _rng.Range(0, 7), 0);
        }
    }
}
