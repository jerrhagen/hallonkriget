using System;
using System.Collections.Generic;
using System.Text.Json;
using Hallonkriget.Sim.Ai;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Determinism;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.Military;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Sim.Campaign;

/// <summary>
/// En nedskriven spelplan för ett uppdrag, från data/ai/uppdrag: en byggordning och, för uppdragen med strid,
/// vad armén gör. Den ger bara kommandon som en spelare kan ge. Testerna visar med den att uppdraget går att
/// vinna, och spelet kan spela upp den (--uppdrag=... --byggordning).
///
/// Utöver byggordningens fält: "army", enheterna logen ska göra och hur många, i den ordningen; "stand", rutan
/// där armén väntar; "guard", hur nära ett eget hus eller stand en fiende får komma innan armén går emot;
/// "attack", huset som ska tas och hur många soldater som behövs först; "traps", råttfällor; "look_seconds", hur ofta
/// spelaren tittar till logen och armén. En van spelare gör det hela tiden (1), en ny har annat att titta på.
/// </summary>
public sealed class MissionPlan
{
    public BuildOrder Order { get; }
    public (int Unit, int Count)[] Army { get; }
    public TilePoint? Stand { get; }
    public int Guard { get; }
    public int Attack { get; }
    public int AttackWith { get; }
    public TilePoint[] Traps { get; }
    public int LookSeconds { get; private init; } = 1;

    private MissionPlan(BuildOrder order, (int, int)[] army, TilePoint? stand, int guard, int attack, int attackWith, TilePoint[] traps) =>
        (Order, Army, Stand, Guard, Attack, AttackWith, Traps) = (order, army, stand, guard, attack, attackWith, traps);

    public static MissionPlan Parse(string json, GameData data)
    {
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        TilePoint At(JsonElement e) => new(e[0].GetInt32(), e[1].GetInt32());
        var army = new List<(int, int)>();
        if (root.TryGetProperty("army", out var units))
            foreach (var u in units.EnumerateArray())
                foreach (var p in u.EnumerateObject()) army.Add((data.Unit(p.Name).Index, p.Value.GetInt32()));
        var traps = new List<TilePoint>();
        if (root.TryGetProperty("traps", out var ts)) foreach (var t in ts.EnumerateArray()) traps.Add(At(t));
        bool attacks = root.TryGetProperty("attack", out var attack);
        return new MissionPlan(BuildOrder.Parse(json, data), army.ToArray(),
            root.TryGetProperty("stand", out var stand) ? At(stand) : null,
            root.TryGetProperty("guard", out var guard) ? guard.GetInt32() : 10,
            attacks ? data.Building(attack.GetProperty("building").GetString()!).Index : -1,
            attacks ? attack.GetProperty("with").GetInt32() : 0, traps.ToArray())
        {
            LookSeconds = root.TryGetProperty("look_seconds", out var look) ? IntMath.Max(1, look.GetInt32()) : 1,
        };
    }
}

/// <summary>Spelar en spelplan som spelare 0.</summary>
public sealed class MissionPlanPlayer
{
    private const byte Me = 0;

    private readonly MissionPlan _plan;
    private readonly BuildOrderPlayer _builder;
    private bool _attacking, _trapped;

    public MissionPlanPlayer(MissionPlan plan)
    {
        _plan = plan;
        _builder = new BuildOrderPlayer(plan.Order, Me);
    }

    public bool Finished => _builder.Finished;
    public List<string> Problems => _builder.Problems;

    public List<Command> Next(GameState state)
    {
        var commands = _builder.Next(state);
        if (state.TickCount % (_plan.LookSeconds * GameState.TicksPerSecond) != 0) return commands;
        Arm(state, commands);
        Lead(state, commands);
        if (!_trapped && _plan.Traps.Length > 0)
        {
            _trapped = true;
            foreach (var t in _plan.Traps) commands.Add(new Command(state.TickCount, Me, CommandType.PlaceTrap, t.X, t.Y));
        }
        return commands;
    }

    private void Arm(GameState state, List<Command> commands)
    {
        foreach (var b in state.Buildings)
        {
            if (b.Owner != Me || !b.Def.Barracks || b.Stage != BuildingStage.Done || b.IsTaken) continue;
            foreach (var (unit, count) in _plan.Army)
            {
                var u = state.Data.Units[unit];
                int missing = count - Alive(state, unit);
                if (missing < u.Squad) continue;
                if (state.CanEquip(b, u))
                {
                    commands.Add(new Command(state.TickCount, Me, CommandType.Equip, b.Id, unit, _plan.LookSeconds == 1 ? 1 : missing / u.Squad));
                    return;
                }
            }
        }
    }

    private static int Alive(GameState state, int unit)
    {
        int n = 0;
        foreach (var p in state.People) if (p.Owner == Me && p.Role == PersonRole.Soldier && p.Unit == unit) n++;
        return n;
    }

    /// <summary>Går emot den som kommer nära, anfaller när armén är stor nog, och väntar annars vid stand.</summary>
    private void Lead(GameState state, List<Command> commands)
    {
        int soldiers = 0;
        foreach (var g in state.Groups)
            if (g.Owner == Me && !state.Data.Units[g.Unit].Server && !state.Data.Units[g.Unit].Hero) soldiers += g.Members.Count;
        if (_plan.Attack >= 0 && soldiers >= _plan.AttackWith) _attacking = true;
        var target = _attacking ? Target(state) : null;
        var threat = target is null ? Threat(state) : null;
        int place = 0;
        foreach (var g in state.Groups)
        {
            if (g.Owner != Me || g.IsEmpty) continue;
            place++;
            if (g.Order != GroupOrder.Idle) continue;
            if (state.Data.Units[g.Unit].Attack > 0 && target is not null)
                commands.Add(new Command(state.TickCount, Me, CommandType.AttackBuilding, g.Id, target.Id));
            else if (state.Data.Units[g.Unit].Attack > 0 && threat is not null)
                commands.Add(new Command(state.TickCount, Me, CommandType.AttackGroup, g.Id, threat.Id));
            else if (_plan.Stand is { } stand && threat is null && GameState.Chebyshev(g.Anchor, stand) > 6)
                commands.Add(new Command(state.TickCount, Me, CommandType.MoveGroup, g.Id, stand.X + place % 3 * 2 - 2, stand.Y + place / 3 % 3));
        }
    }

    private Building? Target(GameState state)
    {
        foreach (var b in state.Buildings)
            if (b.Owner != Me && b.Def.Index == _plan.Attack && b.Stage == BuildingStage.Done && !b.IsTaken) return b;
        return null;
    }

    private Group? Threat(GameState state)
    {
        Group? best = null;
        int bestDistance = int.MaxValue;
        foreach (var g in state.Groups)
        {
            if (g.Owner == Me || g.IsEmpty) continue;
            var at = state.GroupCenter(g);
            int d = _plan.Stand is { } stand ? GameState.Chebyshev(at, stand) : int.MaxValue;
            foreach (var b in state.Buildings)
                if (b.Owner == Me && !b.Def.IsWall) d = IntMath.Min(d, GameState.Chebyshev(at, b.Entrance));
            if (d <= _plan.Guard && d < bestDistance) (bestDistance, best) = (d, g);
        }
        return best;
    }
}
