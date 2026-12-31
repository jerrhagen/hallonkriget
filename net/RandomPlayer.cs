using Hallonkriget.Sim;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Determinism;
using Hallonkriget.Sim.Map;

namespace Hallonkriget.Net;

/// <summary>
/// En spelare som klickar på måfå, för att pröva multiplayer: bygger hus där det går, planerar stigar,
/// utbildar folk, byter recept, river, spärrar och leder grupper, och ger ibland order som inte går att utföra.
/// På ett slagfält leder den bara sin armé.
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
        if (state.IsBattlefield) PlayBattle(state, submit);
        if (own.Count == 0) return;
        var home = own[0].Entrance;
        var near = new TilePoint(home.X + _rng.Range(-14, 14), home.Y + _rng.Range(-14, 14));
        var some = own[_rng.Next(own.Count)];
        var groups = state.Groups.Where(g => g.Owner == player && !g.IsEmpty).ToList();
        if (_rng.Chance(15))
        {
            PlayRarely(state, own, some, groups, near, submit);
            return;
        }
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
        else if (kind < 83) submit(_rng.Chance(50) ? CommandType.Equip : CommandType.OrderUnits, (own.Find(b => b.Def.Barracks) ?? some).Id, _rng.Next(state.Data.Units.Count), _rng.Range(1, 3));
        else if (kind < 86) submit(CommandType.PlaceTrap, near.X, near.Y, 0);
        else if (kind < 90) submit(CommandType.PlaceBuilding, _rng.Range(-1, 50), _rng.Range(-4, 130), _rng.Range(-4, 130));
        else if (groups.Count > 0)
        {
            var group = groups[_rng.Next(groups.Count)];
            if (kind < 97) submit(CommandType.MoveGroup, group.Id, near.X, near.Y);
            else submit(CommandType.TurnGroup, group.Id, _rng.Range(0, 7), 0);
        }
    }

    /// <summary>
    /// Armén på ett slagfält: flyttar, anfaller, ställer om och delar grupper, och gubben gör det han kan. En av tio är något som
    /// bara går på en gård, och då ska ingenting hända.
    /// </summary>
    private void PlayBattle(GameState state, Action<CommandType, int, int, int> submit)
    {
        var groups = state.Groups.Where(g => g.Owner == player && !g.IsEmpty).ToList();
        if (groups.Count == 0) return;
        int group = groups[_rng.Next(groups.Count)].Id, other = _rng.Next(state.Groups.Count);
        var near = new TilePoint(_rng.Range(-2, state.MapWidth + 1), _rng.Range(-2, state.MapHeight + 1));
        switch (_rng.Next(20))
        {
            case < 6: submit(CommandType.AttackGroup, group, other, 0); break;
            case < 10: submit(CommandType.MoveGroup, group, near.X, near.Y); break;
            case 10: submit(CommandType.TurnGroup, group, _rng.Range(0, 7), 0); break;
            case 11: submit(CommandType.SetFormation, group, _rng.Range(1, 12), 0); break;
            case 12: submit(CommandType.SplitGroup, group, 0, 0); break;
            case 13: submit(CommandType.MergeGroups, group, other, 0); break;
            case 14: submit(CommandType.HaltGroup, group, 0, 0); break;
            case 15: submit(state.CanRetreat(player, group) ? CommandType.RetreatGroup : CommandType.StormGroup, group, 0, 0); break;
            case 16: submit(CommandType.UseAbility, _rng.Next(state.Data.Heroes.Abilities.Length), 0, 0); break;
            case 17: submit(CommandType.UsePocket, 0, 0, 0); break;
            default:
                var (type, a, b, c) = _rng.Next(6) switch
                {
                    0 => (CommandType.PlaceBuilding, _rng.Next(state.Data.Buildings.Count), near.X, near.Y),
                    1 => (CommandType.PlanPath, near.X, near.Y, 0),
                    2 => (CommandType.PlaceTrap, near.X, near.Y, 0),
                    3 => (CommandType.AttackBuilding, group, 0, 0),
                    4 => (CommandType.FeedGroup, group, 0, 0),
                    _ => (CommandType.SendScout, near.X, near.Y, -1),
                };
                submit(type, a, b, c);
                break;
        }
    }

    /// <summary>Allt annat som går att klicka på. Rivningen är sällsynt, annars står inget kvar.</summary>
    private void PlayRarely(GameState state, List<Building> own, Building some, List<Sim.Military.Group> groups, TilePoint near, Action<CommandType, int, int, int> submit)
    {
        switch (_rng.Next(15))
        {
            case 0 when _rng.Chance(30): submit(CommandType.Demolish, some.Id, 0, 0); return;
            case 0: submit(CommandType.SendScout, near.X, near.Y, _rng.Range(-1, state.Buildings.Count - 1)); return;
            case 1: submit(CommandType.RemovePath, near.X, near.Y, 0); return;
            case 2: submit(CommandType.SetPriority, some.Id, _rng.Range(0, 2), 0); return;
            case 3: submit(CommandType.HoldGood, own[0].Id, _rng.Next(state.Data.Goods.Count), _rng.Range(0, 1)); return;
            case 4: submit(CommandType.CancelTraining, (own.Find(b => b.Def.School is not null) ?? some).Id, _rng.Range(0, 3), 0); return;
            // Också grannens egenskaper och en ficka som är tom: det ska inte hända något då.
            case 5: submit(CommandType.UseAbility, _rng.Next(state.Data.Heroes.Abilities.Length), 0, 0); return;
            case 6: submit(CommandType.UsePocket, 0, 0, 0); return;
        }
        if (groups.Count == 0) return;
        int group = groups[_rng.Next(groups.Count)].Id, other = _rng.Next(state.Groups.Count);
        switch (_rng.Next(9))
        {
            case 0: submit(CommandType.AttackGroup, group, other, 0); break;
            case 1: submit(CommandType.AttackBuilding, group, _rng.Next(state.Buildings.Count), 0); break;
            case 2: submit(CommandType.SetFormation, group, _rng.Range(1, 12), 0); break;
            case 3: submit(CommandType.SplitGroup, group, 0, 0); break;
            case 4: submit(CommandType.MergeGroups, group, other, 0); break;
            case 5: submit(CommandType.HaltGroup, group, 0, 0); break;
            case 6: submit(state.IsBeingFed(own[0].Owner, group) ? CommandType.CancelFeeding : CommandType.FeedGroup, group, 0, 0); break;
            case 7: submit(state.CanRetreat(own[0].Owner, group) ? CommandType.RetreatGroup : CommandType.StormGroup, group, 0, 0); break;
            default: submit(CommandType.MoveGroup, group, _rng.Next(state.MapWidth), _rng.Next(state.MapHeight)); break;
        }
    }
}
