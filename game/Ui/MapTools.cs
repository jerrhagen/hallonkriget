using System;
using System.Linq;
using Godot;
using Hallonkriget.Game.View;
using Hallonkriget.Sim;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Commands;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Game.Ui;

/// <summary>
/// Det spelaren gör på kartan: placerar hus, drar stigar och murar, lägger råttfällor, väljer hus och
/// soldater och ger order. Varje klick blir ett kommando.
/// </summary>
public sealed class MapTools
{
    public enum Tool { None, Build, Path, Trap, March, Attack }

    private readonly Hud _hud;

    public MapTools(Hud hud) => _hud = hud;

    public Tool Current { get; private set; }

    /// <summary>Huset som ska placeras, när verktyget är Build.</summary>
    public BuildingDef? Placing { get; private set; }

    /// <summary>Rutan under muspekaren.</summary>
    public TilePoint Hover { get; private set; }

    public event Action? Changed;

    private GameState State => _hud.State;

    public void Use(Tool tool)
    {
        Current = tool;
        if (tool != Tool.Build) Placing = null;
        Changed?.Invoke();
    }

    /// <summary>Väljer verktyget, eller lägger undan det om det redan är valt.</summary>
    public void Toggle(Tool tool) => Use(Current == tool ? Tool.None : tool);

    public void Place(BuildingDef? def)
    {
        Placing = def;
        Use(def is null ? Tool.None : Tool.Build);
    }

    /// <summary>Övre vänstra rutan när musen pekar på en ruta: huset centreras på muspekaren.</summary>
    public static TilePoint OriginFor(BuildingDef def, TilePoint mouse) => new(mouse.X - (def.Width - 1) / 2, mouse.Y - (def.Height - 1) / 2);

    public bool CanPlace(BuildingDef def, TilePoint origin) => State.CanPlace(_hud.Me, def, origin);

    public bool CanLayPath(TilePoint p) =>
        State.Map.Inside(p) && State.Map.CanLayPath(p) && State.Map.PathAt(p) == PathState.None &&
        (State.Map.OwnerAt(p) == GameMap.NoOwner || State.Map.OwnerAt(p) == _hud.Me);

    public void MouseMoved(TilePoint tile, bool leftHeld)
    {
        if (tile == Hover) return;
        var from = Hover;
        Hover = tile;
        if (!leftHeld) return;
        // Musen kan hoppa över rutor. Stigen och muren ska ändå bli hela.
        while (from != tile)
        {
            int dx = tile.X - from.X, dy = tile.Y - from.Y;
            from = Math.Abs(dx) >= Math.Abs(dy) ? new TilePoint(from.X + Math.Sign(dx), from.Y) : new TilePoint(from.X, from.Y + Math.Sign(dy));
            Drag(from);
        }
    }

    private void Drag(TilePoint tile)
    {
        if (Current == Tool.Path && CanLayPath(tile)) _hud.Submit(CommandType.PlanPath, tile.X, tile.Y);
        if (Current == Tool.Build && Placing is { IsWall: true } wall && CanPlace(wall, tile))
            _hud.Submit(CommandType.PlaceBuilding, wall.Index, tile.X, tile.Y);
    }

    public void LeftClick(TilePoint tile, Vector2 world, bool shift)
    {
        Hover = tile;
        switch (Current)
        {
            case Tool.Path:
                Drag(tile);
                return;
            case Tool.Trap:
                _hud.Submit(CommandType.PlaceTrap, tile.X, tile.Y);
                if (!shift) Use(Tool.None);
                return;
            case Tool.Build when Placing is not null:
                var origin = OriginFor(Placing, tile);
                if (!CanPlace(Placing, origin)) return;
                _hud.Submit(CommandType.PlaceBuilding, Placing.Index, origin.X, origin.Y);
                if (!shift && !Placing.IsWall) Place(null);
                return;
            case Tool.March when _hud.SelectedGroup >= 0:
                _hud.Submit(CommandType.MoveGroup, _hud.SelectedGroup, tile.X, tile.Y);
                Use(Tool.None);
                return;
            case Tool.Attack when _hud.SelectedGroup >= 0:
                if (Attack(tile, _hud.World.PersonAt(world))) Use(Tool.None);
                return;
        }
        if (!State.Map.Inside(tile)) return;

        var person = _hud.World.PersonAt(world);
        if (person is { Role: PersonRole.Soldier } own && own.Owner == _hud.Me && own.Group >= 0 && own.Group != _hud.SelectedGroup)
        {
            _hud.SelectGroup(own.Group);
            return;
        }
        if (_hud.SelectedGroup >= 0)
        {
            // Utan verktyg avgör det man klickar på: en fiende anfalls, annars går gruppen dit.
            if (!Attack(tile, person)) _hud.Submit(CommandType.MoveGroup, _hud.SelectedGroup, tile.X, tile.Y);
            return;
        }
        if (BuildingAt(tile) is { } building) _hud.SelectBuilding(building.Id);
        else _hud.CloseBuilding();
    }

    /// <summary>Anfaller fienden eller fiendehuset på rutan. Svarar false om det inte står någon där.</summary>
    private bool Attack(TilePoint tile, Person? person)
    {
        if (person is { Role: PersonRole.Soldier } enemy && enemy.Owner != _hud.Me && enemy.Group >= 0)
        {
            _hud.Submit(CommandType.AttackGroup, _hud.SelectedGroup, enemy.Group);
            return true;
        }
        if (BuildingAt(tile) is not { } b || b.Owner == _hud.Me) return false;
        _hud.Submit(CommandType.AttackBuilding, _hud.SelectedGroup, b.Id);
        return true;
    }

    private Building? BuildingAt(TilePoint tile)
    {
        if (!State.Map.Inside(tile)) return null;
        if (State.Map.OccupantAt(tile) is > 0 and var occupant) return State.Buildings[occupant - 1];
        // Dörrutan och åkerns odlingsrutor hör också till huset.
        return State.Buildings.FirstOrDefault(b => b.Stage != BuildingStage.Ruined &&
            (b.Entrance == tile || (b.Def.FieldWidth > 0 && Building.FieldTiles(b.Def, b.Origin).Contains(tile))));
    }
}
