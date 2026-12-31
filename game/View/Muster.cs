using System;
using System.Collections.Generic;
using Hallonkriget.Sim;
using Hallonkriget.Sim.People;

namespace Hallonkriget.Game.View;

/// <summary>
/// Var soldaterna står, samlade i stora rutor en gång per tick. I ett stort slag frågar över hundra soldater i varje tick om någon fiende
/// är nära (PersonView.Falld.cs), och då får inte var och en gå igenom alla på kartan.
/// </summary>
public sealed class Muster
{
    private const int Cell = 8;

    private readonly Dictionary<(int, int), List<Person>> _cells = new();
    private int _tick = -1;

    /// <summary>Finns en fiendesoldat som den som tittar ser så nära, räknat i rutor?</summary>
    public bool HasFoeNear(GameState state, Person who, int reach, Eyesight eyes)
    {
        Gather(state);
        var at = who.Tile;
        for (int y = (at.Y - reach) / Cell; y <= (at.Y + reach) / Cell; y++)
        for (int x = (at.X - reach) / Cell; x <= (at.X + reach) / Cell; x++)
        {
            if (!_cells.TryGetValue((x, y), out var here)) continue;
            foreach (var q in here)
                if (q.Owner != who.Owner && Math.Abs(q.Tile.X - at.X) <= reach && Math.Abs(q.Tile.Y - at.Y) <= reach && state.AreEnemies(q.Owner, who.Owner) && eyes.Sees(q)) return true;
        }
        return false;
    }

    private void Gather(GameState state)
    {
        if (_tick == state.TickCount) return;
        _tick = state.TickCount;
        foreach (var cell in _cells.Values) cell.Clear();
        foreach (var q in state.People)
        {
            if (q.Role != PersonRole.Soldier || q.Inside || q.Job is PersonJob.ToHome or PersonJob.Resting) continue;
            var key = (q.Tile.X / Cell, q.Tile.Y / Cell);
            if (!_cells.TryGetValue(key, out var cell)) _cells[key] = cell = new List<Person>();
            cell.Add(q);
        }
    }
}
