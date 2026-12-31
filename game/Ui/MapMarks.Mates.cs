using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Hallonkriget.Game.Net;
using Hallonkriget.Game.View;
using Hallonkriget.Net;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Map;

namespace Hallonkriget.Game.Ui;

/// <summary>
/// När flera delar en gård: vad var och en av de andra har valt, och var den senaste ordern gavs. Valet är en streckad kritring
/// med namnet på en lapp, så att två inte tar samma grupp utan att veta om det. En order får namnet där den hände i ett par
/// sekunder. Det som inte går att ta tillbaka, som ett hus som rivs, blir också en rad i pratet.
///
/// Valet är bara något man ser: det går bredvid matchen, och den som inte har hörts av på en stund har inte valt något.
/// </summary>
public sealed partial class MapMarks
{
    /// <summary>Så ofta sägs valet om, för den som har kommit tillbaka. Efter Forget sekunder utan besked gäller det inte.</summary>
    private const double Repeat = 2, Forget = 5;

    /// <summary>Den som drar en ruta byter val många gånger på en sekund. Ett besked så här ofta räcker.</summary>
    private const double Least = 0.15;

    private const double OrderSeconds = 2.5;

    private readonly Dictionary<int, (Picked What, double Age)> _picks = new();
    private readonly Dictionary<int, (TilePoint At, int Building, double Age)> _orders = new();
    private (PickKind Kind, int[] Ids) _told = (PickKind.Nothing, Array.Empty<int>());
    private double _sinceTold;

    private bool SharesFarm => _match is { Mates.Count: > 0 };

    private void ListenToMates(bool on)
    {
        if (_match is null || !SharesFarm) return;
        if (on)
        {
            _match.Picked += OnPicked;
            _match.MateOrdered += OnOrdered;
            return;
        }
        _match.Picked -= OnPicked;
        _match.MateOrdered -= OnOrdered;
        _hud.World.MatesPick = Array.Empty<int>();
    }

    // ---- Vad vi har valt ----

    private (PickKind Kind, int[] Ids) Ours =>
        _hud.SelectedBuilding >= 0 ? (PickKind.Building, new[] { _hud.SelectedBuilding })
        : _hud.SelectedGroups.Count > 0 ? (PickKind.Groups, _hud.SelectedGroups.Take(NetCodec.MaxPicked).ToArray())
        : _hud.ScoutSelected ? (PickKind.Scout, Array.Empty<int>())
        : _hud.SelectedPerson is { } person ? (PickKind.Person, new[] { person.Id })
        : (PickKind.Nothing, Array.Empty<int>());

    private void TellMates(double delta)
    {
        _sinceTold += delta;
        var now = Ours;
        bool changed = now.Kind != _told.Kind || !now.Ids.SequenceEqual(_told.Ids);
        if (changed ? _sinceTold < Least : now.Kind == PickKind.Nothing || _sinceTold < Repeat) return;
        (_told, _sinceTold) = (now, 0);
        _match!.Session.Pick(now.Kind, now.Ids);
    }

    // ---- Vad de andra har valt och gjort ----

    private void OnPicked(Picked picked)
    {
        if (picked.Kind == PickKind.Nothing) _picks.Remove(picked.Player);
        else _picks[picked.Player] = (picked, 0);
    }

    private void OnOrdered(int seat, Command order)
    {
        var s = _hud.State;
        string name = _match!.NameOf(seat);
        Building? house = order.Type switch
        {
            CommandType.SelectRecipe or CommandType.Train or CommandType.CancelTraining or CommandType.BlockGood or CommandType.Equip or CommandType.SetPriority
                or CommandType.HoldGood or CommandType.OrderUnits or CommandType.Demolish => HouseAt(order.A),
            CommandType.AttackBuilding => HouseAt(order.B),
            CommandType.SendScout => HouseAt(order.C),
            _ => null,
        };
        int group = order.Type switch
        {
            CommandType.AttackGroup => order.B,
            CommandType.SetFormation or CommandType.TurnGroup or CommandType.SplitGroup or CommandType.MergeGroups or CommandType.HaltGroup or CommandType.FeedGroup or CommandType.CancelFeeding or CommandType.StormGroup or CommandType.RetreatGroup => order.A,
            _ => -1,
        };
        TilePoint? at = house?.Entrance ?? order.Type switch
        {
            CommandType.PlanPath or CommandType.PlaceTrap or CommandType.RemovePath or CommandType.PlanGravel or CommandType.SendScout => new TilePoint(order.A, order.B),
            CommandType.PlaceBuilding or CommandType.MoveGroup => new TilePoint(order.B, order.C),
            CommandType.UseAbility or CommandType.UsePocket => s.HeroOf(_hud.Me)?.Tile,
            _ => group >= 0 && group < s.Groups.Count && s.Groups[group] is { IsEmpty: false } g && _hud.Eyes.Sees(g) ? s.GroupCenter(g) : null,
        };
        if (at is { } tile && s.Map.Inside(tile)) _orders[seat] = (tile, house?.Id ?? -1, 0);
        // Gärdsgårdar rivs i långa rader, och en rad om var bit skulle dränka det andra säger.
        if (order.Type == CommandType.Demolish && house is { Def.IsWall: false }) NetGame.Talk.Tell($"{name} river {NarratorLines.Small(house.Def.Name)}.");
        if (order.Type == CommandType.SendGoods && order.B >= 0 && order.B < _hud.Data.Goods.Count)
            NetGame.Talk.Tell($"{name} skickar {order.C} {NarratorLines.Small(_hud.Data.Goods[order.B].Name)} till {_hud.Called(order.A)}.");

        Building? HouseAt(int id) => id >= 0 && id < s.Buildings.Count && _hud.Eyes.Of(s.Buildings[id]).IsKnown ? s.Buildings[id] : null;
    }

    private void AgeMates(double delta)
    {
        foreach (int seat in _picks.Keys.ToList())
        {
            var (what, age) = _picks[seat];
            if (age + delta > Forget) _picks.Remove(seat);
            else _picks[seat] = (what, age + delta);
        }
        foreach (int seat in _orders.Keys.ToList())
        {
            var (at, building, age) = _orders[seat];
            if (age + delta > OrderSeconds) _orders.Remove(seat);
            else _orders[seat] = (at, building, age + delta);
        }
        // Ringarna under gubbarna ritas av vyn, tillsammans med våra egna.
        _hud.World.MatesPick = _picks.Values.Where(p => p.What.Kind == PickKind.Groups).SelectMany(p => p.What.Ids).ToArray();
    }

    // ---- Att rita det ----

    /// <summary>De som har valt samma sak delar lapp, så att två namn inte ligger på varandra.</summary>
    private void DrawMates()
    {
        var s = _hud.State;
        var labels = new List<(Vector2 At, List<string> Names, float Alpha)>();
        void Say(Vector2 at, int seat, float alpha = 1)
        {
            string name = _match!.NameOf(seat);
            int near = labels.FindIndex(l => l.At.DistanceTo(at) < Pen(24));
            if (near < 0) labels.Add((at, new List<string> { name }, alpha));
            else if (!labels[near].Names.Contains(name)) labels[near].Names.Add(name);
        }
        foreach (var (seat, (what, _)) in _picks.OrderBy(p => p.Key))
            switch (what.Kind)
            {
                case PickKind.Building when what.Ids.Count > 0 && what.Ids[0] >= 0 && what.Ids[0] < s.Buildings.Count && s.Buildings[what.Ids[0]] is var house && _hud.Eyes.Of(house).Stands:
                    if (house.Id != _hud.SelectedBuilding) Chalk.Around(this, Tiles(house), Chalk.White, 4, dashed: true);
                    Say(Below(house), seat);
                    break;
                case PickKind.Groups:
                    foreach (var at in ArmiesOf(what.Ids)) Say(at, seat);
                    break;
                case PickKind.Person when what.Ids.Count > 0 && _hud.World.PositionOf(what.Ids[0]) is { } feet:
                    Say(Lay.Point(feet) + new Vector2(0, Pen(34)), seat);
                    break;
                case PickKind.Scout when _hud.World.Mascots.All.FirstOrDefault(m => m.Player == _hud.Me) is { Visible: true } pet:
                    Say(Lay.Point(pet.Position) + new Vector2(0, Pen(34)), seat);
                    break;
            }
        foreach (var (seat, (tile, building, age)) in _orders.OrderBy(o => o.Key))
        {
            // Är huset öppet hos samma spelare står namnet redan där.
            if (_picks.TryGetValue(seat, out var pick) && pick.What.Kind == PickKind.Building && pick.What.Ids.Contains(building)) continue;
            Say(building >= 0 && building < s.Buildings.Count ? Below(s.Buildings[building]) : Lay.Point(WorldView.TileCenter(tile)) + new Vector2(0, Pen(40)), seat, (float)Math.Min(1, (OrderSeconds - age) * 2));
        }
        var color = ColorOf(_hud.Me);
        foreach (var (at, names, alpha) in labels) Label(at, Farms.Together(names), new Color(color, alpha), Style.SmallSize, alpha);
    }

    /// <summary>Under husets framsida, så att lappen inte skymmer det.</summary>
    private Vector2 Below(Building house) =>
        Lay.Point(new Vector2(house.Origin.X + house.Def.Width / 2f, house.Origin.Y + house.Def.Height) * WorldView.Tile) + new Vector2(0, Pen(30));

    private static HashSet<TilePoint> Tiles(Building house)
    {
        var tiles = new HashSet<TilePoint>();
        for (int y = 0; y < house.Def.Height; y++)
        for (int x = 0; x < house.Def.Width; x++) tiles.Add(new TilePoint(house.Origin.X + x, house.Origin.Y + y));
        return tiles;
    }

    /// <summary>Var namnet står vid grupperna: ovanför flaggan på den största, och en gång för dem som står tillsammans.</summary>
    private List<Vector2> ArmiesOf(IEnumerable<int> groups)
    {
        var places = new List<Vector2>();
        foreach (var g in groups.Where(id => id >= 0 && id < _hud.State.Groups.Count).Select(id => _hud.State.Groups[id]).Where(g => !g.IsEmpty && g.Owner == _hud.Me).OrderByDescending(g => g.Members.Count).ThenBy(g => g.Id))
            if (_hud.World.PositionOf(g.Members[0]) is { } feet && Lay.Point(feet) - new Vector2(0, 92 + Pen(12)) is var at && places.All(p => p.DistanceTo(at) >= Pen(Together))) places.Add(at);
        return places;
    }
}
