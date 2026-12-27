using System.Collections.Generic;
using Hallonkriget.Sim.Buildings;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Map;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Sim;

public enum EnclosureKind : byte
{
    None,

    /// <summary>Dörren till det nya huset går inte att nå.</summary>
    NewDoor,

    /// <summary>Dörren till ett av de egna husen går inte att nå. Building är huset.</summary>
    House,

    /// <summary>Eget folk kommer inte hem. People är hur många.</summary>
    People,

    /// <summary>Gården är stängd runt om: ingen kommer ut, och ingen in.</summary>
    Farm,
}

public readonly record struct Enclosure(EnclosureKind Kind, int Building = -1, int People = 0);

/// <summary>
/// Vad som blir instängt. Det går att bygga så att en dörr, det egna folket eller hela gården stängs in, och det kan vara
/// meningen, så det är inte förbjudet. Men den som gör det ska få veta det: vid musen innan huset ställs ut, och av
/// rådgivaren efteråt. Ändrar ingenting i tillståndet.
/// </summary>
public sealed partial class GameState
{
    /// <summary>
    /// Det som skulle bli instängt om spelaren ställde huset där. Det som redan är instängt räknas inte. Soldater räknas bara med
    /// soldiers: en människa får lämna sina utanför muren, men datorn river aldrig en mur och får inte bygga in dem.
    /// </summary>
    public Enclosure WouldShutIn(byte player, BuildingDef def, TilePoint origin, bool soldiers = false)
    {
        if (HomeOf(player) is not { } home) return default;
        // Musen kan stå vid kartans kant, där dörren hamnar utanför. Dit kommer ingen.
        if (!def.IsWall && !Map.Inside(Building.EntranceFor(def, origin))) return new Enclosure(EnclosureKind.NewDoor);
        bool InHouse(TilePoint t) => t.X >= origin.X && t.Y >= origin.Y && t.X < origin.X + def.Width && t.Y < origin.Y + def.Height;
        var reached = Reached(home.Entrance, i => Map.IsWalkable(i, MoveClass.Foot) && !InHouse(Map.PointOf(i)));
        bool Lost(TilePoint t) => !InHouse(t) && !reached[Map.Index(t)] && Connected(home.Entrance, t);

        if (!def.IsWall && !reached[Map.Index(Building.EntranceFor(def, origin))]) return new Enclosure(EnclosureKind.NewDoor);
        foreach (var b in _buildings)
            if (b.Owner == player && !b.Def.IsWall && b.Stage != BuildingStage.Ruined && Lost(b.Entrance)) return new Enclosure(EnclosureKind.House, b.Id);
        int people = 0;
        foreach (var p in _people)
            // Den som står på en mur hen bygger, eller i ett hus som ställdes ut över hen, går ut därifrån.
            if (p.Owner == player && !p.Inside && (soldiers || p.Role != PersonRole.Soldier) && Map.IsWalkable(p.Tile, MoveClass.Foot) && Lost(p.Tile)) people++;
        if (people > 0) return new Enclosure(EnclosureKind.People, People: people);
        // Den som drar en gärdsgård tvärs över kartan vet vad hen gör.
        if (!def.IsWall)
            foreach (var other in _players)
                if (other.Id != player && HomeOf(other.Id) is { } theirs && Lost(theirs.Entrance)) return new Enclosure(EnclosureKind.Farm);
        return default;
    }

    /// <summary>Det som är instängt på spelarens gård just nu, det värsta först.</summary>
    public Enclosure ShutIn(byte player)
    {
        if (HomeOf(player) is not { } home) return default;
        foreach (var b in _buildings)
            if (b.Owner == player && !b.Def.IsWall && b.Stage is BuildingStage.Done or BuildingStage.Construction && !Connected(home.Entrance, b.Entrance))
                return new Enclosure(EnclosureKind.House, b.Id);
        int people = 0;
        foreach (var p in _people)
            if (p.Owner == player && !p.Inside && p.Role != PersonRole.Soldier && !Paths.CanReach(p.Tile, home.Entrance, MoveClass.Foot)) people++;
        if (people > 0) return new Enclosure(EnclosureKind.People, People: people);
        bool[]? open = null;
        foreach (var other in _players)
        {
            if (other.Id == player || HomeOf(other.Id) is not { } theirs || Connected(home.Entrance, theirs.Entrance)) continue;
            // Är det en sjö mellan gårdarna är det inget vi har byggt.
            open ??= Reached(home.Entrance, i => Map.IsWalkable(i, MoveClass.Foot) || (Map.OccupantAt(Map.PointOf(i)) is > 0 and var o && _buildings[o - 1].Owner == player));
            if (open[Map.Index(theirs.Entrance)]) return new Enclosure(EnclosureKind.Farm);
        }
        return default;
    }

    /// <summary>Rutorna man kommer till från start, när open säger vilka som går att gå på. Sneda steg kräver öppna hörn, så de fyra raka räcker.</summary>
    private bool[] Reached(TilePoint start, System.Func<int, bool> open)
    {
        var reached = new bool[Map.TileCount];
        var next = new Queue<int>();
        reached[Map.Index(start)] = true;
        next.Enqueue(Map.Index(start));
        while (next.TryDequeue(out int i))
        {
            int x = i % MapWidth;
            if (x > 0) Visit(i - 1);
            if (x < MapWidth - 1) Visit(i + 1);
            if (i >= MapWidth) Visit(i - MapWidth);
            if (i < reached.Length - MapWidth) Visit(i + MapWidth);
        }
        return reached;

        void Visit(int i)
        {
            if (reached[i] || !open(i)) return;
            reached[i] = true;
            next.Enqueue(i);
        }
    }
}
